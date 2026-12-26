using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    // Follow the actual rich-text glyphs, including font fallback, spaces and best-fit.
    // Only the marked span is teal; normal caption glyphs use warm brown.
    internal sealed class StoryMarker : MaskableGraphic
    {
        private Text caption;
        private StoryWordLift lift;
        private bool compact;
        private float sparkle;

        internal static StoryMarker Attach(Text text, bool small)
        {
            var slot = text.rectTransform;
            var layer = new GameObject("Expression marker", typeof(RectTransform));
            var bounds = (RectTransform)layer.transform;
            bounds.SetParent(slot.parent, false);
            bounds.SetAsFirstSibling();
            bounds.anchorMin = slot.anchorMin;
            bounds.anchorMax = slot.anchorMax;
            bounds.offsetMin = bounds.offsetMax = Vector2.zero;
            var marker = layer.AddComponent<StoryMarker>();
            marker.caption = text;
            marker.compact = small;
            marker.raycastTarget = false;
            marker.lift = text.gameObject.AddComponent<StoryWordLift>();
            return marker;
        }

        internal void SetLine(string value)
        {
            caption.text = value;
            Animate(0, 0);
            SetVerticesDirty();
        }

        internal void Animate(float bounce, float shine)
        {
            float offset = (compact ? 2 : 5) * bounce;
            if (offset != lift.Offset)
            {
                lift.Offset = offset;
                caption.SetVerticesDirty();
            }
            else if (sparkle == shine) return;
            sparkle = shine;
            SetVerticesDirty();
        }

        internal static bool IsMarked(Color32 tint) => tint.g > tint.r && tint.b > tint.r;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (caption == null || caption.font == null || caption.text.Length == 0) return;
            var settings = caption.GetGenerationSettings(caption.rectTransform.rect.size);
            var generator = caption.cachedTextGenerator;
            generator.Populate(caption.text, settings);
            var vertices = generator.verts;
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            for (int i = 0; i + 3 < vertices.Count; i += 4)
            {
                if (!IsMarked(vertices[i].color) || vertices[i].position == vertices[i + 2].position) continue;
                for (int j = 0; j < 4; j++)
                {
                    Vector2 point = vertices[i + j].position;
                    min = Vector2.Min(min, point);
                    max = Vector2.Max(max, point);
                }
            }
            if (max.x <= min.x) return;
            float scale = 1 / caption.pixelsPerUnit;
            Vector2 padding = compact ? new Vector2(3, 2) : new Vector2(7, 5);
            var box = new Rect(min * scale - padding + Vector2.up * lift.Offset,
                (max - min) * scale + padding * 2);
            float radius = Mathf.Min(box.width, box.height) * .4f;
            Color32 top = Color32.Lerp(new Color32(255, 239, 137, 255), Color.white, sparkle);
            StrokePad.Box(mesh, box, radius, top, new Color32(255, 207, 79, 255));
            if (compact || sparkle <= 0) return;
            Glint(mesh, new Vector2(box.xMin, box.yMax), 9 * sparkle);
            Glint(mesh, new Vector2(box.xMax, box.yMax), 12 * sparkle);
        }

        internal static void Glint(VertexHelper mesh, Vector2 point, float size)
        {
            int center = mesh.currentVertCount;
            mesh.AddVert(point, Color.white, Vector2.zero);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * .25f;
                Vector2 offset = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i % 2 == 0 ? size : .32f * size);
                mesh.AddVert(point + offset, new Color32(255, 163, 14, 255), Vector2.zero);
            }
            for (int i = 0; i < 8; i++) mesh.AddTriangle(center, center + (i + 1) % 8 + 1, center + i + 1);
        }
    }

    internal sealed class StoryWordLift : BaseMeshEffect
    {
        internal float Offset;
        public override void ModifyMesh(VertexHelper mesh)
        {
            if (Offset == 0 || !IsActive()) return;
            var v = default(UIVertex);
            for (int i = 0; i < mesh.currentVertCount; i++)
            {
                mesh.PopulateUIVertex(ref v, i);
                if (!StoryMarker.IsMarked(v.color)) continue;
                v.position.y += Offset;
                mesh.SetUIVertex(v, i);
            }
        }
    }
}
