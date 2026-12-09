using System;
using System.Collections.Generic;

namespace Taltalk.Core
{
    public readonly struct InkPoint
    {
        public readonly double X, Y;
        public InkPoint(double x, double y) { X = x; Y = y; }
        public bool IsFinite => !double.IsNaN(X) && !double.IsNaN(Y) && !double.IsInfinity(X) && !double.IsInfinity(Y);
        public static InkPoint Lerp(InkPoint a, InkPoint b, double t) =>
            new InkPoint(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        public static double Distance(InkPoint a, InkPoint b) =>
            Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
    }

    public enum StrokeResult { Accepted, Start, Direction, Path, End }

    public static class StrokeJudge
    {
        private const double StartRadius = .11;
        private const double PathRadius = .075;
        private const double EndRadius = .095;

        // Coordinates are normalized to a square panel with the origin at its top left.
        public static StrokeResult Evaluate(IReadOnlyList<InkPoint> guide, IReadOnlyList<InkPoint> trace)
        {
            if (guide.Count < 2) throw new ArgumentException("A stroke needs at least two guide points.", nameof(guide));
            if (trace.Count == 0 || !trace[0].IsFinite ||
                InkPoint.Distance(guide[0], trace[0]) > StartRadius) return StrokeResult.Start;

            var lengths = new double[guide.Count];
            for (int i = 1; i < guide.Count; i++)
            {
                lengths[i] = lengths[i - 1] + InkPoint.Distance(guide[i - 1], guide[i]);
            }
            double total = lengths[guide.Count - 1];
            if (total == 0) throw new ArgumentException("A stroke must have positive length.", nameof(guide));

            double high = 0;
            double travelled = 0;
            for (int i = 1; i < trace.Count; i++)
            {
                if (!trace[i].IsFinite) return StrokeResult.Path;
                double distance = InkPoint.Distance(trace[i - 1], trace[i]);
                travelled += distance;
                if (travelled > total * 1.8 + .10) return StrokeResult.Path;
                int samples = Math.Max(1, (int)Math.Ceiling(distance / .023));
                for (int j = 1; j <= samples; j++)
                {
                    InkPoint point = InkPoint.Lerp(trace[i - 1], trace[i], (double)j / samples);
                    double arc = NearestArc(guide, lengths, point, high, out double error);
                    if (error > PathRadius) return StrokeResult.Path;
                    if (arc < high - .08 || arc > high + .105) return StrokeResult.Direction;
                    high = Math.Max(high, arc);
                }
            }

            InkPoint end = trace[trace.Count - 1];
            // A short tap near the shared start/end of a closed loop cannot complete it.
            if (high < total * .87 || InkPoint.Distance(end, guide[guide.Count - 1]) > EndRadius)
                return StrokeResult.End;
            return StrokeResult.Accepted;
        }

        private static double NearestArc(IReadOnlyList<InkPoint> guide, double[] lengths,
            InkPoint point, double previous, out double nearest)
        {
            nearest = double.PositiveInfinity;
            double chosenArc = 0;
            for (int i = 1; i < guide.Count; i++)
            {
                InkPoint a = guide[i - 1], b = guide[i];
                double dx = b.X - a.X, dy = b.Y - a.Y;
                double squareLength = dx * dx + dy * dy;
                if (squareLength == 0) continue;
                double t = Math.Max(0, Math.Min(1, ((point.X - a.X) * dx + (point.Y - a.Y) * dy) / squareLength));
                double arc = lengths[i - 1] + (lengths[i] - lengths[i - 1]) * t;
                double dist = InkPoint.Distance(point, InkPoint.Lerp(a, b, t));
                if (dist < nearest - 1e-7 ||
                    (Math.Abs(dist - nearest) <= 1e-7 && Math.Abs(arc - previous) < Math.Abs(chosenArc - previous)))
                {
                    chosenArc = arc;
                    nearest = dist;
                }
            }
            return chosenArc;
        }
    }

    public sealed class PracticeSession
    {
        public Glyph Glyph { get; }
        public int Cell { get; private set; }
        public int Stroke { get; private set; }
        public bool IsComplete => Cell == Glyph.Cells.Length;
        public InkPoint[][] CurrentCell => Glyph.Cells[Cell];

        public PracticeSession(Glyph glyph, int cell = 0, int stroke = 0)
        {
            Glyph = glyph ?? throw new ArgumentNullException(nameof(glyph));
            if (cell >= 0 && cell < glyph.Cells.Length && stroke >= 0 && stroke < glyph.Cells[cell].Length)
            {
                Cell = cell;
                Stroke = stroke;
            }
        }

        public StrokeResult Submit(int cell, IReadOnlyList<InkPoint> input)
        {
            if (IsComplete || cell != Cell) return StrokeResult.Start;
            StrokeResult result = StrokeJudge.Evaluate(CurrentCell[Stroke], input);
            if (result == StrokeResult.Accepted && ++Stroke == CurrentCell.Length)
            {
                Cell++;
                Stroke = 0;
            }
            return result;
        }
    }
}
