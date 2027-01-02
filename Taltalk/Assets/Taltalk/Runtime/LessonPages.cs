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
        private const int SaveVersion = 3;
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
            public bool CurrentHelp, RequestedHelp, DailyRecommendationSpoken, CombinedAlphabet, EncounterReached;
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
            var hub = AdventureOverview("어디로 모험을 떠날까?");
            int routeFont = hub.Tablet ? 28 : 29;
            Place(hub.Route(0), "한글 모험", WritingTone.Honey, ShowHangulMap, routeFont, WritingIcon.Kind.Book, true);
            Place(hub.Route(1), "수학 탐험", WritingTone.Aqua, ShowMath, routeFont, WritingIcon.Kind.Number, true);
            Place(hub.Route(2), "영어 모험", WritingTone.Leaf, ShowEnglishMap, routeFont, WritingIcon.Kind.Book, true);
            var daily = Place(hub.Shortcut(1), "오늘의 학습", WritingTone.Leaf, ShowToday, 27, WritingIcon.Kind.Play, true);
            GuideToward((RectTransform)daily.transform);
            Place(hub.Shortcut(0), "자유 따라쓰기", WritingTone.Ivory, ShowCatalog, 23, WritingIcon.Kind.Pencil);
            Place(hub.Shortcut(2), "친구 변경", WritingTone.Ivory, () => ShowCompanionPicker(), 23, WritingIcon.Kind.Reset);
            Place(hub.Jump, ReduceMotion ? "움직임 켜기" : "같이 점프!",
                WritingTone.Honey, () =>
                {
                    if (ReduceMotion)
                    {
                        SetMotionEnabled(true);
                        // Rebuild all controls created in static mode, not just the actor.
                        ShowHome();
                    }
                    CelebrateStage();
                }, 21, WritingIcon.Kind.Star);
            Place(hub.Gallery, "도감", WritingTone.Ivory, ShowGallery, 22, WritingIcon.Kind.Book);
        }

        private HubLayout CurrentHub => new HubLayout(oldSafeArea.height > 0 && oldSafeArea.width > 0
            ? oldSafeArea.width / oldSafeArea.height : (float)Screen.width / Mathf.Max(1, Screen.height));

        private HubLayout AdventureOverview(string title, bool navigable = true)
        {
            var hub = CurrentHub;
            overviewTablet = hub.Tablet;
            overviewHome = navigable;
            SetBackdrop("AdventureGrove");
            void Portal(int i, string name, string art, Color32 trim, UnityAction action)
            {
                var box = hub.World(i);
                AdventureCard(name, art, box.Left, box.Right, trim, action, hub.Nameplate(i), box);
            }
            var green = new Color32(177, 221, 169, 255);
            var gold = new Color32(255, 231, 184, 255);
            if (navigable)
            {
                Portal(0, "반딧불 초원", "SunMeadow", green, ShowHangulMap);
                Portal(1, "과일 숲", "OrchardBridge", gold, ShowMath);
                Portal(2, "알파벳 정원", "AlphabetGarden", new Color32(170, 221, 250, 255), ShowEnglishMap);
            }
            else
            {
                AdventureCard("반딧불 초원", "Meadow", .035f, .464f, green, null);
                AdventureCard("과일 숲", "FruitForest", .536f, .965f, gold, null);
            }
            stage = ToyStage.Attach(page, sound, renderQuality, behindArtwork: false);
            if (stage == null)
            {
                if (navigable)
                {
                    ShowStoryPortrait(.272f, .325f, .408f, .657f);
                    StoryHeading("ㄱ ㄴ ㅏ", .048f, .464f, .272f, .633f);
                    StoryHeading("ABC", .706f, .44f, .934f, .61f, portalPalette: true, size: 64);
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
                stage.Companion(WithPanda, !ReduceMotion, navigable ? .34f : .5f, navigable ? .464f : .415f,
                    navigable ? (hub.Tablet ? .86f : .99f) : 1.42f, welcome: true, cheerHeight: navigable ? .31f : .58f);
            }
            var heading = hub.Title;
            // Bright AdventureGrove leaves wash out a floating gold title. A cream plaque
            // keeps the home heading readable without baking type into the painting.
            var titlePlate = Rect(page, "Home title", heading.Left, heading.Bottom, heading.Right, heading.Top);
            ApplyWritingFrame(titlePlate.gameObject.AddComponent<Image>(), WritingTone.Ivory);
            titlePlate.GetComponent<Image>().raycastTarget = false;
            var homeSeat = titlePlate.gameObject.AddComponent<Shadow>();
            homeSeat.effectColor = new Color32(42, 24, 12, 188);
            homeSeat.effectDistance = new Vector2(3.4f, -22f);
            StoryHeading(title, heading.Left + .018f, heading.Bottom + .012f, heading.Right - .018f, heading.Top - .008f, size: 46);
            var stars = hub.Stars;
            JourneyBadge(stars.Left, stars.Bottom, stars.Right, stars.Top, openClaw: true);
            Place(hub.Settings, "설정", WritingTone.Ivory, ShowSettings, 22, WritingIcon.Kind.Sound);
            return hub;
        }

        private int EarnedStars()
        {
            int stars = StickerStars();
            foreach (var book in ListeningStories.All)
                if (PlayerPrefs.GetInt(book.AwardKey, 0) == 1) stars++;
            return stars;
        }

        private int StickerStars()
        {
            int stars = 0;
            foreach (var world in StickerWorlds)
                if (HasAward(world)) stars += 3;
            return stars;
        }

        private Text JourneyBadge(float left = .025f, float bottom = .867f, float right = .135f, float top = .978f, bool openClaw = false)
        {
            int stars = AvailableStars();
            var badge = Rect(page, "별 " + stars, left, bottom, right, top);
            var face = badge.gameObject.AddComponent<Image>();
            ApplyWritingFrame(face, WritingTone.Honey);
            face.raycastTarget = openClaw;
            var badgeSeat = badge.gameObject.AddComponent<Shadow>();
            badgeSeat.effectColor = new Color32(42, 24, 12, 188);
            badgeSeat.effectDistance = new Vector2(2.2f, -13f);
            if (openClaw)
            {
                var entry = badge.gameObject.AddComponent<Button>();
                entry.targetGraphic = face;
                entry.onClick.AddListener(ConfirmClawVisit);
                AccessibilityName(entry, $"별 {stars}개, 인형 뽑기로 이동");
                if (!ReduceMotion) badge.gameObject.AddComponent<WoodButtonFeedback>();
            }
            var star = Rect(badge, "Star emblem", .08f, .17f, .37f, .91f).gameObject.AddComponent<WritingIcon>();
            star.Symbol = WritingIcon.Kind.Star;
            star.color = new Color32(238, 166, 30, 255);
            star.raycastTarget = false;
            var value = Label(badge, stars.ToString(CultureInfo.InvariantCulture), openClaw ? 26 : 30, .34f, .10f, .94f, .95f, Color.clear);
            value.fontStyle = FontStyle.Bold;
            return value;
        }

        private void AdventureCard(string title, string background, float left, float right, Color32 border,
            UnityAction open, UiBox? nameplate = null, UiBox? bounds = null)
        {
            var frame = Rect(page, title, left, bounds?.Bottom ?? .288f, right, bounds?.Top ?? .81f);
            var surface = frame.gameObject.AddComponent<JourneyFrame>();
            surface.color = border;
            surface.raycastTarget = false;
            // The painted grove left the card sitting flat. A contact shadow seats the plate.
            var cardSeat = frame.gameObject.AddComponent<Shadow>();
            cardSeat.effectColor = new Color32(42, 24, 12, 196);
            cardSeat.effectDistance = new Vector2(16.0f, -92f);
            var cardContact = frame.gameObject.AddComponent<Shadow>();
            cardContact.effectColor = new Color32(28, 14, 7, 190);
            cardContact.effectDistance = new Vector2(1.1f, -12f);
            var art = Rect(frame, "World", .025f, .028f, .975f, .972f).gameObject.AddComponent<FittedArtwork>();
            art.texture = SceneArt(background);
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
            float inset = right - left < .25f ? .092f : .232f;
            var signRect = nameplate is UiBox box
                ? Rect(page, "World name", box.Left, box.Bottom, box.Right, box.Top)
                : Rect(frame, "World name", inset, .923f, 1 - inset, 1.068f);
            var sign = signRect.gameObject.AddComponent<Image>();
            ApplyWritingFrame(sign, WritingTone.Honey);
            sign.raycastTarget = false;
            var signSeat = signRect.gameObject.AddComponent<Shadow>();
            signSeat.effectColor = new Color32(42, 24, 12, 188);
            signSeat.effectDistance = new Vector2(2.2f, -13f);
            var label = Label(sign.transform, title, nameplate.HasValue ? 23 : 25, .028f, .11f, .972f, .97f, Color.clear);
            StyleMenuText(label);
        }

        private void ShowToday()
        {
            LeaveLesson();
            NewPage();
            var saved = ReadCheckpoint(LessonMode.Today);
            ReadMenu(saved == null ? "GuideDailyPlan" : "DailyGuide");
            var hub = AdventureOverview("오늘의 학습", navigable: false);
            Place(hub.Gallery, "홈", WritingTone.Ivory, ShowHome, 22, WritingIcon.Kind.Home);
            string progress = saved == null ? $"추천 {DailyMinutes}분" :
                DailyGoalReached(saved) ? "오늘의 목표 완료" :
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
            if (stage != null)
            {
                stage.Companion(WithPanda, !ReduceMotion, .18f, .39f, 1.53f, welcome: true);
                stage.Fruit(FruitKind.Apple, .115f, .731f, .78f);
                stage.Fruit(FruitKind.Pear, .23f, .783f, .64f);
            }
            else ShowStoryPortrait(.034f, .128f, .328f, .73f);
            WritingButton(page, "홈", .025f, .86f, .142f, .975f, WritingTone.Ivory, ShowHome, 24, WritingIcon.Kind.Home);
            // Orchard sky is bright behind the gold heading.
            var titlePlate = Rect(page, "Math title", .35f, .827f, .95f, .97f);
            ApplyWritingFrame(titlePlate.gameObject.AddComponent<Image>(), WritingTone.Ivory);
            titlePlate.GetComponent<Image>().raycastTarget = false;
            var mathSeat = titlePlate.gameObject.AddComponent<Shadow>();
            mathSeat.effectColor = new Color32(42, 24, 12, 188);
            mathSeat.effectDistance = new Vector2(3.4f, -22f);
            StoryHeading("수학 탐험", .368f, .835f, .932f, .962f, size: 44);
            var fruit = WritingButton(page, "과일 세기", .37f, .49f, .63f, .64f, WritingTone.Leaf,
                () => StartWorld(LessonMode.Counting), 31, WritingIcon.Kind.Number);
            WritingButton(page, "큰 수 세기", .67f, .49f, .93f, .64f,
                MathSkill >= 1 ? WritingTone.Honey : WritingTone.Ivory, () =>
            {
                if (MathSkill < 1)
                {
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
            var items = LessonDeck.DealAdventure(mode, checkpoint.DeckSeed, checkpoint.Minutes, checkpoint.Skill, checkpoint.ReviewFocus,
                checkpoint.DailyRound, checkpoint.ReviewChallenge);
            lesson = new LessonProgress(items, checkpoint.Index);
            if (lesson.WithinEncounter) checkpoint.EncounterReached = true;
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
            if (mode != LessonMode.Today)
            {
                // A completed older chapter must stay completed after rounding up its last set.
                if (saved.Version < 3 && mode != LessonMode.Hangul && saved.Index > 0 &&
                    saved.Index == LessonPlan.Build(mode, saved.Minutes, saved.Skill, saved.ReviewFocus,
                        challenge: saved.ReviewChallenge).Count)
                    saved.Index = LessonDeck.DealAdventure(mode, saved.DeckSeed, saved.Minutes, saved.Skill,
                        saved.ReviewFocus, challenge: saved.ReviewChallenge).Count;
                return saved;
            }
            if (!LessonPlan.CanContinueDaily(saved.Day, includePast ? saved.Day : Day, saved.Index,
                saved.Minutes, saved.Seconds > 0, saved.DailyRound, previousPlan: saved.Version == 1, grouped: saved.Version >= 3)) return null;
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
            if (lessonMode == LessonMode.EnglishLowercase) checkpoint.CombinedAlphabet = true;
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
                lesson = new LessonProgress(LessonDeck.DealAdventure(LessonMode.Today, checkpoint.DeckSeed, checkpoint.Minutes, checkpoint.Skill,
                    dailyRound: checkpoint.DailyRound));
                PersistLesson();
            }

            currentRoute = adventureTrail ?? new AdventureTrail(lesson.EncounterIndex, checkpoint.DailyRound,
                checkpoint.DeckSeed, lessonMode == LessonMode.Today ? DailyOffset / LessonDeck.SetSize : 0);
            if (!checkpoint.EncounterReached)
            {
                ShowAdventureTrail();
                return;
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

        private void BeginActivity(string background, string cue, string detail = null)
        {
            NewPage();
            SetBackdrop(background);
            LessonNavigation();
            bool daily = lessonMode == LessonMode.Today;
            var progress = Plaque(daily ? DailyStepLabel() : $"{displayedIndex + 1}번째 · 전체 {lesson.Items.Count}",
                24, .322f, .868f, .705f, .975f);
            progress.fontStyle = FontStyle.Bold;
            if (daily) DailySkipButton(writing: false);
            progress.rectTransform.anchorMax = new Vector2(.56f, .94f);
            var track = Rect(progress.transform.parent, "Progress rail", .582f, .42f, .928f, .60f).gameObject.AddComponent<ProgressRail>();
            track.raycastTarget = false;
            const int groupSize = LessonDeck.SetSize;
            int firstBead = lesson.EncounterIndex * groupSize;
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
            if (!daily) JourneyBadge(.714f, .875f, .812f, .975f);
            activityReplay = ReplayButton(.82f, .875f, .975f, .977f,
                () => { if (AcceptingAnswer) ReplayActivityInstruction(); }, 23);
            SetActivityInstruction(cue, detail);
        }

        private static bool DailyGoalReached(Checkpoint saved) => saved.DailyRound > 0 ||
            saved.Index >= LessonDeck.DailyQuestions(saved.Minutes) || saved.Seconds >= saved.Minutes * 60;

        private long DailyOffset => LessonDeck.DailyOffset(checkpoint.Minutes, checkpoint.DailyRound);

        private string DailyStepLabel()
        {
            long step = DailyOffset + displayedIndex + 1;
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
            checkpoint.EncounterReached = lesson.WithinEncounter;
            if (checkpoint.Retries > 0 || checkpoint.RequestedHelp)
                RecordReview(lesson.Items[displayedIndex].Activity);
            checkpoint.Retries = 0;
            checkpoint.CurrentHelp = checkpoint.RequestedHelp = false;
            PersistLesson();
            ShowCurrentLesson();
        }

        private void Heading(string title, float l, float b, float r, float t) =>
            StoryHeading(title, l, b, r, t, size: 54);

        private void PlatedHeading(string title, float l, float b, float r, float t, int size = 44)
        {
            // Photoreal backdrops wash out a floating gold title. Seat it on the same ivory plate as home.
            var plate = Rect(page, title + " plate", l, b, r, t);
            var plateImage = plate.gameObject.AddComponent<Image>();
            ApplyWritingFrame(plateImage, WritingTone.Ivory);
            plateImage.raycastTarget = false;
            var seat = plate.gameObject.AddComponent<Shadow>();
            seat.effectColor = new Color32(42, 24, 12, 188);
            seat.effectDistance = new Vector2(3.4f, -22f);
            StoryHeading(title, l + .016f, b + .008f, r - .016f, t - .006f, size: size);
        }

        private void StoryHeading(string title, float l, float b, float r, float t, int accentLength = 0, bool portalPalette = false, int size = 58)
        {
            var label = Label(page, title, size, l, b, r, t, Color.clear);
            StyleMenuText(label);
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
            checkpoint.EncounterReached = lesson.WithinEncounter;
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
            if (!lesson.WithinEncounter) stage?.ClearChallenger(!ReduceMotion);

            Action next = lesson.WithinEncounter ? () => ShowCurrentLesson() : ShowEscape;
            pendingAdvance = StartCoroutine(AdvanceAfterFeedback(page, feedbackTime, next));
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
            if (lessonMode == LessonMode.EnglishPictures && lesson.Index == lesson.Items.Count / 2)
            {
                int story = (checkpoint.DeckSeed & int.MaxValue) % ListeningStories.All.Count;
                PlayStory(story, () => ShowCurrentLesson());
                return;
            }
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
            ShowClawMachine(true);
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
