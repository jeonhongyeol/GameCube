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
            float cheer = age < .85f ? Mathf.Sin(age * Mathf.PI / .85f) : 0;
            float nodAge = Time.unscaledTime - nodAt;
            float nod = nodAge < .36f ? Mathf.Sin(nodAge * Mathf.PI / .36f) : 0;
            float speech = Voice != null ? Voice.SpeechLevel : 0;
            float talkBounce = speech * (.5f + .5f * Mathf.Sin(elapsed * 18f));
            float breath = Mathf.Sin(elapsed * 1.95f);
            float sway = Mathf.Sin(elapsed * 1.15f);
            var rect = (RectTransform)transform;
            rect.anchoredPosition = new Vector2(
                rect.rect.width * (.006f * sway),
                rect.rect.height * (.011f * breath + .125f * cheer + .018f * talkBounce));
            transform.localScale = new Vector3(
                1 + cheer * .065f - .012f * talkBounce,
                1 + breath * .016f + cheer * .105f - .042f * nod + .024f * talkBounce,
                1);
            transform.localRotation = Quaternion.Euler(0, 0, sway * 1.6f + 6.5f * cheer - 5f * nod + talkBounce * 1.8f);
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
