using System;

namespace Taltalk.Core
{
    public sealed class AdventureTrail
    {
        private const float TrailStart = -2;
        private const float MeetDistance = 2.1f;
        private const float Speed = 4.5f;

        public AdventureTrail(int questionIndex, int round, int seed = 0)
        {
            Position = Destination = TrailStart + questionIndex % 2 * 8.4f + (round % 3) * .6f;
            MonsterZ = Position + 7.4f + ((questionIndex % 4 + round % 4) % 4) * .85f;

            Species = Pick(questionIndex, seed ^ round, 6);
            Forest = Pick(questionIndex, seed ^ round ^ 0x53AC, 4);
        }

        public int Species { get; }
        public int Forest { get; }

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

        public float Position { get; private set; }
        public float MonsterZ { get; }
        private float Destination { get; set; }
        private int lane;
        public float LaneOffset { get; private set; }
        public bool Arrived => Position >= MonsterZ - MeetDistance;
        public bool IsWalking => Position < Destination;

        // The monster blocks the trail at a fixed distance, including when the player holds forward.
        public void WalkForward()
        {
            if (!IsWalking && !Arrived) Destination = MonsterZ - MeetDistance;
        }

        public void ChangeLane(int direction)
        {
            if (!Arrived) lane = Math.Clamp(lane + Math.Sign(direction), -1, 1);
        }

        public void Advance(float seconds)
        {
            if (!(seconds > 0)) return;
            float delta = Math.Min(seconds, .10f);
            Position = Math.Min(Position + delta * Speed, Destination);
            float target = lane * .59f;
            float remaining = target - LaneOffset;
            LaneOffset += Math.Sign(remaining) * Math.Min(Math.Abs(remaining), delta * 3);
        }
    }
}
