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
            if (dollBook != null) return dollBook;
            dollBook = new DollBook();
            dollBook.Load(PlayerPrefs.GetString(DollOwnedKey, ""), PlayerPrefs.GetInt(DollSpentKey, 0));
            return dollBook;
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

        private void ShowClawMachine(bool afterStage)
        {
            if (afterStage) clawReturnMode = lessonMode;
            LeaveLesson();
            clawAfterStage = afterStage;
            clawBusy = false;
            NewPage();
            SetBackdrop("Garden");
            ReadMenu(AvailableStars() > 0 ? "ClawGuide" : "ClawEmpty");
            Heading("인형 뽑기", .28f, .84f, .72f, .97f);
            WritingButton(page, "홈", .024f, .86f, .142f, .975f, WritingTone.Ivory, ShowHome, 24, WritingIcon.Kind.Home);
            WritingButton(page, "인형 도감", .78f, .86f, .976f, .975f, WritingTone.Honey, () => ShowDollBook(0, 0), 22, WritingIcon.Kind.Book);

            PaintCabinet();
            stage = ToyStage.Attach(page, sound, renderQuality, behindArtwork: false);
            ToyStage.Toy claw = null;
            if (stage != null)
            {
                int[] shown = CabinetDolls();
                for (int i = 0; i < shown.Length; i++)
                    stage.ShowDoll(shown[i], .18f + (i % 3) * .12f, .36f + (i / 3) * .13f, .40f);
                claw = stage.ShowClaw(.30f, .70f);
            }
            else Label(page, "인형이 가득해요", 26, .16f, .42f, .54f, .56f, Cream);

            var stars = Plaque($"별 {AvailableStars()}개", 26, .66f, .70f, .94f, .80f);
            ApplyWoodSurface(stars.transform.parent.GetComponent<Image>(), Gold);
            var owned = Plaque($"모은 인형 {Dolls().OwnedCount} / {DollCatalog.Count}", 22, .66f, .58f, .94f, .68f);
            ApplyWoodSurface(owned.transform.parent.GetComponent<Image>(), Cream);
            var hint = Plaque(AvailableStars() > 0 ? "별 1개로 한 번 뽑아요" : "모험을 끝내면 별을 받아요", 22, .66f, .46f, .94f, .56f);
            ApplyWoodSurface(hint.transform.parent.GetComponent<Image>(), Cream);

            var pull = WritingButton(page, "뽑기", .68f, .30f, .94f, .44f, WritingTone.Leaf, () =>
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
                int prize = Dolls().Choose(Random.Range(1, int.MaxValue));
                bool fresh = !Dolls().Owns(prize);
                Dolls().Award(prize);
                SaveDolls();
                stars.text = $"별 {AvailableStars()}개";
                owned.text = $"모은 인형 {Dolls().OwnedCount} / {DollCatalog.Count}";
                StartCoroutine(PlayClaw(page, claw, prize, fresh));
            }, 34, WritingIcon.Kind.Star, true);
            HighlightContinue(pull);
            GuideToward((RectTransform)pull.transform);

            if (afterStage)
            {
                var done = Label(page, WorldTitle(clawReturnMode) + " 완료!", 28, .16f, .16f, .62f, .26f, Color.clear);
                done.fontStyle = FontStyle.Bold;
                WritingButton(page, "그만", .024f, .03f, .15f, .14f, WritingTone.Ivory, ShowHome, 24);
                var next = NextChapter();
                if (next.HasValue)
                    WritingButton(page, "다음 탐험", .66f, .03f, .94f, .15f, WritingTone.Honey,
                        () => OpenLesson(next.Value), 22, WritingIcon.Kind.Next, true);
            }
            else WritingButton(page, "그만", .68f, .04f, .94f, .15f, WritingTone.Ivory, ShowHome, 24);
        }

        private void PaintCabinet()
        {
            var shell = Rect(page, "Claw cabinet", .06f, .18f, .62f, .82f);
            var frame = shell.gameObject.AddComponent<Image>();
            frame.color = new Color32(244, 168, 206, 255);
            frame.raycastTarget = false;
            var glass = Rect(shell, "Claw glass", .06f, .22f, .94f, .86f).gameObject.AddComponent<Image>();
            glass.color = new Color32(214, 236, 255, 210);
            glass.raycastTarget = false;
            var chute = Rect(shell, "Prize chute", .34f, .04f, .66f, .20f).gameObject.AddComponent<Image>();
            chute.color = new Color32(255, 214, 140, 255);
            chute.raycastTarget = false;
            Label(shell, "콩몽 뽑기", 26, .10f, .86f, .90f, .98f, Color.clear).fontStyle = FontStyle.Bold;
        }

        private int[] CabinetDolls()
        {
            var ids = new int[6];
            int seed = Dolls().OwnedCount * 17 + Dolls().SpentStars * 3 + 11;
            for (int i = 0; i < ids.Length; i++) ids[i] = (seed + i * 37) % DollCatalog.Count;
            return ids;
        }

        private IEnumerator PlayClaw(RectTransform host, ToyStage.Toy claw, int prize, bool fresh)
        {
            clawBusy = true;
            if (!ReduceMotion && stage != null && claw != null)
            {
                float targetX = .18f + (prize % 3) * .12f;
                yield return SlideClaw(host, claw, claw.Position.x, .70f, targetX, .70f, .50f);
                if (page != host) yield break;
                yield return SlideClaw(host, claw, targetX, .70f, targetX, .42f, .40f);
                if (page != host) yield break;
                var grabbed = stage.ShowDoll(prize, targetX, .38f, .36f);
                yield return SlideClaw(host, claw, targetX, .42f, targetX, .68f, .36f);
                if (page != host) yield break;
                stage.MoveToy(grabbed, targetX, .58f);
                yield return SlideClaw(host, claw, targetX, .68f, .46f, .68f, .36f);
                if (page != host) yield break;
                stage.MoveToy(grabbed, .46f, .58f);
                yield return SlideClaw(host, claw, .46f, .68f, .46f, .28f, .36f);
                if (page != host) yield break;
                stage.DropToy(grabbed);
            }
            if (page == host) RevealDoll(prize, fresh);
            clawBusy = false;
        }

        private IEnumerator SlideClaw(RectTransform host, ToyStage.Toy claw, float x0, float y0, float x1, float y1, float seconds)
        {
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                if (page != host || stage == null) yield break;
                float u = Mathf.SmoothStep(0, 1, t / seconds);
                stage.MoveToy(claw, Mathf.Lerp(x0, x1, u), Mathf.Lerp(y0, y1, u));
                yield return null;
            }
            if (page == host && stage != null) stage.MoveToy(claw, x1, y1);
        }

        private void RevealDoll(int prize, bool fresh)
        {
            var look = DollCatalog.Get(prize);
            var card = Rect(page, "Won doll", .16f, .18f, .84f, .80f);
            ApplyWritingFrame(card.gameObject.AddComponent<Image>(), WritingTone.Honey);
            Label(card, fresh ? "새 인형!" : "또 만났어요!", 28, .08f, .86f, .92f, .97f, Color.clear).fontStyle = FontStyle.Bold;
            Label(card, look.Name, 40, .08f, .72f, .92f, .86f, Color.clear).fontStyle = FontStyle.Bold;
            Label(card, $"{look.KindName} · {look.RarityName}", 22, .10f, .64f, .90f, .72f, Color.clear);
            Label(card, "손가락으로 돌려 보세요", 20, .10f, .08f, .90f, .16f, Color.clear);

            if (stage != null)
            {
                stage.ClearPieces();
                var doll = stage.ShowDoll(prize, .50f, .46f, 1.55f);
                var spin = card.gameObject.AddComponent<DollSpin>();
                spin.Stage = stage;
                spin.Doll = doll;
                card.GetComponent<Image>().raycastTarget = true;
            }
            sound.Prompt(fresh ? "ClawWon" : "ClawAgain");
            WritingButton(page, "인형 도감", .18f, .03f, .42f, .14f, WritingTone.Aqua, () => ShowDollBook(0, 0), 24, WritingIcon.Kind.Book);
            WritingButton(page, "한 번 더", .44f, .03f, .68f, .14f, WritingTone.Leaf, () => ShowClawMachine(clawAfterStage), 24, WritingIcon.Kind.Star);
            WritingButton(page, "그만", .70f, .03f, .86f, .14f, WritingTone.Ivory, ShowHome, 24);
        }

        private void ShowDollBook(int pageIndex, int filter)
        {
            LeaveLesson();
            NewPage();
            SetBackdrop("Meadow");
            ReadMenu("DollBookGuide");
            Heading("인형 도감", .22f, .86f, .62f, .98f);
            WritingButton(page, "홈", .024f, .86f, .142f, .975f, WritingTone.Ivory, ShowHome, 24, WritingIcon.Kind.Home);
            WritingButton(page, "뽑기", .80f, .86f, .94f, .975f, WritingTone.Leaf, ShowClawMachine, 22, WritingIcon.Kind.Star);
            Plaque($"{Dolls().OwnedCount} / {DollCatalog.Count}", 20, .64f, .86f, .78f, .975f);

            string[] filters = { "모두", "모은 인형", "요정", "동물" };
            for (int i = 0; i < filters.Length; i++)
            {
                int next = i;
                WritingButton(page, filters[i], .18f + i * .16f, .76f, .33f + i * .16f, .85f,
                    filter == i ? WritingTone.Honey : WritingTone.Ivory, () => ShowDollBook(0, next), 20);
            }

            var ids = FilteredDolls(filter);
            if (ids.Count == 0)
                Plaque("아직 모은 인형이 없어요", 24, .28f, .42f, .72f, .54f);
            int pages = Mathf.Max(1, (ids.Count + DollCatalog.PageSize - 1) / DollCatalog.PageSize);
            pageIndex = Mathf.Clamp(pageIndex, 0, pages - 1);
            int start = pageIndex * DollCatalog.PageSize;
            for (int i = 0; i < DollCatalog.PageSize && start + i < ids.Count; i++)
            {
                int id = ids[start + i];
                var look = DollCatalog.Get(id);
                bool owned = Dolls().Owns(id);
                float left = .04f + (i % 5) * .19f;
                float bottom = .56f - (i / 5) * .17f;
                var slot = Rect(page, "Doll slot " + id, left, bottom, left + .175f, bottom + .155f);
                var image = slot.gameObject.AddComponent<Image>();
                ApplyWritingFrame(image, owned ? WritingTone.Honey : WritingTone.Ivory);
                image.color = owned ? Color.white : new Color(.82f, .82f, .84f);
                Label(slot, owned ? look.Name : "?", 16, .04f, .08f, .96f, .42f, Color.clear);
                Label(slot, owned ? look.RarityName : "아직", 14, .04f, .42f, .96f, .70f, Color.clear);
                var chip = Rect(slot, "Doll color", .28f, .68f, .72f, .94f).gameObject.AddComponent<Image>();
                chip.color = owned ? new Color32(look.BodyR, look.BodyG, look.BodyB, 255) : new Color(.7f, .7f, .72f);
                chip.raycastTarget = false;
                if (!owned) continue;
                var button = slot.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                int chosen = id;
                int keepPage = pageIndex;
                int keepFilter = filter;
                button.onClick.AddListener(() => ShowDollDetail(chosen, keepPage, keepFilter));
                AccessibilityName(button, look.Name);
            }

            if (pageIndex > 0)
                WritingButton(page, "이전", .04f, .02f, .18f, .11f, WritingTone.Ivory, () => ShowDollBook(pageIndex - 1, filter), 22, WritingIcon.Kind.Back);
            Plaque($"{pageIndex + 1} / {pages}", 20, .40f, .02f, .60f, .11f);
            if (pageIndex + 1 < pages)
                WritingButton(page, "다음", .82f, .02f, .96f, .11f, WritingTone.Leaf, () => ShowDollBook(pageIndex + 1, filter), 22, WritingIcon.Kind.Next, true);
        }

        private List<int> FilteredDolls(int filter)
        {
            var ids = new List<int>(DollCatalog.Count);
            for (int id = 0; id < DollCatalog.Count; id++)
            {
                var look = DollCatalog.Get(id);
                if (filter == 1 && !Dolls().Owns(id)) continue;
                if (filter == 2 && !look.Fairy) continue;
                if (filter == 3 && look.Fairy) continue;
                ids.Add(id);
            }
            return ids;
        }

        private void ShowDollDetail(int id, int pageIndex, int filter)
        {
            var look = DollCatalog.Get(id);
            NewPage();
            SetBackdrop("Garden");
            Heading(look.Name, .28f, .84f, .78f, .97f);
            WritingButton(page, "도감", .024f, .86f, .16f, .975f, WritingTone.Ivory, () => ShowDollBook(pageIndex, filter), 24, WritingIcon.Kind.Back);
            Plaque($"{look.KindName} · {look.RarityName}", 24, .34f, .74f, .66f, .84f);
            Plaque("손가락으로 인형을 돌려 보세요", 22, .28f, .08f, .72f, .17f);
            stage = ToyStage.Attach(page, sound, renderQuality, behindArtwork: false);
            if (stage != null)
            {
                var doll = stage.ShowDoll(id, .50f, .46f, 1.85f);
                var pad = Rect(page, "Doll turn pad", .22f, .18f, .78f, .74f);
                var hit = pad.gameObject.AddComponent<Image>();
                hit.color = Color.clear;
                hit.canvasRenderer.cullTransparentMesh = false;
                var spin = pad.gameObject.AddComponent<DollSpin>();
                spin.Stage = stage;
                spin.Doll = doll;
            }
            else Label(page, look.Name, 36, .30f, .40f, .70f, .56f, Cream);
        }
    }
}
