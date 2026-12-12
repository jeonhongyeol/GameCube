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
            float cheer = age < .88f ? Mathf.Sin(age * Mathf.PI / .88f) : 0;
            float nodAge = Time.unscaledTime - nodAt;
            float nod = nodAge < .36f ? Mathf.Sin(nodAge * Mathf.PI / .36f) : 0;

            // Periodic friendly greeting bob every ~3.4s so Mori/Panda always feels warmly alive.
            float waveCycle = Mathf.Repeat(elapsed + .8f, 3.4f);
            float wave = waveCycle < .85f ? Mathf.Sin(waveCycle * Mathf.PI / .85f) : 0;
            float waveTilt = waveCycle < .85f ? Mathf.Sin(waveCycle * Mathf.PI * 2f / .85f) * wave : 0;

            float speech = Voice != null ? Voice.SpeechLevel : 0;
            float talkBounce = speech * (.45f + .55f * Mathf.Sin(elapsed * 19f));
            float breath = Mathf.Sin(elapsed * 2.15f);
            float sway = Mathf.Sin(elapsed * 1.25f);

            float lift = .018f * breath + .026f * wave + .135f * cheer + .024f * talkBounce;
            var rect = (RectTransform)transform;
            rect.anchoredPosition = new Vector2(
                rect.rect.width * (.010f * sway),
                rect.rect.height * lift);
            transform.localScale = new Vector3(
                1 - .014f * breath + .075f * cheer - .016f * talkBounce + .018f * wave,
                1 + .024f * breath + .115f * cheer - .048f * nod + .032f * talkBounce + .022f * wave,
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
