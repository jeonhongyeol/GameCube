using System.Collections;
using Taltalk.Core;
using UnityEngine;

namespace Taltalk
{
    public sealed partial class PracticeApp
    {
        private static IEnumerator LowerChapterSign(RectTransform panel)
        {
            for (float t = 0; t < .47f && panel != null && panel.gameObject.activeInHierarchy; t += Time.unscaledDeltaTime)
            {
                float left = 1 - t / .47f;
                panel.anchoredPosition = Vector2.up * (left * left * 94);
                yield return null;
            }
            if (panel != null) panel.anchoredPosition = Vector2.zero;
        }

        private void ShowWorldFinale(LessonMode mode, bool firstArrival)
        {
            string backdrop = mode switch
            {
                LessonMode.HangulSounds or LessonMode.HangulPictures or LessonMode.EnglishLowercase or LessonMode.EnglishUppercase or LessonMode.EnglishPictures => "Meadow",
                LessonMode.HangulWords => "RailwayMeadow",
                LessonMode.HangulWriting => "WritingGarden",
                LessonMode.Operations => "SpaceClean",
                LessonMode.Comparing => "CreekClean",
                _ => "OrchardClean"
            };
            CreateStage(backdrop);
            if (mode == LessonMode.HangulWords && stage == null) SetBackdrop("TrainClean");

            bool animate = firstArrival && !ReduceMotion;
            if (storyEffects != null && !ReduceMotion) storyEffects.Festive = true;
            stage?.PresentFinale(mode, animate);
            if (animate)
            {
                stage?.BeginFinaleCamera();
                CelebrateStage();
            }

            string story = mode switch
            {
                LessonMode.HangulSounds => "초원의 등불이 모두 켜졌어!",
                LessonMode.HangulPictures => "그림에 맞는 낱말을 모두 찾았어!",
                LessonMode.EnglishLowercase or LessonMode.EnglishUppercase => "알파벳 짝을 모두 찾았어!",
                LessonMode.EnglishPictures => "그림 속 영어 단어를 모두 찾았어!",
                LessonMode.HangulWords => "기차가 화물을 배달했어!",
                LessonMode.HangulWriting => "무지개 다리가 완성됐어!",
                LessonMode.Operations => "블록 로켓이 출발했어!",
                LessonMode.Counting => "과일을 바구니에 가득 담았어!",
                LessonMode.BigCounting => "과일을 많이 세는 모험을 마쳤어!",
                LessonMode.Comparing => "시소 계곡의 양쪽을 살펴봤어!",
                _ => null
            };
            if (story != null) Plaque(story, 24, .32f, .145f, .74f, .232f);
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
                case LessonMode.HangulSounds:
                case LessonMode.EnglishLowercase:
                case LessonMode.EnglishUppercase:
                case LessonMode.EnglishPictures:
                case LessonMode.HangulPictures: LightMeadow(animate); break;
                case LessonMode.HangulWords: DeliverCargo(animate); break;
                case LessonMode.HangulWriting: BuildBridge(animate); break;
                case LessonMode.Operations: LaunchRocket(animate); break;
                case LessonMode.Counting:
                case LessonMode.BigCounting:
                    CelebrateHarvest(animate);
                    break;
                case LessonMode.Comparing:
                    Seesaw(.62f, .237f, 1.48f);
                    break;
            }
            RewardStars(animate);
            if (animate)
            {
                SparkleAt(new Vector2(.465f, .52f), true);
                SparkleAt(new Vector2(.725f, .57f), true);
                SparkleAt(new Vector2(.39f, .74f), true);
            }
        }

        private void LightMeadow(bool animate)
        {
            for (int i = 0; i < 3; i++)
            {
                var light = MakeLantern(.421f + .13f * i, .248f, .69f, lit: true);
                RevealAfter(light, animate ? .19f + i * .18f : 0);
            }
        }

        private void DeliverCargo(bool animate)
        {
            const float stop = .857f, track = .464f;
            var train = BuildTrain(animate ? .67f : stop, track, 1.60f);
            train.FitWidth = 1.60f;
            Position(train);
            train.Root.localRotation = Quaternion.Euler(7, -4, 0);
            AddWagon(train, 2.55f);
            Piece(train, PrimitiveType.Cube, -1.53f, .345f, -.04f, .57f, .51f, .55f, TrainGold, -7f);
            Piece(train, PrimitiveType.Cube, -2.20f, .350f, -.02f, .58f, .55f, .49f, TrainTeal, 6f);
            Piece(train, PrimitiveType.Cube, -2.86f, .361f, .01f, .57f, .562f, .49f, TrainRed, -9f);
            BakeRigidPieces(train.Root);
            StartSteam(train, animate);
            if (animate) StartCoroutine(Travel(train, new Vector2(stop, track), 1.20f, 0));
        }

        private void CelebrateHarvest(bool animate)
        {
            var basket = Root("Harvest basket", .63f, .249f, 1.06f);
            Piece(basket, PrimitiveType.Cube, 0, 0, .075f, 2.6f, .49f, .78f, TrainWood);
            Piece(basket, PrimitiveType.Cube, 0, .17f, -.37f, 2.64f, .11f, .16f, Walnut);
            for (int i = 0; i < 3; i++)
            {
                var fruit = Fruit(FruitKind.Apple, .54f + i * .083f, .292f, .63f);
                if (animate) StartCoroutine(Travel(fruit, fruit.Position, .55f + i * .13f, .028f));
            }
        }

        private void RewardStars(bool animate)
        {
            for (int i = 0; i < 3; i++)
            {
                var star = Root("Chapter reward star", .399f + i * .148f, .626f + (i == 1 ? .021f : 0), i == 1 ? .91f : .78f);
                Model(star, "Gold reward mesh", StoryStar(), Glow);
                for (int side = -1; side <= 1; side += 2)
                    Piece(star, PrimitiveType.Sphere, side * .095f, .057f, -.145f, .049f, .074f, .035f, Walnut);
                Piece(star, PrimitiveType.Sphere, 0, -.063f, -.146f, .108f, .069f, .037f, Walnut);
                Piece(star, PrimitiveType.Sphere, .007f, -.075f, -.164f, .058f, .029f, .018f,
                    new Color32(245, 154, 125, 255));
                if (animate) StartCoroutine(RevealReward(star, .18f + i * .16f));
            }
        }

        private static IEnumerator RevealReward(Toy star, float delay)
        {
            Vector3 full = star.Root.localScale;
            star.Root.localScale = Vector3.zero;
            yield return new WaitForSecondsRealtime(delay);
            for (float elapsed = 0; elapsed < .40f; elapsed += Time.unscaledDeltaTime)
            {
                float t = Mathf.Clamp01(elapsed / .40f);
                star.Root.localScale = full * (Mathf.SmoothStep(0, 1, t) + .22f * Mathf.Sin(t * Mathf.PI));
                star.Root.localRotation = Quaternion.Euler(0, (1 - t) * 70, (1 - t) * -15);
                yield return null;
            }
            star.Root.localScale = full;
            star.Root.localRotation = Quaternion.identity;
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
