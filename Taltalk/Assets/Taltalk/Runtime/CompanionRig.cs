using System.Collections.Generic;
using Taltalk.Core;
using UnityEngine;

namespace Taltalk
{
    internal sealed partial class ToyStage
    {
        private sealed class CompanionActor
        {
            internal Toy Body;
            internal Transform Head, Tail, Jaw;
            internal readonly Transform[] Eyes = new Transform[2];
            internal readonly Transform[] Arms = new Transform[2];
            internal readonly Transform[] Feet = new Transform[2];
            internal readonly Transform[] Ears = new Transform[2];
            internal float Age, Phase, Size, CheerHeight;
            internal float Nod = -1, Cheer = -1, Guide = -1;
            internal Vector2 Look, Gaze;
            internal bool Motion, Welcome;
        }

        private static readonly Color32 FoxCoat = new Color32(249, 139, 59, 255);
        private static readonly Color32 PlushCream = new Color32(255, 234, 199, 255);
        private static readonly Color32 FurBlue = new Color32(72, 125, 186, 255);
        private static readonly Color32 Cocoa = new Color32(69, 40, 28, 255);
        private static readonly Color32 Satchel = new Color32(174, 108, 58, 255);
        private readonly List<CompanionActor> companions = new List<CompanionActor>(2);
        private Mesh foxHead, foxEar, foxTail, littleLeaf, headRibbon, brow, smileMesh;

        private static Transform Joint(string name, Transform parent, Vector3 position)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = position;
            return pivot;
        }

