using System;
using System.Collections.Generic;
using System.Globalization;

namespace Taltalk.Core
{
    public enum BookEffect { Jump, Splash, Pop, Giggle, Twinkle, Whoosh, Boing }

    public readonly struct StoryScene
    {
        public readonly float FaceX, FaceY, ObjectX, ObjectY;
        public readonly float FaceZoom;
        public readonly BookEffect Effect;

        internal StoryScene(string row)
        {
            var fields = row.Trim().Split(',');
            if (fields.Length != 5 || !Enum.TryParse(fields[4], true, out BookEffect effect) ||
                !Enum.IsDefined(typeof(BookEffect), effect)) throw new FormatException("Unknown story action.");
            Effect = effect;
            FaceX = Coordinate(fields[0]);
            FaceY = 1 - Coordinate(fields[1]);
            ObjectX = Coordinate(fields[2]);
            ObjectY = 1 - Coordinate(fields[3]);
            FaceZoom = Math.Min(.235f, Math.Min(SafeZoom(ObjectX, FaceX), SafeZoom(ObjectY, FaceY)));
        }

        // Reserve half the prop's edge clearance for its own movement.
        private static float SafeZoom(float target, float center)
        {
            float distance = Math.Abs(target - center);
            if (distance < .001f) return 1;
            return .5f * (target < center ? target : 1 - target) / distance;
        }

        private static float Coordinate(string value)
        {
            int percent = int.Parse(value, CultureInfo.InvariantCulture);
            if (percent < 1 || percent > 99) throw new FormatException("Target outside story page.");
            return percent / 100f;
        }
    }

    public readonly struct StoryLine
    {
        public readonly string Caption, Expression;
        public readonly float Start, End;
        public bool IsFocus => Expression != null;
        public string FindQuestion(string meaning) => Expression switch
        {
            "orange" when meaning == "오렌지" => "Can you find the orange?",
            "Bori" or "Dad" or "Grandma" or "Teddy" or "Earth" or "red" or "blue" or "yellow" or "green" or "orange" or "purple"
                => $"Can you find {Expression}?",
            _ => $"Can you find the {Expression}?"
        };

        public string KoreanQuestion()
        {
            if (!IsFocus) throw new InvalidOperationException("Expected a picture word.");
            int syllable = Expression[Expression.Length - 1] - '가';
            string particle = syllable >= 0 && syllable <= '힣' - '가' && syllable % 28 != 0 ? "을" : "를";
            return $"그림에서 <color=#00665F><b>{Expression}</b></color>{particle} 찾아볼까요?";
        }

        internal StoryLine(string caption)
        {
            Caption = caption;
            Expression = null;
            Start = End = 0;
        }

        internal StoryLine(string before, string expression, string after, string timing)
        {
            Expression = expression;
            Caption = before + "<color=#00665F><b>" + expression + "</b></color>" + after;
            var span = timing.Split(':');
            if (span.Length != 2) throw new FormatException("Missing expression timing.");
            Start = int.Parse(span[0], CultureInfo.InvariantCulture) / 1000f;
            End = int.Parse(span[1], CultureInfo.InvariantCulture) / 1000f;
            if (Start < 0 || Start >= End || End > 1) throw new FormatException("Invalid expression timing.");
        }
    }

    public sealed class ListeningStory
    {
        public const int Pages = 8, LinesPerPage = 4, Lines = Pages * LinesPerPage;
        public const float SecondsPerLine = 180f / Lines;
        public readonly string Key, Title, English;
        public readonly int Cover, Level;
        public readonly string SourceKey;
        private readonly int[] sourcePages;
        public int PageCount => sourcePages?.Length ?? Pages;
        public bool IsShort => sourcePages != null;
        public string AwardKey => "Taltalk.theater.star." + Key;

        internal ListeningStory(string key, string title, string english, int cover, int level, string sourceKey = null, params int[] pages)
        {
            Key = key;
            Title = title;
            English = english;
            Cover = cover;
            Level = level;
            SourceKey = sourceKey ?? key;
            sourcePages = sourceKey == null ? null : pages;
        }

        public static StoryScene[] ParseScenes(string marks)
        {
            var rows = marks.Trim().Split('\n');
            if (rows.Length != Pages) throw new FormatException("A story needs eight targets.");
            return Array.ConvertAll(rows, row => new StoryScene(row));
        }

