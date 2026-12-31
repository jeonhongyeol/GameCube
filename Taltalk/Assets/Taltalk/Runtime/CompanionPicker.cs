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
                float size = CurrentHub.Tablet ? 1.19f : 1.42f;
                stage.Companion(false, !ReduceMotion, .3035f, .481f, size, welcome: true, cheerHeight: .18f);
                stage.Companion(true, !ReduceMotion, .6965f, .481f, size, welcome: true, cheerHeight: .18f);
                stage.Decorate("Meadow", !ReduceMotion);
            }
            else
            {
                AnimatePortrait(CompanionFullPortrait(foxCard, false, .08f, .07f, .92f, .95f, "Mori"));
                AnimatePortrait(CompanionFullPortrait(pandaCard, true, .08f, .07f, .92f, .95f, "Panda"));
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
            var scene = Rect(card, "Habitat", .045f, .064f, .955f, .952f).gameObject.AddComponent<FittedArtwork>();
            scene.texture = SceneArt(panda ? "CreekClean" : "SunMeadow");
            scene.Fill = scene.Rounded = true;
            scene.raycastTarget = false;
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
            sound?.SetCompanion(panda);
            ShowHome();
            sound?.Prompt("CompanionJoin", "EnglishHomeGuide");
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

        private static RectTransform CompanionFullPortrait(Transform parent, bool panda,
            float left, float bottom, float right, float top, string objectName = "Story companion")
        {
            var texture = Resources.Load<Texture2D>("Taltalk/" + (panda ? "PandaWritingPortrait" : "MoriWritingPortrait"))
                ?? Resources.Load<Texture2D>("Taltalk/" + (panda ? "PandaPortrait" : "MoriPortrait"));
            if (texture == null) return null;
            var holder = Rect(parent, objectName, left, bottom, right, top);
            var shadow = Rect(holder, "Companion shadow", .20f, -.03f, .80f, .09f);
            shadow.gameObject.AddComponent<CompanionShadow>();
            var body = Rect(holder, "Portrait art", 0, 0, 1, 1);
            var image = body.gameObject.AddComponent<FittedArtwork>();
            image.texture = texture;
            image.VerticalAlignment = 0;
            image.raycastTarget = false;
            return body;
        }

        private CompanionReaction stageCompanion;

        private void ShowStageCompanion(bool aboveHint)
        {
            var portrait = CompanionFullPortrait(page, WithPanda, .016f, aboveHint ? .185f : .085f,
                .302f, .674f, WithPanda ? "Panda" : "Mori");
            stageCompanion = AnimatePortrait(portrait);
        }

        private void ShowStoryPortrait(float left, float bottom, float right, float top)
        {
            var portrait = CompanionFullPortrait(page, WithPanda, left, bottom, right, top, WithPanda ? "Panda" : "Mori");
            stageCompanion = AnimatePortrait(portrait);
        }

        private CompanionReaction AnimatePortrait(RectTransform portrait)
        {
            if (portrait == null || ReduceMotion) return null;
            var reaction = portrait.gameObject.AddComponent<CompanionReaction>();
            reaction.Voice = sound;
            var art = portrait.GetComponent<FittedArtwork>();
            if (art.texture.name.EndsWith("WritingPortrait"))
                reaction.Bind(art, art.texture.name == "PandaWritingPortrait");
            if (portrait.parent != null)
                reaction.Shadow = portrait.parent.Find("Companion shadow") as RectTransform;
            return reaction;
        }

        private void CelebrateStage()
        {
            if (ReduceMotion) return;
            stage?.Celebrate();
            stageCompanion?.Celebrate();
            storyEffects?.Burst(new Vector2(.43f, .61f));
        }
    }
}
