using System.Collections;
using System.Collections.Generic;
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
        private Rect oldSafeArea;
        private Vector2Int resolution;
        private Text status;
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
                    new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(18, 19, 18, 18));
            var camera = new GameObject("Display camera", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(transform, false);
            camera.cullingMask = 0;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Cream;
            camera.depth = -1;
            var canvas = new GameObject("Taltalk", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .55f;
            backdrop = canvas.AddComponent<RawImage>();
            SetBackdrop("Garden");
            backdrop.raycastTarget = false;
            if (FindObjectOfType<EventSystem>() == null)
            {
                var events = new GameObject("Touch and mouse", typeof(EventSystem), typeof(StandaloneInputModule));
                events.transform.SetParent(transform);
            }
            safe = Rect(canvas.transform, "Safe area", 0, 0, 1, 1);
            UpdateSafeArea();
            sound = gameObject.AddComponent<LessonSound>();
            ShowHome();
            ShowLaunchPresentation(canvas.transform);
        }

        private void Update()
        {
            TickLesson();
            if (Screen.safeArea != oldSafeArea || resolution.x != Screen.width || resolution.y != Screen.height)
            {
                if (pad != null) pad.Cancel();
                UpdateSafeArea();
            }
        }

        private void OnDestroy()
        {
            if (woodFrame != null) Destroy(woodFrame);
        }

        private void UpdateSafeArea()
        {
            oldSafeArea = Screen.safeArea;
            resolution = new Vector2Int(Screen.width, Screen.height);
            var size = new Vector2(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
            safe.anchorMin = new Vector2(oldSafeArea.xMin / size.x, oldSafeArea.yMin / size.y);
            safe.anchorMax = new Vector2(oldSafeArea.xMax / size.x, oldSafeArea.yMax / size.y);
            FrameBackdrop();
            FrameLaunchPresentation();
        }

        private void NewPage()
        {
            StopDemo();
            sound.Stop();
            questionActive = false;
            stage = null;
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
            SetBackdrop("Garden");
            Button(page, "홈", .015f, .86f, .113f, .97f, Cream, ShowHome);
            Label(page, "자유 따라쓰기", 46, .12f, .82f, .88f, .98f, Gold);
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
            for (int i = 0; i < glyphs.Count; i++)
            {
                int cell = i;
                float x = .024f + i % 7 * .137f;
                float y = .61f - i / 7 * .23f;
                Button(panel, glyphs[i].Name, x, y, x + .119f, y + .179f, Gold, () => Open(cell));
            }
            Label(page, "연습할 글자나 숫자를 골라 봐!", 25, .22f, .01f, .84f, .101f, Cream);
        }

        private string SaveKey => $"Taltalk.practice.{GlyphCatalog.Version}.{category}.{item}";

        private void Open(int index)
        {
            item = index;
            int saved = PlayerPrefs.GetInt(SaveKey, 0);
            session = new PracticeSession(GlyphCatalog.For(category)[item], saved / 100, saved % 100);
            showGuide = true;
            ShowBoard();
        }

        private void ShowBoard()
        {
            NewPage();
            SetBackdrop("Garden");
            questionActive = guideInLesson && !session.IsComplete;
            Label(page, session.Glyph.Name + " 따라 써 봐!", 39, .20f, .86f, .84f, .987f, Gold);
            Button(page, guideInLesson ? "홈" : "목록", .025f, .86f, .16f, .977f, Cream,
                () => { if (guideInLesson) ShowHome(); else ShowCatalog(); });
            status = Label(page, "", 26, .17f, .70f, .89f, .84f, Cream);
            var board = Rect(page, "Writing board", .10f, .16f, .90f, .68f);
            pad = board.gameObject.AddComponent<StrokePad>();
            pad.Session = session;
            pad.Preview = showGuide;
            pad.Feedback = Result;
            Button(page, "시범 보기", .12f, .02f, .35f, .13f, Gold, StartDemo);
            Button(page, showGuide ? "혼자 쓰기" : "도움 켜기", .385f, .02f, .615f, .13f, Cream,
                () =>
                {
                    if (session.IsComplete) return;
                    showGuide = !showGuide;
                    ShowBoard();
                });
            Button(page, "처음부터", .65f, .02f, .88f, .13f, Green, () =>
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
            });
            Button(page, "다시 듣기", .85f, .72f, .975f, .84f, Cream, () => sound.Prompt("Write"));
            RefreshStatus();
        }

        private void Result(StrokeResult result)
        {
            if (result == StrokeResult.Accepted)
            {
                if (guideInLesson)
                {
                    if (session.IsComplete) CompleteQuestion("다 썼어요! 참 잘했어요!", status);
                    else
                    {
                        lesson.SaveStroke(session.Cell, session.Stroke);
                        PersistLesson();
                        RefreshStatus();
                    }
                    return;
                }
                if (session.IsComplete) sound.Answer(true, 0);
                if (session.IsComplete) PlayerPrefs.DeleteKey(SaveKey);
                else PlayerPrefs.SetInt(SaveKey, session.Cell * 100 + session.Stroke);
                PlayerPrefs.Save();
                RefreshStatus();
                return;
            }
            status.text = result == StrokeResult.Start ? "현재 칸의 시작점을 찾아 봐!"
                : result == StrokeResult.Direction ? "화살표 방향으로 그어 봐!"
                : result == StrokeResult.Path ? "이번 획만 다시 따라가 봐!"
                : "끝까지 그은 뒤에 손을 떼어 봐!";
        }

        private void RefreshStatus() => status.text = session.IsComplete
            ? "다 썼어요! 다른 글자도 골라 봐."
            : $"{session.Cell+1}/{session.Glyph.Cells.Length} 칸     {session.Stroke+1}/{session.CurrentCell.Length} 획";

        private void StartDemo()
        {
            if (demo != null || session.IsComplete) return;
            pad.Cancel();
            demo = StartCoroutine(ShowDemo());
        }

        private IEnumerator ShowDemo()
        {
            pad.Demo = 0;
            status.text = "어디에서 시작하는지 살펴봐!";
            float elapsed = 0;
            while (elapsed < 1f)
            {
                elapsed += Time.unscaledDeltaTime;
                pad.Demo = Mathf.Clamp01(elapsed);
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
            if (paused)
            {
                StopDemo();
                if (sound != null) sound.Stop();
                PersistLesson();
            }
            else if (status != null && pad != null && !session.IsComplete) RefreshStatus();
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
            image.raycastTarget = true;
            var btn = image.gameObject.AddComponent<Button>();
            btn.targetGraphic = image;
            var colors = btn.colors;
            colors.pressedColor = new Color(.86f, .86f, .86f);
            btn.colors = colors;
            btn.onClick.AddListener(click);
        }
    }

    public sealed class StrokePad : MaskableGraphic, IPointerDownHandler, IDragHandler, IPointerUpHandler, IInitializePotentialDragHandler
    {
        internal PracticeSession Session;
        internal bool Preview;
        internal float Demo = -1;
        internal System.Action<StrokeResult> Feedback;
        private readonly List<InkPoint> trace = new List<InkPoint>();
        private int? pointer;
        private static readonly Color32 Light = new Color32(182, 213, 195, 255);
        private static readonly Color32 Dark = new Color32(22, 121, 105, 255);

        private UnityEngine.Rect CellRect(int n)
        {
            int count = Session.Glyph.Cells.Length;
            float side = Mathf.Min(rectTransform.rect.height - 8, (rectTransform.rect.width - 16 - (count-1)*16)/count);
            float width = count*side + (count-1)*16;
            return new UnityEngine.Rect(rectTransform.rect.center.x - width/2 + n*(side+16),
                rectTransform.rect.center.y - side/2, side, side);
        }

        private InkPoint Point(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, e.position, e.pressEventCamera, out Vector2 local);
            var cell = CellRect(Session.Cell);
            return new InkPoint((local.x-cell.xMin)/cell.width, (cell.yMax-local.y)/cell.height);
        }

        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;

        public void OnPointerDown(PointerEventData e)
        {
            if (pointer.HasValue || Session.IsComplete || Demo >= 0 || e.button != PointerEventData.InputButton.Left) return;
            pointer = e.pointerId;
            trace.Add(Point(e));
        }

        public void OnDrag(PointerEventData e)
        {
            if (pointer != e.pointerId) return;
            trace.Add(Point(e));
            SetVerticesDirty();
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (pointer != e.pointerId) return;
            trace.Add(Point(e));
            StrokeResult result = Session.Submit(Session.Cell, trace);
            Cancel();
            Feedback?.Invoke(result);
        }

        internal void Cancel()
        {
            trace.Clear();
            pointer = null;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (Session == null) return;
            for (int n = 0; n < Session.Glyph.Cells.Length; n++)
            {
                var cell = CellRect(n);
                Quad(mesh, new Vector2(cell.xMin, cell.yMin), new Vector2(cell.xMin, cell.yMax),
                    new Vector2(cell.xMax, cell.yMax), new Vector2(cell.xMax, cell.yMin),
                    new Color32(255, 248, 226, 255));
                Line(mesh, cell.center - Vector2.right*cell.width/2, cell.center + Vector2.right*cell.width/2, 1, Light);
                Line(mesh, cell.center - Vector2.up*cell.height/2, cell.center + Vector2.up*cell.height/2, 1, Light);
                InkPoint[][] strokes = Session.Glyph.Cells[n];
                for (int i = 0; i < strokes.Length; i++)
                {
                    bool accepted = n < Session.Cell || (n == Session.Cell && i < Session.Stroke);
                    bool active = n == Session.Cell && i == Session.Stroke;
                    if (accepted || (Preview && active)) Path(mesh, cell, strokes[i], accepted ? Dark : Light, 1);
                    if (active && Preview)
                    {
                        Vector2 start = ToLocal(cell, strokes[i][0]);
                        Vector2 end = ToLocal(cell, strokes[i][1]);
                        Vector2 tip = Vector2.Lerp(start, end, .76f);
                        Vector2 dir = (end - start).normalized;
                        Vector2 side = new Vector2(-dir.y, dir.x) * 6;
                        Line(mesh, start, tip, 4, Dark);
                        Line(mesh, tip, tip-dir*13+side, 4, Dark);
                        Line(mesh, tip, tip-dir*13-side, 4, Dark);
                    }
                    if (active && Demo>=0) Path(mesh,cell,strokes[i],Dark,Demo);
                }
                if (n == Session.Cell && trace.Count > 1) Path(mesh, cell, trace, Dark, 1);
            }
        }

        private static Vector2 ToLocal(UnityEngine.Rect cell, InkPoint p) =>
            new Vector2(cell.xMin + cell.width*Mathf.Clamp01((float)p.X), cell.yMax - cell.height*Mathf.Clamp01((float)p.Y));

        private static void Path(VertexHelper mesh, UnityEngine.Rect cell, IReadOnlyList<InkPoint> pts, Color32 color, float progress)
        {
            float length = 0;
            for (int i = 1; i < pts.Count; i++) length += (float)InkPoint.Distance(pts[i - 1], pts[i]);
            float left = length*progress;
            for (int i = 1; i < pts.Count && left>0; i++)
            {
                float span = (float)InkPoint.Distance(pts[i - 1], pts[i]);
                if (span <= 0) continue;
                Vector2 a = ToLocal(cell, pts[i-1]), b = ToLocal(cell, pts[i]);
                Line(mesh, a, Vector2.Lerp(a,b,left/span), 8, color);
                left -= span;
            }
        }

        private static void Line(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color32 color)
        {
            var d = b-a;
            if (d.sqrMagnitude < .001f) return;
            Vector2 side = new Vector2(-d.y,d.x).normalized * width/2;
            Quad(mesh, a-side, a+side, b+side, b-side, color);
        }

        private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 color)
        {
            int i = mesh.currentVertCount;
            mesh.AddVert(a,color,Vector2.zero); mesh.AddVert(b,color,Vector2.zero);
            mesh.AddVert(c,color,Vector2.zero); mesh.AddVert(d,color,Vector2.zero);
            mesh.AddTriangle(i,i+1,i+2); mesh.AddTriangle(i,i+2,i+3);
        }
    }
}
