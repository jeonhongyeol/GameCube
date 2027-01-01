using System;

namespace Taltalk.Core
{
    // Frame time adjusts only the offscreen 3D surface. Canvas text stays at display resolution.
    public sealed class StageRenderQuality
    {
        private float seconds, settling;
        private int frames, smoothWindows, level;

        public float Scale => level == 0 ? 1f : level == 1 ? .85f : .70f;

        public static bool RecommendHigh(int shortEdge, int memoryMb, int shaderLevel) =>
            shortEdge >= 1080 && memoryMb >= 6144 && shaderLevel >= 35;

        public void Advance(float delta)
        {
            if (!(delta > 0) || float.IsInfinity(delta)) return;
            if (delta > .15f)
            {
                ResetSample();
                return;
            }
            if (settling > 0)
            {
                settling -= delta;
                return;
            }

            seconds += delta;
            frames++;
            if (seconds < 1.2f) return;
            float average = seconds / frames;
            seconds = 0;
            frames = 0;

            if (average > 1f / 44f && level < 2)
            {
                level++;
                ResetSample();
            }
            else if (average < 1f / 55f && level > 0)
            {
                if (++smoothWindows < 4) return;
                level--;
                ResetSample();
            }
            else smoothWindows = 0;
        }

        public void ResetSample()
        {
            seconds = 0;
            frames = smoothWindows = 0;
            settling = .65f;
        }

        // Use pixel density of the output, independent of the physical device category.
        public static int WidthCap(int shortEdge, bool scenery, int memoryMb)
        {
            if (shortEdge < 1080 || memoryMb < 4096) return scenery ? 960 : 1600;
            return scenery ? 1536 : 2048;
        }

        public static int SurfaceWidth(int screenWidth, int cap, float scale)
        {
            int full = Math.Max(320, Math.Min(screenWidth, cap));
            return Math.Max(320, (int)(full * scale) / 8 * 8);
        }
    }
}
