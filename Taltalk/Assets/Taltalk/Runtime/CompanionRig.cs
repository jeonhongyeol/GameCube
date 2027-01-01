using System.Collections.Generic;
using Taltalk.Core;
using UnityEngine;

namespace Taltalk
{
    internal sealed partial class ToyStage
    {
        private sealed class CompanionActor
        {
            internal Toy Body, Pedestal;
            internal Transform Head, Tail, Jaw, Pouch;
            internal Vector3 MouthRest;
            internal readonly Transform[] Eyes = new Transform[2];
            internal readonly Transform[] Pupils = new Transform[2];
            internal readonly Transform[] Arms = new Transform[2];
            internal readonly Transform[] Feet = new Transform[2];
            internal readonly Transform[] Ears = new Transform[2];
            internal float Age, Phase, Size, DesignSize, CheerHeight;
            internal float Nod = -1, Cheer = -1, Guide = -1, Thinking = -1;
            internal Vector2 Look, Gaze;
            internal bool Motion, Welcome;
        }

        private static readonly Color32 FoxCoat = new Color32(249, 139, 59, 255);
        private static readonly Color32 PlushCream = new Color32(255, 234, 199, 255);
        private static readonly Color32 FurBlue = new Color32(72, 125, 186, 255);
        private static readonly Color32 Cocoa = new Color32(69, 40, 28, 255);
        private static readonly Color32 Satchel = new Color32(174, 108, 58, 255);
        private readonly List<CompanionActor> companions = new List<CompanionActor>(2);
        private static readonly Color32 SmileOutline = new Color32(84, 41, 29, 255);
        private static readonly Color32 TonguePink = new Color32(232, 118, 102, 255);
        private static readonly Color32 MouthCave = new Color32(96, 36, 32, 255);
        private Mesh foxHead, foxEar, foxTuft, foxTail, littleLeaf, headRibbon, brow, upperLip, smileMesh;

        private static Transform Joint(string name, Transform parent, Vector3 position)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = position;
            return pivot;
        }

