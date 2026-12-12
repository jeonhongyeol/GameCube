using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    internal sealed class CompanionReaction : MonoBehaviour
    {
        private float cheerAt = float.NegativeInfinity;
        private float nodAt = float.NegativeInfinity;
        private float enteredAt;
        internal LessonSound Voice;
        internal RectTransform Shadow;
        private FittedArtwork artwork;
        private const int Columns = 32, Rows = 60;
        private struct Control
        {
            public Vector2 UV, Paw, Tail;
            public float Eye, Jaw;
        }
        private Control[] controls;
        private float blink, smile, waveHand, wag, tilt;

        // Bind once in portrait texture coordinates, independent of screen aspect ratio.
        internal void Bind(FittedArtwork art, bool panda)
        {
            artwork = art;
            art.Puppet = this;
            controls = new Control[(Columns + 1) * (Rows + 1)];
            for (int i = 0; i < controls.Length; i++)
            {
                float x = (i % (Columns + 1)) / (float)Columns;
                float y = (i / (Columns + 1)) / (float)Rows;
                bool left = x < (panda ? .423f : .48f);
                float eyeX = panda ? (left ? .269f : .619f) : (left ? .33f : .659f);
                float eyeY = panda ? (left ? .684f : .664f) : .625f;
                float jaw = y - (panda ? .571f : .518f);
                float paw = Weight(x - .864f, .071f, .22f) * Weight(y - (panda ? .459f : .414f), .024f, .128f);
                float tail = panda ? 0 : Weight(x - .105f, .063f, .217f) * Weight(y - .326f, .058f, .206f);
                controls[i] = new Control
                {
                    UV = new Vector2(x, y),
                    Eye = (eyeY - y) * Weight(x - eyeX, .074f, .134f) * Weight(y - eyeY, .054f, .088f),
                    Jaw = -jaw * Weight(x - (panda ? .424f : .475f), .066f, .113f) * Weight(jaw, .037f, .066f),
                    Paw = new Vector2(-.029f, .043f) * paw,
                    Tail = new Vector2(-.033f, .058f) * tail
                };
            }
        }

        private static float Weight(float d, float inner, float outer) =>
            Mathf.SmoothStep(1, 0, Mathf.InverseLerp(inner, outer, Mathf.Abs(d)));

        internal void Draw(VertexHelper mesh, Vector2 origin, Vector2 size, Color32 tint)
        {
            for (int i = 0; i < controls.Length; i++)
            {
                Control c = controls[i];
                var p = c.UV + c.Paw * waveHand + c.Tail * wag;
                p.y += c.Eye * blink + c.Jaw * smile;
                // Tilt after blinking so compressed eyelids follow the same arc as the face.
                float angle = tilt * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.36f, .66f, p.y));
                p.x += angle * (p.y - .43f);
                p.y -= angle * .48f * (p.x - .5f);
                mesh.AddVert(origin + Vector2.Scale(size, p), tint, c.UV);
                if (i <= Columns || i % (Columns + 1) == 0) continue;
                int below = i - Columns - 1;
                mesh.AddTriangle(below - 1, i - 1, i);
                mesh.AddTriangle(i, below, below - 1);
            }
        }

        private void OnEnable() => enteredAt = Time.unscaledTime;

        internal void Celebrate() => cheerAt = Time.unscaledTime;

        internal void Nod()
        {
            if (Time.unscaledTime - nodAt >= .36f) nodAt = Time.unscaledTime;
        }

        private void LateUpdate()
        {
            float elapsed = Time.unscaledTime - enteredAt;
            float age = Time.unscaledTime - cheerAt;
            float cheer = age < .88f ? Mathf.Max(0, Mathf.Sin((age - .12f) * Mathf.PI / .56f)) : 0;
            float crouch = Mathf.Max(Weight(age - .09f, 0, .09f), Weight(age - .71f, 0, .11f));
            float nodAge = Time.unscaledTime - nodAt;
            float nod = nodAge < .36f ? Mathf.Sin(nodAge * Mathf.PI / .36f) : 0;

            // Periodic friendly greeting bob every ~3.4s so Mori/Panda always feels warmly alive.
            float waveCycle = Mathf.Repeat(elapsed, 3.4f);
            float wave = waveCycle < 1.4f ? Mathf.Sin(waveCycle * Mathf.PI / 1.4f) : 0;
            float waveTilt = Mathf.Sin(waveCycle * 10f) * wave;

            float speech = Voice != null ? Voice.SpeechLevel : 0;
            float talkBounce = speech * (.45f + .55f * Mathf.Sin(elapsed * 19f));
            float breath = Mathf.Sin(elapsed * 2.15f);
            float sway = Mathf.Sin(elapsed * 1.25f);

            if (artwork != null)
            {
                blink = .88f * Weight(Mathf.Repeat(elapsed + .54f, 3.15f) - 1.98f, .026f, .125f);
                smile = .69f * (1 - Mathf.Clamp01(speech * 1.55f + cheer));
                waveHand = Mathf.Sin(elapsed * 13) * Mathf.Max(wave, cheer) + .13f * breath;
                wag = Mathf.Sin(elapsed * 4.3f + .7f);
                tilt = .085f * sway + .082f * nod - .054f * wave;
                artwork.SetVerticesDirty();
            }
            float lift = .013f * breath + .026f * wave + .161f * cheer + .024f * talkBounce - .044f * crouch;
            var rect = (RectTransform)transform;
            rect.anchoredPosition = new Vector2(
                rect.rect.width * (.010f * sway),
                rect.rect.height * lift);
            transform.localScale = new Vector3(
                1 - .014f * breath + .075f * cheer - .016f * talkBounce + .018f * wave + .084f * crouch,
                1 + .024f * breath + .09f * cheer - .048f * nod + .032f * talkBounce + .022f * wave - .09f * crouch,
                1);
            transform.localRotation = Quaternion.Euler(
                0, 0, sway * 2.8f + waveTilt * 4.5f + 7.2f * cheer - 5.5f * nod + talkBounce * 2.4f);

            if (Shadow != null)
            {
                float shadowScale = Mathf.Clamp(1f - lift * 1.6f, .68f, 1.08f);
                Shadow.localScale = new Vector3(shadowScale, shadowScale, 1);
            }
        }
    }

    internal sealed class CompanionShadow : MaskableGraphic
    {
        protected override void OnEnable()
        {
            base.OnEnable();
            raycastTarget = false;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var box = rectTransform.rect;
            if (box.width <= 0 || box.height <= 0) return;
            Vector2 c = box.center;
            float rx = box.width * .46f;
            float ry = box.height * .42f;
            int center = mesh.currentVertCount;
            mesh.AddVert(c, new Color32(42, 30, 18, 92), Vector2.zero);
            const int segs = 24;
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                mesh.AddVert(c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry), new Color32(42, 30, 18, 0), Vector2.zero);
            }
            for (int i = 0; i < segs; i++)
                mesh.AddTriangle(center, center + 1 + i, center + 1 + (i + 1) % segs);
        }
    }
}
