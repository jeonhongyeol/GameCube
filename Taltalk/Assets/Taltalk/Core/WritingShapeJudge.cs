using System;
using System.Collections.Generic;

namespace Taltalk.Core
{
    internal static class WritingShapeJudge
    {
        private const double FreeRadius = .09;

        internal static StrokeResult Add(InkPoint[][] guides, int guidedStrokes, List<InkPoint[]> ink,
            IReadOnlyList<InkPoint> trace)
        {
            var samples = Sample(trace, out double length);
            if (samples.Length < 2 || length < .035) return StrokeResult.End;
            var guideSamples = new InkPoint[guides.Length][];
            for (int i = 0; i < guides.Length; i++) guideSamples[i] = Sample(guides[i], out _);
            if (Coverage(samples, guideSamples, .115) < .76) return StrokeResult.Path;

            var existing = new List<InkPoint[]>(ink.Count + guidedStrokes + 1);
            for (int i = 0; i < guidedStrokes; i++) existing.Add(guideSamples[i]);
            existing.AddRange(ink);
            int before = 0;
            foreach (var guide in guideSamples) before += CoveredPoints(guide, existing, FreeRadius);
            existing.Add(samples);
            int covered = 0, total = 0;
            bool eachStrokePresent = true;
            foreach (var guide in guideSamples)
            {
                int count = CoveredPoints(guide, existing, FreeRadius);
                covered += count;
                total += guide.Length;
                eachStrokePresent &= count >= guide.Length * .74;
            }

            // Keep only marks that contribute to the shape. Repeated taps or tracing
            // the same edge cannot fill in an omitted part of the letter.
            if (covered > before) ink.Add(samples);
            return eachStrokePresent && covered >= total * .82 ? StrokeResult.Accepted : StrokeResult.InProgress;
        }

        internal static StrokeResult EvaluateCircle(InkPoint[] guide, IReadOnlyList<InkPoint> trace)
        {
            var expected = Sample(guide, out double targetLength);
            var samples = Sample(trace, out double length);
            if (length < targetLength * .68 || samples.Length < 2) return StrokeResult.End;
            if (length > targetLength * 1.55) return StrokeResult.Path;
            if (InkPoint.Distance(samples[0], samples[samples.Length - 1]) > .26) return StrokeResult.End;

            double sweep = 0;
            for (int i = 1; i < samples.Length; i++)
            {
                var a = samples[i - 1]; var b = samples[i];
                double ax = a.X - .5, ay = a.Y - .5, bx = b.X - .5, by = b.Y - .5;
                sweep += Math.Atan2(ax * by - ay * bx, ax * bx + ay * by);
            }
            if (sweep > 0) return StrokeResult.Direction;
            if (sweep > -4.6) return StrokeResult.End;
            if (Coverage(samples, new[] { expected }, .135) < .80 ||
                Coverage(expected, new[] { samples }, .135) < .78) return StrokeResult.Path;
            return StrokeResult.Accepted;
        }

        private static InkPoint[] Sample(IReadOnlyList<InkPoint> path, out double length)
        {
            length = 0;
            if (path.Count == 0) return Array.Empty<InkPoint>();
            var distance = new double[path.Count];
            for (int i = 0; i < path.Count; i++)
            {
                var point = path[i];
                if (!point.IsFinite || point.X < -.07 || point.X > 1.07 || point.Y < -.07 || point.Y > 1.07)
                    return Array.Empty<InkPoint>();
                if (i > 0) length += InkPoint.Distance(path[i - 1], point);
                distance[i] = length;
            }
            if (length <= 0 || length > 9) return Array.Empty<InkPoint>();
            int segments = (int)Math.Ceiling(length / .024);
            var samples = new InkPoint[segments + 1];
            samples[0] = path[0];
            samples[segments] = path[path.Count - 1];
            int edge = 1;
            for (int i = 1; i < segments; i++)
            {
                double step = length * i / segments;
                while (distance[edge] < step) edge++;
                samples[i] = InkPoint.Lerp(path[edge - 1], path[edge], (step - distance[edge - 1]) / (distance[edge] - distance[edge - 1]));
            }
            return samples;
        }

        private static double Coverage(InkPoint[] points, IReadOnlyList<InkPoint[]> paths, double radius)
            => (double)CoveredPoints(points, paths, radius) / points.Length;

        private static int CoveredPoints(InkPoint[] points, IReadOnlyList<InkPoint[]> paths, double radius)
        {
            double limit = radius * radius;
            int count = 0;
            foreach (var point in points)
            {
                bool covered = false;
                foreach (var path in paths)
                {
                    foreach (var sample in path)
                    {
                        double x = point.X - sample.X, y = point.Y - sample.Y;
                        if (x * x + y * y > limit) continue;
                        covered = true;
                        break;
                    }
                    if (covered) break;
                }
                if (covered) count++;
            }
            return count;
        }
    }
}
