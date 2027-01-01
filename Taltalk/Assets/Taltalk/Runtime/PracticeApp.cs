using System.Collections;
using Taltalk.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Taltalk
{
    public sealed partial class PracticeApp : MonoBehaviour
    {
        private static readonly Color Ink = new Color32(70, 47, 33, 255);
        private static readonly Color Cream = new Color32(255, 248, 228, 255);
        private static readonly Color Gold = new Color32(244, 202, 132, 255);
        private static readonly Color Green = new Color32(164, 215, 162, 255);
        private RectTransform safe, page;
        private Font font, displayFont;
        private Sprite woodFrame;
        private PracticeSession session;
        private int category, item;
        private int numberRange;
        private bool writingScene, overviewHome;
        private bool? overviewTablet;
        private CanvasScaler scaler;
        private Rect oldSafeArea;
        private Vector2Int resolution;
        private Text status, writingFeedback;
        private Button writingForward;
        private bool hasNextGlyph;
        private StrokePad pad;
        private bool showGuide = true;
        private Coroutine demo;
        private StoryEffects storyEffects;
        private readonly StageRenderQuality renderQuality = new StageRenderQuality();
        private readonly LandscapeMeshes landscapeMeshes = new LandscapeMeshes();
        private bool appHasFocus = true;
        private double lastAnimationTime;

        private ToyStage VisibleStage => pauseOverlay != null ? restStage : stage;

        private void LateUpdate()
        {
            // One clock for the currently visible page, independent of timeScale and audio focus.
            double now = Time.realtimeSinceStartupAsDouble;
            float elapsed = lastAnimationTime > 0 ? (float)(now - lastAnimationTime) : Time.unscaledDeltaTime;
            lastAnimationTime = now;
            var visible = VisibleStage;
            if (visible != null) visible.AdvanceFrame(Mathf.Clamp(elapsed, 0, .075f));
        }

        private void Awake()
        {
            Screen.autorotateToPortrait = Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = Screen.autorotateToLandscapeRight = true;
            if (Application.isMobilePlatform)
            {
                Screen.orientation = ScreenOrientation.AutoRotation;
                Application.targetFrameRate = 60;
            }
            font = Resources.Load<Font>("Taltalk/NotoSansKR");
            displayFont = Resources.Load<Font>("Taltalk/ForestTitle");
            var frame = Resources.Load<Texture2D>("Taltalk/ButtonFrame");
            if (frame != null)
                woodFrame = Sprite.Create(frame, new UnityEngine.Rect(0, 0, frame.width, frame.height),
                    new Vector2(.5f, .5f), 260, 0, SpriteMeshType.FullRect, new Vector4(96, 96, 96, 96));
            LoadWritingSkin();
            var camera = new GameObject("Display camera", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(transform, false);
            camera.cullingMask = 0;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Cream;
            camera.depth = -1;
            var canvas = new GameObject("Taltalk canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);

            backdrop = canvas.AddComponent<RawImage>();
            backdrop.raycastTarget = false;
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var events = new GameObject("Touch and mouse", typeof(EventSystem), typeof(StandaloneInputModule));
                events.transform.SetParent(transform);
            }
            safe = Rect(canvas.transform, "Safe area", 0, 0, 1, 1);
            UpdateSafeArea();
            SetBackdrop("Garden");
            sound = gameObject.AddComponent<LessonSound>();
            sound.SetCompanion(WithPanda);
            if (ChoseCompanion) ShowHome();
            else ShowCompanionPicker(true);
            buildingFirstMenu = false;
            ShowLaunchPresentation(canvas.transform);
            StartAndroidAccessibility();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) backAction?.Invoke();
            if (pad != null && pad.IsDrawing && Input.touchCount > 1) pad.Cancel();
            TickCaregiver();
            TickLesson();
            TickAdventureTrail();
            TickChildGuide();
            TickAndroidAccessibility();
            if (Screen.safeArea != oldSafeArea || resolution.x != Screen.width || resolution.y != Screen.height)
            {
                if (pad != null) pad.Cancel();
                UpdateSafeArea();
                if (overviewTablet.HasValue && overviewTablet.Value != CurrentHub.Tablet)
                {
                    // A foldable can cross the breakpoint while the confirmation is open.
                    bool reopen = pauseOverlay != null;
                    if (overviewHome) ShowHome(); else ShowToday();
                    if (reopen) ConfirmClawVisit();
                }
            }
        }

        private void OnDestroy()
        {
            StopAndroidAccessibility();
            if (woodFrame != null) Destroy(woodFrame);
            ReleaseWritingSkin();
            landscapeMeshes.Release();
            PictureArt.Release();
            DollArt.Release();
        }

        private void UpdateSafeArea()
        {
            oldSafeArea = Screen.safeArea;
            resolution = new Vector2Int(Screen.width, Screen.height);
            var size = new Vector2(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
            var available = oldSafeArea.width > 0 && oldSafeArea.height > 0 ?
                oldSafeArea : new UnityEngine.Rect(Vector2.zero, size);
            // Keep the short axis from inflating text on extra-wide phones and tall tablets.
            float aspect = available.width / available.height;
            scaler.matchWidthOrHeight = Mathf.Lerp(.32f, .90f, Mathf.InverseLerp(1.48f, 2.14f, aspect));
            float width = writingScene ? Mathf.Min(available.width, available.height * 2.2f) : available.width;
            float height = writingScene ? Mathf.Min(available.height, width * .75f) : available.height;
            Vector2 half = new Vector2(width, height) * .5f;
            Vector2 min = available.center - half, max = available.center + half;
            safe.anchorMin = new Vector2(min.x / size.x, min.y / size.y);
            safe.anchorMax = new Vector2(max.x / size.x, max.y / size.y);
            AlignPauseToSafeArea();
            FrameBackdrop();
            FrameLaunchPresentation();
        }

        private void NewPage(bool forWriting = false)
        {
            if (pendingAdvance != null)
            {
                StopCoroutine(pendingAdvance);
                pendingAdvance = null;
            }
            ClosePauseOverlay();
            overviewTablet = null;
            EndChildGuide();
            StopDemo();
            sound.Stop();
            backAction = ShowHome;
            caregiverPanel = false;
            ClearAccessibleNames();
            studyClock.Pause();
            questionActive = false;
            adventureTrail = null;
            adventureMove = null;
            activityReplay = null;
            completedQuestionCue = null;
            completedPraiseCue = null;
            stage = null;
            stageCompanion = null;
            storyEffects = null;
            if (page != null)
            {
                page.gameObject.SetActive(false);
                Destroy(page.gameObject);
            }
            pad = null;
            page = Rect(safe, "Practice", 0, 0, 1, 1);
            if (writingScene != forWriting)
            {
                writingScene = forWriting;
                UpdateSafeArea();
            }
        }

        private void ShowCatalog()
        {
            LeaveLesson();
            NewPage(forWriting: true);
            backAction = ExitPracticeCatalog;
            SetBackdrop("WritingGarden");
            ReadMenu("CatalogGuide");
            WritingButton(page, practiceReturn.HasValue ? "학습으로" : "홈", .035f, .846f, .171f, .981f,
                WritingTone.Ivory, ExitPracticeCatalog, 24, WritingIcon.Kind.Back);
            Heading("자유 따라쓰기", .21f, .838f, .83f, .981f);

            var panel = Rect(page, "Catalog", .09f, .117f, .91f, .812f);
            PaperPanel(panel);
            for (int i = 0; i < GlyphCatalog.Categories.Length; i++)
            {
                int tab = i;
                float x = .026f + i * .24f;
                WritingButton(panel, GlyphCatalog.Categories[i], x, .812f, x + .228f, .971f,
                    i == category ? WritingTone.Leaf : WritingTone.Ivory, () => { category = tab; ShowCatalog(); }, 27);
            }

            var glyphs = GlyphCatalog.For(category);
            int first = 0, end = glyphs.Count;
            bool numeric = category == 3;
            if (numeric)
            {
                for (int range = 0; range < 10; range++)
                {
                    int selected = range;
                    int low = RangeStart(range);
                    int high = RangeEnd(range);
                    float x = .026f + (range % 5) * .19f;
                    float y = range < 5 ? .649f : .504f;
                    string caption = range < 2 ? $"{low}부터 {high}까지" : $"{low}~{high}";
                    WritingButton(panel, caption, x, y, x + .18f, y + .137f,
                        range == numberRange ? WritingTone.Leaf : WritingTone.Ivory,
                        () => { numberRange = selected; ShowCatalog(); }, 22);
                }
                first = RangeStart(numberRange);
                end = RangeEnd(numberRange) + 1;
            }
            Button firstChoice = null;
            for (int i = first; i < end; i++)
            {
                int index = i;
                Glyph glyph = glyphs[i];
                int cell = i - first;
                float x = .033f + cell % 7 * .135f;
                float y = (numeric ? .292f : .55f) - cell / 7 * .215f;
                var choice = WritingButton(panel, glyph.Name, x, y, x + .124f, y + .183f, WritingTone.Honey, () => Open(index), 38);
                if (glyph.SpokenName != null && glyph.SpokenName != glyph.Name)
                    AccessibilityName(choice, $"{glyph.Name}, {glyph.SpokenName}");
                if (firstChoice == null) firstChoice = choice;
            }
            if (firstChoice != null) GuideToward((RectTransform)firstChoice.transform);
            Label(page, "연습할 글자나 숫자를 골라 봐!", 25, .22f, .013f, .78f, .106f, Cream);
        }

        private static int RangeStart(int range) => range == 0 ? 0 : range == 1 ? 10 : range * 10 + 1;
        private static int RangeEnd(int range) => range == 0 ? 9 : Mathf.Min(GlyphCatalog.LastWritingNumber, range * 10 + 10);

        private void Open(int index)
        {
            item = index;
            if (category == 3) numberRange = index < 10 ? 0 : Mathf.Max(1, (index - 1) / 10);
            session = new PracticeSession(GlyphCatalog.For(category)[item]);
            showGuide = true;
            ShowBoard();
        }

        private void ShowBoard(bool readPrompt = true)
        {
            NewPage(forWriting: true);
            SetBackdrop(guideInLesson && checkpoint?.EncounterReached == true && currentRoute != null
                ? currentRoute.Vista : "WritingGarden");
            ShowWritingCompanion();
            if (guideInLesson && lessonMode == LessonMode.HangulWriting)
                stage?.WritingProgress(lesson.Items.Count, lesson.Index);
            questionActive = guideInLesson && !session.IsComplete;
            writingForward = null;
            hasNextGlyph = !guideInLesson && item + 1 < GlyphCatalog.For(category).Count;
            if (guideInLesson)
            {
                backAction = PauseLesson;
                WritingButton(page, "홈", .023f, .847f, .130f, .979f, WritingTone.Ivory, ShowHome, 24, WritingIcon.Kind.Home);
                WritingButton(page, "잠깐 쉬기", .138f, .847f, .295f, .979f, WritingTone.Ivory, PauseLesson, 22, WritingIcon.Kind.Pause);
                JourneyBadge(.738f, .855f, .834f, .968f);
                DailySkipButton(writing: true);
                if (lessonMode == LessonMode.Today)
                    Plaque(DailyStepLabel(), 23, .029f, .723f, .276f, .815f);
            }
            else
            {
                backAction = ShowCatalog;
                var list = WritingButton(page, "목록", .059f, .842f, .191f, .98f, WritingTone.Ivory, ShowCatalog, 31, WritingIcon.Kind.List);
                JourneyBadge(.199f, .855f, .281f, .968f);
                if (item > 0)
                    WritingButton(page, "이전", .716f, .842f, .835f, .98f, WritingTone.Ivory, () => Open(item - 1), 29, WritingIcon.Kind.Back);
                writingForward = hasNextGlyph
                    ? WritingButton(page, "다음", .841f, .842f, .979f, .98f, WritingTone.Leaf, () => Open(item + 1), 31, WritingIcon.Kind.Next, true)
                    : list;
            }
            WritingTitle(session.Glyph.Name);
            bool wideGlyph = session.Glyph.Cells.Length > 1;
            float statusLeft = wideGlyph ? .397f : .372f;
            const float statusRight = .651f;
            var statusPlate = Rect(page, "Writing progress plate", statusLeft, .708f, statusRight, .807f);
            PaperPanel(statusPlate);
            status = Label(statusPlate, "", 31, .013f, .104f, .987f, .968f, Color.clear);
            status.color = new Color32(117, 69, 35, 255);
            status.fontStyle = FontStyle.Bold;
            writingFeedback = Plaque("", 22, .663f, .708f, .833f, .807f);
            writingFeedback.transform.parent.gameObject.SetActive(false);

            var board = Rect(page, "Writing board", wideGlyph ? .377f : .354f, .158f, wideGlyph ? .927f : .686f, .686f);
            pad = board.gameObject.AddComponent<StrokePad>();
            pad.Session = session;
            pad.Preview = showGuide;
            pad.AnimateCellChange = !ReduceMotion;
            pad.Feedback = Result;
            pad.OtherCellTouched = () =>
            {
                ChildCueNow(session.Cell == 0 ? "GuideWriteLeft" : "GuideWriteRight");
                pad.EmphasizeStart();
            };

            WritingButton(page, "시범 보기", .148f, .012f, .377f, .143f, WritingTone.Honey, StartDemo, 34, WritingIcon.Kind.Play);
            WritingButton(page, showGuide ? "혼자 쓰기" : "도움 켜기", .397f, .012f, .627f, .143f, WritingTone.Ivory,
                () =>
                {
                    if (session.IsComplete) return;
                    showGuide = !showGuide;
                    if (showGuide && guideInLesson) UseHelp();
                    ShowBoard(false);
                }, 34, WritingIcon.Kind.Pencil);
            WritingButton(page, "처음부터", .648f, .012f, .879f, .143f, WritingTone.Leaf, () =>
            {
                if (guideInLesson && session.IsComplete) return;
                session = new PracticeSession(session.Glyph);
                showGuide = true;
                ShowBoard();
            }, 34, WritingIcon.Kind.Reset);
            activityReplay = WritingButton(page, "다시 듣기", .844f, .713f, .976f, .822f, WritingTone.Honey,
                ReplayWritingInstruction, 25, WritingIcon.Kind.Sound);
            string glyphCue = session.Glyph.IntroCue;
            string writingHint = WritingStepCue;
            SetActivityInstruction(glyphCue, writingHint, autoplay: readPrompt);
            childGuide.ShowStep = pad.EmphasizeStart;
            ChangeChildGuide(writingHint, glyphCue, speakWhenQuiet: !readPrompt);
            if (questionActive) studyClock.ObserveInput();
            RefreshStatus();
        }

        private string WritingStepCue => !showGuide ? "GuideWriteSolo" :
            session.Stroke > 0 ? "GuideWriteNextStroke" : "GuideWriteStart";

        private void ReplayWritingInstruction()
        {
            if (session.IsComplete)
            {
                sound.Prompt(session.Glyph.NameCue ?? session.Glyph.PromptCue);
                return;
            }
            if (guideInLesson && !AcceptingAnswer) return;
            childGuide?.Clock.ObserveInput();
            pad.EmphasizeStart();
            sound.Prompt(session.Glyph.IntroCue, WritingStepCue);
        }

        private void Result(StrokeResult result, bool changedCell)
        {
            if (result == StrokeResult.InProgress)
            {
                RefreshStatus();
                return;
            }
            if (result == StrokeResult.Accepted)
            {
                if (!session.IsComplete)
                {
                    if (!ReduceMotion)
                    {
                        stage?.ReactToProgress();
                        stageCompanion?.Nod();
                        storyEffects?.Burst(new Vector2(.34f, .46f));
                    }
                    if (changedCell)
                    {
                        string cellCue = session.Glyph.CellNameCue(session.Cell - 1);
                        if (cellCue != null) sound.Prompt(cellCue);
                        ChangeChildGuide(IsPlaceValuePractice ? "WritingSecondNumber" : "WritingSecondLetter", speakWhenQuiet: true);
                    }
                    else
                        ChangeChildGuide(showGuide ? "GuideWriteNextStroke" : "GuideWriteSolo", speakWhenQuiet: true);
                }
                if (guideInLesson)
                {
                    if (showGuide) UseHelp(false);
                    if (session.IsComplete)
                    {
                        stage?.SparkleAt(new Vector2(.41f, .52f), !ReduceMotion);
                        CompleteQuestion("다 썼어요! 참 잘했어요!", status, session.Glyph.NameCue);
                        if (session.Glyph.NameCue != null) activityReplay.interactable = true;
                        ShowWrittenName();
                    }
                    else RefreshStatus();
                    return;
                }
                if (session.IsComplete)
                {
                    EndChildGuide();
                    sound.Answer(session.Glyph.NameCue, praise.Next(Activity.Trace));
                    stage?.SparkleAt(new Vector2(.41f, .52f), !ReduceMotion);
                    CelebrateStage();
                    HighlightContinue(writingForward);
                    if (hasNextGlyph)
                    {
                        int next = item + 1;
                        pendingAdvance = StartCoroutine(AdvanceAfterFeedback(page, IsPlaceValuePractice ? 2.6f : 1.45f, () => Open(next)));
                    }
                    else
                    {
                        sound.Then("GuideWritingList");
                        StartChildGuide("GuideWritingList", autoplay: false, menu: true);
                        GuideToward((RectTransform)writingForward.transform);
                    }
                }
                if (session.IsComplete && IsPlaceValuePractice) ShowPlaceValue();
                RefreshStatus();
                return;
            }
            if (guideInLesson) CountRetry();
            else stage?.Encourage();
            bool roundRetry = showGuide && session.Glyph.Name == "ㅇ" && result == StrokeResult.End;
            writingFeedback.text = !showGuide ? "글자 모양을 떠올리고 다시 써 봐!"
                : roundRetry ? "둥글게 돌아 처음 그은 곳 가까이 가 봐!"
                : result == StrokeResult.Start ? "현재 칸의 시작점을 찾아 봐!"
                : result == StrokeResult.Direction ? "화살표 방향으로 그어 봐!"
                : result == StrokeResult.Path ? "이번 획만 다시 따라가 봐!"
                : "끝까지 그은 뒤에 손을 떼어 봐!";
            writingFeedback.transform.parent.gameObject.SetActive(true);
            ChildCueNow(!showGuide ? "GuideWriteSolo" : roundRetry ? "GuideWriteRound" :
                result == StrokeResult.Start ? "WritingStart" :
                result == StrokeResult.Direction ? "WritingDirection" : "WritingRetry");
            pad.EmphasizeStart();
        }

        private bool IsPlaceValuePractice => !guideInLesson && category == 3 && item >= 10;

        private void RefreshStatus()
        {
            writingFeedback.transform.parent.gameObject.SetActive(false);
            if (session.IsComplete)
            {
                status.text = IsPlaceValuePractice
                    ? $"열 묶음 {item / 10}개 · 낱개 {item % 10}개"
                    : "다 썼어요! 참 잘했어요!";
                ShowWrittenName();
                return;
            }
            string cell = $"{session.Cell + 1}/{session.Glyph.Cells.Length} 칸";
            if (IsPlaceValuePractice) cell += session.Cell == 0 ? "  ·  십의 자리" : "  ·  일의 자리";
            status.text = showGuide ? $"{cell}  ·  {session.Stroke + 1}/{session.CurrentCell.Length} 획" : $"{cell}  ·  혼자 쓰기";
        }

        private void ShowWrittenName()
        {
            Glyph glyph = session.Glyph;
            if (glyph.SpokenName == null) return;
            writingFeedback.text = glyph.Name == glyph.SpokenName ? glyph.Name : $"{glyph.Name} · {glyph.SpokenName}";
            writingFeedback.transform.parent.gameObject.SetActive(true);
        }

        private void ShowPlaceValue()
        {
            var fruit = Resources.Load<Texture2D>("Taltalk/Apple");
            var bundle = Resources.Load<Texture2D>("Taltalk/StickerFruit");
            if (fruit == null || bundle == null) return;
            var panel = Rect(page, "Place value", .043f, .218f, .334f, .656f);
            PaperPanel(panel);
            Group("열 묶음", bundle, item / 10, .541f);
            Group("낱개", fruit, item % 10, .06f);

            void Group(string caption, Texture2D art, int count, float bottom)
            {
                Label(panel, $"{caption} {count}개", 25, .047f, bottom + .286f, .953f, bottom + .42f, Color.clear);
                for (int dot = 0; dot < count; dot++)
                {
                    float x = .056f + .179f * (dot % 5);
                    float y = bottom + (dot < 5 ? .14f : .008f);
                    var image = Rect(panel, caption, x, y, x + .163f, y + .137f).gameObject.AddComponent<FittedArtwork>();
                    image.texture = art;
                    image.raycastTarget = false;
                }
            }
        }

        private void StartDemo()
        {
            if (demo != null || session.IsComplete) return;
            if (guideInLesson) UseHelp();
            pad.Cancel();
            writingFeedback.transform.parent.gameObject.SetActive(false);
            sound.Prompt("WritingDemo");
            demo = StartCoroutine(ShowDemo());
        }

        private IEnumerator ShowDemo()
        {
            for (int cell = 0; cell < session.Glyph.Cells.Length; cell++)
            {
                pad.DemoCell = cell;
                for (int stroke = 0; stroke < session.Glyph.Cells[cell].Length; stroke++)
                {
                    pad.DemoStroke = stroke;
                    status.text = $"{cell + 1}/{session.Glyph.Cells.Length} 칸  ·  {stroke + 1}획 시범";
                    const float duration = .92f;
                    for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
                    {
                        pad.Demo = Mathf.Clamp01(elapsed / duration);
                        pad.SetVerticesDirty();
                        yield return null;
                    }
                    pad.Demo = 1;
                    pad.SetVerticesDirty();
                    yield return new WaitForSecondsRealtime(.19f);
                }
            }
            pad.Demo = -1;
            pad.SetVerticesDirty();
            demo = null;
            RefreshStatus();
        }

        private void StopDemo()
        {
            bool wasPlaying = demo != null;
            if (wasPlaying) StopCoroutine(demo);
            demo = null;
            if (pad != null)
            {
                pad.Demo = -1;
                pad.Cancel();
                if (wasPlaying && pad.Session == session) RefreshStatus();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            guideAppPaused = paused;
            sound?.Suspend(paused || !appHasFocus);
            if (paused) SuspendInput();
            else
            {
                lastAnimationTime = 0;
                VisibleStage?.ResumeSurface();
                if (status != null && pad != null && !session.IsComplete) RefreshStatus();
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            if (Application.isBatchMode) return;
            appHasFocus = focused;
            sound?.Suspend(guideAppPaused || !focused);
            if (!focused) SuspendInput();
            else if (!guideAppPaused) VisibleStage?.ResumeSurface();
        }

        private void SuspendInput()
        {
            RelockCaregiver();
            studyClock.Pause();
            childGuide?.Clock.ObserveInput();
            RemoveGuidePointer();
            StopDemo();
            if (page != null)
                foreach (var drag in page.GetComponentsInChildren<WordTileDrag>()) drag.CancelDrag();
            PersistLesson();
        }

        private static RectTransform Rect(Transform parent, string name, float l, float b, float r, float t)
        {
            var node = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)node.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(l, b);
            rect.anchorMax = new Vector2(r, t);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        // Jua has a limited Hangul repertoire. Keep a complete caption in one typeface.
        private void StyleMenuText(Text label)
        {
            if (displayFont != null && label.text.Length > 1)
            {
                foreach (char c in label.text)
                {
                    if (displayFont.HasCharacter(c)) continue;
                    label.fontStyle = FontStyle.Bold;
                    return;
                }
                label.font = displayFont;
                label.fontStyle = FontStyle.Normal;
            }
            else label.fontStyle = FontStyle.Bold;
        }

        private Text Label(Transform parent, string text, int size, float l, float b, float r, float t, Color backing)
        {
            var rect = Rect(parent, text, l, b, r, t);
            var image = rect.gameObject.AddComponent<Image>();
            if (backing == Cream) ApplyWritingFrame(image, WritingTone.Paper);
            else image.color = backing;
            image.raycastTarget = false;
            var label = Rect(rect, "Text", .04f, .06f, .96f, .94f).gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 16;
            label.resizeTextMaxSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            label.color = Ink;
            label.text = text;
            return label;
        }

        private void Button(Transform parent, string text, float l, float b, float r, float t, Color bg,
            UnityEngine.Events.UnityAction click)
        {
            var label = Label(parent, text, 30, l, b, r, t, bg);
            var image = label.transform.parent.GetComponent<Image>();
            ApplyWoodSurface(image, bg);
            image.raycastTarget = true;
            var btn = image.gameObject.AddComponent<Button>();
            btn.targetGraphic = image;
            var colors = btn.colors;
            colors.pressedColor = new Color(.86f, .86f, .86f);
            btn.colors = colors;
            btn.onClick.AddListener(click);
        }
    }
}
