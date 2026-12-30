using Taltalk.Core;
using UnityEngine;

namespace Taltalk
{
    internal sealed partial class ToyStage
    {
        private Material plushPaint;

        // Slot order matches artwork/build_plush.py.
        private static Color32[] DollPalette(DollLook look)
        {
            var body = new Color32(look.BodyR, look.BodyG, look.BodyB, 255);
            var cloth = new Color32(look.ClothR, look.ClothG, look.ClothB, 255);
            var hair = new Color32(look.HairR, look.HairG, look.HairB, 255);
            var accent = new Color32(look.AccentR, look.AccentG, look.AccentB, 255);
            Color32 iris = Color.Lerp(hair, new Color32(72, 40, 62, 255), .55f);
            var face = look.Fairy ? new Color32(255, 225, 204, 255) : new Color32(255, 238, 211, 255);
            return new[] { body, cloth, hair, accent, iris, face };
        }

        internal Toy ShowDoll(int id, float x, float y, float size)
        {
            var look = DollCatalog.Get(id);
            var doll = Root("Doll " + look.Name, x, y, size);
            var palette = DollPalette(look);
            if (plushPaint == null)
            {
                plushPaint = new Material(VertexPaint);
                plushPaint.EnableKeyword("PLUSH_FABRIC");
            }

            void Part(string part)
            {
                var mesh = ReadModel("Plush" + part, palette);
                if (mesh == null) return;
                rigidMeshes.Add(mesh);
                var partTransform = Model(doll, part, mesh, Color.white);
                partTransform.GetComponent<MeshRenderer>().sharedMaterial = plushPaint;
            }

            Part("Base");
            if (look.Ears > 0) Part("Ear" + look.Ears);
            if (look.Wings || look.Form == 3 || look.Form == 4 || id == 17) Part("Wings");
            if (!look.Fairy)
            {
                Part("Muzzle");
                if (look.Form != 2) Part(look.Ears == 5 || id == 60 || id == 97 ? "Tail" : "Pom");
            }
            else if (look.Hair != 4 && look.Hat != 5)
            {
                Part("Fringe");
                if (look.Hair == 1) Part("Bangs");
                if (look.Hair == 2) Part("Braids");
                if (look.Hair == 3 && look.Hat == 0) Part("Bun");
            }
            switch (look.Hat)
            {
                case 1: Part("Crown"); break;
                case 2: Part("Witch"); break;
                case 3: Part("Star"); break;
                case 4: Part("Flower"); break;
                case 5: Part("Cap"); break;
                case 6: Part("Berry"); break;
                case 7: Part("Scout"); break;
                case 8: Part("Bee"); break;
                case 9: Part("Apple"); break;
                case 10: Part("Sprout"); break;
                case 11: Part("Cloud"); break;
            }
            if (look.Prop == 1 || look.Prop == 2) Part("Wand");
            if (look.Prop == 3) Part("Satchel");
            if (look.Form == 3) Part("Beak");
            if (look.Form == 4) Part("Sun");
            if (look.Form == 5) Part("Panda");
            if (id == 17) Part("Heart");
            return doll;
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

    }
}
