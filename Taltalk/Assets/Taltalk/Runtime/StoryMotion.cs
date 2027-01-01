using System.Collections.Generic;
using Taltalk.Core;
using UnityEngine;

namespace Taltalk
{
    internal sealed partial class ToyStage
    {
        private sealed class DriftingToy
        {
            public Toy Toy;
            public Vector2 Drift;
            public float Size, Phase, Speed;
            public float Life, Age;
            public bool Confetti;
        }

        private static readonly Vector2[] EdgePositions =
        {
            new Vector2(.045f,.52f), new Vector2(.095f,.68f), new Vector2(.265f,.37f),
            new Vector2(.319f,.70f), new Vector2(.91f,.62f), new Vector2(.952f,.45f),
            new Vector2(.939f,.25f), new Vector2(.104f,.249f)
        };
        private static readonly Color32[] ConfettiColors =
        {
            new Color32(255, 194, 81, 255), new Color32(107, 193, 190, 255),
            new Color32(240, 139, 123, 255), new Color32(179, 150, 216, 255)
        };
        private readonly List<DriftingToy> drifting = new List<DriftingToy>();
        private readonly List<(Toy Insect, Transform Left, Transform Right)> butterflies = new List<(Toy, Transform, Transform)>();
        private float flightAge;
        private Mesh starMesh;
        private Vector2 sparkOrigin;
        private float sparkTime = float.NegativeInfinity;
        private CompanionActor catcher;
        internal bool CatchInProgress => catcher != null && catcher.Cheer < .94f;
        private Transform[] rewardTrail;
        private bool caught;

        internal void Decorate(string theme, bool animate)
        {
            if (!animate) return;

            for (int i = 0; i < EdgePositions.Length; i++)
            {
                Vector2 at = EdgePositions[i];
                Color32 color;
                string name;
                Vector2 drift;
                switch (theme)
                {
                    case "Meadow":
                    case "Rest":
                    case "Hub":
                        color = i % 2 == 0 ? new Color32(255, 219, 105, 255) : new Color32(255, 245, 164, 255);
                        name = "Firefly";
                        drift = new Vector2(.022f, .024f);
                        break;
                    case "SpaceClean":
                        color = i % 2 == 0 ? new Color32(189, 215, 255, 255) : new Color32(255, 221, 121, 255);
                        name = "Starlight";
                        drift = new Vector2(.012f, .02f);
                        break;
                    case "CreekClean":
                        color = i % 2 == 0 ? new Color32(161, 226, 247, 255) : new Color32(220, 251, 247, 255);
                        name = "Stream glint";
                        at = new Vector2(.082f + i * .025f, .386f + i * .016f);
                        drift = new Vector2(.022f, .007f);
                        break;
                    case "Garden":
                    case "WritingGarden":
                        if (i is 2 or 3 or 6) continue;
                        color = new Color32(255, 247, 201, 255);
                        name = "Cloud sparkle";
                        drift = new Vector2(.018f, .026f);
                        break;
                    default:
                        color = i % 2 == 0 ? new Color32(255, 194, 101, 255) : new Color32(202, 237, 143, 255);
                        name = "Sunlit fleck";
                        drift = new Vector2(.018f, .039f);
                        break;
                }

                // Keep the play area clear; vary the lights within the scenery margins.
                at += Random.insideUnitCircle * .014f;
                float size = Random.Range(.073f, .136f);
                var toy = Root(name, at.x, at.y, size);
                toy.KeepOnRefresh = true;
                Model(toy, name + " mesh", StoryStar(), color);
                drifting.Add(new DriftingToy { Toy = toy, Drift = drift * Random.Range(.7f, 1.15f),
                    Size = size, Phase = Random.Range(0f, 2 * Mathf.PI), Speed = Random.Range(.55f, 1.3f) });
            }
            if (theme is "OrchardClean" or "RailwayMeadow" or "Hub" || (theme == "Meadow" && Random.value < .5f))
            {
                Butterfly(.064f, Random.Range(.37f, .61f), .40f, ConfettiColors[Random.Range(0, ConfettiColors.Length)]);
                if (theme != "Meadow")
                    Butterfly(.948f, Random.Range(.55f, .68f), .32f, new Color32(219, 145, 209, 255));
            }
        }

