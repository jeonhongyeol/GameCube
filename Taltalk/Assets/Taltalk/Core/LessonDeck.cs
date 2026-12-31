using System;
using System.Collections.Generic;
using System.Linq;

namespace Taltalk.Core
{
    public static class LessonDeck
    {
        public const int SetSize = 5;
        public const int ExtraQuestions = 15;

        public static int DailyQuestions(int minutes) => RoundUp(LessonPlan.RecommendedDailyCount(minutes));
        private static int RoundUp(int count) => (count + SetSize - 1) / SetSize * SetSize;

        public static long DailyOffset(int minutes, int round) => round <= 0 ? 0 :
            DailyQuestions(minutes) + ((long)round - 1) * ExtraQuestions;

        // Keep the original decks as content banks and as a reference for migrating old saves.
        public static IReadOnlyList<LessonItem> DealAdventure(LessonMode mode, int seed = 0, int minutes = 15,
            int skill = 0, ReviewSkill focus = ReviewSkill.Sounds, int dailyRound = 0, Activity challenge = Activity.Listen)
        {
            if (mode == LessonMode.Today)
            {
                int length = dailyRound == 0 ? DailyQuestions(minutes) : ExtraQuestions;
                long first = DailyOffset(minutes, dailyRound);
                return Enumerable.Range(0, length)
                    .Select(i => LessonPlan.DailyAdventureItem(first + i, skill, seed)).ToArray();
            }

            if (mode == LessonMode.EnglishPictures && seed != 0)
                return EnglishLessons.Deal(new Random(seed), RoundUp(EnglishLessons.Pictures.Count));

            var source = Deal(mode, seed, minutes, skill, focus, dailyRound, challenge);
            if (mode == LessonMode.HangulPictures)
                source = source.Select(item => item.Activity == Activity.Listen
                    ? item.AsPictureWord() : item).ToArray();

            if (mode == LessonMode.Review)
            {
                var target = source.Any(q => q.Activity == challenge) ? challenge : source[0].Activity;
                source = source.Where(q => q.Activity == target).Take(SetSize).ToArray();
            }
            var result = new List<LessonItem>();
            foreach (var group in source.GroupBy(item => item.Activity))
            {
                var bank = group.ToList();
                int length = RoundUp(bank.Count);
                if (bank.Count < SetSize)
                    LessonPlan.ExtendPractice(bank);
                for (int i = 0; i < length; i++)
                {
                    var item = bank[i % bank.Count];
                    result.Add(i < bank.Count ? item : item.RotateChoices(1 + i % 2));
                }
            }
            return result;
        }

