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
            NewPage();
            SetBackdrop("StarWorkshop");
            ReadMenu(AvailableStars() > 0 ? "ClawGuide" : "ClawEmpty");

            int prize = Dolls().Choose(Random.Range(1, int.MaxValue));
            int slot = Random.Range(0, 3);
            float prizeX = ClawLayout.Slot(slot);
            float scale = ClawLayout.DollScale(page.rect.width / Mathf.Max(1, page.rect.height));
            float center = ClawLayout.DollCenter(scale);
            float portraitHeight = Mathf.Min(.324f, .16f * page.rect.width / Mathf.Max(1, page.rect.height));
            float bottom = ClawLayout.Shelf - portraitHeight * .065f;
            stage = ToyStage.Attach(page, sound, renderQuality, behindArtwork: false);
            ToyStage.Toy winner = null;
            Transform prizeShadow = null;
            RectTransform portrait = null;
            if (stage != null) stage.ShowCabinet();
            else
            {
                var box = ClawLayout.Machine[9];
                CabinetImage("CabinetView", box.Left, box.Bottom, box.Right, box.Top);
            }
            for (int i = 0; i < 3; i++)
            {
                int id = (prize + (i - slot) * 37 + DollCatalog.Count) % DollCatalog.Count;
                float x = ClawLayout.Slot(i);
                if (stage != null)
                {
                    var doll = stage.ShowDoll(id, x, center, scale, !ReduceMotion);
                    var shade = stage.ShelfShadow(x, ClawLayout.Shelf, scale);
                    if (i == slot) { winner = doll; prizeShadow = shade; }
                }
                else
                {
                    var cell = Rect(page, "Shelf portrait", x-.08f, bottom, x+.08f, bottom + portraitHeight);
                    var icon = Rect(cell, "Doll", 0, 0, 1, 1).gameObject.AddComponent<RawImage>();
                    icon.texture = DollArt.Load(id);
                    icon.raycastTarget = false;
                    FitDollIcon(icon);
                    if (i == slot) portrait = cell;
                }
            }

            var claw = stage?.ShowClaw(ClawLayout.Center, ClawLayout.Rail);
            RectTransform cord = null, head = null;
            if (stage == null)
            {
                cord = Paint(page, "Cable", .342f, .584f, .348f, .684f, new Color32(52,67,88,255)).rectTransform;
                head = CabinetImage("GripperView", .294f, .494f, .396f, .674f);
            }
            void Animate(float x, float y, float grip, float lift)
            {
                if (stage != null)
                {
                    stage.MoveClaw(claw, x, y, grip);
                    stage.MoveToy(winner, prizeX, center + lift);
                    float airborne = Mathf.SmoothStep(0, 1, lift * 8);
                    if (prizeShadow != null)
                        prizeShadow.localScale = new Vector3(1.27f, .154f, 1) * (1 - airborne);
                    winner.Root.localRotation = Quaternion.Euler(0, 0, 3f * airborne * Mathf.Sin(lift * 32));
                    return;
                }
                cord.anchorMin = new Vector2(x-.003f, y);
                cord.anchorMax = new Vector2(x+.003f, .684f);
                float width = Mathf.Lerp(.051f, .038f, grip);
                head.anchorMin = new Vector2(x-width, y-.09f);
                head.anchorMax = new Vector2(x+width, y+.09f);
                portrait.anchorMin = new Vector2(prizeX-.08f, bottom + lift);
                portrait.anchorMax = new Vector2(prizeX+.08f, bottom + portraitHeight + lift);
            }

            PlatedHeading("인형 뽑기", .28f, .842f, .62f, .989f, 42);
            var layout = ClawLayout.Machine;
            Place(layout[0], "홈", WritingTone.Ivory, ShowHome, 24, WritingIcon.Kind.Home);
            var balance = JourneyBadge(.150f, .86f, .268f, .975f);
            Place(layout[3], "인형 도감", WritingTone.Honey, () => ShowDollBook(0, 0), 22, WritingIcon.Kind.Book);
            var owned = PlacePlaque(layout[4], $"모은 인형 {Dolls().OwnedCount} / {DollCatalog.Count}", 23, Gold);
            var host = page;
            bool spent = false;
            Button pull = null;
            pull = Place(layout[5], "뽑기 · 1", WritingTone.Leaf, () =>
            {
                if (spent || page != host) return;
                if (!Dolls().TrySpend(EarnedStars()))
                {
                    sound.Prompt("ClawEmpty");
                    return;
                }
                spent = true;
                backAction = null;
                EndChildGuide();
                var glow = pull.GetComponentInChildren<GuideButtonGlow>();
                if (glow != null) glow.gameObject.SetActive(false);
                pull.transform.localScale = Vector3.one;
                Paint(page, "Pull in progress", 0, 0, 1, 1, Color.clear).raycastTarget = true;
                bool fresh = !Dolls().Owns(prize);
                Dolls().Award(prize);
                SaveDolls();
                balance.text = AvailableStars().ToString();
                owned.text = $"모은 인형 {Dolls().OwnedCount} / {DollCatalog.Count}";
                StartCoroutine(LiftPrize(host, Animate, slot, scale, prize, fresh));
            }, 30, WritingIcon.Kind.Star, true);
            AccessibilityName(pull, "별 1개로 뽑기");
            if (AvailableStars() > 0)
            {
                HighlightContinue(pull);
                GuideToward((RectTransform)pull.transform);
            }
            Place(layout[6], "그만", WritingTone.Ivory, ShowHome, 24);
            if (afterStage)
            {
                PlacePlaque(layout[7], WorldTitle(clawReturnMode) + " 완료!", 20, Gold);
                var next = NextChapter();
                if (next.HasValue)
                    Place(layout[8], "다음 탐험", WritingTone.Honey, () => OpenLesson(next.Value), 22, WritingIcon.Kind.Next, true);
            }
        }

        private RectTransform CabinetImage(string model, float l, float b, float r, float t)
        {
            var view = Rect(page, model, l, b, r, t).gameObject.AddComponent<RawImage>();
            view.texture = DollArt.Machine(model);
            view.raycastTarget = false;
            return view.rectTransform;
        }

        private IEnumerator LiftPrize(RectTransform host, System.Action<float,float,float,float> animate,
            int slot, float scale, int prize, bool fresh)
        {
            // The hook and plush travel the same distance once the jaws have closed.
            for (float t = 0; page == host && t < ClawLayout.Duration && !ReduceMotion; t += Time.unscaledDeltaTime)
            {
                var pose = ClawLayout.Pose(t, slot, scale);
                animate(pose.X, pose.Y, pose.Grip, pose.Lift);
                yield return null;
            }
            if (page != host) yield break;
            ShowPrizePopup(prize, fresh);
        }

        private Image Paint(Transform parent, string name, float l, float b, float r, float t, Color color)
        {
            var image = Rect(parent, name, l, b, r, t).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private void ShowPrizePopup(int id, bool fresh)
        {
            EnsureDollCards();
            var look = DollCatalog.Get(id);
            var card = look.Card;
            // Retain the last rendered frame behind the dialog without running two cameras.
            BeginOverlay("Prize result", hidePage: false);
            stage?.PauseRendering(true);
            var machine = page;
            page = pauseOverlay;
            var panel = Rect(page, "Prize modal", .12f, .042f, .88f, .958f).gameObject.AddComponent<Image>();
            ApplyWritingFrame(panel, WritingTone.Paper);
            var prizeSeat = panel.gameObject.AddComponent<Shadow>();
            prizeSeat.effectColor = new Color32(42, 24, 12, 210);
            prizeSeat.effectDistance = new Vector2(3.2f, -20f);
            var prizeContact = panel.gameObject.AddComponent<Shadow>();
            prizeContact.effectColor = new Color32(36, 20, 10, 150);
            prizeContact.effectDistance = new Vector2(0.8f, -9f);
            var title = ClawLayout.PrizePopup[1];
            PlacePlaque(title, (fresh ? "새 인형!  " : "또 만났어요!  ") + card.Name + " · " + look.RarityName, 26, Gold);
            var area = ClawLayout.PrizePopup[0];
            restStage = ToyStage.Attach(page, sound, renderQuality, behindArtwork: false);
            if (restStage != null)
            {
                DisplayPrize(id, restStage, .5f, .442f, 2.12f, area.Left, area.Right);
                restStage.SparkleAt(new Vector2(.50f, .56f), !ReduceMotion);
            }
            else
            {
                var portrait = Rect(page, "Prize portrait", area.Left, area.Bottom, area.Right, area.Top);
                var doll = Rect(portrait, "Won doll", 0, 0, 1, 1).gameObject.AddComponent<RawImage>();
                doll.texture = DollArt.Load(id);
                doll.raycastTarget = false;
                FitDollIcon(doll);
            }
            backAction = () => ShowClawMachine(clawAfterStage);
            sound.Prompt(fresh ? "ClawWon" : "ClawAgain");
            Place(ClawLayout.PrizePopup[2], "돌려 보기", WritingTone.Leaf, () => ShowDollTurn(id, true, 0, 0), 22, WritingIcon.Kind.Star);
            Place(ClawLayout.PrizePopup[3], "컬렉션 보기", WritingTone.Ivory, () => ShowDollBook(0, 0), 22, WritingIcon.Kind.Book);
            Place(ClawLayout.PrizePopup[4], "닫기", WritingTone.Ivory, () => ShowClawMachine(clawAfterStage), 22);
            page = machine;
        }

        private void ShowPrizeCard(int id, bool fresh, bool fromPull, int pageIndex, int filter)
        {
            EnsureDollCards();
            var look = DollCatalog.Get(id);
            var card = look.Card;
            NewPage();
            SetBackdrop("StarWorkshop");
            PlatedHeading(fromPull ? (fresh ? "새 인형 카드!" : "또 만난 카드!") : "인형 카드", .28f, .842f, .72f, .989f, 40);
            Place(ClawLayout.PrizeCard[0], "홈", WritingTone.Ivory, ShowHome, 24, WritingIcon.Kind.Home);

            var frame = Rect(page, "Prize card", ClawLayout.PrizeCard[2].Left, ClawLayout.PrizeCard[2].Bottom,
                ClawLayout.PrizeCard[2].Right, ClawLayout.PrizeCard[2].Top);
            var border = frame.gameObject.AddComponent<Image>();
            ApplyWritingFrame(border, WritingTone.Paper);
            var cardSeat = frame.gameObject.AddComponent<Shadow>();
            cardSeat.effectColor = new Color32(42, 24, 12, 196);
            cardSeat.effectDistance = new Vector2(2.4f, -16f);
            var face = Rect(frame, "Card face", .03f, .03f, .97f, .97f);
            var ribbon = Rect(face, "Grade ribbon", .08f, .864f, .92f, .872f).gameObject.AddComponent<Image>();
            ribbon.color = GradeColor(look.Rarity);
            ribbon.raycastTarget = false;

            var back = Rect(frame, "Card back", .03f, .03f, .97f, .97f);
            var backImage = back.gameObject.AddComponent<Image>();
            ApplyWritingFrame(backImage, WritingTone.Honey);
            backImage.raycastTarget = false;
            Label(back, "인형 카드", 28, .10f, .42f, .90f, .62f, Color.clear).fontStyle = FontStyle.Bold;

            Label(face, "No. " + (id + 1).ToString("000"), 18, .06f, .88f, .40f, .97f, Color.clear);
            var badge = Label(face, look.RarityName, 20, .62f, .88f, .94f, .97f, Color.clear);
            badge.fontStyle = FontStyle.Bold;
            ApplyWritingFrame(badge.transform.parent.GetComponent<Image>(), look.Rarity >= 4 ? WritingTone.Rose : WritingTone.Aqua);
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
            Place(ClawLayout.PrizeCard[4], "인형 도감", WritingTone.Ivory, () => ShowDollBook(pageIndex, filter), 22, WritingIcon.Kind.Book);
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

        private void DisplayPrize(int id, ToyStage display, float x, float y, float size, float left, float right)
        {
            var doll = display.ShowDoll(id, x, y, size, !ReduceMotion, featured: true);
            var pad = Rect(page, "Doll turn pad", left, .155f, right, .84f);
            var hit = pad.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.canvasRenderer.cullTransparentMesh = false;
            var spin = pad.gameObject.AddComponent<DollSpin>();
            spin.Stage = display;
            spin.AutoTurn = display != restStage;
            spin.Doll = doll;
        }

        private void ShowDollTurn(int id, bool fromPull, int pageIndex, int filter)
        {
            var look = DollCatalog.Get(id);
            NewPage();
            SetBackdrop("StarWorkshop");
            stage = ToyStage.Attach(page, sound, renderQuality, behindArtwork: false);
            PlatedHeading(look.Name + " · " + look.RarityName, .20f, .85f, .80f, .985f, 40);
            Place(ClawLayout.Reveal[0], "홈", WritingTone.Ivory, ShowHome, 24, WritingIcon.Kind.Home);
            if (stage != null)
            {
                stage.DisplayShelves(book: false);
                stage.ShelfShadow(.5f, .20f, 2.70f);
                DisplayPrize(id, stage, .5f, .468f, 2.70f, .08f, .92f);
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
                Place(ClawLayout.Reveal[3], "카드 보기", WritingTone.Ivory,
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
            SetBackdrop("StarWorkshop");
            ReadMenu("DollBookGuide");
            PlatedHeading("인형 도감", .28f, .842f, .62f, .989f, 42);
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
                    stage.ShowDoll(id, x, card.Bottom + .15f, .92f, !ReduceMotion);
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

    }
}
