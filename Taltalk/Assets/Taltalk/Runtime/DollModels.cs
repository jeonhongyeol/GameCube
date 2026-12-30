using Taltalk.Core;
using UnityEngine;

namespace Taltalk
{
    internal sealed partial class ToyStage
    {
        private Material plushPaint;
        private Material shelfPaint;

        // Every shelf number has its own six fabrics and a fitted set of Blender pieces.
        // Meshes are shared within a page. Changing the palette never mutates another doll.
        internal Toy ShowDoll(int id, float x, float y, float size)
        {
            var style = DollCatalog.Get(id);
            var doll = Root("Doll " + style.Name, x, y, size);
            if (plushPaint == null)
            {
                plushPaint = new Material(VertexPaint);
                plushPaint.EnableKeyword("PLUSH_FABRIC");
            }
            var palette = new MaterialPropertyBlock();
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            for (int slot = 0; slot < 6; slot++)
            {
                ColorUtility.TryParseHtmlString("#" + style.Fabrics[slot], out Color paint);
                palette.SetVector("_Fabric" + slot, linear ? paint.linear : paint);
            }

            foreach (string part in style.Parts)
            {
                string model = "Plush" + part;
                if (!importedModels.TryGetValue(model, out Mesh mesh))
                {
                    mesh = ReadModel(model, plush: true);
                    if (mesh == null)
                    {
                        Debug.LogError("Missing plush mesh " + model);
                        continue;
                    }
                    importedModels.Add(model, mesh);
                    rigidMeshes.Add(mesh);
                }
                var renderer = Model(doll, part, mesh, Color.white).GetComponent<MeshRenderer>();
                renderer.sharedMaterial = plushPaint;
                renderer.SetPropertyBlock(palette);
            }
            return doll;
        }

        // Keep the shadow on the shelf as the child turns the plush.
        internal void ShelfShadow(float x, float floor, float size)
        {
            var baseToy = Root("Shelf shadow", x, floor, size);
            GroundShadow(baseToy, 0);
            var shadow = baseToy.Root.Find("Contact shadow");
            if (shadow == null) return;
            shadow.localPosition = new Vector3(0, .015f, -.09f);
            shadow.localScale = new Vector3(1.27f, .154f, 1);
        }

        internal void DisplayShelves(bool book)
        {
            var shelf = Root("Maple display", .5f, .5f, 1);
            shelf.FitWidth = 1;
            Position(shelf);
            var maple = new Color32(246, 199, 149, 255);
            var edge = new Color32(255, 224, 182, 255);
            var blush = new Color32(242, 206, 193, 255);
            var inset = new Color32(204, 156, 135, 255);
            void Board(float x, float y, float z, float w, float h, float d, Color32 color)
                => Piece(shelf, PrimitiveType.Cube, x, y, z, w, h, d, color);

            Board(0,0,3.6f,14,8,.25f,inset);
            for (int i = -7; i <= 7; i++)
                Board(i*.9f,0,3.38f,.892f,8,.21f,blush);
            foreach (int side in new[] { -1, 1 })
                Board(side*6.29f,0,2,.37f,8,3,maple);
            foreach (float row in book ? new[] { .195f, .483f, .753f } : new[] { .20f, .90f })
            {
                float top = StageHeight * (row - .5f);
                Board(0,top-.19f,2.9f,12.5f,.56f,.32f,inset);
                Board(0,top-.165f,1.53f,12.65f,.36f,2.8f,maple);
                Board(0,top,.04f,12.64f,.082f,.12f,edge);
            }
            // Warm light garland above the display.
            for (int i = -24; i <= 24; i++)
            {
                float y = 2.54f + .23f*Mathf.Cos(i*Mathf.PI/8);
                float previous = 2.54f + .23f*Mathf.Cos((i-1)*Mathf.PI/8);
                float slope = y - previous;
                Piece(shelf, PrimitiveType.Cube, i*.25f-.125f,(y+previous)*.5f,1.15f,
                    Mathf.Sqrt(.0625f+slope*slope)+.014f,.022f,.04f,inset,Mathf.Atan2(slope,.25f)*Mathf.Rad2Deg);
                if (i % 2 == 0)
                    Piece(shelf, PrimitiveType.Sphere, i*.25f,y-.064f,1,.114f,.15f,.114f,
                        new Color32(255,245,175,255));
            }
            BakeRigidPieces(shelf.Root);
            if (shelfPaint == null)
            {
                shelfPaint = new Material(VertexPaint);
                shelfPaint.EnableKeyword("MAPLE_SHELF");
            }
            var surfaces = shelf.Root.Find("Batched toy surfaces");
            if (surfaces != null) surfaces.GetComponent<MeshRenderer>().sharedMaterial = shelfPaint;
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
