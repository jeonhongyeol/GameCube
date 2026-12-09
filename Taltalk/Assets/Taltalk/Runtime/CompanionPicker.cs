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
            AnimateScenery("Meadow");
            backAction = firstVisit ? (System.Action)(() => JoinCompanion(false)) : ShowHome;
            Heading("함께 갈 친구를 골라 봐!", .13f, .77f, .87f, .95f);
            var firstFriend = CompanionCard(false, .20f, .46f);
            GuideToward((RectTransform)firstFriend.transform);
            CompanionCard(true, .54f, .80f);
            if (firstVisit)
                WoodButton("모리와 바로 시작", .32f, .07f, .68f, .19f, Cream, () => JoinCompanion(false), 25);
            else
                WoodButton("뒤로", .025f, .85f, .14f, .975f, Cream, ShowHome, 23);
        }

        private Button CompanionCard(bool panda, float left, float right)
        {
            var card = Rect(page, panda ? "판다 그림" : "모리 그림", left, .34f, right, .75f);
            var frame = card.gameObject.AddComponent<Image>();
            ApplyWoodSurface(frame, panda ? Sky : Gold);
            var cardTarget = card.gameObject.AddComponent<Button>();
            cardTarget.targetGraphic = frame;
            cardTarget.onClick.AddListener(() => JoinCompanion(panda));
            var portrait = CompanionPortrait(card, panda, .09f, .10f, .91f, .91f);
            if (portrait != null && !ReduceMotion) portrait.gameObject.AddComponent<CompanionReaction>();
            return WoodButton(panda ? "판다와 탐험" : "모리와 탐험", left, .21f, right, .37f,
                panda ? Sky : Gold, () => JoinCompanion(panda), 28);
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
                stage.Companion(WithPanda, !ReduceMotion);
            else
                ShowStoryPortrait(.045f, .18f, .281f, .53f);
        }

        private void ShowStoryPortrait(float left, float bottom, float right, float top)
        {
            var portrait = CompanionPortrait(page, WithPanda, left, bottom, right, top);
            if (portrait != null && !ReduceMotion) stageCompanion = portrait.gameObject.AddComponent<CompanionReaction>();
        }

        private void CelebrateStage()
        {
            if (ReduceMotion) return;
            stage?.Celebrate();
            stageCompanion?.Celebrate();
        }
    }
}
