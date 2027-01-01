using System;

namespace Taltalk.Core
{
    public sealed class AdventureTrail
    {
        // Foot-level pivots. Small wings, tall ears and long necks stay in proportion.
        private static readonly (string Model, float Scale)[] Friends =
        {
            ("Dragonling", 0.94f), ("LeafFox", 0.91f), ("BerryBear", 0.87f), ("LionCub", 0.99f), ("SnowYeti", 1.04f),
            ("WingPig", 0.94f), ("AcornSquirrel", 0.91f), ("MintTurtle", 0.87f), ("Lamb", 0.99f), ("Owl", 1.04f),
            ("Elephant", 0.94f), ("Bee", 0.91f), ("Seal", 0.87f), ("Hedgehog", 0.99f), ("JellyCat", 1.04f),
            ("Calf", 0.94f), ("MintBat", 0.91f), ("Raccoon", 0.87f), ("Axolotl", 0.99f), ("RedPanda", 1.04f),
            ("LilacBunny", .94f)
        };
        public static int SpeciesCount => Friends.Length;
        public string FriendModel => Friends[Species].Model;
        public float FriendScale { get; }
        public bool Hovers => FriendModel is "Bee" or "MintBat" or "WingPig";

        public float QuizScale(float width, float height) =>
            Math.Min(.63f * FriendScale, Math.Min(1.06f / width, 1.12f / height));

        private const float TrailStart = -2;
        private const float MeetDistance = 2.1f;
        private const float Speed = 4.5f;

        public AdventureTrail(int questionIndex, int round, int seed = 0, long regionOffset = 0)
        {
            Position = Destination = TrailStart + questionIndex % 2 * 8.4f + (round % 3) * .6f;
            StartZ = Position;
            MonsterZ = Position + 7.4f + ((questionIndex % 4 + round % 4) % 4) * .85f;

            LayoutSeed = unchecked(seed * 397 ^ questionIndex * 7919 ^ round * 104729);
            long step = regionOffset + questionIndex;
            Species = ShuffledAt(step, seed, SpeciesCount);
            FriendScale = Friends[Species].Scale * (.95f + new Random(LayoutSeed ^ 0x7193).Next(11) * .01f);
            Forest = ShuffledAt(step, seed ^ 0x53AC, 4);
            NextRegion = ShuffledAt(step + 1, seed ^ 0x53AC, 4);
        }

        public int Species { get; }
        public int LayoutSeed { get; }
        public string Vista => "TrailVista" + Forest;
        public int Forest { get; }
        public int NextRegion { get; }

        // Only swap the first two slots at a repeat boundary. The previous bag's
        // last slot is thus stable even when resuming across daily rounds.
        private static int ShuffledAt(long step, int seed, int count)
        {
            long group = step / count;
            int offset = (int)(step % count);
            int[] Bag(long index)
            {
                var random = new Random(unchecked((int)(index * 7919) ^ seed));
                var order = new int[count];
                for (int i = 0; i < count; i++) order[i] = i;
                for (int i = count - 1; i > 0; i--)
                {
                    int j = random.Next(i + 1);
                    (order[i], order[j]) = (order[j], order[i]);
                }
                return order;
            }
            var bag = Bag(group);
            if (group > 0 && offset < 2 && bag[0] == Bag(group - 1)[count - 1])
                offset = 1 - offset;
            return bag[offset];
        }

        public void Meet()
        {
            Position = Destination = MonsterZ - MeetDistance;
        }

        public float StartZ { get; }
        public const float FieldOfView = 46;
        public System.Numerics.Vector3 CameraSeat => new System.Numerics.Vector3(-1.65f, 3.24f, StartZ - 5.55f);
        public static System.Numerics.Vector3 ViewDirection => new System.Numerics.Vector3(1.53f, -2.47f, 8.52f);
        // Approach on the right so the guide does not hide the smaller visitor or the escape route.
        public float GuideX => .62f * Progress * Progress * (3 - 2 * Progress);
        public float DistanceWalked => Position - StartZ;
        public float Progress => DistanceWalked / (MonsterZ - MeetDistance - StartZ);
        // Leave enough clearance for the widest animal between the doors.
        public const float Hinge = 1.93f;
        public const float GateOffset = 5.35f;
        public float GateZ => MonsterZ + GateOffset;
        public static float OpenAngle(float progress)
        {
            float t = Math.Max(0, Math.Min(1, (progress-.04f)/.42f));
            float settle = Math.Max(0, Math.Min(1, (progress-.46f)/.14f));
            return 98*t*t*(3-2*t) - 7*settle*settle*(3-2*settle);
        }

        public static (float X, float Z, float Distance, float Hop, float Heading) EscapePose(float progress)
        {
            if (progress <= 0) return (-1.12f, 0, 0, 0, 180);
            if (progress >= 1) return (0, 8, 1, 0, 180);

            float t = progress;
            float distance = t*t*(3-2*t);
            // Steer into the middle before the widest part of the animal reaches the arch.
            float lateral = (1-distance)*(1-distance);
            float z = 8 * distance;
            float clearance = Math.Min(1, Math.Abs(z - GateOffset) / 2.4f);
            float hop = (.09f + .29f * clearance * clearance) * Math.Abs((float)Math.Sin(t * 5 * Math.PI));
            float heading = 180 + (float)(Math.Atan(.56f * lateral * (1 - distance)) * 180 / Math.PI);
            return (-1.12f * lateral * lateral, z, distance, hop, heading);
        }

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
