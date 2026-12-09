using System;
using System.Collections.Generic;
using System.Linq;

namespace Taltalk.Core
{
    public enum LessonMode { Today, Hangul, Counting, Operations, Comparing, BigCounting, HangulSounds, HangulWords, HangulWriting, Review }
    public enum Activity { Listen, Word, Trace, Count, Add, Remove, More, Fewer, Larger, Smaller }

    public sealed class LessonItem
    {
        public Activity Activity { get; }
        public string Cue { get; }
        public string Prefix { get; }
        public string[] Options { get; }
        public int Answer { get; }
        public int Left { get; }
        public int Right { get; }
        public FruitQuestion Fruit { get; }
        public Glyph Glyph { get; }

        private LessonItem(Activity activity, string cue = "", string prefix = "", string[] options = null,
            int answer = 0, int left = 0, int right = 0, FruitQuestion fruit = null, Glyph glyph = null)
        {
            Activity = activity;
            Cue = cue;
            Prefix = prefix;
            Options = options ?? Array.Empty<string>();
            Answer = answer;
            Left = left;
            Right = right;
            Fruit = fruit;
            Glyph = glyph;
        }

        internal static LessonItem Listen(string cue, int answer, params string[] options) =>
            new LessonItem(Activity.Listen, cue, options: options, answer: answer);

        internal static LessonItem Word(string cue, string prefix, int answer, params string[] options) =>
            new LessonItem(Activity.Word, cue, prefix, options, answer);

        internal static LessonItem Trace(int tab, int glyph) =>
            new LessonItem(Activity.Trace, glyph: GlyphCatalog.For(tab)[glyph]);

        internal static LessonItem Count(FruitQuestion question) =>
            new LessonItem(Activity.Count, fruit: question);

        internal static LessonItem Transfer(bool remove, int left, int right, int answer, params string[] options) =>
            new LessonItem(remove ? Activity.Remove : Activity.Add, options: options, answer: answer, left: left, right: right);

        internal static LessonItem Compare(Activity type, int left, int right)
        {
            bool greater = type == Activity.More || type == Activity.Larger;
            return new LessonItem(type, answer: (greater ? left > right : left < right) ? 0 : 1,
                left: left, right: right);
        }
    }

    public static class LessonPlan
    {
        public static IReadOnlyList<LessonMode> HangulWorlds { get; } =
            Array.AsReadOnly(new[] { LessonMode.HangulSounds, LessonMode.HangulWords, LessonMode.HangulWriting });

        private static readonly LessonItem[] Listening =
        {
            LessonItem.Listen("Ga", 0, "가", "나", "다"),
            LessonItem.Listen("Na", 1, "가", "나", "다"),
            LessonItem.Listen("Da", 2, "가", "나", "다"),
            LessonItem.Listen("Ma", 2, "나", "바", "마"),
            LessonItem.Listen("Ba", 0, "바", "마", "다")
        };

        private static readonly LessonItem[] Words =
        {
            LessonItem.Word("Butterfly", "나", 0, "비", "다", "소"),
            LessonItem.Word("Apple", "사", 1, "기", "과", "나"),
            LessonItem.Word("Train", "기", 2, "비", "리", "차")
        };

        private static readonly LessonItem[] Writing =
        {
            LessonItem.Trace(0, 0), LessonItem.Trace(1, 0), LessonItem.Trace(2, 0),
            LessonItem.Trace(2, 1), LessonItem.Trace(2, 5)
        };

        private static readonly LessonItem[] Counting = FruitQuestion.Starter
            .Select(LessonItem.Count)
            .Append(LessonItem.Count(new FruitQuestion(FruitKind.Apple, 0, 0, 1, 2)))
            .ToArray();

        private static readonly LessonItem[] LargeCounting = Enumerable.Range(6, 15).Select(n =>
        {
            int lower = n - 1;
            int upper = n == 20 ? n - 2 : n + 1;
            var choices = n % 3 == 0 ? new[] { n, upper, lower } :
                n % 3 == 1 ? new[] { lower, n, upper } : new[] { upper, lower, n };
            return LessonItem.Count(new FruitQuestion((FruitKind)((n - 6) % 3), n, choices));
        }).ToArray();

        private static readonly LessonItem[] Operations =
        {
            LessonItem.Transfer(false, 2, 3, 1, "4", "5", "3"),
            LessonItem.Transfer(false, 3, 1, 2, "2", "3", "4"),
            LessonItem.Transfer(false, 1, 2, 0, "3", "4", "5"),
            LessonItem.Transfer(true, 5, 2, 1, "2", "3", "4"),
            LessonItem.Transfer(true, 4, 4, 0, "0", "1", "4"),
            LessonItem.Transfer(true, 5, 1, 2, "3", "2", "4")
        };

        private static readonly LessonItem[] Comparing =
        {
            LessonItem.Compare(Activity.More, 3, 5),
            LessonItem.Compare(Activity.Fewer, 2, 4),
            LessonItem.Compare(Activity.More, 4, 1),
            LessonItem.Compare(Activity.Fewer, 5, 2),
            LessonItem.Compare(Activity.Larger, 5, 4),
            LessonItem.Compare(Activity.Smaller, 4, 2)
        };

