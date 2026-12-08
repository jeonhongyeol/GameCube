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

        private void FrameBackdrop()
        {
            if (backdrop == null || backdrop.texture == null) return;
            float view = (float)Screen.width / Mathf.Max(1, Screen.height);
            float art = (float)backdrop.texture.width / backdrop.texture.height;
            float w = Mathf.Min(1, view / art);
            float h = Mathf.Min(1, art / view);
            backdrop.uvRect = new UnityEngine.Rect((1 - w) * .23f, (1 - h) * .43f, w, h);
        }

        private void ShowHome()
        {
            NewPage();
            SetBackdrop("Orchard");
            Plaque("톡톡! 숫자한글 탐험대", 53, .25f, .74f, .94f, .92f);
            Plaque("무엇을 해 볼까?", 31, .30f, .61f, .89f, .71f);
            WoodButton("과일 세기", .39f, .34f, .62f, .53f, Green, () => ShowCounting(0));
            WoodButton("자유 따라쓰기", .67f, .34f, .91f, .53f, Gold, ShowCatalog);
        }

        private void ShowCounting(int questionIndex)
        {
            var lesson = FruitQuestion.Starter;
            NewPage();
            SetBackdrop("Orchard");
            WoodButton("홈", .025f, .862f, .128f, .964f, Cream, ShowHome);
            if (questionIndex == lesson.Count)
            {
                Plaque("과일 세기 완료!", 52, .28f, .64f, .92f, .82f);
                Plaque("다섯 문제를 풀었어!", 33, .35f, .41f, .87f, .56f);
                WoodButton("다시 세기", .42f, .12f, .79f, .26f, Green, () => ShowCounting(0));
                return;
            }

            counting = new FruitCountingRound(lesson[questionIndex]);
            FruitKind kind = counting.Question.Fruit;
            string fruit = kind == FruitKind.Apple ? "사과" : kind == FruitKind.Pear ? "배" : "딸기";
            string asset = kind == FruitKind.Apple ? "Apple" : kind == FruitKind.Pear ? "Pear" : "Strawberry";

            Plaque($"{questionIndex + 1}번째 문제", 24, .48f, .897f, .78f, .976f);
            Text title = Label(page, $"{fruit}가 몇 개일까?", 54, .30f, .716f, .95f, .879f, Color.clear);
            title.color = Cream;
            var titleEdge = title.gameObject.AddComponent<Outline>();
            titleEdge.effectColor = Wood;
            titleEdge.effectDistance = new Vector2(3, -4);
            countFeedback = Plaque("하나씩 누르고 세어 봐!", 23, .055f, .552f, .307f, .666f);
            fruitTags = new Text[counting.Question.Quantity];
            var texture = Resources.Load<Texture2D>("Taltalk/" + asset);
            DrawFruit(texture, fruit);

            int choiceIndex = 0;
            foreach (int choice in counting.Question.Choices)
            {
                float x = .437f + (choiceIndex++ * .147f);
                NumberBlock(choice, x, () => SelectNumber(choice, questionIndex, fruit));
            }
            WoodButton("다시 세기", .067f, .066f, .266f, .166f, Cream, ResetCounting);
        }

        private void DrawFruit(Texture2D texture, string fruit)
        {
            int quantity = counting.Question.Quantity;
            float cell = Mathf.Min(.182f, .57f / quantity);
            float center = .625f;
            for (int i = 0; i < quantity; i++)
            {
                int index = i;
                float x = center + (i - (quantity - 1) / 2f) * cell;
                var hit = Rect(page, $"{fruit} {i + 1}", x - cell*.47f, .38f, x + cell*.47f, .677f);
                var visual = Rect(hit, "Fruit art", .025f, .035f, .975f, .975f);
                var art = visual.gameObject.AddComponent<RawImage>();
                art.texture = texture;
                Graphic target = art;
                if (texture == null)
                {
                    art.enabled = false;
                    Text fallback = Label(visual, fruit, 26, 0, .2f, 1, .8f, Gold);
                    target = fallback.transform.parent.GetComponent<Image>();
                    target.raycastTarget = true;
                }
                else
                {
                    var fit = visual.gameObject.AddComponent<AspectRatioFitter>();
                    fit.aspectRatio = (float)texture.width / texture.height;
                    fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                }
                var button = hit.gameObject.AddComponent<Button>();
                button.targetGraphic = target;
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => CountFruit(index, visual));

                var tag = Label(page, "", 27, x - .025f, .31f, x + .025f, .382f, Cream);
                tag.transform.parent.gameObject.SetActive(false);
                fruitTags[i] = tag;
            }
        }

        private void CountFruit(int index, RectTransform fruit)
        {
            if (!counting.TryCount(index, out int ordinal)) return;
            fruitTags[index].text = ordinal.ToString();
            fruitTags[index].transform.parent.gameObject.SetActive(true);
            countFeedback.text = ordinal == counting.Question.Quantity ? "모두 몇 개일까? 숫자를 골라 봐!" : $"{ordinal}개 세었어!";
            StartCoroutine(FruitTap(fruit));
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
            if (!counting.ResetCount()) return;
            foreach (Text tag in fruitTags) tag.transform.parent.gameObject.SetActive(false);
            countFeedback.text = "하나씩 누르고 세어 봐!";
        }

        private void SelectNumber(int choice, int questionIndex, string fruit)
        {
            CountAnswer answer = counting.Answer(choice);
            if (answer == CountAnswer.Ignored) return;
            if (answer == CountAnswer.Retry)
            {
                countFeedback.text = "하나씩 다시 세어 볼까?";
                return;
            }
            countFeedback.text = $"{fruit}가 {NativeNumber[counting.Question.Quantity]} 개야!";
            WoodButton("다음", .874f, .106f, .975f, .256f, Green, () => ShowCounting(questionIndex + 1));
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
            edge.color = Wood;
            var shadow = frame.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .27f);
            shadow.effectDistance = new Vector2(2, -7);
            Text label = Label(frame, text, size, .048f, .10f, .952f, .95f, color);
            var face = label.transform.parent.GetComponent<Image>();
            var button = frame.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.onClick.AddListener(action);
        }
    }
}
