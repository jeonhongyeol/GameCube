using System.Collections;
using System.Collections.Generic;
using Taltalk.Core;
using UnityEngine;

namespace Taltalk
{
    internal sealed partial class ToyStage
    {
        private static readonly Color32 TrainRed = new Color32(200, 74, 49, 255);
        private static readonly Color32 TrainTeal = new Color32(44, 146, 129, 255);
        private static readonly Color32 TrainGold = new Color32(246, 188, 70, 255);
        private static readonly Color32 TrainWood = new Color32(225, 159, 87, 255);
        private static readonly Color32 EngineBlue = new Color32(80, 161, 201, 255);
        private readonly List<Transform> steam = new List<Transform>(5);
        private float steamAge;

        private Toy BuildTrain(float x, float y, float size)
        {
            var toy = Root("Wooden locomotive", x, y, size);
            toy.Wheels = new List<(Transform Pivot, float Radius)>();
            if (!AttachTrainModel(toy, "Locomotive", Vector3.zero, Vector3.one))
            {
                Piece(toy, PrimitiveType.Cube, .025f, -.19f, .025f, 1.64f, .24f, .69f, TrainTeal);
                Piece(toy, PrimitiveType.Cube, .007f, -.074f, .018f, 1.61f, .104f, .73f, TrainWood);
                // An open cab exposes the cabin through the side and front instead of painting on a window.
                Piece(toy, PrimitiveType.Cube, -.41f, .090f, .004f, .64f, .312f, .553f, TrainWood);
                Piece(toy, PrimitiveType.Cube, -.41f, .405f, .245f, .62f, .36f, .07f, new Color32(184, 117, 63, 255));
                foreach (float post in new[] { -.678f, -.143f })
                {
                    Piece(toy, PrimitiveType.Cube, post, .419f, -.232f, .110f, .386f, .104f, TrainWood);
                    Piece(toy, PrimitiveType.Cube, post, .419f, .22f, .110f, .386f, .103f, TrainWood);
                }
                Piece(toy, PrimitiveType.Cube, -.406f, .662f, 0, .803f, .176f, .687f, TrainRed, 1);
                Piece(toy, PrimitiveType.Cube, -.407f, .707f, -.02f, .76f, .105f, .626f, new Color32(237, 113, 79, 255));
                Piece(toy, PrimitiveType.Cube, -.411f, .245f, -.266f, .554f, .054f, .087f, TrainGold);
                Piece(toy, PrimitiveType.Cube, -.411f, .579f, -.257f, .555f, .065f, .073f, TrainWood);
                Piece(toy, PrimitiveType.Cylinder, .262f, .205f, .008f, .572f, .436f, .576f, EngineBlue, 90);
                Piece(toy, PrimitiveType.Cylinder, .126f, .205f, .008f, .592f, .027f, .597f, TrainGold, 90);
                Piece(toy, PrimitiveType.Cylinder, .622f, .205f, .008f, .600f, .070f, .610f, TrainRed, 90);
                Piece(toy, PrimitiveType.Cylinder, .702f, .205f, .008f, .540f, .034f, .547f, TrainGold, 90);
                Piece(toy, PrimitiveType.Sphere, .756f, .211f, -.061f, .116f, .210f, .210f, TrainGold);
                Piece(toy, PrimitiveType.Cylinder, .429f, .54f, .013f, .173f, .177f, .179f, EngineBlue);
                Piece(toy, PrimitiveType.Cylinder, .429f, .697f, .013f, .291f, .082f, .290f, EngineBlue);
                Piece(toy, PrimitiveType.Cylinder, .429f, .771f, .013f, .299f, .031f, .299f, TrainGold);
                Piece(toy, PrimitiveType.Sphere, .091f, .49f, .019f, .219f, .295f, .221f, TrainGold);
                Piece(toy, PrimitiveType.Cube, .777f, -.244f, .013f, .478f, .219f, .753f, TrainRed, 11);
                Piece(toy, PrimitiveType.Cube, -.085f, -.364f, -.447f, 1.065f, .085f, .060f, TrainWood, 3);
            }

            AddTrainWheel(toy, -.52f, .38f);
            AddTrainWheel(toy, -.06f, .43f);
            AddTrainWheel(toy, .48f, .36f);
            return toy;
        }