        internal void Companion(bool panda, bool animate, float x = .164f, float y = .365f, float size = 1.85f,
            bool welcome = false, float cheerHeight = 1.02f, bool showFooting = true)
        {
            var body = Root(panda ? "Panda" : "Mori", x, y, size);
            body.KeepOnRefresh = true;
            var actor = new CompanionActor
                { Body = body, Size = size, CheerHeight = cheerHeight, Motion = animate, Welcome = welcome, Phase = companions.Count * 1.7f };
            if (welcome && !animate)
                actor.Body.Root.localRotation = Quaternion.Euler(-2, 0, 0);
            companions.Add(actor);
            if (showFooting)
            {
                var footing = Root("Companion footing", x, y, size);
                footing.KeepOnRefresh = true;
                if (landscapes != null)
                {
                    var baseColor = landscape == Landscape.Clouds ? new Color32(181, 213, 230, 255) : new Color32(145, 165, 84, 255);
                    Piece(footing, PrimitiveType.Cylinder, 0, -.978f, .29f, 1.72f, .184f, 1.32f, baseColor);
                    Piece(footing, PrimitiveType.Cylinder, 0, -.816f, .29f, 1.74f, .042f, 1.34f, Color.Lerp(baseColor, Color.white, .14f));
                    BakeRigidPieces(footing.Root);
                }
                GroundShadow(footing, -.77f);
            }

            Color32 coat = panda ? FurBlue : FoxCoat;
            Piece(body, PrimitiveType.Sphere, 0, -.262f, .045f, .68f, .89f, .54f, coat);
            Piece(body, PrimitiveType.Sphere, .01f, -.251f, -.172f, .496f, .64f, .21f, PlushCream);
            if (!panda) AddFoxTail(actor);
            foreach (int side in new[] { -1, 1 })
            {
                var ankle = Joint("Step pivot", body.Root, new Vector3(side * .176f, -.53f, -.018f));
                actor.Feet[side < 0 ? 0 : 1] = ankle;
                var leg = new Toy { Root = ankle };
                Piece(leg, PrimitiveType.Sphere, 0, -.108f, 0, .248f, .30f, .27f, coat, -side * 9f);
                Piece(leg, PrimitiveType.Sphere, side * .020f, -.174f, -.106f, .278f, .161f, .337f, panda ? FurBlue : Cocoa);
                AddArm(actor, side, coat, panda ? FurBlue : Cocoa);
                if (welcome && !animate) actor.Arms[side < 0 ? 0 : 1].localRotation = Quaternion.Euler(0, 0, side * 55f);
            }
            AddSatchel(body);

            actor.Head = Joint("Head pivot", body.Root, new Vector3(0, .202f, -.025f));
            var head = new Toy { Root = actor.Head };
            if (panda) Piece(head, PrimitiveType.Sphere, 0, .192f, .015f, 1.10f, .83f, .74f, PlushCream);
            else
            {
                foxHead ??= SoftLoft("Mori sculpted head", .75f, -1,
                    new Vector4(0, -.189f, -.094f, .001f), new Vector4(0, -.110f, -.102f, .295f),
                    new Vector4(0, .013f, -.013f, .525f), new Vector4(0, .171f, .002f, .545f),
                    new Vector4(0, .348f, .014f, .482f), new Vector4(0, .484f, .030f, .343f),
                    new Vector4(0, .564f, .045f, .173f), new Vector4(0, .602f, .053f, .001f));
                Model(head, "Sculpted fox face", foxHead, FoxCoat);
            }
            foreach (int side in new[] { -1, 1 })
            {
                if (panda)
                {
                    Piece(head, PrimitiveType.Sphere, side * .40f, .529f, .063f, .319f, .328f, .284f, FurBlue);
                    Piece(head, PrimitiveType.Sphere, side * .405f, .532f, -.054f, .186f, .199f, .092f,
                        new Color32(53, 91, 148, 255));
                    Piece(head, PrimitiveType.Sphere, side * .236f, .175f, -.313f, .334f, .332f, .185f, FurBlue, side * 13);
                }
                else actor.Ears[side < 0 ? 0 : 1] = AddFoxEar(head, side);

                Piece(head, PrimitiveType.Sphere, side * .247f, .022f, -.271f, .535f, .312f, .361f, PlushCream, side * 10);
                Piece(head, PrimitiveType.Sphere, side * .353f, .034f, -.413f, .110f, .052f, .013f,
                    new Color32(250, 167, 143, 255), side * 12);
                AddEye(actor, head, side);
                var arch = Model(head, "Soft eyebrow", Brow(), panda ? FurBlue : Cocoa);
                arch.localPosition = new Vector3(side * .206f, .334f, -.321f);
                arch.localRotation = Quaternion.Euler(0, side * -19f, side * -4f);
            }
            // One curved opening sits on the cream muzzle and keeps the same smile at rest.
            Piece(head, PrimitiveType.Sphere, 0, -.066f, -.398f, .279f, .165f, .174f, PlushCream);
            actor.Jaw = Joint("Speech smile", head.Root, new Vector3(0, -.041f, -.487f));
            smileMesh ??= BuildSmile();
            Model(new Toy { Root = actor.Jaw }, "Mouth opening", smileMesh, new Color32(87, 42, 44, 255));
            actor.Jaw.localScale = new Vector3(1, .36f, 1);
            Piece(head, PrimitiveType.Sphere, -.076f, .030f, -.407f, .218f, .137f, .162f, PlushCream, -10);
            Piece(head, PrimitiveType.Sphere, .076f, .030f, -.407f, .218f, .137f, .162f, PlushCream, 10);
            Piece(head, PrimitiveType.Sphere, 0, .071f, -.489f, .163f, .096f, .097f, Cocoa);
            Piece(head, PrimitiveType.Sphere, -.025f, .089f, -.532f, .056f, .018f, .01f,
                new Color32(158, 101, 76, 255), 13);

            if (!panda) AddHeadband(head);
            var leaf = Model(head, "Explorer leaf", Leaf(), new Color32(111, 168, 57, 255));
            leaf.localPosition = panda ? new Vector3(-.29f, .464f, -.204f) : new Vector3(.268f, .438f, -.302f);
            leaf.localRotation = Quaternion.Euler(12, -9, panda ? 46 : -31);
            BakeRigidPieces(body.Root);
        }

