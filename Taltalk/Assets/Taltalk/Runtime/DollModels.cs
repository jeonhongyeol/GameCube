using Taltalk.Core;
using UnityEngine;

namespace Taltalk
{
    internal sealed partial class ToyStage
    {
        internal Toy ShowDoll(int id, float x, float y, float size)
        {
            var look = DollCatalog.Get(id);
            var doll = Root("Doll " + look.Name, x, y, size);
            Color32 body = new Color32(look.BodyR, look.BodyG, look.BodyB, 255);
            Color32 cloth = new Color32(look.ClothR, look.ClothG, look.ClothB, 255);
            Color32 hair = new Color32(look.HairR, look.HairG, look.HairB, 255);
            Color32 accent = new Color32(look.AccentR, look.AccentG, look.AccentB, 255);
            Color32 cream = new Color32(255, 244, 228, 255);
            Color32 shoe = new Color32(255, 236, 214, 255);
            Color32 iris = look.Fairy ? accent : new Color32(92, 64, 48, 255);

            Piece(doll, PrimitiveType.Sphere, 0, -.30f, .02f, .66f, .74f, .54f, cloth);
            Piece(doll, PrimitiveType.Sphere, 0, -.24f, -.18f, .42f, .46f, .16f, cream);
            Piece(doll, PrimitiveType.Sphere, 0, -.02f, -.16f, .50f, .10f, .18f, accent);
            Piece(doll, PrimitiveType.Sphere, -.10f, -.16f, -.24f, .07f, .07f, .04f, accent);
            Piece(doll, PrimitiveType.Sphere, .10f, -.28f, -.24f, .07f, .07f, .04f, accent);
            if (look.Outfit == 1)
            {
                Piece(doll, PrimitiveType.Sphere, 0, -.48f, .02f, .78f, .30f, .60f, accent);
                Piece(doll, PrimitiveType.Sphere, 0, -.40f, -.08f, .70f, .08f, .42f, cream);
            }
            else if (look.Outfit == 2)
            {
                Piece(doll, PrimitiveType.Cylinder, 0, -.10f, .02f, .70f, .07f, .56f, accent);
                Piece(doll, PrimitiveType.Sphere, 0, -.02f, -.22f, .16f, .16f, .08f, cream);
            }
            else if (look.Outfit == 3)
            {
                Piece(doll, PrimitiveType.Sphere, -.30f, -.16f, .02f, .24f, .38f, .22f, accent);
                Piece(doll, PrimitiveType.Sphere, .30f, -.16f, .02f, .24f, .38f, .22f, accent);
            }
            else if (look.Outfit == 4)
            {
                Piece(doll, PrimitiveType.Sphere, -.18f, .02f, -.20f, .16f, .10f, .06f, accent, 28);
                Piece(doll, PrimitiveType.Sphere, .18f, .02f, -.20f, .16f, .10f, .06f, accent, -28);
            }

            foreach (int side in new[] { -1, 1 })
            {
                Piece(doll, PrimitiveType.Sphere, side * .15f, -.64f, -.02f, .22f, .18f, .24f, shoe);
                Piece(doll, PrimitiveType.Sphere, side * .16f, -.54f, .02f, .18f, .16f, .18f, body);
                Piece(doll, PrimitiveType.Sphere, side * .36f, -.28f, -.02f, .16f, .30f, .15f, body, side * 16);
                Piece(doll, PrimitiveType.Sphere, side * .40f, -.42f, -.06f, .14f, .14f, .12f, cream);
            }

            var head = Joint("Doll head", doll.Root, new Vector3(0, .24f, -.02f));
            var face = new Toy { Root = head };
            Color32 skin = look.Fairy ? cream : body;
            Piece(face, PrimitiveType.Sphere, 0, .08f, 0, .98f, .92f, .82f, skin);
            Piece(face, PrimitiveType.Sphere, 0, -.02f, -.28f, .62f, .48f, .28f, look.Fairy ? cream : Lighten(body));
            foreach (int side in new[] { -1, 1 })
            {
                Piece(face, PrimitiveType.Sphere, side * .22f, .06f, -.34f, .28f, .32f, .12f, Color.white);
                Piece(face, PrimitiveType.Sphere, side * .22f, .04f, -.40f, .18f, .22f, .08f, iris);
                Piece(face, PrimitiveType.Sphere, side * .22f, .03f, -.44f, .10f, .12f, .05f, new Color32(48, 32, 28, 255));
                Piece(face, PrimitiveType.Sphere, side * .18f, .10f, -.46f, .06f, .06f, .03f, Color.white);
                Piece(face, PrimitiveType.Sphere, side * .34f, -.08f, -.34f, .16f, .08f, .04f, new Color32(244, 150, 150, 255));
                var brow = Piece(face, PrimitiveType.Sphere, side * .22f, .24f, -.34f, .16f, .04f, .04f, hair, side * 12);
                brow.localRotation = Quaternion.Euler(0, side * -16f, side * 8f);
            }
            Piece(face, PrimitiveType.Sphere, 0, -.14f, -.40f, .16f, .06f, .04f, new Color32(196, 92, 96, 255));
            Piece(face, PrimitiveType.Sphere, 0, -.12f, -.42f, .10f, .04f, .03f, new Color32(255, 176, 168, 255));

            if (look.Fairy) DressFairy(face, look, hair, accent);
            else DressAnimal(face, look, body, hair, accent);

            if (look.Rarity >= 2)
            {
                Piece(doll, PrimitiveType.Sphere, -.42f, -.08f, .16f, .28f, .46f, .08f, accent, 24);
                Piece(doll, PrimitiveType.Sphere, .42f, -.08f, .16f, .28f, .46f, .08f, accent, -24);
            }
            if (look.Prop == 1) Piece(doll, PrimitiveType.Sphere, .32f, -.06f, -.24f, .16f, .16f, .16f, accent);
            else if (look.Prop == 2) Piece(doll, PrimitiveType.Cylinder, .34f, 0, -.18f, .05f, .30f, .05f, accent, 16);
            else if (look.Prop == 3)
            {
                Piece(face, PrimitiveType.Sphere, 0, .46f, -.06f, .28f, .10f, .20f, accent);
                Piece(face, PrimitiveType.Sphere, 0, .54f, -.08f, .10f, .10f, .10f, cream);
            }
            else if (look.Prop == 4)
            {
                Piece(face, PrimitiveType.Sphere, -.18f, .48f, .02f, .18f, .10f, .08f, accent, 24);
                Piece(face, PrimitiveType.Sphere, .18f, .48f, .02f, .18f, .10f, .08f, accent, -24);
                Piece(face, PrimitiveType.Sphere, 0, .46f, -.02f, .08f, .08f, .06f, cream);
            }
            else if (look.Prop == 5) Piece(doll, PrimitiveType.Sphere, 0, -.02f, -.30f, .12f, .12f, .08f, accent);

            BakeRigidPieces(doll.Root);
            return doll;
        }

