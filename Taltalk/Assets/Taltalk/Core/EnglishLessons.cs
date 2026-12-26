using System;
using System.Collections.Generic;
using System.Linq;

namespace Taltalk.Core
{
    internal static class EnglishLessons
    {
        private static readonly (string Word, string Meaning)[] Extra =
        {
            ("bag", "가방"), ("scissors", "가위"), ("tree", "나무"), ("leaf", "나뭇잎"),
            ("banana", "바나나"), ("sea", "바다"), ("squirrel", "다람쥐"), ("ladder", "사다리"),
            ("radio", "라디오"), ("camera", "카메라"), ("gorilla", "고릴라"), ("koala", "코알라"),
            ("garlic", "마늘"), ("hippo", "하마"), ("pants", "바지"), ("basket", "바구니"),
            ("lion", "사자"), ("deer", "사슴"), ("candy", "사탕"), ("doctor", "의사"),
            ("baby", "아기"), ("piano", "피아노"), ("hat", "모자"), ("chair", "의자"),
            ("pizza", "피자"), ("potato", "감자"), ("box", "상자"), ("bike", "자전거"),
            ("car", "자동차"), ("lock", "자물쇠"), ("guitar", "기타"), ("camel", "낙타"),
            ("sofa", "소파"), ("onion", "양파"), ("heart", "하트"), ("spider", "거미"),
            ("mirror", "거울"), ("turtle", "거북이"), ("muffin", "머핀"), ("bus", "버스"),
            ("gift", "선물"), ("whale", "고래"), ("cat", "고양이"), ("donut", "도넛"),
            ("robot", "로봇"), ("boat", "보트"), ("duck", "오리"), ("orange", "오렌지"),
            ("elephant", "코끼리"), ("rabbit", "토끼"), ("tomato", "토마토"), ("grapes", "포도"),
            ("fork", "포크"), ("pumpkin", "호박"), ("tiger", "호랑이"), ("cloud", "구름"),
            ("rainbow", "무지개"), ("owl", "부엉이"), ("towel", "수건"), ("umbrella", "우산"),
            ("milk", "우유"), ("juice", "주스"), ("cookie", "쿠키"), ("giraffe", "기린"),
            ("penguin", "펭귄"), ("octopus", "문어"), ("bee", "꿀벌"), ("puppy", "강아지"),
            ("chick", "병아리"), ("monkey", "원숭이"), ("snail", "달팽이"), ("fish", "물고기"),
            ("parrot", "앵무새"), ("mango", "망고"), ("cherry", "체리"), ("lemon", "레몬"),
            ("peach", "복숭아"), ("corn", "옥수수"), ("carrot", "당근"), ("bread", "식빵"),
            ("cake", "케이크"), ("plane", "비행기"), ("taxi", "택시"), ("balloon", "풍선"),
            ("crown", "왕관"), ("clock", "시계"), ("key", "열쇠"), ("pencil", "연필"),
            ("bed", "침대"), ("soap", "비누"), ("plate", "접시"), ("spoon", "숟가락"),
            ("drum", "드럼"), ("tent", "텐트"), ("snowman", "눈사람"), ("rose", "장미"),
            ("sun", "태양"), ("moon", "달님"), ("earth", "지구"), ("eraser", "지우개")
        };

        private static readonly (string Word, string Cue, string Art, string Meaning)[] Original =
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
        internal static IReadOnlyList<LessonItem> Pictures { get; } = Array.AsReadOnly(Original.Select((item, i) =>
            LessonItem.EnglishPicture(item.Cue, item.Art, item.Meaning, item.Word,
                Original[(i + 2) % Original.Length].Word,
                Original[(i + 5) % Original.Length].Word).RotateChoices(i % 3)).ToArray());

        internal static IReadOnlyList<LessonItem> Deal(Random random)
        {
            var deck = Original.Concat(Extra.Select(pair => (Word: pair.Word,
                Cue: "EnglishWord" + char.ToUpperInvariant(pair.Word[0]) + pair.Word.Substring(1),
                Art: WordCatalog.ByWord(pair.Meaning).Cue, Meaning: pair.Meaning)))
                .OrderBy(_ => random.Next()).ToArray();
            return deck.Take(Pictures.Count).Select((item, i) =>
                LessonItem.EnglishPicture(item.Cue, item.Art, item.Meaning, item.Word,
                    deck[i + Pictures.Count].Word, deck[i + 2 * Pictures.Count].Word)
                    .RotateChoices(random.Next(3))).ToArray();
        }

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
