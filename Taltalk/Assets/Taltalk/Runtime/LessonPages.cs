using System;
using System.Globalization;
using Taltalk.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    public sealed partial class PracticeApp
    {
        private const int SaveVersion = 1;
        private const string MinutesKey = "Taltalk.daily.minutes";
        private const string SkillKey = "Taltalk.math.skill";
        private const string MotionKey = "Taltalk.settings.reduceMotion";

        [Serializable]
        private sealed class Checkpoint
        {
            public int Version, Index, Cell, Stroke, Minutes, Skill, Helped, Attempts;
            public float Seconds;
            public string Day;
            public bool RestOffered, CurrentHelp;
        }

        private LessonMode lessonMode;
        private LessonProgress lesson;
        private Checkpoint checkpoint;
        private int displayedIndex;
        private bool questionActive;
        private bool AcceptingAnswer => questionActive && pauseOverlay == null;
        private bool guideInLesson;
        private LessonSound sound;
        private ToyStage stage;
        private readonly StudyClock studyClock = new StudyClock();

        private int MathSkill => Mathf.Clamp(PlayerPrefs.GetInt(SkillKey, 0), 0, 2);
        private int DailyMinutes
        {
            get
            {
                int value = PlayerPrefs.GetInt(MinutesKey, 15);
                return value == 10 || value == 20 ? value : 15;
            }
        }
        private bool ReduceMotion => PlayerPrefs.GetInt(MotionKey, 0) != 0;
        private static string SaveLessonKey(LessonMode mode) => "Taltalk.lesson." + mode;
        private static string Day => DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        private void ShowHome()
        {
            LeaveLesson();
            practiceReturn = null;
            NewPage();
            backAction = null;
            SetBackdrop("Meadow");
            Heading(AppIdentity.DisplayName, .15f, .79f, .85f, .96f);
            AdventureCard("한글 모험", "Meadow", .07f, .46f, Gold, ShowHangulMap);
            AdventureCard("수학 탐험", "Orchard", .54f, .93f, Sky, ShowMath);
            WoodButton("오늘의 학습", .18f, .08f, .49f, .235f, Green, ShowToday);
            WoodButton("자유 따라쓰기", .53f, .08f, .84f, .235f, Gold, ShowCatalog);
            WoodButton("설정", .865f, .08f, .972f, .184f, Cream, ShowSettings, 24);
            WoodButton("도감", .025f, .08f, .137f, .184f, Cream, ShowGallery, 24);
        }

        private void AdventureCard(string title, string background, float left, float right, Color color,
            UnityEngine.Events.UnityAction open)
        {
            var frame = Rect(page, title, left, .285f, right, .765f);
            frame.gameObject.AddComponent<Image>().color = Wood;
            var art = Rect(frame, "World", .021f, .052f, .979f, .956f).gameObject.AddComponent<RawImage>();
            art.texture = Resources.Load<Texture2D>("Taltalk/" + background);
            var hit = art.gameObject.AddComponent<Button>();
            hit.targetGraphic = art;
            hit.onClick.AddListener(open);
            WoodButton(title, left + .022f, .298f, right - .022f, .428f, color, open);
        }

        private void ShowToday()
        {
            LeaveLesson();
            NewPage();
            SetBackdrop("Orchard");
            WoodButton("홈", .025f, .864f, .133f, .972f, Cream, ShowHome, 23);
            Heading("오늘의 학습", .27f, .75f, .91f, .92f);
            Plaque("한글을 듣고, 수를 배우고, 글자를 써요", 29, .30f, .57f, .96f, .70f);
            var saved = ReadCheckpoint(LessonMode.Today);
            int total = LessonPlan.Build(LessonMode.Today, saved?.Minutes ?? DailyMinutes, saved?.Skill ?? MathSkill).Count;
            bool complete = saved?.Index == total;
            string progress = saved == null ? $"추천 {DailyMinutes}분 · 내 속도로 해 봐!" : $"완료 {saved.Index}개 · 전체 {total}개";
            Plaque(progress, 28, .36f, .42f, .90f, .53f);
            WoodButton(saved == null ? "시작하기" : complete ? "결과 보기" : "이어 하기",
                .42f, .24f, .83f, .39f, Green, () => OpenLesson(LessonMode.Today));
            if (saved != null && !complete)
                WoodButton("새로 시작", .45f, .07f, .80f, .19f, Cream, ConfirmDailyRestart, 25);
        }

        private void ConfirmDailyRestart()
        {
            NewPage();
            backAction = ShowToday;
            SetBackdrop("Garden");
            Heading("오늘의 학습을 새로 할까?", .13f, .69f, .95f, .90f);
            Plaque("지금 이어 할 문제부터 다시 시작할 수 있어.", 28, .25f, .52f, .92f, .64f);
            WoodButton("이어 하기", .32f, .28f, .57f, .44f, Green, () => OpenLesson(LessonMode.Today));
            WoodButton("처음부터 하기", .61f, .28f, .91f, .44f, Gold, () => OpenLesson(LessonMode.Today, true));
        }

        private void ShowSettings()
        {
            NewPage();
            SetBackdrop("Garden");
            WoodButton("홈", .025f, .86f, .13f, .97f, Cream, ShowHome, 23);
            Heading("학습 설정", .26f, .75f, .91f, .92f);
            int[] durations = {10, 15, 20};
            for (int i = 0; i < durations.Length; i++)
            {
                int minutes = durations[i];
                float x = .30f + i * .218f;
                WoodButton($"추천 {minutes}분", x, .51f, x + .193f, .65f, minutes == DailyMinutes ? Green : Gold, () =>
                {
                    PlayerPrefs.SetInt(MinutesKey, minutes);
                    PlayerPrefs.Save();
                    ShowSettings();
                }, 26);
            }
            WoodButton(sound.Muted ? "소리 켜기" : "소리 끄기", .30f, .30f, .60f, .44f, Cream, () =>
            {
                sound.ToggleMute();
                ShowSettings();
            });
            WoodButton(ReduceMotion ? "움직임 켜기" : "움직임 줄이기", .64f, .30f, .93f, .44f, Cream, () =>
            {
                PlayerPrefs.SetInt(MotionKey, ReduceMotion ? 0 : 1);
                PlayerPrefs.Save();
                ShowSettings();
            }, 26);
            Checkpoint latest = ReadCheckpoint(LessonMode.Today);
            if (latest != null && latest.Attempts > 0)
            {
                string duration = latest.Seconds >= 60f ? $" · 활동 {(int)(latest.Seconds / 60f)}분" : "";
                Plaque($"최근 학습 {latest.Index}개 완료 · 도움 사용 {latest.Helped}개{duration}",
                    23, .26f, .11f, .94f, .23f);
            }
        }

        private void ShowMath()
        {
            LeaveLesson();
            NewPage();
            SetBackdrop("Orchard");
            WoodButton("홈", .025f, .86f, .13f, .97f, Cream, ShowHome, 23);
            Heading("수학 탐험", .27f, .75f, .92f, .94f);
            Text hint = Plaque("과일을 하나씩 세어 보자!", 24, .37f, .69f, .87f, .79f);
            WoodButton("과일 세기", .37f, .49f, .63f, .64f, Green, () => StartWorld(LessonMode.Counting));
            WoodButton("큰 수 세기", .67f, .49f, .93f, .64f, Gold, () =>
            {
                if (MathSkill < 1) hint.text = "먼저 과일 세기를 끝내 봐!";
                else StartWorld(LessonMode.BigCounting);
            });
            WoodButton("더하고 빼기", .37f, .29f, .63f, .44f, Gold, () =>
            {
                if (MathSkill < 1) hint.text = "먼저 과일 세기를 끝내 봐!";
                else StartWorld(LessonMode.Operations);
            });
            WoodButton("많고 적음 비교", .67f, .29f, .93f, .44f, Gold, () =>
            {
                if (MathSkill < 2) hint.text = "더 담고 빼는 놀이부터 해 봐!";
                else StartWorld(LessonMode.Comparing);
            }, 27);
        }

        private void OpenLesson(LessonMode mode, bool restart = false)
        {
            LeaveLesson();
            if (restart && HasAward(mode)) RecordAward(mode);
            lessonMode = mode;
            checkpoint = LoadCheckpoint(mode, restart);
            var items = LessonPlan.Build(mode, checkpoint.Minutes, checkpoint.Skill);
            lesson = new LessonProgress(items, checkpoint.Index, checkpoint.Cell, checkpoint.Stroke);
            PersistLesson();
            ShowCurrentLesson();
        }

        private Checkpoint LoadCheckpoint(LessonMode mode, bool restart)
            => (!restart ? ReadCheckpoint(mode) : null)
                ?? new Checkpoint { Version = SaveVersion, Minutes = DailyMinutes, Skill = MathSkill, Day = Day };

        private Checkpoint ReadCheckpoint(LessonMode mode)
        {
            if (!PlayerPrefs.HasKey(SaveLessonKey(mode))) return ReadLegacyHangulWorld(mode);
            Checkpoint saved;
            try
            {
                saved = JsonUtility.FromJson<Checkpoint>(PlayerPrefs.GetString(SaveLessonKey(mode)));
            }
            catch (ArgumentException) { return null; }
            if (saved == null || saved.Version != SaveVersion) return null;
            return mode != LessonMode.Today || LessonPlan.CanContinueDaily(saved.Day, Day, saved.Index,
                saved.Minutes, saved.Skill, saved.Seconds > 0) ? saved : null;
        }

        private void LeaveLesson()
        {
            if (lesson != null) PersistLesson();
            lesson = null;
            checkpoint = null;
            guideInLesson = false;
            questionActive = false;
        }

        private void PersistLesson()
        {
            if (lesson == null) return;
            checkpoint.Index = lesson.Index;
            checkpoint.Cell = lesson.Cell;
            checkpoint.Stroke = lesson.Stroke;
            PlayerPrefs.SetString(SaveLessonKey(lessonMode), JsonUtility.ToJson(checkpoint));
            PlayerPrefs.Save();
        }

        private void ShowCurrentLesson()
        {
            if (lesson.Finished)
            {
                ShowLessonSummary();
                return;
            }

            displayedIndex = lesson.Index;
            var exercise = lesson.Current;
            guideInLesson = exercise.Activity == Activity.Trace;
            switch (exercise.Activity)
            {
                case Activity.Trace:
                    session = new PracticeSession(exercise.Glyph, lesson.Cell, lesson.Stroke);
                    showGuide = true;
                    ShowBoard();
                    sound.Prompt("Write");
                    break;
                case Activity.Count: ShowCounting(exercise.Fruit); break;
                case Activity.Listen: ShowListening(exercise); break;
                case Activity.Word: ShowWord(exercise); break;
                case Activity.Add:
                case Activity.Remove: ShowTransfer(exercise); break;
                default: ShowCompare(exercise); break;
            }
            questionActive = true;
            if (exercise.Activity == Activity.Listen && sound.Muted) UseHelp();
            studyClock.ObserveInput();
        }

        private void BeginActivity(string background, string title, string cue)
        {
            NewPage();
            SetBackdrop(background);
            LessonNavigation();
            Plaque($"{displayedIndex + 1}번째 · 전체 {lesson.Items.Count}", 22, .365f, .889f, .682f, .977f);
            Heading(title, .19f, .72f, .95f, .87f);
            WoodButton("다시 듣기", .82f, .875f, .975f, .977f, Cream, () => sound.Prompt(cue), 23);
            sound.Prompt(cue);
        }

        private void Heading(string title, float l, float b, float r, float t)
        {
            Text label = Label(page, title, 50, l, b, r, t, Color.clear);
            label.color = Cream;
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = Wood;
            outline.effectDistance = new Vector2(3, -4);
        }

        private void CompleteQuestion(string message, Text feedback, string solvedCue = null)
        {
            if (lesson == null || !AcceptingAnswer || !lesson.TryCommit(displayedIndex)) return;
            questionActive = false;
            checkpoint.Attempts++;
            if (checkpoint.CurrentHelp) checkpoint.Helped++;
            checkpoint.CurrentHelp = false;
            if (lesson.Finished)
            {
                int unlock = lessonMode == LessonMode.Counting ? 1 : lessonMode == LessonMode.Operations ? 2 : 0;
                if (unlock > MathSkill) PlayerPrefs.SetInt(SkillKey, unlock);
                RecordAward(lessonMode);
            }
            PersistLesson();
            feedback.text = message;
            sound.Answer(lesson.Finished, displayedIndex, solvedCue);
            if (!ReduceMotion && stage != null) stage.Celebrate();

            if (guideInLesson)
                WoodButton("다음", .849f, .875f, .972f, .976f, Green, NextLesson, 22);
            else
                WoodButton("다음", .864f, .104f, .975f, .249f, Green, NextLesson, 27);
        }

        private void UseHelp()
        {
            if (lesson == null || !AcceptingAnswer || checkpoint.CurrentHelp) return;
            checkpoint.CurrentHelp = true;
            PersistLesson();
        }

        private void NextLesson()
        {
            if (lesson == null || questionActive || pauseOverlay != null) return;
            if (lessonMode == LessonMode.Today && !lesson.Finished && !checkpoint.RestOffered &&
                checkpoint.Seconds >= checkpoint.Minutes * 60)
            {
                checkpoint.RestOffered = true;
                PersistLesson();
                NewPage();
                SetBackdrop("Garden");
                Heading("잠깐 쉬어도 좋아!", .26f, .68f, .95f, .90f);
                WoodButton("이어 하기", .38f, .40f, .62f, .56f, Green, ShowCurrentLesson);
                WoodButton("홈", .67f, .40f, .90f, .56f, Cream, ShowHome);
                return;
            }
            ShowCurrentLesson();
        }

        private void ShowLessonSummary()
        {
            guideInLesson = false;
            NewPage();
            string world = WorldTitle(lessonMode);
            SetBackdrop(WorldArt(lessonMode));
            if (LessonPlan.LegacyHangulOffset(lessonMode) >= 0) backAction = ShowHangulMap;
            else if (lessonMode != LessonMode.Today) backAction = ShowMath;
            Heading(lessonMode == LessonMode.Today ? "오늘의 학습 완료!" : world + " 완료!", .16f, .73f, .95f, .94f);
            Plaque($"{lesson.Items.Count}개 문제를 끝냈어. 참 잘했어요!", 32, .31f, .57f, .95f, .70f);
            if (lessonMode == LessonMode.Today)
                Plaque(DailyReview(), 25, .27f, .46f, .94f, .55f);
            if (lessonMode == LessonMode.HangulSounds)
                WoodButton("다음 탐험", .38f, .35f, .65f, .48f, Green, () => OpenLesson(LessonMode.HangulWords));
            else if (lessonMode == LessonMode.HangulWords)
                WoodButton("다음 탐험", .38f, .35f, .65f, .48f, Green, () => OpenLesson(LessonMode.HangulWriting));
            else if (lessonMode == LessonMode.HangulWriting || lessonMode == LessonMode.Comparing)
                WoodButton("도감", .38f, .35f, .65f, .48f, Gold, ShowGallery);
            else if (lessonMode == LessonMode.Counting)
                WoodButton("더하고 빼기", .38f, .35f, .65f, .48f, Green, () => OpenLesson(LessonMode.Operations));
            else if (lessonMode == LessonMode.Operations)
                WoodButton("비교 놀이", .38f, .35f, .65f, .48f, Green, () => OpenLesson(LessonMode.Comparing));
            else
                WoodButton("다시 하기", .38f, .35f, .65f, .48f, Gold, () => OpenLesson(lessonMode, true));
            WoodButton("자유 따라쓰기", .68f, .35f, .94f, .48f, Green, ShowCatalog, 27);
            if (lessonMode != LessonMode.Today)
                WoodButton("지도", .68f, .17f, .94f, .30f, Cream, () => backAction?.Invoke(), 27);
            WoodButton("홈", .025f, .86f, .13f, .97f, Cream, ShowHome, 23);
        }

        private void TickLesson()
        {
            if (!questionActive || lessonMode != LessonMode.Today || checkpoint == null || pauseOverlay != null ||
                !Application.isFocused) return;
            if (Input.GetMouseButtonDown(0) || Input.touchCount > 0) studyClock.ObserveInput();
            checkpoint.Seconds += studyClock.Advance(Mathf.Min(.10f, Time.unscaledDeltaTime));
        }

        private string DailyReview()
        {
            string glyph = null;
            int? quantity = null;
            foreach (LessonItem item in lesson.Items)
            {
                if (glyph == null && item.Activity == Activity.Trace) glyph = item.Glyph.Name;
                if (quantity == null && item.Activity == Activity.Count) quantity = item.Fruit.Quantity;
            }
            return quantity.HasValue ? $"과일 {quantity}개를 세고 {glyph}의 방향을 따라 썼어!" :
                $"수학 놀이를 하고 {glyph}의 방향을 따라 썼어!";
        }
    }
}