        private void DressFairy(Toy face, DollLook look, Color32 hair, Color32 accent)
        {
            Piece(face, PrimitiveType.Sphere, 0, .30f, .06f, 1.02f, .58f, .84f, hair);
            Piece(face, PrimitiveType.Sphere, -.16f, .22f, -.28f, .28f, .16f, .12f, hair, 12);
            Piece(face, PrimitiveType.Sphere, .18f, .20f, -.28f, .26f, .14f, .12f, hair, -10);
            if (look.Hair == 0)
            {
                Piece(face, PrimitiveType.Sphere, -.38f, .00f, .02f, .30f, .62f, .28f, hair);
                Piece(face, PrimitiveType.Sphere, .38f, .00f, .02f, .30f, .62f, .28f, hair);
            }
            else if (look.Hair == 1)
            {
                Piece(face, PrimitiveType.Sphere, -.46f, .30f, .02f, .36f, .36f, .32f, hair);
                Piece(face, PrimitiveType.Sphere, .46f, .30f, .02f, .36f, .36f, .32f, hair);
                Piece(face, PrimitiveType.Sphere, -.46f, .30f, -.08f, .12f, .12f, .08f, accent);
                Piece(face, PrimitiveType.Sphere, .46f, .30f, -.08f, .12f, .12f, .08f, accent);
            }
            else if (look.Hair == 2)
            {
                Piece(face, PrimitiveType.Sphere, .02f, .56f, .04f, .30f, .30f, .28f, hair);
                Piece(face, PrimitiveType.Sphere, .02f, .68f, .02f, .12f, .12f, .10f, accent);
            }
            else if (look.Hair == 3)
            {
                Piece(face, PrimitiveType.Sphere, -.20f, .50f, -.02f, .24f, .34f, .18f, hair, 16);
                Piece(face, PrimitiveType.Sphere, .22f, .48f, -.02f, .22f, .30f, .16f, hair, -12);
            }
            else if (look.Hair == 4)
                Piece(face, PrimitiveType.Sphere, 0, .16f, .24f, .74f, .74f, .38f, hair);
            else
            {
                Piece(face, PrimitiveType.Sphere, -.30f, .38f, -.04f, .22f, .38f, .16f, hair, 20);
                Piece(face, PrimitiveType.Sphere, .32f, .36f, -.04f, .20f, .34f, .16f, hair, -18);
            }
            if (look.Species % 2 == 0)
            {
                Piece(face, PrimitiveType.Sphere, -.24f, .52f, .10f, .12f, .18f, .06f, accent, 18);
                Piece(face, PrimitiveType.Sphere, .24f, .52f, .10f, .12f, .18f, .06f, accent, -18);
            }
        }