        internal void SparkleAt(Vector2 point, bool animate)
        {
            if (!animate) return;
            sparkOrigin = point;
            sparkTime = flightAge;
            int count = Mathf.Min(5, 24 - drifting.Count);
            for (int i = 0; i < count; i++)
            {
                float angle = i * 2 * Mathf.PI / count + .24f;
                var direction = new Vector2(Mathf.Cos(angle) * .088f / Mathf.Max(1, lastAspect), Mathf.Sin(angle) * .088f);
                var toy = Root("Success spark", point.x, point.y, .18f);
                Model(toy, "Spark mesh", StoryStar(), i % 2 == 0 ? new Color32(255, 206, 75, 255) : new Color32(255, 248, 196, 255));
                drifting.Add(new DriftingToy { Toy = toy, Drift = direction, Phase = i, Size = .18f, Life = .55f });
            }
        }

        private void SendReward(CompanionActor actor)
        {
            catcher = actor;
            caught = false;
            if (flightAge - sparkTime > .1f) sparkOrigin = new Vector2(.61f, .46f);
            if (rewardTrail == null)
            {
                rewardTrail = new Transform[6];
                for (int i = 0; i < rewardTrail.Length; i++)
                {
                    var bead = Model(new Toy { Root = world.transform }, i == 0 ? "Friendship star" : "Star trail",
                        StoryStar(), i % 2 == 0 ? new Color32(255, 192, 42, 255) : Glow);
                    bead.localScale = Vector3.zero;
                    rewardTrail[i] = bead;
                }
            }
            else foreach (Transform bead in rewardTrail) bead.gameObject.SetActive(true);
        }

        private void AnimateReward()
        {
            if (catcher == null) return;
            float age = catcher.Cheer;
            var paw = world.transform.InverseTransformPoint(catcher.Arms[1].TransformPoint(new Vector3(.38f, -.275f, -.28f)));
            if (!caught && age >= StageLandscape.CatchTime)
            {
                caught = true;
                CheerConfetti(catcher.Body.Position + new Vector2(.072f, .15f));
            }
            if (age >= 1.05f)
            {
                foreach (var bead in rewardTrail) bead.gameObject.SetActive(false);
                catcher = null;
                return;
            }
            var from = new System.Numerics.Vector3((sparkOrigin.x - .5f) * StageHeight * lastAspect,
                (sparkOrigin.y - .5f) * StageHeight, 0);
            var to = new System.Numerics.Vector3(paw.x, paw.y, paw.z);
            for (int i = 0; i < rewardTrail.Length; i++)
            {
                float time = age - i * .028f;
                var bead = rewardTrail[i];
                var p = StageLandscape.RewardArc(from, to, time);
                bead.localPosition = new Vector3(p.X, p.Y, p.Z);
                float spin = Mathf.Clamp01(time / StageLandscape.CatchTime);
                bead.localRotation = Quaternion.Euler(0, 360 * spin, 72 * spin - 14);
                float size = i == 0 ? .49f + .17f * Gesture(age - .44f, .25f) : .25f - .036f * i;
                float fade = i == 0 ? Mathf.InverseLerp(1.05f, .80f, time) : Mathf.InverseLerp(.51f, .32f, time);
                bead.localScale = Vector3.one * (size * fade * Mathf.Clamp01(time / .09f));
            }
        }

