using System.Collections;
using Taltalk.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    public sealed partial class PracticeApp
    {
        private const string LastStoryKey = "Taltalk.theater.book";
        private const string ParentTipsKey = "Taltalk.theater.parentTips";
        private const string BookFolder = "Taltalk/Books/";
        private enum Playback { Once, Repeat, Continuous }
        private static readonly string[] PlayNames = { "한 편만", "한 편 반복", "연속 재생" };

        private void Actor(Transform parent, bool child, float x, float foot, float width, float height)
        {
            float shade = width * .43f;
            var contact = Rect(parent, "Footlight shadow", x - shade, foot - height * .036f,
                x + shade, foot + height * .097f);
            contact.gameObject.AddComponent<CompanionShadow>();
            var actor = Rect(parent, child ? "Bori cub" : "Bori parent", x - width / 2, foot,
                x + width / 2, foot + height).gameObject.AddComponent<TheaterPuppet>();
            actor.Bind(child, contact, !ReduceMotion);
        }

        private void OpenTheater() => ShowStories(PlayerPrefs.GetInt(LastStoryKey, 0));

        private void ShowStories(int selected)
        {
            LeaveLesson();
            NewPage();
            SetBackdrop("Theater/Stage0");
            backAction = ShowEnglishMap;
            var stories = ListeningStories.All;
            selected = Mathf.Clamp(selected, 0, stories.Count - 1);
            const int booksPerShelf = 6;
            int shelf = selected / booksPerShelf;
            int first = shelf * booksPerShelf;
            int otherShelf = shelf == 0 ? booksPerShelf : first - booksPerShelf;
            WritingButton(page, shelf == 0 ? "다음 책장" : "이전 책장", .025f, .734f, .266f, .842f,
                WritingTone.Aqua, () => ShowStories(otherShelf), 24,
                shelf == 0 ? WritingIcon.Kind.Next : WritingIcon.Kind.Back, shelf == 0);
            var glow = Rect(page, "Spotlight", -.04f, .045f, .34f, .80f).gameObject.AddComponent<FittedArtwork>();
            glow.texture = Resources.Load<Texture2D>("Taltalk/Theater/Spotlight");
            glow.raycastTarget = false;
            Actor(page, false, .108f, .245f, .213f, .475f);
            Actor(page, true, .20f, .15f, .172f, .415f);
            WritingButton(page, "영어 모험", .02f, .865f, .195f, .978f, WritingTone.Ivory, ShowEnglishMap, 22, WritingIcon.Kind.Back);
            StoryHeading("보리네 영어 동화책", .22f, .842f, .78f, .989f);
            Plaque("한 편 약 3분", 24, .806f, .865f, .975f, .978f);
            WritingButton(page, "연속 재생", .025f, .027f, .266f, .15f, WritingTone.Leaf,
                () => PlayStory(selected, null, Playback.Continuous), 26, WritingIcon.Kind.Play);
            for (int i = 0; i < booksPerShelf && first + i < stories.Count; i++)
            {
                int index = first + i;
                var book = stories[index];
                float x = .288f + i % 3 * .231f;
                float y = .445f - i / 3 * .405f;
                var button = WritingButton(page, "", x, y, x + .22f, y + .386f,
                    index == selected ? WritingTone.Honey : WritingTone.Ivory, () => PlayStory(index), 20);
                var cover = Rect(button.transform, "Book cover", .039f, .365f, .961f, .957f)
                    .gameObject.AddComponent<FittedArtwork>();
                cover.texture = Resources.Load<Texture2D>(BookFolder + book.Art(book.Cover));
                cover.Fill = cover.Rounded = true;
                cover.raycastTarget = false;
                var title = Label(button.transform, book.Title, 27, .02f, .185f, .98f, .367f, Color.clear);
                title.fontStyle = FontStyle.Bold;
                var subtitle = Label(button.transform, book.English, 21, .03f, .06f, .97f, .21f, Color.clear);
                subtitle.color = new Color32(27, 99, 102, 255);
                AccessibilityName(button, book.Title + " · " + book.English);
            }
        }

        private void PlayStory(int index, System.Action resumeLesson = null, Playback mode = Playback.Once,
            int startPage = 0)
        {
            NewPage();
            SetBackdrop("Theater/Stage0");
            var screen = page;
            var stories = ListeningStories.All;
            var book = stories[index];
            bool paused = false, finished = false;
            int current = startPage * ListeningStory.LinesPerPage;
            int pageNumber = startPage;
            if (resumeLesson == null) PlayerPrefs.SetInt(LastStoryKey, index);
            void Exit()
            {
                if (resumeLesson != null) resumeLesson();
                else ShowStories(index);
            }
            backAction = Exit;
            WritingButton(page, resumeLesson == null ? "목록" : "학습 계속", .018f, .879f, .167f, .988f,
                WritingTone.Ivory, Exit, 22, WritingIcon.Kind.Back);
            var heading = Plaque(book.English, 29, .25f, .889f, .75f, .995f);
            heading.fontStyle = FontStyle.Bold;
            var script = Resources.Load<TextAsset>(BookFolder + book.Key);
            var translation = Resources.Load<TextAsset>(BookFolder + "ko/" + book.Key);
            var timing = Resources.Load<TextAsset>(BookFolder + "timing/" + book.Key);
            if (script == null || translation == null || timing == null)
            {
                Plaque("동화책을 열지 못했어요.", 32, .2f, .4f, .8f, .6f);
                return;
            }
            var lines = ListeningStory.Parse(script.text, timing.text);
            var korean = ListeningStory.Parse(translation.text, timing.text);
            bool tips = PlayerPrefs.GetInt(ParentTipsKey, 0) == 1;
            bool isolated = false;
            int spoken = current;
            float reviewTime = 0;
            Button mute = null;
            string SoundLabel() => sound.Muted ? "소리 켜기" : "소리 끄기";
            mute = WritingButton(page, SoundLabel(), .825f, .879f, .982f, .988f, WritingTone.Aqua, () =>
            {
                sound.ToggleMute();
                sound.SetStoryPaused(paused);
                if (!sound.Muted && !finished)
                {
                    isolated = false;
                    spoken = current;
                    sound.Prompt(book.Cue(current));
                }
                SetStoryLabel(mute, SoundLabel());
            }, 22, WritingIcon.Kind.Sound);

            // Preserve the entire illustration, even on phones much wider than a book page.
            var canvas = Rect(page, "Story stage", .128f, .268f, .872f, .888f);
            var frame = Rect(canvas, "Book frame", 0, 0, 1, 1);
            var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = 16f / 9;
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            ApplyWritingFrame(frame.gameObject.AddComponent<Image>(), WritingTone.Ivory);
            var spread = Rect(frame, "Illustration", .017f, .039f, .983f, .973f);
            spread.gameObject.AddComponent<RectMask2D>();
            var painting = Rect(spread, "Story picture", 0, 0, 1, 1).gameObject.AddComponent<StoryPainting>();
            var atmosphere = Rect(spread, "Page effects", 0, 0, 1, 1).gameObject.AddComponent<BookAtmosphere>();
            atmosphere.Painting = painting;
            atmosphere.raycastTarget = false;
            var counter = Plaque("", 22, .014f, .616f, .146f, .709f);
            var previous = WritingButton(page, "이전 쪽", .014f, .461f, .146f, .578f, WritingTone.Ivory,
                () => PlayStory(index, resumeLesson, mode, pageNumber - 1), 22, WritingIcon.Kind.Back);
            var next = WritingButton(page, "다음 쪽", .854f, .461f, .986f, .578f, WritingTone.Honey,
                () => PlayStory(index, resumeLesson, mode, pageNumber + 1), 22, WritingIcon.Kind.Next, true);
            WritingButton(page, "다시 듣기", .854f, .616f, .986f, .709f, WritingTone.Aqua, () =>
            {
                if (!paused)
                {
                    isolated = false;
                    spoken = current;
                }
                sound.ReplayStory(book.Cue(current));
            }, 21, WritingIcon.Kind.Sound);
            var panel = Rect(page, "Listening caption", .064f, .132f, .936f, .274f);
            ApplyWritingFrame(panel.gameObject.AddComponent<Image>(), WritingTone.Ivory);
            var subtitle = Label(panel, "", 38, .03f, .22f, .97f, .95f, Color.clear);
            subtitle.supportRichText = true;
            subtitle.color = new Color32(84, 47, 28, 255);
            var englishMark = StoryMarker.Attach(subtitle, false);
            var note = Label(panel, "", 22, .03f, .17f, .97f, .483f, Color.clear);
            note.transform.parent.name = "Parent translation";
            note.color = new Color32(95, 63, 42, 255);
            note.supportRichText = true;
            var koreanMark = StoryMarker.Attach(note, true);
            var englishRow = (RectTransform)subtitle.transform.parent;
            var review = Rect(page, "Page vocabulary", .065f, .32f, .935f, .422f);
            void ArrangeCaptions()
            {
                note.transform.parent.gameObject.SetActive(tips);
                panel.anchorMax = new Vector2(.936f, tips ? .316f : .274f);
                canvas.anchorMin = new Vector2(.128f, tips ? .314f : .268f);
                englishRow.anchorMin = new Vector2(.03f, tips ? .44f : .22f);
                float bottom = tips ? .317f : .277f;
                review.anchorMin = new Vector2(.065f, bottom);
                review.anchorMax = new Vector2(.935f, bottom + .102f);
            }
            ArrangeCaptions();
            Button tip = null;
            string TipLabel() => tips ? "팁 숨기기" : "부모 팁";
            tip = WritingButton(page, TipLabel(), .014f, .745f, .146f, .854f, WritingTone.Leaf, () =>
            {
                tips = !tips;
                PlayerPrefs.SetInt(ParentTipsKey, tips ? 1 : 0);
                PlayerPrefs.Save();
                SetStoryLabel(tip, TipLabel());
                ArrangeCaptions();
            }, 21, WritingIcon.Kind.Book);

            void Pronounce(int line)
            {
                if (!paused)
                {
                    spoken = line;
                    isolated = true;
                }
                sound.ReplayStory(book.Cue(line) + "Key");
            }
            var repeatExpression = panel.gameObject.AddComponent<Button>();
            repeatExpression.targetGraphic = panel.GetComponent<Image>();
            repeatExpression.onClick.AddListener(() => Pronounce(current));
            AccessibilityName(repeatExpression, "강조된 표현 듣기");
            var progress = Rect(panel, "Listening progress", .25f, .113f, .75f, .164f)
                .gameObject.AddComponent<ProgressRail>();
            progress.raycastTarget = false;
            var headingChip = Rect(review, "Vocabulary title", 0, 0, .17f, 1);
            ApplyWritingFrame(headingChip.gameObject.AddComponent<Image>(), WritingTone.Honey);
            Label(headingChip, "오늘의 단어", 21, .03f, .095f, .97f, .94f, Color.clear).fontStyle = FontStyle.Bold;
            var chips = new Button[ListeningStory.LinesPerPage];
            for (int n = 0; n < chips.Length; n++)
            {
                int slot = n;
                float x = .174f + .207f * slot;
                chips[n] = WritingButton(review, "표현", x, 0, x + .202f, 1, WritingTone.Aqua, () =>
                {
                    reviewTime = 2.5f;
                    Pronounce(pageNumber * ListeningStory.LinesPerPage + slot);
                }, 23, WritingIcon.Kind.Sound);
            }
            review.gameObject.SetActive(false);
            Button toggle = null, repeat = null;
            void ShowToggle(string text, WritingIcon.Kind symbol)
            {
                SetStoryLabel(toggle, text);
                var icon = toggle.GetComponentInChildren<WritingIcon>();
                icon.Symbol = symbol;
                icon.SetVerticesDirty();
            }
            toggle = WritingButton(page, "일시정지", .018f, .01f, .227f, .127f, WritingTone.Honey, () =>
            {
                if (finished) { PlayStory(index, resumeLesson, mode); return; }
                paused = !paused;
                sound.SetStoryPaused(paused);
                ShowToggle(paused ? "재생" : "일시정지", paused ? WritingIcon.Kind.Play : WritingIcon.Kind.Pause);
            }, 23, WritingIcon.Kind.Pause);
            WritingButton(page, "처음부터", .237f, .01f, .442f, .127f, WritingTone.Ivory,
                () => PlayStory(index, resumeLesson, mode), 22, WritingIcon.Kind.Reset);
            repeat = WritingButton(page, PlayNames[(int)mode], .452f, .01f, .734f, .127f, WritingTone.Aqua, () =>
            {
                mode = (Playback)(((int)mode + 1) % PlayNames.Length);
                SetStoryLabel(repeat, PlayNames[(int)mode]);
                if (finished) PlayStory(index, resumeLesson, mode);
            }, 23, WritingIcon.Kind.Reset);
            WritingButton(page, "다음 편", .744f, .01f, .982f, .127f, WritingTone.Leaf,
                () => PlayStory((index + 1) % stories.Count, resumeLesson, mode), 23, WritingIcon.Kind.Next, true);

            IEnumerator Perform()
            {
                for (int i = current; i < lines.Length; i++)
                {
                    if (page != screen) yield break;
                    current = i;
                    spoken = i;
                    isolated = false;
                    string cue = book.Cue(i);
                    int beat = i % ListeningStory.LinesPerPage;
                    if (beat == 0)
                    {
                        pageNumber = i / ListeningStory.LinesPerPage;
                        counter.text = $"{pageNumber + 1} / {ListeningStory.Pages}쪽";
                        previous.gameObject.SetActive(pageNumber > 0);
                        next.gameObject.SetActive(pageNumber + 1 < ListeningStory.Pages);
                        painting.Open(Resources.Load<Texture2D>(BookFolder + book.Art(pageNumber)), book.Key, pageNumber);
                        review.gameObject.SetActive(false);
                        for (int slot = 0; slot < chips.Length; slot++)
                            SetStoryLabel(chips[slot], lines[i + slot].Expression);
                    }
                    englishMark.SetLine(lines[i].Caption);
                    koreanMark.SetLine(korean[i].Caption);
                    progress.FillFraction = (i + 1f) / lines.Length;
                    progress.SetVerticesDirty();
                    sound.Prompt(cue);
                    float age = 0;
                    bool echoed = false;
                    do
                    {
                        if (page != screen) yield break;
                        if (!paused && !guideAppPaused && appHasFocus)
                        {
                            age += Mathf.Min(Time.unscaledDeltaTime, .1f);
                            reviewTime = Mathf.Max(0, reviewTime - Mathf.Min(Time.unscaledDeltaTime, .1f));
                            if (beat == chips.Length - 1 && age >= 1.7f && !review.gameObject.activeSelf)
                                review.gameObject.SetActive(true);
                            // First hear the sentence in context, then isolate the marked expression.
                            if (!echoed && age >= 3.25f && age < 4.25f && !sound.HasNarration && reviewTime == 0)
                            {
                                echoed = true;
                                Pronounce(i);
                            }
                            if (!ReduceMotion)
                            {
                                float position = sound.StoryVoiceProgress;
                                bool active = spoken == i && position >= 0 && (isolated ||
                                    (position >= lines[i].Start && position <= lines[i].End));
                                float shine = active ? .68f + .31f * Mathf.Sin(age * 18) : 0;
                                float bounce = age < .36f ? Mathf.Sin(age * Mathf.PI / .36f) : 0;
                                englishMark.Animate(bounce, shine);
                                koreanMark.Animate(bounce, shine);
                                painting.Highlight(cue, shine);
                                painting.Animate(beat, age, sound.SpeechLevel);
                                string effect = book.Key switch
                                {
                                    "Rain" when pageNumber >= 2 && pageNumber <= 4 => "Rain",
                                    "Birthday" when pageNumber >= 5 => "Birthday",
                                    _ => "Light"
                                };
                                atmosphere.Animate(effect, beat * ListeningStory.SecondsPerLine + age);
                            }
                        }
                        yield return null;
                    } while (age < ListeningStory.SecondsPerLine || reviewTime > 0 ||
                        sound.HasNarration || paused || guideAppPaused || !appHasFocus);
                }
                if (page != screen) yield break;
                if (mode == Playback.Repeat) PlayStory(index, resumeLesson, mode);
                else if (mode == Playback.Continuous && index + 1 < stories.Count) PlayStory(index + 1, resumeLesson, mode);
                else if (resumeLesson != null) Exit();
                else
                {
                    finished = true;
                    ShowToggle("다시 보기", WritingIcon.Kind.Play);
                }
            }
            StartCoroutine(Perform());
        }

        private void SetStoryLabel(Button button, string text)
        {
            button.GetComponentInChildren<Text>(true).text = text;
            AccessibilityName(button, text);
        }
    }
}