        private void AddTrainWheel(Toy train, float x, float diameter)
        {
            var pivot = Joint("Rolling wheel", train.Root, new Vector3(x, -.38f, -.35f));
            var wheel = new Toy { Root = pivot };
            if (!AttachTrainModel(wheel, "Wheel", Vector3.zero, Vector3.one * diameter))
            {
                var tire = Piece(wheel, PrimitiveType.Cylinder, 0, 0, 0, diameter, .09f, diameter, TrainRed);
                tire.localRotation = Quaternion.Euler(90, 0, 0);
                for (int i = 0; i < 2; i++)
                    Piece(wheel, PrimitiveType.Cube, 0, 0, -.057f, diameter * .72f, .044f, .04f, TrainGold, 45 + i * 90);
                Piece(wheel, PrimitiveType.Sphere, 0, 0, -.095f, .125f, .125f, .074f, TrainWood);
            }

            train.Wheels.Add((pivot, diameter * .5f));
        }

        private void AddWagon(Toy train, float length)
        {
            float center = -1.0f - length * .5f;
            if (!AttachTrainModel(train, "Wagon", new Vector3(center, 0, 0), new Vector3(length, 1, 1)))
            {
                Piece(train, PrimitiveType.Cube, center, -.145f, 0, length, .22f, .71f, EngineBlue);
                Piece(train, PrimitiveType.Cube, center, .055f, 0, length + .055f, .16f, .78f, TrainWood);
                Piece(train, PrimitiveType.Cube, center, .032f, -.394f, length + .055f, .105f, .093f, TrainWood);
                Piece(train, PrimitiveType.Cube, center, .156f, .015f, length, .091f, .70f, new Color32(239, 181, 104, 255));
                Piece(train, PrimitiveType.Cube, center, .15f, .31f, length, .22f, .105f, TrainWood);
                Piece(train, PrimitiveType.Cube, center - length * .48f, .15f, 0, .11f, .22f, .76f, TrainWood);
            }

            Piece(train, PrimitiveType.Cube, -.83f, -.13f, .02f, .4f, .08f, .16f, TrainGold);
            AddTrainWheel(train, center - length * .33f, .34f);
            AddTrainWheel(train, center + length * .33f, .34f);
        }

        internal Toy WordTrain(bool animate, int syllables = 2)
        {
            var train = BuildTrain(.875f, .468f, 1.54f);
            train.FitWidth = 1.54f;
            train.Root.localRotation = Quaternion.Euler(7, -4, 0);
            Position(train);
            AddWagon(train, syllables >= 3 ? 3.66f : 3.28f);
            BakeRigidPieces(train.Root);
            StartSteam(train, animate);
            return train;
        }

        internal const float LetterSize = 1.39f, CompactLetterSize = 1.16f;
        internal Toy LetterBlock(Vector2 position, int palette, bool compact)
        {
            float size = compact ? CompactLetterSize : LetterSize;
            var block = Root("Raised wood letter block", position.x, position.y, size);
            block.FitWidth = size;
            block.IsChoiceBlock = true;
            Position(block);
            Color32 paint = palette switch
            {
                0 => new Color32(246, 185, 68, 255), 1 => new Color32(120, 194, 118, 255),
                2 => new Color32(78, 166, 208, 255), _ => new Color32(230, 164, 89, 255)
            };
            Color32 rim = palette switch
            {
                0 => new Color32(198, 132, 42, 255), 1 => new Color32(78, 134, 79, 255),
                2 => new Color32(49, 118, 156, 255), _ => new Color32(166, 108, 59, 255)
            };
            Color32 face = palette switch
            {
                0 => new Color32(255, 228, 153, 255), 1 => new Color32(194, 229, 156, 255),
                2 => new Color32(174, 224, 239, 255), _ => new Color32(252, 220, 166, 255)
            };
            // The center of the front face coincides with the canvas label.
            Piece(block, PrimitiveType.Cube, 0, -.032f, .385f, .90f, .89f, .592f, rim);
            Piece(block, PrimitiveType.Cube, 0, 0, .332f, .935f, .935f, .589f, paint);
            Piece(block, PrimitiveType.Cube, 0, .010f, .054f, .835f, .835f, .068f, rim);
            Piece(block, PrimitiveType.Cube, 0, 0, .026f, .78f, .78f, .062f, face);
            BakeRigidPieces(block.Root);
            return block;
        }

