using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    // Canvas effects stay visible on devices that use the portrait fallback.
    internal sealed class StoryEffects : MaskableGraphic
    {
        private static readonly Vector2[] EdgeLights =
        {
            new Vector2(.074f, .39f), new Vector2(.097f, .73f), new Vector2(.207f, .23f),
            new Vector2(.15f, .65f), new Vector2(.89f, .27f), new Vector2(.939f, .58f),
            new Vector2(.858f, .72f), new Vector2(.925f, .40f)
        };
        private static readonly Color32[] CelebrationColors =
        {
            new Color32(255, 207, 74, 255), new Color32(113, 223, 194, 255),
            new Color32(251, 143, 112, 255), new Color32(170, 210, 255, 255)
        };

        private float age;
        private float burstAge = float.PositiveInfinity;
        private Vector2 burstOrigin;
        internal bool Night;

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
            for (int i = 0; i < EdgeLights.Length; i++)
            {
                float phase = age * (.89f + .045f * i) + i * 1.71f;
                var drift = new Vector2(.038f * Mathf.Sin(phase), .040f * Mathf.Cos(phase * .83f));
                var point = Rect.NormalizedToPoint(view, EdgeLights[i] + drift);
                float pulse = .59f + .41f * Mathf.Sin(phase * 1.92f);
                float radius = unit * (.0065f + .0035f * (i % 2)) * (.72f + .28f * pulse);
                var glow = Night ? new Color32(253, 203, 80, (byte)(98 * pulse)) :
                    new Color32(252, 177, 84, (byte)(85 * pulse));
                Star(mesh, point, radius * 2.3f, 0, glow);
                Star(mesh, point, radius, phase * .52f, new Color32(255, 247, 184, (byte)(232 * pulse)));
            }

            const float duration = .86f;
            if (burstAge >= duration) return;
            float t = burstAge / duration;
            float ease = 1 - (1 - t) * (1 - t);
            var origin = Rect.NormalizedToPoint(view, burstOrigin);
            for (int i = 0; i < 9; i++)
            {
                float angle = i * Mathf.PI * 2 / 9 + .36f;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var point = origin + unit * (.028f + ease * (.08f + .023f * (i % 3))) * direction;
                point.y -= unit * .039f * t * t;
                var tint = CelebrationColors[i % CelebrationColors.Length];
                tint.a = (byte)(255 * Mathf.Clamp01((1 - t) * 2.1f));
                Star(mesh, point, unit * .018f * (1 - .58f * t), angle + 3 * t, tint);
            }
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
