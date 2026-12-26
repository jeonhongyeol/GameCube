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
            Color32 ink = new Color32(72, 48, 42, 255);
            Color32 blush = new Color32(244, 150, 150, 255);

            Piece(doll, PrimitiveType.Sphere, 0, -.28f, .02f, .62f, .70f, .50f, cloth);
            Piece(doll, PrimitiveType.Sphere, 0, -.22f, -.16f, .40f, .42f, .18f, cream);
            if (look.Outfit == 1)
                Piece(doll, PrimitiveType.Sphere, 0, -.46f, .02f, .70f, .28f, .56f, accent);
            else if (look.Outfit == 2)
                Piece(doll, PrimitiveType.Cylinder, 0, -.08f, .02f, .66f, .08f, .54f, accent);
            else if (look.Outfit == 3)
            {
                Piece(doll, PrimitiveType.Sphere, -.28f, -.18f, .02f, .22f, .34f, .22f, accent);
                Piece(doll, PrimitiveType.Sphere, .28f, -.18f, .02f, .22f, .34f, .22f, accent);
            }

            foreach (int side in new[] { -1, 1 })
            {
                Piece(doll, PrimitiveType.Sphere, side * .16f, -.62f, -.02f, .22f, .20f, .24f, body);
                Piece(doll, PrimitiveType.Sphere, side * .34f, -.30f, -.04f, .18f, .28f, .16f, body, side * 18);
            }

            var head = Joint("Doll head", doll.Root, new Vector3(0, .22f, -.02f));
            var face = new Toy { Root = head };
            Piece(face, PrimitiveType.Sphere, 0, .08f, 0, .92f, .86f, .78f, look.Fairy ? cream : body);
            Piece(face, PrimitiveType.Sphere, -.22f, .02f, -.30f, .16f, .18f, .08f, Color.white);
            Piece(face, PrimitiveType.Sphere, .22f, .02f, -.30f, .16f, .18f, .08f, Color.white);
            Piece(face, PrimitiveType.Sphere, -.20f, .01f, -.34f, .08f, .10f, .05f, ink);
            Piece(face, PrimitiveType.Sphere, .24f, .01f, -.34f, .08f, .10f, .05f, ink);
            Piece(face, PrimitiveType.Sphere, -.30f, -.10f, -.30f, .12f, .06f, .04f, blush);
            Piece(face, PrimitiveType.Sphere, .30f, -.10f, -.30f, .12f, .06f, .04f, blush);
            Piece(face, PrimitiveType.Sphere, 0, -.16f, -.34f, .10f, .05f, .04f, blush);

            if (look.Fairy) DressFairy(face, look, hair, accent);
            else DressAnimal(face, look, body, hair, accent);

            if (look.Prop == 1) Piece(doll, PrimitiveType.Sphere, .30f, -.08f, -.22f, .16f, .16f, .16f, accent);
            else if (look.Prop == 2) Piece(doll, PrimitiveType.Cylinder, .32f, -.02f, -.18f, .06f, .28f, .06f, accent, 18);
            else if (look.Prop == 3) Piece(face, PrimitiveType.Sphere, 0, .42f, -.08f, .22f, .10f, .18f, accent);
            else if (look.Prop == 4)
            {
                Piece(face, PrimitiveType.Sphere, -.16f, .46f, .02f, .16f, .10f, .08f, accent, 24);
                Piece(face, PrimitiveType.Sphere, .16f, .46f, .02f, .16f, .10f, .08f, accent, -24);
            }
            else if (look.Prop == 5) Piece(doll, PrimitiveType.Sphere, 0, -.02f, -.28f, .12f, .12f, .08f, accent);

            BakeRigidPieces(doll.Root);
            return doll;
        }

        private void DressFairy(Toy face, DollLook look, Color32 hair, Color32 accent)
        {
            Piece(face, PrimitiveType.Sphere, 0, .28f, .04f, .96f, .55f, .80f, hair);
            if (look.Hair == 0)
            {
                Piece(face, PrimitiveType.Sphere, -.34f, .02f, .02f, .28f, .55f, .28f, hair);
                Piece(face, PrimitiveType.Sphere, .34f, .02f, .02f, .28f, .55f, .28f, hair);
            }
            else if (look.Hair == 1)
            {
                Piece(face, PrimitiveType.Sphere, -.42f, .28f, .02f, .34f, .34f, .30f, hair);
                Piece(face, PrimitiveType.Sphere, .42f, .28f, .02f, .34f, .34f, .30f, hair);
            }
            else if (look.Hair == 2)
                Piece(face, PrimitiveType.Sphere, .02f, .52f, .04f, .28f, .28f, .26f, hair);
            else if (look.Hair == 3)
            {
                Piece(face, PrimitiveType.Sphere, -.18f, .46f, -.02f, .22f, .30f, .18f, hair, 16);
                Piece(face, PrimitiveType.Sphere, .20f, .44f, -.02f, .20f, .26f, .16f, hair, -12);
            }
            else if (look.Hair == 4)
                Piece(face, PrimitiveType.Sphere, 0, .18f, .22f, .70f, .70f, .36f, hair);
            else
            {
                Piece(face, PrimitiveType.Sphere, -.28f, .36f, -.04f, .20f, .34f, .16f, hair, 20);
                Piece(face, PrimitiveType.Sphere, .30f, .34f, -.04f, .18f, .30f, .16f, hair, -18);
            }
            if (look.Species % 2 == 0)
            {
                Piece(face, PrimitiveType.Sphere, -.22f, .50f, .08f, .10f, .16f, .06f, accent, 18);
                Piece(face, PrimitiveType.Sphere, .22f, .50f, .08f, .10f, .16f, .06f, accent, -18);
            }
        }

        private void DressAnimal(Toy face, DollLook look, Color32 body, Color32 hair, Color32 accent)
        {
            int kind = look.Species;
            if (kind == 0 || kind == 7)
            {
                Piece(face, PrimitiveType.Sphere, -.28f, .48f, .02f, .18f, .46f, .14f, hair, 12);
                Piece(face, PrimitiveType.Sphere, .28f, .48f, .02f, .18f, .46f, .14f, hair, -12);
            }
            else if (kind == 1 || kind == 6)
            {
                Piece(face, PrimitiveType.Sphere, -.34f, .40f, .04f, .28f, .28f, .22f, hair);
                Piece(face, PrimitiveType.Sphere, .34f, .40f, .04f, .28f, .28f, .22f, hair);
            }
            else if (kind == 2)
            {
                Piece(face, PrimitiveType.Sphere, -.30f, .42f, .02f, .16f, .28f, .12f, hair, 28);
                Piece(face, PrimitiveType.Sphere, .30f, .42f, .02f, .16f, .28f, .12f, hair, -28);
            }
            else if (kind == 3)
            {
                Piece(face, PrimitiveType.Sphere, -.32f, .28f, .06f, .22f, .36f, .16f, hair, 8);
                Piece(face, PrimitiveType.Sphere, .32f, .28f, .06f, .22f, .36f, .16f, hair, -8);
            }
            else if (kind == 4)
            {
                Piece(face, PrimitiveType.Sphere, 0, .02f, -.36f, .22f, .12f, .10f, accent);
                Piece(face, PrimitiveType.Sphere, -.36f, .10f, .02f, .16f, .28f, .10f, hair);
                Piece(face, PrimitiveType.Sphere, .36f, .10f, .02f, .16f, .28f, .10f, hair);
            }
            else
            {
                Piece(face, PrimitiveType.Sphere, -.22f, .46f, 0, .14f, .22f, .12f, hair, 16);
                Piece(face, PrimitiveType.Sphere, .22f, .46f, 0, .14f, .22f, .12f, hair, -16);
                Piece(face, PrimitiveType.Sphere, 0, .10f, -.34f, .20f, .14f, .10f, body);
            }
            Piece(face, PrimitiveType.Sphere, 0, -.06f, -.36f, .16f, .10f, .08f, new Color32(255, 236, 220, 255));
        }

        internal Toy ShowClaw(float x, float y)
        {
            var claw = Root("Claw arm", x, y, 1f);
            Color32 metal = new Color32(214, 206, 214, 255);
            Color32 pink = new Color32(236, 150, 186, 255);
            Piece(claw, PrimitiveType.Cylinder, 0, .42f, 0, .08f, .55f, .08f, metal);
            Piece(claw, PrimitiveType.Sphere, 0, .08f, 0, .28f, .22f, .28f, pink);
            foreach (int side in new[] { -1, 0, 1 })
            {
                var finger = Piece(claw, PrimitiveType.Cylinder, side * .12f, -.16f, 0, .05f, .28f, .05f, metal, side * 18);
                finger.localRotation = Quaternion.Euler(0, 0, side * 22f);
            }
            BakeRigidPieces(claw.Root);
            return claw;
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
    }
}
