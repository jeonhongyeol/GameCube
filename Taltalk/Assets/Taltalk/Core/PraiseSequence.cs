namespace Taltalk.Core
{
    // Advance separately for each kind of success, even on alternating lesson types.
    public sealed class PraiseSequence
    {
        private static readonly string[] General = { "Good", "Nice", "PraiseFound", "PraiseGreat" };
        private static readonly string[] Writing = { "WritingPraise", "WritingShape", "WritingFinish" };
        private static readonly string[] Words = { "PraiseWord", "PraiseWordAgain" };
        private static readonly string[] Retry = { "PraiseRetry", "PraiseRetryAgain" };
        private int general, writing, words, retry;

        public string Next(Activity activity, bool retried = false, bool last = false)
        {
            if (retried) return Retry[retry++ % Retry.Length];
            if (last) return "Excellent";
            if (activity == Activity.Trace) return Writing[writing++ % Writing.Length];
            if (activity == Activity.Word || activity == Activity.WordBuild) return Words[words++ % Words.Length];
            return General[general++ % General.Length];
        }
    }
}