        private void AnimateStoryMotion(float dt)
        {
            flightAge += dt;
            for (int i = 0; i < butterflies.Count; i++)
            {
                var (insect, left, right) = butterflies[i];
                float age = flightAge + i * 1.8f;
                Position(insect);
                insect.Root.localPosition += new Vector3(.28f * Mathf.Sin(age * 1.25f), .32f * Mathf.Cos(age * 1.6f), -.28f);
                insect.Root.localRotation = Quaternion.Euler(0, 32 * Mathf.Sin(age), 25 * Mathf.Cos(age * 1.25f));
                float flap = 48 * Mathf.Sin(age * 15f);
                left.localRotation = Quaternion.Euler(0, -flap, 0);
                right.localRotation = Quaternion.Euler(0, flap, 0);
            }
            for (int i = drifting.Count - 1; i >= 0; i--)
            {
                var speck = drifting[i];
                if (speck.Toy.Root == null)
                {
                    drifting.RemoveAt(i);
                    continue;
                }
                speck.Age += dt;
                if (speck.Life > 0 && speck.Age >= speck.Life)
                {
                    toys.Remove(speck.Toy);
                    Destroy(speck.Toy.Root.gameObject);
                    drifting.RemoveAt(i);
                    continue;
                }

                Position(speck.Toy);
                Vector2 displacement;
                float scale;
                if (speck.Life > 0)
                {
                    float t = speck.Age / speck.Life;
                    displacement = speck.Drift * (1 - (1 - t) * (1 - t));
                    if (speck.Confetti) displacement.y -= t * t * .085f;
                    scale = speck.Size * (speck.Confetti ? Mathf.Min(1, (1 - t) * 4) :
                        Mathf.SmoothStep(0, 1, t * 7) * Mathf.SmoothStep(1, 0, t));
                }
                else
                {
                    float wave = speck.Age * speck.Speed + speck.Phase;
                    displacement = new Vector2(speck.Drift.x * Mathf.Sin(wave), speck.Drift.y * Mathf.Cos(wave * .8f));
                    scale = speck.Size * (.65f + .35f * Mathf.Sin(wave * 1.4f));
                }
                speck.Toy.Root.localPosition += new Vector3(displacement.x * StageHeight * lastAspect, displacement.y * StageHeight, .95f);
                speck.Toy.Root.localRotation = speck.Confetti
                    ? Quaternion.Euler(speck.Age * 220, speck.Age * 160 + speck.Phase, speck.Age * -130 + speck.Phase)
                    : Quaternion.Euler(0, speck.Age * 90 + speck.Phase, speck.Age * 24);
                speck.Toy.Root.localScale = Vector3.one * scale;
            }
        }

        private void CheerConfetti(Vector2 start)
        {
            int scraps = Mathf.Min(10, 28 - drifting.Count);
            for (int i = 0; i < scraps; i++)
            {
                float angle = Mathf.Lerp(.24f, 2.90f, i / 9f);
                var tile = Root("Victory confetti", start.x, start.y, .17f);
                Piece(tile, PrimitiveType.Cube, 0, 0, -.13f, .53f, .90f, .19f, ConfettiColors[i % ConfettiColors.Length]);
                drifting.Add(new DriftingToy { Toy = tile, Drift = new Vector2(Mathf.Cos(angle) * .118f, Mathf.Sin(angle) * .245f),
                    Size = .17f, Phase = 40f * i, Life = .86f + .035f * i, Confetti = true });
            }
        }

        internal void Butterfly(float x, float y, float size, Color32 color)
        {
            var insect = Root("Flying butterfly", x, y, size);
            insect.KeepOnRefresh = true;
            var left = ButterflyWing(insect.Root, -1, color);
            var right = ButterflyWing(insect.Root, 1, color);
            Piece(insect, PrimitiveType.Sphere, 0, 0, -.03f, .12f, .51f, .15f, new Color32(121, 77, 47, 255));
            BakeRigidPieces(insect.Root);
            butterflies.Add((insect, left, right));
        }

        private Transform ButterflyWing(Transform parent, int side, Color32 color)
        {
            var pivot = Joint("Butterfly wing pivot", parent, Vector3.zero);
            var wing = new Toy { Root = pivot };
            Piece(wing, PrimitiveType.Sphere, .253f * side, .154f, 0, .52f, .624f, .13f, color, -side * 37f);
            Piece(wing, PrimitiveType.Sphere, .229f * side, -.173f, .015f, .414f, .376f, .12f, color, side * 26f);
            Piece(wing, PrimitiveType.Sphere, .287f * side, .173f, -.062f, .25f, .321f, .08f,
                new Color32(255, 238, 171, 255), -side * 35f);
            return pivot;
        }

        private Mesh StoryStar()
        {
            if (starMesh != null) return starMesh;
            const int tips = 10;
            var positions = new Vector3[tips + 2];
            var triangles = new int[tips * 6];
            positions[tips] = new Vector3(0, 0, -.17f);
            positions[tips + 1] = new Vector3(0, 0, .17f);
            for (int i = 0; i < tips; i++)
            {
                float angle = Mathf.PI / 2 + i * Mathf.PI / 5;
                float radius = i % 2 == 0 ? .5f : .245f;
                positions[i] = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0);
                int next = (i + 1) % tips;
                int at = i * 6;
                triangles[at] = tips;
                triangles[at + 1] = next;
                triangles[at + 2] = i;
                triangles[at + 3] = tips + 1;
                triangles[at + 4] = i;
                triangles[at + 5] = next;
            }
            starMesh = new Mesh { name = "Beveled story star", vertices = positions, triangles = triangles };
            starMesh.RecalculateNormals();
            starMesh.RecalculateBounds();
            return starMesh;
        }
    }
}
