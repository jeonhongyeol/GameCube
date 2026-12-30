using System;
using System.Collections.Generic;

namespace Taltalk.Core
{
    // Shelf numbers start at one. Saved IDs and portrait filenames stay zero-based.
    public readonly struct DollLook
    {
        public readonly int Id;
        public readonly string Name;
        public readonly int Rarity;
        public readonly IReadOnlyList<string> Fabrics;
        public readonly IReadOnlyList<string> Parts;

        internal DollLook(int id, string[] fields)
        {
            Id = id;
            Name = DollCards.Get(id).Name;
            Rarity = DollCards.Get(id).Rank;
            Fabrics = Array.AsReadOnly(new ArraySegment<string>(fields, 1, 6).ToArray());
            Parts = Array.AsReadOnly(new ArraySegment<string>(fields, 7, fields.Length - 7).ToArray());
        }

        public string RarityName => DollCards.Grades[Rarity] + "등급";
        public string IconCue => "Doll" + Id.ToString("00");
        public DollCard Card => DollCards.Get(Id);
    }

    public static class DollCatalog
    {
        public const int Count = 100;
        public const int PageSize = 10;
        public const int LegacyCount = 1000;
        private static DollLook[] looks;

        public static bool Ready => looks != null;

        public static DollLook Get(int id)
        {
            if ((uint)id >= Count) throw new ArgumentOutOfRangeException(nameof(id));
            if (looks == null) throw new InvalidOperationException("Load the plush collection first.");
            return looks[id];
        }

        public static int RarityOf(int id) => Get(id).Rarity;

        public static void Reload(string styles)
        {
            var loaded = new DollLook[Count];
            var designs = new HashSet<string>();
            foreach (string line in styles.Split('\n'))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var fields = line.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (fields.Length < 9 || fields[7] != "Base" ||
                    !int.TryParse(fields[0], out int number) || number < 1 || number > Count ||
                    loaded[number - 1].Name != null)
                    throw new InvalidOperationException("Invalid plush design: " + line);
                var look = new DollLook(number - 1, fields);
                foreach (string fabric in look.Fabrics)
                    if (fabric.Length != 6 || !uint.TryParse(fabric, System.Globalization.NumberStyles.HexNumber,
                        System.Globalization.CultureInfo.InvariantCulture, out _))
                        throw new InvalidOperationException("Invalid fabric for " + look.Name);
                var pieces = new SortedSet<string>(look.Parts, StringComparer.Ordinal);
                if (pieces.Count != look.Parts.Count || !designs.Add(string.Join("", look.Fabrics) + string.Join(" ", pieces)))
                    throw new InvalidOperationException("Duplicate plush or part: " + look.Name);
                loaded[look.Id] = look;
            }
            if (designs.Count != Count) throw new InvalidOperationException("Incomplete plush collection.");
            looks = loaded;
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
