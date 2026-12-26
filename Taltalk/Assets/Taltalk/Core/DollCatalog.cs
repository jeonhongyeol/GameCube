using System;
using System.Collections.Generic;

namespace Taltalk.Core
{
    // Original pastel fairies and animals. Names and shapes are generated from the id,
    // so the collection stays small on disk and looks the same on every device.
    public readonly struct DollLook
    {
        public readonly int Id;
        public readonly string Name;
        public readonly int Rarity;
        public readonly bool Fairy;
        public readonly int Species;
        public readonly int Hair;
        public readonly int Outfit;
        public readonly int Prop;
        public readonly byte BodyR, BodyG, BodyB;
        public readonly byte ClothR, ClothG, ClothB;
        public readonly byte HairR, HairG, HairB;
        public readonly byte AccentR, AccentG, AccentB;

        public DollLook(int id, string name, int rarity, bool fairy, int species, int hair, int outfit, int prop,
            byte bodyR, byte bodyG, byte bodyB, byte clothR, byte clothG, byte clothB,
            byte hairR, byte hairG, byte hairB, byte accentR, byte accentG, byte accentB)
        {
            Id = id; Name = name; Rarity = rarity; Fairy = fairy; Species = species;
            Hair = hair; Outfit = outfit; Prop = prop;
            BodyR = bodyR; BodyG = bodyG; BodyB = bodyB;
            ClothR = clothR; ClothG = clothG; ClothB = clothB;
            HairR = hairR; HairG = hairG; HairB = hairB;
            AccentR = accentR; AccentG = accentG; AccentB = accentB;
        }

        public string RarityName => Rarity == 3 ? "반짝" : Rarity == 2 ? "귀함" : Rarity == 1 ? "예쁨" : "보통";
        public string KindName => Fairy ? "요정" : "동물";
    }

    public static class DollCatalog
    {
        public const int Count = 1000;
        public const int PageSize = 20;

        private static readonly string[] FairyHue =
        {
            "분홍", "노랑", "보라", "하늘", "민트", "복숭", "살구", "라일", "구름", "별빛",
            "달빛", "햇살", "이슬", "꽃잎", "솜털", "앵두", "자두", "모과", "유자", "수박",
            "메론", "체리", "포도", "레몬", "망고"
        };

        private static readonly string[] FairyTail =
        {
            "콩", "몽", "솜", "별", "빛", "방울", "요정", "구슬", "리본", "날개",
            "왕관", "꽃신", "진주", "사탕", "쿠키", "젤리", "푸딩", "과자", "도넛", "마카"
        };

        private static readonly string[] AnimalKind =
        {
            "토끼", "곰돌", "고양", "멍멍", "펭귄", "여우", "판다", "다람", "삐약", "오리",
            "양털", "햄찌", "부엉", "고슴", "사슴", "기린", "코알", "수달", "물범", "참새",
            "앵무", "거북", "고래", "물개", "하마"
        };

        private static readonly string[] AnimalTail =
        {
            "콩", "몽", "솜", "별", "콩이", "몽이", "솜이", "별이", "콩콩", "몽몽",
            "솜솜", "별별", "콩돌", "몽실", "솜실", "별실", "콩단추", "몽단추", "솜단추", "별단추"
        };

        private static readonly byte[][] Pastel =
        {
            new byte[] { 255, 176, 196 }, new byte[] { 255, 214, 140 }, new byte[] { 206, 176, 232 },
            new byte[] { 156, 206, 236 }, new byte[] { 164, 220, 196 }, new byte[] { 255, 196, 168 },
            new byte[] { 255, 228, 176 }, new byte[] { 196, 184, 232 }, new byte[] { 232, 232, 236 },
            new byte[] { 255, 236, 168 }, new byte[] { 188, 214, 236 }, new byte[] { 255, 220, 150 },
            new byte[] { 176, 220, 214 }, new byte[] { 244, 188, 196 }, new byte[] { 220, 206, 188 },
            new byte[] { 236, 120, 132 }, new byte[] { 176, 132, 188 }, new byte[] { 214, 196, 140 },
            new byte[] { 236, 214, 120 }, new byte[] { 120, 188, 132 }, new byte[] { 168, 214, 140 },
            new byte[] { 232, 112, 124 }, new byte[] { 156, 120, 188 }, new byte[] { 236, 220, 120 },
            new byte[] { 244, 176, 96 }
        };

        private static readonly DollLook[] Looks = Build();

        public static DollLook Get(int id)
        {
            if ((uint)id >= Count) throw new ArgumentOutOfRangeException(nameof(id));
            return Looks[id];
        }

        public static int RarityOf(int id) => Get(id).Rarity;

        private static DollLook[] Build()
        {
            var looks = new DollLook[Count];
            var names = new HashSet<string>();
            for (int id = 0; id < Count; id++)
            {
                bool fairy = id < 500;
                int local = fairy ? id : id - 500;
                string name = fairy
                    ? FairyHue[local / 20] + FairyTail[local % 20]
                    : AnimalKind[local / 20] + AnimalTail[local % 20];
                if (!names.Add(name) || name.IndexOf("핑", StringComparison.Ordinal) >= 0 ||
                    name.IndexOf("티니", StringComparison.Ordinal) >= 0)
                    throw new InvalidOperationException("Doll name is not original: " + name);
                int band = id % 20;
                int rarity = band == 0 ? 3 : band <= 2 ? 2 : band <= 7 ? 1 : 0;
                var body = Pastel[fairy ? local / 20 : (local / 20 + 7) % Pastel.Length];
                var cloth = Pastel[(id / 3 + 5) % Pastel.Length];
                var hair = fairy ? Pastel[(local / 20 + 3) % Pastel.Length] : Darker(body);
                var accent = Pastel[(id / 11 + 9) % Pastel.Length];
                looks[id] = new DollLook(id, name, rarity, fairy, fairy ? local % 8 : local / 20 % 8,
                    fairy ? local % 6 : local % 5, id % 5, id % 6,
                    body[0], body[1], body[2], cloth[0], cloth[1], cloth[2],
                    hair[0], hair[1], hair[2], accent[0], accent[1], accent[2]);
            }
            return looks;
        }

        private static byte[] Darker(byte[] color) => new[]
        {
            (byte)(color[0] * 3 / 4), (byte)(color[1] * 3 / 4), (byte)(color[2] * 3 / 4)
        };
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

        // Prefer a doll the child does not have yet. Rarity is rolled first.
        public int Choose(int roll)
        {
            int rarity = RollRarity(roll);
            int picked = Pick(rarity, roll, missingOnly: true);
            if (picked >= 0) return picked;
            picked = Pick(-1, roll, missingOnly: true);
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
            int limit = Math.Min(owned.Length, bytes.Length * 8);
            for (int i = 0; i < limit; i++)
                if ((bytes[i >> 3] & (1 << (i & 7))) != 0) Award(i);
        }

        private static int RollRarity(int roll)
        {
            int n = Math.Abs(roll) % 100;
            if (n < 4) return 3;
            if (n < 14) return 2;
            if (n < 40) return 1;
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
