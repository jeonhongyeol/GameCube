using Taltalk.Core;
using UnityEngine;

namespace Taltalk
{
    internal sealed partial class ToyStage
    {
        private Mesh dollHead;
        private Mesh dollBody;
        private Mesh dollEar;
        private Mesh dollWing;
        private Mesh dollHair;

        internal Toy ShowDoll(int id, float x, float y, float size)
        {
            var look = DollCatalog.Get(id);
            var doll = Root("Doll " + look.Name, x, y, size);
            if (id == 17 && AttachModel(doll, "StarFox", Vector3.down * .67f, Vector3.one * .76f))
                return doll;
            Color32 body = C(look.BodyR, look.BodyG, look.BodyB);
            Color32 cloth = C(look.ClothR, look.ClothG, look.ClothB);
            Color32 hair = C(look.HairR, look.HairG, look.HairB);
            Color32 accent = C(look.AccentR, look.AccentG, look.AccentB);
            Color32 cream = new Color32(255, 244, 228, 255);
            Color32 blush = new Color32(244, 150, 150, 255);
            Color32 skin = look.Form == 5 ? new Color32(248, 246, 240, 255)
                : look.Form == 6 ? new Color32(255, 226, 196, 255)
                : look.Fairy || look.Form != 0 ? cream : Lighten(body);
            Color32 coat = look.Form == 5 ? new Color32(248, 246, 240, 255) : body;

            dollBody ??= SoftLoft("Plush doll body", .82f, -1,
                new Vector4(0, -.58f, .00f, .04f), new Vector4(0, -.46f, -.02f, .26f),
                new Vector4(0, -.28f, -.03f, .34f), new Vector4(0, -.10f, -.01f, .28f),
                new Vector4(0, .02f, .02f, .10f));
            Model(doll, "Plush body", dollBody, look.Form == 6 ? cloth : coat);
            Piece(doll, PrimitiveType.Sphere, 0, -.30f, -.20f, .36f, .32f, .14f, look.Form == 2 ? new Color32(92, 62, 40, 255) : cream);
            if (look.Form == 2)
            {
                Piece(doll, PrimitiveType.Sphere, 0, -.22f, -.18f, .40f, .06f, .12f, new Color32(72, 48, 32, 255));
                Piece(doll, PrimitiveType.Sphere, 0, -.36f, -.18f, .38f, .06f, .12f, new Color32(72, 48, 32, 255));
            }
            else Piece(doll, PrimitiveType.Sphere, 0, -.10f, -.20f, .42f, .08f, .12f, accent);

            foreach (int side in new[] { -1, 1 })
            {
                Piece(doll, PrimitiveType.Sphere, side * .13f, -.60f, -.02f, .18f, .14f, .20f, cream);
                Piece(doll, PrimitiveType.Sphere, side * .14f, -.50f, .02f, .15f, .13f, .15f, coat);
                var arm = Joint("Doll arm", doll.Root, new Vector3(side * .26f, -.26f, -.02f));
                var limb = new Toy { Root = arm };
                Piece(limb, PrimitiveType.Sphere, side * .05f, -.07f, 0, .15f, .26f, .13f, coat, side * 16);
                Piece(limb, PrimitiveType.Sphere, side * .09f, -.20f, -.05f, .12f, .12f, .11f, cream);
                Piece(limb, PrimitiveType.Sphere, side * .09f, -.21f, -.11f, .06f, .04f, .02f, blush);
            }

            if (look.Wings || look.Form == 3 || look.Form == 4)
            {
                dollWing ??= SoftLoft("Plush wing", .28f, -1,
                    new Vector4(0, 0, 0, .04f), new Vector4(.02f, .10f, 0, .12f),
                    new Vector4(.01f, .22f, 0, .10f), new Vector4(0, .32f, 0, .02f));
                foreach (int side in new[] { -1, 1 })
                {
                    var wing = Model(doll, "Wing", dollWing, accent);
                    wing.localPosition = new Vector3(side * .30f, -.08f, .10f);
                    wing.localRotation = Quaternion.Euler(8f, side * 18f, side * -28f);
                    wing.localScale = new Vector3(side * 1.15f, 1.05f, .7f);
                    var inner = Model(doll, "Wing light", dollWing, cream);
                    inner.localPosition = new Vector3(side * .28f, -.06f, .06f);
                    inner.localRotation = wing.localRotation;
                    inner.localScale = new Vector3(side * .7f, .7f, .4f);
                }
            }

            if (look.Form == 4)
            {
                for (int ray = 0; ray < 8; ray++)
                {
                    float angle = ray * 45f;
                    var spike = Piece(doll, PrimitiveType.Sphere, 0, .18f, .02f, .10f, .28f, .08f, accent);
                    spike.localRotation = Quaternion.Euler(0, 0, angle);
                    spike.localPosition = Quaternion.Euler(0, 0, angle) * new Vector3(0, .42f, .02f);
                }
            }

            var head = Joint("Doll head", doll.Root, new Vector3(0, .16f, -.02f));
            var face = new Toy { Root = head };
            dollHead ??= SoftLoft("Chibi doll head", .94f, -1,
                new Vector4(0, -.30f, -.02f, .02f), new Vector4(0, -.18f, -.05f, .36f),
                new Vector4(0, .00f, -.03f, .50f), new Vector4(0, .18f, .00f, .48f),
                new Vector4(0, .34f, .02f, .32f), new Vector4(0, .46f, .03f, .02f));
            Color32 headColor = look.Form == 1 ? accent : look.Form == 5 ? new Color32(248, 246, 240, 255) : skin;
            Model(face, "Doll head mesh", dollHead, headColor);
            Piece(face, PrimitiveType.Sphere, 0, -.04f, -.30f, .50f, .34f, .16f, headColor);
            Piece(face, PrimitiveType.Sphere, -.10f, -.10f, -.405f, .16f, .10f, .08f, cream);
            Piece(face, PrimitiveType.Sphere, .10f, -.10f, -.405f, .16f, .10f, .08f, cream);

            if (look.Form == 5)
            {
                Piece(face, PrimitiveType.Sphere, -.16f, .04f, -.30f, .22f, .24f, .10f, new Color32(48, 42, 40, 255), -12);
                Piece(face, PrimitiveType.Sphere, .16f, .04f, -.30f, .22f, .24f, .10f, new Color32(48, 42, 40, 255), 12);
            }

            foreach (int side in new[] { -1, 1 })
            {
                var eye = Joint("Doll eye", head, new Vector3(side * .185f, .05f, -.452f));
                var gaze = new Toy { Root = eye };
                Piece(gaze, PrimitiveType.Sphere, 0, 0, 0, .24f, .28f, .11f, new Color32(62, 40, 34, 255), side * 4);
                Piece(gaze, PrimitiveType.Sphere, 0, -.01f, -.03f, .20f, .24f, .09f, new Color32(255, 250, 233, 255));
                Piece(gaze, PrimitiveType.Sphere, .01f, -.02f, -.08f, .14f, .17f, .06f, look.Form == 5 ? new Color32(70, 48, 36, 255) : accent);
                Piece(gaze, PrimitiveType.Sphere, .01f, -.02f, -.11f, .09f, .11f, .04f, new Color32(42, 28, 24, 255));
                Piece(gaze, PrimitiveType.Sphere, -.03f, .05f, -.13f, .055f, .055f, .02f, Color.white);
                Piece(gaze, PrimitiveType.Sphere, .04f, -.04f, -.125f, .028f, .028f, .012f, Color.white);
                Piece(face, PrimitiveType.Sphere, side * .294f, -.064f, -.405f, .145f, .073f, .068f, blush);
                var brow = Model(face, "Soft brow", Brow(), hair);
                brow.localPosition = new Vector3(side * .185f, .215f, -.407f);
                brow.localRotation = Quaternion.Euler(0, side * -16f, side * -6f);
            }
            Piece(face, PrimitiveType.Sphere, 0, -.127f, -.451f, .11f, .045f, .03f, new Color32(196, 92, 96, 255));
            Piece(face, PrimitiveType.Sphere, 0, -.14f, -.468f, .06f, .025f, .02f, new Color32(255, 176, 168, 255));
            if (look.Form == 3)
                Piece(face, PrimitiveType.Sphere, 0, -.12f, -.464f, .08f, .05f, .06f, new Color32(244, 168, 64, 255));

            if (look.Form != 1 && look.Form != 4) DressHair(face, look, hair, accent);
            DressEars(face, look, look.Form == 5 ? new Color32(48, 42, 40, 255) : hair, accent);
            DressHat(face, look, cloth, accent, cream);
            DressProp(doll, face, look, accent, cream);

            if (!look.Fairy && look.Form == 0)
            {
                Piece(doll, PrimitiveType.Sphere, .21f, -.32f, .27f, .24f, .39f, .26f, coat, -35);
                Piece(doll, PrimitiveType.Sphere, .31f, -.20f, .32f, .18f, .18f, .21f, cream);
            }
            BakeRigidPieces(doll.Root);
            return doll;
        }

