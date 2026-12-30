using UnityEngine;
using UnityEngine.EventSystems;

namespace Taltalk
{
    internal sealed class DollSpin : MonoBehaviour, IDragHandler, IPointerDownHandler
    {
        internal ToyStage Stage;
        internal ToyStage.Toy Doll;
        internal float Yaw;
        internal bool AutoTurn = true;

        private bool inspecting;
        private float frontView = 1.6f;

        public void OnPointerDown(PointerEventData eventData) => inspecting = true;

        public void OnDrag(PointerEventData eventData)
        {
            if (Stage == null || Doll == null) return;
            Yaw += eventData.delta.x * 540f / Mathf.Max(1, Screen.width);
            Stage.TurnToy(Doll, Yaw);
        }

        private void LateUpdate()
        {
            if (!AutoTurn || inspecting || Stage == null || Doll == null || Reduce()) return;
            frontView -= Time.unscaledDeltaTime;
            if (frontView > 0f) return;
            float speed = Mathf.SmoothStep(0f, 14f, Mathf.Clamp01(-frontView));
            Yaw = Mathf.Repeat(Yaw + Time.unscaledDeltaTime * speed, 360f);
            Stage.TurnToy(Doll, Yaw);
        }

        private static bool Reduce() => PlayerPrefs.GetInt("Taltalk.settings.reduceMotion", 0) != 0;
    }
}
