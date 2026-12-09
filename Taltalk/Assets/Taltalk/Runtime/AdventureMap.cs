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
            LessonMode.Counting, LessonMode.Operations, LessonMode.Comparing
        };

        private static string WorldTitle(LessonMode mode)
        {
            switch (mode)
            {
                case LessonMode.HangulSounds: return "반딧불 초원";
                case LessonMode.HangulWords: return "장난감 기차 마을";
                case LessonMode.HangulWriting: return "구름 정원";
                case LessonMode.Counting: return "과일 숲";
                case LessonMode.Operations: return "블록 우주";
                case LessonMode.Comparing: return "시소 계곡";
                case LessonMode.BigCounting: return "큰 수 세기";
                default: return "모험";
            }
        }

        private static string WorldArt(LessonMode mode)
        {
            switch (mode)
            {
                case LessonMode.HangulSounds: return "Meadow";
                case LessonMode.HangulWords: return "TrainClean";
                case LessonMode.HangulWriting: return "Garden";
                case LessonMode.Operations: return "SpaceClean";
                case LessonMode.Comparing: return "CreekClean";
                default: return "Orchard";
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
            bool inProgress = index < length;
            return new Checkpoint
            {
                Version = SaveVersion,
                Day = previous.Day,
                Minutes = previous.Minutes,
                Skill = previous.Skill,
                Index = index,
                Cell = inProgress ? previous.Cell : 0,
                Stroke = inProgress ? previous.Stroke : 0
            };
        }

        private bool HasAward(LessonMode mode)
        {
            if (mode == LessonMode.Today || mode == LessonMode.Hangul || mode == LessonMode.BigCounting) return false;
            if ((PlayerPrefs.GetInt(AwardsKey, 0) & (1 << (int)mode)) != 0) return true;
            if ((mode == LessonMode.Counting && MathSkill >= 1) || (mode == LessonMode.Operations && MathSkill >= 2))
                return true;
            return ReadCheckpoint(mode)?.Index == LessonPlan.Build(mode).Count;
        }

        private static void RecordAward(LessonMode mode)
        {
            if (mode == LessonMode.Today || mode == LessonMode.Hangul || mode == LessonMode.BigCounting) return;
            PlayerPrefs.SetInt(AwardsKey, PlayerPrefs.GetInt(AwardsKey, 0) | (1 << (int)mode));
        }

        private void StartWorld(LessonMode world) =>
            OpenLesson(world, ReadCheckpoint(world)?.Index == LessonPlan.Build(world).Count);

        private void ShowHangulMap()
        {
            LeaveLesson();
            NewPage();
            SetBackdrop("Meadow");
            Heading("한글 모험", .21f, .78f, .88f, .96f);
            WoodButton("홈", .024f, .86f, .13f, .975f, Cream, ShowHome, 23);
            WoodButton("도감", .86f, .86f, .976f, .975f, Cream, ShowGallery, 23);
            Text hint = Plaque("반딧불을 만나고, 낱말을 싣고, 글자를 써 봐!", 24, .19f, .11f, .82f, .23f);
            bool unlocked = true;
            for (int i = 0; i < LessonPlan.HangulWorlds.Count; i++)
            {
                LessonMode world = LessonPlan.HangulWorlds[i];
                float left = .055f + .308f * i;
                bool canEnter = unlocked;
                bool cleared = HasAward(world);
                var panel = Rect(page, WorldTitle(world), left, .38f, left + .275f, .71f);
                var art = panel.gameObject.AddComponent<RawImage>();
                art.texture = Resources.Load<Texture2D>("Taltalk/" + WorldArt(world));
                art.color = canEnter ? Color.white : new Color(.55f, .59f, .57f);
                art.raycastTarget = false;
                WoodButton(WorldTitle(world), left, .25f, left + .275f, .40f, canEnter ? Gold : Cream, () =>
                {
                    if (!canEnter)
                    {
                        hint.text = "앞에 있는 모험부터 끝내 봐!";
                        return;
                    }
                    StartWorld(world);
                }, 26);
                Plaque(cleared ? "완료" : canEnter ? "열림" : "잠김", 21,
                    left + .071f, .65f, left + .205f, .75f);
                unlocked &= cleared;
            }
        }

        private void ShowGallery()
        {
            LeaveLesson();
            NewPage();
            SetBackdrop("Meadow");
            Heading("모리의 도감", .21f, .79f, .88f, .96f);
            WoodButton("홈", .024f, .86f, .13f, .975f, Cream, ShowHome, 23);
            for (int i = 0; i < StickerWorlds.Length; i++)
            {
                LessonMode world = StickerWorlds[i];
                float left = .13f + .25f * (i % 3);
                float bottom = .50f - .28f * (i / 3);
                bool earned = HasAward(world);
                Plaque(WorldTitle(world), 24, left, bottom + .157f, left + .229f, bottom + .237f);
                if (earned)
                {
                    string art = world == LessonMode.HangulSounds ? "Butterfly" :
                        world == LessonMode.HangulWords ? "Train" : world == LessonMode.Counting ? "Apple" : WorldArt(world);
                    var image = Rect(page, WorldTitle(world) + " 스티커", left + .052f, bottom + .052f,
                        left + .177f, bottom + .158f).gameObject.AddComponent<RawImage>();
                    image.texture = Resources.Load<Texture2D>("Taltalk/" + art);
                    image.raycastTarget = false;
                }
                var status = Plaque(earned ? "스티커 받았어!" : "아직 탐험 중", 21,
                    left, bottom, left + .229f, bottom + .054f);
                status.transform.parent.GetComponent<Image>().color = earned ? Gold : Cream;
            }
        }
    }
}
