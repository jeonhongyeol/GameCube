using System.Collections.Generic;
using Taltalk.Core;
using UnityEngine;

namespace Taltalk
{
    internal sealed partial class ToyStage
    {
        private readonly List<Toy> portalToys = new List<Toy>(8);
        private float portalAge;

        internal void BuildPortalToys(bool animate, bool threeCards)
        {
            var gold = new Color32(250, 186, 69, 255);
            var warm = new Color32(255, 222, 127, 255);
            var green = new Color32(140, 208, 126, 255);
            if (threeCards)
            {
                AddRune(GlyphCatalog.For(0)[0], new Vector2(.091f, .588f), .91f, gold, animate);
                AddRune(GlyphCatalog.For(0)[1], new Vector2(.165f, .483f), .87f, warm, animate);
                AddRune(GlyphCatalog.For(1)[0], new Vector2(.242f, .595f), .88f, gold, animate);
                AddRune(GlyphCatalog.For(3)[1], new Vector2(.439f, .55f), .93f, new Color32(246, 123, 98, 255), animate);
                AddRune(GlyphCatalog.For(3)[2], new Vector2(.51f, .652f), .93f, warm, animate);
                AddRune(GlyphCatalog.For(3)[3], new Vector2(.584f, .56f), .93f, green, animate);
                AddLantern(.087f, .395f, .53f, animate);
                var apple = Fruit(FruitKind.Apple, .575f, .408f, .48f);
                if (animate) portalToys.Add(apple);
                return;
            }
            AddRune(GlyphCatalog.For(0)[0], new Vector2(.138f, .593f), 1.04f, gold, animate);
            AddRune(GlyphCatalog.For(0)[1], new Vector2(.270f, .469f), 1.00f, warm, animate);
            AddRune(GlyphCatalog.For(1)[0], new Vector2(.359f, .584f), .99f, gold, animate);
            AddRune(GlyphCatalog.For(3)[1], new Vector2(.654f, .552f), 1.08f, new Color32(246, 123, 98, 255), animate);
            AddRune(GlyphCatalog.For(3)[2], new Vector2(.748f, .671f), 1.03f, warm, animate);
            AddRune(GlyphCatalog.For(3)[3], new Vector2(.844f, .574f), 1.10f, green, animate);
            AddLantern(.088f, .405f, .63f, animate);
            var fruit = Fruit(FruitKind.Apple, .889f, .404f, .55f);
            if (animate) portalToys.Add(fruit);
        }

        private void AddRune(Glyph glyph, Vector2 position, float size, Color32 pigment, bool animate)
        {
            var tile = Root("Floating " + glyph.Name, position.x, position.y, size);
            foreach (var stroke in glyph.Cells[0])
            {
                InkPoint last = stroke[0];
                for (int i = 1; i < stroke.Length; i++)
                {
                    InkPoint end = stroke[i];
                    if (i < stroke.Length - 1 && InkPoint.Distance(last, end) < .07) continue;
                    var a = new Vector2((float)last.X - .5f, .5f - (float)last.Y);
                    var b = new Vector2((float)end.X - .5f, .5f - (float)end.Y);
                    Vector2 middle = (a + b) * .5f;
                    float roll = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
                    float length = (b - a).magnitude;
                    Piece(tile, PrimitiveType.Cube, middle.x, middle.y, 0, length + .15f, .162f, .24f, pigment, roll);
                    Piece(tile, PrimitiveType.Cube, middle.x, middle.y, -.13f, length + .11f, .102f, .054f,
                        Color.Lerp(pigment, Color.white, .34f), roll);
                    last = end;
                }
            }
            tile.Root.localRotation = Quaternion.Euler(8, -19, 6);
            BakeRigidPieces(tile.Root);
            if (animate) portalToys.Add(tile);
        }

        internal void AddLantern(float x, float y, float size, bool animate)
        {
            var lantern = Root("Hanging lantern", x, y, size);
            var wood = new Color32(163, 99, 48, 255);
            var edges = new Color32(212, 136, 62, 255);
            Piece(lantern, PrimitiveType.Cube, 0, 0, .02f, .53f, .64f, .44f, new Color32(255, 222, 133, 255));
            Piece(lantern, PrimitiveType.Cube, 0, -.36f, .01f, .63f, .15f, .56f, wood);
            Piece(lantern, PrimitiveType.Cube, 0, .38f, .01f, .63f, .16f, .57f, wood);
            Piece(lantern, PrimitiveType.Cube, 0, .51f, .01f, .36f, .14f, .41f, edges);
            Piece(lantern, PrimitiveType.Cylinder, 0, .64f, .01f, .08f, .17f, .08f, edges);
            for (int side = -1; side <= 1; side += 2)
            {
                Piece(lantern, PrimitiveType.Cube, side * .255f, .01f, -.24f, .065f, .72f, .08f, wood);
                Piece(lantern, PrimitiveType.Cube, side * .215f, .005f, -.257f, .029f, .55f, .025f, edges);
            }
            Piece(lantern, PrimitiveType.Sphere, -.072f, .06f, -.241f, .22f, .35f, .034f, new Color32(255, 249, 213, 255));
            BakeRigidPieces(lantern.Root);
            if (animate) portalToys.Add(lantern);
        }

        private void AnimatePortalToys(float delta)
        {
            portalAge += delta;
            for (int i = 0; i < portalToys.Count; i++)
            {
                var toy = portalToys[i];
                if (toy.Root == null) continue;
                float t = portalAge * (1.55f + i * .042f) + i * 1.03f;
                Position(toy);
                toy.Root.localPosition += new Vector3(.068f * Mathf.Sin(t * .75f), .138f * Mathf.Sin(t), 0);
                toy.Root.localRotation = Quaternion.Euler(8 + 8 * Mathf.Sin(t * .75f), -18 + 14 * Mathf.Cos(t), 7 * Mathf.Sin(t));
            }
        }
    }
}
