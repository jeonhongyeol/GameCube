using System;
using System.Collections.Generic;

namespace Taltalk.Core
{
    // One hundred sheet dolls. Traits follow the reference card so the icon and the 3D toy match.
    public readonly struct DollLook
    {
        public readonly int Id;
        public readonly string Name;
        public readonly int Rarity;
        public readonly bool Fairy;
        public readonly int Ears;
        public readonly int Hair;
        public readonly int Hat;
        public readonly int Prop;
        public readonly bool Wings;
        public readonly int Form;
        public readonly byte BodyR, BodyG, BodyB;
        public readonly byte ClothR, ClothG, ClothB;
        public readonly byte HairR, HairG, HairB;
        public readonly byte AccentR, AccentG, AccentB;

        public DollLook(int id, string name, int rarity, bool fairy, int ears, int hair, int hat, int prop, bool wings, int form,
            byte bodyR, byte bodyG, byte bodyB, byte clothR, byte clothG, byte clothB,
            byte hairR, byte hairG, byte hairB, byte accentR, byte accentG, byte accentB)
        {
            Id = id; Name = name; Rarity = rarity; Fairy = fairy;
            Ears = ears; Hair = hair; Hat = hat; Prop = prop; Wings = wings; Form = form;
            BodyR = bodyR; BodyG = bodyG; BodyB = bodyB;
            ClothR = clothR; ClothG = clothG; ClothB = clothB;
            HairR = hairR; HairG = hairG; HairB = hairB;
            AccentR = accentR; AccentG = accentG; AccentB = accentB;
        }

        public string RarityName => DollCards.Grades[Math.Max(0, Math.Min(Rarity, DollCards.Grades.Length - 1))] + "등급";
        public string KindName => Fairy ? "요정" : "동물";
        public string IconCue => "Doll" + Id.ToString("00");
        public DollCard Card => DollCards.Get(Id);
    }

    public static class DollCatalog
    {
        public const int Count = 100;
        public const int PageSize = 10;
        public const int LegacyCount = 1000;

        // ears: 0 none, 1 bunny, 2 cat, 3 bear, 4 dog, 5 fox, 6 hood
        // hair: 0 bob, 1 long, 2 twin, 3 bun, 4 hood
        // hat: 0 none, 1 crown, 2 witch, 3 star, 4 flower, 5 mushroom, 6 berry, 7 beret, 8 bee, 9 apple, 10 leaf, 11 cloud
        // prop: 0 none, 1 wand, 2 star wand, 3 basket
        // form: 0 chibi, 1 star, 2 bee, 3 chick, 4 sun, 5 panda, 6 overalls
        private static DollLook[] looks;

        public static DollLook Get(int id)
        {
            if ((uint)id >= Count) throw new ArgumentOutOfRangeException(nameof(id));
            looks ??= Build();
            return looks[id];
        }

        public static void Reload() => looks = null;

        public static int RarityOf(int id) => Get(id).Rarity;