        internal void Companion(bool panda, bool animate, float x = .164f, float y = .365f, float size = 1.85f,
            bool welcome = false, float cheerHeight = 1.02f)
        {
            var body = Root(panda ? "Panda" : "Mori", x, y, size);
            body.KeepOnRefresh = true;
            body.StageDepth = StageLandscape.CompanionDepth;
            body.BaseSize = size;
            Position(body);
            var actor = new CompanionActor
                { Body = body, DesignSize = size, CheerHeight = cheerHeight, Motion = animate, Welcome = welcome, Phase = companions.Count * 1.7f };
            if (welcome && !animate)
                actor.Body.Root.localRotation = Quaternion.Euler(-2, 0, 0);
            companions.Add(actor);
            var pedestal = Root("Companion pedestal", x, y, size);
            pedestal.KeepOnRefresh = true;
            pedestal.StageDepth = StageLandscape.CompanionDepth;
            actor.Pedestal = pedestal;
            FitCompanion(actor);
            if (skyShape != null)
            {
                var baseColor = landscape == Landscape.Clouds ? new Color32(181, 213, 230, 255) : new Color32(145, 165, 84, 255);
                Piece(pedestal, PrimitiveType.Cylinder, 0, -.978f, 0, 1.62f, .184f, 1.04f, baseColor);
                Piece(pedestal, PrimitiveType.Cylinder, 0, -.816f, 0, 1.64f, .042f, 1.06f, Color.Lerp(baseColor, Color.white, .14f));
                BakeRigidPieces(pedestal.Root);
            }
            GroundShadow(pedestal, -.77f);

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
            actor.Pouch = AddSatchel(body);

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
                foxTuft ??= SoftLoft("Mori forehead tuft", .65f, -1,
                    new Vector4(0, 0, 0, .055f), new Vector4(.018f, .055f, -.005f, .048f),
                    new Vector4(.038f, .112f, -.010f, .026f), new Vector4(.050f, .155f, -.012f, .002f));
                var mainTuft = Model(head, "Forehead tuft", foxTuft, FoxCoat);
                mainTuft.localPosition = new Vector3(-.02f, .53f, -.06f);
                mainTuft.localScale = new Vector3(1.20f, 1.15f, 1.05f);
                mainTuft.localRotation = Quaternion.Euler(10f, 0, 10f);
                var sideTuft = Model(head, "Side tuft", foxTuft, new Color32(240, 126, 52, 255));
                sideTuft.localPosition = new Vector3(.04f, .52f, -.08f);
                sideTuft.localScale = new Vector3(.98f, .98f, .98f);
                sideTuft.localRotation = Quaternion.Euler(14f, 0, -20f);
            }
            foreach (int side in new[] { -1, 1 })
            {
                if (panda)
                {
                    var ear = Joint("Panda ear", head.Root, new Vector3(side * .40f, .529f, .063f));
                    actor.Ears[side < 0 ? 0 : 1] = ear;
                    var plush = new Toy { Root = ear };
                    Piece(plush, PrimitiveType.Sphere, 0, 0, 0, .319f, .328f, .284f, FurBlue);
                    Piece(plush, PrimitiveType.Sphere, side * .005f, .003f, -.117f, .186f, .199f, .092f,
                        new Color32(53, 91, 148, 255));
                    Piece(head, PrimitiveType.Sphere, side * .236f, .175f, -.313f, .334f, .332f, .185f, FurBlue, side * 13);
                }
                else actor.Ears[side < 0 ? 0 : 1] = AddFoxEar(head, side);

                Piece(head, PrimitiveType.Sphere, side * .247f, .022f, -.271f, .535f, .312f, .361f, PlushCream, side * 10);
                var blush = Piece(head, PrimitiveType.Sphere, side * .348f, .024f, -.432f, .126f, .068f, .034f,
                    new Color32(249, 162, 138, 255), side * 12);
                blush.localRotation = Quaternion.Euler(0, side * -24f, side * 12f);
                AddEye(actor, head, side);
                var arch = Model(head, "Soft eyebrow", Brow(), panda ? FurBlue : Cocoa);
                arch.localPosition = new Vector3(side * .206f, .334f, -.321f);
                arch.localRotation = Quaternion.Euler(0, side * -19f, side * -4f);
            }
            // Keep the cream chin and muzzle puffs cleanly behind the mouth plane (z <= -0.457) so they never clip into the smile cavity.
            Piece(head, PrimitiveType.Sphere, 0, -.108f, -.362f, .295f, .148f, .136f, PlushCream);
            AddMouth(actor, head, panda);
            Piece(head, PrimitiveType.Sphere, -.072f, .042f, -.392f, .184f, .104f, .130f, PlushCream, -10);
            Piece(head, PrimitiveType.Sphere, .072f, .042f, -.392f, .184f, .104f, .130f, PlushCream, 10);
            Piece(head, PrimitiveType.Sphere, 0, .092f, -.464f, .144f, .070f, .080f, Cocoa);
            Piece(head, PrimitiveType.Sphere, -.022f, .104f, -.502f, .044f, .016f, .012f,
                new Color32(168, 108, 82, 255), 13);
            Piece(head, PrimitiveType.Sphere, 0, .036f, -.474f, .014f, .060f, .014f, SmileOutline);

