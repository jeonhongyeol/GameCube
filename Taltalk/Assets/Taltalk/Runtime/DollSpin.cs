using UnityEngine;
using UnityEngine.EventSystems;

namespace Taltalk
{
    internal sealed class DollSpin : MonoBehaviour, IDragHandler, IPointerDownHandler
    {
        internal ToyStage Stage;
        internal ToyStage.Toy Doll;
        internal float Yaw;

        private bool inspecting;

        public void OnPointerDown(PointerEventData eventData) => inspecting = true;

        public void OnDrag(PointerEventData eventData)
        {
            if (Stage == null || Doll == null) return;
            Yaw += eventData.delta.x * 540f / Mathf.Max(1, Screen.width);
            Stage.TurnToy(Doll, Yaw);
        }

        private void LateUpdate()
        {
            if (inspecting || Stage == null || Doll == null || Reduce()) return;
            Yaw += Time.unscaledDeltaTime * 18f;
            Stage.TurnToy(Doll, Yaw);
        }

        private static bool Reduce() => PlayerPrefs.GetInt("Taltalk.settings.reduceMotion", 0) != 0;
    }
}
