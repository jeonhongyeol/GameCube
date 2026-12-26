using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    // Paper-cut stage. All body parts share one UI mesh and a single playback clock.
    internal sealed class PigFamilyScene : MaskableGraphic
    {
        private static readonly int[] Skies = { 0xA0E2F5, 0xFFE6AD, 0x7ECFDB, 0xF7B991, 0x8190D1, 0xB2DBF0 };
        private static readonly int[] Land = { 0xA9D96A, 0xF8B876, 0xF8DE9B, 0xBDC971, 0x5776A1, 0xFAF7F0 };
        private const int Ink = 0x5D3942, Pink = 0xFFA995, Cream = 0xFFF9DE, Yellow = 0xFFD353;
        private int scene, beat;
        private float clock, speech;
        private bool still;
        private VertexHelper pen;
        private Vector2 origin, unit;

        internal void Pose(int set, int line, float time, float level, bool reduced)
        {
            if (still && reduced && beat == line && scene == set) return;
            scene = set;
            beat = line;
            clock = reduced ? 1f : time;
            speech = reduced ? 0 : level;
            still = reduced;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            pen = mesh;
            pen.Clear();
            var rect = rectTransform.rect;
            origin = rect.min;
            unit = new Vector2(rect.width / 1000, rect.height / 460);
            Box(0, 0, 1000, 460, Skies[scene]);
            if (scene == 1)
            {
                for (int i = 0; i < 10; i++) Box(100 * i, 0, 45, 460, 0xFFEFC6);
                Box(342, 170, 316, 266, Cream);
                Box(352, 180, 296, 246, 0x8AD5EA);
                Box(495, 180, 10, 246, Cream);
                Box(352, 296, 296, 10, Cream);
            }
            else
            {
                Oval(835, 365, 54, 54, scene == 4 ? Cream : Yellow);
                if (scene == 4) Oval(856, 381, 45, 45, Skies[scene]);
                for (int i = 0; i < 3; i++)
                {
                    float x = 105 + i * 300 + Mathf.Sin(clock * .42f + i) * 36;
                    float y = 371 + 26 * Mathf.Sin(i * 4);
                    Oval(x, y, 65, 15, Cream);
                    Oval(x - 23, y + 13, 27, 25, Cream);
                    Oval(x + 13, y + 11, 28, 21, Cream);
                }
                if (scene == 2)
                {
                    Box(0, 52, 1000, 155, 0x48BCD3);
                    for (int i = 0; i < 16; i++)
                        Oval(35 + i * 61, 160 + Mathf.Sin(clock * 3 + i) * 9, 19, 3, Cream);
                    for (int i = 0; i < 17; i++)
                        Oval(i * 62, 105 + Mathf.Sin(clock * 2 + i) * 5, 45, 13, Cream);
                }
                else
                {
                    Oval(260, 97, 332, 116, scene == 4 ? 0x6077AD : 0x82BCA3);
                    Oval(733, 92, 338, 108, scene == 4 ? 0x485F92 : 0x97C586);
                    for (int side = 58; side <= 942; side += 884)
                    {
                        Box(side - 11, 54, 22, 230, 0xA46549);
                        Oval(side, 266, 90, 105, scene == 3 ? 0xDB7457 : 0x4B9984);
                        Oval(side, 330, 70, 69, scene == 3 ? 0xF8AE58 : 0x70B583);
                        if (scene == 5) Oval(side, 375, 64, 26, 0xFAF7F0);
                    }
                }
            }
            Box(0, 0, 1000, 105, Land[scene]);
            for (int i = 0; i < 18; i++)
            {
                float x = 24 + i * 55;
                Oval(x, 19 + (i * 17 % 72), 13, 3, Cream);
                if ((scene == 0 || scene == 3) && i % 3 == 0)
                {
                    float stem = 46 + i * 11 % 32;
                    Box(x - 2, stem - 27, 4, 27, 0x568755);
                    for (int petal = 0; petal < 5; petal++)
                    {
                        float a = petal * 2 * Mathf.PI / 5 + .12f * Mathf.Sin(clock * 2 + i);
                        Oval(x + 9 * Mathf.Cos(a), stem + 9 * Mathf.Sin(a), 7, 7, i % 2 == 0 ? Cream : 0xFF968A);
                    }
                    Oval(x, stem, 6, 6, Yellow);
                }
                if (scene >= 3)
                {
                    float y = scene == 4 ? 315 + i * 29 % 135 : 448 - (i * 57 + clock * 36) % 425;
                    Oval(x + Mathf.Sin(clock + i) * 12, y, 5, scene == 3 ? 10 : 5, scene == 3 ? 0xE17848 : Cream);
                }
            }
            float walk = still ? 1 : Mathf.SmoothStep(0, 1, clock / .95f);
            Pig(207 - 134 * (1 - walk), 66, 1.08f, true, beat % 2 == 0);
            Pig(785 + 128 * (1 - walk), 58, .83f, false, beat % 2 == 1);
            if (beat > 0)
                for (int i = 0; i < 8; i++)
                {
                    float a = clock * .6f + i * Mathf.PI / 4;
                    float x = 500 + Mathf.Cos(a) * 149, y = 244 + Mathf.Sin(a) * 148;
                    float s = 6 + 4 * Mathf.Sin(clock * 4 + i);
                    Oval(x, y, s, 2, Cream);
                    Oval(x, y, 2, s, Cream);
                }
            pen = null;
        }

        private void Pig(float x, float ground, float scale, bool adult, bool speaking)
        {
            float dir = adult ? 1 : -1;
            float phase = clock * 4 + (adult ? 0 : 1.6f);
            float bounce = still ? 0 : Mathf.Abs(Mathf.Sin(phase)) * (beat == 3 ? 34 : speaking ? 12 : 5);
            float y = ground + bounce;
            float sx = scale * Mathf.Min(1.08f, unit.y / Mathf.Max(.01f, unit.x));
            int coat = adult ? 0x238A91 : 0xF89E32;
            void Dot(float dx, float dy, float w, float h, int tint) =>
                Oval(x + dir * dx * sx, y + dy * scale, w * sx, h * scale, tint);
            Oval(x, ground, 99 * sx, 14 * scale, 0x9B886E);
            for (int i = -1; i <= 1; i += 2)
            {
                float step = clock < 1 ? Mathf.Sin(phase * 2) * i * 9 : 0;
                Dot(i * 33, 35 + step, 11, 33, Ink);
                Dot(i * 33 + 6, 10 + step, 25, 12, Ink);
                Dot(i * 33 + 7, 14 + step, 20, 7, Cream);
            }
            Dot(0, 93, 76, 76, Ink);
            Dot(0, 93, 71, 71, coat);
            Dot(2, 78, 32, 24, adult ? 0x61BFAC : Yellow);
            Dot(2, 87, 6, 6, Cream);
            float wave = speaking ? 25 * Mathf.Sin(phase * 1.9f) : -22;
            for (int i = 0; i <= 9; i++)
                Dot(55 + i * 7, 95 + (wave + 17) * i / 9, 13, 13, i < 6 ? coat : Pink);
            Dot(124, 112 + wave, 17, 17, Ink);
            Dot(124, 112 + wave, 13, 13, Pink);
            Dot(-66, 85, 17, 30, Pink);
            for (int i = -1; i <= 1; i += 2)
            {
                Dot(i * 72, 257, 33, 44, Ink);
                Dot(i * 72, 257, 28, 39, Pink);
                Dot(i * 72, 257, 15, 24, 0xE67476);
            }
            Dot(0, 199, 109, 88, Ink);
            Dot(0, 199, 104, 83, Pink);
            if (adult)
            {
                Dot(-8, 279, 73, 16, 0x24747F);
                Dot(-13, 288, 50, 23, 0x39A8A5);
                Dot(-13, 310, 13, 12, Yellow);
            }
            else
            {
                Dot(-57, 278, 22, 22, Yellow);
                Dot(-29, 279, 22, 22, Yellow);
                Dot(-43, 278, 13, 13, 0xDF694B);
            }
            bool blink = !still && (clock + (adult ? .6f : 0)) % 3.2f < .14f;
            for (int i = -1; i <= 1; i += 2)
            {
                Dot(16 + i * 42, 224, 10, blink ? 2 : 14, Ink);
                if (!blink) Dot(19 + i * 42, 230, 3.5f, 4, Cream);
                Dot(13 + i * 66, 181, 16, 10, 0xF58279);
            }
            Dot(22, 186, 38, 25, Ink);
            Dot(22, 186, 34, 21, 0xFF828D);
            Dot(10, 186, 5, 9, Ink);
            Dot(34, 186, 5, 9, Ink);
            for (int i = -6; i <= 6; i++)
                Dot(18 + 3 * i, 144 + i * i * .23f, 3.4f, 3, Ink);
            if (speaking && speech > .14f)
            {
                Dot(18, 146, 16, 4 + 9 * speech, Ink);
                Dot(18, 146 - 6 * speech, 9, 4 * speech, 0xF47075);
            }
        }

        private void Point(float x, float y, int rgb) =>
            pen.AddVert(origin + Vector2.Scale(new Vector2(x, y), unit),
                new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255), Vector2.zero);

        private void Box(float x, float y, float w, float h, int rgb)
        {
            int n = pen.currentVertCount;
            Point(x, y, rgb); Point(x, y + h, rgb); Point(x + w, y + h, rgb); Point(x + w, y, rgb);
            pen.AddTriangle(n, n + 1, n + 2);
            pen.AddTriangle(n, n + 2, n + 3);
        }

        private void Oval(float x, float y, float w, float h, int rgb)
        {
            int n = pen.currentVertCount;
            int sides = w > 60 ? 36 : 16;
            Point(x, y, rgb);
            for (int i = 0; i < sides; i++)
            {
                float a = i * 2 * Mathf.PI / sides;
                Point(x + w * Mathf.Cos(a), y + h * Mathf.Sin(a), rgb);
            }
            for (int i = 0; i < sides; i++) pen.AddTriangle(n, n + 1 + (i + 1) % sides, n + 1 + i);
        }
    }
}
