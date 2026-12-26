using UnityEngine;
using UnityEngine.EventSystems;

namespace Taltalk
{
    internal sealed class DollSpin : MonoBehaviour, IDragHandler
    {
        internal ToyStage Stage;
        internal ToyStage.Toy Doll;
        internal float Yaw;

        public void OnDrag(PointerEventData eventData)
        {
            if (Stage == null || Doll == null) return;
            Yaw += eventData.delta.x * .45f;
            Stage.TurnToy(Doll, Yaw);
        }

        private void LateUpdate()
        {
            if (Stage == null || Doll == null || Reduce()) return;
            Yaw += Time.unscaledDeltaTime * 18f;
            Stage.TurnToy(Doll, Yaw);
        }

        private static bool Reduce() => PlayerPrefs.GetInt("Taltalk.settings.reduceMotion", 0) != 0;
    }
}
