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

    public enum StrokeResult { Accepted, Start, Direction, Path, End, InProgress }

    public static class StrokeJudge
    {
        private const double StartRadius = .125;
        private const double MatchRadius = .10;
        private const double DriftRadius = .14;
        private const double LoopGap = .16;
        private const double RequiredMatch = .75;
        private const double GuideSpacing = .018;
        private const double TraceSpacing = .023;

        // Coordinates are normalized to a square panel with the origin at its top left.
        public static StrokeResult Evaluate(IReadOnlyList<InkPoint> guide, IReadOnlyList<InkPoint> trace)
        {
            if (guide.Count < 2) throw new ArgumentException("A stroke needs at least two guide points.", nameof(guide));
            if (trace.Count == 0 || !trace[0].IsFinite ||
                InkPoint.Distance(guide[0], trace[0]) > StartRadius) return StrokeResult.Start;

            InkPoint[] samples = SampleGuide(guide, out double total);
            int last = samples.Length - 1;
            double guideStep = total / last;
            var reachable = new bool[samples.Length];
            var next = new bool[samples.Length];
            reachable[0] = true;
            int furthest = 0;
            double travelled = 0;
            double matched = 0;

            for (int i = 1; i < trace.Count; i++)
            {
                if (!trace[i].IsFinite) return StrokeResult.Path;
                double distance = InkPoint.Distance(trace[i - 1], trace[i]);
                if (distance <= 1e-7) continue;
                travelled += distance;
                if (travelled > total * 1.8 + .10) return StrokeResult.Path;
                int parts = (int)Math.Ceiling(distance / TraceSpacing);
                double partLength = distance / parts;
                int maxAdvance = Math.Max(1, (int)Math.Ceiling((partLength * 2 + GuideSpacing) / guideStep));

                for (int part = 1; part <= parts; part++)
                {
                    InkPoint point = InkPoint.Lerp(trace[i - 1], trace[i], (double)part / parts);
                    int possible = 0;
                    furthest = -1;
                    bool close = false;
                    // Retain every nearby, forward continuation. At an intersection,
                    // reaching the same point later in the stroke carries different progress.
                    for (int j = 0; j < samples.Length; j++)
                    {
                        if (reachable[j]) possible++;
                        if (j > maxAdvance && reachable[j - maxAdvance - 1]) possible--;
                        double error = possible > 0 ? SquaredDistance(samples[j], point) : double.PositiveInfinity;
                        next[j] = error <= DriftRadius * DriftRadius;
                        if (next[j])
                        {
                            furthest = j;
                            close |= error <= MatchRadius * MatchRadius;
                        }
                    }
                    if (furthest < 0)
                        return Array.Exists(samples, sample => SquaredDistance(sample, point) <= DriftRadius * DriftRadius)
                            ? StrokeResult.Direction : StrokeResult.Path;
                    if (close) matched += partLength;
                    (reachable, next) = (next, reachable);
                }
            }

            InkPoint end = trace[trace.Count - 1];
            InkPoint target = guide[guide.Count - 1];
            double endpoints = InkPoint.Distance(guide[0], target);
            bool loop = endpoints < .035;
            // Match the travelled part as well as its forward progress. Long detours cannot
            // substitute for a missing stroke, and a circular stroke must nearly close.
            if (matched + 1e-7 < travelled * RequiredMatch) return StrokeResult.Path;
            if ((furthest + 1) * guideStep < total * RequiredMatch || travelled + 1e-7 < total * RequiredMatch ||
                (loop ? InkPoint.Distance(end, target) > LoopGap : InkPoint.Distance(end, guide[0]) < Math.Min(.055, endpoints * .4)))
                return StrokeResult.End;
            return StrokeResult.Accepted;
        }

        private static double SquaredDistance(InkPoint a, InkPoint b)
        {
            double x = a.X - b.X, y = a.Y - b.Y;
            return x * x + y * y;
        }

        private static InkPoint[] SampleGuide(IReadOnlyList<InkPoint> guide, out double total)
        {
            var lengths = new double[guide.Count];
            for (int i = 1; i < guide.Count; i++)
                lengths[i] = lengths[i - 1] + InkPoint.Distance(guide[i - 1], guide[i]);
            total = lengths[lengths.Length - 1];
            if (!(total > 0) || double.IsInfinity(total))
                throw new ArgumentException("A stroke must have a finite positive length.", nameof(guide));

            int segments = (int)Math.Ceiling(total / GuideSpacing);
            var samples = new InkPoint[segments + 1];
            samples[0] = guide[0];
            samples[segments] = guide[guide.Count - 1];
            int edge = 1;
            for (int i = 1; i < segments; i++)
            {
                double arc = total * i / segments;
                while (lengths[edge] < arc) edge++;
                double span = lengths[edge] - lengths[edge - 1];
                samples[i] = InkPoint.Lerp(guide[edge - 1], guide[edge], (arc - lengths[edge - 1]) / span);
            }
            return samples;
        }
    }

    public sealed class PracticeSession
    {
        public Glyph Glyph { get; }
        public int Cell { get; private set; }
        public int Stroke { get; private set; }
        public bool IsComplete => Cell == Glyph.Cells.Length;
        public InkPoint[][] CurrentCell => Glyph.Cells[Cell];
        private readonly List<InkPoint[]>[] independentInk;

        public PracticeSession(Glyph glyph)
        {
            Glyph = glyph ?? throw new ArgumentNullException(nameof(glyph));
            independentInk = new List<InkPoint[]>[glyph.Cells.Length];
        }

        public IReadOnlyList<InkPoint[]> IndependentInk(int cell) => independentInk[cell] ?? (IReadOnlyList<InkPoint[]>)Array.Empty<InkPoint[]>();

        public StrokeResult Submit(int cell, IReadOnlyList<InkPoint> input, bool independent = false)
        {
            if (IsComplete || cell != Cell) return StrokeResult.Start;
            if (independent) return SubmitShape(input);
            StrokeResult result = Glyph.Name == "ㅇ" ? WritingShapeJudge.EvaluateCircle(CurrentCell[Stroke], input)
                : StrokeJudge.Evaluate(CurrentCell[Stroke], input);
            if (result == StrokeResult.Accepted && ++Stroke == CurrentCell.Length)
            {
                independentInk[Cell] = null;
                Cell++;
                Stroke = 0;
            }
            return result;
        }

        private StrokeResult SubmitShape(IReadOnlyList<InkPoint> input)
        {
            var paths = independentInk[Cell] ??= new List<InkPoint[]>();
            StrokeResult result = WritingShapeJudge.Add(CurrentCell, Stroke, paths, input);
            if (result == StrokeResult.Accepted)
            {
                for (int i = 0; i < Stroke; i++) paths.Insert(i, CurrentCell[i]);
                Cell++;
                Stroke = 0;
            }
            return result;
        }
    }
}
