using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Taltalk.Core
{
    public sealed class Glyph
    {
        public string Name { get; }
        public string SpokenName { get; }
        public string PromptCue => "Write" + AudioStem;
        public string NameCue => SpokenName == null ? null : "Name" + AudioStem;
        public string IntroCue => SpokenName != null && SpokenName != Name ? NameCue : PromptCue;
        public InkPoint[][][] Cells { get; }
        private string AudioStem { get; }

        public Glyph(string name, params InkPoint[][][] cells) : this(name, null, cells) { }

        internal Glyph(string name, string spokenName, params InkPoint[][][] cells)
        {
            Name = name;
            SpokenName = spokenName;
            Cells = cells;
            AudioStem = string.Concat(name.Select(AudioCode));
        }

        public string CellNameCue(int cell) => SpokenName != null && cell >= 0 && cell < Cells.Length
            ? Cells.Length == 1 ? NameCue : "Name" + AudioCode(Name[cell])
            : null;

        private static string AudioCode(char letter) => ((int)letter).ToString("X4", CultureInfo.InvariantCulture);
    }

    public static class GlyphCatalog
    {
        public const int LastWritingNumber = 99;
        public static readonly string[] Categories = { "자음", "모음", "글자", "숫자" };

        // The coordinates are tenths of a cell, with the start-to-end direction
        // encoded in the same path used for drawing and judging a stroke.
        private static InkPoint[] S(params double[] xy)
        {
            var points = new InkPoint[xy.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = new InkPoint(xy[2*i]/10, xy[2*i+1]/10);
            return points;
        }

        private static InkPoint[][] WithTopDash(double dashY, double barY, params InkPoint[][] body) =>
            new[] { S(3.5, dashY, 6.5, dashY), S(2.0, barY, 8.0, barY) }.Concat(body).ToArray();

        private static readonly Dictionary<char, InkPoint[][]> Forms = new Dictionary<char, InkPoint[][]>
        {
            ['ㄱ'] = new[] { S(2,3,8,3,8,8) },
            ['ㄴ'] = new[] { S(2,2,2,8,8,8) },
            ['ㄷ'] = new[] { S(2,2,8,2), S(2,2,2,8,8,8) },
            ['ㄹ'] = new[] { S(2,2,8,2,8,5), S(2,5,8,5), S(2,5,2,8,8,8) },
            ['ㅁ'] = new[] { S(2,2,2,8), S(2,2,8,2,8,8), S(2,8,8,8) },
            ['ㅂ'] = new[] { S(2,2,2,8), S(8,2,8,8), S(2,5,8,5), S(2,8,8,8) },
            ['ㅅ'] = new[] { S(5.4,2,4.6,4.1,4,5.4,2,8), S(4.6,4.1,8,8) },
            ['ㅇ'] = new[] { Oval(5,5,3,3) },
            ['ㅈ'] = new[] { S(2,2.8,8,2.8),
                Curve(5,2.8, 4.7,4.95,3.75,6.8,2,8.15), Curve(4.62,5.15, 5.65,6.65,6.75,7.55,8,8.15) },
            ['ㅊ'] = WithTopDash(1.9, 3.55,
                Curve(5,3.55, 4.65,5.35,3.70,7.0,2,8.25), Curve(4.58,5.55, 5.62,6.90,6.72,7.70,8,8.25)),
            ['ㅋ'] = new[] { S(2,2,8,2,8,8), S(2,5,8,5) },
            ['ㅌ'] = new[] { S(2,2,8,2), S(2,5,8,5), S(2,2,2,8,8,8) },
            ['ㅍ'] = new[] { S(2,2,8,2), S(3.5,2,3.5,8), S(6.5,2,6.5,8), S(2,8,8,8) },
            ['ㅎ'] = WithTopDash(1.75, 3.35, Oval(5,6.58,2.30,2.05)),
            ['ㅏ'] = new[] { S(4.2,1.8,4.2,8.2), S(4.2,5,6.4,5) },
            ['ㅑ'] = new[] { S(4.2,1.8,4.2,8.2), S(4.2,3.85,6.4,3.85), S(4.2,6.15,6.4,6.15) },
            ['ㅓ'] = new[] { S(3.6,5,5.8,5), S(5.8,1.8,5.8,8.2) },
            ['ㅕ'] = new[] { S(3.6,3.85,5.8,3.85), S(3.6,6.15,5.8,6.15), S(5.8,1.8,5.8,8.2) },
            ['ㅗ'] = new[] { S(5,3.7,5,5.9), S(1.8,5.9,8.2,5.9) },
            ['ㅛ'] = new[] { S(3.85,3.7,3.85,5.9), S(6.15,3.7,6.15,5.9), S(1.8,5.9,8.2,5.9) },
            ['ㅜ'] = new[] { S(1.8,4.1,8.2,4.1), S(5,4.1,5,6.3) },
            ['ㅠ'] = new[] { S(1.8,4.1,8.2,4.1), S(3.85,4.1,3.85,6.3), S(6.15,4.1,6.15,6.3) },
            ['ㅡ'] = new[] { S(1.8,5,8.2,5) },
            ['ㅣ'] = new[] { S(5,1.8,5,8.2) },
            ['0'] = new[] { Oval(5,5,2.25,3.1) },
            ['1'] = new[] { S(5,2,5,8) },
            ['2'] = new[] { Curve(2.95,3.25,
                3.45,1.38,7.32,1.35,7.13,3.52, 7.03,4.66,5.16,5.93,2.8,8)
                .Concat(S(7.44,8)).ToArray() },
            ['3'] = new[] { Curve(3,2.9,
                4.2,1.3,7.2,1.8,7,3.5, 7,4.5,6,5,4.8,5,
                6.4,5,7.3,5.6,7.2,6.8, 7.1,8.4,4.4,8.7,2.8,7.3) },
            ['4'] = new[] { S(5.35,1.95,2.55,6.23,7.65,6.23), S(6.27,3.11,6.27,8.08) },
            ['5'] = new[] { S(3.3,2,7.32,2), Curve(3.3,2,
                3.2,2.95,3.04,3.9,2.95,4.88, 4.72,4.12,7.17,4.55,7.19,6.4,
                7.25,8.32,4.3,8.75,2.82,7.29) },
            ['6'] = new[] { Curve(6.75,2.12,
                4.78,1.56,2.96,3.28,2.98,5.67, 3,7.22,3.73,8.11,5.14,8.11,
                6.65,8.11,7.24,7.12,7.18,6.14, 7.1,4.52,4.54,4.12,2.98,5.67) },
            ['7'] = new[] { S(2.8,2,7.2,2,4.1,8) },
            ['8'] = new[] { Curve(5,1.95,
                3.32,1.95,2.28,3.42,4.12,4.5, 5.1,5.16,7.35,5.72,7.18,6.96,
                7.04,8.03,5.73,8.14,5,8.14, 3.72,8.14,2.67,7.68,2.79,6.69,
                2.91,5.65,4.38,5.12,5.86,4.29, 7.25,3.39,6.79,1.95,5,1.95) },
            ['9'] = new[] { Curve(7.04,4.42,
                6.24,5.62,3.02,5.8,2.93,3.83, 2.68,1.45,6.67,1.15,6.98,3.43,
                7.47,5.87,6.2,7.86,3.75,8.08) },
        };

        private static InkPoint[] Oval(double x, double y, double w, double h)
        {
            const double k = .55228475;
            return Curve(x,y-h,
                x-w*k,y-h,x-w,y-h*k,x-w,y,
                x-w,y+h*k,x-w*k,y+h,x,y+h,
                x+w*k,y+h,x+w,y+h*k,x+w,y,
                x+w,y-h*k,x+w*k,y-h,x,y-h);
        }

        private static InkPoint[] Curve(double x, double y, params double[] controls)
        {
            var points = new InkPoint[1 + controls.Length / 6 * 8];
            points[0] = new InkPoint(x / 10, y / 10);
            int index = 1;
            for (int c = 0; c < controls.Length; c += 6)
            {
                InkPoint start = points[index - 1];
                var a = new InkPoint(controls[c] / 10, controls[c + 1] / 10);
                var b = new InkPoint(controls[c + 2] / 10, controls[c + 3] / 10);
                var end = new InkPoint(controls[c + 4] / 10, controls[c + 5] / 10);
                for (int step = 1; step <= 8; step++)
                {
                    double t = step / 8.0;
                    InkPoint left = InkPoint.Lerp(InkPoint.Lerp(start, a, t), InkPoint.Lerp(a, b, t), t);
                    InkPoint right = InkPoint.Lerp(InkPoint.Lerp(a, b, t), InkPoint.Lerp(b, end, t), t);
                    points[index++] = InkPoint.Lerp(left, right, t);
                }
            }
            return points;
        }

        private static InkPoint[][] Syllable(char initial, char vowel, bool horizontal = false)
        {
            InkPoint[][] Scale(char source, double x, double y, double w, double h) =>
                Forms[source].Select(stroke => stroke.Select(p => new InkPoint(x + p.X*w, y + p.Y*h)).ToArray()).ToArray();
            return horizontal
                ? Scale(initial, .11, .09, .78, .50).Concat(Scale(vowel, .08, .41, .84, .58)).ToArray()
                : Scale(initial, .03, .11, .54, .75).Concat(Scale(vowel, .47, .02, .54, .94)).ToArray();
        }

        private static Glyph[] Letters(string symbols, params string[] names) => symbols.Select((symbol, index) =>
            new Glyph(symbol.ToString(), names[index], Forms[symbol])).ToArray();

        private static readonly Glyph[][] Items =
        {
            Letters("ㄱㄴㄷㄹㅁㅂㅅㅇㅈㅊㅋㅌㅍㅎ", "기역", "니은", "디귿", "리을", "미음", "비읍", "시옷", "이응",
                "지읒", "치읓", "키읔", "티읕", "피읖", "히읗"),
            Letters("ㅏㅑㅓㅕㅗㅛㅜㅠㅡㅣ", "아", "야", "어", "여", "오", "요", "우", "유", "으", "이"),
            new[] {
                new Glyph("가", "가", Syllable('ㄱ','ㅏ')), new Glyph("나", "나", Syllable('ㄴ','ㅏ')),
                new Glyph("다", "다", Syllable('ㄷ','ㅏ')), new Glyph("고", "고", Syllable('ㄱ','ㅗ',true)),
                new Glyph("비", "비", Syllable('ㅂ','ㅣ')), new Glyph("나비", "나비", Syllable('ㄴ','ㅏ'), Syllable('ㅂ','ㅣ'))
            },
            Enumerable.Range(0, LastWritingNumber + 1).Select(x =>
            {
                string name = x.ToString(System.Globalization.CultureInfo.InvariantCulture);
                return new Glyph(name, name.Select(c => Forms[c]).ToArray());
            }).ToArray()
        };

        public static IReadOnlyList<Glyph> For(int category) => Items[category];
    }
}