        public int SourcePage(int page) => sourcePages == null ? page : sourcePages[page];
        public string Art(int page) => SourceKey + SourcePage(page).ToString(CultureInfo.InvariantCulture);

        public T[] SelectPages<T>(T[] source, int perPage)
        {
            if (sourcePages == null) return source;
            var sequence = new T[PageCount * perPage];
            for (int i = 0; i < PageCount; i++)
                Array.Copy(source, SourcePage(i) * perPage, sequence, i * perPage, perPage);
            return sequence;
        }
        public string Cue(int line) => "Book" + Art(line / LinesPerPage) +
            (line % LinesPerPage).ToString(CultureInfo.InvariantCulture);

        public static StoryLine[] Parse(string script, string timing)
        {
            var pages = script.Trim().Split('\n');
            var windows = timing.Trim().Split('\n');
            if (pages.Length != Pages || windows.Length != Pages) throw new FormatException("A story needs eight pages.");
            var result = new StoryLine[Lines];
            for (int page = 0; page < Pages; page++)
            {
                var lines = pages[page].Split('|');
                var spans = windows[page].Split('|');
                if (lines.Length != LinesPerPage || spans.Length != LinesPerPage)
                    throw new FormatException("Expected four lines per page.");
                for (int beat = 0; beat < LinesPerPage; beat++)
                {
                    string marked = lines[beat].Trim();
                    if (marked.Length == 0 || marked.Contains("<") || marked.Contains(">"))
                        throw new FormatException("Expected plain story text.");
                    if (beat % 2 == 1)
                    {
                        if (marked.Contains("*") || spans[beat].Trim() != "-")
                            throw new FormatException("Only the first and third lines introduce vocabulary.");
                        result[page * LinesPerPage + beat] = new StoryLine(marked);
                        continue;
                    }
                    var words = marked.Split('*');
                    if (words.Length != 3 || string.IsNullOrWhiteSpace(words[1]))
                        throw new FormatException("Mark one key expression: " + marked);
                    result[page * LinesPerPage + beat] = new StoryLine(words[0], words[1], words[2], spans[beat]);
                }
            }
            return result;
        }
    }

    public static class ListeningStories
    {
        public const int PerShelf = 9, FullBooksPerShelf = 6;
        public static readonly IReadOnlyList<string> Shelves = Array.AsReadOnly(new[]
        {
            "우리 하루", "자연·계절", "동물 친구", "마음·놀이", "탈것·직업"
        });
        private static readonly string[] LegacyOrder = { "Morning", "Park", "Rain", "Market", "Birthday", "Bedtime",
            "Train", "Beach", "Garden", "Library", "Baking", "Camping" };

        public static int Resume(string key, int legacy)
        {
            if (string.IsNullOrEmpty(key) && legacy >= 0 && legacy < LegacyOrder.Length) key = LegacyOrder[legacy];
            for (int i = 0; i < All.Count; i++)
                if (All[i].Key == key) return i;
            return 0;
        }

