using System;
using System.Collections;
using System.Globalization;
using Taltalk.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Taltalk
{
    public sealed partial class PracticeApp
    {
        private const int SaveVersion = 2;
        private const string MinutesKey = "Taltalk.daily.minutes";
        private const string SkillKey = "Taltalk.math.skill";
        private const string MotionKey = "Taltalk.settings.reduceMotion";

        [Serializable]
        private sealed class Checkpoint
        {
            public int Version, Index, Minutes, Skill, Helped, Attempts, Retries;
            public int DailyRound, Skipped, DeckSeed;
            public ReviewSkill ReviewFocus;
            public Activity ReviewChallenge;
            public float Seconds;
            public string Day;
            public bool CurrentHelp, RequestedHelp, DailyRecommendationSpoken;
        }

        private LessonMode lessonMode;
        private LessonProgress lesson;
        private Checkpoint checkpoint;
        private int displayedIndex;
        private bool questionActive;
        private bool AcceptingAnswer => questionActive && pauseOverlay == null;
        private bool guideInLesson;
        private bool reachedFinish;
        private LessonSound sound;
        private ToyStage stage;
        private Coroutine pendingAdvance;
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
            ReadMenu("EnglishHomeGuide");
            AdventureOverview("어디로 모험을 떠날까?");
            WritingButton(page, "한글 모험", .055f, .133f, .302f, .274f, WritingTone.Honey, ShowHangulMap, 33, WritingIcon.Kind.Book, true);
            WritingButton(page, "수학 탐험", .377f, .133f, .623f, .274f, WritingTone.Aqua, ShowMath, 33, WritingIcon.Kind.Number, true);
            WritingButton(page, "영어 모험", .698f, .133f, .945f, .274f, WritingTone.Leaf, ShowEnglishMap, 33, WritingIcon.Kind.Book, true);
            var daily = WritingButton(page, "오늘의 학습", .346f, .015f, .654f, .117f, WritingTone.Leaf, ShowToday, 31, WritingIcon.Kind.Play, true);
            GuideToward((RectTransform)daily.transform);
            WritingButton(page, "자유 따라쓰기", .082f, .015f, .323f, .117f, WritingTone.Ivory, ShowCatalog, 25, WritingIcon.Kind.Pencil);
            WritingButton(page, "친구 변경", .677f, .015f, .918f, .117f, WritingTone.Ivory, () => ShowCompanionPicker(), 24, WritingIcon.Kind.Reset);
            WritingButton(page, ReduceMotion ? "움직임 켜기" : "같이 점프!", .268f, .285f, .412f, .371f,
                WritingTone.Honey, () =>
                {
                    if (ReduceMotion)
                    {
                        SetMotionEnabled(true);
                        // Rebuild all controls created in static mode, not just the actor.
                        ShowHome();
                    }
                    CelebrateStage();
                }, 23, WritingIcon.Kind.Star);
            WritingButton(page, "도감", .145f, .867f, .247f, .978f, WritingTone.Ivory, ShowGallery, 24, WritingIcon.Kind.Book);
        }

        private void AdventureOverview(string title, bool navigable = true)
        {
            SetBackdrop("Meadow");
            daylight.enabled = !navigable;
            AdventureCard("반딧불 초원", "Meadow", .035f, navigable ? .323f : .464f, new Color32(177, 221, 169, 255), navigable ? ShowHangulMap : null);
            AdventureCard("과일 숲", "FruitForest", navigable ? .356f : .536f, navigable ? .644f : .965f, new Color32(255, 231, 184, 255), navigable ? ShowMath : null);
            if (navigable)
            {
                AdventureCard("알파벳 정원", "Garden", .677f, .965f, new Color32(170, 221, 250, 255), ShowEnglishMap);
                StoryHeading("A B C", .71f, .457f, .933f, .642f, portalPalette: true);
            }
            stage = ToyStage.Attach(page, sound, renderQuality, behindArtwork: false);
            if (stage == null)
            {
                if (navigable)
                {
                    ShowStoryPortrait(.267f, .367f, .413f, .677f);
                    StoryHeading("ㄱ ㄴ ㄷ", .065f, .457f, .272f, .642f);
                    StoryHeading("1 2 3", .408f, .457f, .611f, .642f);
                }
                else
                {
                    ShowStoryPortrait(.385f, .225f, .615f, .675f);
                    StoryHeading("ㄱ", .107f, .512f, .201f, .683f);
                    StoryHeading("ㄴ", .231f, .388f, .330f, .559f);
                    StoryHeading("ㅏ", .314f, .499f, .407f, .666f);
                    StoryHeading("1", .609f, .459f, .701f, .636f, 1);
                    StoryHeading("2", .702f, .578f, .794f, .758f);
                    StoryHeading("3", .797f, .480f, .889f, .657f);
                }
            }
            else
            {
                stage.BuildPortalToys(!ReduceMotion, navigable);
                stage.Decorate("Hub", !ReduceMotion);
                stage.Companion(WithPanda, !ReduceMotion, navigable ? .34f : .5f, navigable ? .49f : .415f,
                    navigable ? 1.04f : 1.42f, welcome: true, cheerHeight: .58f);
            }
            StoryHeading(title, .253f, .839f, .824f, .989f, portalPalette: true);
            JourneyBadge();
            WritingButton(page, "설정", .872f, .867f, .971f, .978f, WritingTone.Ivory, ShowSettings, 24, WritingIcon.Kind.Sound);
        }

        private int EarnedStars()
        {
            int stars = 0;
            foreach (var world in StickerWorlds)
                if (HasAward(world)) stars += 3;
            return stars;
        }

        private void JourneyBadge(float left = .025f, float bottom = .867f, float right = .135f, float top = .978f)
        {
            int stars = EarnedStars();
            var badge = Rect(page, "별 " + stars, left, bottom, right, top);
            ApplyWritingFrame(badge.gameObject.AddComponent<Image>(), WritingTone.Honey);
            badge.GetComponent<Image>().raycastTarget = false;
            var star = Rect(badge, "Star emblem", .08f, .17f, .37f, .91f).gameObject.AddComponent<WritingIcon>();
            star.Symbol = WritingIcon.Kind.Star;
            star.color = new Color32(238, 166, 30, 255);
            star.raycastTarget = false;
            var value = Label(badge, stars.ToString(CultureInfo.InvariantCulture), 30, .34f, .10f, .94f, .95f, Color.clear);
            value.fontStyle = FontStyle.Bold;
        }

        private void AdventureCard(string title, string background, float left, float right, Color32 border,
            UnityEngine.Events.UnityAction open)
        {
            var frame = Rect(page, title, left, .288f, right, .81f);
            var surface = frame.gameObject.AddComponent<JourneyFrame>();
            surface.color = border;
            surface.raycastTarget = false;
            var art = Rect(frame, "World", .012f, .018f, .988f, .981f).gameObject.AddComponent<FittedArtwork>();
            art.texture = Resources.Load<Texture2D>("Taltalk/" + background);
            art.Fill = true;
            art.Rounded = true;
            art.raycastTarget = open != null;
            if (open != null)
            {
                var hit = art.gameObject.AddComponent<Button>();
                hit.targetGraphic = art;
                hit.onClick.AddListener(open);
                AccessibilityName(hit, title);
            }
            var sign = Rect(frame, "World name", .272f, .932f, .728f, 1.089f).gameObject.AddComponent<Image>();
            ApplyWritingFrame(sign, WritingTone.Honey);
            sign.raycastTarget = false;
            var label = Label(sign.transform, title, 29, .028f, .11f, .972f, .97f, Color.clear);
            label.fontStyle = FontStyle.Bold;
        }

        private void ShowToday()
        {
            LeaveLesson();
            NewPage();
            var saved = ReadCheckpoint(LessonMode.Today);
            ReadMenu(saved == null ? "GuideDailyPlan" : "DailyGuide");
            AdventureOverview("오늘의 학습", navigable: false);
            WritingButton(page, "홈", .145f, .867f, .255f, .978f, WritingTone.Ivory, ShowHome, 24, WritingIcon.Kind.Home);
            string progress = saved == null ? $"추천 {DailyMinutes}분 · 내 속도로 해 봐!" :
                DailyGoalReached(saved) ? "더 하고 싶으면 계속 해 봐!" :
                $"완료 {saved.Attempts}개 · 추천 {saved.Minutes}분";
            Plaque(progress, 24, .334f, .181f, .666f, .289f);
            var play = WritingButton(page, saved == null ? "시작하기" : "이어 하기",
                .346f, .031f, .654f, .169f, WritingTone.Leaf, () => OpenLesson(LessonMode.Today), 35,
                WritingIcon.Kind.Next, true);
            HighlightContinue(play);
            GuideToward((RectTransform)play.transform);
            ChangeChildGuide("GuideDailyRepeat");
            if (saved != null)
                WritingButton(page, "새로 시작", .699f, .057f, .933f, .162f, WritingTone.Ivory, ConfirmDailyRestart, 25);
            AddReviewOffer(.058f, .057f, .301f, .162f);
        }

        private void ConfirmDailyRestart()
        {
            NewPage();
            backAction = ShowToday;
            SetBackdrop("Garden");
            Heading("오늘의 학습을 새로 할까?", .13f, .69f, .95f, .90f);
            Plaque("지금 이어 할 문제부터 다시 시작할 수 있어.", 28, .25f, .52f, .92f, .64f);
            var resume = WoodButton("이어 하기", .32f, .28f, .57f, .44f, Green, () => OpenLesson(LessonMode.Today));
            ReadMenu("GuideStartOver");
            GuideToward((RectTransform)resume.transform);
            WoodButton("처음부터 하기", .61f, .28f, .91f, .44f, Gold, () => OpenLesson(LessonMode.Today, true));
        }

        private void ShowMath()
        {
            LeaveLesson();
            NewPage();
            SetBackdrop("Orchard");
            ReadMenu(MathSkill == 0 ? "MathMapGuide" : "GuideMathNext");
            AnimateScenery("Orchard");
            WritingButton(page, "홈", .025f, .86f, .142f, .975f, WritingTone.Ivory, ShowHome, 24, WritingIcon.Kind.Home);
            Heading("수학 탐험", .27f, .75f, .92f, .94f);
            string prompt = MathSkill == 0 ? "과일을 하나씩 세어 보자!" :
                MathSkill == 1 ? "블록을 더하고 빼 볼까?" : "시소에서 양과 숫자를 비교해 보자!";
            Text hint = Plaque(prompt, 24, .37f, .69f, .87f, .79f);
            var fruit = WritingButton(page, "과일 세기", .37f, .49f, .63f, .64f, WritingTone.Leaf,
                () => StartWorld(LessonMode.Counting), 31, WritingIcon.Kind.Number);
            WritingButton(page, "큰 수 세기", .67f, .49f, .93f, .64f,
                MathSkill >= 1 ? WritingTone.Honey : WritingTone.Ivory, () =>
            {
                if (MathSkill < 1)
                {
                    hint.text = "먼저 과일 세기를 끝내 봐!";
                    ChildCueNow("GuideUnlockFruit");
                    PointChildGuide();
                }
                else StartWorld(LessonMode.BigCounting);
            }, 31, WritingIcon.Kind.Number);
            var blocks = WritingButton(page, "더하고 빼기", .37f, .29f, .63f, .44f,
                MathSkill >= 1 ? WritingTone.Honey : WritingTone.Ivory, () =>
            {
                if (MathSkill < 1)
                {
                    hint.text = "먼저 과일 세기를 끝내 봐!";
                    ChildCueNow("GuideUnlockFruit");
                    PointChildGuide();
                }
                else StartWorld(LessonMode.Operations);
            }, 30, WritingIcon.Kind.Play);
            var compare = WritingButton(page, "많고 적음 비교", .67f, .29f, .93f, .44f,
                MathSkill >= 2 ? WritingTone.Aqua : WritingTone.Ivory, () =>
            {
                if (MathSkill < 2)
                {
                    hint.text = "더 담고 빼는 놀이부터 해 봐!";
                    ChildCueNow(MathSkill == 0 ? "GuideUnlockFruit" : "GuideUnlockBlocks");
                    PointChildGuide();
                }
                else StartWorld(LessonMode.Comparing);
            }, 27, WritingIcon.Kind.Star);
            var suggested = MathSkill == 0 ? fruit : MathSkill == 1 ? blocks : compare;
            GuideToward((RectTransform)suggested.transform);
            WritingButton(page, "빈 숫자 찾기", .37f, .10f, .63f, .24f, WritingTone.Aqua,
                () => StartWorld(LessonMode.Sequences), 27, WritingIcon.Kind.Number);
            WritingButton(page, "덧셈·뺄셈 식", .67f, .10f, .93f, .24f, WritingTone.Leaf,
                () => StartWorld(LessonMode.Equations), 27, WritingIcon.Kind.Play);
        }

        private void OpenLesson(LessonMode mode, bool restart = false, ReviewSkill? focus = null, PracticeReturn? returning = null)
        {
            LeaveLesson();
            if (restart && HasAward(mode)) RecordAward(mode);
            lessonMode = mode;
            checkpoint = LoadCheckpoint(mode, restart, focus);
            var items = LessonDeck.Deal(mode, checkpoint.DeckSeed, checkpoint.Minutes, checkpoint.Skill, checkpoint.ReviewFocus,
                checkpoint.DailyRound, checkpoint.ReviewChallenge);
            lesson = new LessonProgress(items, checkpoint.Index);
            PersistLesson();
            ShowCurrentLesson(returning);
        }

        private Checkpoint LoadCheckpoint(LessonMode mode, bool restart, ReviewSkill? focus)
        {
            if (!restart && ReadCheckpoint(mode) is Checkpoint saved) return saved;
            var fresh = new Checkpoint { Version = SaveVersion, Minutes = DailyMinutes, Skill = MathSkill, Day = Day,
                DeckSeed = UnityEngine.Random.Range(1, int.MaxValue) };
            if (mode == LessonMode.Review)
            {
                var profile = ReviewProfile();
                fresh.ReviewFocus = focus ?? profile.Recommend(MathSkill) ?? ReviewSkill.Sounds;
                fresh.ReviewChallenge = profile.LastChallenge(fresh.ReviewFocus);
            }
            return fresh;
        }

        private Checkpoint ReadCheckpoint(LessonMode mode, bool includePast = false)
        {
            if (!PlayerPrefs.HasKey(SaveLessonKey(mode))) return ReadLegacyHangulWorld(mode);
            Checkpoint saved;
            try
            {
                saved = JsonUtility.FromJson<Checkpoint>(PlayerPrefs.GetString(SaveLessonKey(mode)));
            }
            catch (ArgumentException) { return null; }
            if (saved == null || saved.Version < 1 || saved.Version > SaveVersion) return null;
            if (mode != LessonMode.Today) return saved;
            if (!LessonPlan.CanContinueDaily(saved.Day, includePast ? saved.Day : Day, saved.Index,
                saved.Minutes, saved.Seconds > 0, saved.DailyRound, previousPlan: saved.Version == 1)) return null;
            if (saved.Version == 1) saved.Attempts = Math.Max(saved.Attempts, saved.Index);
            return saved;
        }

        private void LeaveLesson()
        {
            if (lesson != null) PersistLesson();
            lesson = null;
            checkpoint = null;
            guideInLesson = false;
            questionActive = false;
            reachedFinish = false;
        }

        private void PersistLesson()
        {
            if (lesson == null) return;
            checkpoint.Version = SaveVersion;
            if (lessonMode == LessonMode.Today) checkpoint.Day = Day;
            checkpoint.Index = lesson.Index;
            PlayerPrefs.SetString(SaveLessonKey(lessonMode), JsonUtility.ToJson(checkpoint));
            PlayerPrefs.Save();
        }

        private void ShowCurrentLesson(PracticeReturn? returning = null)
        {
            if (lesson.Finished)
            {
                if (lessonMode != LessonMode.Today)
                {
                    ShowLessonSummary();
                    return;
                }
                checkpoint.DailyRound = checkpoint.DailyRound == int.MaxValue ? 1 : checkpoint.DailyRound + 1;
                if (checkpoint.DeckSeed == 0) checkpoint.DeckSeed = UnityEngine.Random.Range(1, int.MaxValue);
                lesson = new LessonProgress(LessonDeck.Deal(LessonMode.Today, checkpoint.DeckSeed, checkpoint.Minutes, checkpoint.Skill,
                    dailyRound: checkpoint.DailyRound));
                PersistLesson();
            }

            displayedIndex = lesson.Index;
            var exercise = lesson.Current;
            guideInLesson = exercise.Activity == Activity.Trace;
            switch (exercise.Activity)
            {
                case Activity.Trace:
                    if (returning is PracticeReturn board && board.Mode == lessonMode && board.Index == lesson.Index &&
                        board.Writing?.Glyph == exercise.Glyph)
                    {
                        session = board.Writing;
                        showGuide = board.ShowGuide;
                    }
                    else
                    {
                        session = new PracticeSession(exercise.Glyph);
                        showGuide = true;
                    }
                    ShowBoard();
                    break;
                case Activity.Count: ShowCounting(exercise.Fruit); break;
                case Activity.Listen:
                case Activity.PictureWord: ShowListening(exercise); break;
                case Activity.Word: ShowWord(exercise); break;
                case Activity.WordToPicture: ShowWordToPicture(exercise); break;
                case Activity.InitialSound: ShowInitialSound(exercise); break;
                case Activity.WordBuild: ShowWordBuild(exercise); break;
                case Activity.Sequence: ShowSequence(exercise); break;
                case Activity.EquationAdd:
                case Activity.EquationSub: ShowEquation(exercise); break;
                case Activity.Add:
                case Activity.Remove: ShowTransfer(exercise); break;
                default: ShowCompare(exercise); break;
            }
            questionActive = true;
            if (exercise.Activity == Activity.Listen && sound.Muted) UseHelp(false);
            studyClock.ObserveInput();
        }

        private void BeginActivity(string background, string title, string cue, string detail = null, int accentLength = 0,
            bool woodenSign = false)
        {
            NewPage();
            SetBackdrop(background);
            LessonNavigation();
            bool daily = lessonMode == LessonMode.Today;
            var progress = Plaque(daily ? DailyStepLabel() : $"{displayedIndex + 1}번째 · 전체 {lesson.Items.Count}",
                24, .322f, .868f, .705f, .975f);
            progress.fontStyle = FontStyle.Bold;
            if (daily) DailySkipButton(writing: false);
            else
            {
                progress.rectTransform.anchorMax = new Vector2(.56f, .94f);
                var track = Rect(progress.transform.parent, "Progress rail", .582f, .42f, .928f, .60f).gameObject.AddComponent<ProgressRail>();
                track.raycastTarget = false;
                int groupSize = LessonPlan.IsEnglish(lessonMode) ? 5 : lesson.Items.Count > 10 ? 8 : lesson.Items.Count;
                int firstBead = groupSize > 0 ? displayedIndex / groupSize * groupSize : 0;
                int beads = Mathf.Min(groupSize, lesson.Items.Count - firstBead);
                int doneInGroup = Mathf.Clamp(displayedIndex - firstBead, 0, beads);
                track.FillFraction = beads > 1 ? (float)doneInGroup / (beads - 1) : 1f;
                for (int i = 0; i < beads; i++)
                {
                    int question = firstBead + i;
                    float span = .35f / beads;
                    float left = .582f + i * span;
                    var bead = Rect(progress.transform.parent, "Lesson progress bead", left, .32f, left + span * .78f, .70f);
                    var light = bead.gameObject.AddComponent<LessonProgressBead>();
                    light.raycastTarget = false;
                    light.Current = question == displayedIndex;
                    light.color = question < displayedIndex ? new Color32(246, 186, 48, 255)
                        : question == displayedIndex ? new Color32(106, 206, 108, 255) : new Color32(226, 194, 144, 255);
                }
                JourneyBadge(.714f, .875f, .812f, .975f);
            }
            if (woodenSign)
            {
                for (int side = 0; side < 2; side++)
                {
                    float x = side == 0 ? .321f : .717f;
                    var rope = Rect(page, "Sign rope", x, .855f, x + .011f, .916f).gameObject.AddComponent<Image>();
                    ApplyWritingFrame(rope, WritingTone.Honey);
                    rope.raycastTarget = false;
                    rope.rectTransform.localRotation = Quaternion.Euler(0, 0, side == 0 ? -9 : 9);
                }
                var sign = Rect(page, "Hanging lesson sign", .285f, .754f, .763f, .885f);
                ApplyWritingFrame(sign.gameObject.AddComponent<Image>(), WritingTone.Honey);
                sign.GetComponent<Image>().raycastTarget = false;
                var caption = Label(sign, title, 39, .025f, .12f, .975f, .969f, Color.clear);
                caption.fontStyle = FontStyle.Bold;
            }
            else StoryHeading(title, .302f, .73f, .944f, .877f, accentLength);
            activityReplay = ReplayButton(.82f, .875f, .975f, .977f,
                () => { if (AcceptingAnswer) ReplayActivityInstruction(); }, 23);
            SetActivityInstruction(cue, detail);
        }

        private static bool DailyGoalReached(Checkpoint saved) => saved.DailyRound > 0 ||
            saved.Index >= LessonPlan.RecommendedDailyCount(saved.Minutes) || saved.Seconds >= saved.Minutes * 60;

        private string DailyStepLabel()
        {
            long step = displayedIndex + 1;
            if (checkpoint.DailyRound > 0)
                step += LessonPlan.RecommendedDailyCount(checkpoint.Minutes) +
                    ((long)checkpoint.DailyRound - 1) * LessonPlan.DailyContinuationCount;
            return DailyGoalReached(checkpoint) ? $"{step}번째 · 계속 학습" : $"{step}번째 · 추천 {checkpoint.Minutes}분";
        }

        private void DailySkipButton(bool writing)
        {
            if (lessonMode != LessonMode.Today) return;
            var activity = page;
            UnityAction skip = () =>
            {
                if (page == activity) SkipDailyQuestion();
            };
            WritingButton(page, "건너뛰기", writing ? .844f : .703f, writing ? .842f : .888f,
                writing ? .976f : .815f, .978f, WritingTone.Ivory, skip, writing ? 25 : 22, WritingIcon.Kind.Next, true);
        }

        private void SkipDailyQuestion()
        {
            if (lessonMode != LessonMode.Today || lesson == null || !AcceptingAnswer || !lesson.TryCommit(displayedIndex)) return;
            questionActive = false;
            checkpoint.Skipped++;
            if (checkpoint.Retries > 0 || checkpoint.RequestedHelp)
                RecordReview(lesson.Items[displayedIndex].Activity);
            checkpoint.Retries = 0;
            checkpoint.CurrentHelp = checkpoint.RequestedHelp = false;
            PersistLesson();
            ShowCurrentLesson();
        }

        private void Heading(string title, float l, float b, float r, float t)
        {
            Text label = Label(page, title, 54, l, b, r, t, Color.clear);
            label.fontStyle = FontStyle.Bold;
            label.gameObject.AddComponent<WritingTitleColor>();
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = Wood;
            outline.effectDistance = new Vector2(2.8f, -2.8f);
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color32(70, 48, 31, 160);
            shadow.effectDistance = new Vector2(0, -3);
        }

        private void StoryHeading(string title, float l, float b, float r, float t, int accentLength = 0, bool portalPalette = false)
        {
            var label = Label(page, title, 58, l, b, r, t, Color.clear);
            label.fontStyle = FontStyle.Bold;
            var palette = label.gameObject.AddComponent<WritingTitleColor>();
            palette.GlyphLength = accentLength;
            palette.Portal = portalPalette;
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = Wood;
            outline.effectDistance = new Vector2(3, -3);
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color32(70, 48, 31, 165);
            shadow.effectDistance = new Vector2(0, -3);
        }

        private readonly PraiseSequence praise = new PraiseSequence();

        private void CompleteQuestion(string message, Text feedback, string solvedCue = null, float feedbackTime = 1.15f)
        {
            if (lesson == null || !AcceptingAnswer || !lesson.TryCommit(displayedIndex)) return;
            questionActive = false;
            EndChildGuide();
            if (activityReplay != null) activityReplay.interactable = false;
            checkpoint.Attempts++;
            bool retried = checkpoint.Retries > 0;
            if (checkpoint.CurrentHelp) checkpoint.Helped++;
            checkpoint.CurrentHelp = false;
            if (!LessonPlan.IsEnglish(lessonMode)) RecordReview(lesson.Items[displayedIndex].Activity);
            else
            {
                checkpoint.Retries = 0;
                checkpoint.RequestedHelp = false;
            }
            if (lesson.Finished && lessonMode != LessonMode.Today)
            {
                reachedFinish = true;
                int unlock = lessonMode == LessonMode.Counting ? 1 : lessonMode == LessonMode.Operations ? 2 : 0;
                if (unlock > MathSkill) PlayerPrefs.SetInt(SkillKey, unlock);
                RecordAward(lessonMode);
            }
            bool dailyRecommendation = lessonMode == LessonMode.Today && !checkpoint.DailyRecommendationSpoken &&
                (lesson.Finished && checkpoint.DailyRound == 0 || DailyGoalReached(checkpoint));
            if (dailyRecommendation) checkpoint.DailyRecommendationSpoken = true;
            PersistLesson();
            feedback.text = message;
            completedQuestionCue = solvedCue;
            bool last = lesson.Finished && (lessonMode != LessonMode.Today || checkpoint.DailyRound == 0);
            completedPraiseCue = praise.Next(lesson.Items[displayedIndex].Activity, retried, last);
            sound.Answer(solvedCue, completedPraiseCue);
            if (dailyRecommendation) sound.Then("GuideDailyMore");
            if (lessonMode == LessonMode.HangulWriting) stage?.PlaceBridgeStep(displayedIndex, !ReduceMotion);
            CelebrateStage();

            pendingAdvance = StartCoroutine(AdvanceAfterFeedback(page, feedbackTime, NextLesson));
        }

        private void UseHelp(bool requested = true)
        {
            if (lesson == null || !AcceptingAnswer || (checkpoint.CurrentHelp && (!requested || checkpoint.RequestedHelp))) return;
            checkpoint.CurrentHelp = true;
            checkpoint.RequestedHelp |= requested;
            PersistLesson();
        }

        private void NextLesson()
        {
            if (lesson == null || questionActive || pauseOverlay != null) return;
            ShowCurrentLesson();
        }

        private IEnumerator AdvanceAfterFeedback(RectTransform activity, float minimumTime, Action advance)
        {
            float visibleTime = 0;
            while (page == activity)
            {
                yield return null;
                if (pauseOverlay != null || guideAppPaused || (!Application.isBatchMode && !appHasFocus)) continue;
                visibleTime += Mathf.Min(Time.unscaledDeltaTime, .1f);
                if (visibleTime < minimumTime || sound.HasNarration) continue;
                if (stage == null || !stage.CatchInProgress || visibleTime >= 2f) break;
            }
            pendingAdvance = null;
            if (page == activity) advance();
        }

        private void ShowLessonSummary()
        {
            guideInLesson = false;
            NewPage();
            SetBackdrop(WorldArt(lessonMode));
            bool firstArrival = reachedFinish;
            ShowWorldFinale(lessonMode, firstArrival);
            reachedFinish = false;
            backAction = ShowHome;

            var panel = Rect(page, "Chapter end popup", .258f, .709f, .826f, .976f);
            ApplyWritingFrame(panel.gameObject.AddComponent<Image>(), WritingTone.Honey);
            var bunting = Rect(panel, "Celebration bunting", .03f, .79f, .97f, 1.03f).gameObject.AddComponent<BuntingFlags>();
            bunting.raycastTarget = false;
            JourneyBadge(.022f, .855f, .128f, .968f);
            void OpenCollection() => OpenAlbum(Mathf.Max(0, Array.IndexOf(StickerWorlds, lessonMode)) / AlbumSize);
            if (NextChapter().HasValue || LessonPlan.IsEnglish(lessonMode))
                WritingButton(page, "도감", .136f, .855f, .240f, .968f, WritingTone.Ivory, OpenCollection, 23, WritingIcon.Kind.Book);
            if (firstArrival && !ReduceMotion) StartCoroutine(LowerChapterSign(panel));
            string title = WorldTitle(lessonMode) + " 완료!";
            var headline = Label(panel, title, 47, .06f, .57f, .94f, .939f, Color.clear);
            headline.fontStyle = FontStyle.Bold;
            headline.gameObject.AddComponent<WritingTitleColor>();
            var outline = headline.gameObject.AddComponent<Outline>();
            outline.effectColor = Wood;
            outline.effectDistance = new Vector2(2, -2);
            string result = $"{lesson.Items.Count}개 문제를 끝냈어. 참 잘했어요!";
            Label(panel, result, 25, .10f, .375f, .90f, .621f, Color.clear);

            string voiceCue;
            var nextMode = NextChapter();
            Button primary;
            if (nextMode.HasValue)
            {
                Label(panel, "다음 모험을 떠날까?", 23, .075f, .112f, .925f, .391f, Color.clear);
                primary = WritingButton(page, "다음 탐험", .556f, .018f, .777f, .142f, WritingTone.Leaf,
                    () => OpenLesson(nextMode.Value), 33, WritingIcon.Kind.Next, true);
                WritingButton(page, "다시 하기", .793f, .018f, .967f, .142f, WritingTone.Honey,
                    () => OpenLesson(lessonMode, true), 27, WritingIcon.Kind.Reset, true);
                voiceCue = "ChapterContinue";
            }
            else if (lessonMode == LessonMode.Review)
            {
                primary = WoodButton("다시 하기", .551f, .018f, .762f, .129f, Green,
                    () => OpenLesson(LessonMode.Review, true, checkpoint.ReviewFocus), 27);
                voiceCue = "ReviewDone";
            }
            else if (LessonPlan.IsEnglish(lessonMode))
            {
                primary = WritingButton(page, "영어 모험", .508f, .018f, .750f, .136f, WritingTone.Leaf,
                    ShowEnglishMap, 28, WritingIcon.Kind.Next);
                WritingButton(page, "다시 하기", .269f, .018f, .485f, .136f, WritingTone.Honey,
                    () => StartWorld(lessonMode), 26, WritingIcon.Kind.Reset);
                voiceCue = "EnglishFinish";
            }
            else
            {
                primary = WoodButton("도감", .551f, .018f, .762f, .129f, Green, OpenCollection, 28);
                voiceCue = "ChapterDone";
            }
            if (nextMode.HasValue)
            {
                WritingButton(page, "그만", .035f, .018f, .151f, .142f, WritingTone.Ivory, ShowHome, 27);
                WritingButton(page, "자유 따라쓰기", .161f, .018f, .333f, .142f, WritingTone.Ivory, ShowCatalog, 24);
            }
            else
            {
                WoodButton("그만", .781f, .018f, .963f, .129f, Cream, ShowHome, 27);
                WoodButton("자유 따라쓰기", .04f, .018f, .259f, .129f, Gold, ShowCatalog, 24);
            }
            HighlightContinue(primary);
            ReplayButton(.844f, .833f, .978f, .947f, ReplayActivityInstruction, 20);
            StartChildGuide(voiceCue, menu: true);
            if (nextMode.HasValue) ChangeChildGuide("GuideNextWorld");
            else if (lessonMode != LessonMode.Review && !LessonPlan.IsEnglish(lessonMode)) ChangeChildGuide("GuideEndWorld");
            GuideToward((RectTransform)primary.transform);
        }

        private LessonMode? NextChapter()
        {
            switch (lessonMode)
            {
                case LessonMode.HangulSounds: return LessonMode.HangulWords;
                case LessonMode.HangulPictures: return HasAward(LessonMode.HangulSounds) ? LessonMode.HangulWords : LessonMode.HangulSounds;
                case LessonMode.HangulWords: return LessonMode.HangulWriting;
                case LessonMode.Counting: return LessonMode.Operations;
                case LessonMode.Operations: return LessonMode.Comparing;
                default: return null;
            }
        }

        private void TickLesson()
        {
            if (!questionActive || lessonMode != LessonMode.Today || checkpoint == null || pauseOverlay != null ||
                !Application.isFocused) return;
            if (Input.GetMouseButtonDown(0) || Input.touchCount > 0) studyClock.ObserveInput();
            checkpoint.Seconds += studyClock.Advance(Mathf.Min(.10f, Time.unscaledDeltaTime));
        }
    }
}
