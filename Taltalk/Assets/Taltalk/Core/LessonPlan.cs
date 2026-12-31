using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Taltalk.Core
{
    public enum LessonMode
    {
        Today, Hangul, Counting, Operations, Comparing, BigCounting,
        HangulSounds, HangulWords, HangulWriting, Review, HangulPictures,
        EnglishLowercase, EnglishUppercase, EnglishPictures,
        HangulWordToPicture, HangulInitialSound, HangulWordBuild,
        Sequences, Equations
    }

    public enum Activity
    {
        Listen, Word, Trace, Count, Add, Remove, More, Fewer, Larger, Smaller,
        PictureWord, WordToPicture, InitialSound, WordBuild, Sequence, EquationAdd, EquationSub
    }

    public sealed class LessonItem
    {
        public Activity Activity { get; }
        public string Cue { get; }
        public string Prefix { get; }
        public string WordText { get; }
        public int BlankIndex { get; }
        public string CardText { get; }
        public string Artwork { get; }
        public string Meaning { get; }
        public string[] Options { get; }
        public string[] OptionArtworks { get; }
        public int[] SequenceNumbers { get; }
        public int Answer { get; }
        public int Left { get; }
        public int Right { get; }
        public int Difficulty { get; }
        public FruitQuestion Fruit { get; }
        public Glyph Glyph { get; }

        private LessonItem(Activity activity, string cue = "", string prefix = "", string[] options = null,
            int answer = 0, int left = 0, int right = 0, FruitQuestion fruit = null, Glyph glyph = null,
            string cardText = null, string artwork = null, string meaning = null,
            string wordText = null, int blankIndex = 0, string[] optionArtworks = null,
            int[] sequenceNumbers = null, int difficulty = 1)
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
            WordText = wordText;
            BlankIndex = blankIndex;
            OptionArtworks = optionArtworks;
            SequenceNumbers = sequenceNumbers;
            Difficulty = difficulty;
        }

        internal static LessonItem LetterPair(string cue, string cardText, params string[] options) =>
            new LessonItem(Activity.Listen, cue, options: options, cardText: cardText);

        internal static LessonItem EnglishPicture(string cue, string artwork, string meaning, params string[] options) =>
            new LessonItem(Activity.Listen, cue, options: options, artwork: artwork, meaning: meaning);

        internal static LessonItem Listen(string cue, int answer, params string[] options) =>
            new LessonItem(Activity.Listen, cue, options: options, answer: answer);

        internal static LessonItem Word(string cue, string prefix, int answer, params string[] options) =>
            new LessonItem(Activity.Word, cue, prefix, options, answer,
                artwork: cue, wordText: prefix + options[answer], blankIndex: prefix.Length);

        internal static LessonItem WordBlank(WordEntry entry, int blankIndex, int seed)
        {
            int idx = Math.Max(0, Math.Min(entry.Length - 1, blankIndex));
            char target = entry.Word[idx];
            string[] wrong = WordCatalog.SyllableDistractors(target, seed);
            var item = new LessonItem(Activity.Word, entry.Cue, entry.Word.Substring(0, idx),
                new[] { target.ToString(), wrong[0], wrong[1] }, answer: 0,
                artwork: entry.Cue, wordText: entry.Word, blankIndex: idx);
            return item.RotateChoices(Math.Abs(seed) % 3);
        }

        internal LessonItem AsPictureWord() => new LessonItem(Activity.PictureWord, Cue,
            options: Options, answer: Answer, artwork: Cue, wordText: Options[Answer]);

        internal static LessonItem PictureToWord(WordEntry entry, int seed)
        {
            var wrong = WordCatalog.WordDistractors(entry, seed);
            var item = new LessonItem(Activity.PictureWord, entry.Cue,
                options: new[] { entry.Word, wrong[0].Word, wrong[1].Word }, answer: 0,
                artwork: entry.Cue, wordText: entry.Word);
            return item.RotateChoices(Math.Abs(seed) % 3);
        }

        internal static LessonItem WordPickPicture(WordEntry entry, int seed)
        {
            var wrong = WordCatalog.WordDistractors(entry, seed);
            var item = new LessonItem(Activity.WordToPicture, entry.Cue,
                options: new[] { entry.Word, wrong[0].Word, wrong[1].Word }, answer: 0,
                artwork: entry.Cue, wordText: entry.Word,
                optionArtworks: new[] { entry.Cue, wrong[0].Cue, wrong[1].Cue });
            return item.RotateChoices(Math.Abs(seed) % 3);
        }

        internal static LessonItem InitialConsonant(WordEntry entry, int seed)
        {
            char target = entry.InitialConsonant;
            string pool = HangulPhonetics.Consonants;
            int idx = Math.Max(0, pool.IndexOf(target));
            char w1 = pool[(idx + 3 + Math.Abs(seed) % 4) % pool.Length];
            char w2 = pool[(idx + 7 + Math.Abs(seed) % 5) % pool.Length];
            if (w1 == target) w1 = pool[(idx + 1) % pool.Length];
            if (w2 == target || w2 == w1) w2 = pool[(idx + 2) % pool.Length];
            var item = new LessonItem(Activity.InitialSound, entry.Cue,
                options: new[] { target.ToString(), w1.ToString(), w2.ToString() }, answer: 0,
                artwork: entry.Cue, wordText: entry.Word);
            return item.RotateChoices(Math.Abs(seed) % 3);
        }

        internal static LessonItem BuildWord(WordEntry entry, int seed)
        {
            string[] tiles = entry.Word.Select(c => c.ToString()).ToArray();
            if (tiles.Length == 2)
                tiles = new[] { tiles[1], tiles[0] };
            else if (tiles.Length == 3)
                tiles = Math.Abs(seed) % 2 == 0
                    ? new[] { tiles[2], tiles[0], tiles[1] }
                    : new[] { tiles[1], tiles[2], tiles[0] };
            return new LessonItem(Activity.WordBuild, entry.Cue,
                options: tiles, answer: 0, artwork: entry.Cue, wordText: entry.Word);
        }

        internal static LessonItem NumberSequence(int[] numbers, int blankIndex, int seed, int difficulty = 1)
        {
            int answer = numbers[blankIndex];
            int step = numbers.Length >= 2 ? Math.Max(1, numbers[1] - numbers[0]) : 1;
            int d1 = answer >= step ? answer - step : answer + step * 2;
            int d2 = answer + step;
            if (d1 == answer) d1 = answer + 2;
            if (d2 == answer || d2 == d1) d2 = answer + 3;
            var item = new LessonItem(Activity.Sequence,
                options: new[] { answer.ToString(CultureInfo.InvariantCulture), d1.ToString(CultureInfo.InvariantCulture), d2.ToString(CultureInfo.InvariantCulture) },
                answer: 0, blankIndex: blankIndex, sequenceNumbers: numbers, difficulty: difficulty);
            return item.RotateChoices(Math.Abs(seed) % 3);
        }

        internal static LessonItem Equation(bool subtract, int left, int right, int seed, int difficulty = 1)
        {
            int answer = subtract ? left - right : left + right;
            int limit = difficulty == 1 ? 5 : difficulty == 2 ? 10 : 20;
            int d1 = answer > 0 ? answer - 1 : 2;
            int d2 = answer < limit ? answer + 1 : answer - 2;
            var item = new LessonItem(subtract ? Activity.EquationSub : Activity.EquationAdd,
                options: new[] { answer.ToString(CultureInfo.InvariantCulture), d1.ToString(CultureInfo.InvariantCulture), d2.ToString(CultureInfo.InvariantCulture) },
                answer: 0, left: left, right: right, difficulty: difficulty);
            return item.RotateChoices(Math.Abs(seed) % 3);
        }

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
            int shift = (int)(Math.Abs(repetitions) % Options.Length);
            if (shift == 0) return this;
            var rotated = Enumerable.Range(0, Options.Length).Select(i => Options[(i + shift) % Options.Length]).ToArray();
            string[] rotatedArt = OptionArtworks != null && OptionArtworks.Length == Options.Length
                ? Enumerable.Range(0, Options.Length).Select(i => OptionArtworks[(i + shift) % Options.Length]).ToArray()
                : OptionArtworks;
            return new LessonItem(Activity, Cue, Prefix, rotated, (Answer + Options.Length - shift) % Options.Length,
                Left, Right, Fruit, Glyph, CardText, Artwork, Meaning,
                WordText, BlankIndex, rotatedArt, SequenceNumbers, Difficulty);
        }
    }

    public static class LessonPlan
    {
        public const int DailyContinuationCount = 12;

        // 56 Hangul syllables progressing in exact Korean 가나다라마바사아자차카타파하 order
        // across four basic vowel rows (ㅏ → ㅓ → ㅗ → ㅜ).
        public static readonly char[] SyllableOrder =
            ("가나다라마바사아자차카타파하" +
             "거너더러머버서어저처커터퍼허" +
             "고노도로모보소오조초코토포호" +
             "구누두루무부수우주추쿠투푸후").ToCharArray();

        public static bool IsEnglish(LessonMode mode) =>
            mode is LessonMode.EnglishLowercase or LessonMode.EnglishUppercase or LessonMode.EnglishPictures;

        public static IReadOnlyList<LessonMode> HangulWorlds { get; } =
            Array.AsReadOnly(new[] { LessonMode.HangulSounds, LessonMode.HangulWords, LessonMode.HangulWriting });

        // All 14 basic ㅏ-row syllables in strict 가나다라마바사아자차카타파하 order.
        private static readonly LessonItem[] Listening =
        {
            LessonItem.Listen("Ga", 0, "가", "나", "다"),
            LessonItem.Listen("Na", 1, "가", "나", "다"),
            LessonItem.Listen("Da", 2, "가", "나", "다"),
            LessonItem.Listen("Ra", 0, "라", "다", "마"),
            LessonItem.Listen("Ma", 2, "라", "바", "마"),
            LessonItem.Listen("Ba", 0, "바", "마", "사"),
            LessonItem.Listen("Sa", 1, "바", "사", "아"),
            LessonItem.Listen("A", 2, "사", "자", "아"),
            LessonItem.Listen("Ja", 0, "자", "아", "차"),
            LessonItem.Listen("Cha", 1, "자", "차", "카"),
            LessonItem.Listen("Ka", 2, "차", "타", "카"),
            LessonItem.Listen("Ta", 0, "타", "카", "파"),
            LessonItem.Listen("Pa", 1, "타", "파", "하"),
            LessonItem.Listen("Ha", 2, "파", "가", "하")
        };

        // Toy Train Word Completion world: preserves the 3 familiar opening words (나비, 사과, 기차)
        // and continues through 25 diverse 2- and 3-syllable illustrated words across 가~하 with blanks at 0, 1, or 2.
        private static readonly LessonItem[] Words = BuildWordWorld();

        private static LessonItem[] BuildWordWorld()
        {
            var list = new List<LessonItem>
            {
                LessonItem.Word("Butterfly", "나", 0, "비", "다", "소"),
                LessonItem.Word("Apple", "사", 1, "기", "과", "나"),
                LessonItem.Word("Train", "기", 2, "비", "리", "차")
            };
            var curated = new (string Word, int Blank)[]
            {
                ("가방", 0), ("나무", 1), ("다리", 0), ("라면", 1), ("하마", 1),
                ("바지", 0), ("사자", 1), ("아기", 0), ("모자", 1), ("차표", 0),
                ("카레", 0), ("기타", 1), ("소파", 1), ("하늘", 0),
                ("바나나", 2), ("다람쥐", 1), ("카메라", 2), ("고구마", 2), ("바구니", 0),
                ("사다리", 1), ("아파트", 0), ("자전거", 1), ("소방차", 2), ("파스타", 2),
                ("무지개", 1)
            };
            for (int i = 0; i < curated.Length; i++)
            {
                var entry = WordCatalog.ByWord(curated[i].Word);
                if (entry != null) list.Add(LessonItem.WordBlank(entry, curated[i].Blank, i + 7));
            }
            return list.ToArray();
        }

        private static readonly LessonItem[] PictureListening = BuildPictureListeningWorld();

        private static LessonItem[] BuildPictureListeningWorld()
        {
            var list = new List<LessonItem>
            {
                LessonItem.Listen("Butterfly", 0, "나비", "사과", "기차"),
                LessonItem.Listen("Apple", 2, "기차", "나비", "사과"),
                LessonItem.Listen("Train", 1, "사과", "기차", "나비")
            };
            for (int i = 0; i < 21; i++)
            {
                var entry = WordCatalog.All[(7 + i * 11) % WordCatalog.All.Count];
                list.Add(LessonItem.PictureToWord(entry, i + 1));
            }
            return list.ToArray();
        }

        private static readonly LessonItem[] WordToPictureWorld = Enumerable.Range(0, 18)
            .Select(i => LessonItem.WordPickPicture(WordCatalog.All[(9 + i * 13) % WordCatalog.All.Count], i + 3))
            .ToArray();

        private static readonly LessonItem[] InitialSoundWorld = Enumerable.Range(0, 14)
            .Select(i =>
            {
                char consonant = HangulPhonetics.Consonants[i];
                var pool = WordCatalog.WithInitialConsonant(consonant);
                return LessonItem.InitialConsonant(pool[i % pool.Count], i + 5);
            }).ToArray();

        private static readonly LessonItem[] WordBuildWorld = Enumerable.Range(0, 16)
            .Select(i =>
            {
                bool three = i >= 6;
                var pool = WordCatalog.All.Where(w => w.Length == (three ? 3 : 2)).ToArray();
                return LessonItem.BuildWord(pool[(i * 7 + 3) % pool.Length], i + 2);
            }).ToArray();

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

        private static readonly LessonItem[] SequenceWorld =
        {
            LessonItem.NumberSequence(new[] { 1, 2, 3, 4 }, 2, 1, 1),
            LessonItem.NumberSequence(new[] { 2, 3, 4, 5 }, 1, 2, 1),
            LessonItem.NumberSequence(new[] { 4, 5, 6, 7 }, 2, 3, 1),
            LessonItem.NumberSequence(new[] { 5, 6, 7, 8 }, 3, 4, 1),
            LessonItem.NumberSequence(new[] { 7, 8, 9, 10 }, 1, 5, 2),
            LessonItem.NumberSequence(new[] { 9, 10, 11, 12 }, 2, 6, 2),
            LessonItem.NumberSequence(new[] { 11, 12, 13, 14 }, 1, 7, 2),
            LessonItem.NumberSequence(new[] { 14, 15, 16, 17 }, 2, 8, 2),
            LessonItem.NumberSequence(new[] { 2, 4, 6, 8 }, 2, 9, 3),
            LessonItem.NumberSequence(new[] { 4, 6, 8, 10 }, 1, 10, 3),
            LessonItem.NumberSequence(new[] { 6, 8, 10, 12 }, 2, 11, 3),
            LessonItem.NumberSequence(new[] { 10, 12, 14, 16 }, 2, 12, 3)
        };

        private static readonly LessonItem[] EquationWorld =
        {
            // Tier 1 (within 5, with visual helper counters)
            LessonItem.Equation(false, 1, 2, 1, 1),
            LessonItem.Equation(false, 2, 2, 2, 1),
            LessonItem.Equation(false, 2, 3, 3, 1),
            LessonItem.Equation(true, 4, 1, 4, 1),
            LessonItem.Equation(true, 5, 2, 5, 1),
            // Tier 2 (within 10)
            LessonItem.Equation(false, 4, 3, 6, 2),
            LessonItem.Equation(false, 5, 4, 7, 2),
            LessonItem.Equation(false, 6, 3, 8, 2),
            LessonItem.Equation(true, 7, 3, 9, 2),
            LessonItem.Equation(true, 9, 4, 10, 2),
            LessonItem.Equation(true, 10, 3, 11, 2),
            // Tier 3 (within 20)
            LessonItem.Equation(false, 7, 5, 12, 3),
            LessonItem.Equation(false, 8, 6, 13, 3),
            LessonItem.Equation(false, 9, 7, 14, 3),
            LessonItem.Equation(true, 13, 5, 15, 3),
            LessonItem.Equation(true, 16, 7, 16, 3)
        };

        public static IReadOnlyList<LessonItem> Build(LessonMode mode, int minutes = 15, int skill = 0,
            ReviewSkill focus = ReviewSkill.Sounds, int dailyRound = 0, Activity challenge = Activity.Listen)
        {
            switch (mode)
            {
                case LessonMode.Hangul: return Listening.Concat(Words).Concat(Writing.Take(3)).ToArray();
                case LessonMode.HangulSounds: return Listening;
                case LessonMode.HangulWords: return Words;
                case LessonMode.HangulPictures: return PictureListening;
                case LessonMode.HangulWordToPicture: return WordToPictureWorld;
                case LessonMode.HangulInitialSound: return InitialSoundWorld;
                case LessonMode.HangulWordBuild: return WordBuildWorld;
                case LessonMode.HangulWriting: return Writing.Take(3).ToArray();
                // Both persisted mode IDs now address one paired alphabet.
                case LessonMode.EnglishLowercase:
                case LessonMode.EnglishUppercase: return EnglishLessons.Alphabet;
                case LessonMode.EnglishPictures: return EnglishLessons.Pictures;
                case LessonMode.Counting: return Counting;
                case LessonMode.BigCounting: return LargeCounting;
                case LessonMode.Operations: return Operations;
                case LessonMode.Comparing: return Comparing;
                case LessonMode.Sequences: return SequenceWorld;
                case LessonMode.Equations: return EquationWorld;
                case LessonMode.Review: return BuildReview(focus, skill, challenge);
                case LessonMode.Today: return BuildDaily(minutes, skill, dailyRound);
                default: throw new ArgumentOutOfRangeException(nameof(mode));
            }
        }

        public static int RecommendedDailyCount(int minutes) => minutes == 10 ? 36 : minutes == 20 ? 72 : 56;

        private static int OpeningLength(int minutes) => minutes == 10 ? 2 : minutes == 20 ? 5 : 3;

        private static int OpeningCount(int length) => length * 3 + Math.Max(0, length - 2);

        private static LessonItem ListenForSyllable(long syllableIndex)
        {
            int pos = (int)(syllableIndex % SyllableOrder.Length);
            if (pos < Listening.Length)
                return Listening[pos].RotateChoices(syllableIndex / SyllableOrder.Length);
            char target = SyllableOrder[pos];
            int rowStart = (pos / 14) * 14;
            int col = pos % 14;
            char d1 = SyllableOrder[rowStart + (col + 1) % 14];
            char d2 = SyllableOrder[rowStart + (col + 3) % 14];
            var item = LessonItem.Listen(HangulPhonetics.SyllableCue(target), 0,
                target.ToString(), d1.ToString(), d2.ToString());
            return item.RotateChoices(pos % 3 + syllableIndex / SyllableOrder.Length);
        }

        // Pair a word completion item directly to the syllable just practiced:
        // picks a 2- or 3-syllable word strictly starting or ending with `syllable`
        // and places the blank on first, middle, or last syllable.
        private static LessonItem PairedWordForSyllable(long syllableIndex)
        {
            char syllable = SyllableOrder[(int)(syllableIndex % SyllableOrder.Length)];
            int cycle = (int)(syllableIndex / SyllableOrder.Length);
            // Early steps (가, 나, 다, 라) start with friendly 2-syllable words; from 마 onward mix 2- and 3-syllable words!
            bool preferThree = syllableIndex >= 4 && (syllableIndex % 2 == 0 || syllableIndex >= 8);
            var entry = WordCatalog.PickForSyllable(syllable, (int)syllableIndex + cycle * 3, preferThree);
            int blank;
            if (entry.Length == 3)
            {
                // Rotate blank position across first (0), middle (1), and last (2) on 3-syllable words,
                // prioritizing testing the paired syllable when it starts or ends the word.
                if (syllableIndex % 3 == 1) blank = 1;
                else if (entry.FirstSyllable == syllable) blank = 0;
                else if (entry.LastSyllable == syllable) blank = 2;
                else blank = (int)(syllableIndex % 3);
            }
            else
            {
                // 2-syllable: place blank on the paired syllable or alternate between slot 0 and 1.
                blank = entry.LastSyllable == syllable ? 1
                    : (syllableIndex % 2 == 0 ? 1 : 0);
            }
            return LessonItem.WordBlank(entry, blank, (int)syllableIndex + 1);
        }

        private static readonly Activity[] DailySets =
        {
            Activity.Listen, Activity.Word, Activity.Count, Activity.Trace,
            Activity.Sequence, Activity.PictureWord, Activity.WordToPicture, Activity.More,
            Activity.EquationAdd, Activity.InitialSound, Activity.WordBuild, Activity.Trace,
            Activity.Add, Activity.Remove, Activity.Fewer, Activity.EquationSub,
            Activity.Larger, Activity.Smaller
        };

        // Advance by sets, not by individual problems. Matching sounds and words share a row.
        internal static LessonItem DailyAdventureItem(long index, int skill, int seed)
        {
            const int size = LessonDeck.SetSize;
            long set = index / size;
            int slot = (int)(index % size);
            int step = (int)(set % DailySets.Length);
            long cycle = set / DailySets.Length;
            long n = cycle * size + slot;
            int shift = (int)((uint)seed % size);
            long syllable = cycle * size + (slot + shift) % size;
            int key = (int)((n + (uint)seed) % 10000);
            switch (DailySets[step])
            {
                case Activity.Listen: return ListenForSyllable(syllable).RotateChoices(key);
                case Activity.Word: return PairedWordForSyllable(syllable).RotateChoices(key);
                case Activity.Count:
                    var fruit = cycle == 0 ? Counting[slot] : LargeCounting[(int)((n-size) % LargeCounting.Length)];
                    return seed == 0 ? fruit : LessonItem.Count(new FruitQuestion((FruitKind)(key % 3),
                        fruit.Fruit.Quantity, fruit.Fruit.Choices.Skip(key%3).Concat(fruit.Fruit.Choices.Take(key%3)).ToArray()));
                case Activity.Trace:
                    int tab = step == 3 ? (cycle % 2 == 0 ? 2 : 0) : (cycle % 2 == 0 ? 1 : 3);
                    return LessonItem.Trace(tab, (int)((cycle / 2 * size + slot) % GlyphCatalog.For(tab).Count));
                case Activity.Sequence: return SequenceWorld[(int)(n % SequenceWorld.Length)].RotateChoices(key);
                case Activity.PictureWord: return PictureWordAt(n).RotateChoices(key);
                case Activity.WordToPicture: return WordToPictureAt(n).RotateChoices(key);
                case Activity.InitialSound: return InitialSoundAt(n).RotateChoices(key);
                case Activity.WordBuild: return WordBuildAt(n).RotateChoices(key);
                case Activity.EquationAdd:
                case Activity.EquationSub:
                    bool subtract = DailySets[step] == Activity.EquationSub;
                    if (cycle > 0) return BuildProgressiveEquation(subtract, n + 30, 3);
                    var equations = EquationWorld.Where(item => item.Activity == DailySets[step]).ToArray();
                    return equations[slot + (skill > 0 ? (subtract ? 2 : 3) : 0)].RotateChoices(key);
                case Activity.Add:
                case Activity.Remove:
                    var operations = Operations.Where(item => item.Activity == DailySets[step]).ToList();
                    ExtendPractice(operations);
                    return operations[slot].RotateChoices(key);
                default: return ComparePractice(DailySets[step], slot);
            }
        }

        private static LessonItem ComparePractice(Activity activity, int slot)
        {
            int[] left = { 3, 4, 1, 5, 2 };
            int[] right = { 5, 1, 2, 3, 4 };
            return LessonItem.Compare(activity, left[slot], right[slot]);
        }

        internal static void ExtendPractice(List<LessonItem> bank)
        {
            Activity type = bank[0].Activity;
            void Include(IEnumerable<LessonItem> pool)
            {
                foreach (var item in pool)
                {
                    if (bank.Count >= LessonDeck.SetSize) break;
                    if (item.Activity == type && !bank.Contains(item)) bank.Add(item);
                }
            }
            switch (type)
            {
                case Activity.Add:
                case Activity.Remove:
                    Include(Operations.Where(item => !bank.Any(b => b.Left == item.Left && b.Right == item.Right)));
                    Include(new[] {
                        LessonItem.Transfer(false, 1, 1, 0, "2", "3", "4"),
                        LessonItem.Transfer(false, 2, 2, 1, "3", "4", "5"),
                        LessonItem.Transfer(true, 3, 2, 0, "1", "2", "3"),
                        LessonItem.Transfer(true, 4, 2, 2, "1", "3", "2")
                    });
                    break;
                case Activity.More: case Activity.Fewer: case Activity.Larger: case Activity.Smaller:
                    Include(Enumerable.Range(0, LessonDeck.SetSize).Select(i => ComparePractice(type, i))
                        .Where(item => !bank.Any(b => b.Left == item.Left && b.Right == item.Right)));
                    break;
                case Activity.Trace: Include(Writing); break;
                case Activity.Listen: Include(Listening.Skip(bank.Count)); break;
                case Activity.Count: Include(Counting.Skip(bank.Count)); break;
                case Activity.Sequence: Include(SequenceWorld.Skip(bank.Count)); break;
                case Activity.InitialSound: Include(InitialSoundWorld.Skip(bank.Count)); break;
                case Activity.EquationAdd: case Activity.EquationSub:
                    Include(EquationWorld.Where(i => i.Activity == type).Skip(bank.Count)); break;
            }
        }

        private static IReadOnlyList<LessonItem> BuildDaily(int minutes, int skill, int round)
        {
            int recommended = RecommendedDailyCount(minutes);
            int count = round <= 0 ? recommended : DailyContinuationCount;
            long start = round <= 0 ? 0 : recommended + ((long)round - 1) * DailyContinuationCount;
            var route = new List<LessonItem>(count);
            for (int i = 0; i < count; i++)
                route.Add(DailyItemAt(start + i, skill));
            return route;
        }

        // Progressive infinite daily curriculum:
        // - Strict 가 → 나 → 다 → 라 → 마 → 바 → 사 → 아 → 자 → 차 → 카 → 타 → 파 → 하 → 거 → 너 → ... progression.
        // - Every Listen(S) is immediately paired with a Word starting or ending with S (2- and 3-syllable!).
        // - Cycles cleanly across all 13 distinct game scenes with smoothly escalating difficulty
        //   (including + = and - = equations from mid-journey onward, scaling up to 20).
        private static LessonItem DailyItemAt(long index, int skill)
        {
            // Keep key saved-checkpoint & smoke-test anchors deterministic:
            // index 0 = Listen(가), index 1 = Word(가방), index 9 = Trace(가), index 55 = Trace(ㅎ).
            if (index < 56)
                return CoreDailyStep((int)index, skill);

            // Continuation rounds (index >= 56): keep marching through 거~허, 고~호, 구~후 and all 279 illustrated words!
            long extra = index - 56;
            long group = extra / 4;
            int slot = (int)(extra % 4);
            long sylIndex = 14 + group; // Starts right at 거 (index 14) after 가~하 (0..13)!
            if (slot == 0) return ListenForSyllable(sylIndex);
            if (slot == 1) return PairedWordForSyllable(sylIndex);
            if (slot == 2) return ProgressiveChallenge(group + 14, skill);
            return ProgressiveSideActivity(group + 14);
        }

        private static LessonItem CoreDailyStep(int index, int skill)
        {
            // Indices 0..55 cover all 14 core syllables 가~하 (4 steps each, with index 9 = Trace(가) and index 55 = Trace(ㅎ)).
            switch (index)
            {
                // Cycle 0: 가
                case 0: return ListenForSyllable(0);                     // 가
                case 1: return PairedWordForSyllable(0);                 // 가방 (가 시작, 2글자)
                case 2: return Counting[0];                              // 과일 세기 (사과 3개)
                case 3: return LessonItem.Trace(0, 0);                   // 따라쓰기 ㄱ

                // Cycle 1: 나
                case 4: return ListenForSyllable(1);                     // 나
                case 5: return PairedWordForSyllable(1);                 // 나비 (나 시작, 2글자)
                case 6: return WordToPictureAt(0);                       // 낱말 보고 그림 찾기
                case 7: return SequenceWorld[0];                         // 빈 숫자 찾기 (1, 2, ?, 4)

                // Transition + Smoke-test anchor (index 9 = 가 따라쓰기)
                case 8: return PictureWordAt(0);                         // 그림 보고 낱말 찾기
                case 9: return LessonItem.Trace(2, 0);                   // 따라쓰기 가

                // Cycle 2: 다
                case 10: return ListenForSyllable(2);                    // 다
                case 11: return PairedWordForSyllable(2);                // 다리/판다 (다 시작/끝)
                case 12: return Comparing[0];                            // 시소 많고 적음 비교
                case 13: return LessonItem.Trace(0, 2);                  // 따라쓰기 ㄷ

                // Cycle 3: 라
                case 14: return ListenForSyllable(3);                    // 라
                case 15: return PairedWordForSyllable(3);                // 라면/소라 (라 시작/끝)
                case 16: return InitialSoundAt(0);                       // 첫소리 초성 맞히기
                case 17: return Operations[0];                           // 블록 더 담기 (2 + 3)

                // Cycle 4: 마 (3-syllable words begin!)
                case 18: return ListenForSyllable(4);                    // 마
                case 19: return PairedWordForSyllable(4);                // 고구마/마스크 (마 끝/시작, 3글자)
                case 20: return WordBuildAt(0);                          // 낱말 블록 순서 조립 (2글자)
                case 21: return LessonItem.Trace(0, 4);                  // 따라쓰기 ㅁ

                // Cycle 5: 바
                case 22: return ListenForSyllable(5);                    // 바
                case 23: return PairedWordForSyllable(5);                // 바나나/바구니 (바 시작, 3글자)
                case 24: return EquationWorld[0];                        // 첫 덧셈 식: 1 + 2 = ? (tier 1)
                case 25: return Counting[2];                             // 과일 세기 (딸기 4개)

                // Cycle 6: 사
                case 26: return ListenForSyllable(6);                    // 사
                case 27: return PairedWordForSyllable(6);                // 사다리/사이다 (사 시작, 3글자 중간 빈칸)
                case 28: return Operations[3];                           // 블록 덜어 내기 (5 - 2)
                case 29: return LessonItem.Trace(0, 9);                  // 따라쓰기 ㅊ (included even in 10-min 36-item plan!)

                // Cycle 7: 아
                case 30: return ListenForSyllable(7);                    // 아
                case 31: return PairedWordForSyllable(7);                // 아파트/코코아 (아 시작/끝, 3글자)
                case 32: return EquationWorld[3];                        // 첫 뺄셈 식: 4 - 1 = ? (tier 1)
                case 33: return LessonItem.Trace(0, 13);                 // 따라쓰기 ㅎ (included even in 10-min 36-item plan!)

                // Cycle 8: 자
                case 34: return ListenForSyllable(8);                    // 자
                case 35: return PairedWordForSyllable(8);                // 자전거/자동차 (자 시작, 3글자)
                case 36: return WordToPictureAt(1);                      // 낱말 보고 그림 찾기 (3글자 포함)
                case 37: return SequenceWorld[4];                        // 빈 숫자 찾기 (7, ?, 9, 10)

                // Cycle 9: 차
                case 38: return ListenForSyllable(9);                    // 차
                case 39: return PairedWordForSyllable(9);                // 소방차/구급차 (차 끝, 3글자)
                case 40: return EquationWorld[skill == 0 ? 1 : 5];
                case 41: return PictureWordAt(1);                        // 그림 보고 낱말 찾기

                // Cycle 10: 카
                case 42: return ListenForSyllable(10);                   // 카
                case 43: return PairedWordForSyllable(10);               // 카메라/카카오 (카 시작, 3글자)
                case 44: return InitialSoundAt(1);                       // 첫소리 초성 맞히기
                case 45: return EquationWorld[skill == 0 ? 4 : 8];

                // Cycle 11: 타
                case 46: return ListenForSyllable(11);                   // 타
                case 47: return PairedWordForSyllable(11);               // 파스타/타이어 (타 끝/시작, 3글자)
                case 48: return WordBuildAt(6);                          // 낱말 블록 조립 (3글자!)
                case 49: return Comparing[4];                            // 숫자 크기 비교 (5 vs 4)

                // Cycle 12: 파
                case 50: return ListenForSyllable(12);                   // 파
                case 51: return PairedWordForSyllable(12);               // 파우치/파슬리 (파 시작, 3글자)
                case 52: return EquationWorld[skill == 0 ? 2 : 6];

                // Cycle 13: 하
                case 53: return ListenForSyllable(13);                   // 하
                case 54: return PairedWordForSyllable(13);               // 하우스/하얀눈 (하 시작, 3글자)
                default: return LessonItem.Trace(0, 13);                 // index 55 = 따라쓰기 ㅎ (smoke-test anchor)
            }
        }

        private static LessonItem WordToPictureAt(long n) =>
            LessonItem.WordPickPicture(WordCatalog.All[(int)((11 + n * 17) % WordCatalog.All.Count)], (int)n + 3);

        private static LessonItem PictureWordAt(long n) =>
            LessonItem.PictureToWord(WordCatalog.All[(int)((19 + n * 23) % WordCatalog.All.Count)], (int)n + 5);

        private static LessonItem InitialSoundAt(long n)
        {
            char consonant = HangulPhonetics.Consonants[(int)(n % HangulPhonetics.Consonants.Length)];
            var pool = WordCatalog.WithInitialConsonant(consonant);
            return LessonItem.InitialConsonant(pool[(int)((n / 14 + n * 3) % pool.Count)], (int)n + 7);
        }

        private static LessonItem WordBuildAt(long n)
        {
            bool three = n >= 4;
            var pool = WordCatalog.All.Where(w => w.Length == (three ? 3 : 2)).ToArray();
            return LessonItem.BuildWord(pool[(int)((n * 11 + 5) % pool.Length)], (int)n + 2);
        }

        private static LessonItem ProgressiveChallenge(long step, int skill)
        {
            // Count occurrences of each activity, not global steps: e.g. step % 10 == 4
            // would otherwise sample only even consonants and skip half the alphabet.
            long cycle = (step - 14) / 10;
            int tier = step >= 30 - 4 * skill ? 3 : 2;
            switch ((int)(step % 10))
            {
                case 0: return BuildProgressiveEquation(false, step, tier);
                case 1: return WordToPictureAt(cycle + 2);
                case 2: return BuildProgressiveEquation(true, step, tier);
                case 3: return SequenceWorld[(int)((cycle + 5) % SequenceWorld.Length)];
                case 4: return InitialSoundAt(cycle + 2);
                case 5: return BuildProgressiveEquation(false, step + 3, tier);
                case 6: return WordBuildAt(cycle + 7);
                case 7: return BuildProgressiveEquation(true, step + 3, tier);
                case 8: return PictureWordAt(cycle + 2);
                default: return LargeCounting[(int)(cycle % LargeCounting.Length)];
            }
        }

        private static LessonItem ProgressiveSideActivity(long step)
        {
            long cycle = (step - 14) / 6;
            switch ((int)(step % 6))
            {
                case 0: return LessonItem.Trace(0, (int)(cycle % GlyphCatalog.For(0).Count));
                case 1: return Operations[(int)(cycle % Operations.Length)];
                case 2: return LessonItem.Trace(1, (int)(cycle % GlyphCatalog.For(1).Count));
                case 3: return Comparing[(int)(cycle % Comparing.Length)];
                case 4: return LessonItem.Trace(3, (int)(cycle % 30)); // 0–29; larger numbers stay in free practice.
                default: return LessonItem.Trace(2, (int)(cycle % GlyphCatalog.For(2).Count));
            }
        }

        private static LessonItem BuildProgressiveEquation(bool subtract, long step, int tier)
        {
            if (tier == 2)
            {
                int offset = (int)((step / 5) % 3);
                return EquationWorld[(subtract ? 8 : 5) + offset].RotateChoices(step / 10);
            }
            int variation = (int)(step / 10 % 6);
            if (!subtract)
            {
                int left = 6 + (int)(step % 7);
                int right = 4 + variation;
                if (left + right > 20) right = 20 - left;
                return LessonItem.Equation(false, left, right, (int)step + 11, tier);
            }
            else
            {
                int left = 11 + (int)(step % 9);
                int right = 3 + variation;
                return LessonItem.Equation(true, left, right, (int)step + 17, tier);
            }
        }

        private static IReadOnlyList<LessonItem> BuildReview(ReviewSkill focus, int mathSkill, Activity challenge)
        {
            if (!ReviewHistory.Available(focus, mathSkill)) return Counting.Take(3).ToArray();
            if (ReviewHistory.FromActivity(challenge) == focus)
            {
                switch (challenge)
                {
                    case Activity.Sequence: return SequenceWorld.Take(3).ToArray();
                    case Activity.InitialSound: return InitialSoundWorld.Take(3).ToArray();
                    case Activity.PictureWord: return PictureListening.Where(i => i.Activity == Activity.PictureWord).Take(6).ToArray();
                    case Activity.WordToPicture: return WordToPictureWorld.Take(6).ToArray();
                    case Activity.WordBuild: return WordBuildWorld.Take(6).ToArray();
                    case Activity.EquationAdd:
                    case Activity.EquationSub:
                        return EquationWorld.Where(i => i.Activity == challenge).Take(4).ToArray();
                }
            }
            switch (focus)
            {
                case ReviewSkill.Words: return Words.Take(6).ToArray();
                case ReviewSkill.Counting: return Counting.Take(3).ToArray();
                case ReviewSkill.Operations: return new[] { Operations[0], Operations[3], EquationWorld[0], EquationWorld[3] };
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
            int round = 0, bool previousPlan = false, bool grouped = false)
        {
            if (string.IsNullOrEmpty(savedDay) || round < 0) return false;
            int count = grouped ? (round == 0 ? LessonDeck.DailyQuestions(minutes) : LessonDeck.ExtraQuestions) :
                previousPlan ? OpeningCount(OpeningLength(minutes)) :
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
        public int EncounterIndex => Index / LessonDeck.SetSize;
        public bool WithinEncounter => !Finished && Index % LessonDeck.SetSize != 0;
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
