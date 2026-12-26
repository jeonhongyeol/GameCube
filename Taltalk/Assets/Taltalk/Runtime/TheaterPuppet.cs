using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    // Animated hosts on the book shelf and the English adventure entrance.
    internal sealed class TheaterPuppet : RawImage
    {
        private const int Columns = 38, Rows = 54;
        private struct Joint
        {
            internal Vector2 UV;
            internal float Lid, Jaw, Paw, Ear, Head, Foot;
        }
        private Joint[] joints;
        private RectTransform shadow;
        private bool child, animate;
        private float entrance;
        private float tilt, blink, close, gesture, ears, step, lift, breath, approach;

        internal void Bind(bool cub, RectTransform contact, bool motion)
        {
            child = cub;
            shadow = contact;
            animate = motion;
            entrance = Time.unscaledTime;
            texture = PictureArt.Load(cub ? "BoriCub" : "BoriParent");
            raycastTarget = false;
            joints = new Joint[(Columns + 1) * (Rows + 1)];
            for (int i = 0; i < joints.Length; i++)
            {
                float x = i % (Columns + 1) / (float)Columns;
                float y = i / (Columns + 1) / (float)Rows;
                bool left = x < (cub ? .42f : .577f);
                float ex = cub ? (left ? .296f : .554f) : (left ? .458f : .702f);
                float ey = cub ? (left ? .728f : .71f) : (left ? .703f : .714f);
                float mouth = cub ? .59f : .588f;
                float reach = Weight(y - .375f, .055f, .163f);
                joints[i] = new Joint
                {
                    UV = new Vector2(x, y),
                    Lid = (ey - y) * Weight(x - ex, .054f, .096f) * Weight(y - ey, .042f, .085f),
                    Jaw = (mouth - y) * Weight(x - (cub ? .417f : .585f), .056f, .106f)
                        * Weight(y - mouth, .023f, .055f),
                    Paw = reach * (1 - Weight(x - .5f, .225f, .453f)) * (left == cub ? 1 : -.34f),
                    Ear = (1 - Weight(x - .5f, .24f, .38f)) * Weight(y - .825f, .04f, .133f),
                    Head = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.41f, .62f, y)),
                    Foot = Weight(y, .055f, .20f) * (x < .5f ? -1 : 1)
                };
            }
        }

        private static float Weight(float v, float inner, float outer) =>
            Mathf.SmoothStep(1, 0, Mathf.InverseLerp(inner, outer, Mathf.Abs(v)));

        // The small guide beside the book shares the narration clock instead of the menu clock.
        internal void React(float time, float cheer, float speech)
        {
            float wave = Mathf.Sin(13 * time);
            blink = Mathf.Max(.92f * Weight(Mathf.Repeat(time, 3.7f) - 2.1f, .02f, .13f),
                cheer * (.64f + .25f * wave));
            close = .64f * (1 - Mathf.Clamp01(speech * 1.5f + cheer));
            lift = .10f * cheer + .012f * speech;
            gesture = .024f * (1 + wave) * cheer;
            breath = Mathf.Sin(time * 3);
            ears = .04f * cheer * wave;
            tilt = .065f * breath + .09f * cheer;
            SetVerticesDirty();
        }

        private void LateUpdate()
        {
            if (!animate) return;
            float time = Time.unscaledTime - entrance;
            float t = time + (child ? .53f : 0);
            bool waving = Mathf.Repeat(t, 4.8f) < 1.75f;
            float wave = Mathf.Sin(t * 6.4f);
            float jump = child ? Mathf.Max(0, Mathf.Sin(Mathf.Min(1, Mathf.Repeat(t, 5) * 2) * Mathf.PI)) : 0;
            approach = 1 - Mathf.SmoothStep(0, 1, time / .85f);
            step = Mathf.Sin(t * 16) * approach;
            breath = Mathf.Sin(t * 2.7f);
            lift = .012f * Mathf.Abs(step) + .082f * jump;
            blink = .90f * Weight(Mathf.Repeat(t, child ? 2.64f : 3.25f) - 1.7f, .02f, .123f);
            close = .44f * (1 - jump) * (.65f + .35f * breath);
            // Keep the maximum paw displacement below the blend span to avoid folded triangles.
            gesture = (waving ? .025f : .014f) * (1 + wave) + .014f * jump;
            ears = .016f * Mathf.Sin(t * 4.1f) + .027f * jump;
            tilt = .057f * Mathf.Sin(t * 2) + (child ? -1 : 1) * (waving ? .041f * wave : .052f);
            shadow.localScale = Vector3.one * (1 - 2.2f * lift);
            shadow.anchoredPosition = new Vector2(rectTransform.rect.width * (child ? .21f : -.21f) * approach, 0);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (texture == null || joints == null) return;
            var bounds = rectTransform.rect;
            float scale = Mathf.Min(bounds.width / texture.width, bounds.height / texture.height);
            var size = new Vector2(texture.width, texture.height) * scale;
            Vector2 origin = new Vector2(bounds.center.x - size.x * .5f, bounds.yMin) + shadow.anchoredPosition;
            for (int i = 0; i < joints.Length; i++)
            {
                Joint joint = joints[i];
                Vector2 p = joint.UV;
                p.y += joint.Lid * blink + joint.Jaw * close + joint.Ear * ears
                    + joint.Paw * gesture + joint.Foot * .025f * step;
                p.x += joint.Head * tilt * (p.y - .48f);
                p.y += lift + .014f * breath * p.y - .58f * joint.Head * tilt * (p.x - .5f);
                mesh.AddVert(origin + Vector2.Scale(p, size), color, joint.UV);
                if (i <= Columns || i % (Columns + 1) == 0) continue;
                int below = i - Columns - 1;
                mesh.AddTriangle(below - 1, i - 1, i);
                mesh.AddTriangle(i, below, below - 1);
            }
        }
    }
}
