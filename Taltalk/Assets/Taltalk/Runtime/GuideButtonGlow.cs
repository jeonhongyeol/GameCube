using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    public sealed partial class PracticeApp
    {
        private Button ReplayButton(float left, float bottom, float right, float top, UnityEngine.Events.UnityAction play, int size) =>
            WritingButton(page, "다시 듣기", left, bottom, right, top, WritingTone.Honey, play, size, WritingIcon.Kind.Sound);

        private void HighlightContinue(Button button)
        {
            if (button == null || button.GetComponentInChildren<GuideButtonGlow>() != null) return;
            var decoration = Rect(button.transform, "Continue glow", -.04f, -.08f, 1.04f, 1.08f);
            var glow = decoration.gameObject.AddComponent<GuideButtonGlow>();
            glow.raycastTarget = false;
            glow.Motion = !ReduceMotion;
        }
    }

    internal sealed class GuideButtonGlow : MaskableGraphic
    {
        internal bool Motion;
        private float time;

        private void LateUpdate()
        {
            if (!Motion) return;
            time += Time.unscaledDeltaTime;
            float beat = Mathf.Pow(.5f - .5f * Mathf.Cos(time * 3.8f), 2);
            transform.parent.localScale = Vector3.one * (1 + .065f * beat);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var box = rectTransform.rect;
            Sparkle(mesh, new Vector2(box.xMin + 4, box.yMax - 3), 12, 0);
            Sparkle(mesh, new Vector2(box.xMax - 5, box.yMax - 7), 9, 1.2f);
            if (Motion) Sparkle(mesh, new Vector2(box.xMax - 10, box.yMin + 6), 6, 2.4f);
        }

        private void Sparkle(VertexHelper mesh, Vector2 center, float size, float offset)
        {
            float shine = Motion ? .5f + .5f * Mathf.Sin((time * 4.6f) + offset) : .8f;
            float radius = size * (.58f + .60f * shine);
            int start = mesh.currentVertCount;
            var gold = new Color32(255, 220, 113, (byte)(179 + 76 * shine));
            var inner = new Color32(255, 251, 220, (byte)(196 + 59 * shine));
            mesh.AddVert(center, inner, Vector2.zero);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4;
                float distance = (i % 2 == 0 ? 1 : .31f) * radius;
                mesh.AddVert(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance, gold, Vector2.zero);
            }
            for (int i = 0; i < 8; i++) mesh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % 8);
        }
    }

    internal sealed class ProgressRail : MaskableGraphic
    {
        internal float FillFraction;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect box = rectTransform.rect;
            float radius = box.height * .5f;
            // Subtle warm rim + recessed wooden channel
            StrokePad.Box(mesh, new Rect(box.x, box.y - 1.5f, box.width, box.height + 1.5f),
                radius, new Color32(255, 249, 226, 185));
            StrokePad.Box(mesh, box, radius, new Color32(142, 92, 50, 255), new Color32(186, 138, 86, 255));
            // Glossy emerald-to-gold fill bar matching storybook progress indicator
            float fill = Mathf.Clamp01(FillFraction);
            if (fill > .01f)
            {
                float pad = 1.5f;
                float fillW = Mathf.Max(box.height, (box.width - pad * 2) * fill);
                var fillRect = new Rect(box.x + pad, box.y + pad, Mathf.Min(box.width - pad * 2, fillW), Mathf.Max(2, box.height - pad * 2));
                StrokePad.Box(mesh, fillRect, fillRect.height * .5f,
                    new Color32(142, 224, 96, 255), new Color32(86, 178, 72, 255));
                StrokePad.Box(mesh, new Rect(fillRect.x + 3, fillRect.yMax - fillRect.height * .38f,
                    Mathf.Max(0, fillRect.width - 6), fillRect.height * .26f),
                    fillRect.height * .13f, new Color32(236, 255, 212, 165));
            }
        }
    }

    internal sealed class LessonProgressBead : MaskableGraphic
    {
        internal bool Current;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect box = rectTransform.rect;
            float size = Mathf.Min(box.width, box.height);
            var bounds = new Rect(box.center - Vector2.one * (size / 2), Vector2.one * size);
            if (Current)
            {
                float halo = size * 1.48f;
                StrokePad.Box(mesh, new Rect(box.center - Vector2.one * (halo / 2), Vector2.one * halo),
                    halo / 2, new Color32(255, 232, 128, 175));
            }
            StrokePad.Box(mesh, new Rect(bounds.x, bounds.y - 2, bounds.width, bounds.height),
                size / 2, new Color32(94, 59, 31, 115));
            StrokePad.Box(mesh, bounds, size / 2, (Color32)Color.Lerp(color, Color.white, .32f), (Color32)(color * .80f));
            float shine = size * .36f;
            StrokePad.Box(mesh, new Rect(box.center.x - shine * .72f, box.center.y + size * .10f, shine, shine * .72f),
                shine * .36f, new Color32(255, 255, 245, 215));
        }
    }

    // Colorful triangular bunting flags draped across celebratory wooden banners.
    internal sealed class BuntingFlags : MaskableGraphic
    {
        private static readonly Color32[] FlagPalette =
        {
            new Color32(246, 102, 108, 255),
            new Color32(255, 206, 72, 255),
            new Color32(106, 205, 118, 255),
            new Color32(94, 186, 246, 255),
            new Color32(248, 146, 196, 255)
        };

        protected override void OnEnable()
        {
            base.OnEnable();
            raycastTarget = false;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect box = rectTransform.rect;
            if (box.width <= 0 || box.height <= 0) return;

            const int count = 9;
            float margin = box.width * .04f;
            float span = box.width - margin * 2f;
            float flagW = span / count;
            float drop = box.height * .72f;
            var ropeColor = new Color32(104, 62, 32, 240);

            for (int i = 0; i < count; i++)
            {
                float t0 = i / (float)count;
                float t1 = (i + 1) / (float)count;
                float tm = (t0 + t1) * .5f;
                float sag0 = Mathf.Sin(t0 * Mathf.PI) * box.height * .26f;
                float sag1 = Mathf.Sin(t1 * Mathf.PI) * box.height * .26f;
                float sagM = Mathf.Sin(tm * Mathf.PI) * box.height * .26f;

                Vector2 left = new Vector2(box.xMin + margin + i * flagW, box.yMax - 3 - sag0);
                Vector2 right = new Vector2(box.xMin + margin + (i + 1) * flagW, box.yMax - 3 - sag1);
                Vector2 tip = new Vector2((left.x + right.x) * .5f, box.yMax - 3 - sagM - drop);

                // Soft shadow under each pennant
                int sh = mesh.currentVertCount;
                var shadow = new Color32(74, 44, 22, 62);
                mesh.AddVert(left + new Vector2(0, -3), shadow, Vector2.zero);
                mesh.AddVert(right + new Vector2(0, -3), shadow, Vector2.zero);
                mesh.AddVert(tip + new Vector2(0, -4), shadow, Vector2.zero);
                mesh.AddTriangle(sh, sh + 1, sh + 2);

                // Vivid triangular pennant
                Color32 baseCol = FlagPalette[i % FlagPalette.Length];
                Color32 hiCol = Color32.Lerp(baseCol, new Color32(255, 255, 245, 255), .22f);
                int idx = mesh.currentVertCount;
                mesh.AddVert(left, hiCol, Vector2.zero);
                mesh.AddVert(right, hiCol, Vector2.zero);
                mesh.AddVert(tip, baseCol, Vector2.zero);
                mesh.AddTriangle(idx, idx + 1, idx + 2);

                // String segment along top edge
                int r = mesh.currentVertCount;
                mesh.AddVert(left + new Vector2(0, 1.8f), ropeColor, Vector2.zero);
                mesh.AddVert(right + new Vector2(0, 1.8f), ropeColor, Vector2.zero);
                mesh.AddVert(right + new Vector2(0, -1.8f), ropeColor, Vector2.zero);
                mesh.AddVert(left + new Vector2(0, -1.8f), ropeColor, Vector2.zero);
                mesh.AddTriangle(r, r + 1, r + 2);
                mesh.AddTriangle(r, r + 2, r + 3);
            }
        }
    }

    // Juicy top-to-bottom storybook gradient on bubble letters.
    internal sealed class BubbleGlyphGradient : BaseMeshEffect
    {
        internal Color32 TopColor = new Color32(255, 168, 186, 255);
        internal Color32 BottomColor = new Color32(240, 82, 118, 255);
        private readonly List<UIVertex> verts = new List<UIVertex>(64);

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            verts.Clear();
            vh.GetUIVertexStream(verts);
            if (verts.Count == 0) return;
            float minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < verts.Count; i++)
            {
                float y = verts[i].position.y;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }
            float span = Mathf.Max(1f, maxY - minY);
            for (int i = 0; i < verts.Count; i++)
            {
                var v = verts[i];
                float t = Mathf.Clamp01((v.position.y - minY) / span);
                Color32 grad = Color32.Lerp(BottomColor, TopColor, t);
                v.color = new Color32(
                    (byte)(grad.r * v.color.r / 255),
                    (byte)(grad.g * v.color.g / 255),
                    (byte)(grad.b * v.color.b / 255),
                    v.color.a);
                verts[i] = v;
            }
            vh.Clear();
            vh.AddUIVertexTriangleStream(verts);
        }
    }

    internal sealed class SpeakerIcon : MaskableGraphic
    {
        private static readonly Vector2[] Silhouette =
        {
            new Vector2(-.48f, -.14f), new Vector2(-.48f, .14f), new Vector2(-.32f, .14f),
            new Vector2(-.08f, .32f), new Vector2(-.08f, -.32f), new Vector2(-.32f, -.14f)
        };

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var box = rectTransform.rect;
            float size = Mathf.Min(box.width, box.height);
            foreach (Vector2 corner in Silhouette) mesh.AddVert(box.center + corner * size, color, Vector2.zero);
            for (int i = 1; i < Silhouette.Length - 1; i++) mesh.AddTriangle(0, i, i + 1);
            Ring(.28f);
            Ring(.46f);

            void Ring(float radius)
            {
                int start = mesh.currentVertCount;
                for (int i = 0; i <= 8; i++)
                {
                    float angle = Mathf.Lerp(-.78f, .78f, i / 8f);
                    Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    mesh.AddVert(box.center + direction * (radius * size), color, Vector2.zero);
                    mesh.AddVert(box.center + direction * ((radius - .085f) * size), color, Vector2.zero);
                }
                for (int i = start; i < start + 16; i += 2)
                {
                    mesh.AddTriangle(i, i + 1, i + 2);
                    mesh.AddTriangle(i + 1, i + 3, i + 2);
                }
            }
        }
    }
}
