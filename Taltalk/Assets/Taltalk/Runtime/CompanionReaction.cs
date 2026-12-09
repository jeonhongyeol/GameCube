using UnityEngine;

namespace Taltalk
{
    internal sealed class CompanionReaction : MonoBehaviour
    {
        private float cheerAt = float.NegativeInfinity;

        internal void Celebrate() => cheerAt = Time.unscaledTime;

        private void LateUpdate()
        {
            float age = Time.unscaledTime - cheerAt;
            float cheer = age < .62f ? Mathf.Sin(age * Mathf.PI / .62f) : 0;
            float breath = Mathf.Sin(Time.unscaledTime * 2.5f) * .012f;
            transform.localScale = new Vector3(1 + cheer * .04f, 1 + breath + cheer * .09f, 1);
            transform.localRotation = Quaternion.Euler(0, 0, 4 * cheer);
        }
    }
}
