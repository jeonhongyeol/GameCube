namespace Taltalk.Core
{
    public sealed class CaregiverGate
    {
        private const double SecondsToRespond = 45;
        private int expected;
        private double deadline;
        private bool waiting;
        public bool IsAuthorized { get; private set; }

        public void Open(int answer, double now)
        {
            Lock();
            expected = answer;
            deadline = now + SecondsToRespond;
            waiting = true;
        }

        public bool IsWaiting(double now) => waiting && now < deadline;

        public bool Verify(int answer, double now)
        {
            bool accepted = IsWaiting(now) && answer == expected;
            Lock();
            IsAuthorized = accepted;
            return accepted;
        }

        public void Lock()
        {
            waiting = false;
            IsAuthorized = false;
        }
    }
}
