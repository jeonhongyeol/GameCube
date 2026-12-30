namespace Taltalk.Core
{
    // All anchors use the usable landscape area after cutouts and system bars.
    public readonly struct HubLayout
    {
        public readonly bool Tablet;
        public readonly UiBox Stars, Gallery, Title, Jump, Settings, Dialog;
        public readonly float WorldBottom, WorldTop, NameTop, NameWidth;

        public HubLayout(float aspect)
        {
            Tablet = aspect < 1.72f;
            float top = Tablet ? .968f : .982f;
            float bottom = Tablet ? .884f : .872f;
            Stars = new UiBox("별", .022f, bottom, .123f, top);
            Gallery = new UiBox("도감", .133f, bottom, .237f, top);
            Title = new UiBox("제목", .247f, .861f, .743f, .989f);
            Jump = new UiBox("점프", .753f, bottom, .868f, top);
            Settings = new UiBox("설정", .878f, bottom, .978f, top);
            WorldBottom = Tablet ? .242f : .263f;
            WorldTop = Tablet ? .793f : .809f;
            NameTop = Tablet ? .828f : .843f;
            NameWidth = Tablet ? .62f : .53f;
            Dialog = Tablet ? new UiBox("확인", .185f, .313f, .815f, .687f)
                            : new UiBox("확인", .252f, .264f, .748f, .736f);
        }

        public UiBox World(int index)
        {
            float center = .18f + .32f * index;
            float half = Tablet ? .151f : .148f;
            return new UiBox("모험 " + index, center - half, WorldBottom, center + half, WorldTop);
        }

        public UiBox Nameplate(int index)
        {
            var card = World(index);
            float inset = (card.Right - card.Left) * (1 - NameWidth) * .5f;
            return new UiBox("마을 " + index, card.Left + inset, WorldTop - .037f, card.Right - inset, NameTop);
        }

        public UiBox Route(int index)
        {
            float center = .18f + .32f * index;
            float half = Tablet ? .142f : .125f;
            return new UiBox("시작 " + index, center - half, Tablet ? .13f : .138f,
                center + half, WorldBottom - .014f);
        }

        public UiBox Shortcut(int index)
        {
            float center = .18f + .32f * index;
            float half = index == 1 ? .148f : Tablet ? .138f : .121f;
            return new UiBox("바로가기 " + index, center - half, Tablet ? .026f : .018f,
                center + half, Tablet ? .115f : .124f);
        }
    }
}
