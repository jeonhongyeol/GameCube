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
            SetBackdrop("AdventureGrove");
            ReadMenu("EnglishMapGuide");
            AnimateScenery("Hub");
            // AdventureGrove canopy is bright behind the gold heading.
            PlatedHeading("알파벳 정원", .24f, .865f, .76f, .989f, 44);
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
            var first = EnglishPortal(LessonMode.EnglishLowercase, "AlphabetGarden", .021f, WritingTone.Honey);
            AdventureCard("보리네 극장", "Theater/Stage0", .265f, .491f, new Color32(255, 210, 154, 255), OpenTheater);
            var window = Rect(page, "Theater window", .27f, .306f, .486f, .751f);
            window.gameObject.AddComponent<RectMask2D>();
            Actor(window, false, .32f, .153f, .60f, .804f);
            Actor(window, true, .715f, .083f, .515f, .68f);
            WritingButton(page, "영어 듣기 극장", .265f, .091f, .491f, .222f, WritingTone.Leaf,
                OpenTheater, 25, WritingIcon.Kind.Play);
            AdventureCard("Songs", "Books/Farm0", .509f, .735f, new Color32(255, 192, 190, 255), OpenSongs);
            WritingButton(page, "Sing Along", .509f, .091f, .735f, .222f, WritingTone.Rose,
                OpenSongs, 27, WritingIcon.Kind.Sound);
            EnglishPortal(LessonMode.EnglishPictures, "FruitForest", .753f, WritingTone.Aqua);
            GuideToward((RectTransform)first.transform);
        }

        private Button EnglishPortal(LessonMode mode, string art, float left, WritingTone tone)
        {
            const float width = .226f;
            string title = WorldTitle(mode);
            string example = mode == LessonMode.EnglishLowercase ? "대문자 · 소문자" : "그림 카드";
            AdventureCard(example, art, left, left + width, new Color32(244, 224, 177, 255), () => StartWorld(mode));
            if (mode == LessonMode.EnglishLowercase)
                LetterTiles(Rect(page, "Alphabet preview", left + .019f, .407f, left + width - .019f, .634f), "Aa");
            else
            {
                PictureCard("Apple", left + .054f, .49f, left + width - .054f, .717f, "apple");
                StoryHeading("apple", left + .029f, .35f, left + width - .029f, .496f, 5, size: 40);
            }
            var items = LessonDeck.DealAdventure(mode);
            var saved = ReadCheckpoint(mode);
            int answered = Mathf.Clamp(saved?.Index ?? 0, 0, items.Count);
            if (answered > 0)
                PlacePlaque(new UiBox("진도", left + .022f, .257f, left + width - .022f, .335f),
                    $"{answered} / {items.Count}", 20, Cream);
            return WritingButton(page, title, left, .091f, left + width, .222f,
                tone, () => StartWorld(mode), 25, WritingIcon.Kind.Next);
        }

        private static string PairName(string pair) => $"대문자 {pair[0]} · 소문자 {pair[1]}";

        private void LetterTiles(RectTransform panel, string pair)
        {
            for (int i = 0; i < 2; i++)
            {
                string name = i == 0 ? "대문자" : "소문자";
                float x = i * .526f;
                var tile = Rect(panel, name, x, 0, x + .474f, 1);
                var face = tile.gameObject.AddComponent<Image>();
                ApplyWritingFrame(face, i == 0 ? WritingTone.Aqua : WritingTone.Honey);
                face.raycastTarget = false;
                var tileSeat = tile.gameObject.AddComponent<Shadow>();
                tileSeat.effectColor = new Color32(42, 24, 12, 188);
                tileSeat.effectDistance = new Vector2(2.2f, -13f);
                Color ink = i == 0 ? new Color32(24, 75, 106, 255) : new Color32(128, 61, 25, 255);
                var glyph = Label(tile, pair[i].ToString(), 92, .06f, .235f, .94f, .948f, Color.clear);
                glyph.fontStyle = FontStyle.Bold;
                glyph.color = ink;
                var caption = Label(tile, name, 24, .04f, .092f, .96f, .315f, Color.clear);
                caption.resizeTextMinSize = 11;
                caption.color = ink;
            }
        }

        private void EnglishLetterCard(string letter, string cue, System.Action showExample)
        {
            var panel = Rect(page, "English letter card", .261f, .435f, .437f, .67f);
            var hit = panel.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            bool visible = sound.Muted || displayedIndex == 0;
            var tiles = Rect(panel, "Letter sample", 0, 0, 1, 1);
            LetterTiles(tiles, visible ? letter : "??");
            EnglishReplayCard(panel, "알파벳 다시 듣기", cue, showExample, letterCard: true);
        }

        private void EnglishReplayCard(RectTransform panel, string caption, string cue, System.Action showExample, bool letterCard = false)
        {
            var image = panel.GetComponent<Image>();
            image.raycastTarget = true;
            var badge = letterCard ? Rect(panel, "Hear the example", .75f, .862f, 1.01f, 1.16f)
                : Rect(panel, "Hear the example", .735f, .74f, .985f, .987f);
            var badgeFrame = badge.gameObject.AddComponent<Image>();
            ApplyWritingFrame(badgeFrame, WritingTone.Honey);
            badgeFrame.raycastTarget = false;
            var badgeSeat = badge.gameObject.AddComponent<Shadow>();
            badgeSeat.effectColor = new Color32(42, 24, 12, 188);
            badgeSeat.effectDistance = new Vector2(2.0f, -12f);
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
                showExample();
                childGuide?.Clock.ObserveInput();
                sound.Prompt(cue);
            });
            AccessibilityName(button, caption);
        }
    }
}
