using System;
using System.Globalization;
using System.Linq;

namespace Taltalk.Core
{
    public enum ReviewSkill { Sounds, Words, Counting, Operations, Comparing, Writing }

    public sealed class ReviewHistory
    {
        private const int MaximumNeed = 8;
        private readonly int[] scores = new int[6];
        private readonly Activity[] activities = new Activity[6];

        public ReviewHistory(string saved = "")
        {
            // Older saves contain just the six scores.
            string[] parts = (saved ?? "").Split('|');
            string[] values = parts[0].Split(',');
            string[] kinds = parts.Length > 1 ? parts[1].Split(',') : Array.Empty<string>();
            if (values.Length != scores.Length) return;
            for (int i = 0; i < values.Length; i++)
            {
                if (int.TryParse(values[i], NumberStyles.None, CultureInfo.InvariantCulture, out int score))
                    scores[i] = Math.Min(MaximumNeed, score);
                if (i < kinds.Length && Enum.TryParse(kinds[i], out Activity kind) &&
                    Enum.IsDefined(typeof(Activity), kind) && (int)FromActivity(kind) == i)
                    activities[i] = kind;
            }
        }

        public Activity LastChallenge(ReviewSkill skill) =>
            (uint)skill < activities.Length ? activities[(int)skill] : Activity.Listen;

        public void Record(Activity activity, int retries, bool requestedHelp)
        {
            var skill = FromActivity(activity);
            if (retries > 0 || requestedHelp) activities[(int)skill] = activity;
            Record(skill, retries, requestedHelp);
        }

        public void Record(ReviewSkill skill, int retries, bool requestedHelp)
        {
            int index = (int)skill;
            int effort = Math.Max(0, Math.Min(3, retries)) + (requestedHelp ? 1 : 0);
            scores[index] = effort == 0 ? Math.Max(0, scores[index] - 1) :
                Math.Min(MaximumNeed, scores[index] + effort);
        }

        public ReviewSkill? Recommend(int mathSkill)
        {
            int best = 0;
            ReviewSkill? recommendation = null;
            for (int i = 0; i < scores.Length; i++)
            {
                var skill = (ReviewSkill)i;
                if (scores[i] <= best || !Available(skill, mathSkill)) continue;
                best = scores[i];
                recommendation = skill;
            }
            return recommendation;
        }

        public static bool Available(ReviewSkill skill, int mathSkill) =>
            (skill != ReviewSkill.Operations || mathSkill >= 1) &&
            (skill != ReviewSkill.Comparing || mathSkill >= 2);

        public static ReviewSkill FromActivity(Activity activity)
        {
            switch (activity)
            {
                case Activity.Listen:
                case Activity.InitialSound:
                    return ReviewSkill.Sounds;
                case Activity.Word:
                case Activity.PictureWord:
                case Activity.WordToPicture:
                case Activity.WordBuild:
                    return ReviewSkill.Words;
                case Activity.Count:
                case Activity.Sequence:
                    return ReviewSkill.Counting;
                case Activity.Add:
                case Activity.Remove:
                case Activity.EquationAdd:
                case Activity.EquationSub:
                    return ReviewSkill.Operations;
                case Activity.Trace:
                    return ReviewSkill.Writing;
                default:
                    return ReviewSkill.Comparing;
            }
        }

        public string Encode() => string.Join(",", scores.Select(score => score.ToString(CultureInfo.InvariantCulture)))
            + "|" + string.Join(",", activities);
    }
}
