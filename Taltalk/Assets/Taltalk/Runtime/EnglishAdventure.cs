using Taltalk.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    public sealed partial class PracticeApp
    {
        private void ShowEnglishMap()
        {
            LeaveLesson();
            NewPage();
            SetBackdrop("Meadow");
            ReadMenu("EnglishMapGuide");
            AnimateScenery("Meadow");
            StoryHeading("영어 모험", .24f, .852f, .76f, .979f);
            WritingButton(page, "홈", .024f, .861f, .139f, .975f, WritingTone.Ivory, ShowHome, 25, WritingIcon.Kind.Back);
            ReplayButton(.816f, .864f, .974f, .975f, ReplayActivityInstruction, 22);
            var first = EnglishPortal(LessonMode.EnglishLowercase, "Meadow", .035f, WritingTone.Honey);
            EnglishPortal(LessonMode.EnglishUppercase, "Garden", .354f, WritingTone.Leaf);
            EnglishPortal(LessonMode.EnglishPictures, "FruitForest", .673f, WritingTone.Aqua);
            GuideToward((RectTransform)first.transform);
        }

        private Button EnglishPortal(LessonMode mode, string art, float left, WritingTone tone)
        {
            const float width = .292f;
            string title = WorldTitle(mode);
            string example = mode == LessonMode.EnglishLowercase ? "A → a" :
                mode == LessonMode.EnglishUppercase ? "a → A" : "그림 카드";
            AdventureCard(example, art, left, left + width, new Color32(244, 224, 177, 255), () => StartWorld(mode));
            var items = LessonPlan.Build(mode);
            var saved = ReadCheckpoint(mode);
            int answered = Mathf.Clamp(saved?.Index ?? 0, 0, items.Count);
            if (answered > 0)
                Label(page, $"{answered} / {items.Count}  ·  {(answered == items.Count ? "완료" : "이어서 하기")}",
                    20, left, .232f, left + width, .284f, Cream);
            return WritingButton(page, title, left + .028f, .091f, left + width - .028f, .222f,
                tone, () => StartWorld(mode), 28, WritingIcon.Kind.Next);
        }

        private void EnglishLetterCard(string letter, string answer, string cue)
        {
            var panel = Rect(page, "English letter card", .286f, .447f, .425f, .690f);
            ApplyWritingFrame(panel.gameObject.AddComponent<Image>(), WritingTone.Ivory);
            var glyph = Label(panel, letter, 84, .06f, .06f, .94f, .89f, Color.clear);
            glyph.fontStyle = FontStyle.Bold;
            EnglishReplayCard(panel, letter + " 듣기와 짝 보기", cue, $"{letter} · {answer}");
        }

        private void EnglishReplayCard(RectTransform panel, string caption, string cue, string example)
        {
            // Keep the sample about as wide as its card without crossing into the first answer.
            var sample = Plaque(example, 22, .271f, .354f, .456f, .432f);
            sample.fontStyle = FontStyle.Bold;
            var samplePanel = sample.transform.parent.gameObject;
            samplePanel.SetActive(displayedIndex == 0);
            var image = panel.GetComponent<Image>();
            image.raycastTarget = true;
            var badge = Rect(panel, "Hear the example", .735f, .74f, .985f, .987f);
            var badgeFrame = badge.gameObject.AddComponent<Image>();
            ApplyWritingFrame(badgeFrame, WritingTone.Honey);
            badgeFrame.raycastTarget = false;
            var speaker = Rect(badge, "Speaker", .10f, .18f, .90f, .86f).gameObject.AddComponent<WritingIcon>();
            speaker.Symbol = WritingIcon.Kind.Sound;
            speaker.color = new Color32(137, 83, 44, 255);
            speaker.raycastTarget = false;
            var button = panel.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() =>
            {
                if (!AcceptingAnswer) return;
                UseHelp(false);
                samplePanel.SetActive(true);
                childGuide?.Clock.ObserveInput();
                sound.Prompt(cue);
            });
            AccessibilityName(button, caption);
        }
    }
}
