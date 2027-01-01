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
        internal Toy ShowDoll(int id, float x, float y, float size, bool animate, bool featured = false)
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

            plushClip ??= CastPose.Load("PlushPose", 11, 120);
            PlushActor actor = null;
            if (animate && plushClip != null)
            {
                actor = new PlushActor(doll.Root, plushClip, featured ? 0 : Mathf.Repeat(id * .618034f, 1));
                plushActors.Add(actor);
            }
            foreach (string part in style.Parts)
            {
                string model = "Plush" + part;
                string cacheKey = actor == null ? "Still" + model : model;
                if (!importedModels.TryGetValue(cacheKey, out Mesh mesh))
                {
                    mesh = ReadModel(model, plush: true, keepReadable: true);
                    if (mesh == null)
                    {
                        Debug.LogError("Missing plush mesh " + model);
                        continue;
                    }
                    plushParents[cacheKey] = actor == null ? 0 : FitPlush(part, mesh);
                    // Fit data is keyed to the authored vertex count, so fur is added after fitting.
                    // Eyes, beak and bows stay smooth. The cabinet is not a doll and is not groomed.
                    if (!PlushSmooth(part)) GroomRigid(mesh, face: part.IndexOf("Head", System.StringComparison.OrdinalIgnoreCase) >= 0
                        || part.IndexOf("Face", System.StringComparison.OrdinalIgnoreCase) >= 0);
                    mesh.UploadMeshData(true);
                    importedModels.Add(cacheKey, mesh);
                    rigidMeshes.Add(mesh);
                }
                var renderer = PlushPart(doll, actor, part, mesh, plushParents[cacheKey]);
                renderer.sharedMaterial = plushPaint;
                renderer.SetPropertyBlock(palette);
            }
            return doll;
        }

        private static bool PlushSmooth(string part)
        {
            return part.IndexOf("Eye", System.StringComparison.OrdinalIgnoreCase) >= 0
                || part.IndexOf("Beak", System.StringComparison.OrdinalIgnoreCase) >= 0
                || part.IndexOf("Bow", System.StringComparison.OrdinalIgnoreCase) >= 0
                || part.IndexOf("Hat", System.StringComparison.OrdinalIgnoreCase) >= 0
                || part.IndexOf("Cap", System.StringComparison.OrdinalIgnoreCase) >= 0
                || part.IndexOf("Crown", System.StringComparison.OrdinalIgnoreCase) >= 0
                || part.IndexOf("Wand", System.StringComparison.OrdinalIgnoreCase) >= 0
                || part.IndexOf("Glass", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // Keep the shadow on the shelf as the child turns the plush.
        internal Transform ShelfShadow(float x, float floor, float size)
        {
            var baseToy = Root("Shelf shadow", x, floor, size);
            GroundShadow(baseToy, 0);
            var shadow = baseToy.Root.Find("Contact shadow");
            if (shadow == null) return null;
            shadow.localPosition = new Vector3(0, .015f, -.09f);
            shadow.localScale = new Vector3(1.27f, .154f, 1);
            return shadow;
        }

        internal void DisplayShelves(bool book)
        {
            var shelf = Root("Maple display", .5f, .5f, 1);
            fullBleedShelf = shelf;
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

        private Material cabinetPaint, windowPaint;

        internal void ShowCabinet()
        {
            var cabinet = Root("Claw cabinet", .345f, .434f, 1);
            cabinet.FitWidth = 1;
            Position(cabinet);
            cabinetPaint = new Material(VertexPaint);
            cabinetPaint.EnableKeyword("CLAW_FINISH");
            AttachModel(cabinet, "ClawCabinet", Vector3.zero, Vector3.one);
            var glass = Resources.Load<Shader>("Taltalk/ClawWindow");
            if (glass == null || !glass.isSupported) return;
            windowPaint = new Material(glass);
            var pane = Model(cabinet, "Display glass", ShadowQuad(), Color.white);
            pane.localPosition = new Vector3(0, .10f, -1.33f);
            pane.localScale = new Vector3(6.42f, 3.45f, 1);
            pane.GetComponent<MeshRenderer>().sharedMaterial = windowPaint;
        }

        internal Toy ShowClaw(float x, float y)
        {
            var claw = Root("Claw arm", x, y, 1);
            AttachModel(claw, "ClawHead", Vector3.zero, Vector3.one);
            AttachModel(claw, "ClawLeft", new Vector3(-.20f, 0, -.15f), Vector3.one);
            AttachModel(claw, "ClawRight", new Vector3(.20f, 0, -.15f), Vector3.one);
            Piece(claw, PrimitiveType.Cube, 0, 0, 0, .075f, .5f, .08f,
                new Color32(52, 67, 88, 255)).name = "Cable";
            MoveClaw(claw, x, y, 0);
            return claw;
        }

        internal void MoveClaw(Toy claw, float x, float y, float grip)
        {
            MoveToy(claw, x, y, -1);
            float length = (.684f - y) * StageHeight;
            var cable = claw.Root.Find("Cable");
            cable.localPosition = new Vector3(0, length * .5f, 0);
            cable.localScale = new Vector3(.075f, length, .08f);
            float angle = Mathf.Lerp(14, -18, grip);
            SetFinger(claw.Root, "Blender ClawLeft", -angle);
            SetFinger(claw.Root, "Blender ClawRight", angle);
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
