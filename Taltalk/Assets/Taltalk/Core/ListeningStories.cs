using System;
using System.Collections.Generic;
using System.Globalization;

namespace Taltalk.Core
{
    public readonly struct StoryLine
    {
        public readonly string Caption, Expression;
        public readonly float Start, End;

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
        public readonly int Cover;

        internal ListeningStory(string key, string title, string english, int cover)
        {
            Key = key;
            Title = title;
            English = english;
            Cover = cover;
        }

        public string Art(int page) => Key + page.ToString(CultureInfo.InvariantCulture);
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
                    var words = marked.Split('*');
                    if (words.Length != 3 || string.IsNullOrWhiteSpace(words[1]) ||
                        marked.Contains("<") || marked.Contains(">"))
                        throw new FormatException("Mark one key expression: " + marked);
                    result[page * LinesPerPage + beat] = new StoryLine(words[0], words[1], words[2], spans[beat]);
                }
            }
            return result;
        }
    }

    public static class ListeningStories
    {
        public static readonly IReadOnlyList<ListeningStory> All = Array.AsReadOnly(new[]
        {
            new ListeningStory("Morning", "좋은 아침, 보리야", "Good Morning, Bori!", 0),
            new ListeningStory("Park", "공원에서 놀자", "At the Park", 2),
            new ListeningStory("Rain", "비 오는 날", "A Rainy Day", 3),
            new ListeningStory("Market", "함께 장 보러 가요", "Let's Go Shopping", 2),
            new ListeningStory("Birthday", "생일 축하해!", "Happy Birthday!", 5),
            new ListeningStory("Bedtime", "잘 자, 보리야", "Good Night, Bori!", 6),
            new ListeningStory("Train", "기차 타고 산으로", "A Train Ride", 2),
            new ListeningStory("Beach", "모래성을 쌓아요", "Our Sandcastle", 6),
            new ListeningStory("Garden", "작은 콩을 심어요", "Little Bean Seeds", 4),
            new ListeningStory("Library", "도서관에 가요", "At the Library", 3),
            new ListeningStory("Baking", "쿠키를 구워요", "Let's Bake Cookies", 4),
            new ListeningStory("Camping", "별빛 캠핑", "Under the Stars", 5)
        });
    }
}
