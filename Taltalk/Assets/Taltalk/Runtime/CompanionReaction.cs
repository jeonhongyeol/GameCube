using UnityEngine;

namespace Taltalk
{
    internal sealed class CompanionReaction : MonoBehaviour
    {
        private float cheerAt = float.NegativeInfinity;
        private float nodAt = float.NegativeInfinity;
        private float enteredAt;

        private void OnEnable() => enteredAt = Time.unscaledTime;

        internal void Celebrate() => cheerAt = Time.unscaledTime;
        internal void Nod()
        {
            if (Time.unscaledTime - nodAt >= .36f) nodAt = Time.unscaledTime;
        }

        private void LateUpdate()
        {
            float age = Time.unscaledTime - cheerAt;
            float cheer = age < .80f ? Mathf.Sin(age * Mathf.PI / .80f) : 0;
            float nodAge = Time.unscaledTime - nodAt;
            float nod = nodAge < .36f ? Mathf.Sin(nodAge * Mathf.PI / .36f) : 0;
            float breath = Mathf.Sin((Time.unscaledTime - enteredAt) * 1.72f);
            var rect = (RectTransform)transform;
            rect.anchoredPosition = new Vector2(0, rect.rect.height * (.010f * breath + .13f * cheer));
            transform.localScale = new Vector3(1 + cheer * .06f, 1 + breath * .014f + cheer * .10f - .045f * nod, 1);
            transform.localRotation = Quaternion.Euler(0, 0, breath + 6 * cheer - 5 * nod);
        }
    }
}
