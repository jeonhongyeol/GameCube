using System;
using System.Collections.Generic;
using System.Linq;

namespace Taltalk.Core
{
    internal static class EnglishLessons
    {
        private static readonly (string Word, string Cue, string Art, string Meaning)[] Vocabulary =
        {
            ("apple", "EnglishWordApple", "Apple", "사과"),
            ("train", "EnglishWordTrain", "Train", "기차"),
            ("fox", "EnglishWordFox", "MoriPortrait", "여우"),
            ("pear", "EnglishWordPear", "Pear", "배"),
            ("panda", "EnglishWordPanda", "PandaPortrait", "판다"),
            ("rocket", "EnglishWordRocket", "StickerRocket", "로켓"),
            ("butterfly", "EnglishWordButterfly", "Butterfly", "나비"),
            ("strawberry", "EnglishWordStrawberry", "Strawberry", "딸기")
        };

        internal static IReadOnlyList<LessonItem> Lowercase { get; } = Alphabet(chooseLowercase: true);
        internal static IReadOnlyList<LessonItem> Uppercase { get; } = Alphabet(chooseLowercase: false);
        internal static IReadOnlyList<LessonItem> Pictures { get; } = Array.AsReadOnly(Vocabulary.Select((item, i) =>
            LessonItem.EnglishPicture(item.Cue, item.Art, item.Meaning, item.Word,
                Vocabulary[(i + 2) % Vocabulary.Length].Word,
                Vocabulary[(i + 5) % Vocabulary.Length].Word).RotateChoices(i % 3)).ToArray());

        private static IReadOnlyList<LessonItem> Alphabet(bool chooseLowercase)
        {
            char start = chooseLowercase ? 'a' : 'A';
            char visible = chooseLowercase ? 'A' : 'a';
            string Letter(int i) => ((char)(start + i % 26)).ToString();
            return Array.AsReadOnly(Enumerable.Range(0, 26).Select(i =>
                LessonItem.LetterPair("EnglishLetter" + (char)('A' + i), ((char)(visible + i)).ToString(),
                    Letter(i), Letter(i + 1), Letter(i + 5)).RotateChoices(i % 3)).ToArray());
        }
    }
}
