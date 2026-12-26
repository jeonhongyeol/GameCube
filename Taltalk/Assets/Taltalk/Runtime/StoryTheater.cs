using System.Collections;
using Taltalk.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    public sealed partial class PracticeApp
    {
        private const int StoriesPerPage = 12;
        private const string LastStoryKey = "Taltalk.theater.last";
        private enum Playback { Once, Repeat, Continuous }
        private static readonly string[] SeriesNames = { "알파벳", "낱말 찾기", "한 문장 놀이" };
        private static readonly string[] PlayNames = { "한 편만", "한 편 반복", "연속 재생" };

        private static int StoryForCue(string cue)
        {
            for (int i = 0; i < ListeningStories.All.Count; i++)
                if (ListeningStories.All[i].FocusCue == cue) return i;
            return -1;
        }

        private void OpenTheater() => ShowStories(PlayerPrefs.GetInt(LastStoryKey, 0));

        private void ShowStories(int selected)
        {
            LeaveLesson();
            NewPage();
            SetBackdrop("Garden");
            backAction = ShowEnglishMap;
            var stories = ListeningStories.All;
            selected = Mathf.Clamp(selected, 0, stories.Count - 1);
            int[] offsets = { 0, 26, 26 + (stories.Count - 26) / 2, stories.Count };
            int series = selected < offsets[1] ? 0 : selected < offsets[2] ? 1 : 2;
            int sheet = (selected - offsets[series]) / StoriesPerPage;
            int start = offsets[series] + sheet * StoriesPerPage;
            int end = offsets[series + 1];
            WritingButton(page, "영어 모험", .02f, .865f, .195f, .978f, WritingTone.Ivory, ShowEnglishMap, 22, WritingIcon.Kind.Back);
            StoryHeading("보리네 영어 극장", .22f, .842f, .78f, .989f);
            Plaque($"전체 {stories.Count}편", 24, .815f, .865f, .975f, .978f);
            for (int i = 0; i < 3; i++)
            {
                int first = offsets[i];
                float left = .135f + .247f * i;
                WritingButton(page, SeriesNames[i], left, .732f, left + .232f, .837f,
                    i == series ? WritingTone.Leaf : WritingTone.Ivory, () => ShowStories(first), 24);
            }
            for (int i = 0; i < StoriesPerPage && start + i < end; i++)
            {
                int index = start + i;
                var story = stories[index];
                float x = .045f + i % 4 * .23f;
                float y = .535f - i / 4 * .187f;
                var button = WritingButton(page, "", x, y, x + .217f, y + .168f,
                    index == selected ? WritingTone.Honey : WritingTone.Ivory, () => PlayStory(index), 20);
                var card = button.transform;
                if (story.Alphabet)
                    Label(card, story.Title, 48, .05f, .08f, .52f, .96f, Color.clear).fontStyle = FontStyle.Bold;
                else
                {
                    var art = Rect(card, "Episode art", .055f, .14f, .375f, .88f).gameObject.AddComponent<FittedArtwork>();
                    art.raycastTarget = false;
                    art.texture = PictureArt.Load(story.Art);
                    Label(card, story.Title, 25, .38f, .43f, .95f, .91f, Color.clear).fontStyle = FontStyle.Bold;
                }
                Label(card, $"{index + 1}편", 20, .445f, story.Alphabet ? .22f : .105f, .92f,
                    story.Alphabet ? .78f : .49f, Color.clear);
                AccessibilityName(button, $"{index + 1}편 {story.Title} {story.Meaning}");
            }
            if (sheet > 0)
                WritingButton(page, "이전 쪽", .08f, .02f, .30f, .137f, WritingTone.Ivory,
                    () => ShowStories(start - StoriesPerPage), 24, WritingIcon.Kind.Back);
            Plaque($"{sheet + 1} / {(end - offsets[series] + StoriesPerPage - 1) / StoriesPerPage}", 24,
                .39f, .02f, .61f, .137f);
            if (start + StoriesPerPage < end)
                WritingButton(page, "다음 쪽", .70f, .02f, .92f, .137f, WritingTone.Aqua,
                    () => ShowStories(start + StoriesPerPage), 24, WritingIcon.Kind.Next);
        }

        private void PlayStory(int index, System.Action resumeLesson = null, Playback mode = Playback.Once)
        {
            NewPage();
            SetBackdrop("Garden");
            var screen = page;
            var stories = ListeningStories.All;
            var story = stories[index];
            bool paused = false, finished = false;
            if (resumeLesson == null) PlayerPrefs.SetInt(LastStoryKey, index);
            void Exit()
            {
                if (resumeLesson != null) resumeLesson();
                else ShowStories(index);
            }
            backAction = Exit;
            WritingButton(page, resumeLesson == null ? "목록" : "학습 계속", .018f, .875f, .195f, .981f,
                WritingTone.Ivory, Exit, 22, WritingIcon.Kind.Back);
            var title = Plaque($"보리네 극장  ·  {index + 1}편", 26, .207f, .875f, .738f, .981f);
            WritingButton(page, sound.Muted ? "소리 켜기" : "소리 끄기", .752f, .875f, .98f, .981f,
                WritingTone.Aqua, () =>
                {
                    sound.ToggleMute();
                    PlayStory(index, resumeLesson, mode);
                }, 22, WritingIcon.Kind.Sound);
            var frame = Rect(page, "Story stage", 0, .279f, 1, .856f);
            frame.gameObject.AddComponent<RectMask2D>();
            var family = Rect(frame, "Pig family", 0, 0, 1, 1).gameObject.AddComponent<PigFamilyScene>();
            family.raycastTarget = false;
            var focus = Rect(frame, "Story prop", .383f, .226f, .617f, .825f);
            var picture = Rect(focus, "Story picture", .05f, .035f, .95f, .965f).gameObject.AddComponent<FittedArtwork>();
            picture.raycastTarget = false;
            if (!story.Alphabet) picture.texture = PictureArt.Load(story.Art);
            var letter = Label(focus, "?", 120, 0, 0, 1, 1, Color.clear);
            letter.fontStyle = FontStyle.Bold;
            var subtitle = Plaque("", 37, .032f, .143f, .968f, .274f);
            subtitle.fontStyle = FontStyle.Bold;
            subtitle.horizontalOverflow = HorizontalWrapMode.Wrap;
            void ChangeLabel(Button button, string text)
            {
                button.GetComponentInChildren<Text>().text = text;
                AccessibilityName(button, text);
            }
            Button toggle = null, repeat = null;
            toggle = WritingButton(page, "일시정지", .018f, .015f, .227f, .132f, WritingTone.Honey, () =>
            {
                if (finished) { PlayStory(index, resumeLesson, mode); return; }
                paused = !paused;
                sound.SetStoryPaused(paused);
                ChangeLabel(toggle, paused ? "재생" : "일시정지");
            }, 23);
            WritingButton(page, "처음부터", .237f, .015f, .442f, .132f, WritingTone.Ivory,
                () => PlayStory(index, resumeLesson, mode), 22, WritingIcon.Kind.Reset);
            repeat = WritingButton(page, PlayNames[(int)mode], .452f, .015f, .734f, .132f, WritingTone.Aqua, () =>
            {
                mode = (Playback)(((int)mode + 1) % PlayNames.Length);
                ChangeLabel(repeat, PlayNames[(int)mode]);
                if (finished) PlayStory(index, resumeLesson, mode);
            }, 23, WritingIcon.Kind.Reset);
            WritingButton(page, "다음 편", .744f, .015f, .982f, .132f, WritingTone.Leaf,
                () => PlayStory((index + 1) % stories.Count, resumeLesson, mode), 23, WritingIcon.Kind.Next, true);

            IEnumerator Perform()
            {
                float clock = 0;
                for (int beat = 0; beat < 4; beat++)
                {
                    if (page != screen) yield break;
                    bool reveal = beat != 0;
                    if (reveal) title.text = $"{index + 1}편  ·  {story.Title}  ·  {story.Meaning}";
                    picture.enabled = reveal && picture.texture != null;
                    letter.text = !reveal ? "?" : picture.enabled ? "" : story.Title;
                    var (cue, line) = story.Line(beat);
                    subtitle.text = line;
                    sound.Prompt(cue);
                    float age = 0;
                    float duration = beat == 2 ? Mathf.Max(3, line.Length * .082f) : 2;
                    do
                    {
                        if (page != screen) yield break;
                        if (!paused && !guideAppPaused && appHasFocus)
                        {
                            float dt = Mathf.Min(Time.unscaledDeltaTime, .08f);
                            age += dt;
                            clock += dt;
                            family.Pose(story.Scene, beat, clock, sound.SpeechLevel, ReduceMotion);
                            if (!ReduceMotion) AnimateStoryProp(focus, story, beat, age);
                        }
                        yield return null;
                    } while (age < duration || sound.HasNarration || paused || guideAppPaused || !appHasFocus);
                }
                if (page != screen) yield break;
                if (mode == Playback.Repeat) PlayStory(index, resumeLesson, mode);
                else if (mode == Playback.Continuous && index + 1 < stories.Count) PlayStory(index + 1, resumeLesson, mode);
                else if (resumeLesson != null) Exit();
                else
                {
                    finished = true;
                    ChangeLabel(toggle, "다시 보기");
                }
            }
            StartCoroutine(Perform());
        }

        private static void AnimateStoryProp(RectTransform prop, ListeningStory story, int beat, float age)
        {
            int scene = story.Scene;
            float t = Mathf.Clamp01(age / .82f);
            float entry = beat == 1 ? 1 - Mathf.SmoothStep(0, 1, t) : 0;
            float wave = Mathf.Sin(age * 3);
            float offset = scene switch
            {
                0 => .32f * entry, 1 => -.26f * entry, 2 => .052f * wave,
                3 => .1f * Mathf.Abs(wave), 4 => -.24f * entry, _ => .05f * Mathf.Cos(age * 4)
            };
            float x = (scene % 2 == 0 ? -1 : 1) * entry * .16f;
            float tilt = wave * (scene + 2) + 28 * entry;
            float size = 1 - .86f * entry + .06f * wave;
            if (beat == 2)
            {
                float travel = Mathf.SmoothStep(-.29f, .29f, age / 2.7f);
                switch (story.Title)
                {
                    case "apple": case "leaf": case "hat":
                        offset = -.7f * travel;
                        tilt = wave * 20;
                        break;
                    case "rocket": case "balloon": case "sun": case "moon":
                        offset = travel;
                        size -= .28f * Mathf.Abs(travel);
                        break;
                    case "car": case "bus": case "taxi": case "bike": case "train": case "snail":
                        x = travel;
                        offset = -.14f + .012f * Mathf.Sin(age * 18);
                        tilt = 0;
                        break;
                    case "bee": case "butterfly": case "fish": case "plane": case "parrot": case "boat":
                        x = .21f * Mathf.Sin(age * 2.5f);
                        offset = .13f * Mathf.Cos(age * 4);
                        tilt = wave * 14;
                        break;
                    case "rabbit": case "puppy": case "monkey": case "deer": case "squirrel":
                        offset = -.14f + .33f * Mathf.Abs(Mathf.Sin(age * 4));
                        x = travel;
                        break;
                    case "heart": case "drum": case "clock": case "piano": case "guitar":
                        size = .9f + .22f * Mathf.Abs(Mathf.Sin(age * Mathf.PI));
                        tilt = wave * 9;
                        break;
                }
            }
            prop.anchoredPosition = new Vector2(x * prop.rect.width, prop.rect.height * offset);
            prop.localScale = Vector3.one * size;
            prop.localRotation = Quaternion.Euler(0, 0, tilt);
        }
    }
}