        public static IReadOnlyList<LessonItem> Build(LessonMode mode, int minutes = 15, int skill = 0,
            ReviewSkill focus = ReviewSkill.Sounds)
        {
            switch (mode)
            {
                case LessonMode.Hangul: return Listening.Concat(Words).Concat(Writing.Take(3)).ToArray();
                case LessonMode.HangulSounds: return Listening;
                case LessonMode.HangulWords: return Words;
                case LessonMode.HangulWriting: return Writing.Take(3).ToArray();
                case LessonMode.Counting: return Counting;
                case LessonMode.BigCounting: return LargeCounting;
                case LessonMode.Operations: return Operations;
                case LessonMode.Comparing: return Comparing;
                case LessonMode.Review: return BuildReview(focus, skill);
                case LessonMode.Today:
                    int length = minutes == 10 ? 2 : minutes == 20 ? 5 : 3;
                    LessonItem[] math = skill >= 2 ? Comparing : skill == 1 ? Operations : Counting;
                    return Listening.Take(length)
                        .Concat(length > 2 ? Words.Take(length - 2) : Enumerable.Empty<LessonItem>())
                        .Concat(math.Take(length)).Concat(Writing.Take(length)).ToArray();
                default: throw new ArgumentOutOfRangeException(nameof(mode));
            }
        }

        private static IReadOnlyList<LessonItem> BuildReview(ReviewSkill focus, int mathSkill)
        {
            if (!ReviewHistory.Available(focus, mathSkill)) focus = ReviewSkill.Counting;
            switch (focus)
            {
                case ReviewSkill.Words: return Words;
                case ReviewSkill.Counting: return Counting.Take(3).ToArray();
                case ReviewSkill.Operations: return new[] { Operations[0], Operations[3], Operations[4] };
                case ReviewSkill.Comparing: return new[] { Comparing[0], Comparing[1], Comparing[4] };
                case ReviewSkill.Writing: return Writing.Take(3).ToArray();
                default: return Listening.Take(3).ToArray();
            }
        }

        public static int LegacyHangulOffset(LessonMode mode)
        {
            switch (mode)
            {
                case LessonMode.HangulSounds: return 0;
                case LessonMode.HangulWords: return Listening.Length;
                case LessonMode.HangulWriting: return Listening.Length + Words.Length;
                default: return -1;
            }
        }

        public static bool CanContinueDaily(string savedDay, string today, int index, int minutes, int skill, bool hasActivity)
        {
            if (string.IsNullOrEmpty(savedDay)) return false;
            int count = Build(LessonMode.Today, minutes, skill).Count;
            if (index < 0 || index > count) return false;
            return savedDay == today || (index < count && (index > 0 || hasActivity));
        }
    }

    public sealed class LessonProgress
    {
        public int Index { get; private set; }
        public int Cell { get; private set; }
        public int Stroke { get; private set; }
        public IReadOnlyList<LessonItem> Items { get; }
        public bool Finished => Index == Items.Count;
        public LessonItem Current => Items[Index];

        public LessonProgress(IReadOnlyList<LessonItem> items, int index = 0, int cell = 0, int stroke = 0)
        {
            Items = items ?? throw new ArgumentNullException(nameof(items));
            Index = index >= 0 && index <= items.Count ? index : 0;
            if (!Finished && Current.Activity == Activity.Trace) SaveStroke(cell, stroke);
        }

        public bool TryCommit(int index)
        {
            if (Finished || index != Index) return false;
            Index++;
            Cell = 0;
            Stroke = 0;
            return true;
        }

        public bool SaveStroke(int cell, int stroke)
        {
            if (Finished || Current.Activity != Activity.Trace || cell < 0 || stroke < 0) return false;
            var cells = Current.Glyph.Cells;
            if (cell >= cells.Length || stroke >= cells[cell].Length) return false;
            if (cell < Cell || (cell == Cell && stroke < Stroke)) return false;
            Cell = cell;
            Stroke = stroke;
            return true;
        }

        public void ResetCurrentStroke()
        {
            Cell = 0;
            Stroke = 0;
        }
    }

    public sealed class TransferRound
    {
        private readonly bool[] available;
        private readonly bool remove;
        private readonly int initial;
        private readonly int target;
        public int Moved { get; private set; }
        public int Remaining => remove ? initial - Moved : initial + Moved;
        public bool Ready => Moved == target;
        public int Sources => available.Length;
        public bool HasSource(int index) => index >= 0 && index < available.Length && available[index];

        public TransferRound(LessonItem item)
        {
            if (item.Activity != Activity.Add && item.Activity != Activity.Remove)
                throw new ArgumentException("A transfer round needs an add or remove item.", nameof(item));
            remove = item.Activity == Activity.Remove;
            initial = item.Left;
            target = item.Right;
            available = Enumerable.Repeat(true, remove ? initial : target).ToArray();
        }

        public bool TryMove(int index)
        {
            if (Ready || !HasSource(index)) return false;
            available[index] = false;
            Moved++;
            return true;
        }
    }
}
