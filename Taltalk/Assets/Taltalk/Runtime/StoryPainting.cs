using Taltalk.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    // The interaction and the image use the same deformation, even during a camera move.
    internal sealed class StoryPainting : RawImage
    {
        private const int Columns = 44, Rows = 28;
        private float turn, time, voice, zoom, faceZoom, hop, tilt, wobble;
        private Vector2 focus, actor, prop;
        internal Vector2 ObjectCenter => Deform(prop);
        internal Vector2 FaceCenter => Deform(actor);
        internal float ObjectShine { get; private set; }
        internal float Cheer { get; private set; }

        internal void Open(Texture2D art, StoryScene scene)
        {
            texture = art;
            raycastTarget = false;
            actor = new Vector2(scene.FaceX, scene.FaceY);
            prop = new Vector2(scene.ObjectX, scene.ObjectY);
            faceZoom = scene.FaceZoom;
            turn = time = voice = zoom = hop = tilt = wobble = ObjectShine = Cheer = 0;
            SetVerticesDirty();
        }

        internal void Animate(int beat, float age, float pageAge, float speech, float shine, float reaction, BookEffect effect)
        {
            float fraction = Mathf.Clamp01(age / ListeningStory.SecondsPerLine);
            // Keep breathing and facial motion continuous when a bilingual line needs extra time.
            time = pageAge;
            turn = 1 - Mathf.SmoothStep(0, 1, time / .65f);
            voice = speech;
            ObjectShine = shine;
            // Pull back for the search so even a target near the edge stays reachable.
            float travel = Mathf.SmoothStep(0, 1, fraction);
            focus = beat < 2 ? prop : actor;
            zoom = (beat < 2 ? .21f : faceZoom) * (beat % 2 == 0 ? travel : 1 - travel);
            Cheer = Mathf.Sin(Mathf.PI * Mathf.Clamp01(reaction));
            float energy = Mathf.Sin(reaction * 16) * Cheer;
            hop = effect switch
            {
                BookEffect.Jump or BookEffect.Splash => Cheer * .070f,
                BookEffect.Boing => Mathf.Abs(energy) * .065f,
                BookEffect.Giggle => energy * .038f,
                _ => Cheer * .032f
            };
            tilt = (effect == BookEffect.Whoosh ? .045f : .018f) * energy;
            wobble = (effect == BookEffect.Twinkle ? .014f : .036f) * energy;
            SetVerticesDirty();
        }

        private Vector2 Deform(Vector2 uv)
        {
            Vector2 p = uv + (uv - focus) * zoom;
            float body = Mathf.Clamp01(1 - (uv - actor).sqrMagnitude * 10);
            float action = Mathf.Clamp01(1 - (uv - prop).sqrMagnitude * 19);
            float lockY = Mathf.Clamp01(3 * Mathf.Min(uv.y, 1 - uv.y));
            float lockX = Mathf.Clamp01(7 * Mathf.Min(uv.x, 1 - uv.x));
            float nod = .013f * Mathf.Sin(3.2f * time) + voice * .017f;
            float gesture = .014f * Mathf.Sin(time * 4.2f);
            p.y += lockY * (body * body * (nod + hop) + action * action * (gesture + wobble));
            p.x += lockX * body * body * (.007f * Mathf.Sin(time * 2) + tilt);
            p.x = Mathf.Lerp(p.x, .015f * uv.x, turn);
            p.y += Mathf.Sin(uv.x * Mathf.PI) * turn * .055f * (uv.y - .5f);
            return p;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (texture == null) return;
            var box = rectTransform.rect;
            for (int y = 0; y <= Rows; y++)
            for (int x = 0; x <= Columns; x++)
            {
                var uv = new Vector2(x / (float)Columns, y / (float)Rows);
                float curl = Mathf.Sin(uv.x * Mathf.PI) * turn;
                mesh.AddVert(box.min + Vector2.Scale(Deform(uv), box.size), Color.Lerp(Color.white, Color.gray, curl), uv);
                if (x == 0 || y == 0) continue;
                int i = mesh.currentVertCount - 1, below = i - Columns - 1;
                mesh.AddTriangle(below - 1, i - 1, i);
                mesh.AddTriangle(i, below, below - 1);
            }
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
