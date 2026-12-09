using System.Collections;
using System.Collections.Generic;
using Taltalk.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    // One camera composites only the active page's toys over the painted backdrop.
    internal sealed partial class ToyStage : MonoBehaviour
    {
        private const int Layer = 30;
        private const float StageHeight = 7.2f;
        private readonly Dictionary<Color32, Material> materials = new Dictionary<Color32, Material>();
        private readonly List<Toy> toys = new List<Toy>();
        private GameObject world;
        private Camera stageCamera;
        private RawImage image;
        private RenderTexture target;
        private Shader shader;
        private Material stageComposite;
        private Toy mascot, scaleBeam;
        private float lastAspect;
        private Vector2Int requestedSize;
        private float nextTargetRecovery;
        private bool sceneryOnly;
        private const float CompanionSize = 1.57f;

        internal sealed class Toy
        {
            public Transform Root;
            public Vector2 Position;
            public float Angle, Tilt;
            public float TapAge = -1;
            public bool KeepOnRefresh;
            public List<Transform> Wheels;
            public float Roll;
        }

        public static ToyStage Attach(RectTransform parent, bool behindArtwork = true, bool sceneryOnly = false)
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
            stage.sceneryOnly = sceneryOnly;
            if (stage.Setup(shader)) return stage;
            canvas.SetActive(false);
            Destroy(canvas);
            return null;
        }

        private bool Setup(Shader toyShader)
        {
            shader = toyShader;
            image = GetComponent<RawImage>();
            image.raycastTarget = false;
            var composite = Resources.Load<Shader>("Taltalk/ToyStageComposite");
            if (composite != null && composite.isSupported)
            {
                stageComposite = new Material(composite);
                image.material = stageComposite;
            }
            world = new GameObject("Toy render stage");
            var cameraObject = new GameObject("Toy camera");
            cameraObject.transform.SetParent(world.transform, false);
            cameraObject.transform.localPosition = new Vector3(0, 0, -16);
            stageCamera = cameraObject.AddComponent<Camera>();
            stageCamera.orthographic = true;
            stageCamera.orthographicSize = StageHeight / 2;
            stageCamera.nearClipPlane = .3f;
            stageCamera.farClipPlane = 32;
            stageCamera.clearFlags = CameraClearFlags.SolidColor;
            stageCamera.backgroundColor = Color.clear;
            stageCamera.cullingMask = 1 << Layer;
            stageCamera.allowHDR = false;
            stageCamera.allowMSAA = true;
            stageCamera.useOcclusionCulling = false;
            return Resize();
        }

        private bool Resize()
        {
            var rect = (RectTransform)transform;
            Rect view = rect.rect;
            float canvasScale = image.canvas != null ? image.canvas.scaleFactor : 1;
            float aspect = Mathf.Max(1f, view.width) / Mathf.Max(1f, view.height);
            int width = Mathf.Min(sceneryOnly ? 960 : 1600, Mathf.Max(320, Mathf.RoundToInt(view.width * canvasScale)));
            int height = Mathf.Max(170, Mathf.RoundToInt(width / aspect));
            var size = new Vector2Int(width, height);
            if (target != null && size == requestedSize && Mathf.Approximately(lastAspect, aspect)) return true;
            requestedSize = size;
            if (target == null || target.width != width || target.height != height)
            {
                var next = new RenderTexture(width, height, 16, RenderTextureFormat.ARGB32)
                {
                    name = "Taltalk live toys",
                    filterMode = FilterMode.Bilinear,
                    useMipMap = false,
                    autoGenerateMips = false
                };
                var descriptor = next.descriptor;
                descriptor.msaaSamples = sceneryOnly || width > 1200 ? 2 : 4;
                next.antiAliasing = Mathf.Max(1, SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor));
                bool created = next.Create();
                if (!created && next.antiAliasing > 1)
                {
                    next.antiAliasing = 1;
                    created = next.Create();
                }
                if (!created)
                {
                    Destroy(next);
                    if (target == null) return false;
                }
                else
                {
                    ReleaseTarget();
                    target = next;
                    stageCamera.targetTexture = target;
                    image.texture = target;
                }
            }
            lastAspect = aspect;
            stageCamera.aspect = lastAspect;
            foreach (Toy toy in toys) Position(toy);
            return true;
        }

        private void Position(Toy toy)
        {
            toy.Root.localPosition = new Vector3((toy.Position.x - .5f) * StageHeight * lastAspect,
                (toy.Position.y - .5f) * StageHeight, 0);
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
            Transform part;
            if (primitive == PrimitiveType.Cube)
                part = Model(toy, "Wood toy part", ToyBox(), color);
            else
            {
                var shape = GameObject.CreatePrimitive(primitive);
                shape.layer = Layer;
                var collider = shape.GetComponent<Collider>();
                if (collider != null)
                {
                    collider.enabled = false;
                    Destroy(collider);
                }
                part = shape.transform;
                part.SetParent(toy.Root, false);
                shape.GetComponent<Renderer>().sharedMaterial = Paint(color);
            }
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
            Model(fruit, "Fruit body", FruitMesh(kind), skin);
            GroundShadow(fruit, pear ? -.57f : -.46f);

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
            return fruit;
        }

        internal Toy Bubble(float x, float y, float size, Color32 color)
        {
            var toy = Root("Sound bubble", x, y, size);
            var shell = Piece(toy, PrimitiveType.Sphere, 0, 0, 0, 1, 1, .82f, color);
            shell.GetComponent<Renderer>().sharedMaterial = BubbleGlass(color);
            return toy;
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
            StartCoroutine(Travel(toy, destination, .23f, .09f, complete));

        private IEnumerator Travel(Toy toy, Vector2 destination, float duration, float arc, System.Action complete = null)
        {
            Vector2 origin = toy.Position;
            for (float time = 0; time < duration; time += Time.unscaledDeltaTime)
            {
                float phase = time / duration;
                Vector2 next = Vector2.Lerp(origin, destination, Mathf.SmoothStep(0, 1, phase));
                next += Vector2.up * (Mathf.Sin(Mathf.PI * phase) * arc);
                ShiftToy(toy, next);
                yield return null;
            }
            ShiftToy(toy, destination);
            complete?.Invoke();
        }

        internal Toy WordPicture(string type, float x, float y, float size)
        {
            if (type == "Apple")
            {
                return Fruit(FruitKind.Apple, x, y, size);
            }
            if (type == "Butterfly")
            {
                var toy = Root(type, x, y, size);
                var purple = new Color32(172, 122, 220, 255);
                var gold = new Color32(255, 204, 104, 255);
                foreach (int side in new[] { -1, 1 })
                {
                    Piece(toy, PrimitiveType.Sphere, side * .28f, .20f, .03f, .51f, .65f, .19f, purple, -side * 34);
                    Piece(toy, PrimitiveType.Sphere, side * .23f, -.18f, .02f, .41f, .42f, .17f, purple, side * 25);
                    Piece(toy, PrimitiveType.Sphere, side * .30f, .19f, -.08f, .27f, .32f, .10f, gold, -side * 34);
                }
                Piece(toy, PrimitiveType.Sphere, 0, 0, -.10f, .20f, .67f, .22f, gold);
                return toy;
            }
            return BuildTrain(x, y, size);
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

        internal void Companion(bool panda, bool idleMotion, float x = .15f, float y = .340f, float size = CompanionSize)
        {
            if (panda) Panda(x, y);
            else Mori(x, y);
            companionScale = size;
            mascot.Root.localScale = Vector3.one * size;
            companionMotion = idleMotion;
            companionEntrance = Time.unscaledTime;
            var footing = Root("Companion footing", x, y, size);
            footing.KeepOnRefresh = true;
            GroundShadow(footing, -.81f);
            headJoint = Joint("Head pivot", mascot.Root, new Vector3(0, .23f, 0));
            for (int i = mascot.Root.childCount - 1; i >= 0; i--)
            {
                var part = mascot.Root.GetChild(i);
                if (part != headJoint && part.localPosition.y > .145f)
                    part.SetParent(headJoint, true);
            }
        }

        private void Mori(float x, float y)
        {
            mascot = Root("Mori", x, y, CompanionSize);
            var fox = new Color32(246, 133, 52, 255);
            var cream = new Color32(255, 232, 186, 255);
            var brown = new Color32(66, 41, 31, 255);
            var leaf = new Color32(98, 161, 67, 255);
            Piece(mascot, PrimitiveType.Sphere, 0, -.28f, 0, .70f, .91f, .54f, fox);
            Piece(mascot, PrimitiveType.Sphere, .02f, -.26f, -.24f, .50f, .68f, .18f, cream);
            Piece(mascot, PrimitiveType.Sphere, -.53f, -.37f, .15f, .80f, .36f, .37f, fox, -31);
            Piece(mascot, PrimitiveType.Sphere, -.79f, -.19f, .11f, .27f, .32f, .28f, cream, 29);
            Piece(mascot, PrimitiveType.Sphere, 0, .40f, -.05f, 1.10f, .86f, .74f, fox);
            foreach (int side in new[] { -1, 1 })
            {
                Piece(mascot, PrimitiveType.Sphere, side * .39f, .79f, 0, .29f, .59f, .30f, fox, -side * 22);
                Piece(mascot, PrimitiveType.Sphere, side * .39f, .82f, -.12f, .17f, .36f, .12f, cream, -side * 22);
                Piece(mascot, PrimitiveType.Sphere, side * .24f, .22f, -.32f, .57f, .37f, .29f, cream, side * 17);
                var eye = Piece(mascot, PrimitiveType.Sphere, side * .22f, .44f, -.37f, .22f, .26f, .12f, cream);
                var pupil = Piece(mascot, PrimitiveType.Sphere, side * .22f, .44f, -.44f, .14f, .18f, .09f, brown);
                var light = Piece(mascot, PrimitiveType.Sphere, side * .22f - .027f, .48f, -.48f, .045f, .046f, .036f, Color.white);
                RigEye(side, new Vector3(side * .22f, .44f, -.37f), eye, pupil, light);
                Piece(mascot, PrimitiveType.Sphere, side * .19f, -.72f, -.11f, .29f, .26f, .34f, brown);
                RigArm(side, fox, cream);
            }
            Piece(mascot, PrimitiveType.Sphere, 0, .169f, -.482f, .165f, .104f, .045f, brown);
            Piece(mascot, PrimitiveType.Sphere, 0, .153f, -.502f, .085f, .035f, .023f, new Color32(243, 122, 115, 255));
            Piece(mascot, PrimitiveType.Sphere, 0, .27f, -.49f, .16f, .12f, .12f, brown);
            Piece(mascot, PrimitiveType.Sphere, .30f, .75f, -.31f, .30f, .12f, .13f, leaf, 41);
            Piece(mascot, PrimitiveType.Sphere, -.18f, -.47f, -.32f, .33f, .29f, .14f, new Color32(169, 103, 58, 255));
            Piece(mascot, PrimitiveType.Cube, .05f, -.25f, -.32f, .081f, .57f, .047f, new Color32(155, 96, 59, 255), -44);
        }

        private void Panda(float x, float y)
        {
            mascot = Root("Panda", x, y, CompanionSize);
            var blue = new Color32(67, 117, 178, 255);
            var cream = new Color32(250, 233, 207, 255);
            var brown = new Color32(66, 41, 31, 255);
            var saddle = new Color32(185, 121, 64, 255);
            Piece(mascot, PrimitiveType.Sphere, 0, -.28f, 0, .79f, .90f, .60f, blue);
            Piece(mascot, PrimitiveType.Sphere, 0, -.33f, -.235f, .58f, .63f, .21f, cream);
            Piece(mascot, PrimitiveType.Sphere, 0, .39f, -.06f, 1.10f, .87f, .74f, cream);
            foreach (int side in new[] { -1, 1 })
            {
                Piece(mascot, PrimitiveType.Sphere, side * .41f, .75f, .06f, .33f, .34f, .27f, blue);
                Piece(mascot, PrimitiveType.Sphere, side * .25f, .37f, -.35f, .31f, .35f, .18f, blue, side * 16);
                var eye = Piece(mascot, PrimitiveType.Sphere, side * .23f, .43f, -.43f, .19f, .22f, .10f, cream);
                var pupil = Piece(mascot, PrimitiveType.Sphere, side * .23f, .43f, -.47f, .13f, .16f, .07f, brown);
                var light = Piece(mascot, PrimitiveType.Sphere, side * .23f - .021f, .465f, -.504f, .04f, .04f, .026f, Color.white);
                RigEye(side, new Vector3(side * .23f, .43f, -.43f), eye, pupil, light);
                Piece(mascot, PrimitiveType.Sphere, side * .20f, -.69f, -.13f, .33f, .29f, .33f, blue);
                RigArm(side, blue, cream);
            }
            Piece(mascot, PrimitiveType.Sphere, 0, .183f, -.452f, .175f, .104f, .074f, brown);
            Piece(mascot, PrimitiveType.Sphere, 0, .169f, -.489f, .095f, .034f, .03f, new Color32(235, 130, 133, 255));
            Piece(mascot, PrimitiveType.Sphere, 0, .26f, -.444f, .24f, .17f, .14f, cream);
            Piece(mascot, PrimitiveType.Sphere, 0, .30f, -.516f, .14f, .08f, .07f, brown);
            Piece(mascot, PrimitiveType.Sphere, .29f, .73f, -.32f, .27f, .10f, .11f, new Color32(104, 156, 70, 255), 36);
            Piece(mascot, PrimitiveType.Cube, .03f, -.24f, -.35f, .079f, .62f, .044f, saddle, 46);
            Piece(mascot, PrimitiveType.Sphere, .20f, -.47f, -.36f, .33f, .29f, .15f, saddle);
        }

        internal void ClearPieces()
        {
            for (int i = toys.Count - 1; i >= 0; i--)
            {
                if (toys[i] == mascot || toys[i].KeepOnRefresh) continue;
                toys[i].Root.gameObject.SetActive(false);
                Destroy(toys[i].Root.gameObject);
                toys.RemoveAt(i);
            }
            scaleBeam = null;
        }

        internal void Tap(Toy toy)
        {
            if (toy == null) return;
            toy.Angle = 24;
            toy.TapAge = 0;
        }

        internal void PauseRendering(bool paused)
        {
            if (world != null) world.SetActive(!paused);
        }

        private void LateUpdate()
        {
            if (stageCamera == null || !stageCamera.isActiveAndEnabled) return;
            Resize();
            // Android can release render textures while the app is in the background.
            if (target != null && !target.IsCreated() && Time.unscaledTime >= nextTargetRecovery)
            {
                nextTargetRecovery = Time.unscaledTime + 1f;
                if (target.Create()) stageCamera.targetTexture = target;
            }
            float dt = Time.unscaledDeltaTime;
            foreach (Toy toy in toys)
            {
                if (toy.TapAge >= 0)
                {
                    toy.TapAge += dt;
                    Position(toy);
                    if (toy.TapAge < .30f)
                        toy.Root.localPosition += Vector3.up * Mathf.Sin(toy.TapAge * Mathf.PI / .30f) * .25f;
                    else toy.TapAge = -1;
                }
                if (toy.Angle <= 0 && toy.Tilt == 0) continue;
                toy.Angle = Mathf.MoveTowards(toy.Angle, 0, 132 * dt);
                float tilt = Mathf.LerpAngle(toy.Root.localEulerAngles.z, toy.Tilt, Mathf.Min(1, dt * 8));
                toy.Root.localRotation = Quaternion.Euler(0, toy.Angle, tilt);
            }
            AnimateStoryMotion(dt);
            BreatheBubbles();
            PlaceSeesawWeights();
            AnimateCompanion();
        }

        private void ReleaseTarget()
        {
            if (target == null) return;
            stageCamera.targetTexture = null;
            target.Release();
            Destroy(target);
            target = null;
        }

        private void OnDisable()
        {
            if (world != null) world.SetActive(false);
            ReleaseTarget();
        }

        private void OnDestroy()
        {
            if (world != null) Destroy(world);
            foreach (Material material in materials.Values) Destroy(material);
            foreach (Mesh mesh in fruitMeshes.Values) Destroy(mesh);
            if (contactShadow != null) Destroy(contactShadow);
            if (stageComposite != null) Destroy(stageComposite);
            if (starMesh != null) Destroy(starMesh);
            ReleaseSurfaces();
        }
    }
}
