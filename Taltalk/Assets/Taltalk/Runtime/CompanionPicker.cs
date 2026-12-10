using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    public sealed partial class PracticeApp
    {
        private const string CompanionKey = "Taltalk.companion";
        private static bool ChoseCompanion => PlayerPrefs.GetInt(CompanionKey, -1) is 0 or 1;
        private static bool WithPanda => PlayerPrefs.GetInt(CompanionKey, 0) == 1;

        private void ShowCompanionPicker(bool firstVisit = false)
        {
            LeaveLesson();
            NewPage();
            SetBackdrop("Meadow");
            ReadMenu("GuideCompanion");
            backAction = firstVisit ? (System.Action)(() => JoinCompanion(false)) : ShowHome;
            StoryHeading("함께 갈 친구를 골라 봐!", .15f, .808f, .85f, .978f);
            var foxCard = CompanionCard(false, .155f, .452f);
            var pandaCard = CompanionCard(true, .548f, .845f);
            stage = ToyStage.Attach(page, sound, renderQuality, behindArtwork: false);
            if (stage != null)
            {
                stage.Companion(false, !ReduceMotion, .3035f, .475f, 1.95f);
                stage.Companion(true, !ReduceMotion, .6965f, .475f, 1.95f);
                stage.Decorate("Meadow", !ReduceMotion);
            }
            else
            {
                AnimatePortrait(CompanionPortrait(foxCard, false, .12f, .12f, .88f, .91f));
                AnimatePortrait(CompanionPortrait(pandaCard, true, .12f, .12f, .88f, .91f));
            }
            var firstFriend = WritingButton(page, "모리와 탐험", .174f, .174f, .433f, .301f,
                WritingTone.Honey, () => JoinCompanion(false), 34);
            WritingButton(page, "판다와 탐험", .567f, .174f, .826f, .301f,
                WritingTone.Aqua, () => JoinCompanion(true), 34);
            GuideToward((RectTransform)firstFriend.transform);
            if (firstVisit)
                WritingButton(page, "모리와 바로 시작", .352f, .036f, .648f, .135f, WritingTone.Ivory, () => JoinCompanion(false), 24);
            else
            {
                WritingButton(page, "뒤로", .025f, .855f, .144f, .973f, WritingTone.Ivory, ShowHome, 25, WritingIcon.Kind.Back);
                Plaque(WithPanda ? "지금 함께하는 친구 · 판다" : "지금 함께하는 친구 · 모리", 25, .341f, .035f, .659f, .135f);
            }
        }

        private RectTransform CompanionCard(bool panda, float left, float right)
        {
            var card = Rect(page, panda ? "판다 그림" : "모리 그림", left, .252f, right, .799f);
            var frame = card.gameObject.AddComponent<Image>();
            ApplyWritingFrame(frame, panda ? WritingTone.Aqua : WritingTone.Honey);
            var cardTarget = card.gameObject.AddComponent<Button>();
            cardTarget.targetGraphic = frame;
            cardTarget.onClick.AddListener(() => JoinCompanion(panda));
            AccessibilityName(cardTarget, panda ? "판다 선택" : "모리 선택");
            return card;
        }

        private void JoinCompanion(bool panda)
        {
            PlayerPrefs.SetInt(CompanionKey, panda ? 1 : 0);
            PlayerPrefs.Save();
            ShowHome();
        }

        private static RectTransform CompanionPortrait(Transform parent, bool panda, float left, float bottom, float right, float top)
        {
            var texture = Resources.Load<Texture2D>("Taltalk/" + (panda ? "PandaPortrait" : "MoriPortrait"));
            if (texture == null) return null;
            var slot = Rect(parent, "Companion portrait", left, bottom, right, top);
            var image = Rect(slot, "Portrait art", 0, 0, 1, 1).gameObject.AddComponent<FittedArtwork>();
            image.texture = texture;
            image.raycastTarget = false;
            return slot;
        }

        private CompanionReaction stageCompanion;

        private void ShowStageCompanion()
        {
            if (stage != null)
                stage.Companion(WithPanda, !ReduceMotion, y: .35f, size: 1.65f, cheerHeight: .68f);
            else
                ShowStoryPortrait(.045f, .18f, .281f, .53f);
        }

        private void ShowStoryPortrait(float left, float bottom, float right, float top)
        {
            var portrait = CompanionPortrait(page, WithPanda, left, bottom, right, top);
            stageCompanion = AnimatePortrait(portrait);
        }

        private CompanionReaction AnimatePortrait(RectTransform portrait) =>
            portrait != null && !ReduceMotion ? portrait.gameObject.AddComponent<CompanionReaction>() : null;

        private void CelebrateStage()
        {
            if (ReduceMotion) return;
            stage?.Celebrate();
            stageCompanion?.Celebrate();
            storyEffects?.Burst(new Vector2(.43f, .61f));
        }
    }
}
