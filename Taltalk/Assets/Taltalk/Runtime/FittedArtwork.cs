using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    // Draws an image inside its slot without driving the parent or child anchors.
    internal sealed class FittedArtwork : RawImage
    {
        internal float VerticalAlignment = .5f;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (texture == null) return;
            Rect box = GetPixelAdjustedRect();
            if (box.width <= 0 || box.height <= 0) return;

            float fit = Mathf.Min(box.width / texture.width, box.height / texture.height);
            Vector2 half = new Vector2(texture.width, texture.height) * fit * .5f;
            var center = new Vector2(box.center.x, Mathf.Lerp(box.yMin + half.y, box.yMax - half.y, VerticalAlignment));
            Vector2 min = center - half, max = center + half;
            mesh.AddVert(new Vector2(min.x, min.y), color, new Vector2(0, 0));
            mesh.AddVert(new Vector2(min.x, max.y), color, new Vector2(0, 1));
            mesh.AddVert(new Vector2(max.x, max.y), color, new Vector2(1, 1));
            mesh.AddVert(new Vector2(max.x, min.y), color, new Vector2(1, 0));
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(2, 3, 0);
        }
    }
}
