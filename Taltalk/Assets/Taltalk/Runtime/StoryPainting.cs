using Taltalk.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    internal sealed class StoryPainting : RawImage
    {
        internal Vector2 ObjectCenter { get; private set; }

        internal void Open(Texture2D art, StoryScene scene)
        {
            texture = art;
            raycastTarget = false;
            ObjectCenter = new Vector2(scene.ObjectX, scene.ObjectY);
        }
    }

    // An open ring leaves the object visible; a square touch area accommodates small hands.
    internal sealed class StoryTarget : MaskableGraphic
    {
        private float hint;
        internal void Aim(float visibility)
        {
            if (hint == visibility) return;
            hint = visibility;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (hint <= 0) return;
            var bounds = rectTransform.rect;
            float unit = Mathf.Min(bounds.width, bounds.height);
            float radius = unit * (.31f + .075f * hint);
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI / 12;
                var c = bounds.center + radius * new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float r = unit * .024f;
                StrokePad.Box(mesh, new Rect(c.x - r, c.y - r, r * 2, r * 2), r,
                    new Color32(255, 255, 204, 252), new Color32(255, 182, 30, 245));
            }
            StoryMarker.Glint(mesh, bounds.center + Vector2.right * radius, unit * .12f);
        }
    }
}
