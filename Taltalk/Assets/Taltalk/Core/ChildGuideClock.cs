namespace Taltalk.Core
{
    public sealed class ChildGuideClock
    {
        private readonly double firstDelay, repeatDelay;
        private double quietTime;
        private bool repeated;

        public ChildGuideClock(bool isMenu)
        {
            firstDelay = isMenu ? 12 : 7;
            repeatDelay = isMenu ? 18 : 12;
        }

        public void ObserveInput()
        {
            quietTime = 0;
            repeated = false;
        }

        public bool Advance(double seconds, bool quiet)
        {
            if (!quiet)
            {
                quietTime = 0;
                return false;
            }
            if (seconds <= 0) return false;
            quietTime += seconds;
            if (quietTime < (repeated ? repeatDelay : firstDelay)) return false;
            quietTime = 0;
            repeated = true;
            return true;
        }
    }
}