        private static Mesh BuildSmile()
        {
            const int outline = 32;
            var vertices = new Vector3[outline + 1];
            var triangles = new int[outline * 3];
            vertices[0] = new Vector3(0, -.034f, 0);
            for (int i = 0; i < outline; i++)
            {
                float angle = i * 2 * Mathf.PI / outline;
                float x = Mathf.Cos(angle);
                float y = Mathf.Sin(angle);
                vertices[i + 1] = new Vector3(.104f * x, y * (y > 0 ? .018f : .087f), .032f * x * x);
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = (i + 1) % outline + 1;
                triangles[i * 3 + 2] = i + 1;
            }
            var mesh = new Mesh { name = "Curved smile", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            return mesh;
        }

        private void AddArm(CompanionActor actor, int side, Color32 coat, Color32 paws)
        {
            var pivot = Joint("Shoulder pivot", actor.Body.Root, new Vector3(side * .266f, -.105f, -.048f));
            actor.Arms[side < 0 ? 0 : 1] = pivot;
            var arm = new Toy { Root = pivot };
            Piece(arm, PrimitiveType.Sphere, side * .119f, -.102f, -.015f, .405f, .212f, .238f, coat, side * -29);
            Piece(arm, PrimitiveType.Sphere, side * .264f, -.175f, -.106f, .211f, .187f, .159f, paws);
            var pad = new Color32(239, 163, 128, 255);
            Piece(arm, PrimitiveType.Sphere, side * .264f, -.185f, -.183f, .105f, .059f, .015f, pad);
            for (int toe = -1; toe <= 1; toe++)
                Piece(arm, PrimitiveType.Sphere, side * .264f + toe * .044f, -.142f, -.178f, .030f, .027f, .013f, pad);
        }

        private void AddEye(CompanionActor actor, Toy head, int side)
        {
            var pivot = Joint("Blink pivot", head.Root, new Vector3(side * .214f, .181f, -.38f));
            actor.Eyes[side < 0 ? 0 : 1] = pivot;
            var eye = new Toy { Root = pivot };
            Piece(eye, PrimitiveType.Sphere, 0, 0, 0, .266f, .309f, .128f, Cocoa, side * 5);
            Piece(eye, PrimitiveType.Sphere, 0, -.005f, -.037f, .234f, .276f, .117f, new Color32(255, 250, 233, 255));
            Piece(eye, PrimitiveType.Sphere, .012f, -.018f, -.091f, .177f, .207f, .082f,
                new Color32(122, 72, 40, 255));
            Piece(eye, PrimitiveType.Sphere, .012f, -.007f, -.125f, .132f, .167f, .045f, new Color32(43, 27, 23, 255));
            Piece(eye, PrimitiveType.Sphere, -.026f, .047f, -.148f, .064f, .063f, .013f, Color.white);
            Piece(eye, PrimitiveType.Sphere, .050f, -.052f, -.145f, .028f, .03f, .014f, Color.white);
        }

        private void AddSatchel(Toy body)
        {
            Piece(body, PrimitiveType.Cube, .058f, -.229f, -.268f, .072f, .624f, .034f, Satchel, -43f);
            var bag = Piece(body, PrimitiveType.Cube, -.207f, -.456f, -.279f, .316f, .278f, .169f, Satchel, -12f);
            bag.localRotation = Quaternion.Euler(0, 10f, -12f);
            Piece(body, PrimitiveType.Cube, -.205f, -.399f, -.363f, .292f, .139f, .057f,
                new Color32(208, 147, 87, 255), -12f);
            Piece(body, PrimitiveType.Sphere, -.19f, -.441f, -.395f, .065f, .068f, .034f, TrainGold);
        }

        private Transform AddFoxEar(Toy head, int side)
        {
            foxEar ??= SoftLoft("Sculpted fox ear", .59f, -1,
                new Vector4(0, .00f, 0, .140f), new Vector4(.015f, .108f, .008f, .181f),
                new Vector4(.044f, .250f, .015f, .135f), new Vector4(.075f, .400f, .028f, .074f),
                new Vector4(.077f, .505f, .036f, .002f));
            var pivot = Joint("Fox ear", head.Root, new Vector3(side * .369f, .378f, .044f));
            pivot.localRotation = Quaternion.Euler(0, side * 8f, side * -17f);
            var ear = new Toy { Root = pivot };
            Model(ear, "Ear coat", foxEar, new Color32(224, 112, 48, 255));
            var inner = Model(ear, "Ear lining", foxEar, new Color32(249, 168, 137, 255));
            inner.localPosition = new Vector3(.016f, .064f, -.069f);
            inner.localScale = new Vector3(.64f, .78f, .36f);
            return pivot;
        }

        private void AddFoxTail(CompanionActor actor)
        {
            foxTail ??= SoftLoft("Flowing fanned tail", .66f, .65f,
                new Vector4(0, 0, 0, .108f), new Vector4(-.23f, -.11f, .028f, .169f),
                new Vector4(-.48f, -.056f, .027f, .255f), new Vector4(-.654f, .123f, .006f, .247f),
                new Vector4(-.78f, .291f, -.036f, .165f), new Vector4(-.926f, .378f, -.075f, .002f));
            actor.Tail = Joint("Tail pivot", actor.Body.Root, new Vector3(-.197f, -.448f, .229f));
            var tail = Model(new Toy { Root = actor.Tail }, "Fox tail mesh", foxTail, FoxCoat);
            tail.GetComponent<Renderer>().sharedMaterials = new[] { Paint(FoxCoat), Paint(PlushCream) };
        }

        private void AddHeadband(Toy head)
        {
            headRibbon ??= SoftLoft("Curved explorer strap", .84f, -1,
                new Vector4(-.488f, .343f, -.140f, .028f), new Vector4(-.286f, .427f, -.246f, .029f),
                new Vector4(-.043f, .464f, -.286f, .028f), new Vector4(.216f, .448f, -.265f, .029f),
                new Vector4(.449f, .353f, -.165f, .027f));
            Model(head, "Leather headband", headRibbon, Satchel);
            for (int i = 0; i < 14; i++)
            {
                float x = -.447f + i * .065f;
                float arched = 1f - Mathf.Pow((x + .045f) / .515f, 2);
                Piece(head, PrimitiveType.Sphere, x, .35f + .109f * arched, -.153f - .126f * arched,
                    .10f, .046f, .040f, i % 2 == 0 ? new Color32(192, 127, 69, 255) : Satchel, -23);
            }
        }

        private Mesh Leaf() => littleLeaf ??= SoftLoft("Shaped green leaf", .19f, -1,
            new Vector4(0, 0, 0, .008f), new Vector4(.022f, .115f, -.011f, .075f),
            new Vector4(.043f, .208f, .018f, .068f), new Vector4(.085f, .301f, .062f, .001f));

        private Mesh Brow() => brow ??= SoftLoft("Soft curved eyebrow", .66f, -1,
            new Vector4(-.080f, 0, .013f, .011f), new Vector4(-.012f, .024f, 0, .021f),
            new Vector4(.055f, .019f, .012f, .016f), new Vector4(.083f, .003f, .026f, .002f));

        private static Mesh SoftLoft(string title, float thickness, float secondColor, params Vector4[] profile)
        {
            const int around = 24;
            const int samplesPerBand = 8;
            int steps = (profile.Length - 1) * samplesPerBand;
            int end = steps * around;
            var vertices = new Vector3[(steps + 1) * around + 2];
            var near = new List<int>(steps * around * 6);
            var tip = new List<int>();
            Vector4 Value(float t)
            {
                int band = Mathf.Min(profile.Length - 2, (int)t);
                float u = Mathf.Clamp01(t - band);
                Vector4 a = profile[Mathf.Max(0, band - 1)], b = profile[band], c = profile[band + 1], d = profile[Mathf.Min(band + 2, profile.Length - 1)];
                return .5f * ((2 * b) + (-a + c) * u + (2 * a - 5 * b + 4 * c - d) * (u * u)
                    + (-a + 3 * b - 3 * c + d) * (u * u * u));
            }
            for (int row = 0; row <= steps; row++)
            {
                float t = row / (float)samplesPerBand;
                Vector4 point = Value(t);
                Vector4 delta = Value(t + .04f) - Value(t - .04f);
                var side = new Vector3(delta.y, -delta.x, 0).normalized * Mathf.Max(.001f, point.w);
                Vector3 across = Vector3.forward * (side.magnitude * thickness);
                for (int col = 0; col < around; col++)
                {
                    float angle = col * 2 * Mathf.PI / around;
                    int i = row * around + col;
                    vertices[i] = new Vector3(point.x, point.y, point.z) + side * Mathf.Cos(angle) + across * Mathf.Sin(angle);
                    if (row == steps) continue;
                    int next = row * around + (col + 1) % around;
                    var triangles = secondColor > 0 && (float)row / steps >= secondColor ? tip : near;
                    triangles.Add(i); triangles.Add(i + around); triangles.Add(next);
                    triangles.Add(next); triangles.Add(i + around); triangles.Add(next + around);
                }
            }
            int startCap = vertices.Length - 2, endCap = vertices.Length - 1;
            vertices[startCap] = (Vector3)profile[0];
            vertices[endCap] = (Vector3)profile[profile.Length - 1];
            var endTriangles = tip.Count == 0 ? near : tip;
            for (int col = 0; col < around; col++)
            {
                int next = (col + 1) % around;
                near.Add(startCap); near.Add(col); near.Add(next);
                endTriangles.Add(endCap); endTriangles.Add(end + next); endTriangles.Add(end + col);
            }
            var mesh = new Mesh { name = title, vertices = vertices, subMeshCount = tip.Count == 0 ? 1 : 2 };
            mesh.SetTriangles(near, 0);
            if (tip.Count != 0) mesh.SetTriangles(tip, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(tip.Count != 0);
            return mesh;
        }

        internal void ReactToProgress()
        {
            foreach (var actor in companions)
                if (actor.Nod < 0 || actor.Nod >= .49f) actor.Nod = 0;
        }

        internal void Celebrate()
        {
            foreach (var actor in companions)
            {
                actor.Cheer = 0;
                if (actor.Motion) CheerConfetti(actor.Body.Position + Vector2.up * .15f);
            }
        }

        internal void PointAt(RectTransform target)
        {
            var view = pageSpace;
            var where = (Vector2)view.InverseTransformPoint(target.TransformPoint(target.rect.center));
            var location = Rect.PointToNormalized(view.rect, where);
            foreach (var actor in companions)
            {
                actor.Look = location - actor.Body.Position;
                if (actor.Guide < 0 || actor.Guide >= 1.25f) actor.Guide = 0;
            }
        }

        private void AnimateCompanion(float delta)
        {
            delta = Mathf.Min(delta, .05f);
            foreach (var actor in companions)
            {
                if (!actor.Motion) continue;
                actor.Age += delta;
                float age = actor.Age + actor.Phase;
                float breath = Mathf.Sin(age * 1.72f);
                float waveAge = Mathf.Repeat(age, 4.2f) - .12f;
                float wave = Gesture(waveAge, 1.54f);
                float welcome = actor.Welcome ? 24 + 35 * wave : 0;
                float nod = Gesture(actor.Nod, .49f);
                float anticipation = Gesture(actor.Cheer, .22f);
                float cheer = Gesture(actor.Cheer - .20f, .69f);
                float settle = Gesture(actor.Cheer - .80f, .22f);
                float point = Gesture(actor.Guide, 1.25f);
                float speech = narration != null ? narration.SpeechLevel : 0;
                if (actor.Nod >= 0) actor.Nod += delta;
                if (actor.Cheer >= 0) actor.Cheer += delta;
                if (actor.Guide >= 0) actor.Guide += delta;
                float blink = Mathf.Repeat(age + .54f, 4.1f);
                float eyes = blink < .18f ? 1 - .94f * Mathf.Sin(blink * Mathf.PI / .18f) : 1;
                float arrive = Mathf.SmoothStep(0, 1, Mathf.Clamp01(actor.Age / .62f));
                float enterStep = Gesture(actor.Age, .62f) * Mathf.Sin(actor.Age * 13f);
                actor.Gaze = Vector2.Lerp(actor.Gaze, actor.Look, 1 - Mathf.Exp(-10 * delta));
                float turn = point * Mathf.Clamp(actor.Gaze.x * 55f, -22f, 22f);
                float reach = Mathf.Clamp(36f + actor.Gaze.y * 77f, 13f, 56f) * point;
                float rightWeight = Mathf.InverseLerp(-.08f, .08f, actor.Gaze.x);
                float leftReach = reach * (1 - rightWeight);
                float rightReach = reach * rightWeight;

                Position(actor.Body);
                var root = actor.Body.Root;
                root.localPosition += new Vector3(-.36f * (1 - arrive),
                    .042f * breath + actor.CheerHeight * cheer + .06f * Mathf.Abs(enterStep) - .10f * anticipation, 0);
                root.localScale = new Vector3(1 + .018f * breath + .078f * anticipation,
                    1 - .015f * breath + .071f * cheer - .11f * anticipation - .066f * settle, 1) * actor.Size;
                root.localRotation = Quaternion.Euler(-2, -8 + 11 * Mathf.Sin(age * 1.36f) - 9 * nod - turn * .45f,
                    3 * breath - 12 * cheer + 4 * enterStep);
                actor.Head.localRotation = Quaternion.Euler(2 * breath + 14 * nod - 7 * cheer,
                    -8 * nod - turn * .68f, 5 * breath - 7 * cheer);
                actor.Jaw.localScale = new Vector3(1 - .035f * speech, .36f + .55f * speech + .12f * cheer, 1);
                actor.Eyes[0].localScale = actor.Eyes[1].localScale = new Vector3(1, eyes, 1);
                actor.Arms[0].localRotation = Quaternion.Euler(0, -16 * cheer - leftReach * .38f,
                    -welcome - 6 * breath - 67 * cheer - leftReach);
                actor.Arms[1].localRotation = Quaternion.Euler(0, -19 * nod + rightReach * .38f,
                    (actor.Welcome ? 24 : 0) + 11 * breath + 63 * wave * (1 - point) +
                    12 * wave * Mathf.Sin(waveAge * 11f) + 31 * nod + 74 * cheer + rightReach);
                actor.Feet[0].localRotation = Quaternion.Euler(22 * cheer - 24 * enterStep, 0, 12 * cheer);
                actor.Feet[1].localRotation = Quaternion.Euler(-38 * cheer + 24 * enterStep, 0, -15 * cheer);
                if (actor.Tail != null)
                {
                    actor.Tail.localRotation = Quaternion.Euler(0, 13 * Mathf.Sin(age * 3.3f), 6 * breath - 14 * cheer);
                    float twitch = Gesture(Mathf.Repeat(age + 1.4f, 5.3f), .6f);
                    actor.Ears[0].localRotation = Quaternion.Euler(-6 * cheer, -8, 17 + 6 * twitch - 5 * nod);
                    actor.Ears[1].localRotation = Quaternion.Euler(-9 * cheer, 8, -17 - 6 * wave + 7 * point);
                }
            }
        }

        private static float Gesture(float seconds, float duration)
        {
            if (seconds < 0 || seconds >= duration) return 0;
            float arc = Mathf.Sin(seconds * Mathf.PI / duration);
            return arc * arc;
        }

        private void ReleaseCompanionMeshes()
        {
            foreach (Mesh mesh in new[] { foxHead, foxEar, foxTail, littleLeaf, headRibbon, brow, smileMesh })
                if (mesh != null) Destroy(mesh);
        }
    }
}
