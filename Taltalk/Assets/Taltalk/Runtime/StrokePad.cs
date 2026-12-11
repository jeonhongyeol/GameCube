using System.Collections.Generic;
using Taltalk.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Taltalk
{
    public sealed class StrokePad : MaskableGraphic, IPointerDownHandler, IDragHandler, IPointerUpHandler, IInitializePotentialDragHandler
    {
        internal PracticeSession Session;
        internal bool Preview;
        internal float Demo = -1;
        internal int DemoCell, DemoStroke;
        internal System.Action<StrokeResult, bool> Feedback;
        internal System.Action OtherCellTouched;
        private readonly List<InkPoint> trace = new List<InkPoint>();
        private int? pointer;
        private float cellChangedAt = float.NegativeInfinity;
        private float guideVisibleUntil = float.NegativeInfinity;
        internal bool AnimateCellChange;
        internal bool IsDrawing => pointer.HasValue;
        private static readonly Color32 Paper = new Color32(255, 251, 233, 255);
        private static readonly Color32 PaperBase = new Color32(251, 240, 207, 255);
        private static readonly Color32 Grid = new Color32(226, 206, 170, 255);
        private static readonly Color32 GuideEdge = new Color32(116, 155, 142, 255);
        private static readonly Color32 WaitingEdge = new Color32(163, 183, 160, 255);
        private static readonly Color32 GuideFill = new Color32(229, 237, 219, 255);
        private static readonly Color32 ActiveTrack = new Color32(187, 222, 205, 255);
        private static readonly Color32 Dark = new Color32(22, 121, 105, 255);

        private UnityEngine.Rect CellRect(int n)
        {
            int count = Session.Glyph.Cells.Length;
            float side = Mathf.Max(0, Mathf.Min(rectTransform.rect.height - 12, (rectTransform.rect.width - 16 - (count - 1) * 16) / count));
            float width = count*side + (count-1)*16;
            return new UnityEngine.Rect(rectTransform.rect.center.x - width/2 + n*(side+16),
                rectTransform.rect.center.y - side/2, side, side);
        }

        private InkPoint Point(PointerEventData e)
        {
            var cell = CellRect(Session.Cell);
            if (cell.width <= 0 || cell.height <= 0 ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, e.position, e.pressEventCamera, out Vector2 local))
                return new InkPoint(double.NaN, double.NaN);
            return new InkPoint((local.x-cell.xMin)/cell.width, (cell.yMax-local.y)/cell.height);
        }

        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;

        public void OnPointerDown(PointerEventData e)
        {
            if (Session == null || e.button != PointerEventData.InputButton.Left || Session.IsComplete || Demo >= 0) return;
            if (Input.touchCount > 1 || (pointer.HasValue && pointer != e.pointerId))
            {
                Cancel();
                return;
            }
            if (pointer.HasValue) return;
            InkPoint start = Point(e);
            if (!start.IsFinite) return;
            if (start.X < 0 || start.X > 1 || start.Y < 0 || start.Y > 1)
            {
                if (Session.Glyph.Cells.Length > 1) OtherCellTouched?.Invoke();
                return;
            }
            pointer = e.pointerId;
            trace.Add(start);
        }

        public void OnDrag(PointerEventData e)
        {
            if (pointer != e.pointerId) return;
            InkPoint point = Point(e);
            if (!point.IsFinite) { Cancel(); return; }
            if (InkPoint.Distance(trace[trace.Count - 1], point) < .0035) return;
            trace.Add(point);
            SetVerticesDirty();
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (pointer != e.pointerId) return;
            if (Input.touchCount > 1) { Cancel(); return; }
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.fingerId == e.pointerId && touch.phase == TouchPhase.Canceled) { Cancel(); return; }
            }
            InkPoint end = Point(e);
            if (!end.IsFinite) { Cancel(); return; }
            trace.Add(end);
            int cell = Session.Cell;
            StrokeResult result = Session.Submit(cell, trace, independent: !Preview);
            bool changedCell = cell != Session.Cell;
            if (changedCell && !Session.IsComplete) cellChangedAt = Time.unscaledTime;
            Cancel();
            Feedback?.Invoke(result, changedCell);
        }

        internal void Cancel()
        {
            trace.Clear();
            pointer = null;
            SetVerticesDirty();
        }

        internal void EmphasizeStart()
        {
            if (!Preview || Session.IsComplete) return;
            guideVisibleUntil = Time.unscaledTime + 2.7f;
            SetVerticesDirty();
        }

        private void LateUpdate()
        {
            if (!float.IsNegativeInfinity(guideVisibleUntil) && Time.unscaledTime >= guideVisibleUntil)
            {
                guideVisibleUntil = float.NegativeInfinity;
                SetVerticesDirty();
            }
            if (AnimateCellChange && !float.IsNegativeInfinity(cellChangedAt))
            {
                if (Time.unscaledTime - cellChangedAt >= .62f) cellChangedAt = float.NegativeInfinity;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (Session == null) return;
            for (int n = 0; n < Session.Glyph.Cells.Length; n++)
            {
                Rect cell = CellRect(n);
                if (cell.width <= 16) continue;
                float radius = cell.width * .082f;
                bool previewingDemo = Demo >= 0;
                int playingCell = previewingDemo ? DemoCell : Session.Cell;
                bool current = n == playingCell;
                bool complete = n < playingCell;
                float pulse = AnimateCellChange ? Mathf.Clamp01(1 - (Time.unscaledTime - cellChangedAt) / .62f) : 0;
                Color32 trim = current
                    ? (Color32)Color.Lerp(new Color32(222, 185, 121, 255), new Color32(119, 186, 141, 255), pulse)
                    : complete ? new Color32(146, 184, 137, 255) : new Color32(224, 198, 154, 255);
                Box(mesh, new Rect(cell.x - 4, cell.y - 8, cell.width + 8, cell.height + 6), radius + 3, new Color32(116, 89, 66, 20));
                Box(mesh, new Rect(cell.x - 1, cell.y - 5, cell.width + 2, cell.height + 3), radius, new Color32(116, 89, 66, 45));
                Box(mesh, cell, radius, trim, new Color32(218, 187, 139, 255));
                Box(mesh, new Rect(cell.x + 3, cell.y + 3, cell.width - 6, cell.height - 6), radius - 3, Paper, PaperBase);
                Vector2 across = Vector2.right * (cell.width / 2 - 10);
                Vector2 along = Vector2.up * (cell.height / 2 - 10);
                DashedLine(mesh, cell.center - across, cell.center + across, 1.6f, Grid);
                DashedLine(mesh, cell.center - along, cell.center + along, 1.6f, Grid);

                InkPoint[][] strokes = Session.Glyph.Cells[n];
                float corridor = cell.width * (strokes.Length >= 4 ? .081f : strokes.Length == 3 ? .096f : .12f);
                int accepted = complete ? strokes.Length : current ? (previewingDemo ? DemoStroke : Session.Stroke) : 0;
                bool unfinished = current && accepted < strokes.Length;

                if (Preview || previewingDemo)
                {
                    // Show the whole letter from the first touch, with one consistent silhouette at joins.
                    for (int i = accepted; i < strokes.Length; i++)
                        Path(mesh, cell, strokes[i], current ? GuideEdge : WaitingEdge, corridor, 1);
                    for (int i = accepted; i < strokes.Length; i++)
                        Path(mesh, cell, strokes[i], GuideFill, corridor * .78f, 1);
                    if (unfinished)
                    {
                        Path(mesh, cell, strokes[accepted], ActiveTrack, corridor * .58f, 1);
                        Path(mesh, cell, strokes[accepted], GuideEdge, corridor * .10f, 1, true);
                    }
                }

                var freeInk = Session.IndependentInk(n);
                if (previewingDemo || !complete || freeInk.Count == 0)
                    for (int i = 0; i < accepted; i++) Path(mesh, cell, strokes[i], Dark, corridor * .30f, 1);
                if (!previewingDemo && (complete || !Preview))
                    foreach (var mark in freeInk) Path(mesh, cell, mark, Dark, corridor * .30f, 1);

                if (unfinished && (Preview || previewingDemo))
                {
                    InkPoint[] stroke = strokes[accepted];
                    if (Time.unscaledTime < guideVisibleUntil)
                    {
                        Vector2 start = ToLocal(cell, stroke[0]);
                        Disc(mesh, start, cell.width * .059f, new Color32(255, 205, 103, 255));
                        Disc(mesh, start, cell.width * .048f, new Color32(255, 246, 193, 255));
                    }
                    Marker(mesh, cell, stroke, accepted + 1);
                    if (previewingDemo)
                    {
                        var tip = Path(mesh, cell, stroke, Dark, corridor * .25f, Demo);
                        Disc(mesh, tip, cell.width * .027f, new Color32(248, 183, 66, 255));
                    }
                }

                if (current && trace.Count > 1)
                    Path(mesh, cell, trace, Dark, corridor * .30f, 1, stride: Mathf.Max(1, (trace.Count + 383) / 384));
                if (complete && !previewingDemo && Session.Glyph.Cells.Length > 1)
                {
                    float unit = cell.width * .019f;
                    var badge = new Vector2(cell.xMax - unit * 3, cell.yMax - unit * 3);
                    Disc(mesh, badge, unit * 1.65f, new Color32(219, 239, 207, 255));
                    var joint = badge + new Vector2(-.26f, -.48f) * unit;
                    Line(mesh, badge + new Vector2(-.8f, .05f) * unit, joint, unit * .28f, Dark);
                    Line(mesh, joint, badge + new Vector2(.76f, .6f) * unit, unit * .28f, Dark);
                }
            }
        }

        private static Vector2 ToLocal(Rect cell, InkPoint p) =>
            new Vector2(cell.xMin + cell.width * Mathf.Clamp01((float)p.X), cell.yMax - cell.height * Mathf.Clamp01((float)p.Y));

        private static Vector2 Path(VertexHelper mesh, Rect cell, IReadOnlyList<InkPoint> points,
            Color32 color, float width, float progress, bool dashed = false, int stride = 1, bool draw = true)
        {
            Vector2 tip = ToLocal(cell, points[0]);
            float left = float.PositiveInfinity;
            int last = points.Count - 1;
            if (progress < 1)
            {
                float length = 0;
                for (int i = 1; i <= last; i++)
                    length += Vector2.Distance(ToLocal(cell, points[i - 1]), ToLocal(cell, points[i]));
                left = length * progress;
            }
            float phase = 0;
            if (draw && !dashed && left > 0) Disc(mesh, tip, width * .5f, color);
            for (int i = 0; i < last && left > 0; i += stride)
            {
                Vector2 a = ToLocal(cell, points[i]), b = ToLocal(cell, points[Mathf.Min(i + stride, last)]);
                float span = Vector2.Distance(a, b);
                if (span < .001f) continue;
                tip = Vector2.Lerp(a, b, Mathf.Min(1, left / span));
                if (draw && dashed) phase = DashedLine(mesh, a, tip, width, color, phase);
                else if (draw)
                {
                    Line(mesh, a, tip, width, color);
                    Disc(mesh, tip, width * .5f, color);
                }
                left -= span;
            }
            return tip;
        }

        private static void Marker(VertexHelper mesh, Rect cell, InkPoint[] path, int number)
        {
            Vector2 start = ToLocal(cell, path[0]);
            float size = cell.width;
            float length = 0;
            for (int i = 1; i < path.Length; i++) length += (float)InkPoint.Distance(path[i - 1], path[i]);
            float arrowFraction = Mathf.Min(.73f, .155f / length);
            Vector2 tip = Path(mesh, cell, path, Dark, size * .017f, arrowFraction);
            Vector2 basePoint = Path(mesh, cell, path, Dark, size * .017f,
                Mathf.Max(0, arrowFraction - .045f / length), draw: false);
            Vector2 direction = (tip - basePoint).normalized;
            Vector2 side = new Vector2(-direction.y, direction.x) * (size * .023f);
            Triangle(mesh, tip, basePoint + side, basePoint - side, Dark);
            Disc(mesh, start, size * .039f, Dark);
            Disc(mesh, start, size * .031f, Paper);
            StepNumber(mesh, start, size * .025f, number);
        }

        private static readonly int[] Digits = { 63, 6, 91, 79, 102, 109, 125, 7, 127, 111 };
        private static readonly Vector2[] SegmentEnds =
        {
            new Vector2(-.45f, .78f), new Vector2(.45f, .78f),
            new Vector2(.45f, .78f), new Vector2(.45f, 0),
            new Vector2(.45f, 0), new Vector2(.45f, -.78f),
            new Vector2(-.45f, -.78f), new Vector2(.45f, -.78f),
            new Vector2(-.45f, 0), new Vector2(-.45f, -.78f),
            new Vector2(-.45f, .78f), new Vector2(-.45f, 0),
            new Vector2(-.45f, 0), new Vector2(.45f, 0)
        };

        private static void StepNumber(VertexHelper mesh, Vector2 center, float size, int number)
        {
            if (number == 1)
            {
                Line(mesh, center + Vector2.up * size * .79f, center - Vector2.up * size * .79f, size * .22f, Dark);
                Line(mesh, center + new Vector2(-.34f, .46f) * size, center + Vector2.up * size * .79f, size * .19f, Dark);
                return;
            }
            int bits = Digits[Mathf.Clamp(number, 0, 9)];
            for (int segment = 0; segment < 7; segment++)
                if ((bits & (1 << segment)) != 0)
                    Line(mesh, center + SegmentEnds[segment * 2] * size, center + SegmentEnds[segment * 2 + 1] * size, size * .18f, Dark);
        }

        private static float DashedLine(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color32 color, float phase = 0)
        {
            float length = Vector2.Distance(a, b);
            if (length < .001f) return phase;
            const float dash = 6, repeat = 13;
            Vector2 unit = (b - a) / length;
            for (float offset = -phase; offset < length; offset += repeat)
            {
                float start = Mathf.Max(0, offset);
                float end = Mathf.Min(length, offset + dash);
                if (end > start) Line(mesh, a + unit * start, a + unit * end, width, color);
            }
            return (phase + length) % repeat;
        }

        internal static void Box(VertexHelper mesh, Rect box, float radius, Color32 color, Color32? bottom = null)
        {
            int center = mesh.currentVertCount;
            mesh.AddVert(box.center, bottom.HasValue ? Color32.Lerp(bottom.Value, color, .5f) : color, Vector2.zero);
            const int steps = 12;
            const int perimeter = 4 * (steps + 1);
            for (int corner = 0; corner < 4; corner++)
            {
                float x = corner is 0 or 3 ? box.xMax - radius : box.xMin + radius;
                float y = corner is 0 or 1 ? box.yMax - radius : box.yMin + radius;
                for (int point = 0; point <= steps; point++)
                {
                    float angle = (corner + point / (float)steps) * Mathf.PI / 2;
                    var position = new Vector2(x + Mathf.Cos(angle) * radius, y + Mathf.Sin(angle) * radius);
                    Color32 tint = bottom.HasValue ? Color32.Lerp(bottom.Value, color,
                        Mathf.InverseLerp(box.yMin, box.yMax, position.y)) : color;
                    mesh.AddVert(position, tint, Vector2.zero);
                }
            }
            for (int i = 0; i < perimeter; i++)
                mesh.AddTriangle(center, center + 1 + i, center + 1 + (i + 1) % perimeter);
        }

        private static void Disc(VertexHelper mesh, Vector2 center, float radius, Color32 color)
        {
            const int sides = 24;
            int start = mesh.currentVertCount;
            mesh.AddVert(center, color, Vector2.zero);
            for (int i = 0; i < sides; i++)
            {
                float angle = i * 2 * Mathf.PI / sides;
                mesh.AddVert(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, color, Vector2.zero);
            }
            for (int i = 0; i < sides; i++) mesh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % sides);
        }

        private static void Line(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color32 color)
        {
            Vector2 d = b - a;
            if (d.sqrMagnitude < .001f) return;
            Vector2 side = new Vector2(-d.y, d.x).normalized * (width / 2);
            int i = mesh.currentVertCount;
            mesh.AddVert(a - side, color, Vector2.zero);
            mesh.AddVert(a + side, color, Vector2.zero);
            mesh.AddVert(b + side, color, Vector2.zero);
            mesh.AddVert(b - side, color, Vector2.zero);
            mesh.AddTriangle(i, i+1, i+2); mesh.AddTriangle(i,i+2,i+3);
        }

        private static void Triangle(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Color32 color)
        {
            int i = mesh.currentVertCount;
            mesh.AddVert(a, color, Vector2.zero);
            mesh.AddVert(b, color, Vector2.zero);
            mesh.AddVert(c, color, Vector2.zero);
            mesh.AddTriangle(i, i + 1, i + 2);
        }
    }
}