        private void DressHair(Toy face, DollLook look, Color32 hair, Color32 accent)
        {
            if (look.Hair == 4) return;
            dollHair ??= SoftLoft("Plush hair cap", .88f, -1,
                new Vector4(0, -.02f, .02f, .10f), new Vector4(0, .08f, .04f, .36f),
                new Vector4(0, .20f, .03f, .40f), new Vector4(0, .32f, .02f, .22f),
                new Vector4(0, .40f, .01f, .02f));
            var cap = Model(face, "Hair cap", dollHair, hair);
            cap.localPosition = new Vector3(0, .08f, .02f);
            Piece(face, PrimitiveType.Sphere, -.12f, .16f, -.28f, .20f, .10f, .08f, hair, 10);
            Piece(face, PrimitiveType.Sphere, .14f, .15f, -.28f, .18f, .10f, .08f, hair, -8);
            if (look.Hair == 1)
            {
                Piece(face, PrimitiveType.Sphere, -.28f, -.02f, .02f, .22f, .48f, .20f, hair);
                Piece(face, PrimitiveType.Sphere, .28f, -.02f, .02f, .22f, .48f, .20f, hair);
            }
            else if (look.Hair == 2)
            {
                Piece(face, PrimitiveType.Sphere, -.34f, .18f, .02f, .26f, .26f, .22f, hair);
                Piece(face, PrimitiveType.Sphere, .34f, .18f, .02f, .26f, .26f, .22f, hair);
                Piece(face, PrimitiveType.Sphere, -.34f, .18f, -.08f, .08f, .08f, .06f, accent);
                Piece(face, PrimitiveType.Sphere, .34f, .18f, -.08f, .08f, .08f, .06f, accent);
            }
            else if (look.Hair == 3)
            {
                Piece(face, PrimitiveType.Sphere, 0, .40f, .02f, .22f, .22f, .20f, hair);
                Piece(face, PrimitiveType.Sphere, 0, .50f, 0, .08f, .08f, .08f, accent);
            }
        }