        private void DressAnimal(Toy face, DollLook look, Color32 body, Color32 hair, Color32 accent)
        {
            int kind = look.Species;
            Color32 inner = new Color32(255, 214, 206, 255);
            if (kind == 0 || kind == 7)
            {
                Piece(face, PrimitiveType.Sphere, -.28f, .52f, .02f, .18f, .52f, .14f, hair, 12);
                Piece(face, PrimitiveType.Sphere, .28f, .52f, .02f, .18f, .52f, .14f, hair, -12);
                Piece(face, PrimitiveType.Sphere, -.28f, .52f, -.04f, .08f, .34f, .06f, inner, 12);
                Piece(face, PrimitiveType.Sphere, .28f, .52f, -.04f, .08f, .34f, .06f, inner, -12);
            }
            else if (kind == 1 || kind == 6)
            {
                Piece(face, PrimitiveType.Sphere, -.36f, .42f, .04f, .30f, .30f, .24f, hair);
                Piece(face, PrimitiveType.Sphere, .36f, .42f, .04f, .30f, .30f, .24f, hair);
                Piece(face, PrimitiveType.Sphere, -.36f, .42f, -.06f, .16f, .16f, .08f, inner);
                Piece(face, PrimitiveType.Sphere, .36f, .42f, -.06f, .16f, .16f, .08f, inner);
            }
            else if (kind == 2)
            {
                Piece(face, PrimitiveType.Sphere, -.32f, .46f, .02f, .16f, .32f, .12f, hair, 28);
                Piece(face, PrimitiveType.Sphere, .32f, .46f, .02f, .16f, .32f, .12f, hair, -28);
                Piece(face, PrimitiveType.Sphere, -.32f, .44f, -.04f, .08f, .18f, .06f, inner, 28);
                Piece(face, PrimitiveType.Sphere, .32f, .44f, -.04f, .08f, .18f, .06f, inner, -28);
            }
            else if (kind == 3)
            {
                Piece(face, PrimitiveType.Sphere, -.34f, .30f, .06f, .24f, .40f, .16f, hair, 8);
                Piece(face, PrimitiveType.Sphere, .34f, .30f, .06f, .24f, .40f, .16f, hair, -8);
            }
            else if (kind == 4)
            {
                Piece(face, PrimitiveType.Sphere, 0, .02f, -.40f, .24f, .12f, .10f, accent);
                Piece(face, PrimitiveType.Sphere, -.38f, .10f, .02f, .16f, .30f, .10f, hair);
                Piece(face, PrimitiveType.Sphere, .38f, .10f, .02f, .16f, .30f, .10f, hair);
            }
            else
            {
                Piece(face, PrimitiveType.Sphere, -.24f, .50f, 0, .14f, .24f, .12f, hair, 16);
                Piece(face, PrimitiveType.Sphere, .24f, .50f, 0, .14f, .24f, .12f, hair, -16);
            }
            Piece(face, PrimitiveType.Sphere, 0, -.04f, -.40f, .20f, .12f, .10f, new Color32(255, 236, 220, 255));
            Piece(face, PrimitiveType.Sphere, 0, -.02f, -.46f, .08f, .06f, .04f, new Color32(92, 56, 48, 255));
        }

