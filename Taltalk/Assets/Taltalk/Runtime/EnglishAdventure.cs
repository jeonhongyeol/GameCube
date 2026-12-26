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
            WritingButton(page, "홈", .024f, .861f, .142f, .975f, WritingTone.Ivory, ShowHome, 25, WritingIcon.Kind.Home);
            ReplayButton(.816f, .864f, .974f, .975f, ReplayActivityInstruction, 22);
            // Preserve the furthest old checkpoint when folding both directions together.
            var lower = ReadCheckpoint(LessonMode.EnglishLowercase);
            var upper = ReadCheckpoint(LessonMode.EnglishUppercase);
            if (upper != null && (lower == null || (!lower.CombinedAlphabet && lower.Index < upper.Index)))
            {
                upper.CombinedAlphabet = true;
                PlayerPrefs.SetString(SaveLessonKey(LessonMode.EnglishLowercase), JsonUtility.ToJson(upper));
                PlayerPrefs.Save();
            }
            var first = EnglishPortal(LessonMode.EnglishLowercase, "Meadow", .035f, WritingTone.Honey);
            AdventureCard("보리네 극장", "Garden", .354f, .646f, new Color32(255, 210, 154, 255), OpenTheater);
            var window = Rect(page, "Theater window", .364f, .306f, .636f, .751f);
            window.gameObject.AddComponent<RectMask2D>();
            var preview = Rect(window, "Pig family preview", 0, 0, 1, 1).gameObject.AddComponent<PigFamilyScene>();
            preview.raycastTarget = false;
            preview.Pose(0, 1, 1, 0, false);
            WritingButton(page, "영어 듣기 극장", .365f, .091f, .635f, .222f, WritingTone.Leaf,
                OpenTheater, 28, WritingIcon.Kind.Play);
            EnglishPortal(LessonMode.EnglishPictures, "FruitForest", .673f, WritingTone.Aqua);
            GuideToward((RectTransform)first.transform);
        }

        private Button EnglishPortal(LessonMode mode, string art, float left, WritingTone tone)
        {
            const float width = .292f;
            string title = WorldTitle(mode);
            string example = mode == LessonMode.EnglishLowercase ? "Aa Bb Cc" : "그림 카드";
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

        private void EnglishLetterCard(string letter, string cue)
        {
            var panel = Rect(page, "English letter card", .286f, .447f, .425f, .690f);
            ApplyWritingFrame(panel.gameObject.AddComponent<Image>(), WritingTone.Ivory);
            var glyph = Label(panel, sound.Muted || displayedIndex == 0 ? letter : "?", 78, .06f, .06f, .94f, .86f, Color.clear);
            glyph.fontStyle = FontStyle.Bold;
            EnglishReplayCard(panel, "알파벳 다시 듣기", cue, letter);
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
