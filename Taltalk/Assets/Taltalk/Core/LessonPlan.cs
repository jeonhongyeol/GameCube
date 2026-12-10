using System;
using System.Collections.Generic;
using System.Linq;

namespace Taltalk.Core
{
    public enum LessonMode { Today, Hangul, Counting, Operations, Comparing, BigCounting, HangulSounds, HangulWords, HangulWriting, Review, HangulPictures, EnglishLowercase, EnglishUppercase, EnglishPictures }
    public enum Activity { Listen, Word, Trace, Count, Add, Remove, More, Fewer, Larger, Smaller }

    public sealed class LessonItem
    {
        public Activity Activity { get; }
        public string Cue { get; }
        public string Prefix { get; }
        public string CardText { get; }
        public string Artwork { get; }
        public string Meaning { get; }
        public string[] Options { get; }
        public int Answer { get; }
        public int Left { get; }
        public int Right { get; }
        public FruitQuestion Fruit { get; }
        public Glyph Glyph { get; }

        private LessonItem(Activity activity, string cue = "", string prefix = "", string[] options = null,
            int answer = 0, int left = 0, int right = 0, FruitQuestion fruit = null, Glyph glyph = null,
            string cardText = null, string artwork = null, string meaning = null)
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
            CardText = cardText;
            Artwork = artwork;
            Meaning = meaning;
        }

        internal static LessonItem LetterPair(string cue, string cardText, params string[] options) =>
            new LessonItem(Activity.Listen, cue, options: options, cardText: cardText);

        internal static LessonItem EnglishPicture(string cue, string artwork, string meaning, params string[] options) =>
            new LessonItem(Activity.Listen, cue, options: options, artwork: artwork, meaning: meaning);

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

