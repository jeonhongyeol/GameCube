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
        public static readonly UiBox[] Machine =
        {
            new UiBox("홈", .024f, .86f, .142f, .975f),
            new UiBox("별", .150f, .86f, .268f, .975f),
            new UiBox("제목", .28f, .842f, .62f, .989f),
            new UiBox("인형 도감", .78f, .86f, .976f, .975f),
            new UiBox("별 안내", .68f, .70f, .96f, .80f),
            new UiBox("모은 인형", .68f, .60f, .96f, .69f),
            new UiBox("뽑기 안내", .68f, .50f, .96f, .59f),
            new UiBox("뽑기", .22f, .31f, .40f, .40f),
            new UiBox("STOP", .42f, .31f, .58f, .40f),
            new UiBox("그만", .68f, .18f, .96f, .30f),
            new UiBox("완료", .68f, .36f, .96f, .48f),
            new UiBox("다음 탐험", .68f, .04f, .96f, .15f),
            new UiBox("유리", .20f, .43f, .60f, .72f),
            new UiBox("PRIZE", .30f, .08f, .50f, .28f),
            new UiBox("간판", .20f, .74f, .60f, .84f)
        };

        public static readonly UiBox[] Reveal =
        {
            new UiBox("홈", .024f, .86f, .142f, .975f),
            new UiBox("제목", .28f, .842f, .72f, .989f),
            new UiBox("이름", .30f, .72f, .70f, .82f),
            new UiBox("등급", .34f, .63f, .66f, .71f),
            new UiBox("돌리기", .28f, .16f, .72f, .24f),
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
            new UiBox("큰 인형", .05f, .22f, .46f, .80f),
            new UiBox("카드", .50f, .20f, .95f, .82f),
            new UiBox("돌려 보기", .08f, .04f, .34f, .16f),
            new UiBox("컬렉션 보기", .37f, .04f, .63f, .16f),
            new UiBox("닫기", .66f, .04f, .92f, .16f)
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
            float left = .24f + column * .145f;
            float bottom = .42f - row * .28f;
            return new UiBox("카드 " + (index + 1), left, bottom, left + .135f, bottom + .26f);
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
