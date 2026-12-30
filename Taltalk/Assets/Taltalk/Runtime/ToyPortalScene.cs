using Taltalk.Core;
using System.Collections.Generic;
using UnityEngine;

namespace Taltalk
{
    internal sealed partial class ToyStage
    {
        private readonly List<Toy> portalToys = new List<Toy>(10);
        private float portalAge;
        private int portalLetterCount;

        internal void BuildPortalToys(bool animate, bool threeCards)
        {
            if (threeCards)
            {
                // Keep the centre seam free for the jumping companion.
                PortalLetter("G", .097f, .595f, .69f, animate);
                PortalLetter("N", .164f, .434f, .67f, animate);
                PortalLetter("Vowel", .24f, .575f, .74f, animate);
                PortalLetter("1", .449f, .504f, .68f, animate);
                PortalLetter("2", .514f, .65f, .73f, animate);
                PortalLetter("3", .593f, .575f, .72f, animate);
                PortalLetter("A", .751f, .521f, .69f, animate);
                PortalLetter("B", .82f, .521f, .69f, animate);
                PortalLetter("C", .889f, .521f, .69f, animate);
                var apple = Fruit(FruitKind.Apple, .575f, .408f, .48f);
                if (animate) portalToys.Add(apple);
                return;
            }
            PortalLetter("G", .138f, .593f, .8f, animate);
            PortalLetter("N", .27f, .469f, .8f, animate);
            PortalLetter("Vowel", .359f, .584f, .8f, animate);
            PortalLetter("1", .654f, .552f, .79f, animate);
            PortalLetter("2", .748f, .671f, .78f, animate);
            PortalLetter("3", .844f, .574f, .8f, animate);
            AddLantern(.088f, .405f, .63f, animate);
            var fruit = Fruit(FruitKind.Apple, .889f, .404f, .55f);
            if (animate) portalToys.Add(fruit);
        }

        private void PortalLetter(string key, float x, float y, float size, bool animate)
        {
            var letter = Root("Garden letter " + key, x, y, Mathf.Min(size, .465f * lastAspect));
            AttachModel(letter, "Portal" + key, Vector3.zero, Vector3.one);
            letter.Root.localRotation = Quaternion.Euler(6, -12, 0);
            if (animate)
            {
                portalToys.Add(letter);
                portalLetterCount++;
            }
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
                if (i < portalLetterCount)
                {
                    float sway = Mathf.Sin(portalAge * 1.55f + i * .77f);
                    Position(toy);
                    toy.Root.localPosition += Vector3.up * (.055f * sway);
                    toy.Root.localRotation = Quaternion.Euler(6, -12 + 7 * sway, 4 * sway);
                    continue;
                }
                float t = portalAge * (1.55f + i * .042f) + i * 1.03f;
                Position(toy);
                toy.Root.localPosition += new Vector3(.068f * Mathf.Sin(t * .75f), .138f * Mathf.Sin(t), 0);
                toy.Root.localRotation = Quaternion.Euler(8 + 8 * Mathf.Sin(t * .75f), -18 + 14 * Mathf.Cos(t), 7 * Mathf.Sin(t));
            }
        }
    }
}