        private void DressEars(Toy face, DollLook look, Color32 hair, Color32 accent)
        {
            if (look.Ears == 0) return;
            dollEar ??= SoftLoft("Doll ear", .55f, -1,
                new Vector4(0, 0, 0, .08f), new Vector4(0, .12f, 0, .10f),
                new Vector4(0, .26f, 0, .07f), new Vector4(0, .38f, 0, .01f));
            Color32 inner = new Color32(255, 214, 206, 255);
            if (look.Ears == 1)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    var ear = Model(face, "Bunny ear", dollEar, hair);
                    ear.localPosition = new Vector3(side * .16f, .28f, .02f);
                    ear.localRotation = Quaternion.Euler(0, 0, side * -12f);
                    ear.localScale = new Vector3(1.1f, 1.35f, .8f);
                    var lining = Model(face, "Bunny lining", dollEar, inner);
                    lining.localPosition = new Vector3(side * .16f, .32f, -.02f);
                    lining.localScale = new Vector3(.6f, .9f, .4f);
                }
            }
            else if (look.Ears == 2 || look.Ears == 5)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    var ear = Model(face, "Point ear", dollEar, hair);
                    ear.localPosition = new Vector3(side * .22f, .24f, .02f);
                    ear.localRotation = Quaternion.Euler(8, side * 10f, side * -28f);
                    ear.localScale = look.Ears == 5 ? new Vector3(1.2f, 1.1f, .8f) : Vector3.one;
                }
            }
            else if (look.Ears == 3 || look.Ears == 6)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    Piece(face, PrimitiveType.Sphere, side * .28f, .28f, .04f, .22f, .22f, .16f, hair);
                    Piece(face, PrimitiveType.Sphere, side * .28f, .28f, -.04f, .12f, .12f, .06f, inner);
                }
                if (look.Ears == 6 || look.Hair == 4)
                    Piece(face, PrimitiveType.Sphere, 0, .16f, .08f, .86f, .70f, .70f, hair);
            }
            else if (look.Ears == 4)
            {
                foreach (int side in new[] { -1, 1 })
                    Piece(face, PrimitiveType.Sphere, side * .30f, .10f, .04f, .16f, .34f, .12f, hair, side * 8);
            }
        }

        private void DressHat(Toy face, DollLook look, Color32 cloth, Color32 accent, Color32 cream)
        {
            if (look.Hat == 1)
            {
                Piece(face, PrimitiveType.Cylinder, 0, .40f, -.02f, .28f, .08f, .22f, accent);
                Piece(face, PrimitiveType.Sphere, 0, .48f, -.02f, .08f, .08f, .08f, cream);
            }
            else if (look.Hat == 2)
            {
                Piece(face, PrimitiveType.Cylinder, 0, .36f, .02f, .46f, .04f, .36f, cloth);
                Piece(face, PrimitiveType.Sphere, 0, .52f, .04f, .22f, .28f, .20f, cloth);
                Piece(face, PrimitiveType.Sphere, .08f, .58f, -.02f, .08f, .08f, .08f, accent);
            }
            else if (look.Hat == 3)
                Piece(face, PrimitiveType.Sphere, .18f, .36f, -.08f, .16f, .16f, .08f, accent, 18);
            else if (look.Hat == 4)
            {
                Piece(face, PrimitiveType.Sphere, -.16f, .34f, -.10f, .12f, .08f, .06f, accent);
                Piece(face, PrimitiveType.Sphere, .16f, .34f, -.10f, .12f, .08f, .06f, accent);
            }
            else if (look.Hat == 5)
            {
                Piece(face, PrimitiveType.Sphere, 0, .34f, .02f, .70f, .36f, .56f, accent);
                Piece(face, PrimitiveType.Sphere, -.12f, .40f, -.16f, .08f, .08f, .04f, cream);
                Piece(face, PrimitiveType.Sphere, .14f, .36f, -.16f, .07f, .07f, .04f, cream);
            }
            else if (look.Hat == 6)
            {
                Piece(face, PrimitiveType.Sphere, .16f, .34f, -.06f, .16f, .14f, .12f, accent);
                Piece(face, PrimitiveType.Sphere, .16f, .42f, -.04f, .06f, .08f, .04f, new Color32(80, 150, 70, 255));
            }
            else if (look.Hat == 7)
                Piece(face, PrimitiveType.Sphere, .04f, .34f, .02f, .62f, .22f, .50f, accent);
            else if (look.Hat == 8)
            {
                Piece(face, PrimitiveType.Sphere, -.10f, .42f, 0, .04f, .16f, .04f, cloth, 16);
                Piece(face, PrimitiveType.Sphere, .10f, .42f, 0, .04f, .16f, .04f, cloth, -16);
                Piece(face, PrimitiveType.Sphere, -.12f, .52f, 0, .07f, .07f, .07f, accent);
                Piece(face, PrimitiveType.Sphere, .12f, .52f, 0, .07f, .07f, .07f, accent);
            }
            else if (look.Hat == 9)
            {
                Piece(face, PrimitiveType.Sphere, 0, .36f, .02f, .70f, .40f, .58f, accent);
                Piece(face, PrimitiveType.Sphere, 0, .52f, 0, .08f, .10f, .06f, new Color32(80, 140, 60, 255));
            }
            else if (look.Hat == 10)
                Piece(face, PrimitiveType.Sphere, .10f, .40f, -.04f, .22f, .10f, .08f, accent, 24);
            else if (look.Hat == 11)
            {
                Piece(face, PrimitiveType.Sphere, -.12f, .38f, .02f, .28f, .18f, .20f, cream);
                Piece(face, PrimitiveType.Sphere, .12f, .38f, .02f, .26f, .16f, .18f, cream);
                Piece(face, PrimitiveType.Sphere, 0, .42f, .04f, .22f, .16f, .16f, cream);
            }
        }

        private void DressProp(Toy doll, Toy face, DollLook look, Color32 accent, Color32 cream)
        {
            if (look.Prop == 1 || look.Prop == 2)
            {
                Piece(doll, PrimitiveType.Cylinder, .34f, -.02f, -.16f, .04f, .28f, .04f, accent, 16);
                Piece(doll, PrimitiveType.Sphere, .40f, .14f, -.18f, .10f, .10f, .08f, look.Prop == 2 ? accent : cream);
            }
            else if (look.Prop == 3)
                Piece(doll, PrimitiveType.Sphere, .30f, -.28f, -.16f, .16f, .12f, .12f, accent);
            if (look.Form == 5)
            {
                Piece(doll, PrimitiveType.Cylinder, -.32f, -.08f, -.16f, .035f, .22f, .035f, new Color32(220, 64, 72, 255), 18);
                Piece(doll, PrimitiveType.Sphere, -.38f, .06f, -.16f, .07f, .07f, .05f, cream);
            }
        }

        internal void ShowCabinet()
        {
            var cabinet = Root("Claw cabinet", .35f, .454f, 1);
            cabinet.FitWidth = 1;
            Position(cabinet);
            Color32 rose = new Color32(235, 105, 141, 255);
            Color32 mint = new Color32(78, 193, 187, 255);
            Color32 trim = new Color32(255, 209, 108, 255);
            Piece(cabinet, PrimitiveType.Cube, 0, 0, .99f, 7.16f, 5.1f, .38f, mint);
            Piece(cabinet, PrimitiveType.Cube, 0, .44f, .69f, 6.66f, 3.85f, .32f, new Color32(64, 83, 128, 255));
            foreach (int side in new[] { -1, 1 })
            {
                Piece(cabinet, PrimitiveType.Cube, side*3.45f, 0, 0, .36f, 5.1f, 1.85f, rose);
                Piece(cabinet, PrimitiveType.Cube, side*3.44f, 0, -.93f, .11f, 4.58f, .11f, trim);
                Piece(cabinet, PrimitiveType.Cube, side*2.79f, -2.67f, 0, .86f, .29f, 1.29f, mint);
            }
            Piece(cabinet, PrimitiveType.Cube, 0, 2.38f, 0, 7.52f, .62f, 2.12f, rose);
            Piece(cabinet, PrimitiveType.Cube, 0, -1.92f, 0, 7.5f, 1.4f, 2.07f, mint);
            Piece(cabinet, PrimitiveType.Cube, 0, -1.22f, 0, 7.43f, .18f, 2.1f, trim);
            for (int i = -6; i <= 6; i++)
                Piece(cabinet, PrimitiveType.Sphere, i*.55f, 2.39f, -1.06f, .27f, .27f, .18f,
                    i%2 == 0 ? trim : Color.white);
            BakeRigidPieces(cabinet.Root);
        }

        internal Toy ShowClaw(float x, float y)
        {
            var claw = Root("Claw arm", x, y, 1.54f);
            claw.Root.localPosition += Vector3.back * .8f;
            Color32 metal = new Color32(226, 220, 228, 255);
            Color32 pink = new Color32(236, 150, 186, 255);
            Color32 gold = new Color32(244, 202, 132, 255);
            Piece(claw, PrimitiveType.Cube, 0, .62f, 0, .42f, .08f, .10f, gold);
            Piece(claw, PrimitiveType.Cylinder, 0, .38f, 0, .07f, .42f, .07f, metal);
            Piece(claw, PrimitiveType.Sphere, 0, .10f, 0, .26f, .20f, .26f, pink);
            string[] names = { "Finger L", "Finger M", "Finger R" };
            int[] sides = { -1, 0, 1 };
            for (int i = 0; i < 3; i++)
            {
                var finger = Joint(names[i], claw.Root, new Vector3(sides[i] * .10f, -.02f, 0));
                var part = new Toy { Root = finger };
                Piece(part, PrimitiveType.Cylinder, 0, -.16f, 0, .045f, .26f, .045f, metal);
                Piece(part, PrimitiveType.Sphere, 0, -.30f, 0, .07f, .07f, .07f, gold);
            }
            BakeRigidPieces(claw.Root);
            OpenClaw(claw, 1f);
            return claw;
        }

        internal void OpenClaw(Toy claw, float open)
        {
            if (claw?.Root == null) return;
            SetFinger(claw.Root, "Finger L", Mathf.Lerp(8f, 34f, open));
            SetFinger(claw.Root, "Finger M", 0f);
            SetFinger(claw.Root, "Finger R", Mathf.Lerp(-8f, -34f, open));
        }

        private static void SetFinger(Transform root, string name, float angle)
        {
            var finger = root.Find(name);
            if (finger != null) finger.localRotation = Quaternion.Euler(0, 0, angle);
        }

        internal void MoveToy(Toy toy, float x, float y, float depth = 0)
        {
            if (toy == null) return;
            toy.Position = new Vector2(x, y);
            Position(toy);
            toy.Root.localPosition += Vector3.forward * depth;
        }

        internal void TurnToy(Toy toy, float yaw)
        {
            if (toy?.Root == null) return;
            toy.Root.localRotation = Quaternion.Euler(8f, yaw, 0);
        }

        internal void DropToy(Toy toy)
        {
            if (toy == null) return;
            toys.Remove(toy);
            if (toy.Root != null)
            {
                toy.Root.gameObject.SetActive(false);
                Destroy(toy.Root.gameObject);
            }
        }

        private static Color32 C(byte r, byte g, byte b) => new Color32(r, g, b, 255);

        private static Color32 Lighten(Color32 color) => new Color32(
            (byte)Mathf.Min(255, color.r + 28),
            (byte)Mathf.Min(255, color.g + 28),
            (byte)Mathf.Min(255, color.b + 24), 255);
    }
}
