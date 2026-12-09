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
        private Toy mascot, scaleBeam;
        private float lastAspect;
        private float nextTargetRecovery;
        private float celebration = -1;
        private bool breathe;
        private const float CompanionSize = 1.22f;

        internal sealed class Toy
        {
            public Transform Root;
            public Vector2 Position;
            public float Angle, Tilt;
        }

        public static ToyStage Attach(RectTransform parent)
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
            rect.SetAsFirstSibling();
            var stage = canvas.AddComponent<ToyStage>();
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
            stageCamera.allowMSAA = false;
            stageCamera.useOcclusionCulling = false;
            return Resize();
        }

        private bool Resize()
        {
            Rect view = Screen.safeArea;
            float aspect = Mathf.Max(1f, view.width) / Mathf.Max(1f, view.height);
            int width = Mathf.Min(960, Mathf.Max(320, (int)view.width));
            int height = Mathf.Max(170, Mathf.RoundToInt(width / aspect));
            if (target == null || target.width != width || target.height != height)
            {
                var next = new RenderTexture(width, height, 16, RenderTextureFormat.ARGB32)
                {
                    name = "Taltalk live toys",
                    filterMode = FilterMode.Bilinear,
                    useMipMap = false,
                    autoGenerateMips = false
                };
                if (!next.Create())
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
            var part = GameObject.CreatePrimitive(primitive);
            part.layer = Layer;
            var collider = part.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = false;
                Destroy(collider);
            }
            part.transform.SetParent(toy.Root, false);
            part.transform.localPosition = new Vector3(x, y, z);
            part.transform.localScale = new Vector3(sx, sy, sz);
            part.transform.localRotation = Quaternion.Euler(0, 0, roll);
            if (!materials.TryGetValue(color, out Material material))
            {
                material = new Material(shader) { color = color };
                materials.Add(color, material);
            }
            part.GetComponent<Renderer>().sharedMaterial = material;
            return part.transform;
        }

        internal Toy Fruit(FruitKind kind, float x, float y, float size)
        {
            var fruit = Root(kind.ToString(), x, y, size);
            Color32 fruitColor = kind == FruitKind.Pear ? new Color32(174, 200, 72, 255) :
                kind == FruitKind.Strawberry ? new Color32(234, 68, 62, 255) : new Color32(210, 42, 41, 255);
            bool pear = kind == FruitKind.Pear;
            bool strawberry = kind == FruitKind.Strawberry;
            Piece(fruit, PrimitiveType.Sphere, 0, -.09f, 0, .97f, pear ? .78f : .91f, .83f, fruitColor);
            if (pear)
                Piece(fruit, PrimitiveType.Sphere, 0, .26f, .02f, .61f, .74f, .61f, fruitColor);
            else if (strawberry)
                Piece(fruit, PrimitiveType.Sphere, 0, -.31f, .01f, .58f, .61f, .57f, fruitColor);
            else
            {
                Piece(fruit, PrimitiveType.Sphere, -.16f, .20f, 0, .66f, .48f, .72f, fruitColor);
                Piece(fruit, PrimitiveType.Sphere, .16f, .20f, 0, .66f, .48f, .72f, fruitColor);
            }
            Piece(fruit, PrimitiveType.Cylinder, .025f, pear ? .62f : .43f, .025f, .074f, .127f, .075f,
                new Color32(111, 61, 36, 255), -13);
            var leaf = new Color32(73, 147, 57, 255);
            Piece(fruit, PrimitiveType.Sphere, .19f, pear ? .66f : .49f, -.04f, .38f, .116f, .192f, leaf, 27);
            if (strawberry)
            {
                Piece(fruit, PrimitiveType.Sphere, -.16f, .42f, -.06f, .35f, .11f, .20f, leaf, -15);
                for (int i = 0; i < 8; i++)
                {
                    float px = (i % 3 - 1) * .23f;
                    float py = .14f - i / 3 * .18f;
                    float pz = Mathf.Abs(px) > .1f ? -.34f : -.40f;
                    Piece(fruit, PrimitiveType.Sphere, px, py, pz, .054f, .087f, .043f, new Color32(252, 212, 116, 255), 17);
                }
            }
            return fruit;
        }

        internal Toy Bubble(float x, float y, float size, Color32 color)
        {
            var toy = Root("Sound bubble", x, y, size);
            Piece(toy, PrimitiveType.Sphere, 0, 0, 0, 1, 1, .70f, color);
            Piece(toy, PrimitiveType.Sphere, -.22f, .23f, -.27f, .23f, .13f, .06f,
                new Color32(246, 250, 252, 255), 33);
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
                toy.Position = Vector2.Lerp(origin, destination, Mathf.SmoothStep(0, 1, phase));
                toy.Position += Vector2.up * (Mathf.Sin(Mathf.PI * phase) * arc);
                Position(toy);
                yield return null;
            }
            toy.Position = destination;
            Position(toy);
            complete?.Invoke();
        }

        internal void WordPicture(string type, float x, float y, float size)
        {
            if (type == "Apple")
            {
                Fruit(FruitKind.Apple, x, y, size);
                return;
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
                return;
            }
            BuildTrain(x, y, size);
        }

        private Toy BuildTrain(float x, float y, float size)
        {
            var toy = Root("Train", x, y, size);
            var red = new Color32(206, 79, 56, 255);
            var blue = new Color32(84, 163, 201, 255);
            Piece(toy, PrimitiveType.Cube, 0, -.12f, 0, 1.17f, .34f, .65f, blue);
            Piece(toy, PrimitiveType.Cube, -.27f, .17f, 0, .44f, .44f, .55f, red);
            Piece(toy, PrimitiveType.Cube, -.27f, .42f, 0, .56f, .11f, .65f, blue);
            Piece(toy, PrimitiveType.Cylinder, .27f, .08f, 0, .46f, .36f, .47f, red, 90);
            for (int i = 0; i < 3; i++)
            {
                var wheel = Piece(toy, PrimitiveType.Cylinder, -.39f + i * .39f, -.36f, -.36f, .33f, .08f, .33f, red);
                wheel.localRotation = Quaternion.Euler(90, 0, 0);
            }
            return toy;
        }

        internal void Seesaw(float x, float y, float size)
        {
            var support = Root("Seesaw support", x, y - .026f, size);
            Piece(support, PrimitiveType.Cube, 0, -.10f, .10f, .32f, .64f, .34f,
                new Color32(168, 98, 54, 255), 45);
            scaleBeam = Root("Seesaw beam", x, y, size);
            Piece(scaleBeam, PrimitiveType.Cube, 0, 0, 0, 2.55f, .18f, .43f, new Color32(224, 163, 98, 255));
        }

        internal void TipSeesaw(bool leftIsHeavier, bool animate)
        {
            if (scaleBeam == null) return;
            scaleBeam.Tilt = leftIsHeavier ? 10 : -10;
            if (!animate) scaleBeam.Root.localRotation = Quaternion.Euler(0, 0, scaleBeam.Tilt);
        }

        internal void Companion(bool panda, bool idleMotion)
        {
            breathe = idleMotion;
            if (panda) Panda(.155f, .32f);
            else Mori(.155f, .32f);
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
                Piece(mascot, PrimitiveType.Sphere, side * .22f, .44f, -.37f, .22f, .26f, .12f, cream);
                Piece(mascot, PrimitiveType.Sphere, side * .22f, .44f, -.44f, .14f, .18f, .09f, brown);
                Piece(mascot, PrimitiveType.Sphere, side * .22f - .027f, .48f, -.48f, .045f, .046f, .036f, Color.white);
                Piece(mascot, PrimitiveType.Sphere, side * .19f, -.72f, -.11f, .29f, .26f, .34f, brown);
                Piece(mascot, PrimitiveType.Sphere, side * .38f, -.20f, -.05f, .54f, .22f, .26f, fox, side * 25);
            }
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
                Piece(mascot, PrimitiveType.Sphere, side * .23f, .43f, -.43f, .17f, .20f, .10f, cream);
                Piece(mascot, PrimitiveType.Sphere, side * .23f, .43f, -.47f, .105f, .13f, .07f, brown);
                Piece(mascot, PrimitiveType.Sphere, side * .23f - .021f, .45f, -.504f, .04f, .04f, .026f, Color.white);
                Piece(mascot, PrimitiveType.Sphere, side * .20f, -.69f, -.13f, .33f, .29f, .33f, blue);
                Piece(mascot, PrimitiveType.Sphere, side * .39f, -.19f, -.12f, .39f, .24f, .30f, blue, side * 24);
            }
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
                if (toys[i] == mascot) continue;
                toys[i].Root.gameObject.SetActive(false);
                Destroy(toys[i].Root.gameObject);
                toys.RemoveAt(i);
            }
            scaleBeam = null;
        }

        internal void Tap(Toy toy)
        {
            if (toy != null) toy.Angle = 24;
        }

        internal void Celebrate() => celebration = 0;

        private void LateUpdate()
        {
            if (stageCamera == null) return;
            var view = Screen.safeArea;
            if (!Mathf.Approximately(lastAspect, Mathf.Max(1, view.width) / Mathf.Max(1, view.height))) Resize();
            // Android can release render textures while the app is in the background.
            if (target != null && !target.IsCreated() && Time.unscaledTime >= nextTargetRecovery)
            {
                nextTargetRecovery = Time.unscaledTime + 1f;
                if (target.Create()) stageCamera.targetTexture = target;
            }
            float dt = Time.unscaledDeltaTime;
            foreach (Toy toy in toys)
            {
                if (toy.Angle <= 0 && toy.Tilt == 0) continue;
                toy.Angle = Mathf.MoveTowards(toy.Angle, 0, 132 * dt);
                float tilt = Mathf.LerpAngle(toy.Root.localEulerAngles.z, toy.Tilt, Mathf.Min(1, dt * 8));
                toy.Root.localRotation = Quaternion.Euler(0, toy.Angle, tilt);
            }
            if (celebration >= 0 && mascot != null)
            {
                celebration += dt;
                Position(mascot);
                if (celebration < .60f)
                    mascot.Root.localPosition += Vector3.up * Mathf.Sin(Mathf.PI * celebration / .60f) * .42f;
                else celebration = -1;
            }
            if (mascot != null && breathe)
            {
                float stretch = Mathf.Sin(Time.unscaledTime * (2 * Mathf.PI / 2.4f)) * .017f;
                mascot.Root.localScale = new Vector3(1 - stretch * .30f, 1 + stretch, 1) * CompanionSize;
            }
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
        }
    }
}