        internal LessonItem RotateChoices(long repetitions)
        {
            if (Options.Length < 2) return this;
            int shift = (int)(repetitions % Options.Length);
            if (shift == 0) return this;
            var rotated = Enumerable.Range(0, Options.Length).Select(i => Options[(i + shift) % Options.Length]).ToArray();
            return new LessonItem(Activity, Cue, Prefix, rotated, (Answer + Options.Length - shift) % Options.Length,
                Left, Right, Fruit, Glyph, CardText, Artwork, Meaning);
        }
    }

    public static class LessonPlan
    {
        public const int DailyContinuationCount = 12;

        public static bool IsEnglish(LessonMode mode) => mode is LessonMode.EnglishLowercase or LessonMode.EnglishUppercase or LessonMode.EnglishPictures;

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

        private static readonly LessonItem[] PictureListening =
        {
            LessonItem.Listen("Butterfly", 0, "나비", "사과", "기차"),
            LessonItem.Listen("Apple", 2, "기차", "나비", "사과"),
            LessonItem.Listen("Train", 1, "사과", "기차", "나비")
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

        private static readonly LessonItem[][] DailyMath =
        {
            Counting.Concat(LargeCounting).ToArray(),
            Operations.Concat(Counting).Concat(LargeCounting).ToArray(),
            Comparing.Concat(Operations).Concat(Counting).Concat(LargeCounting).ToArray()
        };

        private static readonly int[] DailyConsonants = { 9, 13, 8, 1, 2, 4, 6, 7, 3, 5, 10, 11, 12, 0 };

        public static IReadOnlyList<LessonItem> Build(LessonMode mode, int minutes = 15, int skill = 0,
            ReviewSkill focus = ReviewSkill.Sounds, int dailyRound = 0)
        {
            switch (mode)
            {
                case LessonMode.Hangul: return Listening.Concat(Words).Concat(Writing.Take(3)).ToArray();
                case LessonMode.HangulSounds: return Listening;
                case LessonMode.HangulWords: return Words;
                case LessonMode.HangulPictures: return PictureListening;
                case LessonMode.HangulWriting: return Writing.Take(3).ToArray();
                case LessonMode.EnglishLowercase: return EnglishLessons.Lowercase;
                case LessonMode.EnglishUppercase: return EnglishLessons.Uppercase;
                case LessonMode.EnglishPictures: return EnglishLessons.Pictures;
                case LessonMode.Counting: return Counting;
                case LessonMode.BigCounting: return LargeCounting;
                case LessonMode.Operations: return Operations;
                case LessonMode.Comparing: return Comparing;
                case LessonMode.Review: return BuildReview(focus, skill);
                case LessonMode.Today: return BuildDaily(minutes, skill, dailyRound);
                default: throw new ArgumentOutOfRangeException(nameof(mode));
            }
        }

        public static int RecommendedDailyCount(int minutes) => minutes == 10 ? 36 : minutes == 20 ? 72 : 56;

        private static int OpeningLength(int minutes) => minutes == 10 ? 2 : minutes == 20 ? 5 : 3;

        private static int OpeningCount(int length) => length * 3 + Math.Max(0, length - 2);

        private static IReadOnlyList<LessonItem> BuildDaily(int minutes, int skill, int round)
        {
            int openingLength = OpeningLength(minutes);
            int openingCount = OpeningCount(openingLength);
            int recommended = RecommendedDailyCount(minutes);
            var math = DailyMath[Math.Max(0, Math.Min(skill, DailyMath.Length - 1))];
            // Keep the original opening in place so a saved item and its stroke still match.
            int count = round <= 0 ? recommended : DailyContinuationCount;
            var route = new List<LessonItem>(count);
            if (round <= 0)
            {
                route.AddRange(Listening.Take(openingLength));
                route.AddRange(Words.Take(Math.Max(0, openingLength - 2)));
                route.AddRange(math.Take(openingLength));
                route.AddRange(Writing.Take(openingLength));
            }
            long position = round <= 0 ? 0 : recommended - openingCount + ((long)round - 1) * DailyContinuationCount;
            while (route.Count < count)
                route.Add(DailyExercise(position++, math, openingLength));
            return route;
        }

        private static LessonItem DailyExercise(long position, LessonItem[] math, int openingLength)
        {
            long set = position / 8;
            int mathStart = (int)((openingLength + set * 3) % math.Length);
            return (position % 8) switch
            {
                0 => Listening[(int)((openingLength + set) % Listening.Length)].RotateChoices(set / Listening.Length),
                1 => math[mathStart],
                2 => LessonItem.Trace(0, DailyConsonants[(int)(set % DailyConsonants.Length)]),
                3 => math[(mathStart + 1) % math.Length],
                4 => Words[(int)((Math.Max(0, openingLength - 2) + set) % Words.Length)].RotateChoices(set / Words.Length),
                5 => LessonItem.Trace(3, (int)(set % 21)),
                6 => math[(mathStart + 2) % math.Length],
                _ => set % 2 == 0 ? LessonItem.Trace(1, (int)((set / 2 + 1) % GlyphCatalog.For(1).Count))
                    : LessonItem.Trace(2, (int)((set / 2 + 2) % GlyphCatalog.For(2).Count))
            };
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

        public static bool CanContinueDaily(string savedDay, string today, int index, int minutes, bool hasActivity,
            int round = 0, bool previousPlan = false)
        {
            if (string.IsNullOrEmpty(savedDay) || round < 0) return false;
            int count = previousPlan ? OpeningCount(OpeningLength(minutes)) :
                round == 0 ? RecommendedDailyCount(minutes) : DailyContinuationCount;
            if (index < 0 || index > count) return false;
            return savedDay == today || (round == 0 && index < count && (index > 0 || hasActivity));
        }
    }

    public sealed class LessonProgress
    {
        public int Index { get; private set; }
        public IReadOnlyList<LessonItem> Items { get; }
        public bool Finished => Index == Items.Count;
        public LessonItem Current => Items[Index];

        public LessonProgress(IReadOnlyList<LessonItem> items, int index = 0)
        {
            Items = items ?? throw new ArgumentNullException(nameof(items));
            Index = index >= 0 && index <= items.Count ? index : 0;
        }

        public bool TryCommit(int index)
        {
            if (Finished || index != Index) return false;
            Index++;
            return true;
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
