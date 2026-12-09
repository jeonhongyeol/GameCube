using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    public sealed partial class PracticeApp
    {
        private Button ReplayButton(float left, float bottom, float right, float top, UnityEngine.Events.UnityAction play, int size)
        {
            var button = WoodButton("다시 듣기", left, bottom, right, top, Cream, play, size);
            var labelFrame = (RectTransform)button.GetComponentInChildren<Text>().rectTransform.parent;
            labelFrame.anchorMin = new Vector2(.29f, .18f);
            var symbol = Rect(button.transform, "Speaker icon", .079f, .25f, .28f, .855f).gameObject.AddComponent<SpeakerIcon>();
            symbol.raycastTarget = false;
            symbol.color = Ink;
            return button;
        }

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

    internal sealed class LessonProgressBead : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect box = rectTransform.rect;
            float size = Mathf.Min(box.width, box.height);
            var bounds = new Rect(box.center - Vector2.one * (size / 2), Vector2.one * size);
            StrokePad.Box(mesh, bounds, size / 2, color * .86f, color);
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
