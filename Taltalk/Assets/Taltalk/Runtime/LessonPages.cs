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
            public int Version, Index, Cell, Stroke, Minutes, Skill;
            public float Seconds;
            public string Day;
            public bool RestOffered;
        }

        private LessonMode lessonMode;
        private LessonProgress lesson;
        private Checkpoint checkpoint;
        private int displayedIndex;
        private bool questionActive;
        private bool guideInLesson;
        private LessonSound sound;
        private ToyStage stage;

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
            NewPage();
            SetBackdrop("Meadow");
            Heading(AppIdentity.DisplayName, .15f, .79f, .85f, .96f);
            AdventureCard("한글 모험", "Meadow", .07f, .46f, Gold, () => OpenLesson(LessonMode.Hangul));
            AdventureCard("수학 탐험", "Orchard", .54f, .93f, Sky, ShowMath);
            WoodButton("오늘의 학습", .18f, .08f, .49f, .235f, Green, ShowToday);
            WoodButton("자유 따라쓰기", .53f, .08f, .84f, .235f, Gold, ShowCatalog);
            WoodButton("설정", .865f, .08f, .972f, .184f, Cream, ShowSettings, 24);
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
            Plaque($"추천 {DailyMinutes}분 · 내 속도로 해 봐!", 28, .36f, .42f, .90f, .53f);
            WoodButton("시작 · 이어 하기", .42f, .24f, .83f, .39f, Green, () => OpenLesson(LessonMode.Today));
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
        }

        private void ShowMath()
        {
            LeaveLesson();
            NewPage();
            SetBackdrop("Orchard");
            WoodButton("홈", .025f, .86f, .13f, .97f, Cream, ShowHome, 23);
            Heading("수학 탐험", .27f, .75f, .92f, .94f);
            Text hint = Plaque("과일을 하나씩 세어 보자!", 24, .37f, .69f, .87f, .79f);
            WoodButton("과일 세기", .37f, .49f, .63f, .64f, Green, () => OpenLesson(LessonMode.Counting));
            WoodButton("큰 수 세기", .67f, .49f, .93f, .64f, Gold, () =>
            {
                if (MathSkill < 1) hint.text = "먼저 과일 세기를 끝내 봐!";
                else OpenLesson(LessonMode.BigCounting);
            });
            WoodButton("더하고 빼기", .37f, .29f, .63f, .44f, Gold, () =>
            {
                if (MathSkill < 1) hint.text = "먼저 과일 세기를 끝내 봐!";
                else OpenLesson(LessonMode.Operations);
            });
            WoodButton("많고 적음 비교", .67f, .29f, .93f, .44f, Gold, () =>
            {
                if (MathSkill < 2) hint.text = "더 담고 빼는 놀이부터 해 봐!";
                else OpenLesson(LessonMode.Comparing);
            }, 27);
        }

        private void OpenLesson(LessonMode mode, bool restart = false)
        {
            LeaveLesson();
            lessonMode = mode;
            checkpoint = LoadCheckpoint(mode, restart);
            var items = LessonPlan.Build(mode, checkpoint.Minutes, checkpoint.Skill);
            lesson = new LessonProgress(items, checkpoint.Index, checkpoint.Cell, checkpoint.Stroke);
            PersistLesson();
            ShowCurrentLesson();
        }

        private Checkpoint LoadCheckpoint(LessonMode mode, bool restart)
        {
            Checkpoint saved = null;
            if (!restart && PlayerPrefs.HasKey(SaveLessonKey(mode)))
            {
                try { saved = JsonUtility.FromJson<Checkpoint>(PlayerPrefs.GetString(SaveLessonKey(mode))); }
                catch (ArgumentException) { }
            }
            if (saved != null && saved.Version == SaveVersion && (mode != LessonMode.Today || saved.Day == Day))
                return saved;
            return new Checkpoint { Version = SaveVersion, Minutes = DailyMinutes, Skill = MathSkill, Day = Day };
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
        }

        private void BeginActivity(string background, string title, string cue)
        {
            NewPage();
            SetBackdrop(background);
            WoodButton("홈", .023f, .875f, .131f, .977f, Cream, ShowHome, 23);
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

        private void CompleteQuestion(string message, Text feedback)
        {
            if (lesson == null || !lesson.TryCommit(displayedIndex)) return;
            questionActive = false;
            if (lesson.Finished)
            {
                int unlock = lessonMode == LessonMode.Counting ? 1 : lessonMode == LessonMode.Operations ? 2 : 0;
                if (unlock > MathSkill) PlayerPrefs.SetInt(SkillKey, unlock);
            }
            PersistLesson();
            feedback.text = message;
            sound.Answer(lesson.Finished, displayedIndex);
            if (!ReduceMotion && stage != null) stage.Celebrate();

            if (guideInLesson)
                WoodButton("다음", .849f, .875f, .972f, .976f, Green, NextLesson, 22);
            else
                WoodButton("다음", .864f, .104f, .975f, .249f, Green, NextLesson, 27);
        }

        private void NextLesson()
        {
            if (lesson == null) return;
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
            SetBackdrop(lessonMode == LessonMode.Hangul ? "Garden" : "Orchard");
            Heading(lessonMode == LessonMode.Today ? "오늘의 학습 완료!" : "모험 완료!", .24f, .73f, .95f, .94f);
            Plaque($"{lesson.Items.Count}개 문제를 끝냈어. 참 잘했어요!", 32, .31f, .52f, .95f, .67f);
            if (lessonMode == LessonMode.Counting)
                WoodButton("더하고 빼기", .38f, .35f, .65f, .48f, Green, () => OpenLesson(LessonMode.Operations));
            else if (lessonMode == LessonMode.Operations)
                WoodButton("비교 놀이", .38f, .35f, .65f, .48f, Green, () => OpenLesson(LessonMode.Comparing));
            else
                WoodButton("다시 하기", .38f, .35f, .65f, .48f, Gold, () => OpenLesson(lessonMode, true));
            WoodButton("자유 따라쓰기", .68f, .35f, .94f, .48f, Green, ShowCatalog, 27);
            WoodButton("홈", .025f, .86f, .13f, .97f, Cream, ShowHome, 23);
        }

        private void TickLesson()
        {
            if (questionActive && lessonMode == LessonMode.Today && checkpoint != null)
                checkpoint.Seconds += Mathf.Min(.10f, Time.unscaledDeltaTime);
        }
    }
}
