using System.Collections;
using System.Collections.Generic;
using Taltalk.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    // The active page owns its camera. Its HUD and touch targets use the same interaction plane.
    internal sealed partial class ToyStage : MonoBehaviour
    {
        private const int Layer = 30;
        private const float StageHeight = StageLandscape.FrameHeight;
        private static int stageSlot;
        private readonly Dictionary<Color32, Material> materials = new Dictionary<Color32, Material>();
        private readonly List<Toy> toys = new List<Toy>();
        private GameObject world;
        private Camera stageCamera;
        private RectTransform pageSpace;
        private RawImage image;
        private RenderTexture target;
        private LessonSound narration;
        private Shader shader;
        private Material stageComposite;
        private Toy scaleBeam;
        private float lastAspect;
        private Vector2Int requestedSize;
        private float nextTargetRecovery, nextResizeRetry;
        private StageRenderQuality renderQuality;
        private bool sceneryOnly, renderPaused;
        internal const string QualityKey = "Taltalk.NatureDetail";
        internal static bool HighQuality => PlayerPrefs.GetInt(QualityKey,
            StageRenderQuality.RecommendHigh(Mathf.Min(Screen.width, Screen.height),
                SystemInfo.systemMemorySize, SystemInfo.graphicsShaderLevel) ? 1 : 0) == 1;
        private bool highDetail;

        internal sealed class Toy
        {
            public Transform Root;
            public Vector2 Position;
            public float Angle, Tilt;
            public float TapAge = -1;
            public float ArrivalAge = float.PositiveInfinity;
            public bool KeepOnRefresh;
            public bool IsChoiceBlock;
            public float ChoiceLift;
            public float StageDepth;
            public float BaseSize;
            public List<(Transform Pivot, float Radius)> Wheels;
            public float FitWidth;
            public float BubbleScale;
            public bool ReactsInDepth;
            public Transform SurfaceShadow;
            public float ShadowHeight;
            public Renderer Glass;
        }

        public static ToyStage Attach(RectTransform parent, LessonSound sound, StageRenderQuality quality,
            bool behindArtwork = true, bool sceneryOnly = false)
        {
            var shader = Resources.Load<Shader>("Taltalk/Toy");
            if (shader == null || !shader.isSupported || !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGB32))
                return null;
            var canvas = new GameObject("Live toys", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            var rect = (RectTransform)canvas.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            if (behindArtwork) rect.SetAsFirstSibling();
            var stage = canvas.AddComponent<ToyStage>();
            stage.pageSpace = parent;
            stage.narration = sound;
            stage.sceneryOnly = sceneryOnly;
            stage.renderQuality = quality;
            stage.renderQuality.ResetSample();
            if (stage.Setup(shader)) return stage;
            canvas.SetActive(false);
            Destroy(canvas);
            return null;
        }

        private bool Setup(Shader toyShader)
        {
            shader = toyShader;
            highDetail = HighQuality;
            image = GetComponent<RawImage>();
            image.raycastTarget = false;
            var composite = Resources.Load<Shader>("Taltalk/ToyStageComposite");
            if (composite != null && composite.isSupported)
            {
                stageComposite = new Material(composite);
                image.material = stageComposite;
            }
            world = new GameObject("Toy render stage");
            // Keep another page's render meshes outside this camera during scene changes.
            stageSlot = (stageSlot + 1) % 64;
            world.transform.position = Vector3.right * (128 * (stageSlot + 1));
            var cameraObject = new GameObject("Toy camera");
            cameraObject.transform.SetParent(world.transform, false);
            cameraObject.transform.localPosition = new Vector3(0, 0, -CameraDistance);
            stageCamera = cameraObject.AddComponent<Camera>();
            stageCamera.depth = -2;
            stageCamera.orthographic = true;
            stageCamera.orthographicSize = StageHeight / 2;
            stageCamera.nearClipPlane = .3f;
            stageCamera.farClipPlane = 32;
            stageCamera.clearFlags = CameraClearFlags.SolidColor;
            stageCamera.backgroundColor = Color.clear;
            stageCamera.cullingMask = 1 << Layer;
            stageCamera.allowHDR = false;
            stageCamera.allowMSAA = true;
#if !UNITY_6000_7_OR_NEWER
            stageCamera.useOcclusionCulling = false;
#endif
            return Resize();
        }

        private bool Resize()
        {
            UpdateLandscapeFrame();
            var rect = (RectTransform)transform;
            Rect view = rect.rect;
            float canvasScale = image.canvas != null ? image.canvas.scaleFactor : 1;
            Rect logical = pageSpace.rect;
            if (trackedTrail != null) logical = view;
            float aspect = Mathf.Max(1f, logical.width) / Mathf.Max(1f, logical.height);
            int cap = StageRenderQuality.WidthCap(Mathf.Min(Screen.width, Screen.height),
                sceneryOnly, SystemInfo.systemMemorySize);
            float scale = Application.isMobilePlatform ? renderQuality.Scale : 1f;
            if (!highDetail && sceneryOnly) cap = Mathf.Min(cap, 960);
            // A stationary collectible or encounter needs clear fine features after a slow walk.
            if (visitorPortrait || fullBleedShelf != null) scale = Mathf.Max(.90f, scale);
            int width = StageRenderQuality.SurfaceWidth(Mathf.RoundToInt(view.width * canvasScale),
                cap, scale);
            int height = Mathf.Max(170, Mathf.RoundToInt(width * Mathf.Max(1, view.height) / Mathf.Max(1, view.width)));
            var size = new Vector2Int(width, height);
            bool differentRequest = size != requestedSize;
            bool needsSurface = target == null || target.width != width || target.height != height;
            bool canAllocate = target == null || differentRequest || Time.unscaledTime >= nextResizeRetry;
            if (target != null && !differentRequest && Mathf.Approximately(lastAspect, aspect) && (!needsSurface || !canAllocate))
                return true;
            requestedSize = size;
            if (stageComposite != null)
            {
                if (highDetail && !sceneryOnly && scale >= .99f) stageComposite.EnableKeyword("SOFT_BLOOM");
                else stageComposite.DisableKeyword("SOFT_BLOOM");
            }
            if (needsSurface && canAllocate)
            {
                var descriptor = new RenderTextureDescriptor(width, height, RenderTextureFormat.ARGB32, 16)
                {
                    msaaSamples = !highDetail || scale < 1f ? (sceneryOnly ? 1 : 2) :
                        (!sceneryOnly && (width <= 1200 || cap == 2048 && SystemInfo.systemMemorySize >= 6144) ? 4 : 2),
                    useMipMap = false
                };
                descriptor.msaaSamples = Mathf.Max(1, SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor));
                var next = RenderTexture.GetTemporary(descriptor);
                bool created = next.IsCreated() || next.Create();
                if (!created && descriptor.msaaSamples > 1)
                {
                    RenderTexture.ReleaseTemporary(next);
                    descriptor.msaaSamples = 1;
                    next = RenderTexture.GetTemporary(descriptor);
                    created = next.IsCreated() || next.Create();
                }
                if (!created)
                {
                    RenderTexture.ReleaseTemporary(next);
                    nextResizeRetry = Time.unscaledTime + 1f;
                    if (target == null) return false;
                }
                else
                {
                    ReleaseTarget();
                    next.name = "Taltalk live toys";
                    next.filterMode = FilterMode.Bilinear;
                    target = next;
                    stageCamera.targetTexture = target;
                    image.texture = target;
                }
            }
            lastAspect = aspect;
            stageCamera.aspect = Mathf.Max(1, view.width) / Mathf.Max(1, view.height);
            if (landscapes != null) ApplyLandscapeCamera();
            foreach (Toy toy in toys) Position(toy);
            foreach (var actor in companions) FitCompanion(actor);
            return true;
        }

        private void Position(Toy toy)
        {
            var anchor = new Vector2((toy.Position.x - .5f) * StageHeight * lastAspect,
                (toy.Position.y - .5f) * StageHeight);
            if (toy.IsChoiceBlock)
            {
                float scale = 1;
                if (landscapes != null)
                {
                    var camera = stageCamera.transform.localPosition;
                    var position = StageLandscape.PlaceChoiceBlock(
                        new System.Numerics.Vector2(anchor.x, anchor.y),
                        new System.Numerics.Vector3(camera.x, camera.y, camera.z), toy.ChoiceLift, out scale);
                    toy.Root.localPosition = new Vector3(position.X, position.Y, position.Z);
                }
                else toy.Root.localPosition = anchor;

                toy.Root.localScale = new Vector3(lastAspect / (16f / 9f), 1, 1)
                    * (toy.FitWidth * scale * (1 + .16f * toy.ChoiceLift));
                return;
            }
            if (toy.StageDepth != 0 && landscapes != null)
            {
                var camera = stageCamera.transform.localPosition;
                var position = StageLandscape.PlaceAtDepth(
                    new System.Numerics.Vector2(anchor.x, anchor.y),
                    new System.Numerics.Vector3(camera.x, camera.y, camera.z), toy.StageDepth, out float scale);
                toy.Root.localPosition = new Vector3(position.X, position.Y, position.Z);
                float uniform = toy.BaseSize > 0 ? toy.BaseSize : (toy.FitWidth > 0 ? toy.FitWidth : 1f);
                float width = toy.FitWidth > 0 ? toy.FitWidth * lastAspect / (16f / 9f) : uniform;
                toy.Root.localScale = new Vector3(width * scale, uniform * scale, uniform * scale);
                return;
            }
            toy.Root.localPosition = anchor;
            if (toy.FitWidth > 0)
            {
                Vector3 size = toy.Root.localScale;
                size.x = toy.FitWidth * lastAspect / (16f / 9f);
                toy.Root.localScale = size;
            }
        }

        private Toy Root(string title, float x, float y, float size)
        {
            var node = new GameObject(title);
            node.layer = Layer;
            node.transform.SetParent(world.transform, false);
            var toy = new Toy { Root = node.transform, Position = new Vector2(x, y) };
            toy.Root.localScale = Vector3.one * size;
            toys.Add(toy);
            Position(toy);
            return toy;
        }

        private Transform Piece(Toy toy, PrimitiveType primitive, float x, float y, float z,
            float sx, float sy, float sz, Color32 color, float roll = 0)
        {
            // Keep the stage geometry independent of Unity's built-in primitive assets in Player builds.
            Mesh mesh = primitive switch
            {
                PrimitiveType.Cube => ToyBox(),
                PrimitiveType.Sphere => ToySphere(Mathf.Max(sx, Mathf.Max(sy, sz)) >= .5f),
                PrimitiveType.Cylinder => ToyCylinder(),
                _ => throw new System.ArgumentOutOfRangeException(nameof(primitive), primitive, "Unsupported toy shape.")
            };
            var part = Model(toy, primitive == PrimitiveType.Cube ? "Wood toy part" : primitive.ToString(), mesh, color);
            part.localPosition = new Vector3(x, y, z);
            part.localScale = new Vector3(sx, sy, sz);
            part.localRotation = Quaternion.Euler(0, 0, roll);
            return part;
        }

        internal Toy Fruit(FruitKind kind, float x, float y, float size)
        {
            var fruit = Root(kind.ToString(), x, y, size);
            bool pear = kind == FruitKind.Pear;
            bool strawberry = kind == FruitKind.Strawberry;
            var skin = pear ? new Color32(178, 194, 61, 255) :
                strawberry ? new Color32(224, 60, 55, 255) : new Color32(210, 45, 38, 255);
            Mesh shape = FruitMesh(kind);
            Model(fruit, "Fruit body", shape, skin);
            GroundShadow(fruit, shape.bounds.min.y);
            fruit.ReactsInDepth = true;

            float crown = pear ? .57f : .405f;
            var leaf = new Color32(75, 141, 53, 255);
            Piece(fruit, PrimitiveType.Cylinder, .025f, crown + .077f, .025f, .059f, .112f, .062f,
                new Color32(121, 75, 43, 255), -14);
            var blade = Piece(fruit, PrimitiveType.Sphere, .168f, crown + .074f, -.045f,
                .37f, .094f, .19f, leaf, 28);
            blade.localRotation = Quaternion.Euler(20f, -15f, 28f);
            if (strawberry)
            {
                Piece(fruit, PrimitiveType.Sphere, -.12f, crown + .035f, -.05f, .34f, .084f, .17f, leaf, -18);
                for (int i = 0; i < 12; i++)
                {
                    float latitude = .91f + i / 4 * .39f;
                    float rotation = -2.35f + (i % 4) * .51f + (i / 4 % 2) * .14f;
                    Vector3 seed = FruitSurface(kind, latitude, rotation);
                    seed.z -= .012f;
                    Piece(fruit, PrimitiveType.Sphere, seed.x, seed.y, seed.z, .045f, .071f, .037f,
                        new Color32(253, 203, 101, 255), -14);
                }
            }
            BakeRigidPieces(fruit.Root);
            return fruit;
        }

        internal Toy Bubble(float x, float y, float size, Color32 color)
        {
            var toy = Root("Sound bubble", x, y, size);
            var shell = Piece(toy, PrimitiveType.Sphere, 0, 0, 0, 1, 1, .82f, color);
            toy.BubbleScale = size;
            toy.Glass = shell.GetComponent<Renderer>();
            toy.Glass.sharedMaterial = BubbleGlass(color);
            return toy;
        }

        internal void PoseBubble(Toy bubble, Vector2 position, float squash, float swelling)
        {
            if (bubble == null) return;
            bubble.Position = position;
            Position(bubble);
            float scale = bubble.BubbleScale * swelling;
            bubble.Root.localScale = new Vector3(squash, 1 / squash, 1) * scale;
        }

        internal void LightBubble(Toy bubble)
        {
            if (bubble != null)
                bubble.Glass.sharedMaterial = BubbleGlass(new Color32(255, 224, 131, 255));
        }

        internal Toy Block(float x, float y, float size, bool blue)
        {
            var toy = Root("Wooden block", x, y, size);
            var color = blue ? new Color32(99, 173, 206, 255) : new Color32(237, 176, 87, 255);
            Piece(toy, PrimitiveType.Cube, 0, 0, 0, .83f, .83f, .73f, color);
            Piece(toy, PrimitiveType.Cube, 0, 0, -.38f, .70f, .69f, .06f,
                blue ? new Color32(170, 215, 224, 255) : new Color32(248, 218, 155, 255));
            toy.Root.localRotation = Quaternion.Euler(12, -17, 0);
            return toy;
        }

        internal void MoveBlock(Toy toy, Vector2 destination, System.Action complete) =>
            StartCoroutine(Travel(toy, destination, .37f, .112f, complete));

        private IEnumerator Travel(Toy toy, Vector2 destination, float duration, float arc, System.Action complete = null)
        {
            Vector2 origin = toy.Position;
            Quaternion rest = toy.Root.localRotation;
            Vector3 size = toy.Root.localScale;
            for (float time = 0; time < duration;)
            {
                if (renderPaused || (Application.isMobilePlatform && !Application.isFocused))
                {
                    yield return null;
                    continue;
                }
                time = Mathf.Min(duration, time + Mathf.Min(Time.unscaledDeltaTime, .05f));
                float phase = time / duration;
                Vector2 next = Vector2.Lerp(origin, destination, Mathf.SmoothStep(0, 1, phase));
                float lift = Mathf.Sin(Mathf.PI * phase);
                next += Vector2.up * (lift * arc);
                ShiftToy(toy, next);
                if (arc > 0)
                {
                    float direction = Mathf.Sign(destination.x - origin.x);
                    toy.Root.localRotation = rest * Quaternion.Euler(-19 * lift, direction * 28 * lift,
                        direction * 16 * Mathf.Sin(phase * 2 * Mathf.PI));
                    toy.Root.localScale = size * (1 + .16f * lift);
                    toy.Root.localPosition += Vector3.back * (.58f * lift);
                }
                if (time < duration) yield return null;
            }
            if (arc > 0)
            {
                toy.Root.localRotation = rest;
                toy.Root.localScale = size;
            }
            ShiftToy(toy, destination);
            complete?.Invoke();
        }

        internal void Seesaw(float x, float y, float size)
        {
            var support = Root("Seesaw support", x, y - .026f, size);
            Piece(support, PrimitiveType.Cube, 0, -.10f, .10f, .32f, .64f, .34f,
                new Color32(168, 98, 54, 255), 45);
            scaleBeam = Root("Seesaw beam", x, y, size);
            Piece(scaleBeam, PrimitiveType.Cube, 0, 0, 0, 2.55f, .18f, .43f, new Color32(224, 163, 98, 255));
            foreach (int side in new[] { -1, 1 })
            {
                Piece(scaleBeam, PrimitiveType.Cube, side * 1.02f, .12f, .035f, .80f, .13f, .70f, new Color32(229, 167, 89, 255));
                Piece(scaleBeam, PrimitiveType.Cube, side * 1.02f, .191f, -.19f, .80f, .10f, .10f, new Color32(173, 109, 59, 255));
            }
        }

        internal void TipSeesaw(bool leftIsHeavier, bool animate)
        {
            if (scaleBeam == null) return;
            scaleBeam.Tilt = leftIsHeavier ? 10 : -10;
            if (!animate)
            {
                scaleBeam.Root.localRotation = Quaternion.Euler(0, 0, scaleBeam.Tilt);
                PlaceSeesawWeights();
            }
        }

        internal void ClearPieces()
        {
            for (int i = toys.Count - 1; i >= 0; i--)
            {
                if (toys[i].KeepOnRefresh) continue;
                toys[i].Root.gameObject.SetActive(false);
                Destroy(toys[i].Root.gameObject);
                toys.RemoveAt(i);
            }
            scaleBeam = null;
        }

        internal void Tap(Toy toy)
        {
            if (toy == null) return;
            toy.ArrivalAge = float.PositiveInfinity;
            toy.Angle = 24;
            toy.TapAge = toy.IsChoiceBlock ? -1 : 0;
        }

        internal void Arrive(Toy toy, int order)
        {
            toy.ArrivalAge = -.035f * Mathf.Min(order, 5);
            UpdateArrival(toy, 0);
        }

        private void UpdateArrival(Toy toy, float delta)
        {
            const float duration = .47f;
            if (toy.ArrivalAge >= duration) return;
            toy.ArrivalAge = Mathf.Min(duration, toy.ArrivalAge + delta);
            float t = Mathf.Clamp01(toy.ArrivalAge / duration);
            Position(toy);
            toy.Root.localPosition += Vector3.up * (.40f * Mathf.Sin(t * Mathf.PI) - .15f * (1 - t));
            toy.Root.localRotation = Quaternion.Euler(-18f * (1 - t), 28f * (1 - t), -12f * Mathf.Sin(t * Mathf.PI));
        }

        internal void PauseRendering(bool paused)
        {
            renderPaused = paused;
            renderQuality.ResetSample();
            if (world != null) world.SetActive(!paused && isActiveAndEnabled);
        }

        // Driven by PracticeApp, even when the off-screen camera lost its surface.
        // A hidden lesson behind the rest card must never wake itself.
        internal void AdvanceFrame(float dt)
        {
            if (renderPaused || world == null || stageCamera == null || !gameObject.activeInHierarchy) return;
            if (!world.activeSelf) world.SetActive(true);
            if (!sceneryOnly && Application.isMobilePlatform && Application.isFocused)
                renderQuality.Advance(Time.unscaledDeltaTime);
            if (target == null || !target.IsCreated())
            {
                if (Time.unscaledTime < nextTargetRecovery) return;
                nextTargetRecovery = Time.unscaledTime + .5f;
                ReleaseTarget();
            }
            if (!Resize() || target == null)
            {
                stageCamera.enabled = false;
                return;
            }
            if (stageCamera.targetTexture != target) stageCamera.targetTexture = target;
            if (image.texture != target) image.texture = target;
            if (!stageCamera.enabled) stageCamera.enabled = true;
            foreach (Toy toy in toys)
            {
                UpdateArrival(toy, dt);
                if (toy.TapAge >= 0)
                {
                    toy.TapAge += dt;
                    Position(toy);
                    if (toy.TapAge < .30f)
                    {
                        float bounce = Mathf.Sin(toy.TapAge * Mathf.PI / .30f);
                        toy.Root.localPosition += new Vector3(0, .25f * bounce,
                            landscapes != null && toy.ReactsInDepth ? -.66f * bounce : 0);
                    }
                    else toy.TapAge = -1;
                }
                if (toy.Angle > 0 || toy.Tilt != 0)
                {
                    toy.Angle = Mathf.MoveTowards(toy.Angle, 0, 132 * dt);
                    float tilt = Mathf.LerpAngle(toy.Root.localEulerAngles.z, toy.Tilt, Mathf.Min(1, dt * 8));
                    toy.Root.localRotation = Quaternion.Euler(0, toy.Angle, tilt);
                }
                if (toy.SurfaceShadow != null && toy.ReactsInDepth) SetFruitShadow(toy);
            }
            AnimateStoryMotion(dt);
            AnimateSteam(dt);
            PlaceSeesawWeights();
            AnimateLandscapeProps(dt);
            AnimatePlush(dt);
            AnimateCompanion(dt);
            AnimatePortalToys(dt);
            TickAdventureModels(dt);
        }

        internal void ResumeSurface()
        {
            if (renderPaused || stageCamera == null) return;
            nextTargetRecovery = 0;
            // Android may retain the RenderTexture object, but drop its camera binding.
            if (target == null || !target.IsCreated()) return;
            stageCamera.targetTexture = null;
            stageCamera.targetTexture = target;
            image.texture = target;
            image.SetMaterialDirty();
        }

        private void ReleaseTarget()
        {
            if (target == null) return;
            if (stageCamera != null) stageCamera.targetTexture = null;
            if (image != null) image.texture = null;
            RenderTexture.ReleaseTemporary(target);
            target = null;
        }

        private void OnDisable()
        {
            if (world != null) world.SetActive(false);
            ReleaseTarget();
        }

        private void OnEnable()
        {
            if (world != null) world.SetActive(!renderPaused);
        }

        private void OnDestroy()
        {
            if (world != null) Destroy(world);
            foreach (Material material in materials.Values) Destroy(material);
            foreach (Mesh mesh in fruitMeshes.Values) Destroy(mesh);
            if (sphereMesh != null) Destroy(sphereMesh);
            if (smoothSphereMesh != null) Destroy(smoothSphereMesh);
            if (cylinderMesh != null) Destroy(cylinderMesh);
            if (contactShadow != null) Destroy(contactShadow);
            if (characterShadow != null) Destroy(characterShadow);
            if (stageComposite != null) Destroy(stageComposite);
            if (starMesh != null) Destroy(starMesh);
            ReleaseCompanionMeshes();
            if (coatPaint != null) Destroy(coatPaint);
            if (plantPaint != null) Destroy(plantPaint);
            if (botanyPaint != null) Destroy(botanyPaint);
            if (cactusPaint != null) Destroy(cactusPaint);
            if (canopyShade != null) Destroy(canopyShade);
            if (cabinetPaint != null) Destroy(cabinetPaint);
            if (windowPaint != null) Destroy(windowPaint);
            if (plushPaint != null) Destroy(plushPaint);
            if (shelfPaint != null) Destroy(shelfPaint);
            if (trailGround != null) Destroy(trailGround);
            if (trailSky != null) Destroy(trailSky);
            ReleaseRigidMeshes();
            ReleaseSurfaces();
            ReleaseLandscape();
        }
    }
}
