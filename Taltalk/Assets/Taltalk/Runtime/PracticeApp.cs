using System.Collections;
using System.Globalization;
using System.Linq;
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
        private Font font;
        private Sprite woodFrame;
        private PracticeSession session;
        private int category, item;
        private bool doubleDigitCatalog;
        private Rect oldSafeArea;
        private Vector2Int resolution;
        private Text status;
        private Button writingForward;
        private bool hasNextGlyph;
        private StrokePad pad;
        private bool showGuide = true;
        private Coroutine demo;

        private void Awake()
        {
            Screen.autorotateToPortrait = Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = Screen.autorotateToLandscapeRight = true;
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.AutoRotation;
            font = Resources.Load<Font>("Taltalk/NotoSansKR");
            var frame = Resources.Load<Texture2D>("Taltalk/ButtonFrame");
            if (frame != null)
                woodFrame = Sprite.Create(frame, new UnityEngine.Rect(0, 0, frame.width, frame.height),
                    new Vector2(.5f, .5f), 260, 0, SpriteMeshType.FullRect, new Vector4(96, 96, 96, 96));
            var camera = new GameObject("Display camera", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(transform, false);
            camera.cullingMask = 0;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Cream;
            camera.depth = -1;
            var canvas = new GameObject("Taltalk canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .55f;
            backdrop = canvas.AddComponent<RawImage>();
            backdrop.raycastTarget = false;
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var events = new GameObject("Touch and mouse", typeof(EventSystem), typeof(StandaloneInputModule));
                events.transform.SetParent(transform);
            }
            safe = Rect(canvas.transform, "Safe area", 0, 0, 1, 1);
            scenery = Rect(safe, "Artwork stage", 0, 0, 1, 1).gameObject.AddComponent<RawImage>();
            scenery.raycastTarget = false;
            UpdateSafeArea();
            SetBackdrop("Garden");
            sound = gameObject.AddComponent<LessonSound>();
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
            TickAndroidAccessibility();
            if (Screen.safeArea != oldSafeArea || resolution.x != Screen.width || resolution.y != Screen.height)
            {
                if (pad != null) pad.Cancel();
                UpdateSafeArea();
            }
        }

        private void OnDestroy()
        {
            StopAndroidAccessibility();
            if (woodFrame != null) Destroy(woodFrame);
        }

        private void UpdateSafeArea()
        {
            oldSafeArea = Screen.safeArea;
            resolution = new Vector2Int(Screen.width, Screen.height);
            var size = new Vector2(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
            const float sceneAspect = 16f / 9f;
            var available = oldSafeArea.width > 0 && oldSafeArea.height > 0 ?
                oldSafeArea : new UnityEngine.Rect(Vector2.zero, size);
            float width = Mathf.Min(available.width, available.height * sceneAspect);
            float height = width / sceneAspect;
            Vector2 half = new Vector2(width, height) * .5f;
            Vector2 min = available.center - half, max = available.center + half;
            safe.anchorMin = new Vector2(min.x / size.x, min.y / size.y);
            safe.anchorMax = new Vector2(max.x / size.x, max.y / size.y);
            AlignPauseToSafeArea();
            FrameBackdrop();
            FrameLaunchPresentation();
        }

        private void NewPage()
        {
            if (pendingLessonAdvance != null)
            {
                StopCoroutine(pendingLessonAdvance);
                pendingLessonAdvance = null;
            }
            ClosePauseOverlay();
            StopDemo();
            sound.Stop();
            backAction = ShowHome;
            caregiverPanel = false;
            ClearAccessibleNames();
            studyClock.Pause();
            questionActive = false;
            activityReplay = null;
            activityCue = activityDetail = null;
            stage = null;
            stageCompanion = null;
            if (page != null)
            {
                page.gameObject.SetActive(false);
                Destroy(page.gameObject);
            }
            pad = null;
            page = Rect(safe, "Practice", 0, 0, 1, 1);
        }

        private void ShowCatalog()
        {
            LeaveLesson();
            NewPage();
            backAction = ExitPracticeCatalog;
            SetBackdrop("Garden");
            sound.Prompt("CatalogGuide");
            WoodButton(practiceReturn.HasValue ? "학습으로" : "홈", .017f, .86f, .15f, .97f, Cream, ExitPracticeCatalog, 23);
            Heading("자유 따라쓰기", .17f, .84f, .88f, .98f);
            var panel = Rect(page, "Catalog", .13f, .13f, .93f, .81f);
            panel.gameObject.AddComponent<Image>().color = Cream;
            for (int i = 0; i < GlyphCatalog.Categories.Length; i++)
            {
                int tab = i;
                float x = .02f + i * .245f;
                Button(panel, GlyphCatalog.Categories[i], x, .82f, x + .23f, .98f,
                    i == category ? Green : Gold, () => { category = tab; ShowCatalog(); });
            }
            var glyphs = GlyphCatalog.For(category);
            int first = 0, end = glyphs.Count;
            bool numeric = category == 3;
            if (numeric)
            {
                Button(panel, "0부터 9까지", .045f, .64f, .47f, .775f, doubleDigitCatalog ? Cream : Green,
                    () => { doubleDigitCatalog = false; ShowCatalog(); });
                Button(panel, "10부터 20까지", .53f, .64f, .955f, .775f, doubleDigitCatalog ? Green : Cream,
                    () => { doubleDigitCatalog = true; ShowCatalog(); });
                first = doubleDigitCatalog ? 10 : 0;
                end = doubleDigitCatalog ? glyphs.Count : 10;
            }
            for (int i = first; i < end; i++)
            {
                int index = i;
                int cell = i - first;
                float x = .024f + cell % 7 * .137f;
                float y = (numeric ? .42f : .61f) - cell / 7 * .23f;
                Button(panel, glyphs[i].Name, x, y, x + .119f, y + .179f, Gold, () => Open(index));
            }
            Label(page, "연습할 글자나 숫자를 골라 봐!", 25, .22f, .01f, .84f, .101f, Cream);
        }

        private string SaveKey => PracticeKey(GlyphCatalog.Version);
        private string PracticeKey(int version) => $"Taltalk.practice.{version}.{category}.{item}";

        private void Open(int index)
        {
            item = index;
            if (category == 3) doubleDigitCatalog = index >= 10;
            Glyph glyph = GlyphCatalog.For(category)[item];
            string previousKey = PracticeKey(1);
            if (PlayerPrefs.HasKey(previousKey))
            {
                if (!PlayerPrefs.HasKey(SaveKey))
                    PlayerPrefs.SetInt(SaveKey, GlyphCatalog.UpgradePracticeProgress(glyph, PlayerPrefs.GetInt(previousKey), 1));
                PlayerPrefs.DeleteKey(previousKey);
                PlayerPrefs.Save();
            }
            int saved = PlayerPrefs.GetInt(SaveKey, 0);
            session = new PracticeSession(glyph, saved / 100, saved % 100);
            showGuide = true;
            ShowBoard();
        }

        private static string WritingCue(string glyph) => "Write" + string.Concat(glyph.Select(letter =>
            ((int)letter).ToString("X4", CultureInfo.InvariantCulture)));

        private void ShowBoard(bool readPrompt = true)
        {
            NewPage();
            SetBackdrop("Garden");
            ShowStoryPortrait(.008f, .11f, .355f, .795f);
            questionActive = guideInLesson && !session.IsComplete;
            writingForward = null;
            hasNextGlyph = !guideInLesson && item + 1 < GlyphCatalog.For(category).Count;
            if (guideInLesson)
                LessonNavigation();
            else
            {
                backAction = ShowCatalog;
                var list = WoodButton("목록", .029f, .855f, .147f, .969f, Cream, ShowCatalog, 27);
                if (item > 0) WoodButton("이전", .745f, .855f, .844f, .969f, Cream, () => Open(item - 1), 25);
                writingForward = hasNextGlyph
                    ? WoodButton("다음", .864f, .855f, .965f, .969f, Green, () => Open(item + 1), 27)
                    : list;
            }
            var title = Label(page, session.Glyph.Name + " 따라 써 봐!", 58, .284f, .836f, .732f, .99f, Color.clear);
            title.fontStyle = FontStyle.Bold;
            title.color = new Color32(255, 221, 139, 255);
            var titleEdge = title.gameObject.AddComponent<Outline>();
            titleEdge.effectColor = Wood;
            titleEdge.effectDistance = new Vector2(3, -3);
            var titleShadow = title.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color32(65, 39, 26, 150);
            titleShadow.effectDistance = new Vector2(2, -5);

            status = Plaque("", 27, .355f, .72f, .685f, .83f);
            status.fontStyle = FontStyle.Bold;
            bool wideGlyph = session.Glyph.Cells.Length > 1;
            var board = Rect(page, "Writing board", wideGlyph ? .291f : .35f, .158f, wideGlyph ? .753f : .69f, .718f);
            pad = board.gameObject.AddComponent<StrokePad>();
            pad.Session = session;
            pad.Preview = showGuide;
            pad.Feedback = Result;
            WoodButton("시범 보기", .161f, .025f, .376f, .145f, Gold, StartDemo, 27);
            WoodButton(showGuide ? "혼자 쓰기" : "도움 켜기", .399f, .025f, .614f, .145f, Cream,
                () =>
                {
                    if (session.IsComplete) return;
                    showGuide = !showGuide;
                    if (showGuide && guideInLesson) UseHelp();
                    ShowBoard(false);
                }, 27);
            WoodButton("처음부터", .637f, .025f, .852f, .145f, Green, () =>
            {
                if (guideInLesson)
                {
                    if (session.IsComplete) return;
                    lesson.ResetCurrentStroke();
                    PersistLesson();
                    session = new PracticeSession(session.Glyph);
                    ShowBoard();
                }
                else
                {
                    PlayerPrefs.DeleteKey(SaveKey);
                    PlayerPrefs.Save();
                    Open(item);
                }
            }, 27);
            activityReplay = ReplayButton(.82f, .722f, .965f, .828f,
                () => { if (!guideInLesson || AcceptingAnswer) ReplayActivityInstruction(); }, 25);
            SetActivityInstruction(WritingCue(session.Glyph.Name), autoplay: readPrompt);
            if (questionActive) studyClock.ObserveInput();
            RefreshStatus();
        }

        private void Result(StrokeResult result)
        {
            if (result == StrokeResult.Accepted)
            {
                if (!session.IsComplete && !ReduceMotion) stageCompanion?.Nod();
                if (guideInLesson)
                {
                    if (showGuide) UseHelp(false);
                    if (session.IsComplete) CompleteQuestion("다 썼어요! 참 잘했어요!", status);
                    else
                    {
                        lesson.SaveStroke(session.Cell, session.Stroke);
                        PersistLesson();
                        RefreshStatus();
                    }
                    return;
                }
                if (session.IsComplete)
                {
                    sound.Answer(true, 0);
                    CelebrateStage();
                    HighlightContinue(writingForward);
                    sound.Then(hasNextGlyph ? "WritingNext" : "WritingDone");
                }
                if (session.IsComplete) PlayerPrefs.DeleteKey(SaveKey);
                else PlayerPrefs.SetInt(SaveKey, session.Cell * 100 + session.Stroke);
                PlayerPrefs.Save();
                if (session.IsComplete && category == 3 && item >= 10) ShowPlaceValue();
                RefreshStatus();
                return;
            }
            if (guideInLesson) CountRetry();
            status.text = result == StrokeResult.Start ? "현재 칸의 시작점을 찾아 봐!"
                : result == StrokeResult.Direction ? "화살표 방향으로 그어 봐!"
                : result == StrokeResult.Path ? "이번 획만 다시 따라가 봐!"
                : "끝까지 그은 뒤에 손을 떼어 봐!";
            sound.Prompt(result == StrokeResult.Start ? "WritingStart" : result == StrokeResult.Direction ? "WritingDirection" : "WritingRetry");
        }

        private void RefreshStatus()
        {
            if (session.IsComplete)
            {
                status.text = !guideInLesson && category == 3 && item >= 10 ?
                    $"열 묶음 {item / 10}개 · 낱개 {item % 10}개" : "다 썼어요! 다른 글자도 골라 봐.";
                return;
            }
            string cell = !guideInLesson && category == 3 && item >= 10
                ? (session.Cell == 0 ? "십의 자리" : "일의 자리")
                : $"{session.Cell + 1}/{session.Glyph.Cells.Length} 칸";
            status.text = $"{cell}  ·  {session.Stroke + 1}/{session.CurrentCell.Length} 획";
        }

        private void ShowPlaceValue()
        {
            var art = Resources.Load<Texture2D>("Taltalk/Apple");
            if (art == null) return;
            var panel = Rect(page, "Place value", .763f, .18f, .967f, .69f);
            var card = panel.gameObject.AddComponent<Image>();
            ApplyWoodSurface(card, Cream);
            card.raycastTarget = false;
            DrawBasket("열 묶음", 10, .54f);
            DrawBasket(item == 20 ? "열 묶음" : "낱개", item == 20 ? 10 : item % 10, .05f);

            void DrawBasket(string caption, int quantity, float bottom)
            {
                var basket = Rect(panel, "Fruit group", .045f, bottom, .955f, bottom + .40f);
                var backing = basket.gameObject.AddComponent<Image>();
                backing.color = Gold;
                backing.raycastTarget = false;
                Label(basket, caption, 23, .03f, .68f, .97f, .98f, Color.clear);
                for (int dot = 0; dot < quantity; dot++)
                {
                    float x = .065f + .175f * (dot % 5);
                    float y = dot < 5 ? .37f : .04f;
                    var fruit = Rect(basket, "Apple", x, y, x + .155f, y + .284f).gameObject.AddComponent<FittedArtwork>();
                    fruit.texture = art;
                    fruit.raycastTarget = false;
                }
            }
        }

        private void StartDemo()
        {
            if (demo != null || session.IsComplete) return;
            if (guideInLesson) UseHelp();
            pad.Cancel();
            sound.Prompt("WritingDemo");
            demo = StartCoroutine(ShowDemo());
        }

        private IEnumerator ShowDemo()
        {
            pad.Demo = 0;
            status.text = "어디에서 시작하는지 살펴봐!";
            float elapsed = 0;
            const float duration = 1.55f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                pad.Demo = Mathf.Clamp01(elapsed / duration);
                pad.SetVerticesDirty();
                yield return null;
            }
            pad.Demo = -1;
            pad.SetVerticesDirty();
            demo = null;
            RefreshStatus();
        }

        private void StopDemo()
        {
            if (demo != null) StopCoroutine(demo);
            demo = null;
            if (pad != null)
            {
                pad.Demo = -1;
                pad.Cancel();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) SuspendInput();
            else if (status != null && pad != null && !session.IsComplete) RefreshStatus();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) SuspendInput();
        }

        private void SuspendInput()
        {
            RelockCaregiver();
            studyClock.Pause();
            StopDemo();
            if (page != null)
                foreach (var drag in page.GetComponentsInChildren<WordTileDrag>()) drag.CancelDrag();
            if (sound != null) sound.Stop();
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

        private Text Label(Transform parent, string text, int size, float l, float b, float r, float t, Color backing)
        {
            var rect = Rect(parent, text, l, b, r, t);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = backing;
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
