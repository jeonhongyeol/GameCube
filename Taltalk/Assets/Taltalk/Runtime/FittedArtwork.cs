using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    // Draws an image inside its slot without driving the parent or child anchors.
    internal sealed class FittedArtwork : RawImage
    {
        internal float VerticalAlignment = .5f;
        internal bool Fill;
        internal bool Rounded;
        internal CompanionReaction Puppet;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (texture == null) return;
            Rect box = GetPixelAdjustedRect();
            if (box.width <= 1f || box.height <= 1f) box = rectTransform.rect;
            if (box.width <= 1f || box.height <= 1f) return;

            float xScale = box.width / texture.width, yScale = box.height / texture.height;
            Vector2 min = box.min, max = box.max;
            Vector2 uvMin = Vector2.zero, uvMax = Vector2.one;
            if (Fill)
            {
                float fit = Mathf.Max(xScale, yScale);
                var visible = new Vector2(xScale / fit, yScale / fit);
                uvMin = Vector2.Scale(Vector2.one - visible, new Vector2(.5f, VerticalAlignment));
                uvMax = uvMin + visible;
            }
            else
            {
                Vector2 half = new Vector2(texture.width, texture.height) * Mathf.Min(xScale, yScale) * .5f;
                var center = new Vector2(box.center.x, Mathf.Lerp(box.yMin + half.y, box.yMax - half.y, VerticalAlignment));
                min = center - half;
                max = center + half;
            }
            if (Puppet != null)
            {
                Puppet.Draw(mesh, min, max - min, color);
                return;
            }
            if (!Rounded)
            {
                mesh.AddVert(new Vector2(min.x, min.y), color, uvMin);
                mesh.AddVert(new Vector2(min.x, max.y), color, new Vector2(uvMin.x, uvMax.y));
                mesh.AddVert(new Vector2(max.x, max.y), color, uvMax);
                mesh.AddVert(new Vector2(max.x, min.y), color, new Vector2(uvMax.x, uvMin.y));
                mesh.AddTriangle(0, 1, 2);
                mesh.AddTriangle(2, 3, 0);
                return;
            }

            float radius = Mathf.Min(max.x - min.x, max.y - min.y) * .085f;
            const int steps = 16;
            mesh.AddVert((max + min) / 2, color, (uvMin + uvMax) / 2);
            for (int corner = 0; corner < 4; corner++)
            {
                var center = new Vector2(corner is 0 or 3 ? max.x - radius : min.x + radius,
                    corner < 2 ? max.y - radius : min.y + radius);
                for (int i = 0; i <= steps; i++)
                {
                    float angle = (corner + i / (float)steps) * Mathf.PI / 2;
                    Vector2 point = center + radius * new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    Vector2 uv = new Vector2(Mathf.Lerp(uvMin.x, uvMax.x, Mathf.InverseLerp(min.x, max.x, point.x)),
                        Mathf.Lerp(uvMin.y, uvMax.y, Mathf.InverseLerp(min.y, max.y, point.y)));
                    mesh.AddVert(point, color, uv);
                }
            }
            for (int i = 1; i <= 4 * (steps + 1); i++)
                mesh.AddTriangle(0, i == 4 * (steps + 1) ? 1 : i + 1, i);
        }
    }
}
