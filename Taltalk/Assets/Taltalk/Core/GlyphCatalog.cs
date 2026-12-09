using System.Collections.Generic;
using System.Linq;

namespace Taltalk.Core
{
    public sealed class Glyph
    {
        public string Name { get; }
        public InkPoint[][][] Cells { get; }
        public Glyph(string name, params InkPoint[][][] cells) { Name = name; Cells = cells; }
    }

    public static class GlyphCatalog
    {
        public const int Version = 1;
        public static readonly string[] Categories = { "자음", "모음", "글자", "숫자" };

        // Authoring units are tenths of a cell. Review these provisional handwritten
        // forms with a Hangul educator before publishing an educational release.
        private static InkPoint[] S(params double[] xy)
        {
            var points = new InkPoint[xy.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = new InkPoint(xy[2*i]/10, xy[2*i+1]/10);
            return points;
        }

        private static readonly Dictionary<char, InkPoint[][]> Forms = new Dictionary<char, InkPoint[][]>
        {
            ['ㄱ'] = new[] { S(2,3,8,3,8,8) },
            ['ㄴ'] = new[] { S(2,2,2,8,8,8) },
            ['ㄷ'] = new[] { S(2,2,8,2), S(2,2,2,8,8,8) },
            ['ㄹ'] = new[] { S(2,2,8,2,8,5), S(2,5,8,5), S(2,5,2,8,8,8) },
            ['ㅁ'] = new[] { S(2,2,2,8), S(2,2,8,2,8,8), S(2,8,8,8) },
            ['ㅂ'] = new[] { S(2,2,2,8), S(8,2,8,8), S(2,5,8,5), S(2,8,8,8) },
            ['ㅅ'] = new[] { S(5,2,4,5,2,8), S(4.6,4,8,8) },
            ['ㅇ'] = new[] { S(5,2,3,2.5,2,4,2,6,3.5,7.5,5,8,6.5,7.5,8,6,8,4,7,2.5,5,2) },
            ['ㅈ'] = new[] { S(2,2,8,2), S(5,2,4,5,2,8), S(4.6,4,8,8) },
            ['ㅊ'] = new[] { S(4,1.7,6,1.7), S(2,3,8,3), S(5,3,4,5.6,2,8), S(4.6,4.6,8,8) },
            ['ㅋ'] = new[] { S(2,2,8,2,8,8), S(2,5,8,5) },
            ['ㅌ'] = new[] { S(2,2,8,2), S(2,5,8,5), S(2,2,2,8,8,8) },
            ['ㅍ'] = new[] { S(2,2,8,2), S(3.5,2,3.5,8), S(6.5,2,6.5,8), S(2,8,8,8) },
            ['ㅎ'] = new[] { S(4,1.5,6,1.5), S(2,3,8,3), S(5,4.4,3.4,5,2.8,6.3,3.4,7.6,5,8.1,6.6,7.6,7.2,6.3,6.6,5,5,4.4) },
            ['ㅏ'] = new[] { S(4,2,4,8), S(4,5,8,5) },
            ['ㅑ'] = new[] { S(4,2,4,8), S(4,4,8,4), S(4,6,8,6) },
            ['ㅓ'] = new[] { S(2,5,6,5), S(6,2,6,8) },
            ['ㅕ'] = new[] { S(2,4,6,4), S(2,6,6,6), S(6,2,6,8) },
            ['ㅗ'] = new[] { S(5,2,5,6), S(2,6,8,6) },
            ['ㅛ'] = new[] { S(4,2,4,6), S(6,2,6,6), S(2,6,8,6) },
            ['ㅜ'] = new[] { S(2,4,8,4), S(5,4,5,8) },
            ['ㅠ'] = new[] { S(2,4,8,4), S(4,4,4,8), S(6,4,6,8) },
            ['ㅡ'] = new[] { S(2,5,8,5) },
            ['ㅣ'] = new[] { S(5,2,5,8) },
            ['0'] = new[] { S(5,2,3.5,2.5,2.8,4,2.8,6,3.5,7.5,5,8,6.5,7.5,7.2,6,7.2,4,6.5,2.5,5,2) },
            ['1'] = new[] { S(5,2,5,8) },
            ['2'] = new[] { S(3,3.4,3.5,2.5,5,2,6.8,2.6,7,3.8,6,5.2,3,8,7.3,8) },
            ['3'] = new[] { Three() },
            ['4'] = new[] { S(6,2,2.7,6,7.5,6), S(6,2,6,8) },
            ['5'] = new[] { S(3,2,3,5,5,4.7,6.8,5.4,7,6.8,6,8,4.5,8,3,7.2), S(3,2,7,2) },
            ['6'] = new[] { S(6.9,2,4.6,2.7,3.1,4.8,3,6.2,3.7,7.6,5,8,6.6,7.5,7,6.2,6.3,4.9,5,4.5,3.1,5.1) },
            ['7'] = new[] { S(2.8,2,7.2,2,4.1,8) },
            ['8'] = new[] { S(5,5,3.3,3.8,3.3,2.8,5,2,6.7,2.8,6.7,3.8,5,5,3.1,6.2,3.2,7.4,5,8,6.8,7.4,6.9,6.2,5,5) },
            ['9'] = new[] { S(6.9,4.8,5.4,5.5,4,5.3,3.1,4.3,3.1,3.2,4.1,2.2,5.7,2,6.8,2.9,7,4.5,6.3,6.5,4.3,8) },
        };

        private static InkPoint[] Three()
        {
            var points = new List<InkPoint> { new InkPoint(.30, .29) };
            Curve(new InkPoint(.42, .13), new InkPoint(.72, .18), new InkPoint(.70, .35));
            Curve(new InkPoint(.70, .45), new InkPoint(.60, .50), new InkPoint(.48, .50));
            Curve(new InkPoint(.64, .50), new InkPoint(.73, .56), new InkPoint(.72, .68));
            Curve(new InkPoint(.71, .84), new InkPoint(.44, .87), new InkPoint(.28, .73));
            return points.ToArray();

            void Curve(InkPoint a, InkPoint b, InkPoint end)
            {
                InkPoint start = points[points.Count - 1];
                for (int step = 1; step <= 8; step++)
                {
                    double t = step / 8.0, u = 1 - t;
                    points.Add(new InkPoint(u*u*u*start.X + 3*u*u*t*a.X + 3*u*t*t*b.X + t*t*t*end.X,
                        u*u*u*start.Y + 3*u*u*t*a.Y + 3*u*t*t*b.Y + t*t*t*end.Y));
                }
            }
        }

        private static InkPoint[][] Syllable(char initial, char vowel, bool horizontal = false)
        {
            InkPoint[][] Scale(char source, double x, double y, double w, double h) =>
                Forms[source].Select(stroke => stroke.Select(p => new InkPoint(x + p.X*w, y + p.Y*h)).ToArray()).ToArray();
            return horizontal
                ? Scale(initial, .11, .08, .78, .51).Concat(Scale(vowel, .08, .50, .84, .44)).ToArray()
                : Scale(initial, .03, .11, .54, .75).Concat(Scale(vowel, .49, .02, .48, .94)).ToArray();
        }

        private static readonly Glyph[][] Items =
        {
            "ㄱㄴㄷㄹㅁㅂㅅㅇㅈㅊㅋㅌㅍㅎ".Select(x => new Glyph(x.ToString(), Forms[x])).ToArray(),
            "ㅏㅑㅓㅕㅗㅛㅜㅠㅡㅣ".Select(x => new Glyph(x.ToString(), Forms[x])).ToArray(),
            new[] {
                new Glyph("가", Syllable('ㄱ','ㅏ')), new Glyph("나", Syllable('ㄴ','ㅏ')),
                new Glyph("다", Syllable('ㄷ','ㅏ')), new Glyph("고", Syllable('ㄱ','ㅗ',true)),
                new Glyph("비", Syllable('ㅂ','ㅣ')), new Glyph("나비", Syllable('ㄴ','ㅏ'), Syllable('ㅂ','ㅣ'))
            },
            Enumerable.Range(0,21).Select(x => new Glyph(x.ToString(), x.ToString().Select(c => Forms[c]).ToArray())).ToArray()
        };

        public static IReadOnlyList<Glyph> For(int category) => Items[category];
    }
}