        private static DollLook[] Build()
        {
            var rows = new (string name, bool fairy, int ears, int hair, int hat, int prop, bool wings,
                int br, int bg, int bb, int cr, int cg, int cb, int hr, int hg, int hb, int ar, int ag, int ab)[]
            {
                ("토끼콩", true, 1, 0, 0, 0, true, 255,244,236, 255,214,220, 255,236,230, 186,220,236),
                ("민트몽", true, 2, 0, 0, 2, true, 214,236,214, 168,214,196, 168,214,186, 255,214,96),
                ("분홍댕기", true, 0, 2, 4, 0, true, 255,214,220, 255,176,196, 255,150,176, 255,196,210),
                ("양털콩", true, 6, 4, 0, 0, true, 255,244,230, 255,236,214, 255,248,236, 214,196,168),
                ("장미몽", true, 2, 1, 4, 0, true, 255,206,214, 244,150,176, 244,140,168, 255,186,196),
                ("금관콩", true, 0, 3, 1, 0, true, 255,236,196, 255,214,120, 255,220,140, 255,206,80),
                ("라벤더몽", true, 2, 0, 0, 0, true, 230,214,244, 196,176,230, 206,186,230, 176,160,214),
                ("복숭콩", true, 2, 2, 4, 0, true, 255,220,196, 255,186,160, 255,196,150, 255,170,140),
                ("하늘몽", true, 0, 0, 11, 0, true, 214,230,244, 176,206,236, 186,214,236, 150,190,230),
                ("곰돌콩", false, 3, 4, 0, 0, false, 196,150,110, 168,120,86, 150,104,74, 120,82,58),
                ("살구토끼", true, 1, 0, 0, 0, true, 255,230,214, 255,206,186, 255,220,200, 236,186,160),
                ("별콩", true, 0, 0, 3, 2, true, 255,236,150, 255,214,80, 255,220,96, 255,196,60),
                ("강아지몽", false, 4, 4, 0, 2, true, 255,244,230, 236,214,186, 120,86,64, 255,206,80),
                ("하늘왕관", true, 0, 1, 1, 0, true, 196,220,244, 150,190,230, 140,186,230, 255,214,96),
                ("여우콩", false, 5, 4, 0, 0, false, 236,150,86, 214,120,64, 196,104,52, 255,214,160),
                ("꽃관몽", true, 0, 1, 4, 0, true, 255,230,160, 255,206,120, 255,214,130, 255,170,120),
                ("마녀콩", true, 0, 1, 2, 2, true, 176,160,214, 120,96,176, 110,86,160, 255,214,96),
                ("아기별여우", false, 5, 0, 0, 0, false, 244,150,78, 230,120,56, 220,110,48, 255,206,120),
                ("보닛몽", true, 2, 4, 4, 0, true, 244,186,196, 220,140,160, 196,120,140, 255,196,160),
                ("노랑리본", true, 0, 2, 4, 0, true, 255,230,150, 255,206,96, 255,214,110, 255,160,176),
                ("솜토끼", true, 1, 0, 0, 0, true, 244,236,230, 230,214,206, 236,220,214, 214,196,186),
                ("보라꽃몽", true, 0, 2, 4, 0, true, 220,196,236, 186,150,214, 176,140,206, 255,186,196),
                ("곰후드콩", false, 3, 4, 0, 0, false, 214,170,120, 186,140,96, 168,120,80, 140,96,64),
                ("새싹몽", true, 0, 0, 10, 0, true, 186,220,150, 140,186,96, 120,168,80, 96,150,64),
                ("점박몽", false, 4, 4, 0, 0, false, 255,236,220, 244,214,196, 150,104,80, 120,80,60),
                ("구름콩", true, 0, 0, 11, 0, true, 230,236,244, 206,214,230, 214,222,236, 176,190,214),
                ("무지개몽", true, 0, 0, 11, 0, true, 214,230,244, 186,214,236, 196,220,236, 255,186,160),
                ("라일락콩", true, 0, 3, 0, 0, true, 214,186,230, 176,140,206, 166,130,196, 196,160,214),
                ("꿀벌몽", false, 0, 0, 8, 0, true, 255,220,96, 244,186,60, 80,60,40, 60,44,32),
                ("딸기콩", true, 0, 2, 6, 0, true, 255,176,186, 244,120,140, 236,110,130, 220,70,90),
                ("복숭별몽", true, 0, 2, 3, 2, true, 255,214,170, 255,186,130, 255,196,140, 255,170,96),
                ("보라리본", true, 0, 2, 4, 0, true, 206,176,230, 170,130,206, 160,120,196, 196,150,220),
                ("하늘리본", true, 0, 2, 0, 0, true, 186,220,236, 140,190,220, 130,180,214, 160,200,220),
                ("노랑왕관", true, 0, 0, 1, 0, true, 255,230,140, 255,206,90, 255,214,100, 255,186,70),
                ("분홍후드", true, 1, 4, 0, 0, true, 255,196,206, 244,150,170, 236,140,160, 255,176,186),
                ("초록잎콩", true, 0, 0, 10, 0, true, 176,214,140, 120,176,86, 110,160,76, 90,140,60),
                ("구름모자", true, 0, 0, 11, 0, true, 236,240,244, 214,220,230, 220,226,236, 186,196,214),
                ("곰인형몽", false, 3, 4, 0, 0, false, 186,140,100, 160,112,76, 140,96,64, 110,74,50),
                ("버섯콩", true, 0, 0, 5, 0, true, 244,230,214, 220,80,80, 210,70,70, 255,220,120),
                ("하늘토끼", true, 1, 0, 0, 0, true, 196,220,240, 150,190,220, 160,196,224, 130,170,206),
                ("분홍토끼", true, 1, 0, 0, 0, true, 255,196,206, 244,150,170, 236,140,164, 255,176,186),
                ("민트토끼", true, 1, 0, 0, 0, true, 186,224,206, 140,196,170, 130,186,160, 110,170,146),
                ("크림곰", false, 3, 4, 0, 0, false, 244,220,186, 220,186,150, 196,160,120, 170,130,96),
                ("병아리콩", true, 0, 0, 1, 0, true, 255,230,120, 255,206,70, 255,214,86, 255,186,50),
                ("밤톨곰", false, 3, 4, 0, 0, false, 168,120,80, 140,96,64, 120,80,52, 96,64,42),
                ("장미토끼", true, 1, 0, 4, 0, true, 255,186,196, 236,130,150, 230,120,140, 255,160,170),
                ("하늘후드", true, 6, 4, 0, 0, true, 186,214,236, 140,180,214, 130,170,206, 110,150,190),
                ("딸기토끼", true, 1, 0, 6, 0, true, 255,176,186, 244,120,140, 236,110,130, 80,160,90),
                ("눈꽃콩", true, 0, 0, 0, 0, true, 214,230,244, 176,206,230, 186,214,236, 150,186,220),
                ("아기양몽", true, 6, 4, 0, 0, true, 244,236,220, 230,214,190, 236,220,200, 196,176,150),
                ("앵두콩", true, 0, 2, 6, 0, true, 255,160,170, 236,90,110, 220,70,90, 180,40,60),
                ("크림모자", true, 0, 0, 7, 0, true, 255,236,214, 244,214,186, 236,206,176, 214,170,140),
                ("마녀몽", true, 0, 1, 2, 2, true, 150,120,196, 96,70,160, 86,60,140, 255,206,80),
                ("노랑병아리", true, 0, 0, 0, 0, true, 255,224,110, 255,196,60, 255,206,76, 255,176,40),
                ("연보라콩", true, 0, 0, 0, 0, true, 220,200,236, 186,156,214, 176,146,206, 156,126,190),
                ("금발몽", true, 0, 1, 1, 0, true, 255,230,160, 255,206,110, 255,214,120, 255,186,80),
                ("보라콩", true, 2, 0, 0, 0, true, 196,160,220, 150,110,186, 140,100,176, 120,86,160),
                ("햇살콩", true, 0, 0, 0, 0, true, 255,220,90, 255,186,50, 255,196,60, 255,160,40),
                ("분홍포니", true, 0, 2, 0, 0, true, 255,186,196, 244,140,160, 236,130,150, 255,166,176),
                ("밤색몽", true, 0, 0, 7, 0, true, 196,150,110, 160,110,76, 140,96,64, 110,74,50),
                ("다람콩", false, 3, 4, 0, 0, false, 186,140,96, 150,106,70, 130,90,58, 100,68,44),
                ("보라곰콩", false, 3, 4, 0, 0, false, 186,150,206, 150,110,176, 130,96,156, 110,80,136),
                ("노랑곰몽", false, 3, 4, 0, 0, false, 255,220,140, 244,186,90, 230,170,76, 196,140,56),
                ("여우후드", false, 5, 4, 0, 0, false, 236,140,70, 214,110,50, 196,96,42, 160,76,36),
                ("하늘단발", true, 0, 0, 0, 0, true, 176,210,236, 120,170,210, 110,160,200, 90,140,186),
                ("크림꽃콩", true, 0, 0, 4, 0, true, 255,236,220, 244,214,190, 236,206,180, 220,160,140),
                ("초록콩", true, 0, 0, 10, 0, true, 166,206,130, 110,166,80, 96,150,70, 76,130,56),
                ("하늘고양이", false, 2, 4, 0, 0, false, 176,214,230, 120,176,206, 110,160,190, 90,140,170),
                ("꿀벌콩", false, 0, 0, 8, 0, true, 255,214,80, 244,176,50, 70,52,36, 50,38,28),
                ("사과몽", true, 0, 0, 9, 0, true, 236,90,96, 196,50,60, 180,40,50, 80,150,70),
                ("보라고양이", false, 2, 4, 0, 0, false, 186,150,214, 140,100,176, 120,86,156, 100,70,136),
                ("민트고양이", false, 2, 4, 0, 0, false, 176,214,186, 120,176,140, 100,156,120, 80,136,100),
                ("분홍고양이", false, 2, 4, 0, 0, false, 255,186,196, 236,140,160, 220,120,140, 196,100,120),
                ("하늘고양이콩", false, 2, 4, 0, 0, false, 166,206,230, 110,160,200, 96,146,186, 76,126,166),
                ("장미고양이", false, 2, 4, 4, 0, false, 255,176,186, 230,120,140, 214,100,120, 186,80,100),
                ("분홍고양이몽", false, 2, 4, 0, 0, false, 255,196,206, 244,150,170, 230,130,150, 206,110,130),
                ("초록멜빵", true, 0, 0, 0, 0, false, 196,150,110, 120,160,90, 90,70,50, 70,54,40),
                ("벚꽃콩", true, 0, 1, 4, 0, true, 255,196,206, 244,150,170, 236,140,160, 255,176,150),
                ("판다몽", false, 3, 4, 0, 0, false, 244,244,240, 60,56,54, 40,36,34, 30,28,26),
                ("하늘방울", true, 0, 0, 0, 0, true, 186,220,236, 140,186,214, 150,196,220, 120,170,200),
                ("노랑고양이", false, 2, 0, 0, 0, false, 255,220,120, 244,186,70, 230,170,60, 196,140,46),
                ("밤하늘콩", true, 0, 0, 7, 0, true, 176,140,110, 120,86,64, 90,64,48, 70,50,38),
                ("보라곰몽", false, 3, 4, 0, 0, false, 186,150,206, 146,106,176, 126,90,156, 106,74,136),
                ("새싹후드", true, 6, 4, 10, 0, true, 176,214,140, 120,176,86, 100,156,70, 80,136,56),
                ("크림고양이", false, 2, 0, 0, 0, false, 255,236,214, 244,214,186, 230,196,160, 206,170,136),
                ("꽃노랑몽", true, 0, 1, 4, 0, true, 255,224,140, 255,196,90, 255,206,100, 255,170,80),
                ("하늘구름콩", true, 0, 0, 11, 0, true, 196,220,240, 150,186,220, 160,196,224, 130,170,206),
                ("버섯몽", true, 0, 0, 5, 0, true, 244,230,214, 210,70,70, 196,60,60, 255,214,110),
                ("딸기모자", true, 0, 0, 6, 0, true, 255,186,176, 230,90,90, 210,70,70, 80,150,70),
                ("탐험곰", false, 3, 4, 7, 3, false, 176,130,90, 140,96,64, 110,74,50, 90,60,40),
                ("아기토끼", true, 1, 0, 0, 0, true, 230,220,230, 196,176,206, 186,166,196, 166,146,180),
                ("물방울콩", true, 0, 0, 0, 0, true, 150,200,230, 90,150,196, 80,140,186, 60,120,170),
                ("빨간모자", true, 0, 0, 7, 0, true, 255,186,176, 210,70,70, 196,60,60, 160,46,50),
                ("노랑고양이콩", false, 2, 0, 0, 0, false, 255,214,110, 244,176,60, 220,150,50, 186,120,40),
                ("보라쥐몽", false, 3, 4, 0, 0, false, 186,150,206, 140,100,176, 120,86,156, 96,66,130),
                ("하늘쥐콩", false, 3, 4, 0, 0, false, 166,206,230, 110,160,200, 96,140,180, 76,120,160),
                ("보라고양이콩", false, 2, 4, 0, 0, false, 176,140,206, 130,90,170, 110,76,150, 90,60,130),
                ("다람쥐몽", false, 3, 4, 0, 0, false, 196,150,100, 160,110,70, 140,96,60, 110,74,46),
                ("잎사귀콩", true, 0, 0, 10, 0, true, 156,196,110, 100,156,70, 86,140,60, 66,120,46),
                ("탐험모자", true, 0, 0, 7, 3, false, 196,160,120, 150,110,76, 120,86,60, 96,68,46)
            };
            if (rows.Length != Count) throw new InvalidOperationException("Need 100 sheet dolls.");
            var looks = new DollLook[Count];
            var names = new HashSet<string>();
            for (int id = 0; id < Count; id++)
            {
                var row = rows[id];
                var card = DollCards.Get(id);
                if (!names.Add(card.Name) || card.Name.Contains("핑") || card.Name.Contains("티니"))
                    throw new InvalidOperationException("Doll name is not original: " + card.Name);
                int rarity = card.Rank;
                int form = id == 11 ? 1 : id == 28 || id == 68 ? 2 : id == 43 || id == 53 ? 3 : id == 57 ? 4 : id == 78 ? 5 : id == 76 ? 6 : 0;
                int hairStyle = id == 76 ? 3 : row.hair;
                looks[id] = new DollLook(id, card.Name, rarity, row.fairy, row.ears, hairStyle, row.hat, row.prop, row.wings, form,
                    (byte)row.br, (byte)row.bg, (byte)row.bb, (byte)row.cr, (byte)row.cg, (byte)row.cb,
                    (byte)row.hr, (byte)row.hg, (byte)row.hb, (byte)row.ar, (byte)row.ag, (byte)row.ab);
            }
            return looks;
        }
    }

