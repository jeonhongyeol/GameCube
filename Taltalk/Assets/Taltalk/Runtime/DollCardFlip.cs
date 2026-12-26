using UnityEngine;

namespace Taltalk
{
    // Flip the prize card from its back to the illustrated face.
    internal sealed class DollCardFlip : MonoBehaviour
    {
        internal GameObject Face;
        internal GameObject Back;
        internal bool Play;
        private float age;
        private bool swapped;

        private void Start()
        {
            if (Face != null) Face.SetActive(!Play);
            if (Back != null) Back.SetActive(Play);
        }

        private void Update()
        {
            if (!Play) return;
            age += Time.unscaledDeltaTime;
            float half = .28f;
            if (age < half)
            {
                float u = age / half;
                transform.localScale = new Vector3(Mathf.Lerp(1f, .04f, u), 1f, 1f);
                return;
            }
            if (!swapped)
            {
                swapped = true;
                if (Back != null) Back.SetActive(false);
                if (Face != null) Face.SetActive(true);
            }
            float v = Mathf.Clamp01((age - half) / half);
            transform.localScale = new Vector3(Mathf.Lerp(.04f, 1f, v), 1f, 1f);
            if (v >= 1f) Play = false;
        }
    }
}
