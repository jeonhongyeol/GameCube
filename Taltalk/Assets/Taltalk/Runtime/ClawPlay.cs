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

            // Stage first, then wood controls, so the cabinet stays visible and buttons stay on top.
            stage = ToyStage.Attach(page, sound, renderQuality, behindArtwork: false);
            ToyStage.Toy claw = null;
            if (stage != null)
            {
                stage.ShowCabinet();
                int[] shown = CabinetDolls();
                for (int i = 0; i < shown.Length; i++)
                    stage.ShowDoll(shown[i], .20f + (i % 3) * .12f, .34f + (i / 3) * .12f, .34f);
                claw = stage.ShowClaw(.32f, .70f);
                stage.Companion(WithPanda, !ReduceMotion, .12f, .30f, .95f, welcome: true);
            }
            else Label(page, "인형이 가득해요", 26, .16f, .42f, .54f, .56f, Cream);

            StoryHeading("인형 뽑기", .28f, .842f, .72f, .989f);
            Place(ClawLayout.Machine[0], "홈", WritingTone.Ivory, ShowHome, 24, WritingIcon.Kind.Home);
            JourneyBadge(.150f, .86f, .268f, .975f);
            Place(ClawLayout.Machine[3], "인형 도감", WritingTone.Honey, () => ShowDollBook(0, 0), 22, WritingIcon.Kind.Book);

            var stars = PlacePlaque(ClawLayout.Machine[4], $"별 {AvailableStars()}개", 26, Gold);
            var owned = PlacePlaque(ClawLayout.Machine[5], $"모은 인형 {Dolls().OwnedCount} / {DollCatalog.Count}", 20, Cream);
            var hint = PlacePlaque(ClawLayout.Machine[6], AvailableStars() > 0 ? "별 1개로 한 번 뽑아요" : "모험을 끝내면 별을 받아요", 20, Cream);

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
                var done = PlacePlaque(ClawLayout.Machine[9], WorldTitle(clawReturnMode) + " 완료!", 24, Gold);
                done.fontStyle = FontStyle.Bold;
                Place(ClawLayout.Machine[8], "그만", WritingTone.Ivory, ShowHome, 24);
                var next = NextChapter();
                if (next.HasValue)
                    Place(ClawLayout.Machine[10], "다음 탐험", WritingTone.Honey, () => OpenLesson(next.Value), 22, WritingIcon.Kind.Next, true);
            }
            else Place(ClawLayout.Machine[8], "그만", WritingTone.Ivory, ShowHome, 24);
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
                var grabbed = stage.ShowDoll(prize, targetX, .38f, .32f);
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
                stage.MoveToy(prize, Mathf.Lerp(x, x1, u), Mathf.Lerp(y0, y1, u) + Mathf.Sin(u * Mathf.PI) * .03f);
                yield return null;
            }
        }

        private void RevealDoll(int prize, bool fresh)
        {
            var look = DollCatalog.Get(prize);
            NewPage();
            SetBackdrop("Garden");
            stage = ToyStage.Attach(page, sound, renderQuality, behindArtwork: false);
            StoryHeading(fresh ? "새 인형!" : "또 만났어요!", .28f, .842f, .72f, .989f);
            Place(ClawLayout.Reveal[0], "홈", WritingTone.Ivory, ShowHome, 24, WritingIcon.Kind.Home);
            var name = PlacePlaque(ClawLayout.Reveal[2], look.Name, 32, Gold);
            name.fontStyle = FontStyle.Bold;
            PlacePlaque(ClawLayout.Reveal[3], $"{look.KindName} · {look.RarityName}", 22, Cream);
            PlacePlaque(ClawLayout.Reveal[4], "손가락으로 돌려 보세요", 20, Cream);

            if (stage != null)
            {
                var doll = stage.ShowDoll(prize, .50f, .46f, 1.55f);
                stage.Companion(WithPanda, !ReduceMotion, .14f, .38f, 1.05f, welcome: true);
                stage.SparkleAt(new Vector2(.50f, .56f), !ReduceMotion);
                var pad = Rect(page, "Doll turn pad", .28f, .26f, .72f, .62f);
                var hit = pad.gameObject.AddComponent<Image>();
                hit.color = Color.clear;
                hit.canvasRenderer.cullTransparentMesh = false;
                var spin = pad.gameObject.AddComponent<DollSpin>();
                spin.Stage = stage;
                spin.Doll = doll;
            }
            else
            {
                var icon = Rect(page, "Won doll icon", .36f, .28f, .64f, .62f).gameObject.AddComponent<RawImage>();
                icon.texture = DollArt.Load(prize);
                icon.raycastTarget = false;
            }
            sound.Prompt(fresh ? "ClawWon" : "ClawAgain");
            Place(ClawLayout.Reveal[5], "인형 도감", WritingTone.Aqua, () => ShowDollBook(0, 0), 24, WritingIcon.Kind.Book);
            Place(ClawLayout.Reveal[6], "한 번 더", WritingTone.Leaf, () => ShowClawMachine(clawAfterStage), 24, WritingIcon.Kind.Star);
            Place(ClawLayout.Reveal[7], "그만", WritingTone.Ivory, ShowHome, 24);
        }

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
            stage?.Decorate("Meadow", !ReduceMotion);
            if (stage != null) stage.Companion(WithPanda, !ReduceMotion, .12f, .42f, 1.15f, welcome: true);
            else ShowStoryPortrait(.02f, .22f, .22f, .62f);

            string[] filters = { "모두", "모은 인형", "요정", "동물" };
            for (int i = 0; i < filters.Length; i++)
            {
                int next = i;
                Place(ClawLayout.Collection[4 + i], filters[i], filter == i ? WritingTone.Honey : WritingTone.Ivory,
                    () => ShowDollBook(0, next), 20);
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
                ApplyWritingFrame(image, owned ? WritingTone.Honey : WritingTone.Ivory);
                var icon = Rect(slot, "Doll icon", .12f, .38f, .88f, .92f).gameObject.AddComponent<RawImage>();
                icon.texture = DollArt.Load(id);
                icon.color = owned ? Color.white : new Color(.55f, .55f, .55f, .85f);
                icon.raycastTarget = false;
                if (icon.texture == null) icon.color = owned ? new Color32(look.BodyR, look.BodyG, look.BodyB, 255) : Color.gray;
                Label(slot, owned ? look.Name : "?", 16, .04f, .16f, .96f, .38f, Color.clear).fontStyle = FontStyle.Bold;
                Label(slot, owned ? look.RarityName : "아직", 14, .08f, .02f, .92f, .16f, Color.clear);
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
                Place(ClawLayout.Collection[8], "이전 쪽", WritingTone.Ivory, () => ShowDollBook(pageIndex - 1, filter), 22, WritingIcon.Kind.Back);
            Plaque($"{pageIndex + 1} / {pages}", 20, .44f, .02f, .62f, .12f);
            if (pageIndex + 1 < pages)
                Place(ClawLayout.Collection[10], "다음 쪽", WritingTone.Leaf, () => ShowDollBook(pageIndex + 1, filter), 22, WritingIcon.Kind.Next, true);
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
            stage = ToyStage.Attach(page, sound, renderQuality, behindArtwork: false);
            StoryHeading(look.Name, .28f, .842f, .78f, .989f);
            Place(ClawLayout.Detail[0], "도감", WritingTone.Ivory, () => ShowDollBook(pageIndex, filter), 24, WritingIcon.Kind.Back);
            PlacePlaque(ClawLayout.Detail[2], $"{look.KindName} · {look.RarityName}", 24, Gold);
            PlacePlaque(ClawLayout.Detail[3], "손가락으로 인형을 돌려 보세요", 22, Cream);
            if (stage != null)
            {
                stage.Companion(WithPanda, !ReduceMotion, .16f, .40f, 1.20f, welcome: true);
                var doll = stage.ShowDoll(id, .52f, .46f, 1.70f);
                stage.SparkleAt(new Vector2(.52f, .58f), !ReduceMotion);
                var pad = Rect(page, "Doll turn pad", .28f, .20f, .78f, .72f);
                var hit = pad.gameObject.AddComponent<Image>();
                hit.color = Color.clear;
                hit.canvasRenderer.cullTransparentMesh = false;
                var spin = pad.gameObject.AddComponent<DollSpin>();
                spin.Stage = stage;
                spin.Doll = doll;
            }
            else
            {
                var icon = Rect(page, "Doll portrait", .36f, .24f, .68f, .70f).gameObject.AddComponent<RawImage>();
                icon.texture = DollArt.Load(id);
                icon.raycastTarget = false;
            }
        }
    }
}