    public sealed class DollBook
    {
        public const int StarCost = 1;
        private readonly bool[] owned = new bool[DollCatalog.Count];

        public int OwnedCount { get; private set; }
        public int SpentStars { get; private set; }

        public bool Owns(int id) => (uint)id < DollCatalog.Count && owned[id];
        public int AvailableStars(int earned) => Math.Max(0, earned - SpentStars);

        public bool TrySpend(int earned)
        {
            if (AvailableStars(earned) < StarCost) return false;
            SpentStars += StarCost;
            return true;
        }

        public void Award(int id)
        {
            if ((uint)id >= DollCatalog.Count || owned[id]) return;
            owned[id] = true;
            OwnedCount++;
        }

        public int Choose(int roll)
        {
            int rarity = RollRarity(roll);
            int picked = Pick(rarity, roll, true);
            if (picked >= 0) return picked;
            picked = Pick(-1, roll, true);
            if (picked >= 0) return picked;
            return Math.Abs(roll) % DollCatalog.Count;
        }

        public string EncodeOwned()
        {
            var bytes = new byte[(DollCatalog.Count + 7) / 8];
            for (int i = 0; i < owned.Length; i++)
                if (owned[i]) bytes[i >> 3] |= (byte)(1 << (i & 7));
            return Convert.ToBase64String(bytes);
        }

