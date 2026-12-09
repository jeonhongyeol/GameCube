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

        private Toy BuildTrain(float x, float y, float size)
        {
            var toy = Root("Wooden locomotive", x, y, size);
            toy.Wheels = new List<Transform>();
            Piece(toy, PrimitiveType.Cube, 0, -.18f, .04f, 1.52f, .28f, .64f, TrainTeal);
            Piece(toy, PrimitiveType.Cube, -.40f, .24f, 0, .59f, .73f, .54f, TrainRed);
            Piece(toy, PrimitiveType.Cube, -.40f, .64f, 0, .72f, .15f, .65f, TrainTeal);
            Piece(toy, PrimitiveType.Cube, -.43f, .34f, -.265f, .31f, .31f, .024f, TrainGold);
            Piece(toy, PrimitiveType.Cube, -.43f, .34f, -.281f, .23f, .23f, .015f, new Color32(86, 62, 54, 255));
            Piece(toy, PrimitiveType.Cylinder, .31f, .18f, 0, .54f, .39f, .55f, TrainTeal, 90);
            Piece(toy, PrimitiveType.Cylinder, .62f, .18f, 0, .57f, .075f, .58f, TrainGold, 90);
            Piece(toy, PrimitiveType.Cylinder, .42f, .51f, .01f, .19f, .18f, .19f, TrainRed);
            Piece(toy, PrimitiveType.Cylinder, .42f, .70f, .01f, .31f, .06f, .31f, TrainGold);
            Piece(toy, PrimitiveType.Cube, .78f, -.22f, .02f, .43f, .21f, .73f, TrainRed, 8);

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
            Piece(train, PrimitiveType.Cube, center, -.095f, 0, length, .22f, .71f, TrainRed);
            Piece(train, PrimitiveType.Cube, center, .055f, 0, length + .055f, .16f, .78f, TrainWood);
            Piece(train, PrimitiveType.Cube, center, .15f, .31f, length, .22f, .105f, TrainWood);
            Piece(train, PrimitiveType.Cube, center - length * .48f, .15f, 0, .11f, .22f, .76f, TrainWood);
            Piece(train, PrimitiveType.Cube, -.83f, -.13f, .02f, .4f, .08f, .16f, TrainGold);
            AddTrainWheel(train, center - length * .33f, .34f);
            AddTrainWheel(train, center + length * .33f, .34f);
        }

        internal Toy WordTrain()
        {
            var train = BuildTrain(.896f, .423f, 1.46f);
            AddWagon(train, 3.15f);
            return train;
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

        internal void DeliverWord(Toy train, Toy picture, params RectTransform[] placards)
        {
            if (train != null) StartCoroutine(DepartWithWord(train, picture, placards));
        }

        private IEnumerator DepartWithWord(Toy train, Toy picture, RectTransform[] placards)
        {
            float start = train.Position.x;
            float previous = start;
            float panelWidth = ((RectTransform)transform).rect.width;
            for (float elapsed = 0; elapsed < .88f; elapsed += Time.unscaledDeltaTime)
            {
                float next = start + .219f * Mathf.SmoothStep(0, 1, elapsed / .88f);
                float shift = next - previous;
                ShiftToy(train, new Vector2(next, train.Position.y));
                if (picture != null) ShiftToy(picture, picture.Position + Vector2.right * shift);
                foreach (RectTransform placard in placards)
                    placard.anchoredPosition += Vector2.right * (shift * panelWidth);
                previous = next;
                yield return null;
            }
        }
    }
}
