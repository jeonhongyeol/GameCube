using System.Collections;
using Taltalk.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    public sealed partial class PracticeApp
    {
        private static readonly Color Wood = new Color32(109, 67, 40, 255);
        private static readonly Color Sky = new Color32(166, 214, 234, 255);
        private static readonly string[] NativeNumber = { "", "한", "두", "세", "네", "다섯" };
        private RawImage backdrop;
        private bool backdropHasPlaySurface;
        private FruitCountingRound counting;
        private Text countFeedback;
        private Text[] fruitTags;
        private RectTransform[] fruitTargets;
        private RectTransform countChoices;

        // Keep gameplay keys stable: they also select the camera, movement and sound.
        private static Texture2D SceneArt(string key)
        {
            string scene = key switch
            {
                "Garden" or "WritingGarden" => "SkyTerrace",
                "Meadow" => "MoonHollow",
                "Orchard" or "OrchardClean" => "HoneyVale",
                "RailwayMeadow" => "SteamHills",
                "CreekClean" => "WillowCreek",
                "SpaceClean" => "StarHarbor",
                "Theater/Stage0" => "VelvetStage",
                _ => key
            };
            var art = Resources.Load<Texture2D>("Taltalk/" + scene);
            return art == null && key != scene ? Resources.Load<Texture2D>("Taltalk/" + key) : art;
        }

        private void SetBackdrop(string image)
        {
            var texture = SceneArt(image);
            backdrop.texture = texture;
            backdrop.color = texture == null ? Sky : Color.white;
            backdropHasPlaySurface = image is "OrchardClean" or "TrainClean" or "RailwayMeadow" or "SpaceClean" or "CreekClean";
            if (page != null && !ReduceMotion)
            {
                if (storyEffects == null)
                    storyEffects = Rect(page, "Story motion", 0, 0, 1, 1).gameObject.AddComponent<StoryEffects>();
                storyEffects.Night = image is "Meadow" or "Theater/Stage0" or "Rest" or "SpaceClean";
                storyEffects.OpenSky = image.StartsWith("TrailVista") ||
                    image is "Orchard" or "Garden" or "AdventureGrove" or "WritingGarden" or "RailwayMeadow" or "CreekClean";
            }
            FrameBackdrop();
        }

        private void FrameBackdrop()
        {
            // Keep the table, tracks and trays under their 3D pieces as the aspect changes.
            FitArtwork(backdrop, .5f, writingScene ? .32f : .39f,
                minimumVisible: backdropHasPlaySurface ? .92f : 0);
        }

        private static void FitArtwork(RawImage image, float horizontalFocus, float verticalFocus,
            float? viewportAspect = null, float minimumVisible = 0)
        {
            if (image == null || image.texture == null) return;
            float view = viewportAspect ?? (float)Screen.width / Mathf.Max(1, Screen.height);
            float art = (float)image.texture.width / image.texture.height;
            float w = Mathf.Clamp(view / art, minimumVisible, 1);
            float h = Mathf.Clamp(art / view, minimumVisible, 1);
            image.uvRect = new UnityEngine.Rect((1 - w) * horizontalFocus, (1 - h) * verticalFocus, w, h);
        }

        private void ShowCounting(FruitQuestion question)
        {
            FruitKind kind = question.Fruit;
            string fruit = kind == FruitKind.Apple ? "사과" : kind == FruitKind.Pear ? "배" : "딸기";
            string asset = kind == FruitKind.Apple ? "Apple" : kind == FruitKind.Pear ? "Pear" : "Strawberry";
            BeginActivity("Orchard", question.Quantity == 0 ? "CountEmpty" : "Count" + asset);
            CreateStage("OrchardClean");
            counting = new FruitCountingRound(question);
            stage?.CountingFurniture(kind, question.Quantity);

            countFeedback = StoryPrompt(question.Quantity == 0 ? "어라, 접시가 비었네. 몇 개일까?" : "우리, 과일을 하나씩 세어 볼까?");
            fruitTags = new Text[counting.Question.Quantity];
            fruitTargets = new RectTransform[counting.Question.Quantity];
            var texture = Resources.Load<Texture2D>("Taltalk/" + asset);
            DrawFruit(texture, fruit, kind);

            int choiceIndex = 0;
            foreach (int choice in counting.Question.Choices)
            {
                float x = .307f + choiceIndex * .239f;
                NumberBlock(choice, x, () => SelectNumber(choice, fruit), .06f, .214f, choiceIndex);
                choiceIndex++;
            }
            WoodButton("다시 세기", .067f, .066f, .266f, .166f, Cream, ResetCounting);
            countChoices = Rect(page, "Number cards cue", .723f, .258f, .723f, .258f);
            NextFruitGuide();
        }

        private void NextFruitGuide(bool speakWhenQuiet = false)
        {
            for (int i = 0; i < fruitTags.Length; i++)
            {
                if (fruitTags[i].transform.parent.gameObject.activeSelf) continue;
                GuideToward(fruitTargets[i]);
                ChangeChildGuide("GuideCountTouch");
                return;
            }
            GuideToward(countChoices);
            ChangeChildGuide(fruitTags.Length == 0 ? "GuideCountEmpty" : "GuideCountChoose", speakWhenQuiet: speakWhenQuiet);
        }

        private void DrawFruit(Texture2D texture, string fruit, FruitKind kind)
        {
            int quantity = counting.Question.Quantity;
            if (quantity == 0) return;
            const float center = .605f;
            int columns = Mathf.Min(quantity > 10 ? 10 : 5, quantity);
            int rows = (quantity + columns - 1) / columns;
            float cell = Mathf.Min(.176f, .70f / columns);
            // Speech bubble occupies y .716-.840. Fruit hits used to reach .746 and cover the replay target.
            const float topEdge = .688f, bottomEdge = .36f, divider = .5795f;
            float artHeight = rows == 1 ? .26f : .122f;
            for (int i = 0; i < quantity; i++)
            {
                int index = i;
                int row = i / columns;
                int inRow = Mathf.Min(columns, quantity - row * columns);
                float x = center + (i % columns - (inRow - 1) / 2f) * cell;
                float y = ToyStage.CountingFruitY(quantity, row);
                float bottom = row == 0 && rows > 1 ? divider : bottomEdge;
                float top = row == 0 ? topEdge : divider;
                float halfWidth = cell * .495f;
                var hit = Rect(page, $"{fruit} {i + 1}", x - halfWidth, bottom, x + halfWidth, top);
                fruitTargets[i] = hit;
                var target = hit.gameObject.AddComponent<Image>();
                target.color = Color.clear;
                target.canvasRenderer.cullTransparentMesh = false;
                RectTransform visual = null;
                ToyStage.Toy toy = null;
                if (stage != null)
                {
                    float size = ToyStage.CountingFruitSize(quantity);
                    toy = stage.Fruit(kind, x, y, size);
                    if (!ReduceMotion && quantity <= 10) stage.Arrive(toy, i);
                }
                else if (texture != null)
                {
                    float low = (y - artHeight / 2 - bottom) / (top - bottom);
                    float high = (y + artHeight / 2 - bottom) / (top - bottom);
                    visual = Rect(hit, "Fruit art", .035f, low, .965f, high);
                    var art = visual.gameObject.AddComponent<FittedArtwork>();
                    art.texture = texture;
                    art.raycastTarget = false;
                }
                else
                    Label(hit, fruit, 26, 0, .2f, 1, .8f, Gold);

                var button = hit.gameObject.AddComponent<Button>();
                button.targetGraphic = target;
                button.transition = Selectable.Transition.None;
                AccessibilityName(button, $"{fruit} {i + 1}번");
                button.onClick.AddListener(() => CountFruit(index, visual, toy));

                float tagY = y - (rows == 1 ? .103f : .049f);
                float tagWidth = quantity > 10 ? .019f : .026f;
                var tag = Plaque("", quantity > 10 ? 21 : 25,
                    x - tagWidth, tagY - .032f, x + tagWidth, tagY + .02f);
                tag.transform.parent.gameObject.SetActive(false);
                fruitTags[i] = tag;
            }
        }

        private void CountFruit(int index, RectTransform fruit, ToyStage.Toy toy)
        {
            if (!AcceptingAnswer || !counting.TryCount(index, out int ordinal)) return;
            sound.SpeakCount(ordinal);
            if (!ReduceMotion)
            {
                stage?.ReactToProgress();
                stageCompanion?.Nod();
            }
            fruitTags[index].text = ordinal.ToString();
            fruitTags[index].transform.parent.gameObject.SetActive(true);
            NextFruitGuide(speakWhenQuiet: true);
            fruitTags[index].transform.parent.name = "Fruit count " + ordinal;
            countFeedback.text = ordinal == counting.Question.Quantity ? "모두 몇 개일까? 숫자를 골라 봐!" : $"{ordinal}개 세었어!";
            if (ReduceMotion) return;
            StartCoroutine(FruitTap((RectTransform)fruitTags[index].transform.parent, .36f));
            if (stage != null)
            {
                stage.Tap(toy);
                if (toy != null) stage.SparkleAt(toy.Position + Vector2.up * .095f, true);
            }
            else if (fruit != null) StartCoroutine(FruitTap(fruit, .23f));
        }

        private static IEnumerator FruitTap(RectTransform target, float amount)
        {
            const float duration = .39f;
            float elapsed = 0;
            while (target != null && target.gameObject.activeInHierarchy && elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float phase = Mathf.Clamp01(elapsed / duration);
                target.localScale = Vector3.one * (1 + amount * Mathf.Sin(phase * Mathf.PI));
                yield return null;
            }
            if (target != null) target.localScale = Vector3.one;
        }

        private void ResetCounting()
        {
            if (!AcceptingAnswer || !counting.ResetCount()) return;
            sound.Prompt(counting.Question.Quantity == 0 ? "CountEmpty" : "CountAgain");
            foreach (Text tag in fruitTags) tag.transform.parent.gameObject.SetActive(false);
            NextFruitGuide();
            PointChildGuide();
            countFeedback.text = counting.Question.Quantity == 0 ? "어라, 접시가 비었네. 몇 개일까?" : "우리, 과일을 하나씩 세어 볼까?";
        }

        private void SelectNumber(int choice, string fruit)
        {
            if (!AcceptingAnswer) return;
            CountAnswer answer = counting.Answer(choice);
            if (answer == CountAnswer.Ignored) return;
            if (answer == CountAnswer.Retry)
            {
                CountRetry();
                countFeedback.text = "괜찮아. 우리 함께 다시 세어 볼까?";
                string retry = fruitTags.Length == 0 ? "GuideCountEmpty" :
                    counting.Counted == fruitTags.Length ? "GuideCountRetry" : "GuideCountNoTapRetry";
                ChangeChildGuide(retry, speakWhenQuiet: true);
                PointChildGuide();
                return;
            }
            int n = counting.Question.Quantity;
            string total = n > 0 && n < NativeNumber.Length ? NativeNumber[n] + " 개" : n + "개";
            stage?.SparkleAt(new Vector2(.605f, n == 0 ? .48f : .58f), !ReduceMotion);
            CompleteQuestion($"{fruit}가 {total}야!", countFeedback, LessonSound.TotalCue(n));
        }

        private Text Plaque(string text, int size, float l, float b, float r, float t)
        {
            // Photoreal backdrops leave a flat plate. Seat the plaque with the same contact as the buttons.
            Text label = Label(page, text, size, l, b, r, t, Cream);
            var plate = label.transform.parent.GetComponent<Image>();
            ApplyWoodSurface(plate, Cream);
            // A cream chip on a painted trail otherwise sits flat against the photograph.
            var seat = plate.gameObject.AddComponent<Shadow>();
            seat.effectColor = new Color32(42, 24, 12, 188);
            seat.effectDistance = new Vector2(2.2f, -13f);
            return label;
        }

        private RectTransform NumberBlock(int number, float x, UnityEngine.Events.UnityAction select,
            float bottom = .106f, float top = .256f, int palette = 0)
        {
            Color tint = palette == 1 ? Green : palette == 2 ? Sky : Gold;
            if (stage != null)
            {
                var glyph = WordLetter(number.ToString(), new Vector2(x + .0585f, (bottom + top) / 2), palette, out var block);
                block.KeepOnRefresh = true;
                var target = glyph.transform.parent.GetComponent<Image>();
                target.raycastTarget = true;
                target.canvasRenderer.cullTransparentMesh = false;
                var selectNumber = target.gameObject.AddComponent<Button>();
                selectNumber.targetGraphic = target;
                selectNumber.transition = Selectable.Transition.None;
                selectNumber.onClick.AddListener(select);
                return target.rectTransform;
            }
            var tile = Rect(page, number.ToString(), x, bottom, x + .117f, top);
            var face = tile.gameObject.AddComponent<Image>();
            ApplyWoodSurface(face, tint);
            var caption = Label(tile, number.ToString(), 60, .09f, .14f, .91f, .93f, Color.clear);
            caption.fontStyle = FontStyle.Bold;
            var button = tile.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.onClick.AddListener(select);
            return tile;
        }

        private void ApplyWoodSurface(Image image, Color tint)
        {
            WritingTone tone = tint == Green ? WritingTone.Leaf
                : tint == Gold ? WritingTone.Honey
                : tint == Sky ? WritingTone.Ivory
                : WritingTone.Ivory;
            ApplyWritingFrame(image, tone);
        }

        private Button WoodButton(string text, float l, float b, float r, float t, Color color, UnityEngine.Events.UnityAction action, int size = 33)
        {
            var frame = Rect(page, text, l, b, r, t);
            var edge = frame.gameObject.AddComponent<Image>();
            ApplyWoodSurface(edge, color);
            Color textColor = color == Green ? new Color32(43, 84, 46, 255)
                : color == Sky ? new Color32(31, 78, 99, 255)
                : new Color32(118, 66, 31, 255);
            var caption = Label(frame, text, size, .065f, .16f, .935f, .94f, Color.clear);
            caption.color = textColor;
            StyleMenuText(caption);
            var highlight = caption.gameObject.AddComponent<Shadow>();
            highlight.effectColor = new Color32(255, 250, 228, 155);
            highlight.effectDistance = new Vector2(0, -1.6f);
            var button = frame.gameObject.AddComponent<Button>();
            button.targetGraphic = edge;
            var colors = button.colors;
            colors.pressedColor = new Color(.92f, .89f, .84f, 1f);
            button.colors = colors;
            button.onClick.AddListener(action);
            if (!ReduceMotion) frame.gameObject.AddComponent<WoodButtonFeedback>();
            return button;
        }
    }
}