        internal void LetterTray()
        {
            var tray = Root("3D letter tray", .568f, .062f, 1.24f);
            tray.FitWidth = 1.24f;
            tray.BaseSize = 1.24f;
            tray.StageDepth = StageLandscape.LetterTrayDepth;
            Position(tray);
            Piece(tray, PrimitiveType.Cube, 0, -.211f, .065f, 4.85f, .32f, 1.38f, TrainWood);
            Piece(tray, PrimitiveType.Cube, 0, -.149f, -.076f, 4.74f, .16f, 1.22f, new Color32(198, 131, 66, 255));
            Piece(tray, PrimitiveType.Cube, 0, -.265f, -.545f, 4.86f, .185f, .16f, new Color32(239, 181, 104, 255));
            Piece(tray, PrimitiveType.Cube, 0, .004f, .585f, 4.86f, .165f, .16f, new Color32(248, 199, 122, 255));
            foreach (int side in new[] { -1, 1 })
                Piece(tray, PrimitiveType.Cube, side * 2.34f, -.121f, .014f, .175f, .202f, 1.28f, TrainWood);
            tray.Root.localRotation = Quaternion.Euler(19, 0, 0);
            BakeRigidPieces(tray.Root);
        }

        internal void FollowTile(Toy toy, RectTransform tile, float tip = 0, float lift = 0)
        {
            if (toy == null) return;
            var view = pageSpace;
            Vector2 p = view.InverseTransformPoint(tile.position);
            toy.Position = Rect.PointToNormalized(view.rect, p);
            toy.ChoiceLift = lift;
            toy.Angle = 0;
            toy.Root.localRotation = Quaternion.Euler(-14 * lift, 18 * lift, tip);
            Position(toy);
        }

        private void StartSteam(Toy train, bool animate)
        {
            if (!animate) return;
            for (int i = 0; i < 5; i++)
            {
                var cloud = Piece(train, PrimitiveType.Sphere, .426f, .853f, .060f, 0, 0, 0,
                    i % 2 == 0 ? new Color32(253, 244, 217, 255) : new Color32(255, 253, 233, 255));
                cloud.name = "Steam puff";
                steam.Add(cloud);
            }
        }

        private void AnimateSteam(float delta)
        {
            steamAge += delta;
            for (int i = 0; i < steam.Count; i++)
            {
                Transform puff = steam[i];
                if (puff == null) continue;
                float t = Mathf.Repeat(steamAge * .74f + i * .19f, 1);
                float size = (.18f + t * .22f) * Mathf.Sin(t * Mathf.PI);
                puff.localPosition = new Vector3(.43f - t * t * .90f + .068f * Mathf.Sin(9 * t), .813f + .89f * t, .085f + .183f * t);
                puff.localScale = new Vector3(size, size * .69f, size * .75f);
            }
        }

        private void ShiftToy(Toy toy, Vector2 destination)
        {
            float distance = (destination.x - toy.Position.x) * StageHeight * lastAspect;
            toy.Position = destination;
            Position(toy);
            if (toy.Wheels == null) return;
            float localDistance = distance / toy.Root.localScale.x;
            foreach (var (pivot, radius) in toy.Wheels)
                pivot.localRotation *= Quaternion.Euler(0, 0, -localDistance / radius * Mathf.Rad2Deg);
        }

        internal void DeliverWord(Toy train, Toy[] blocks, params RectTransform[] cargo)
        {
            if (train != null) StartCoroutine(DepartWithWord(train, blocks, cargo));
        }

        private IEnumerator DepartWithWord(Toy train, Toy[] blocks, RectTransform[] cargo)
        {
            yield return new WaitForSecondsRealtime(.22f);
            float start = train.Position.x;
            Vector2 previous = train.Position;
            for (float elapsed = 0; elapsed < .91f;)
            {
                if (!world.activeSelf || (Application.isMobilePlatform && !Application.isFocused))
                {
                    yield return null;
                    continue;
                }
                elapsed += Mathf.Min(.10f, Time.unscaledDeltaTime);
                float t = Mathf.Clamp01(elapsed / .91f);
                float roll = Mathf.SmoothStep(0, 1, t);
                var next = new Vector2(start + .257f * roll - .018f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 5)),
                    .468f + .006f * Mathf.Sin(roll * 8 * Mathf.PI) * Mathf.Sin(t * Mathf.PI));
                Vector2 shift = next - previous;
                ShiftToy(train, next);
                if (blocks != null)
                {
                    for (int i = 0; i < blocks.Length; i++)
                        if (blocks[i] != null) ShiftToy(blocks[i], blocks[i].Position + shift);
                }
                Vector2 panelShift = Vector2.Scale(shift, pageSpace.rect.size);
                foreach (RectTransform placard in cargo)
                    if (placard != null) placard.anchoredPosition += panelShift;
                previous = next;
                yield return null;
            }
        }
    }
}
