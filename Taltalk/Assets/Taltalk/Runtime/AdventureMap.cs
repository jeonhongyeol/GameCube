using System;
using Taltalk.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    public sealed partial class PracticeApp
    {
        private const string AwardsKey = "Taltalk.adventure.awards";
        private static readonly LessonMode[] StickerWorlds =
        {
            LessonMode.HangulSounds, LessonMode.HangulWords, LessonMode.HangulWriting,
            LessonMode.Counting, LessonMode.Operations, LessonMode.Comparing,
            LessonMode.HangulPictures, LessonMode.HangulWordToPicture, LessonMode.HangulInitialSound,
            LessonMode.HangulWordBuild, LessonMode.BigCounting, LessonMode.Sequences,
            LessonMode.EnglishLowercase, LessonMode.EnglishUppercase, LessonMode.EnglishPictures,
            LessonMode.Equations
        };

        private static string WorldTitle(LessonMode mode)
        {
            switch (mode)
            {
                case LessonMode.HangulSounds: return "반딧불 초원";
                case LessonMode.HangulPictures: return "그림 방울";
                case LessonMode.HangulWordToPicture: return "그림 찾기";
                case LessonMode.HangulInitialSound: return "첫소리 퀴즈";
                case LessonMode.HangulWordBuild: return "낱말 조립";
                case LessonMode.EnglishLowercase: return "알파벳 짝꿍";
                case LessonMode.EnglishUppercase: return "알파벳 친구";
                case LessonMode.EnglishPictures: return "그림 영어 단어";
                case LessonMode.HangulWords: return "장난감 기차 마을";
                case LessonMode.HangulWriting: return "구름 정원";
                case LessonMode.Counting: return "과일 숲";
                case LessonMode.Operations: return "블록 우주";
                case LessonMode.Comparing: return "시소 계곡";
                case LessonMode.BigCounting: return "큰 수 세기";
                case LessonMode.Sequences: return "빈 숫자 찾기";
                case LessonMode.Equations: return "덧셈·뺄셈 식";
                case LessonMode.Review: return "복습";
                default: return "모험";
            }
        }

        private static string WorldArt(LessonMode mode)
        {
            switch (mode)
            {
                case LessonMode.HangulSounds: return "Meadow";
                case LessonMode.EnglishLowercase:
                case LessonMode.EnglishUppercase:
                case LessonMode.EnglishPictures:
                case LessonMode.HangulPictures:
                case LessonMode.HangulWordToPicture:
                case LessonMode.HangulInitialSound: return "Meadow";
                case LessonMode.HangulWords:
                case LessonMode.HangulWordBuild: return "TrainClean";
                case LessonMode.HangulWriting: return "Garden";
                case LessonMode.Operations:
                case LessonMode.Equations: return "SpaceClean";
                case LessonMode.Comparing:
                case LessonMode.Sequences: return "CreekClean";
                default: return "Orchard";
            }
        }

        private static string StickerArt(LessonMode world)
        {
            switch (world)
            {
                case LessonMode.HangulSounds: return "StickerLantern";
                case LessonMode.HangulWords: return "StickerTrain";
                case LessonMode.HangulWriting: return "StickerBridge";
                case LessonMode.Counting: return "StickerFruit";
                case LessonMode.Operations: return "StickerRocket";
                case LessonMode.HangulPictures: return "Butterfly";
                case LessonMode.HangulWordToPicture: return "Apple";
                case LessonMode.HangulInitialSound: return "MoriPortrait";
                case LessonMode.HangulWordBuild: return "Train";
                case LessonMode.BigCounting: return "Pear";
                case LessonMode.Sequences: return "StickerBridge";
                case LessonMode.EnglishLowercase: return "PandaPortrait";
                case LessonMode.EnglishUppercase: return "MoriPortrait";
                case LessonMode.EnglishPictures: return "Strawberry";
                case LessonMode.Equations: return "StickerRocket";
                default: return "StickerSeesaw";
            }
        }

        private Checkpoint ReadLegacyHangulWorld(LessonMode mode)
        {
            int offset = LessonPlan.LegacyHangulOffset(mode);
            if (offset < 0) return null;
            var previous = ReadCheckpoint(LessonMode.Hangul);
            if (previous == null || previous.Index < offset) return null;
            int length = LessonPlan.Build(mode).Count;
            int index = Mathf.Clamp(previous.Index - offset, 0, length);
            if (index == length) index = LessonDeck.DealAdventure(mode).Count;
            return new Checkpoint
            {
                Version = SaveVersion,
                Day = previous.Day,
                Minutes = previous.Minutes,
                Skill = previous.Skill,
                Index = index
            };
        }

        private bool HasAward(LessonMode mode)
        {
            if (Array.IndexOf(StickerWorlds, mode) < 0) return false;
            if ((PlayerPrefs.GetInt(AwardsKey, 0) & (1 << (int)mode)) != 0) return true;
            if ((mode == LessonMode.Counting && MathSkill >= 1) || (mode == LessonMode.Operations && MathSkill >= 2))
                return true;
            return ReadCheckpoint(mode)?.Index == LessonDeck.DealAdventure(mode).Count;
        }

        private static void RecordAward(LessonMode mode)
        {
            if (Array.IndexOf(StickerWorlds, mode) < 0) return;
            int awards = PlayerPrefs.GetInt(AwardsKey, 0) | (1 << (int)mode);
            if (mode == LessonMode.EnglishLowercase) awards |= 1 << (int)LessonMode.EnglishUppercase;
            PlayerPrefs.SetInt(AwardsKey, awards);
        }

        private void StartWorld(LessonMode world) =>
            OpenLesson(world, ReadCheckpoint(world)?.Index == LessonDeck.DealAdventure(world).Count);

        private void ShowHangulMap()
        {
            LeaveLesson();
            NewPage();
            SetBackdrop("Meadow");
            ReadMenu(HasAward(LessonMode.HangulSounds) ? "GuideHangulNext" : "GuidePictureMap");
            AnimateScenery("Meadow");
            StoryHeading("한글 모험", .22f, .842f, .78f, .979f, size: 47);
            WritingButton(page, "홈", .024f, .86f, .142f, .975f, WritingTone.Ivory, ShowHome, 24, WritingIcon.Kind.Home);
            WritingButton(page, "도감", .846f, .86f, .976f, .975f, WritingTone.Ivory, ShowGallery, 24, WritingIcon.Kind.Book);
            Text hint = Plaque("옆으로 밀어 봐!", 23, .30f, .063f, .70f, .163f);
            ApplyWoodSurface(hint.transform.parent.GetComponent<Image>(), Cream);
            var worlds = new[] { LessonMode.HangulSounds, LessonMode.HangulWords, LessonMode.HangulWriting,
                LessonMode.HangulPictures, LessonMode.HangulWordToPicture, LessonMode.HangulInitialSound, LessonMode.HangulWordBuild };
            var artKeys = new[] { "Meadow", "RailwayMeadow", "Garden", "FruitForest", "OrchardClean", "CreekClean", "StarWorkshop" };
            var viewport = Rect(page, "Hangul adventures", .033f, .197f, .967f, .825f);
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var content = Rect(viewport, "Adventure cards", 0, 0, worlds.Length / 3f, 1);
            content.pivot = new Vector2(0, .5f);
            scroll.content = content;
            void Slide(int direction)
            {
                scroll.StopMovement();
                scroll.horizontalNormalizedPosition = Mathf.Clamp01(scroll.horizontalNormalizedPosition + direction * .5f);
            }
            WritingButton(page, "이전", .055f, .05f, .19f, .176f, WritingTone.Ivory, () => Slide(-1), 24, WritingIcon.Kind.Back);
            WritingButton(page, "다음", .81f, .05f, .945f, .176f, WritingTone.Aqua, () => Slide(1), 24, WritingIcon.Kind.Next);
            bool unlocked = true;
            Button first = null, recommended = null;
            for (int i = 0; i < worlds.Length; i++)
            {
                LessonMode world = worlds[i];
                bool canEnter = i >= LessonPlan.HangulWorlds.Count || unlocked;
                bool cleared = HasAward(world);
                var card = Rect(content, WorldTitle(world) + " 카드", (i + .055f) / worlds.Length, .07f,
                    (i + .945f) / worlds.Length, .934f);
                var panel = Rect(card, WorldTitle(world), 0, .192f, 1, .935f);
                var surface = panel.gameObject.AddComponent<JourneyFrame>();
                surface.color = cleared ? new Color32(177, 221, 169, 255)
                    : canEnter ? new Color32(255, 228, 170, 255) : new Color32(236, 228, 210, 255);
                surface.raycastTarget = false;
                var art = Rect(panel, "World", .026f, .042f, .974f, .958f).gameObject.AddComponent<FittedArtwork>();
                art.texture = SceneArt(artKeys[i]);
                art.Fill = true;
                art.Rounded = true;
                art.color = canEnter ? Color.white : new Color(.62f, .65f, .63f);
                var artButton = art.gameObject.AddComponent<Button>();
                artButton.targetGraphic = art;
                artButton.onClick.AddListener(EnterWorld);
                var enter = WritingButton(card, WorldTitle(world), 0, 0, 1, .207f,
                    cleared ? WritingTone.Leaf : canEnter ? WritingTone.Honey : WritingTone.Ivory, EnterWorld, 26,
                    canEnter ? WritingIcon.Kind.Next : (WritingIcon.Kind?)null, iconOnRight: true);

                void EnterWorld()
                {
                    if (!canEnter)
                    {
                        hint.text = "앞에 있는 모험부터 끝내 봐!";
                        ChildCueNow("GuideUnlockHangul");
                        PointChildGuide();
                        return;
                    }
                    StartWorld(world);
                }
                var status = Label(card, cleared ? "완료" : canEnter ? "열림" : "잠김", 21,
                    .29f, .833f, .71f, 1, Cream);
                status.fontStyle = FontStyle.Bold;
                ApplyWoodSurface(status.transform.parent.GetComponent<Image>(), cleared ? Green : canEnter ? Gold : Cream);
                if (first == null) first = enter;
                if (i < 3 && recommended == null && canEnter && !cleared) recommended = enter;
                unlocked &= cleared;
            }
            var next = recommended ?? first;
            if (next != null)
            {
                GuideToward((RectTransform)next.transform);
                HighlightContinue(next);
            }
        }

        private const int AlbumSize = 6;
        private void ShowGallery() => OpenAlbum(0);

        private void OpenAlbum(int sheet)
        {
            LeaveLesson();
            NewPage();
            SetBackdrop("Meadow");
            ReadMenu("GalleryGuide");
            var title = Plaque(WithPanda ? "판다의 도감" : "모리의 도감", 40, .32f, .841f, .90f, .97f);
            title.fontStyle = FontStyle.Bold;
            ApplyWoodSurface(title.transform.parent.GetComponent<Image>(), Gold);
            WritingButton(page, "홈", .024f, .86f, .142f, .975f, WritingTone.Ivory, ShowHome, 24, WritingIcon.Kind.Home);
            stage = ToyStage.Attach(page, sound, renderQuality);
            stage?.Decorate("Meadow", !ReduceMotion);
            if (stage != null) stage.Companion(WithPanda, !ReduceMotion, .153f, .464f, 1.54f, welcome: true);
            else ShowStoryPortrait(.022f, .25f, .282f, .705f);

            int pages = (StickerWorlds.Length + AlbumSize - 1) / AlbumSize;
            int start = sheet * AlbumSize;
            for (int i = 0; i < AlbumSize && start + i < StickerWorlds.Length; i++)
            {
                LessonMode world = StickerWorlds[start + i];
                float left = .29f + .226f * (i % 3);
                float bottom = .475f - .346f * (i / 3);
                bool earned = HasAward(world);

                string name = WorldTitle(world);
                var card = Rect(page, name + " 카드", left, bottom, left + .207f, bottom + .324f);
                var surface = card.gameObject.AddComponent<Image>();
                ApplyWoodSurface(surface, earned ? Gold : Cream);
                surface.raycastTarget = earned;
                if (earned)
                {
                    var play = card.gameObject.AddComponent<Button>();
                    play.targetGraphic = surface;
                    AccessibilityName(play, name + " 축하 장면 다시 보기");
                    play.onClick.AddListener(() => ReplaySticker(world, sheet));
                }
                var picture = Rect(card, name + " 스티커", .105f, .355f, .895f, .943f).gameObject.AddComponent<FittedArtwork>();
                picture.texture = PictureArt.Load(StickerArt(world));
                picture.color = earned ? Color.white : new Color(.78f, .80f, .83f);
                picture.raycastTarget = false;
                if (earned)
                {
                    var badge = Rect(card, "Replay sticker", .727f, .676f, .936f, .92f)
                        .gameObject.AddComponent<WritingIcon>();
                    badge.Symbol = WritingIcon.Kind.Play;
                    badge.color = new Color32(70, 121, 63, 255);
                    badge.raycastTarget = false;
                    if (!ReduceMotion) StartCoroutine(UnfoldSticker(picture.rectTransform, i * .065f));
                }
                var destination = Label(card, name, 24, .065f, .188f, .935f, .378f, Color.clear);
                destination.fontStyle = FontStyle.Bold;
                var status = Label(card, earned ? "눌러서 다시 보기" : "아직 탐험 중", 17, .083f, .038f, .917f, .204f, Color.clear);
                status.color = earned ? new Color32(80, 68, 36, 255) : new Color32(91, 75, 65, 255);
            }
            var easyProgress = Plaque($"스티커 {StickerStars() / 3} / {StickerWorlds.Length}", 23, .036f, .143f, .276f, .245f);
            ApplyWoodSurface(easyProgress.transform.parent.GetComponent<Image>(), Cream);
            if (sheet > 0) WritingButton(page, "이전 쪽", .29f, .014f, .482f, .115f,
                WritingTone.Ivory, () => OpenAlbum(sheet - 1), 23, WritingIcon.Kind.Back);
            Plaque($"{sheet + 1} / {pages}", 22, .519f, .014f, .678f, .115f);
            if (sheet + 1 < pages) WritingButton(page, "다음 쪽", .712f, .014f, .947f, .115f,
                WritingTone.Leaf, () => OpenAlbum(sheet + 1), 23, WritingIcon.Kind.Next, true);
        }

        private static System.Collections.IEnumerator UnfoldSticker(RectTransform picture, float delay)
        {
            for (float age = -delay; age < .56f; age += Time.unscaledDeltaTime)
            {
                if (picture == null || !picture.gameObject.activeInHierarchy) yield break;
                float t = Mathf.Clamp01(age / .56f);
                float fold = (1 - t) * (1 - t);
                picture.localScale = Vector3.one * (1 - .42f * fold + .115f * Mathf.Sin(t * Mathf.PI));
                picture.localRotation = Quaternion.Euler(0, -72 * fold, -12 * fold + 6 * Mathf.Sin(t * Mathf.PI));
                yield return null;
            }
            if (picture == null) yield break;
            picture.localScale = Vector3.one;
            picture.localRotation = Quaternion.identity;
        }

        // Recreate only the film set. Replays must not touch the lesson, awards, or review scores.
        private void ReplaySticker(LessonMode mode, int sheet)
        {
            NewPage();
            ShowWorldFinale(mode, true);
            backAction = () => OpenAlbum(sheet);
            StoryHeading(WorldTitle(mode), .23f, .805f, .8f, .974f);
            WritingButton(page, "도감", .029f, .846f, .196f, .972f, WritingTone.Ivory,
                () => OpenAlbum(sheet), 25, WritingIcon.Kind.Back);
            WritingButton(page, "한 번 더", .378f, .02f, .651f, .135f, WritingTone.Honey,
                () => ReplaySticker(mode, sheet), 29, WritingIcon.Kind.Reset);
            sound.Prompt("Excellent");
        }
    }
}