        // Seed zero represents the fixed decks in saves from before randomized lessons.
        public static IReadOnlyList<LessonItem> Deal(LessonMode mode, int seed, int minutes = 15, int skill = 0,
            ReviewSkill focus = ReviewSkill.Sounds, int dailyRound = 0, Activity challenge = Activity.Listen)
        {
            var original = LessonPlan.Build(mode, minutes, skill, focus, dailyRound, challenge);
            if (seed == 0 || mode == LessonMode.Hangul) return original;
            var random = new Random(unchecked(seed + dailyRound * 7919));
            if (mode == LessonMode.EnglishPictures) return EnglishLessons.Deal(random);
            if (mode == LessonMode.HangulWords) return Train(random, original.Count);

            var deck = original.ToArray();
            if (mode == LessonMode.Today)
            {
                // Move listening and its matching train word as a pair, within a vowel row.
                var pairs = Enumerable.Range(0, deck.Length - 1)
                    .Where(i => deck[i].Activity == Activity.Listen && deck[i + 1].Activity == Activity.Word)
                    .GroupBy(i => Array.IndexOf(LessonPlan.SyllableOrder, deck[i].Options[deck[i].Answer][0]) / 14);
                foreach (var group in pairs)
                {
                    var sounds = group.Select(i => deck[i]).OrderBy(_ => random.Next()).ToArray();
                    int n = 0;
                    foreach (int i in group)
                    {
                        var sound = deck[i] = sounds[n++];
                        char ch = sound.Options[sound.Answer][0];
                        var word = WordCatalog.PickForSyllable(ch, random.Next(), deck[i + 1].WordText.Length == 3);
                        int blank = word.Word.IndexOf(ch);
                        deck[i + 1] = LessonItem.WordBlank(word, blank < 0 ? random.Next(word.Length) : blank, random.Next(10000));
                    }
                }
            }
            else
            {
                // Keep guided practice before advanced exercises and additions before removals.
                deck = deck.GroupBy(item => (item.Difficulty, item.Activity == Activity.Remove,
                    item.Activity == Activity.WordBuild ? item.WordText.Length : 0,
                    (item.Fruit?.Quantity ?? 0) / 6))
                    .SelectMany(group => group.OrderBy(_ => random.Next())).ToArray();
            }

            var words = WordCatalog.All.OrderBy(_ => random.Next()).ToList();
            for (int i = 0; i < deck.Length; i++)
            {
                var item = deck[i];
                int key = random.Next(10000);
                WordEntry Take(int length = 0)
                {
                    int index = length == 0 ? 0 : words.FindIndex(w => w.Length == length);
                    var selected = words[index];
                    words.RemoveAt(index);
                    return selected;
                }
                if (mode == LessonMode.HangulPictures || item.Activity == Activity.PictureWord)
                    deck[i] = LessonItem.PictureToWord(Take(), key);
                else if (item.Activity == Activity.Listen)
                {
                    string answer = item.Options[item.Answer];
                    if (item.CardText != null)
                    {
                        var other = Enumerable.Range(0, 26).Select(EnglishLessons.Pair)
                            .Where(letter => letter != answer).OrderBy(_ => random.Next()).Take(2).ToArray();
                        deck[i] = LessonItem.LetterPair(item.Cue, item.CardText, answer, other[0], other[1]).RotateChoices(key);
                    }
                    else
                    {
                        int row = Array.IndexOf(LessonPlan.SyllableOrder, answer[0]) / 14;
                        var other = LessonPlan.SyllableOrder.Skip(row * 14).Take(14).Where(ch => ch != answer[0])
                            .OrderBy(_ => random.Next()).Take(2).ToArray();
                        deck[i] = LessonItem.Listen(item.Cue, 0, answer, other[0].ToString(), other[1].ToString()).RotateChoices(key);
                    }
                }
                else if (item.Activity == Activity.Word && mode == LessonMode.Review)
                {
                    var word = Take(item.WordText.Length);
                    deck[i] = LessonItem.WordBlank(word, random.Next(word.Length), key);
                }
                else if (item.Activity == Activity.WordToPicture)
                    deck[i] = LessonItem.WordPickPicture(Take(), key);
                else if (item.Activity == Activity.WordBuild)
                    deck[i] = LessonItem.BuildWord(Take(item.WordText.Length), key);
                else if (item.Activity == Activity.InitialSound)
                {
                    var pool = WordCatalog.WithInitialConsonant(item.Options[item.Answer][0]);
                    deck[i] = LessonItem.InitialConsonant(pool[random.Next(pool.Count)], key);
                }
                else if (item.Fruit != null)
                    deck[i] = LessonItem.Count(new FruitQuestion((FruitKind)random.Next(3), item.Fruit.Quantity,
                        item.Fruit.Choices.OrderBy(_ => random.Next()).ToArray()));
                else if (item.Activity is Activity.More or Activity.Fewer or Activity.Larger or Activity.Smaller)
                    deck[i] = key % 2 == 0 ? item : LessonItem.Compare(item.Activity, item.Right, item.Left);
                else
                    deck[i] = item.RotateChoices(key);
            }
            return deck;
        }

        private static LessonItem[] Train(Random random, int count)
        {
            int Tier(WordEntry w) => (w.Length - 2) * 2 + (w.Word.Any(ch => (ch - '가') % 28 != 0) ? 1 : 0);
            return WordCatalog.All.GroupBy(Tier).OrderBy(g => g.Key)
                .SelectMany(g => g.OrderBy(_ => random.Next()).Take(count / 4))
                .Select(w => LessonItem.WordBlank(w, Tier(w) == 0 ? 1 : random.Next(w.Length), random.Next(10000)))
                .ToArray();
        }
    }
}
