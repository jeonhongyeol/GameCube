using System.Collections;
using System.Collections.Generic;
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
            toy.Wheels = new List<Transform>();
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

            AddTrainWheel(toy, -.52f, .38f);
            AddTrainWheel(toy, -.06f, .43f);
            AddTrainWheel(toy, .48f, .36f);
            return toy;
        }

        private void AddTrainWheel(Toy train, float x, float diameter)
        {
            var pivot = Joint("Rolling wheel", train.Root, new Vector3(x, -.38f, -.35f));
            var wheel = new Toy { Root = pivot };
            var tire = Piece(wheel, PrimitiveType.Cylinder, 0, 0, 0, diameter, .09f, diameter, TrainRed);
            tire.localRotation = Quaternion.Euler(90, 0, 0);
            for (int i = 0; i < 2; i++)
                Piece(wheel, PrimitiveType.Cube, 0, 0, -.057f, diameter * .72f, .044f, .04f, TrainGold, 45 + i * 90);
            Piece(wheel, PrimitiveType.Sphere, 0, 0, -.095f, .125f, .125f, .074f, TrainWood);
            train.Wheels.Add(pivot);
        }

        private void AddWagon(Toy train, float length)
        {
            float center = -1.0f - length * .5f;
            Piece(train, PrimitiveType.Cube, center, -.145f, 0, length, .22f, .71f, EngineBlue);
            Piece(train, PrimitiveType.Cube, center, .055f, 0, length + .055f, .16f, .78f, TrainWood);
            Piece(train, PrimitiveType.Cube, center, .032f, -.394f, length + .055f, .105f, .093f, TrainWood);
            Piece(train, PrimitiveType.Cube, center, .156f, .015f, length, .091f, .70f, new Color32(239, 181, 104, 255));
            Piece(train, PrimitiveType.Cube, center, .15f, .31f, length, .22f, .105f, TrainWood);
            Piece(train, PrimitiveType.Cube, center - length * .48f, .15f, 0, .11f, .22f, .76f, TrainWood);
            Piece(train, PrimitiveType.Cube, -.83f, -.13f, .02f, .4f, .08f, .16f, TrainGold);
            AddTrainWheel(train, center - length * .33f, .34f);
            AddTrainWheel(train, center + length * .33f, .34f);
        }

        internal Toy WordTrain(bool animate)
        {
            var train = BuildTrain(.851f, .468f, 1.59f);
            train.FitWidth = 1.59f;
            train.Root.localRotation = Quaternion.Euler(7, -4, 0);
            Position(train);
            AddWagon(train, 2.96f);
            BakeRigidPieces(train.Root);
            StartSteam(train, animate);
            return train;
        }

        internal Toy LetterBlock(Vector2 position, int palette)
        {
            var block = Root("Raised wood letter block", position.x, position.y, 1.39f);
            block.FitWidth = 1.39f;
            Position(block);
            Color32 paint = palette switch
            {
                0 => new Color32(244, 184, 69, 255), 1 => new Color32(125, 193, 122, 255),
                2 => EngineBlue, _ => TrainWood
            };
            Color32 face = palette switch
            {
                0 => new Color32(255, 223, 143, 255), 1 => new Color32(187, 222, 145, 255),
                2 => new Color32(165, 218, 234, 255), _ => new Color32(249, 211, 154, 255)
            };
            Piece(block, PrimitiveType.Cube, 0, -.066f, .05f, .89f, .89f, .592f, new Color32(151, 101, 62, 255));
            Piece(block, PrimitiveType.Cube, 0, -.01f, 0, .93f, .933f, .589f, paint);
            Piece(block, PrimitiveType.Cube, 0, .035f, -.301f, .773f, .77f, .061f, face);
            block.Root.localRotation = Quaternion.Euler(10, -11, 0);
            BakeRigidPieces(block.Root);
            return block;
        }

        internal void LetterTray()
        {
            var tray = Root("3D letter tray", .565f, .079f, 1.28f);
            tray.FitWidth = 1.28f;
            Position(tray);
            Piece(tray, PrimitiveType.Cube, 0, -.211f, .065f, 4.98f, .34f, 1.48f, TrainWood);
            Piece(tray, PrimitiveType.Cube, 0, -.149f, -.076f, 4.87f, .16f, 1.31f, new Color32(198, 131, 66, 255));
            Piece(tray, PrimitiveType.Cube, 0, -.278f, -.589f, 4.99f, .185f, .16f, new Color32(239, 181, 104, 255));
            Piece(tray, PrimitiveType.Cube, 0, .004f, .624f, 4.99f, .165f, .16f, new Color32(248, 199, 122, 255));
            foreach (int side in new[] { -1, 1 })
                Piece(tray, PrimitiveType.Cube, side * 2.402f, -.121f, .014f, .175f, .202f, 1.37f, TrainWood);
            tray.Root.localRotation = Quaternion.Euler(21, 0, 0);
            BakeRigidPieces(tray.Root);
        }

        internal void FollowTile(Toy toy, RectTransform tile, float tip = 0, float lift = 0)
        {
            if (toy == null) return;
            var view = pageSpace;
            Vector2 p = view.InverseTransformPoint(tile.position);
            toy.Position = Rect.PointToNormalized(view.rect, p);
            Position(toy);
            toy.Root.localScale = new Vector3(toy.Root.localScale.x, toy.FitWidth, toy.FitWidth) * (1 + lift * .16f);
            toy.Root.localRotation = Quaternion.Euler(10 - 24 * lift, -11 + 33 * lift, tip);
            if (landscapes != null && lift > 0)
            {
                var position = toy.Root.localPosition;
                var cameraPosition = stageCamera.transform.localPosition;
                float depth = -.80f * lift;
                // Enlarge the block as it moves toward the camera, with its label still centered.
                position.x += (position.x - cameraPosition.x) * depth / CameraDistance;
                position.y += (position.y - cameraPosition.y) * depth / CameraDistance;
                position.z = depth;
                toy.Root.localPosition = position;
            }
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
                puff.localPosition = new Vector3(.43f - t * t * .76f, .813f + .89f * t, .085f + .183f * t);
                puff.localScale = new Vector3(size, size * .69f, size * .75f);
            }
        }

        private void ShiftToy(Toy toy, Vector2 destination)
        {
            float distance = (destination.x - toy.Position.x) * StageHeight * lastAspect;
            toy.Position = destination;
            Position(toy);
            if (toy.Wheels == null) return;
            float radius = .2f * toy.Root.localScale.x;
            toy.Roll -= distance / radius * Mathf.Rad2Deg;
            foreach (var wheel in toy.Wheels) wheel.localRotation = Quaternion.Euler(0, 0, toy.Roll);
        }

        internal void DeliverWord(Toy train, Toy prefix, Toy answer, params RectTransform[] cargo)
        {
            if (train != null) StartCoroutine(DepartWithWord(train, prefix, answer, cargo));
        }

        private IEnumerator DepartWithWord(Toy train, Toy prefix, Toy answer, RectTransform[] cargo)
        {
            yield return new WaitForSecondsRealtime(.22f);
            float start = train.Position.x;
            float previous = start;
            for (float elapsed = 0; elapsed < .91f;)
            {
                if (!world.activeSelf || (Application.isMobilePlatform && !Application.isFocused))
                {
                    yield return null;
                    continue;
                }
                elapsed += Mathf.Min(.10f, Time.unscaledDeltaTime);
                float next = start + .257f * Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / .91f));
                float shift = next - previous;
                ShiftToy(train, new Vector2(next, train.Position.y));
                if (prefix != null) ShiftToy(prefix, prefix.Position + Vector2.right * shift);
                if (answer != null) ShiftToy(answer, answer.Position + Vector2.right * shift);
                float panelWidth = pageSpace.rect.width;
                foreach (RectTransform placard in cargo)
                    placard.anchoredPosition += Vector2.right * (shift * panelWidth);
                previous = next;
                yield return null;
            }
        }
    }
}
