using System.Collections;
using System.Collections.Generic;
using Taltalk.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    public sealed partial class PracticeApp
    {
        private const string DollOwnedKey = "Taltalk.dolls.owned";
        private const string DollSpentKey = "Taltalk.dolls.spent";
        private DollBook dollBook;
        private bool clawBusy;
        private LessonMode clawReturnMode;
        private bool clawAfterStage;

        private DollBook Dolls()
        {
            EnsureDollCards();
            if (dollBook != null) return dollBook;
            dollBook = new DollBook();
            dollBook.Load(PlayerPrefs.GetString(DollOwnedKey, ""), PlayerPrefs.GetInt(DollSpentKey, 0));
            return dollBook;
        }

        private static void EnsureDollCards()
        {
            if (DollCatalog.Ready) return;
            var asset = Resources.Load<TextAsset>("Taltalk/DollCards");
            DollCards.Load(asset != null ? asset.text : "");
            var styles = Resources.Load<TextAsset>("Taltalk/PlushCollection");
            DollCatalog.Reload(styles != null ? styles.text : "");
        }

        private void SaveDolls()
        {
            var book = Dolls();
            PlayerPrefs.SetString(DollOwnedKey, book.EncodeOwned());
            PlayerPrefs.SetInt(DollSpentKey, book.SpentStars);
            PlayerPrefs.Save();
        }

        private int AvailableStars() => Dolls().AvailableStars(EarnedStars());

        private void ShowClawMachine() => ShowClawMachine(false);

        private Button Place(UiBox box, string caption, WritingTone tone, UnityEngine.Events.UnityAction action, int size,
            WritingIcon.Kind? icon = null, bool iconOnRight = false) =>
            WritingButton(page, caption, box.Left, box.Bottom, box.Right, box.Top, tone, action, size, icon, iconOnRight);

        private Text PlacePlaque(UiBox box, string text, int size, Color tint)
        {
            var label = Plaque(text, size, box.Left, box.Bottom, box.Right, box.Top);
            ApplyWoodSurface(label.transform.parent.GetComponent<Image>(), tint);
            return label;
        }

        private void ShowClawMachine(bool afterStage)
        {
            if (afterStage) clawReturnMode = lessonMode;
            LeaveLesson();
            clawAfterStage = afterStage;
            clawBusy = false;
            NewPage();
            SetBackdrop("Garden");
            ReadMenu(AvailableStars() > 0 ? "ClawGuide" : "ClawEmpty");

            int prize = Dolls().Choose(Random.Range(1, int.MaxValue));
            int slot = Random.Range(0, 3);
            float prizeX = .19f + slot * .16f;
            stage = ToyStage.Attach(page, sound, renderQuality, behindArtwork: false);
            ToyStage.Toy claw = null, winner = null;
            if (stage == null) DrawPastelMachine();
            else
            {
                stage.ShowCabinet();
                for (int i = 0; i < 3; i++)
                {
                    int id = (prize + (i - slot) * 37 + DollCatalog.Count) % DollCatalog.Count;
                    var toy = stage.ShowDoll(id, .19f + i*.16f, .404f, 1.18f);
                    if (i == slot) winner = toy;
                }
                claw = stage.ShowClaw(.35f, .612f);
            }
            StoryHeading("인형 뽑기", .28f, .842f, .62f, .989f);
            Place(ClawLayout.Machine[0], "홈", WritingTone.Ivory, ShowHome, 24, WritingIcon.Kind.Home);
            JourneyBadge(.150f, .86f, .268f, .975f);
            Place(ClawLayout.Machine[3], "인형 도감", WritingTone.Honey, () => ShowDollBook(0, 0), 22, WritingIcon.Kind.Book);

            var stars = PlacePlaque(ClawLayout.Machine[4], $"별 {AvailableStars()}개", 26, Gold);
            var owned = PlacePlaque(ClawLayout.Machine[5], $"모은 인형 {Dolls().OwnedCount} / {DollCatalog.Count}", 20, Cream);
            var hint = PlacePlaque(ClawLayout.Machine[6], AvailableStars() > 0 ? "별 1개로 한 번 뽑아요" : "모험을 끝내면 별을 받아요", 20, Cream);

            var prizeWindow = Rect(page, "Prize window", ClawLayout.Machine[13].Left, ClawLayout.Machine[13].Bottom,
                ClawLayout.Machine[13].Right, ClawLayout.Machine[13].Top);
            var prizeBack = prizeWindow.gameObject.AddComponent<Image>();
            prizeBack.color = new Color32(255, 214, 168, 255);
            prizeBack.raycastTarget = false;
            Paint(prizeWindow, "Prize glass", .08f, .22f, .92f, .92f, new Color32(255, 246, 220, 255));
            var prizeIcon = Rect(prizeWindow, "Prize icon", .16f, .28f, .84f, .88f).gameObject.AddComponent<RawImage>();
            prizeIcon.raycastTarget = false;
            prizeIcon.enabled = false;
            var mystery = Paint(prizeWindow, "Mystery square", .18f, .28f, .82f, .88f, new Color32(255, 214, 96, 255));
            var mysteryMark = Label(mystery.transform, "?", 42, .08f, .08f, .92f, .92f, Color.clear);
            mystery.gameObject.SetActive(false);
            var prizeMark = Label(prizeWindow, "PRIZE", 18, .08f, .02f, .92f, .22f, Color.clear);

            prizeWindow.gameObject.SetActive(stage == null);
            Button stop = null;
            var pull = Place(ClawLayout.Machine[7], "뽑기", WritingTone.Leaf, () =>
            {
                if (clawBusy)
                {
                    sound.Prompt("ClawBusy");
                    return;
                }
                if (!Dolls().TrySpend(EarnedStars()))
                {
                    hint.text = "별이 모자라요";
                    sound.Prompt("ClawEmpty");
                    return;
                }
                bool fresh = !Dolls().Owns(prize);
                Dolls().Award(prize);
                SaveDolls();
                stars.text = $"별 {AvailableStars()}개";
                owned.text = $"모은 인형 {Dolls().OwnedCount} / {DollCatalog.Count}";
                if (stop != null && (stage == null || !ReduceMotion)) stop.gameObject.SetActive(true);
                if (claw != null)
                    StartCoroutine(LiftPrize(page, claw, winner, prizeX, prize, fresh));
                else StartCoroutine(SpinPrize(page, prizeIcon, prizeMark, mystery, mysteryMark, prizeBack, prize, fresh));
            }, 28, WritingIcon.Kind.Star, true);
            HighlightContinue(pull);
            GuideToward((RectTransform)pull.transform);

            stop = Place(ClawLayout.Machine[8], "STOP", WritingTone.Honey, () =>
            {
                if (clawBusy) clawStop = true;
            }, 26);
            stop.gameObject.SetActive(false);

            if (afterStage)
            {
                var done = PlacePlaque(ClawLayout.Machine[10], WorldTitle(clawReturnMode) + " 완료!", 24, Gold);
                done.fontStyle = FontStyle.Bold;
                Place(ClawLayout.Machine[9], "그만", WritingTone.Ivory, ShowHome, 24);
                var next = NextChapter();
                if (next.HasValue)
                    Place(ClawLayout.Machine[11], "다음 탐험", WritingTone.Honey, () => OpenLesson(next.Value), 22, WritingIcon.Kind.Next, true);
            }
            else Place(ClawLayout.Machine[9], "그만", WritingTone.Ivory, ShowHome, 24);
        }

        private bool clawStop;

        private IEnumerator LiftPrize(RectTransform host, ToyStage.Toy claw, ToyStage.Toy winner,
            float prizeX, int prize, bool fresh)
        {
            clawBusy = true;
            clawStop = false;
            float x = .35f;
            for (float t = 0; page == host && !clawStop && t < 2.3f && !ReduceMotion; t += Time.unscaledDeltaTime)
            {
                x = .35f + .18f * Mathf.Sin(t * 3);
                stage.MoveToy(claw, x, .612f, -.8f);
                yield return null;
            }
            for (float t = 0; page == host && t < 1.6f && !ReduceMotion; t += Time.unscaledDeltaTime)
            {
                float descend = Mathf.SmoothStep(0, 1, (t-.42f)/.4f);
                float raise = Mathf.SmoothStep(0, 1, (t-1)/.48f);
                stage.MoveToy(claw, Mathf.SmoothStep(x, prizeX, t/.42f), .612f-.124f*descend+.13f*raise, -.8f);
                stage.OpenClaw(claw, 1-Mathf.SmoothStep(0, 1, (t-.8f)/.2f));
                stage.MoveToy(winner, prizeX, .404f+.13f*raise);
                yield return null;
            }
            if (page != host) yield break;
            clawBusy = false;
            ShowPrizePopup(prize, fresh);
        }

        private void DrawPastelMachine()
        {
            Paint(page, "Cabinet shadow", .168f, .038f, .648f, .848f, new Color32(168, 132, 196, 90));
            Paint(page, "Cabinet frame", .16f, .05f, .64f, .86f, new Color32(214, 176, 230, 255));
            Paint(page, "Machine body", .175f, .065f, .605f, .845f, new Color32(168, 226, 220, 255));
            Paint(page, "Machine side", .605f, .065f, .628f, .845f, new Color32(232, 176, 214, 255));
            var sign = ClawLayout.Machine[14];
            Paint(page, "Sign rim", sign.Left - .012f, sign.Bottom - .012f, sign.Right + .012f, sign.Top + .008f, new Color32(255, 156, 196, 255));
            Paint(page, "Machine sign", sign.Left, sign.Bottom, sign.Right, sign.Top, new Color32(186, 236, 230, 255));
            Label(page, "인형 뽑기", 26, sign.Left + .02f, sign.Bottom + .018f, sign.Right - .09f, sign.Top - .012f, Color.clear).fontStyle = FontStyle.Bold;
            Paint(page, "Bear ear L", .515f, .812f, .538f, .838f, new Color32(214, 164, 112, 255));
            Paint(page, "Bear ear R", .562f, .812f, .585f, .838f, new Color32(214, 164, 112, 255));
            Paint(page, "Bear badge", .522f, .758f, .578f, .822f, new Color32(232, 184, 128, 255));
            for (int i = 0; i < 8; i++)
            {
                float x = .215f + i * .042f;
                Paint(page, "Sign light " + i, x, .746f, x + .016f, .760f, i % 2 == 0 ? new Color32(255, 236, 140, 255) : Color.white);
            }
            var glass = ClawLayout.Machine[12];
            Paint(page, "Glass frame", glass.Left - .012f, glass.Bottom - .012f, glass.Right + .012f, glass.Top + .012f, new Color32(196, 150, 220, 255));
            Paint(page, "Glass", glass.Left, glass.Bottom, glass.Right, glass.Top, new Color32(232, 246, 255, 235));
            Paint(page, "Glass shine", glass.Left + .02f, glass.Top - .06f, glass.Left + .08f, glass.Top - .02f, new Color32(255, 255, 255, 120));
            int[] shown = CabinetDolls();
            for (int i = 0; i < shown.Length; i++)
            {
                float left = glass.Left + .03f + (i % 3) * .12f;
                float bottom = glass.Bottom + .03f + (i / 3) * .13f;
                var icon = Rect(page, "Glass doll " + i, left, bottom, left + .11f, bottom + .12f).gameObject.AddComponent<RawImage>();
                icon.texture = DollArt.Load(shown[i]);
                icon.raycastTarget = false;
            }
            Paint(page, "Control deck", .188f, .292f, .612f, .422f, new Color32(255, 176, 206, 255));
            Paint(page, "Deck lip", .188f, .292f, .612f, .312f, new Color32(168, 226, 220, 255));
            Paint(page, "Joystick base", .168f, .318f, .198f, .348f, new Color32(90, 78, 96, 255));
            Paint(page, "Joystick", .174f, .338f, .192f, .392f, new Color32(220, 72, 88, 255));
            Paint(page, "Prize rim", .285f, .062f, .515f, .292f, new Color32(255, 156, 196, 255));
        }

        private Image Paint(Transform parent, string name, float l, float b, float r, float t, Color color)
        {
            var image = Rect(parent, name, l, b, r, t).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private int[] CabinetDolls()
        {
            var ids = new int[6];
            int seed = Dolls().OwnedCount * 17 + Dolls().SpentStars * 3 + 11;
            for (int i = 0; i < ids.Length; i++) ids[i] = (seed + i * 37) % DollCatalog.Count;
            return ids;
        }

        private IEnumerator SpinPrize(RectTransform host, RawImage prizeIcon, Text prizeMark, Image mystery, Text mysteryMark, Image prizeBack, int prize, bool fresh)
        {
            clawBusy = true;
            clawStop = false;
            prizeIcon.enabled = true;
            mystery.gameObject.SetActive(false);
            prizeMark.text = "STOP을 눌러요";
            float wait = ReduceMotion ? .2f : .07f;
            while (!clawStop && page == host)
            {
                prizeIcon.texture = DollArt.Load(Random.Range(0, DollCatalog.Count));
                yield return new WaitForSecondsRealtime(wait);
            }
            if (page != host) yield break;
            prizeIcon.enabled = false;
            mystery.gameObject.SetActive(true);
            prizeMark.text = "?";
            var box = mystery.rectTransform;
            float shake = ReduceMotion ? .35f : 1.1f;
            for (float t = 0; t < shake && page == host; t += Time.unscaledDeltaTime)
            {
                float wobble = ReduceMotion ? 0f : Mathf.Sin(t * 28f) * 10f;
                box.localRotation = Quaternion.Euler(0, 0, wobble);
                float glow = Mathf.PingPong(t * 4f, 1f);
                mystery.color = Color.Lerp(new Color32(255, 214, 80, 255), Color.white, glow);
                mysteryMark.color = Color.Lerp(Ink, new Color32(255, 120, 64, 255), glow);
                prizeBack.color = Color.Lerp(new Color32(255, 214, 168, 255), new Color32(255, 236, 160, 255), glow);
                yield return null;
            }
            box.localRotation = Quaternion.identity;
            mysteryMark.color = Ink;
            if (page == host) ShowPrizePopup(prize, fresh);
            clawBusy = false;
        }

        private void RevealDoll(int prize, bool fresh) => ShowPrizePopup(prize, fresh);

        private void ShowPrizePopup(int id, bool fresh)
        {
            EnsureDollCards();
            var look = DollCatalog.Get(id);
            var card = look.Card;
            NewPage();
            SetBackdrop("Garden");
            var overlay = page.gameObject.AddComponent<Canvas>();
            overlay.overrideSorting = true;
            overlay.sortingOrder = 120;
            page.gameObject.AddComponent<GraphicRaycaster>();
            var blocker = Paint(page, "Prize popup blocker", 0, 0, 1, 1, new Color32(42, 28, 48, 220));
            blocker.raycastTarget = true;

            stage = ToyStage.Attach(page, sound, renderQuality, behindArtwork: false);
            if (stage != null) DisplayPrize(id, .268f, .52f, 2.36f, .04f, .48f);
            else
            {
                var portrait = Rect(page, "Prize portrait", .04f, .22f, .48f, .84f);
                var doll = Rect(portrait, "Won doll", 0, 0, 1, 1).gameObject.AddComponent<RawImage>();
                doll.texture = DollArt.Load(id);
                doll.raycastTarget = false;
                FitDollIcon(doll);
            }

            var frame = Rect(page, "Prize card", ClawLayout.PrizePopup[1].Left, ClawLayout.PrizePopup[1].Bottom,
                ClawLayout.PrizePopup[1].Right, ClawLayout.PrizePopup[1].Top);
            var border = frame.gameObject.AddComponent<Image>();
            border.color = GradeColor(look.Rarity);
            border.raycastTarget = false;
            var face = Rect(frame, "Card face", .04f, .04f, .96f, .96f);
            Paint(face, "Card paper", 0, 0, 1, 1, new Color32(255, 248, 232, 255));
            var back = Rect(frame, "Card back", .04f, .04f, .96f, .96f);
            Paint(back, "Card back paint", 0, 0, 1, 1, GradeColor(look.Rarity));
            Label(back, "인형 카드", 28, .10f, .42f, .90f, .62f, Color.clear).fontStyle = FontStyle.Bold;
            Label(face, "No. " + (id + 1).ToString("000"), 18, .06f, .88f, .42f, .97f, Color.clear);
            Label(face, look.RarityName, 22, .58f, .88f, .94f, .97f, Color.clear).fontStyle = FontStyle.Bold;
            Label(face, card.Name, 30, .08f, .70f, .92f, .86f, Color.clear).fontStyle = FontStyle.Bold;
            Label(face, fresh ? "새 인형!" : "또 만났어요!", 18, .08f, .62f, .92f, .70f, Color.clear);
            Label(face, "좋아하는 것  " + card.Likes, 16, .08f, .50f, .92f, .60f, Color.clear);
            Label(face, "특기  " + card.Skill, 16, .08f, .40f, .92f, .50f, Color.clear);
            Label(face, "성격  " + card.Personality, 16, .08f, .30f, .92f, .40f, Color.clear);
            Label(face, card.Intro, 15, .08f, .04f, .92f, .30f, Color.clear);
            if (look.Rarity >= 4)
            {
                Label(face, "★", 22, .04f, .74f, .16f, .86f, Color.clear);
                Label(face, "★", 20, .84f, .66f, .96f, .78f, Color.clear);
            }
            var flip = frame.gameObject.AddComponent<DollCardFlip>();
            flip.Face = face.gameObject;
            flip.Back = back.gameObject;
            flip.Play = !ReduceMotion;
            if (!flip.Play)
            {
                face.gameObject.SetActive(true);
                back.gameObject.SetActive(false);
            }

            sound.Prompt(fresh ? "ClawWon" : "ClawAgain");
            Place(ClawLayout.PrizePopup[2], "돌려 보기", WritingTone.Leaf, () => ShowDollTurn(id, true, 0, 0), 22, WritingIcon.Kind.Star);
            Place(ClawLayout.PrizePopup[3], "컬렉션 보기", WritingTone.Aqua, () => ShowDollBook(0, 0), 22, WritingIcon.Kind.Book);
            Place(ClawLayout.PrizePopup[4], "닫기", WritingTone.Ivory, () => ShowClawMachine(clawAfterStage), 22);
            blocker.transform.SetAsFirstSibling();
        }

        private void ShowPrizeCard(int id, bool fresh, bool fromPull, int pageIndex, int filter)
        {
            EnsureDollCards();
            var look = DollCatalog.Get(id);
            var card = look.Card;
            NewPage();
            SetBackdrop("Garden");
            StoryHeading(fromPull ? (fresh ? "새 인형 카드!" : "또 만난 카드!") : "인형 카드", .28f, .842f, .72f, .989f);
            Place(ClawLayout.PrizeCard[0], "홈", WritingTone.Ivory, ShowHome, 24, WritingIcon.Kind.Home);

            var frame = Rect(page, "Prize card", ClawLayout.PrizeCard[2].Left, ClawLayout.PrizeCard[2].Bottom,
                ClawLayout.PrizeCard[2].Right, ClawLayout.PrizeCard[2].Top);
            var border = frame.gameObject.AddComponent<Image>();
            border.color = GradeColor(look.Rarity);
            var face = Rect(frame, "Card face", .03f, .03f, .97f, .97f);
            var paper = face.gameObject.AddComponent<Image>();
            paper.color = new Color32(255, 248, 232, 255);
            paper.raycastTarget = false;

            var back = Rect(frame, "Card back", .03f, .03f, .97f, .97f);
            var backImage = back.gameObject.AddComponent<Image>();
            backImage.color = GradeColor(look.Rarity);
            backImage.raycastTarget = false;
            Label(back, "인형 카드", 28, .10f, .42f, .90f, .62f, Color.clear).fontStyle = FontStyle.Bold;

            Label(face, "No. " + (id + 1).ToString("000"), 18, .06f, .88f, .40f, .97f, Color.clear);
            var badge = Label(face, look.RarityName, 20, .62f, .88f, .94f, .97f, Color.clear);
            badge.fontStyle = FontStyle.Bold;
            var portrait = Rect(face, "Card portrait", .22f, .52f, .78f, .87f);
            var icon = Rect(portrait, "Card icon", 0, 0, 1, 1).gameObject.AddComponent<RawImage>();
            icon.texture = DollArt.Load(id);
            icon.raycastTarget = false;
            FitDollIcon(icon);
            var name = Label(face, card.Name, 28, .08f, .42f, .92f, .52f, Color.clear);
            name.fontStyle = FontStyle.Bold;
            Label(face, "좋아하는 것  " + card.Likes, 16, .08f, .34f, .92f, .42f, Color.clear);
            Label(face, "특기  " + card.Skill, 16, .08f, .27f, .92f, .34f, Color.clear);
            Label(face, "성격  " + card.Personality, 16, .08f, .20f, .92f, .27f, Color.clear);
            Label(face, card.Intro, 15, .08f, .04f, .92f, .20f, Color.clear);

            if (look.Rarity >= 4)
            {
                Label(face, "★", 22, .04f, .70f, .16f, .82f, Color.clear);
                Label(face, "★", 20, .84f, .62f, .96f, .74f, Color.clear);
            }

            var flip = frame.gameObject.AddComponent<DollCardFlip>();
            flip.Face = face.gameObject;
            flip.Back = back.gameObject;
            flip.Play = fromPull && !ReduceMotion;
            if (!flip.Play)
            {
                face.gameObject.SetActive(true);
                back.gameObject.SetActive(false);
            }

            sound.Prompt(fromPull ? (fresh ? "ClawWon" : "ClawAgain") : "DollBookGuide");
            Place(ClawLayout.PrizeCard[3], "돌려 보기", WritingTone.Leaf,
                () => ShowDollTurn(id, fromPull, pageIndex, filter), 22, WritingIcon.Kind.Star);
            Place(ClawLayout.PrizeCard[4], "인형 도감", WritingTone.Aqua, () => ShowDollBook(pageIndex, filter), 22, WritingIcon.Kind.Book);
            Place(ClawLayout.PrizeCard[5], fromPull ? "한 번 더" : "그만", WritingTone.Ivory,
                fromPull ? () => ShowClawMachine(clawAfterStage) : ShowHome, 22);
        }

        private static void FitDollIcon(RawImage icon)
        {
            if (icon.texture == null) return;
            var fit = icon.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = (float)icon.texture.width / icon.texture.height;
        }

        private void DisplayPrize(int id, float x, float y, float size, float left, float right)
        {
            var doll = stage.ShowDoll(id, x, y, size);
            var pad = Rect(page, "Doll turn pad", left, .155f, right, .84f);
            var hit = pad.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.canvasRenderer.cullTransparentMesh = false;
            var spin = pad.gameObject.AddComponent<DollSpin>();
            spin.Stage = stage;
            spin.Doll = doll;
        }

        private void ShowDollTurn(int id, bool fromPull, int pageIndex, int filter)
        {
            var look = DollCatalog.Get(id);
            NewPage();
            SetBackdrop("Garden");
            stage = ToyStage.Attach(page, sound, renderQuality, behindArtwork: false);
            StoryHeading(look.Name + " · " + look.RarityName, .20f, .85f, .80f, .985f);
            Place(ClawLayout.Reveal[0], "홈", WritingTone.Ivory, ShowHome, 24, WritingIcon.Kind.Home);
            if (stage != null)
            {
                stage.DisplayShelves(book: false);
                stage.ShelfShadow(.5f, .20f, 2.70f);
                DisplayPrize(id, .5f, .468f, 2.70f, .08f, .92f);
                stage.SparkleAt(new Vector2(.50f, .56f), !ReduceMotion);
            }
            else
            {
                var frame = Rect(page, "Prize portrait", .20f, .16f, .80f, .83f);
                var icon = Rect(frame, "Won doll icon", 0, 0, 1, 1).gameObject.AddComponent<RawImage>();
                icon.texture = DollArt.Load(id);
                icon.raycastTarget = false;
                FitDollIcon(icon);
            }
            if (fromPull || Dolls().Owns(id))
                Place(ClawLayout.Reveal[3], "카드 보기", WritingTone.Aqua,
                    () => ShowPrizeCard(id, false, fromPull, pageIndex, filter), 22, WritingIcon.Kind.Book);
            else
                Place(ClawLayout.Reveal[3], "인형 뽑기", WritingTone.Honey, ShowClawMachine, 22, WritingIcon.Kind.Star);
            Place(ClawLayout.Reveal[4], fromPull ? "한 번 더" : "인형 도감", WritingTone.Leaf,
                fromPull ? () => ShowClawMachine(clawAfterStage) : () => ShowDollBook(pageIndex, filter), 22, WritingIcon.Kind.Star);
            Place(ClawLayout.Reveal[5], "그만", WritingTone.Ivory, ShowHome, 24);
        }

        private static Color32 GradeColor(int rank) => rank switch
        {
            6 => new Color32(255, 120, 176, 255),
            5 => new Color32(255, 176, 64, 255),
            4 => new Color32(255, 206, 80, 255),
            3 => new Color32(176, 132, 220, 255),
            2 => new Color32(96, 168, 220, 255),
            1 => new Color32(120, 186, 120, 255),
            _ => new Color32(176, 168, 156, 255)
        };

        private void ShowDollBook(int pageIndex, int filter)
        {
            LeaveLesson();
            NewPage();
            SetBackdrop("Meadow");
            ReadMenu("DollBookGuide");
            StoryHeading("인형 도감", .28f, .842f, .62f, .989f);
            Place(ClawLayout.Collection[0], "홈", WritingTone.Ivory, ShowHome, 24, WritingIcon.Kind.Home);
            PlacePlaque(ClawLayout.Collection[2], $"{Dolls().OwnedCount} / {DollCatalog.Count}", 22, Gold);
            Place(ClawLayout.Collection[3], "뽑기", WritingTone.Leaf, ShowClawMachine, 22, WritingIcon.Kind.Star);

            stage = ToyStage.Attach(page, sound, renderQuality);
            stage?.DisplayShelves(book: true);

            string[] filters = { "모두", "모은 인형", "등급순", "E·D·C", "B·A", "S·SS" };
            for (int i = 0; i < filters.Length; i++)
            {
                int next = i;
                Place(ClawLayout.Collection[4 + i], filters[i], filter == i ? WritingTone.Honey : WritingTone.Ivory,
                    () => ShowDollBook(0, next), 18);
            }

            var ids = FilteredDolls(filter);
            if (ids.Count == 0)
                Plaque("아직 모은 인형이 없어요", 24, .34f, .42f, .78f, .54f);
            int pages = Mathf.Max(1, (ids.Count + DollCatalog.PageSize - 1) / DollCatalog.PageSize);
            pageIndex = Mathf.Clamp(pageIndex, 0, pages - 1);
            int start = pageIndex * DollCatalog.PageSize;
            for (int i = 0; i < DollCatalog.PageSize && start + i < ids.Count; i++)
            {
                int id = ids[start + i];
                var look = DollCatalog.Get(id);
                bool owned = Dolls().Owns(id);
                var card = ClawLayout.Card(i);
                var slot = Rect(page, "Doll slot " + id, card.Left, card.Bottom, card.Right, card.Top);
                var image = slot.gameObject.AddComponent<Image>();
                image.color = Color.clear;
                image.raycastTarget = true;
                float x = (card.Left + card.Right) * .5f;
                if (stage != null)
                {
                    stage.ShelfShadow(x, card.Bottom + .06f, .92f);
                    stage.ShowDoll(id, x, card.Bottom + .15f, .92f);
                }
                else
                {
                    var icon = Rect(slot, "Doll icon", .06f, .22f, .94f, 1).gameObject.AddComponent<RawImage>();
                    icon.texture = DollArt.Load(id);
                    FitDollIcon(icon);
                    icon.raycastTarget = false;
                }
                string number = (id + 1).ToString("00");
                var tag = Label(slot, owned ? number + " · " + look.Name : number + " · 미리 보기", 18,
                    .014f, .018f, .986f, .213f, Cream);
                ApplyWritingFrame(tag.transform.parent.GetComponent<Image>(), owned ? WritingTone.Honey : WritingTone.Ivory);
                tag.fontStyle = FontStyle.Bold;
                var button = slot.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                int chosen = id;
                int keepPage = pageIndex;
                int keepFilter = filter;
                button.onClick.AddListener(() => ShowDollTurn(chosen, false, keepPage, keepFilter));
                AccessibilityName(button, look.Name + (owned ? " 돌려 보기" : " 미리 보기"));
            }

            if (pageIndex > 0)
                Place(ClawLayout.Collection[10], "이전 쪽", WritingTone.Ivory, () => ShowDollBook(pageIndex - 1, filter), 22, WritingIcon.Kind.Back);
            Plaque($"{pageIndex + 1} / {pages}", 20, .44f, .02f, .62f, .12f);
            if (pageIndex + 1 < pages)
                Place(ClawLayout.Collection[12], "다음 쪽", WritingTone.Leaf, () => ShowDollBook(pageIndex + 1, filter), 22, WritingIcon.Kind.Next, true);
        }

        private List<int> FilteredDolls(int filter)
        {
            var ids = new List<int>(DollCatalog.Count);
            for (int id = 0; id < DollCatalog.Count; id++)
            {
                var look = DollCatalog.Get(id);
                if (filter == 1 && !Dolls().Owns(id)) continue;
                if (filter == 3 && look.Rarity > 2) continue;
                if (filter == 4 && (look.Rarity < 3 || look.Rarity > 4)) continue;
                if (filter == 5 && look.Rarity < 5) continue;
                ids.Add(id);
            }
            if (filter == 2)
                ids.Sort((a, b) =>
                {
                    int grade = DollCatalog.Get(b).Rarity.CompareTo(DollCatalog.Get(a).Rarity);
                    return grade != 0 ? grade : a.CompareTo(b);
                });
            return ids;
        }

        private void ShowDollDetail(int id, int pageIndex, int filter) => ShowDollTurn(id, false, pageIndex, filter);
    }
}
