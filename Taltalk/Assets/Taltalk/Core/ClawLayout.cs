using System;
using System.Collections.Generic;

namespace Taltalk.Core
{
    // Normalized anchors shared by the claw screens and the overlap check.
    public readonly struct UiBox
    {
        public readonly string Name;
        public readonly float Left, Bottom, Right, Top;
        public UiBox(string name, float left, float bottom, float right, float top)
        {
            Name = name; Left = left; Bottom = bottom; Right = right; Top = top;
        }
    }

    public static class ClawLayout
    {
        public const float Center = .345f;
        public const float Rail = .584f;
        public const float Shelf = .206f;
        public const float Duration = 2.55f;
        public static float Slot(int index) => Center + (index - 1) * .16f;

        // Largest plush accessory extends .70 model units to either side of its origin.
        public static float DollScale(float aspect) => Math.Min(1.27f, aspect * .78f);
        public static float DollCenter(float scale) => Shelf + scale * .705f / StageLandscape.FrameHeight;

        public static (float X, float Y, float Grip, float Lift) Pose(float seconds, int slot, float scale)
        {
            float Ease(float start, float duration)
            {
                float t = Math.Max(0f, Math.Min(1f, (seconds - start) / duration));
                return t * t * (3 - 2 * t);
            }
            float x = Center + (Slot(slot) - Center) * Ease(0, .62f);
            float travel = Rail - (DollCenter(scale) + scale * .115f);
            float lower = travel * Ease(.62f, .54f);
            float lift = travel * Ease(1.48f, .69f);
            return (x, Rail - lower + lift, Ease(1.16f, .32f), lift);
        }

        public static readonly UiBox[] Machine =
        {
            new UiBox("홈", .024f, .86f, .142f, .975f),
            new UiBox("별", .150f, .86f, .268f, .975f),
            new UiBox("제목", .28f, .842f, .62f, .989f),
            new UiBox("인형 도감", .78f, .86f, .976f, .975f),
            new UiBox("모은 인형", .665f, .676f, .975f, .786f),
            new UiBox("뽑기 안내", .665f, .563f, .975f, .656f),
            new UiBox("뽑기", .668f, .386f, .972f, .53f),
            new UiBox("그만", .68f, .18f, .96f, .30f),
            new UiBox("완료", .665f, .30f, .975f, .38f),
            new UiBox("다음 탐험", .68f, .04f, .96f, .15f),
            new UiBox("기계", .04f, .045f, .65f, .823f)
        };

        public static readonly UiBox[] Reveal =
        {
            new UiBox("홈", .024f, .86f, .142f, .975f),
            new UiBox("제목", .28f, .842f, .72f, .989f),
            new UiBox("인형", .08f, .155f, .92f, .84f),
            new UiBox("인형 도감", .18f, .03f, .40f, .14f),
            new UiBox("한 번 더", .42f, .03f, .64f, .14f),
            new UiBox("그만", .66f, .03f, .88f, .14f)
        };

        public static readonly UiBox[] Collection =
        {
            new UiBox("홈", .024f, .86f, .142f, .975f),
            new UiBox("제목", .28f, .842f, .62f, .989f),
            new UiBox("개수", .64f, .86f, .78f, .975f),
            new UiBox("뽑기", .80f, .86f, .96f, .975f),
            new UiBox("모두", .24f, .74f, .35f, .83f),
            new UiBox("모은 인형", .36f, .74f, .48f, .83f),
            new UiBox("등급순", .49f, .74f, .60f, .83f),
            new UiBox("E·D·C", .61f, .74f, .72f, .83f),
            new UiBox("B·A", .73f, .74f, .83f, .83f),
            new UiBox("S·SS", .84f, .74f, .96f, .83f),
            new UiBox("이전 쪽", .24f, .02f, .42f, .12f),
            new UiBox("쪽", .44f, .02f, .62f, .12f),
            new UiBox("다음 쪽", .64f, .02f, .84f, .12f)
        };

        public static readonly UiBox[] PrizeCard =
        {
            new UiBox("홈", .024f, .86f, .142f, .975f),
            new UiBox("제목", .28f, .842f, .72f, .989f),
            new UiBox("카드", .27f, .20f, .73f, .82f),
            new UiBox("돌려 보기", .18f, .03f, .40f, .14f),
            new UiBox("인형 도감", .42f, .03f, .64f, .14f),
            new UiBox("그만", .66f, .03f, .88f, .14f)
        };

        public static readonly UiBox[] PrizePopup =
        {
            new UiBox("큰 인형", .21f, .216f, .79f, .759f),
            new UiBox("이름", .21f, .76f, .79f, .916f),
            new UiBox("돌려 보기", .155f, .085f, .37f, .205f),
            new UiBox("컬렉션 보기", .385f, .085f, .615f, .205f),
            new UiBox("닫기", .63f, .085f, .845f, .205f)
        };

        public static readonly UiBox[] Detail =
        {
            new UiBox("도감", .024f, .86f, .16f, .975f),
            new UiBox("이름", .28f, .842f, .78f, .989f),
            new UiBox("등급", .34f, .74f, .66f, .84f),
            new UiBox("돌리기", .28f, .08f, .72f, .17f)
        };

        public static UiBox Card(int index)
        {
            int column = index % 5;
            int row = index / 5;
            float left = .045f + column * .184f;
            float bottom = .423f - row * .288f;
            return new UiBox("카드 " + (index + 1), left, bottom, left + .174f, bottom + .286f);
        }

        public static UiBox[] CollectionWithCards()
        {
            var boxes = new UiBox[Collection.Length + DollCatalog.PageSize];
            Collection.CopyTo(boxes, 0);
            for (int i = 0; i < DollCatalog.PageSize; i++) boxes[Collection.Length + i] = Card(i);
            return boxes;
        }

        public static void Check(string screen, UiBox[] boxes, int width, int height)
        {
            for (int i = 0; i < boxes.Length; i++)
            {
                var a = boxes[i];
                if (a.Right <= a.Left || a.Top <= a.Bottom)
                    throw new InvalidOperationException(screen + " box is empty: " + a.Name);
                float pixelW = (a.Right - a.Left) * width;
                float pixelH = (a.Top - a.Bottom) * height;
                if (pixelW < 48 || pixelH < 36)
                    throw new InvalidOperationException($"{screen} {a.Name} is too small at {width}x{height}");
                for (int j = i + 1; j < boxes.Length; j++)
                {
                    var b = boxes[j];
                    bool overlap = a.Left < b.Right && b.Left < a.Right && a.Bottom < b.Top && b.Bottom < a.Top;
                    if (overlap)
                        throw new InvalidOperationException($"{screen} overlaps {a.Name} and {b.Name} at {width}x{height}");
                }
            }
        }

        public static IEnumerable<(int Width, int Height)> Screens()
        {
            yield return (1280, 720);
            yield return (1600, 720);
            yield return (1280, 960);
        }
    }
}
