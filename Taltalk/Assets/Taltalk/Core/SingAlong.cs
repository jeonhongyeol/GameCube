using System;

namespace Taltalk.Core
{
    public sealed class SingAlong
    {
        public const int Bars = 24, Scenes = 8, Passes = 2;
        public const float Beat = .625f, Bar = Beat * 4, Duration = Bars * Bar;
        public readonly string Key, Title;
        public readonly int Cover;
        public readonly string[] Tips = new string[Scenes];
        private readonly string[][] captions = new string[Scenes][];

        private SingAlong(string block)
        {
            var rows = block.Split('\n');
            var header = rows[0].Split('|');
            if (rows.Length != Scenes + 1 || header.Length != 5 || header[4].Length != Scenes)
                throw new FormatException("Expected eight song scenes and chords.");
            Key = header[0];
            Title = header[1];
            Cover = int.Parse(header[2]);
            for (int i = 0; i < Scenes; i++)
            {
                var fields = rows[i + 1].Split('|');
                var words = fields[0].Split(' ');
                if (fields.Length != 3 || words.Length < 3 || words.Length > 4 || fields[2].Length != words.Length)
                    throw new FormatException($"Expected a note for every word in {Key}, bar {i + 1}.");
                Tips[i] = fields[1];
                captions[i] = new string[words.Length];
                for (int j = 0; j < words.Length; j++)
                {
                    var plain = words[j];
                    words[j] = $"<color=#00665F><b>{plain}</b></color>";
                    captions[i][j] = string.Join(" ", words);
                    words[j] = plain;
                }
            }
        }

        public static SingAlong[] Parse(string text) => Array.ConvertAll(
            text.Trim().Replace("\r", "").Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries),
            block => new SingAlong(block));

        // Each bar is one line. In a three-word bar the last word lasts two beats.
        public static int Scene(int beat) => beat / 4 % Scenes;
        public string Caption(int beat)
        {
            var line = captions[Scene(beat)];
            return line[Math.Min(beat % 4, line.Length - 1)];
        }
    }
}