            if (!panda) AddHeadband(head);
            var leaf = Model(head, "Explorer leaf", Leaf(), new Color32(111, 168, 57, 255));
            leaf.localPosition = panda ? new Vector3(-.29f, .464f, -.204f) : new Vector3(.268f, .438f, -.302f);
            leaf.localRotation = Quaternion.Euler(12, -9, panda ? 46 : -31);
            BakeRigidPieces(body.Root);
            foreach (var surface in body.Root.GetComponentsInChildren<MeshRenderer>())
                if (surface.enabled && surface.sharedMaterial == VertexPaint)
                    surface.sharedMaterial = CoatPaint;
            PoseMouth(actor, 0f);
        }

        private void FitCompanion(CompanionActor actor)
        {
            // Reserve the picture/answer lane to the right, including on 4:3 tablets.
            actor.Size = landscapes == null ? actor.DesignSize : Mathf.Min(actor.DesignSize, 1.10f * lastAspect);
            actor.Body.BaseSize = actor.Pedestal.BaseSize = actor.Size;
            Position(actor.Body);
            Position(actor.Pedestal);
        }

        private void AddMouth(CompanionActor actor, Toy head, bool panda)
        {
            var mouth = Joint("Mouth", head.Root, new Vector3(0, panda ? -.010f : -.014f, -.492f));
            mouth.localScale = Vector3.one * (panda ? .88f : .96f);
            var face = new Toy { Root = mouth };
            upperLip ??= UpperSmileRim();
            Model(face, "Upper lip", upperLip, SmileOutline);

            actor.Jaw = Joint("Speech smile", mouth, Vector3.zero);
            actor.MouthRest = actor.Jaw.localPosition;
            var jaw = new Toy { Root = actor.Jaw };
            smileMesh ??= SmileFill();
            Model(jaw, "Mouth opening", smileMesh, MouthCave);
            Piece(jaw, PrimitiveType.Sphere, 0, -.058f, -.007f, .112f, .048f, .016f, TonguePink);
        }

        private static void PoseMouth(CompanionActor actor, float open)
        {
            float clamped = Mathf.Clamp01(open);
            bool visible = clamped > .04f;
            if (actor.Jaw.gameObject.activeSelf != visible) actor.Jaw.gameObject.SetActive(visible);
            if (!visible) return;
            actor.Jaw.localPosition = actor.MouthRest;
            actor.Jaw.localRotation = Quaternion.identity;
            actor.Jaw.localScale = new Vector3(.88f + .12f * clamped, .24f + .76f * clamped, 1);
        }

        private static Mesh UpperSmileRim()
        {
            const int steps = 40;
            const float halfWidth = .118f;
            var vertices = new Vector3[(steps + 1) * 2];
            var normals = new Vector3[vertices.Length];
            var triangles = new int[steps * 6];
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float u = 2f * t - 1f;
                float x = u * halfWidth;
                float yCenter = .026f * u * u;
                float halfThick = .0085f * (.42f + .58f * Mathf.Sin(t * Mathf.PI));
                float z = -.012f + .010f * u * u;
                vertices[i * 2] = new Vector3(x, yCenter + halfThick, z - .001f);
                vertices[i * 2 + 1] = new Vector3(x, yCenter - halfThick, z + .001f);
                normals[i * 2] = new Vector3(u * .2f, .2f, -1f).normalized;
                normals[i * 2 + 1] = new Vector3(u * .2f, -.2f, -1f).normalized;
            }
            for (int i = 0; i < steps; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3, at = i * 6;
                // Clockwise facing -Z camera: top-left -> top-right -> bottom-right, top-left -> bottom-right -> bottom-left.
                triangles[at] = a;
                triangles[at + 1] = c;
                triangles[at + 2] = d;
                triangles[at + 3] = a;
                triangles[at + 4] = d;
                triangles[at + 5] = b;
            }
            var mesh = new Mesh { name = "Upper smile rim" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh SmileFill()
        {
            const int outline = 56;
            var vertices = new Vector3[outline + 1];
            var normals = new Vector3[vertices.Length];
            var triangles = new int[outline * 3];
            vertices[0] = new Vector3(0, -.036f, -.005f);
            normals[0] = Vector3.back;
            for (int i = 0; i < outline; i++)
            {
                float angle = i * 2 * Mathf.PI / outline;
                float cx = Mathf.Cos(angle);
                float sy = Mathf.Sin(angle);
                float x = sy >= 0 ? .106f * cx : .106f * cx * (1f - .12f * -sy);
                float y = sy >= 0 ? .022f * cx * cx : .022f * cx * cx + .088f * sy;
                float z = -.004f + .010f * cx * cx;
                vertices[i + 1] = new Vector3(x, y, z);
                normals[i + 1] = new Vector3(cx * .15f, sy * .12f, -1f).normalized;
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = (i + 1) % outline + 1;
                triangles[i * 3 + 2] = i + 1;
            }
            var mesh = new Mesh { name = "Smile cave" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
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
            var pivot = Joint("Blink pivot", head.Root, new Vector3(side * .214f, .181f, -.366f));
            actor.Eyes[side < 0 ? 0 : 1] = pivot;
            var eye = new Toy { Root = pivot };
            Piece(eye, PrimitiveType.Sphere, 0, 0, 0, .266f, .309f, .128f, Cocoa, side * 5);
            Piece(eye, PrimitiveType.Sphere, 0, -.005f, -.037f, .234f, .276f, .117f, new Color32(255, 250, 233, 255));
            eye.Root = Joint("Gaze pivot", pivot, Vector3.zero);
            actor.Pupils[side < 0 ? 0 : 1] = eye.Root;
            Piece(eye, PrimitiveType.Sphere, .012f, -.018f, -.091f, .177f, .207f, .082f,
                new Color32(122, 72, 40, 255));
            Piece(eye, PrimitiveType.Sphere, .012f, -.007f, -.125f, .132f, .167f, .045f, new Color32(43, 27, 23, 255));
            Piece(eye, PrimitiveType.Sphere, -.026f, .047f, -.148f, .064f, .063f, .013f, Color.white);
            Piece(eye, PrimitiveType.Sphere, .050f, -.052f, -.145f, .028f, .03f, .014f, Color.white);
        }

        private Transform AddSatchel(Toy body)
        {
            Piece(body, PrimitiveType.Cube, .058f, -.229f, -.268f, .072f, .624f, .034f, Satchel, -43f);
            var pocket = new Toy { Root = Joint("Bag pivot", body.Root, new Vector3(-.153f, -.348f, -.28f)) };
            var bag = Piece(pocket, PrimitiveType.Cube, -.054f, -.108f, .001f, .316f, .278f, .169f, Satchel, -12f);
            bag.localRotation = Quaternion.Euler(0, 10f, -12f);
            Piece(pocket, PrimitiveType.Cube, -.052f, -.051f, -.083f, .292f, .139f, .057f,
                new Color32(208, 147, 87, 255), -12f);
            Piece(pocket, PrimitiveType.Sphere, -.037f, -.093f, -.115f, .065f, .068f, .034f, TrainGold);
            return pocket.Root;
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
            const int around = 36;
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
            friendRig?.Cheer();
            foreach (var actor in companions)
            {
                if (!actor.Motion) continue;
                actor.Cheer = 0;
                actor.Guide = actor.Nod = actor.Thinking = -1;
                SendReward(actor);
            }
        }

        internal void Encourage()
        {
            friendRig?.Encourage();
            foreach (var actor in companions)
                if (actor.Motion && (actor.Thinking < 0 || actor.Thinking > .65f))
                    actor.Thinking = 0;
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
                float waveAge = Mathf.Repeat(age, 3.45f) - .12f;
                float wave = Gesture(waveAge, 1.54f);
                float thinking = Gesture(actor.Thinking, .86f);
                float catching = Gesture(actor.Cheer - .16f, .83f);
                wave *= 1 - Mathf.Max(thinking, catching);
                float welcome = actor.Welcome ? 24 + 35 * wave : 0;
                float nod = Gesture(actor.Nod, .49f);
                float anticipation = Gesture(actor.Cheer, .22f);
                float cheer = Gesture(actor.Cheer - .20f, .69f);
                float settle = Gesture(actor.Cheer - .80f, .22f);
                float point = Gesture(actor.Guide, 1.25f) * (1 - thinking) * (1 - catching);
                float idle = (1 - thinking) * (1 - catching) * (1 - point);
                float glance = Gesture(Mathf.Repeat(age, 8.7f) - 3.3f, 1.78f) * idle;
                float sway = Mathf.Sin(age * 2.15f) * idle * .56f;
                float hop = actor.Welcome ? Gesture(waveAge - 1.75f, .70f) * idle : 0;
                float speech = narration != null ? narration.SpeechLevel : 0;
                if (actor.Nod >= 0) actor.Nod += delta;
                if (actor.Cheer >= 0) actor.Cheer += delta;
                if (actor.Guide >= 0) actor.Guide += delta;
                if (actor.Thinking >= 0) actor.Thinking += delta;
                float blink = Mathf.Repeat(age + .54f, 4.1f);
                float eyes = blink < .18f ? 1 - .94f * Mathf.Sin(blink * Mathf.PI / .18f) : 1;
                float arrive = Mathf.SmoothStep(0, 1, Mathf.Clamp01(actor.Age / .62f));
                float enterStep = Gesture(actor.Age, .62f) * Mathf.Sin(actor.Age * 13f);
                Vector2 focus = actor.Look * point + new Vector2(.45f, .28f) * catching
                    + new Vector2(.14f, .36f) * thinking + new Vector2(.29f, -.07f) * glance;
                actor.Gaze = Vector2.Lerp(actor.Gaze, focus, 1 - Mathf.Exp(-12 * delta));
                float turn = Mathf.Clamp(actor.Gaze.x * 55f, -22f, 22f);
                float reach = Mathf.Clamp(36f + actor.Gaze.y * 77f, 13f, 56f) * point;
                float rightWeight = Mathf.InverseLerp(-.08f, .08f, actor.Gaze.x);
                float leftReach = reach * (1 - rightWeight);
                float rightReach = reach * rightWeight;

                Position(actor.Body);
                var root = actor.Body.Root;
                float perspective = landscapes != null ? root.localScale.y / actor.Size : 1f;
                root.localPosition += new Vector3(-.36f * (1 - arrive) + .092f * sway,
                    .052f * breath + .29f * hop + actor.CheerHeight * cheer + .06f * Mathf.Abs(enterStep) - .10f * anticipation, 0) * perspective;
                root.localScale = new Vector3(1 + .018f * breath + .078f * anticipation,
                    1 - .015f * breath + .071f * cheer - .11f * anticipation - .066f * settle, 1) * (actor.Size * perspective);
                root.localRotation = Quaternion.Euler(-2, -8 + 11 * Mathf.Sin(age * 1.36f) - 9 * nod - turn * .45f,
                    3 * breath - 12 * cheer + 4 * enterStep);
                actor.Head.localRotation = Quaternion.Euler(2 * breath + 14 * nod - 7 * cheer + 18 * actor.Gaze.y,
                    -8 * nod - turn * .68f + 7 * sway, 5 * breath - 7 * cheer + 13 * thinking + 5 * sway);
                actor.Pouch.localRotation = Quaternion.Euler(-7 * cheer, 0, 2.5f * sway + 8 * settle - 6 * hop);
                PoseMouth(actor, .88f * speech + .68f * cheer + .24f * thinking);
                actor.Pupils[0].localPosition = actor.Pupils[1].localPosition =
                    new Vector3(Mathf.Clamp(actor.Gaze.x * .039f, -.018f, .014f),
                        Mathf.Clamp(actor.Gaze.y * .067f, -.018f, .021f), 0);
                actor.Eyes[0].localScale = actor.Eyes[1].localScale = new Vector3(1, eyes, 1);
                actor.Arms[0].localRotation = Quaternion.Euler(0, -16 * cheer - leftReach * .38f,
                    -welcome - 6 * breath - 67 * cheer - leftReach - 76 * thinking);
                actor.Arms[1].localRotation = Quaternion.Euler(0, -19 * nod + rightReach * .38f,
                    (actor.Welcome ? 24 : 0) + 11 * breath + 63 * wave * (1 - point) +
                    26 * wave * Mathf.Sin(waveAge * 11f) + 31 * nod + 62 * cheer + 15 * catching + rightReach);
                actor.Feet[0].localRotation = Quaternion.Euler(22 * cheer - 24 * enterStep, 0, 12 * cheer);
                actor.Feet[1].localRotation = Quaternion.Euler(-38 * cheer + 24 * enterStep, 0, -15 * cheer);
                if (actor.Tail != null)
                {
                    float follow = Gesture(actor.Cheer - .34f, .71f);
                    actor.Tail.localRotation = Quaternion.Euler(0, (13 + 11 * follow) * Mathf.Sin(age * 3.3f), 6 * breath - 19 * follow);
                    float twitch = Gesture(Mathf.Repeat(age + 1.4f, 5.3f), .6f);
                    actor.Ears[0].localRotation = Quaternion.Euler(-9 * follow, -8, 17 + 6 * twitch - 5 * nod + 8 * settle);
                    actor.Ears[1].localRotation = Quaternion.Euler(-9 * cheer, 8, -17 - 6 * wave + 7 * point);
                }
                else
                {
                    float perk = 1 + .13f * thinking + .16f * cheer - .1f * nod;
                    actor.Ears[0].localScale = actor.Ears[1].localScale = new Vector3(1, perk, 1);
                }
            }
            AnimateReward();
        }

        private static float Gesture(float seconds, float duration)
        {
            if (seconds < 0 || seconds >= duration) return 0;
            float arc = Mathf.Sin(seconds * Mathf.PI / duration);
            return arc * arc;
        }

        private void ReleaseCompanionMeshes()
        {
            foreach (Mesh mesh in new[] { foxHead, foxEar, foxTuft, foxTail, littleLeaf, headRibbon, brow, upperLip, smileMesh })
                if (mesh != null) Destroy(mesh);
        }
    }
}
