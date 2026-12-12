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
                LessonMode.HangulWordToPicture or LessonMode.HangulInitialSound => "Meadow",
                LessonMode.HangulWords or LessonMode.HangulWordBuild => "RailwayMeadow",
                LessonMode.HangulWriting => "WritingGarden",
                LessonMode.Operations or LessonMode.Equations => "SpaceClean",
                LessonMode.Comparing or LessonMode.Sequences => "CreekClean",
                _ => "OrchardClean"
            };
            CreateStage(backdrop, finale: true);
            if (mode == LessonMode.HangulWords && stage == null) SetBackdrop("TrainClean");

            bool animate = firstArrival && !ReduceMotion;
            if (storyEffects != null && !ReduceMotion) storyEffects.Festive = true;
            stage?.PresentFinale(mode, animate);
            if (stage == null)
            {
                var prize = Rect(page, "Illustrated finale", .393f, .259f, .747f, .681f)
                    .gameObject.AddComponent<FittedArtwork>();
                prize.texture = PictureArt.Load(mode == LessonMode.Review ? "StickerLantern" : StickerArt(mode));
                prize.raycastTarget = false;
                if (animate) StartCoroutine(UnfoldSticker(prize.rectTransform, .08f));
            }
            if (animate)
            {
                stage?.BeginFinaleCamera();
                CelebrateStage();
            }

            string story = mode switch
            {
                LessonMode.HangulSounds => "초원의 등불이 모두 켜졌어!",
                LessonMode.HangulPictures => "그림에 맞는 낱말을 모두 찾았어!",
                LessonMode.HangulWordToPicture => "그림을 찾아 등불을 밝혔어!",
                LessonMode.HangulInitialSound => "첫소리로 초원을 밝혔어!",
                LessonMode.HangulWordBuild => "조립한 낱말을 기차에 실었어!",
                LessonMode.Sequences => "순서대로 다리를 놓았어!",
                LessonMode.Equations => "계산을 마치고 로켓 출발!",
                LessonMode.Review => "다시 도전해서 별을 모았어!",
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
                case LessonMode.HangulWordToPicture:
                case LessonMode.HangulInitialSound:
                case LessonMode.EnglishLowercase:
                case LessonMode.EnglishUppercase:
                case LessonMode.EnglishPictures:
                case LessonMode.HangulPictures: LightMeadow(animate); break;
                case LessonMode.HangulWordBuild:
                case LessonMode.HangulWords: DeliverCargo(animate); break;
                case LessonMode.Sequences:
                case LessonMode.HangulWriting: BuildBridge(animate); break;
                case LessonMode.Equations:
                case LessonMode.Operations: LaunchRocket(animate); break;
                case LessonMode.Counting:
                case LessonMode.BigCounting:
                    CelebrateHarvest(animate);
                    break;
                case LessonMode.Comparing:
                    Seesaw(.576f, .302f, 1.48f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var rider = new Toy { Root = Joint("Seesaw rider", scaleBeam.Root, new Vector3(side * 1.02f, .444f, 0)) };
                        Piece(rider, PrimitiveType.Sphere, 0, 0, 0, .48f, .48f, .48f, side < 0 ? TrainGold : TrainTeal);
                        for (int eye = -1; eye <= 1; eye += 2)
                            Piece(rider, PrimitiveType.Sphere, eye * .079f, .025f, -.224f, .044f, .064f, .041f, Walnut);
                        Piece(rider, PrimitiveType.Sphere, 0, -.062f, -.229f, .068f, .036f, .038f, Walnut);
                    }
                    BakeRigidPieces(scaleBeam.Root);
                    if (animate) StartCoroutine(RideSeesaw());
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

        private IEnumerator RideSeesaw()
        {
            for (float age = 0; scaleBeam != null; age += Mathf.Min(.05f, Time.unscaledDeltaTime))
            {
                scaleBeam.Root.localRotation = Quaternion.Euler(0, 0, 12f * Mathf.Sin(age * 2.7f));
                yield return null;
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
                var destination = new Vector2(.54f + i * .083f, .314f);
                var fruit = Fruit((FruitKind)i, animate ? .319f : destination.x, animate ? .411f : destination.y, .63f);
                if (animate) StartCoroutine(TossFruit(fruit, destination, i));
            }
        }

        private IEnumerator TossFruit(Toy fruit, Vector2 destination, int order)
        {
            fruit.Root.gameObject.SetActive(false);
            yield return new WaitForSecondsRealtime(.58f + order * .33f);
            fruit.Root.gameObject.SetActive(true);
            yield return Travel(fruit, destination, .62f, .115f);
            SparkleAt(destination, true);
            ReactToProgress();
        }

        private void RewardStars(bool animate)
        {
            for (int i = 0; i < 3; i++)
            {
                var star = Root("Chapter reward star", .399f + i * .148f, .602f + (i == 1 ? .021f : 0), i == 1 ? .91f : .78f);
                Model(star, "Gold reward mesh", StoryStar(), Glow);
                for (int side = -1; side <= 1; side += 2)
                    Piece(star, PrimitiveType.Sphere, side * .095f, .057f, -.145f, .049f, .074f, .035f, Walnut);
                Piece(star, PrimitiveType.Sphere, 0, -.063f, -.146f, .108f, .069f, .037f, Walnut);
                Piece(star, PrimitiveType.Sphere, .007f, -.075f, -.164f, .058f, .029f, .018f,
                    new Color32(245, 154, 125, 255));
                if (animate) StartCoroutine(RevealReward(star, .18f + i * .16f));
            }
        }

        private IEnumerator RevealReward(Toy star, float delay)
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
            for (float age = 0; star.Root != null; age += Time.unscaledDeltaTime)
            {
                Position(star);
                float bounce = Mathf.Sin(age * 3.8f);
                star.Root.localPosition += new Vector3(0, .065f * bounce, -.12f * (1 - bounce));
                star.Root.localRotation = Quaternion.Euler(0, 15 * Mathf.Sin(age * 2), 7 * bounce);
                yield return null;
            }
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
            var exhaust = Joint("Rocket exhaust", rocket.Root, new Vector3(0, -.32f, .05f));
            var flame = new Toy { Root = exhaust };
            Piece(flame, PrimitiveType.Sphere, 0, -.18f, 0, .26f, .49f, .23f, new Color32(255, 136, 56, 255));
            Piece(flame, PrimitiveType.Sphere, 0, -.12f, -.065f, .17f, .31f, .18f, Glow);
            BakeRigidPieces(rocket.Root);
            if (animate) StartCoroutine(LiftOff(rocket, exhaust));
        }

        private IEnumerator LiftOff(Toy rocket, Transform exhaust)
        {
            for (float age = 0; rocket.Root != null; age += Mathf.Min(.05f, Time.unscaledDeltaTime))
            {
                float launch = Mathf.SmoothStep(0, 1, (age - .35f) / .85f);
                float hover = Mathf.Sin(age * 3.6f);
                float shake = Mathf.Sin(age * 51) * (1 - launch);
                rocket.Position = new Vector2(.56f + .003f * shake + .012f * launch * Mathf.Sin(age * 2),
                    .272f + .168f * launch + .009f * hover);
                Position(rocket);
                rocket.Root.localRotation = Quaternion.Euler(0, 12 * hover, 3 * shake - 5 * launch * hover);
                exhaust.localScale = new Vector3(1, .94f + .25f * Mathf.Sin(age * 29) + .54f * (1 - launch), 1);
                yield return null;
            }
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
            if (piece == null) yield break;
            Vector3 size = piece.localScale;
            Vector3 rest = piece.localPosition;
            piece.gameObject.SetActive(true);
            for (float elapsed = 0; elapsed < .35f; elapsed += Time.unscaledDeltaTime)
            {
                float t = elapsed / .35f;
                float settle = (1 - t) * (1 - t);
                piece.localScale = size * (1 - settle + .18f * Mathf.Sin(t * Mathf.PI));
                piece.localPosition = rest + Vector3.up * (.48f * settle);
                yield return null;
            }
            piece.localScale = size;
            piece.localPosition = rest;
        }
    }
}
