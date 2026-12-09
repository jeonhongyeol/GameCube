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
        private FruitCountingRound counting;
        private Text countFeedback;
        private Text[] fruitTags;

        private void SetBackdrop(string image)
        {
            backdrop.texture = Resources.Load<Texture2D>("Taltalk/" + image);
            backdrop.color = backdrop.texture != null ? Color.white : Sky;
            FrameBackdrop();
        }

        private void FrameBackdrop() => FitArtwork(backdrop, .23f, .43f);

        private static void FitArtwork(RawImage image, float horizontalFocus, float verticalFocus)
        {
            if (image == null || image.texture == null) return;
            float view = (float)Screen.width / Mathf.Max(1, Screen.height);
            float art = (float)image.texture.width / image.texture.height;
            float w = Mathf.Min(1, view / art);
            float h = Mathf.Min(1, art / view);
            image.uvRect = new UnityEngine.Rect((1 - w) * horizontalFocus, (1 - h) * verticalFocus, w, h);
        }

        private void ShowCounting(FruitQuestion question)
        {
            FruitKind kind = question.Fruit;
            string fruit = kind == FruitKind.Apple ? "사과" : kind == FruitKind.Pear ? "배" : "딸기";
            BeginActivity("Orchard", $"{fruit}가 몇 개일까?", "Count");
            stage = ToyStage.Attach(page);
            if (stage != null && Resources.Load<Texture2D>("Taltalk/OrchardClean") != null)
            {
                SetBackdrop("OrchardClean");
                stage.Mori();
            }
            counting = new FruitCountingRound(question);
            string asset = kind == FruitKind.Apple ? "Apple" : kind == FruitKind.Pear ? "Pear" : "Strawberry";

            countFeedback = Plaque(question.Quantity == 0 ? "빈 접시야. 숫자를 골라 봐!" : "하나씩 누르고 세어 봐!",
                23, .055f, .552f, .307f, .666f);
            fruitTags = new Text[counting.Question.Quantity];
            var texture = Resources.Load<Texture2D>("Taltalk/" + asset);
            DrawFruit(texture, fruit, kind);

            int choiceIndex = 0;
            foreach (int choice in counting.Question.Choices)
            {
                float x = .437f + (choiceIndex++ * .147f);
                NumberBlock(choice, x, () => SelectNumber(choice, fruit));
            }
            WoodButton("다시 세기", .067f, .066f, .266f, .166f, Cream, ResetCounting);
        }

        private void DrawFruit(Texture2D texture, string fruit, FruitKind kind)
        {
            int quantity = counting.Question.Quantity;
            if (quantity == 0) return;
            const float center = .635f;
            int columns = Mathf.Min(5, quantity);
            int rows = (quantity + columns - 1) / columns;
            float cell = Mathf.Min(.176f, .58f / columns);
            float height = rows == 1 ? .29f : .118f;
            for (int i = 0; i < quantity; i++)
            {
                int index = i;
                int row = i / columns;
                int inRow = Mathf.Min(columns, quantity - row * columns);
                float x = center + (i % columns - (inRow - 1) / 2f) * cell;
                float y = rows == 1 ? .525f : .647f - row * (rows == 2 ? .177f : .116f);
                var hit = Rect(page, $"{fruit} {i + 1}", x - cell*.46f, y-height/2, x + cell*.46f, y+height/2);
                var target = hit.gameObject.AddComponent<Image>();
                target.color = Color.clear;
                target.canvasRenderer.cullTransparentMesh = false;
                RectTransform visual = null;
                ToyStage.Toy toy = null;
                if (stage != null)
                {
                    float size = rows > 1 ? .69f : quantity > 3 ? 1.05f : 1.64f;
                    toy = stage.Fruit(kind, x, y, size);
                }
                else if (texture != null)
                {
                    visual = Rect(hit, "Fruit art", 0, 0, 1, 1);
                    var art = visual.gameObject.AddComponent<RawImage>();
                    art.texture = texture;
                    art.raycastTarget = false;
                    var fit = visual.gameObject.AddComponent<AspectRatioFitter>();
                    fit.aspectRatio = (float)texture.width / texture.height;
                    fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                }
                else
                    Label(hit, fruit, 26, 0, .2f, 1, .8f, Gold);

                var button = hit.gameObject.AddComponent<Button>();
                button.targetGraphic = target;
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => CountFruit(index, visual, toy));

                float tagY = y - (rows == 1 ? .145f : .056f);
                var tag = Label(page, "", 25, x - .026f, tagY-.035f, x + .026f, tagY+.025f, Cream);
                tag.transform.parent.gameObject.SetActive(false);
                fruitTags[i] = tag;
            }
        }

        private void CountFruit(int index, RectTransform fruit, ToyStage.Toy toy)
        {
            if (!AcceptingAnswer || !counting.TryCount(index, out int ordinal)) return;
            fruitTags[index].text = ordinal.ToString();
            fruitTags[index].transform.parent.gameObject.SetActive(true);
            countFeedback.text = ordinal == counting.Question.Quantity ? "모두 몇 개일까? 숫자를 골라 봐!" : $"{ordinal}개 세었어!";
            if (ReduceMotion) return;
            if (stage != null) stage.Tap(toy);
            else if (fruit != null) StartCoroutine(FruitTap(fruit));
        }

        private static IEnumerator FruitTap(RectTransform target)
        {
            const float duration = .20f;
            float elapsed = 0;
            while (target != null && target.gameObject.activeInHierarchy && elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float phase = Mathf.Clamp01(elapsed / duration);
                target.localScale = Vector3.one * (1 + .10f * Mathf.Sin(phase * Mathf.PI));
                yield return null;
            }
            if (target != null) target.localScale = Vector3.one;
        }

        private void ResetCounting()
        {
            if (!AcceptingAnswer || !counting.ResetCount()) return;
            foreach (Text tag in fruitTags) tag.transform.parent.gameObject.SetActive(false);
            countFeedback.text = counting.Question.Quantity == 0 ? "빈 접시야. 숫자를 골라 봐!" : "하나씩 누르고 세어 봐!";
        }

        private void SelectNumber(int choice, string fruit)
        {
            if (!AcceptingAnswer) return;
            CountAnswer answer = counting.Answer(choice);
            if (answer == CountAnswer.Ignored) return;
            if (answer == CountAnswer.Retry)
            {
                countFeedback.text = "하나씩 다시 세어 볼까?";
                return;
            }
            int n = counting.Question.Quantity;
            string total = n > 0 && n < NativeNumber.Length ? NativeNumber[n] + " 개" : n + "개";
            CompleteQuestion($"{fruit}가 {total}야!", countFeedback);
        }

        private Text Plaque(string text, int size, float l, float b, float r, float t)
        {
            Text label = Label(page, text, size, l, b, r, t, Cream);
            var frame = label.transform.parent.gameObject.AddComponent<Outline>();
            frame.effectColor = Wood;
            frame.effectDistance = new Vector2(4, -5);
            return label;
        }

        private void NumberBlock(int number, float x, UnityEngine.Events.UnityAction select)
        {
            Texture2D texture = Resources.Load<Texture2D>("Taltalk/NumberBlock");
            if (texture == null)
            {
                WoodButton(number.ToString(), x, .106f, x + .117f, .256f, Gold, select, 51);
                return;
            }

            var slot = Rect(page, number.ToString(), x, .106f, x + .117f, .256f);
            var tile = Rect(slot, "Wooden number", 0, 0, 1, 1);
            var art = tile.gameObject.AddComponent<RawImage>();
            art.texture = texture;
            var fit = tile.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = (float)texture.width / texture.height;
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            Label(tile, number.ToString(), 58, .10f, .10f, .88f, .91f, Color.clear);
            var button = tile.gameObject.AddComponent<Button>();
            button.targetGraphic = art;
            button.onClick.AddListener(select);
        }

        private void WoodButton(string text, float l, float b, float r, float t, Color color, UnityEngine.Events.UnityAction action, int size = 33)
        {
            var frame = Rect(page, text, l, b, r, t);
            var edge = frame.gameObject.AddComponent<Image>();
            edge.sprite = woodFrame;
            if (woodFrame != null) edge.type = Image.Type.Sliced;
            edge.color = woodFrame != null ? color : Wood;
            var shadow = frame.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .27f);
            shadow.effectDistance = new Vector2(2, -7);
            Label(frame, text, size, .048f, .10f, .952f, .95f, woodFrame != null ? Color.clear : color);
            var button = frame.gameObject.AddComponent<Button>();
            button.targetGraphic = edge;
            button.onClick.AddListener(action);
        }
    }
}