        public static readonly IReadOnlyList<ListeningStory> All = Array.AsReadOnly(new[]
        {
            new ListeningStory("Morning", "좋은 아침, 보리야", "Good Morning, Bori!", 0, 1),
            new ListeningStory("Market", "함께 장 보러 가요", "Let's Go Shopping", 2, 1),
            new ListeningStory("Birthday", "생일 축하해!", "Happy Birthday!", 5, 1),
            new ListeningStory("Bedtime", "잘 자, 보리야", "Good Night, Bori!", 6, 1),
            new ListeningStory("Library", "도서관에 가요", "At the Library", 3, 2),
            new ListeningStory("Baking", "쿠키를 구워요", "Let's Bake Cookies", 4, 2),
            new ListeningStory("MiniStretch", "보리의 아침 체조", "Stretch, Bori!", 1, 1, "Morning", 0, 1, 2, 3),
            new ListeningStory("MiniBreakfast", "팬케이크 아침", "Pancake Morning", 1, 1, "Morning", 3, 4, 5, 6),
            new ListeningStory("MiniTeddy", "테디는 어디 있지?", "Where Is Teddy?", 1, 1, "Bedtime", 2, 3, 4, 7),

            new ListeningStory("Rain", "비 오는 날", "A Rainy Day", 3, 1),
            new ListeningStory("Park", "공원에서 놀자", "At the Park", 2, 1),
            new ListeningStory("Seasons", "봄부터 겨울까지", "Four Seasons", 3, 1),
            new ListeningStory("Beach", "모래성을 쌓아요", "Our Sandcastle", 6, 2),
            new ListeningStory("Garden", "작은 콩을 심어요", "Little Bean Seeds", 4, 2),
            new ListeningStory("Camping", "별빛 캠핑", "Under the Stars", 5, 2),
            new ListeningStory("MiniRainboat", "빗물에 띄운 배", "A Boat in the Rain", 1, 1, "Rain", 4, 5, 6, 7),
            new ListeningStory("MiniBean", "콩이 자라요", "The Little Bean Grows", 1, 1, "Garden", 2, 3, 4, 5),
            new ListeningStory("MiniSlide", "미끄럼틀에서 출발!", "Ready, Set, Slide!", 1, 1, "Park", 0, 1, 2, 3),

            new ListeningStory("Farm", "농장 음악대", "The Noisy Farm", 1, 1),
            new ListeningStory("Zoo", "동물을 따라 해요", "At the Zoo", 3, 1),
            new ListeningStory("Puppy", "강아지 핍", "Hello, Pip!", 0, 1),
            new ListeningStory("Dino", "알에서 나온 공룡", "Hello, Dino!", 3, 1),
            new ListeningStory("Friends", "토끼와 공놀이", "A New Friend", 2, 2),
            new ListeningStory("Ocean", "바닷속 보물", "Under the Sea", 5, 2),
            new ListeningStory("MiniPip", "핍의 목욕 시간", "Pip Takes a Bath", 1, 1, "Puppy", 3, 4, 5, 6),
            new ListeningStory("MiniBunny", "토끼에게 공을 굴려요", "Roll the Ball, Bunny", 1, 1, "Friends", 0, 1, 2, 3),
            new ListeningStory("MiniFarm", "동물들의 아침 인사", "The Farm Says Hello", 1, 1, "Farm", 0, 1, 2, 3),

            new ListeningStory("Colors", "알록달록 물고기", "So Many Colors", 7, 1),
            new ListeningStory("Numbers", "간식을 세어 봐", "Count with Bori", 3, 1),
            new ListeningStory("Feelings", "보리의 마음", "How Do You Feel?", 0, 1),
            new ListeningStory("Family", "우리 가족 찰칵!", "A Family Photo", 5, 2),
            new ListeningStory("Halloween", "깜짝 할로윈", "Boo! Halloween!", 3, 2),
            new ListeningStory("Christmas", "크리스마스 선물", "Merry Christmas!", 1, 2),
            new ListeningStory("MiniColors", "물고기를 그려요", "Paint a Fish", 1, 1, "Colors", 0, 1, 5, 7),
            new ListeningStory("MiniSnacks", "간식 바구니", "The Snack Basket", 1, 1, "Numbers", 0, 1, 2, 3),
            new ListeningStory("MiniAcorn", "다람쥐의 도토리", "An Acorn for Squirrel", 1, 1, "Numbers", 4, 5, 6, 7),

            new ListeningStory("Bus", "오리와 버스 여행", "On the Bus", 0, 1),
            new ListeningStory("Train", "기차 타고 산으로", "A Train Ride", 2, 1),
            new ListeningStory("Firetruck", "출동! 소방차", "The Fire Truck", 1, 1),
            new ListeningStory("Balloon", "두둥실 열기구", "Up in the Sky", 0, 2),
            new ListeningStory("Jobs", "오늘은 무슨 일을 할까?", "Let's Pretend!", 3, 2),
            new ListeningStory("Space", "달나라 대모험", "To the Moon!", 5, 2),
            new ListeningStory("MiniTicket", "기차를 찾았어요!", "Here Comes the Train", 1, 1, "Train", 0, 1, 2, 3),
            new ListeningStory("MiniDuck", "오리는 어디로 갈까?", "Follow the Duck", 1, 1, "Bus", 4, 5, 6, 7),
            new ListeningStory("MiniSky", "하늘에서 본 친구들", "Friends in the Sky", 1, 1, "Balloon", 0, 1, 2, 3),
        });
    }
}
