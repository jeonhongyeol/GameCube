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
        private const string ExploreStoryKey = "Taltalk.theater.findTogether";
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

        private void OpenTheater() => ShowStories(ListeningStories.Resume(
            PlayerPrefs.GetString(LastStoryKey + ".key", ""), PlayerPrefs.GetInt(LastStoryKey, 0)));

        private void ShowStories(int selected)
        {
            LeaveLesson();
            NewPage();
            SetBackdrop("Theater/Stage0");
            backAction = ShowEnglishMap;
            var stories = ListeningStories.All;
            selected = Mathf.Clamp(selected, 0, stories.Count - 1);
            const int booksPerShelf = ListeningStories.PerShelf;
            int shelf = selected / booksPerShelf;
            int shelfStart = shelf * booksPerShelf;
            bool shortShelf = stories[selected].IsShort;
            int first = shelfStart + (shortShelf ? ListeningStories.FullBooksPerShelf : 0);
            int visibleBooks = shortShelf ? booksPerShelf - ListeningStories.FullBooksPerShelf : ListeningStories.FullBooksPerShelf;
            for (int i = 0; i < ListeningStories.Shelves.Count; i++)
            {
                int destination = i * booksPerShelf + (shortShelf ? ListeningStories.FullBooksPerShelf : 0);
                float x = .018f + i * .194f;
                WritingButton(page, ListeningStories.Shelves[i], x, .728f, x + .187f, .837f,
                    shelf == i ? WritingTone.Leaf : WritingTone.Ivory, () => ShowStories(destination), 24,
                    shelf == i ? WritingIcon.Kind.Book : (WritingIcon.Kind?)null);
            }
            var glow = Rect(page, "Spotlight", -.04f, .045f, .34f, .80f).gameObject.AddComponent<FittedArtwork>();
            glow.texture = Resources.Load<Texture2D>("Taltalk/Theater/Spotlight");
            glow.raycastTarget = false;
            Actor(page, false, .102f, .218f, .196f, .465f);
            Actor(page, true, .185f, .15f, .165f, .39f);
            WritingButton(page, "영어 모험", .02f, .865f, .195f, .978f, WritingTone.Ivory, ShowEnglishMap, 22, WritingIcon.Kind.Back);
            StoryHeading("보리네 영어 동화책", .22f, .842f, .78f, .989f);
            Plaque(shortShelf ? "4장짜리 짧은 동화" : "한 편 약 3~4분", 21, .806f, .865f, .975f, .978f);
            WritingButton(page, shortShelf ? "긴 동화" : "짧은 동화", .021f, .154f, .242f, .268f, WritingTone.Aqua,
                () => ShowStories(shelfStart + (shortShelf ? 0 : ListeningStories.FullBooksPerShelf)), 25, WritingIcon.Kind.Book);
            WritingButton(page, "연속 재생", .021f, .027f, .242f, .15f, WritingTone.Leaf,
                () => PlayStory(selected, null, Playback.Continuous), 26, WritingIcon.Kind.Play);
            for (int i = 0; i < visibleBooks; i++)
            {
                int index = first + i;
                var book = stories[index];
                float x = .258f + i % 3 * .242f;
                float y = shortShelf ? .211f : .378f - i / 3 * .352f;
                var button = WritingButton(page, "", x, y, x + .232f, y + .338f,
                    index == selected ? WritingTone.Honey : WritingTone.Ivory, () => PlayStory(index), 20);
                var cover = Rect(button.transform, "Book cover", .039f, .365f, .961f, .957f)
                    .gameObject.AddComponent<FittedArtwork>();
                cover.texture = Resources.Load<Texture2D>(BookFolder + book.Art(book.Cover));
                cover.Fill = cover.Rounded = true;
                cover.raycastTarget = false;
                var level = Rect(button.transform, "Reading level", .035f, .72f, .344f, .966f);
                ApplyWritingFrame(level.gameObject.AddComponent<Image>(), book.Level == 1 ? WritingTone.Leaf : WritingTone.Aqua);
                Label(level, $"{book.Level}단계", 18, .03f, .10f, .97f, .94f, Color.clear).fontStyle = FontStyle.Bold;
                bool earned = PlayerPrefs.GetInt(book.AwardKey, 0) == 1;
                if (earned)
                {
                    var star = Rect(button.transform, "Story star", .793f, .735f, .965f, .951f)
                        .gameObject.AddComponent<WritingIcon>();
                    star.Symbol = WritingIcon.Kind.Star;
                    star.color = Gold;
                    star.raycastTarget = false;
                }
                var title = Label(button.transform, book.Title, 25, .02f, .185f, .98f, .367f, Color.clear);
                title.fontStyle = FontStyle.Bold;
                var subtitle = Label(button.transform, book.English, 21, .03f, .06f, .97f, .21f, Color.clear);
                subtitle.color = new Color32(27, 99, 102, 255);
                AccessibilityName(button, $"{book.Title} · {book.English} · {book.Level}단계" + (earned ? " · 별 획득" : ""));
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
            if (resumeLesson == null) PlayerPrefs.SetString(LastStoryKey + ".key", book.Key);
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
            var script = Resources.Load<TextAsset>(BookFolder + book.SourceKey);
            var translation = Resources.Load<TextAsset>(BookFolder + "ko/" + book.SourceKey);
            var timing = Resources.Load<TextAsset>(BookFolder + "timing/" + book.SourceKey);
            var marks = Resources.Load<TextAsset>(BookFolder + "marks/" + book.SourceKey);
            if (script == null || translation == null || timing == null || marks == null)
            {
                Plaque("동화책을 열지 못했어요.", 32, .2f, .4f, .8f, .6f);
                return;
            }
            var lines = book.SelectPages(ListeningStory.Parse(script.text, timing.text), ListeningStory.LinesPerPage);
            var korean = book.SelectPages(ListeningStory.Parse(translation.text, timing.text), ListeningStory.LinesPerPage);
            var scenes = book.SelectPages(ListeningStory.ParseScenes(marks.text), 1);
            bool explore = resumeLesson != null || PlayerPrefs.GetInt(ExploreStoryKey, 0) == 1;
            bool tips = PlayerPrefs.GetInt(ParentTipsKey, 0) == 1;
            string pendingWord = null;
            float quiet = 0;
            float reviewTime = 0;
            bool asking = false, found = false;
            float reaction = 1;
            int PageStart() => pageNumber * ListeningStory.LinesPerPage;
            void ReadCaption(bool preview = false)
            {
                string cue = asking ? book.Cue(PageStart()) + "Find" :
                    found ? book.Cue(PageStart()) + "Key" : book.Cue(current);
                string translation = found ? null : cue + "Ko";
                pendingWord = null;
                quiet = 0;
                if (preview) sound.ReplayStory(cue, translation);
                else sound.Prompt(cue, translation);
            }
            Button mute = null;
            string SoundLabel() => sound.Muted ? "소리 켜기" : "소리 끄기";
            mute = WritingButton(page, SoundLabel(), .825f, .879f, .982f, .988f, WritingTone.Aqua, () =>
            {
                sound.ToggleMute();
                sound.SetStoryPaused(paused);
                if (!sound.Muted && !finished) ReadCaption();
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
            var outgoing = Rect(spread, "Outgoing shot", 0, 0, 1, 1).gameObject.AddComponent<RawImage>();
            outgoing.raycastTarget = false;
            outgoing.enabled = false;
            var atmosphere = Rect(spread, "Page effects", 0, 0, 1, 1).gameObject.AddComponent<BookAtmosphere>();
            atmosphere.Painting = painting;
            atmosphere.raycastTarget = false;
            var hit = Rect(spread, "Find the picture", .5f, .5f, .5f, .5f);
            var hitArea = hit.gameObject.AddComponent<Image>();
            hitArea.color = Color.clear;
            hitArea.canvasRenderer.cullTransparentMesh = false;
            var target = Rect(hit, "Discovery ring", 0, 0, 1, 1).gameObject.AddComponent<StoryTarget>();
            target.raycastTarget = false;
            var finder = hit.gameObject.AddComponent<Button>();
            finder.transition = Selectable.Transition.None;
            finder.targetGraphic = hitArea;
            var contact = Rect(page, "Bori shadow", .021f, .307f, .14f, .331f);
            contact.gameObject.AddComponent<CompanionShadow>();
            var guide = Rect(page, "Bori reacts", .014f, .311f, .146f, .455f).gameObject.AddComponent<TheaterPuppet>();
            guide.Bind(true, contact, false);
            var counter = Plaque("", 22, .014f, .616f, .146f, .709f);
            var previous = WritingButton(page, "이전 쪽", .014f, .461f, .146f, .578f, WritingTone.Ivory,
                () => PlayStory(index, resumeLesson, mode, pageNumber - 1), 22, WritingIcon.Kind.Back);
            var next = WritingButton(page, "다음 쪽", .854f, .461f, .986f, .578f, WritingTone.Honey,
                () => PlayStory(index, resumeLesson, mode, pageNumber + 1), 22, WritingIcon.Kind.Next, true);
            WritingButton(page, "다시 듣기", .854f, .616f, .986f, .709f, WritingTone.Aqua, () =>
                ReadCaption(true), 21, WritingIcon.Kind.Sound);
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
            var review = Rect(page, "Page vocabulary", .185f, .32f, .815f, .422f);
            void ArrangeCaptions()
            {
                note.transform.parent.gameObject.SetActive(tips);
                panel.anchorMax = new Vector2(.936f, tips ? .316f : .274f);
                canvas.anchorMin = new Vector2(.128f, tips ? .314f : .268f);
                englishRow.anchorMin = new Vector2(.03f, tips ? .44f : .22f);
                float bottom = tips ? .317f : .277f;
                review.anchorMin = new Vector2(.185f, bottom);
                review.anchorMax = new Vector2(.815f, bottom + .102f);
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
                string key = book.Cue(line) + "Key";
                // A tap must not cut off either half of the sentence. Keep only the latest tap.
                if (!paused && !finished && sound.HasNarration) pendingWord = key;
                else sound.ReplayStory(key);
            }
            void ConfirmFind()
            {
                int line = PageStart();
                asking = false;
                found = true;
                reviewTime = 1.4f;
                if (!ReduceMotion) storyEffects?.Burst(new Vector2(.5f, .60f));
                englishMark.SetLine($"Yes! <color=#00665F><b>{lines[line].Expression}</b></color>!");
                koreanMark.SetLine($"찾았어요! <color=#00665F><b>{korean[line].Expression}</b></color>!");
            }
            finder.onClick.AddListener(() =>
            {
                int line = PageStart();
                Pronounce(line);
                if (paused || finished) return;
                reviewTime = 1.4f;
                reaction = 0;
                sound.StoryEffect(scenes[pageNumber].Effect);
                // Keep the question on screen until the teacher finishes reading it.
                if (asking && pendingWord == null) ConfirmFind();
            });
            var repeatExpression = panel.gameObject.AddComponent<Button>();
            repeatExpression.targetGraphic = panel.GetComponent<Image>();
            repeatExpression.onClick.AddListener(() =>
            {
                if (asking) ReadCaption(true);
                else if (found) Pronounce(PageStart());
                else if (lines[current].IsFocus) Pronounce(current);
                else ReadCaption(true);
            });
            AccessibilityName(repeatExpression, "표현 또는 문장 듣기");
            var progress = Rect(panel, "Listening progress", .25f, .113f, .75f, .164f)
                .gameObject.AddComponent<ProgressRail>();
            progress.raycastTarget = false;
            var headingChip = Rect(review, "Vocabulary title", 0, 0, .268f, 1);
            ApplyWritingFrame(headingChip.gameObject.AddComponent<Image>(), WritingTone.Honey);
            Label(headingChip, "오늘의 단어", 21, .03f, .095f, .97f, .94f, Color.clear).fontStyle = FontStyle.Bold;
            var chips = new Button[2];
            for (int n = 0; n < chips.Length; n++)
            {
                int slot = n;
                float x = .28f + .365f * slot;
                chips[n] = WritingButton(review, "표현", x, 0, x + .355f, 1, WritingTone.Aqua, () =>
                {
                    reviewTime = 2.5f;
                    Pronounce(PageStart() + slot * 2);
                }, 23, WritingIcon.Kind.Sound);
            }
            review.gameObject.SetActive(false);
            if (resumeLesson == null)
            {
                Button style = null;
                string StyleLabel() => explore ? "함께 찾기" : "동화 감상";
                style = WritingButton(page, StyleLabel(), .854f, .745f, .986f, .854f, WritingTone.Leaf, () =>
                {
                    explore = !explore;
                    PlayerPrefs.SetInt(ExploreStoryKey, explore ? 1 : 0);
                    PlayerPrefs.Save();
                    SetStoryLabel(style, StyleLabel());
                    if (!explore)
                    {
                        review.gameObject.SetActive(false);
                        reviewTime = 0;
                        if ((asking || found) && !finished)
                        {
                            asking = found = false;
                            englishMark.SetLine(lines[current].Caption);
                            koreanMark.SetLine(korean[current].Caption);
                            ReadCaption();
                        }
                    }
                }, 20, WritingIcon.Kind.Book);
            }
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
                float pageAge = 0;
                for (int i = current; i < lines.Length; i++)
                {
                    if (page != screen) yield break;
                    current = i;
                    asking = found = false;
                    string cue = book.Cue(i);
                    string keyCue = cue + "Key";
                    int beat = i % ListeningStory.LinesPerPage;
                    if (beat == 0)
                    {
                        pageAge = 0;
                        pageNumber = i / ListeningStory.LinesPerPage;
                        counter.text = $"{pageNumber + 1} / {book.PageCount}쪽";
                        previous.gameObject.SetActive(pageNumber > 0);
                        next.gameObject.SetActive(pageNumber + 1 < book.PageCount);
                        outgoing.texture = painting.texture;
                        outgoing.color = Color.white;
                        outgoing.enabled = !ReduceMotion && outgoing.texture != null;
                        painting.Open(Resources.Load<Texture2D>(BookFolder + book.Art(pageNumber)), scenes[pageNumber]);
                        AccessibilityName(finder, lines[i].Expression + " 듣기");
                        review.gameObject.SetActive(false);
                        for (int slot = 0; slot < chips.Length; slot++)
                            SetStoryLabel(chips[slot], lines[i + 2 * slot].Expression);
                    }
                    englishMark.SetLine(lines[i].Caption);
                    koreanMark.SetLine(korean[i].Caption);
                    progress.FillFraction = (i + 1f) / lines.Length;
                    progress.SetVerticesDirty();
                    ReadCaption();
                    float age = 0;
                    float searchAge = 0;
                    bool playedAction = false;
                    do
                    {
                        if (page != screen) yield break;
                        if (!paused && !guideAppPaused && appHasFocus)
                        {
                            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
                            age += dt;
                            pageAge += dt;
                            if (outgoing.enabled)
                            {
                                outgoing.color = new Color(1, 1, 1, 1 - Mathf.SmoothStep(0, 1, pageAge / .42f));
                                if (pageAge >= .42f)
                                {
                                    outgoing.enabled = false;
                                    outgoing.texture = null;
                                }
                            }
                            if (asking) searchAge += dt;
                            reaction = Mathf.Min(1, reaction + dt);
                            reviewTime = Mathf.Max(0, reviewTime - dt);
                            if (!sound.HasNarration && pendingWord != null)
                            {
                                if (asking) ConfirmFind();
                                sound.Prompt(pendingWord);
                                pendingWord = null;
                            }
                            quiet = sound.HasNarration ? 0 : quiet + dt;
                            if (!explore && beat == 2 && !playedAction && quiet >= .1f)
                            {
                                playedAction = true;
                                reaction = 0;
                                sound.StoryEffect(scenes[pageNumber].Effect);
                            }
                            if (explore && beat == 3 && age >= 1.7f && quiet >= .2f && !review.gameObject.activeSelf)
                            {
                                review.gameObject.SetActive(true);
                                reviewTime = 2.5f;
                                reaction = 0;
                                sound.StoryEffect(scenes[pageNumber].Effect);
                            }
                            if (explore && beat == 1 && !asking && !found && age >= 2.15f && quiet >= .3f && reviewTime == 0)
                            {
                                asking = true;
                                var word = lines[PageStart()];
                                englishMark.SetLine(word.FindQuestion);
                                koreanMark.SetLine($"그림에서 ‘<color=#00665F><b>{korean[PageStart()].Expression}</b></color>’ 찾기");
                                ReadCaption();
                            }
                            if (!ReduceMotion)
                            {
                                // Korean shares the static highlight, not the English word's time window.
                                float position = sound.StoryVoiceProgress(cue);
                                bool active = lines[i].IsFocus && (sound.StoryVoiceProgress(keyCue) >= 0 ||
                                    (position >= lines[i].Start && position <= lines[i].End));
                                float shine = active ? .68f + .31f * Mathf.Sin(age * 18) : 0;
                                float bounce = age < .36f ? Mathf.Sin(age * Mathf.PI / .36f) : 0;
                                englishMark.Animate(bounce, shine);
                                koreanMark.Animate(bounce, shine);
                                painting.Animate(beat, age, pageAge, sound.SpeechLevel, beat == 0 ? shine : 0,
                                    reaction, scenes[pageNumber].Effect);
                                guide.React(pageAge, painting.Cheer, sound.SpeechLevel);
                                int sourcePage = book.SourcePage(pageNumber);
                                string effect = book.SourceKey switch
                                {
                                    "Rain" when sourcePage is >= 0 and <= 4 => "Rain",
                                    "Birthday" when sourcePage >= 5 => "Birthday",
                                    _ => "Light"
                                };
                                atmosphere.Animate(effect, pageAge, scenes[pageNumber].Effect, painting.ActionStrength);
                            }
                            float size = Mathf.Max(84, spread.rect.height * .36f);
                            if (!Mathf.Approximately(hit.sizeDelta.x, size)) hit.sizeDelta = new Vector2(size, size);
                            if (hit.anchorMin != painting.ObjectCenter) hit.anchorMin = hit.anchorMax = painting.ObjectCenter;
                            target.Aim(asking && searchAge >= 1.2f ?
                                (ReduceMotion ? 1 : .62f + .38f * Mathf.Sin(age * 7)) : 0);
                        }
                        yield return null;
                    } while (age < (explore ? ListeningStory.SecondsPerLine : 2.65f) ||
                        reviewTime > 0 || pendingWord != null || quiet < (asking ? 2f : .45f) ||
                        (explore && ((beat == 1 && !asking && !found) || (beat == 3 && !review.gameObject.activeSelf))) ||
                        sound.HasNarration || paused || guideAppPaused || !appHasFocus);
                }
                if (page != screen) yield break;
                if (startPage == 0 && PlayerPrefs.GetInt(book.AwardKey, 0) == 0)
                {
                    PlayerPrefs.SetInt(book.AwardKey, 1);
                    PlayerPrefs.Save();
                    heading.text = "동화 완주!  별 1개를 받았어요!";
                    var trophy = Rect(page, "First reading star", .432f, .487f, .568f, .733f)
                        .gameObject.AddComponent<WritingIcon>();
                    trophy.Symbol = WritingIcon.Kind.Star;
                    trophy.color = Gold;
                    trophy.raycastTarget = false;
                    sound.StoryEffect(BookEffect.Twinkle);
                    if (!ReduceMotion) storyEffects?.Burst(new Vector2(.5f, .72f));
                    float hold = 0;
                    while (hold < 2 || paused)
                    {
                        if (page != screen) yield break;
                        if (!paused && !guideAppPaused && appHasFocus) hold += Time.unscaledDeltaTime;
                        if (!ReduceMotion)
                            trophy.transform.localScale = Vector3.one * (1 + .15f * Mathf.Sin(hold * 8));
                        yield return null;
                    }
                    if (page != screen) yield break;
                    trophy.gameObject.SetActive(false);
                }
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
