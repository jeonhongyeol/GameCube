using Taltalk.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    public sealed partial class PracticeApp
    {
        private const string ReviewKey = "Taltalk.learning.reviewNeeds";

        private static ReviewHistory ReviewProfile() => new ReviewHistory(PlayerPrefs.GetString(ReviewKey, ""));

        private void CountRetry()
        {
            if (lesson == null || !AcceptingAnswer) return;
            stage?.Encourage();
            if (checkpoint.Retries < 3) checkpoint.Retries++;
        }

        private void RecordReview(Activity activity)
        {
            var profile = ReviewProfile();
            if (lessonMode == LessonMode.HangulPictures && activity == Activity.Listen)
                activity = Activity.PictureWord;
            profile.Record(activity, checkpoint.Retries, checkpoint.RequestedHelp);
            PlayerPrefs.SetString(ReviewKey, profile.Encode());
            checkpoint.Retries = 0;
            checkpoint.RequestedHelp = false;
        }

        private Button AddReviewOffer(float left, float bottom, float right, float top)
        {
            var saved = ReadCheckpoint(LessonMode.Review);
            bool continueReview = saved != null &&
                saved.Index >= 0 && saved.Index < LessonDeck.DealAdventure(LessonMode.Review, saved.DeckSeed, saved.Minutes, saved.Skill,
                    saved.ReviewFocus, challenge: saved.ReviewChallenge).Count;
            ReviewSkill? recommended = continueReview ? saved.ReviewFocus : ReviewProfile().Recommend(MathSkill);
            if (!recommended.HasValue) return null;

            string label = continueReview ? "복습 이어 하기" : ReviewName(recommended.Value) + " 복습";
            return WoodButton(label, left, bottom, right, top, Gold,
                () => OpenLesson(LessonMode.Review, !continueReview, recommended.Value), 25);
        }

        private static string ReviewName(ReviewSkill skill)
        {
            switch (ReviewProfile().LastChallenge(skill))
            {
                case Activity.Sequence: return "숫자 순서";
                case Activity.InitialSound: return "첫소리";
                case Activity.WordBuild: return "낱말 조립";
                case Activity.PictureWord: return "그림 보고 낱말 찾기";
                case Activity.WordToPicture: return "낱말 보고 그림 찾기";
                case Activity.EquationAdd: return "덧셈식";
                case Activity.EquationSub: return "뺄셈식";
            }
            switch (skill)
            {
                case ReviewSkill.Words: return "낱말";
                case ReviewSkill.Counting: return "과일 세기";
                case ReviewSkill.Operations: return "더하고 빼기";
                case ReviewSkill.Comparing: return "비교";
                case ReviewSkill.Writing: return "따라쓰기";
                default: return "소리 방울";
            }
        }
    }
}
