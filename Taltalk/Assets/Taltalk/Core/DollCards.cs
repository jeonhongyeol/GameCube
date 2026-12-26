using System;
using System.Collections.Generic;

namespace Taltalk.Core
{
    // Card text for one sheet doll. Names and stories live in DollCards.txt.
    public readonly struct DollCard
    {
        public readonly int Id;
        public readonly string Name;
        public readonly string Grade;
        public readonly int Rank;
        public readonly string Likes;
        public readonly string Skill;
        public readonly string Personality;
        public readonly string Intro;

        public DollCard(int id, string name, string grade, int rank, string likes, string skill, string personality, string intro)
        {
            Id = id; Name = name; Grade = grade; Rank = rank;
            Likes = likes; Skill = skill; Personality = personality; Intro = intro;
        }
    }

    public static class DollCards
    {
        public static readonly string[] Grades = { "E", "D", "C", "B", "A", "S", "SS" };
        private static DollCard[] cards;

        public static bool Ready => cards != null;

        public static void Load(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) throw new InvalidOperationException("Doll card data is empty.");
            var loaded = new DollCard[DollCatalog.Count];
            var seen = new bool[DollCatalog.Count];
            var names = new HashSet<string>();
            foreach (string raw in text.Replace("\r", "").Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                string[] parts = line.Split('\t');
                if (parts.Length != 7) throw new InvalidOperationException("Doll card row needs 7 fields: " + line);
                if (!int.TryParse(parts[0], out int id) || (uint)id >= DollCatalog.Count)
                    throw new InvalidOperationException("Doll card id is out of range: " + parts[0]);
                int rank = RankOf(parts[2]);
                if (rank < 0) throw new InvalidOperationException("Doll grade is unknown: " + parts[2]);
                if (!parts[1].EndsWith("콩") || parts[1].Contains("핑") || parts[1].Contains("티니") || !names.Add(parts[1]))
                    throw new InvalidOperationException("Doll name is not an original 콩 name: " + parts[1]);
                if (CountSentences(parts[6]) < 2)
                    throw new InvalidOperationException("Doll intro needs two or three sentences: " + parts[1]);
                loaded[id] = new DollCard(id, parts[1], parts[2], rank, parts[3], parts[4], parts[5], parts[6]);
                seen[id] = true;
            }
            for (int id = 0; id < seen.Length; id++)
                if (!seen[id]) throw new InvalidOperationException("Missing doll card " + id);
            cards = loaded;
        }

        public static DollCard Get(int id)
        {
            if (cards == null) throw new InvalidOperationException("Load doll card data first.");
            if ((uint)id >= cards.Length) throw new ArgumentOutOfRangeException(nameof(id));
            return cards[id];
        }

        public static int RankOf(string grade)
        {
            for (int i = 0; i < Grades.Length; i++)
                if (Grades[i] == grade) return i;
            return -1;
        }

        private static int CountSentences(string intro)
        {
            int count = 0;
            foreach (char ch in intro)
                if (ch == '.' || ch == '!' || ch == '?') count++;
            return count;
        }
    }
}
