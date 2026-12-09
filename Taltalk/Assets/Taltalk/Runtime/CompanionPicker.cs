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
            backAction = firstVisit ? (System.Action)(() => JoinCompanion(false)) : ShowHome;
            Heading("함께 갈 친구를 골라 봐!", .13f, .77f, .87f, .95f);
            CompanionCard(false, .20f, .46f);
            CompanionCard(true, .54f, .80f);
            if (firstVisit)
                WoodButton("모리와 바로 시작", .32f, .07f, .68f, .19f, Cream, () => JoinCompanion(false), 25);
            else
                WoodButton("뒤로", .025f, .85f, .14f, .975f, Cream, ShowHome, 23);
        }

        private void CompanionCard(bool panda, float left, float right)
        {
            var card = Rect(page, panda ? "판다 그림" : "모리 그림", left, .34f, right, .75f);
            var frame = card.gameObject.AddComponent<Image>();
            frame.sprite = woodFrame;
            if (woodFrame != null) frame.type = Image.Type.Sliced;
            frame.color = panda ? Sky : Gold;
            frame.raycastTarget = false;
            CompanionPortrait(card, panda, .09f, .10f, .91f, .91f);
            WoodButton(panda ? "판다와 탐험" : "모리와 탐험", left, .21f, right, .37f,
                panda ? Sky : Gold, () => JoinCompanion(panda), 28);
        }

        private void JoinCompanion(bool panda)
        {
            PlayerPrefs.SetInt(CompanionKey, panda ? 1 : 0);
            PlayerPrefs.Save();
            ShowHome();
        }

        private static void CompanionPortrait(Transform parent, bool panda, float left, float bottom, float right, float top)
        {
            var texture = Resources.Load<Texture2D>("Taltalk/" + (panda ? "PandaPortrait" : "MoriPortrait"));
            if (texture == null) return;
            var slot = Rect(parent, "Companion portrait", left, bottom, right, top);
            var art = Rect(slot, "Portrait art", 0, 0, 1, 1);
            var image = art.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            var fit = art.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = (float)texture.width / texture.height;
        }
    }
}
