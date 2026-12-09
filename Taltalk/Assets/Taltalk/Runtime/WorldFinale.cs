using System.Collections;
using Taltalk.Core;
using UnityEngine;

namespace Taltalk
{
    public sealed partial class PracticeApp
    {
        private void ShowWorldFinale(LessonMode mode, bool firstArrival)
        {
            switch (mode)
            {
                case LessonMode.HangulSounds: CreateStage("Meadow"); break;
                case LessonMode.HangulWords: CreateStage("TrainClean"); break;
                case LessonMode.HangulWriting: CreateStage("Garden"); break;
                case LessonMode.Operations: CreateStage("SpaceClean"); break;
                case LessonMode.Counting:
                case LessonMode.BigCounting:
                case LessonMode.Comparing:
                    CreateStage(mode == LessonMode.Comparing ? "CreekClean" : "OrchardClean");
                    if (firstArrival) CelebrateStage();
                    return;
                default: return;
            }

            bool animate = firstArrival && !ReduceMotion;
            stage?.PresentFinale(mode, animate);
            if (animate) CelebrateStage();

            string story = mode == LessonMode.HangulSounds ? "초원의 등불이 모두 켜졌어!" :
                mode == LessonMode.HangulWords ? "기차가 화물을 배달했어!" :
                mode == LessonMode.HangulWriting ? "무지개 다리가 완성됐어!" : "블록 로켓이 출발했어!";
            Plaque(story, 24, .29f, .11f, .65f, .218f);
        }
    }

    internal sealed partial class ToyStage
    {
        private static readonly Color32 Glow = new Color32(255, 224, 119, 255);
        private static readonly Color32 Walnut = new Color32(132, 81, 45, 255);

        internal void PresentFinale(LessonMode mode, bool animate)
        {
            switch (mode)
            {
                case LessonMode.HangulSounds: LightMeadow(animate); break;
                case LessonMode.HangulWords: DeliverCargo(animate); break;
                case LessonMode.HangulWriting: BuildBridge(animate); break;
                case LessonMode.Operations: LaunchRocket(animate); break;
            }
        }

        private void LightMeadow(bool animate)
        {
            for (int i = 0; i < 3; i++)
            {
                var lamp = Root("Meadow lantern", .381f + .104f * i, .27f, .59f);
                Piece(lamp, PrimitiveType.Cube, 0, .29f, 0, .74f, .15f, .69f, Walnut);
                Piece(lamp, PrimitiveType.Cube, 0, -.29f, 0, .73f, .15f, .69f, Walnut);
                Piece(lamp, PrimitiveType.Cube, 0, 0, 0, .55f, .50f, .48f, new Color32(84, 65, 63, 255));
                Transform light = Piece(lamp, PrimitiveType.Sphere, 0, 0, -.19f, .49f, .47f, .29f, Glow);
                RevealAfter(light, animate ? .19f + i * .18f : 0);
            }
        }

        private void DeliverCargo(bool animate)
        {
            const float stop = .67f;
            var train = BuildTrain(animate ? .35f : stop, .278f, 1.13f);
            Piece(train, PrimitiveType.Cube, -.94f, -.07f, .01f, .57f, .30f, .55f, Walnut);
            Piece(train, PrimitiveType.Cube, -.91f, .19f, -.01f, .41f, .42f, .40f, Glow, 7);
            if (animate) StartCoroutine(Travel(train, new Vector2(stop, .278f), .88f, 0));
        }

        private void BuildBridge(bool animate)
        {
            var colors = new Color32[]
            {
                new Color32(229, 113, 94, 255), new Color32(245, 158, 96, 255), Glow,
                new Color32(143, 195, 116, 255), new Color32(130, 197, 220, 255),
                new Color32(165, 143, 209, 255)
            };
            var bridge = Root("Rainbow bridge", .56f, .251f, .92f);
            for (int i = 0; i < colors.Length; i++)
            {
                float angle = (i + .5f) * Mathf.PI / colors.Length;
                Transform slat = Piece(bridge, PrimitiveType.Cube, -Mathf.Cos(angle) * 1.49f,
                    Mathf.Sin(angle) * .69f, 0, .57f, .29f, .56f, colors[i], 41 - i * 16.4f);
                RevealAfter(slat, animate ? .15f + i * .115f : 0);
            }
        }

        private void LaunchRocket(bool animate)
        {
            var red = new Color32(212, 84, 66, 255);
            var shell = new Color32(243, 202, 137, 255);
            var window = new Color32(85, 175, 217, 255);
            var rocket = Root("Block rocket", .56f, animate ? .243f : .44f, 1.10f);
            Piece(rocket, PrimitiveType.Cylinder, 0, .15f, .02f, .57f, .40f, .58f, shell);
            Piece(rocket, PrimitiveType.Sphere, 0, .61f, .04f, .56f, .44f, .58f, red);
            Piece(rocket, PrimitiveType.Cube, -.28f, -.19f, .03f, .20f, .41f, .24f, red, -30);
            Piece(rocket, PrimitiveType.Cube, .28f, -.19f, .03f, .20f, .41f, .24f, red, 30);
            Piece(rocket, PrimitiveType.Sphere, 0, .24f, -.28f, .27f, .27f, .10f, window);
            Piece(rocket, PrimitiveType.Sphere, 0, -.42f, .05f, .22f, .35f, .23f, Glow);
            if (animate) StartCoroutine(Travel(rocket, new Vector2(.56f, .44f), .95f, 0));
        }

        private void RevealAfter(Transform piece, float seconds)
        {
            if (seconds <= 0) return;
            piece.gameObject.SetActive(false);
            StartCoroutine(RevealPiece(piece, seconds));
        }

        private static IEnumerator RevealPiece(Transform piece, float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            if (piece != null) piece.gameObject.SetActive(true);
        }
    }
}
