using System;

namespace Taltalk.Core
{
    public sealed class StudyClock
    {
        private const float IdleLimit = 25f;
        private float remaining;

        public void ObserveInput() => remaining = IdleLimit;

        public void Pause() => remaining = 0;

        public float Advance(float seconds)
        {
            if (seconds <= 0 || float.IsNaN(seconds)) return 0;
            float active = Math.Min(seconds, remaining);
            remaining -= active;
            return active;
        }
    }
}