        internal void ShowCabinet()
        {
            var cabinet = Root("Claw cabinet", .33f, .48f, 1.15f);
            Color32 pink = new Color32(244, 164, 196, 255);
            Color32 mint = new Color32(156, 214, 206, 255);
            Color32 cream = new Color32(255, 236, 206, 255);
            Color32 wood = new Color32(196, 132, 78, 255);
            Color32 gold = new Color32(255, 214, 110, 255);
            Piece(cabinet, PrimitiveType.Cube, 0, -.62f, .08f, 1.55f, .28f, .70f, wood);
            Piece(cabinet, PrimitiveType.Cube, 0, -.42f, .02f, 1.42f, .10f, .62f, cream);
            Piece(cabinet, PrimitiveType.Cube, -.72f, .08f, .04f, .12f, 1.15f, .62f, pink);
            Piece(cabinet, PrimitiveType.Cube, .72f, .08f, .04f, .12f, 1.15f, .62f, pink);
            Piece(cabinet, PrimitiveType.Cube, 0, .68f, .04f, 1.58f, .22f, .66f, mint);
            Piece(cabinet, PrimitiveType.Cube, 0, .68f, -.22f, 1.20f, .12f, .08f, gold);
            Piece(cabinet, PrimitiveType.Cube, 0, -.78f, -.28f, .42f, .16f, .18f, gold);
            for (int i = 0; i < 7; i++)
            {
                float x = -.54f + i * .18f;
                Color32 bulb = i % 2 == 0 ? gold : new Color32(255, 168, 206, 255);
                Piece(cabinet, PrimitiveType.Sphere, x, .68f, -.30f, .08f, .08f, .08f, bulb);
            }
            BakeRigidPieces(cabinet.Root);

            var glass = Root("Claw glass", .33f, .50f, 1.05f);
            var pane = Piece(glass, PrimitiveType.Sphere, 0, .02f, -.28f, 1.35f, 1.05f, .18f, new Color32(186, 226, 255, 255));
            var renderer = pane.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = BubbleGlass(new Color32(186, 226, 255, 180));
            glass.Glass = renderer;
        }

        internal Toy ShowClaw(float x, float y)
        {
            var claw = Root("Claw arm", x, y, 1f);
            Color32 metal = new Color32(226, 220, 228, 255);
            Color32 pink = new Color32(236, 150, 186, 255);
            Color32 gold = new Color32(244, 202, 132, 255);
            Piece(claw, PrimitiveType.Cube, 0, .62f, 0, .42f, .08f, .10f, gold);
            Piece(claw, PrimitiveType.Cylinder, 0, .38f, 0, .07f, .42f, .07f, metal);
            Piece(claw, PrimitiveType.Sphere, 0, .10f, 0, .26f, .20f, .26f, pink);
            Piece(claw, PrimitiveType.Sphere, 0, .10f, -.10f, .10f, .10f, .06f, gold);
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

        internal void MoveToy(Toy toy, float x, float y)
        {
            if (toy == null) return;
            toy.Position = new Vector2(x, y);
            Position(toy);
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

        private static Color32 Lighten(Color32 color) => new Color32(
            (byte)Mathf.Min(255, color.r + 28),
            (byte)Mathf.Min(255, color.g + 28),
            (byte)Mathf.Min(255, color.b + 24), 255);
    }
}
