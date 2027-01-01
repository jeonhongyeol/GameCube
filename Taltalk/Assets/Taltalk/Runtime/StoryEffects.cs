using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    // Luminous fireflies, celebratory star bursts, and festive confetti ribbons across every scene.
    internal sealed class StoryEffects : MaskableGraphic
    {
        private static readonly Vector2[] EdgeLights =
        {
            new Vector2(.074f, .39f), new Vector2(.097f, .73f), new Vector2(.207f, .23f),
            new Vector2(.15f, .65f), new Vector2(.38f, .78f), new Vector2(.62f, .80f),
            new Vector2(.89f, .27f), new Vector2(.939f, .58f), new Vector2(.858f, .72f),
            new Vector2(.925f, .40f), new Vector2(.52f, .24f), new Vector2(.76f, .22f)
        };
        private static readonly Color32[] CelebrationColors =
        {
            new Color32(255, 207, 74, 255), new Color32(113, 223, 194, 255),
            new Color32(251, 133, 122, 255), new Color32(146, 204, 255, 255),
            new Color32(220, 162, 255, 255)
        };

        private float age;
        private float burstAge = float.PositiveInfinity;
        private Vector2 burstOrigin;
        internal bool Night;
        internal bool OpenSky;
        internal bool Festive;

        protected override void OnEnable()
        {
            base.OnEnable();
            raycastTarget = false;
        }

        internal void Burst(Vector2 origin)
        {
            burstOrigin = origin;
            burstAge = 0;
            SetVerticesDirty();
        }

        private void LateUpdate()
        {
            age += Time.unscaledDeltaTime;
            burstAge += Time.unscaledDeltaTime;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var view = rectTransform.rect;
            if (view.width <= 0 || view.height <= 0) return;
            float unit = Mathf.Min(view.width, view.height);
            if (OpenSky)
            {
                // Three gliding silhouettes share the existing UI mesh. Keep clear of the controls.
                float flight = Mathf.Repeat(age + 1.9f, 18) / 12;
                for (int i = 0; i < 3 && flight < 1; i++)
                {
                    float x = flight * 1.24f - .09f - .045f * i;
                    if (x < .02f || x > .98f) continue;
                    float y = .775f + .036f * Mathf.Sin(5 * x) + (i == 1 ? .025f : -.013f * i);
                    var center = Rect.NormalizedToPoint(view, new Vector2(x, y));
                    float beat = age * 8.6f + i * .97f;
                    float flap = .19f + .49f * Mathf.Sin(beat) * Mathf.SmoothStep(0, 1, .5f + Mathf.Sin(age * 2 + i));
                    float size = unit * (.016f - .002f * i);
                    foreach (int side in WingSides)
                    {
                        int first = mesh.currentVertCount;
                        var feather = new Color32(68, 77, 99, 159);
                        mesh.AddVert(center, feather, Vector2.zero);
                        mesh.AddVert(center + new Vector2(side * .46f, .27f + flap * .5f) * size, feather, Vector2.zero);
                        mesh.AddVert(center + new Vector2(side, flap) * size, feather, Vector2.zero);
                        mesh.AddVert(center + new Vector2(side * .45f, .10f + flap * .5f) * size, feather, Vector2.zero);
                        mesh.AddTriangle(first, first+1, first+3);
                        mesh.AddTriangle(first+1, first+2, first+3);
                    }
                }
            }

            if (Night)
            {
                for (int i = 0; i < 4; i++)
                {
                    float phase = age * (.70f + i * .11f) + i * 2.7f;
                    var home = EdgeLights[i * 3];
                    var point = Rect.NormalizedToPoint(view, home + new Vector2(
                        .071f * Mathf.Sin(phase), .069f * Mathf.Sin(phase * 2)));
                    float size = unit * (.009f + .002f * (i % 2));
                    float flutter = .6f + .37f * Mathf.Sin(age * 31 + i);
                    float pulse = .74f + .26f * Mathf.Sin(phase * 4);
                    Disc(mesh, point, size * 5 * pulse, new Color32(255, 208, 60, 140));
                    foreach (int side in WingSides)
                    {
                        var wing = point + size * new Vector2(side * .84f, 1.24f * flutter);
                        Ribbon(mesh, wing, size * .42f, size * flutter, -.59f * side, new Color32(255, 253, 229, 175));
                    }
                    Disc(mesh, point + Vector2.up * size * .53f, size, new Color32(73, 34, 18, 255));
                    Disc(mesh, point, size * 1.45f, new Color32(255, 246, 123, 255));
                    Disc(mesh, point, size * .88f, new Color32(255, 255, 241, 255));
                }
            }

            // Warm glowing fireflies / fairy dust glints
            for (int i = 0; i < EdgeLights.Length; i++)
            {
                float phase = age * (.82f + .048f * i) + i * 1.71f;
                var drift = new Vector2(.036f * Mathf.Sin(phase), .038f * Mathf.Cos(phase * .83f));
                var point = Rect.NormalizedToPoint(view, EdgeLights[i] + drift);
                float pulse = .54f + .46f * Mathf.Sin(phase * 1.95f);
                float radius = unit * (.0068f + .0038f * (i % 2)) * (.72f + .32f * pulse);
                var halo = Night
                    ? new Color32(255, 214, 92, (byte)(126 * pulse))
                    : new Color32(255, 202, 102, (byte)(92 * pulse));
                Disc(mesh, point, radius * 2.8f, halo);
                Star(mesh, point, radius * 1.25f, phase * .55f, new Color32(255, 252, 206, (byte)(242 * pulse)));
            }

            // Festive floating confetti ribbons on chapter completion
            if (Festive)
            {
                for (int i = 0; i < 32; i++)
                {
                    float speed = .11f + (i % 5) * .026f;
                    float nx = (.06f + i * .053f + .025f * Mathf.Sin(age * 1.4f + i * 1.9f)) % 1f;
                    float ny = 1.05f - ((age * speed + i * .17f) % 1.15f);
                    var pos = Rect.NormalizedToPoint(view, new Vector2(nx, ny));
                    float rot = age * (1.8f + (i % 3) * .7f) + i * 1.1f;
                    float w = unit * .018f;
                    float h = unit * (.0075f + .004f * (i % 2));
                    var tint = CelebrationColors[i % CelebrationColors.Length];
                    tint.a = 225;
                    Ribbon(mesh, pos, w, h, rot, tint);
                }
            }

            const float duration = .92f;
            if (burstAge >= duration) return;
            float t = burstAge / duration;
            float ease = 1 - (1 - t) * (1 - t);
            var origin = Rect.NormalizedToPoint(view, burstOrigin);
            for (int i = 0; i < 18; i++)
            {
                float angle = i * Mathf.PI * 2 / 18 + .28f;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var point = origin + unit * (.028f + ease * (.105f + .028f * (i % 3))) * direction;
                point.y -= unit * .042f * t * t;
                var tint = CelebrationColors[i % CelebrationColors.Length];
                tint.a = (byte)(255 * Mathf.Clamp01((1 - t) * 2.15f));
                Disc(mesh, point, unit * .041f * (1 - t), new Color32(255, 231, 107, (byte)(140 * (1 - t))));
                Star(mesh, point, unit * .029f * (1 - .52f * t), angle + 3.4f * t, tint);
                Star(mesh, point, unit * .014f * (1 - t), angle + 3.4f * t, new Color32(255, 255, 241, tint.a));
            }
        }

        private static readonly int[] WingSides = { -1, 1 };

        private static void Disc(VertexHelper mesh, Vector2 at, float radius, Color32 tint)
        {
            int center = mesh.currentVertCount;
            mesh.AddVert(at, tint, Vector2.zero);
            var edge = new Color32(tint.r, tint.g, tint.b, 0);
            const int segs = 10;
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                mesh.AddVert(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, edge, Vector2.zero);
            }
            for (int i = 0; i < segs; i++)
                mesh.AddTriangle(center, center + 1 + i, center + 1 + (i + 1) % segs);
        }

        private static void Ribbon(VertexHelper mesh, Vector2 at, float w, float h, float angle, Color32 tint)
        {
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
            Vector2 rx = new Vector2(c * w, s * w);
            Vector2 ry = new Vector2(-s * h, c * h);
            int idx = mesh.currentVertCount;
            mesh.AddVert(at - rx - ry, tint, Vector2.zero);
            mesh.AddVert(at + rx - ry, tint, Vector2.zero);
            mesh.AddVert(at + rx + ry, tint, Vector2.zero);
            mesh.AddVert(at - rx + ry, tint, Vector2.zero);
            mesh.AddTriangle(idx, idx + 1, idx + 2);
            mesh.AddTriangle(idx, idx + 2, idx + 3);
        }

        private static void Star(VertexHelper mesh, Vector2 at, float radius, float angle, Color32 tint)
        {
            int center = mesh.currentVertCount;
            mesh.AddVert(at, tint, Vector2.zero);
            for (int i = 0; i < 8; i++)
            {
                float rotation = angle + i * Mathf.PI / 4;
                float length = i % 2 == 0 ? radius : radius * .29f;
                mesh.AddVert(at + new Vector2(Mathf.Cos(rotation), Mathf.Sin(rotation)) * length, tint, Vector2.zero);
            }
            for (int i = 0; i < 8; i++)
                mesh.AddTriangle(center, center + 1 + i, center + 1 + (i + 1) % 8);
        }
    }
}