        public void Load(string ownedText, int spent)
        {
            Array.Clear(owned, 0, owned.Length);
            OwnedCount = 0;
            SpentStars = Math.Max(0, spent);
            if (string.IsNullOrEmpty(ownedText)) return;
            byte[] bytes;
            try { bytes = Convert.FromBase64String(ownedText); }
            catch (FormatException) { return; }
            int bitCount = bytes.Length * 8;
            if (bitCount >= DollCatalog.LegacyCount)
            {
                // Old 1000-doll saves keep the child's progress as the first owned sheet dolls.
                int kept = 0;
                int limit = Math.Min(DollCatalog.LegacyCount, bitCount);
                for (int i = 0; i < limit; i++)
                    if ((bytes[i >> 3] & (1 << (i & 7))) != 0) kept++;
                for (int i = 0; i < Math.Min(kept, DollCatalog.Count); i++) Award(i);
                return;
            }
            int current = Math.Min(owned.Length, bitCount);
            for (int i = 0; i < current; i++)
                if ((bytes[i >> 3] & (1 << (i & 7))) != 0) Award(i);
        }

        // Higher grades stay rare. E is the common pull, SS is the rarest.
        private static int RollRarity(int roll)
        {
            int n = Math.Abs(roll) % 1000;
            if (n < 8) return 6;
            if (n < 30) return 5;
            if (n < 80) return 4;
            if (n < 170) return 3;
            if (n < 320) return 2;
            if (n < 560) return 1;
            return 0;
        }

        private int Pick(int rarity, int roll, bool missingOnly)
        {
            int start = Math.Abs(roll / 7) % DollCatalog.Count;
            for (int step = 0; step < DollCatalog.Count; step++)
            {
                int id = (start + step) % DollCatalog.Count;
                if (missingOnly && owned[id]) continue;
                if (rarity >= 0 && DollCatalog.RarityOf(id) != rarity) continue;
                return id;
            }
            return -1;
        }
    }
}
