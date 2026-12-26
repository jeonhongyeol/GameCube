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
            StoryHeading("인형 뽑기", .24f, .842f, .76f, .989f);
            WritingButton(page, "홈", .024f, .86f, .142f, .975f, WritingTone.Ivory, ShowHome, 24, WritingIcon.Kind.Home);
            WritingButton(page, "인형 도감", .78f, .86f, .976f, .975f, WritingTone.Honey, () => ShowDollBook(0, 0), 22, WritingIcon.Kind.Book);
            JourneyBadge(.150f, .86f, .268f, .975f);

            stage = ToyStage.Attach(page, sound, renderQuality);
            ToyStage.Toy claw = null;
            if (stage != null)
            {
                stage.ShowCabinet();
                int[] shown = CabinetDolls();
                for (int i = 0; i < shown.Length; i++)
                    stage.ShowDoll(shown[i], .20f + (i % 3) * .12f, .34f + (i / 3) * .12f, .36f);
                claw = stage.ShowClaw(.32f, .70f);
                stage.Companion(WithPanda, !ReduceMotion, .90f, .30f, 1.05f, welcome: true);
                stage.Decorate("Garden", !ReduceMotion);
            }
            else Label(page, "인형이 가득해요", 26, .16f, .42f, .54f, .56f, Cream);

            var stars = Plaque($"별 {AvailableStars()}개", 26, .66f, .70f, .86f, .80f);
            ApplyWoodSurface(stars.transform.parent.GetComponent<Image>(), Gold);
            var owned = Plaque($"모은 인형 {Dolls().OwnedCount} / {DollCatalog.Count}", 20, .66f, .60f, .86f, .69f);
            ApplyWoodSurface(owned.transform.parent.GetComponent<Image>(), Cream);
            var hint = Plaque(AvailableStars() > 0 ? "별 1개로 한 번 뽑아요" : "모험을 끝내면 별을 받아요", 20, .64f, .50f, .86f, .59f);
            ApplyWoodSurface(hint.transform.parent.GetComponent<Image>(), Cream);

            var pull = WritingButton(page, "뽑기", .66f, .36f, .86f, .48f, WritingTone.Leaf, () =>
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
            }, 32, WritingIcon.Kind.Star, true);
            HighlightContinue(pull);
            GuideToward((RectTransform)pull.transform);

            if (afterStage)
            {
                var done = Plaque(WorldTitle(clawReturnMode) + " 완료!", 24, .18f, .16f, .58f, .26f);
                done.fontStyle = FontStyle.Bold;
                ApplyWoodSurface(done.transform.parent.GetComponent<Image>(), Gold);
                WritingButton(page, "그만", .024f, .03f, .15f, .14f, WritingTone.Ivory, ShowHome, 24);
                var next = NextChapter();
                if (next.HasValue)
                    WritingButton(page, "다음 탐험", .66f, .03f, .94f, .15f, WritingTone.Honey,
                        () => OpenLesson(next.Value), 22, WritingIcon.Kind.Next, true);
            }
            else WritingButton(page, "그만", .66f, .04f, .86f, .15f, WritingTone.Ivory, ShowHome, 24);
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
                float targetX = .20f + (prize % 3) * .12f;
                stage.OpenClaw(claw, 1f);
                yield return SlideClaw(host, claw, null, claw.Position.x, .70f, targetX, .70f, .48f);
                if (page != host) yield break;
                yield return SlideClaw(host, claw, null, targetX, .70f, targetX, .44f, .38f);
                if (page != host) yield break;
                stage.OpenClaw(claw, 0f);
                var grabbed = stage.ShowDoll(prize, targetX, .38f, .34f);
                stage.SparkleAt(new Vector2(targetX, .42f), true);
                yield return SlideClaw(host, claw, grabbed, targetX, .44f, targetX, .68f, .36f);
                if (page != host) yield break;
                yield return SlideClaw(host, claw, grabbed, targetX, .68f, .34f, .68f, .34f);
                if (page != host) yield break;
                yield return SlideClaw(host, claw, grabbed, .34f, .68f, .34f, .30f, .32f);
                if (page != host) yield break;
                stage.OpenClaw(claw, 1f);
                yield return DropPrize(host, grabbed, .34f, .30f, .34f, .22f);
                if (page != host) yield break;
                stage.SparkleAt(new Vector2(.34f, .24f), true);
                stage.DropToy(grabbed);
            }
            if (page == host) RevealDoll(prize, fresh);
            clawBusy = false;
        }

        private IEnumerator SlideClaw(RectTransform host, ToyStage.Toy claw, ToyStage.Toy prize,
            float x0, float y0, float x1, float y1, float seconds)
        {
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                if (page != host || stage == null) yield break;
                float u = Mathf.SmoothStep(0, 1, t / seconds);
                float x = Mathf.Lerp(x0, x1, u);
                float y = Mathf.Lerp(y0, y1, u);
                stage.MoveToy(claw, x, y);
                if (prize != null) stage.MoveToy(prize, x, y - .10f);
                yield return null;
            }
            if (page == host && stage != null)
            {
                stage.MoveToy(claw, x1, y1);
                if (prize != null) stage.MoveToy(prize, x1, y1 - .10f);
            }
        }

        private IEnumerator DropPrize(RectTransform host, ToyStage.Toy prize, float x, float y0, float x1, float y1)
        {
            const float seconds = .28f;
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                if (page != host || stage == null) yield break;
                float u = Mathf.Clamp01(t / seconds);
                float bounce = Mathf.Sin(u * Mathf.PI) * .03f;
                stage.MoveToy(prize, Mathf.Lerp(x, x1, u), Mathf.Lerp(y0, y1, u) + bounce);
                yield return null;
            }
            if (page == host && stage != null) stage.MoveToy(prize, x1, y1);
        }

        private void RevealDoll(int prize, bool fresh)
        {
            var look = DollCatalog.Get(prize);
            var card = Rect(page, "Won doll", .18f, .20f, .82f, .78f);
            var frame = card.gameObject.AddComponent<Image>();
            ApplyWritingFrame(frame, WritingTone.Honey);
            frame.raycastTarget = true;
            Label(card, fresh ? "새 인형!" : "또 만났어요!", 28, .08f, .84f, .92f, .96f, Color.clear).fontStyle = FontStyle.Bold;
            var name = Plaque(look.Name, 32, .30f, .70f, .70f, .80f);
            name.fontStyle = FontStyle.Bold;
            ApplyWoodSurface(name.transform.parent.GetComponent<Image>(), Gold);
            Plaque($"{look.KindName} · {look.RarityName}", 22, .34f, .62f, .66f, .70f);
            Plaque("손가락으로 돌려 보세요", 20, .30f, .22f, .70f, .30f);

            if (stage != null)
            {
                stage.ClearPieces();
                var doll = stage.ShowDoll(prize, .50f, .46f, 1.55f);
                stage.SparkleAt(new Vector2(.50f, .52f), !ReduceMotion);
                var spin = card.gameObject.AddComponent<DollSpin>();
                spin.Stage = stage;
                spin.Doll = doll;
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
            StoryHeading("인형 도감", .28f, .842f, .72f, .989f);
            WritingButton(page, "홈", .024f, .86f, .142f, .975f, WritingTone.Ivory, ShowHome, 24, WritingIcon.Kind.Home);
            WritingButton(page, "뽑기", .80f, .86f, .94f, .975f, WritingTone.Leaf, ShowClawMachine, 22, WritingIcon.Kind.Star);
            var count = Plaque($"{Dolls().OwnedCount} / {DollCatalog.Count}", 22, .64f, .86f, .78f, .975f);
            ApplyWoodSurface(count.transform.parent.GetComponent<Image>(), Gold);

            stage = ToyStage.Attach(page, sound, renderQuality);
            stage?.Decorate("Meadow", !ReduceMotion);
            if (stage != null) stage.Companion(WithPanda, !ReduceMotion, .12f, .42f, 1.20f, welcome: true);
            else ShowStoryPortrait(.02f, .22f, .22f, .62f);

            string[] filters = { "모두", "모은 인형", "요정", "동물" };
            for (int i = 0; i < filters.Length; i++)
            {
                int next = i;
                WritingButton(page, filters[i], .24f + i * .14f, .74f, .37f + i * .14f, .83f,
                    filter == i ? WritingTone.Honey : WritingTone.Ivory, () => ShowDollBook(0, next), 20);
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
                float left = .24f + (i % 5) * .145f;
                float bottom = .42f - (i / 5) * .28f;
                var slot = Rect(page, "Doll slot " + id, left, bottom, left + .135f, bottom + .26f);
                var image = slot.gameObject.AddComponent<Image>();
                ApplyWritingFrame(image, owned ? WritingTone.Honey : WritingTone.Ivory);
                image.color = owned ? Color.white : new Color(.86f, .84f, .80f);
                var chip = Rect(slot, "Doll color", .22f, .48f, .78f, .90f).gameObject.AddComponent<Image>();
                chip.color = owned ? new Color32(look.BodyR, look.BodyG, look.BodyB, 255) : new Color(.72f, .70f, .68f);
                chip.raycastTarget = false;
                var face = Rect(slot, "Doll face", .34f, .58f, .66f, .84f).gameObject.AddComponent<Image>();
                face.color = owned ? new Color32(255, 244, 228, 255) : new Color(.62f, .60f, .58f);
                face.raycastTarget = false;
                Label(slot, owned ? look.Name : "?", 16, .04f, .22f, .96f, .46f, Color.clear).fontStyle = FontStyle.Bold;
                Label(slot, owned ? look.RarityName : "아직", 14, .08f, .04f, .92f, .22f, Color.clear);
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
                WritingButton(page, "이전 쪽", .24f, .02f, .42f, .12f, WritingTone.Ivory, () => ShowDollBook(pageIndex - 1, filter), 22, WritingIcon.Kind.Back);
            Plaque($"{pageIndex + 1} / {pages}", 20, .44f, .02f, .62f, .12f);
            if (pageIndex + 1 < pages)
                WritingButton(page, "다음 쪽", .64f, .02f, .84f, .12f, WritingTone.Leaf, () => ShowDollBook(pageIndex + 1, filter), 22, WritingIcon.Kind.Next, true);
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
            StoryHeading(look.Name, .28f, .842f, .78f, .989f);
            WritingButton(page, "도감", .024f, .86f, .16f, .975f, WritingTone.Ivory, () => ShowDollBook(pageIndex, filter), 24, WritingIcon.Kind.Back);
            var kind = Plaque($"{look.KindName} · {look.RarityName}", 24, .34f, .74f, .66f, .84f);
            ApplyWoodSurface(kind.transform.parent.GetComponent<Image>(), Gold);
            Plaque("손가락으로 인형을 돌려 보세요", 22, .28f, .08f, .72f, .17f);
            stage = ToyStage.Attach(page, sound, renderQuality);
            if (stage != null)
            {
                stage.Decorate("Garden", !ReduceMotion);
                stage.Companion(WithPanda, !ReduceMotion, .16f, .40f, 1.25f, welcome: true);
                var doll = stage.ShowDoll(id, .52f, .46f, 1.85f);
                stage.SparkleAt(new Vector2(.52f, .58f), !ReduceMotion);
                var pad = Rect(page, "Doll turn pad", .28f, .18f, .78f, .74f);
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
