using System;

namespace Taltalk.Core
{
    public sealed class AdventureTrail
    {
        private const float TrailStart = -2;
        private const float MeetDistance = 2.1f;
        private const float Speed = 4.5f;

        public AdventureTrail(int questionIndex, int round, int seed = 0, long regionOffset = 0)
        {
            Position = Destination = TrailStart + questionIndex % 2 * 8.4f + (round % 3) * .6f;
            StartZ = Position;
            MonsterZ = Position + 7.4f + ((questionIndex % 4 + round % 4) % 4) * .85f;

            Species = Pick(questionIndex, seed ^ round, 6);
            LayoutSeed = unchecked(seed * 397 ^ questionIndex * 7919 ^ round * 104729);
            long step = regionOffset + questionIndex;
            Forest = RegionAt(step, seed);
            NextRegion = RegionAt(step + 1, seed);
        }

        public int Species { get; }
        public int LayoutSeed { get; }
        public string Vista => "TrailVista" + Forest;
        public int Forest { get; }
        public int NextRegion { get; }

        // Each quartet has its own seed. A boundary swap never changes its last entry,
        // so even a very long daily run only needs the previous and current quartet.
        private static int RegionAt(long step, int seed)
        {
            long group = step / 4;
            int SeedFor(long index) => unchecked((int)(index * 7919) ^ seed ^ 0x53AC);
            int offset = (int)(step % 4);
            int key = SeedFor(group);
            if (group > 0 && offset < 2 && Pick(0, key, 4) == Pick(3, SeedFor(group - 1), 4))
                offset = 1 - offset;
            return Pick(offset, key, 4);
        }

        // Rebuild the short shuffled bags from the saved deck seed on resume.
        private static int Pick(int index, int seed, int count)
        {
            var random = new Random(seed);
            var order = new int[count];
            for (int i = 0; i < count; i++) order[i] = i;
            int last = -1;
            for (int batch = 0; batch <= index / count; batch++)
            {
                for (int i = count - 1; i > 0; i--)
                {
                    int j = random.Next(i + 1);
                    (order[i], order[j]) = (order[j], order[i]);
                }
                if (order[0] == last) (order[0], order[1]) = (order[1], order[0]);
                last = order[count - 1];
            }
            return order[index % count];
        }

        public void Meet()
        {
            Position = Destination = MonsterZ - MeetDistance;
        }

        private float StartZ { get; }
        public float Progress => (Position - StartZ) / (MonsterZ - MeetDistance - StartZ);
        public float Position { get; private set; }
        public float MonsterZ { get; }
        private float Destination { get; set; }
        public bool Arrived => Position >= MonsterZ - MeetDistance;
        public bool IsWalking => Position < Destination;

        // The monster blocks the trail at a fixed distance, including when the player holds forward.
        public void WalkForward()
        {
            if (!IsWalking && !Arrived) Destination = MonsterZ - MeetDistance;
        }

        public void Advance(float seconds)
        {
            if (!(seconds > 0)) return;
            float delta = Math.Min(seconds, .10f);
            Position = Math.Min(Position + delta * Speed, Destination);
        }
    }
}
