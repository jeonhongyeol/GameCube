using Taltalk.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    // The interaction and the image use the same deformation, even during a camera move.
    internal sealed class StoryPainting : RawImage
    {
        private const int Columns = 44, Rows = 28;
        private float time, voice, zoom, faceZoom, hop, tilt;
        private Vector2 propMotion;
        private Vector2 focus, actor, prop;
        internal Vector2 ObjectCenter => Deform(prop);
        internal Vector2 FaceCenter => Deform(actor);
        internal float ObjectShine { get; private set; }
        internal float ActionStrength { get; private set; }
        internal float Cheer { get; private set; }

        internal void Open(Texture2D art, StoryScene scene)
        {
            texture = art;
            raycastTarget = false;
            actor = new Vector2(scene.FaceX, scene.FaceY);
            prop = new Vector2(scene.ObjectX, scene.ObjectY);
            faceZoom = scene.FaceZoom;
            time = voice = zoom = hop = tilt = ObjectShine = ActionStrength = Cheer = 0;
            propMotion = Vector2.zero;
            SetVerticesDirty();
        }

        internal void Animate(int beat, float age, float pageAge, float speech, float shine, float reaction, BookEffect effect)
        {
            time = pageAge;
            voice = speech;
            ObjectShine = shine;

            // Push in on the object after the establishing shot, then hand the focus to the speaker.
            float establishing = Mathf.SmoothStep(0, 1, pageAge / 1.2f);
            float speakerShot = beat < 2 ? 0 : beat == 2 ? Mathf.SmoothStep(0, 1, age / .85f) : 1;
            focus = Vector2.Lerp(prop, actor, speakerShot);
            zoom = Mathf.Lerp(.105f, faceZoom * .66f, speakerShot) * establishing;
            if (beat == 3) zoom *= 1 - .40f * Mathf.SmoothStep(0, 1, age / 2f);

            float clock = age / (beat == 0 ? 1.1f : 1.55f);
            float action = beat is 0 or 2 ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(clock)) : 0;
            Cheer = Mathf.Sin(Mathf.PI * Mathf.Clamp01(reaction));
            ActionStrength = Mathf.Max(action, Cheer);
            float rhythm = Mathf.Sin((age + reaction * Cheer) * 13);
            hop = effect switch
            {
                BookEffect.Jump or BookEffect.Boing => ActionStrength * .055f,
                BookEffect.Giggle => ActionStrength * (.018f + .013f * rhythm),
                _ => Cheer * .025f
            };
            tilt = effect == BookEffect.Whoosh ? .038f * ActionStrength : .012f * rhythm * ActionStrength;
            propMotion = effect switch
            {
                BookEffect.Splash => new Vector2(.014f * rhythm, .045f) * ActionStrength,
                BookEffect.Whoosh => new Vector2(.041f * (1 - Mathf.Clamp01(clock)), .018f) * ActionStrength,
                BookEffect.Pop or BookEffect.Boing => Vector2.up * (.036f * ActionStrength),
                _ => Vector2.up * (.012f * ActionStrength)
            };
            SetVerticesDirty();
        }

        private Vector2 Deform(Vector2 uv)
        {
            Vector2 p = uv + (uv - focus) * zoom;
            float body = Mathf.Clamp01(1 - (uv - actor).sqrMagnitude * 10);
            float action = Mathf.Clamp01(1 - (uv - prop).sqrMagnitude * 27);
            float edge = Mathf.Clamp01(6 * Mathf.Min(Mathf.Min(uv.x, 1 - uv.x), Mathf.Min(uv.y, 1 - uv.y)));
            float nod = .006f * Mathf.Sin(3.2f * time) + voice * .011f;
            p.y += edge * body * body * (nod + hop);
            p.x += edge * body * body * tilt;
            p += edge * action * action * propMotion;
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
                mesh.AddVert(box.min + Vector2.Scale(Deform(uv), box.size), color, uv);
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
