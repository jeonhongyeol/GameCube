using System;

namespace Taltalk.Core
{
    public sealed class AdventureTrail
    {
        private const float TrailStart = -2;
        private const float MeetDistance = 2.1f;
        private const float Step = 3.5f;
        private const float Speed = 4.5f;

        public AdventureTrail(int questionIndex, int round)
        {
            Position = Destination = TrailStart + questionIndex % 2 * 8.4f + (round % 3) * .6f;
            MonsterZ = Position + 7.4f + ((questionIndex % 4 + round % 4) % 4) * .85f;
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
            if (!IsWalking && !Arrived) Destination = Math.Min(Position + Step, MonsterZ - MeetDistance);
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
