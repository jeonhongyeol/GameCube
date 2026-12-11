using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Scripting;
using UnityEngine.UI;

namespace Taltalk
{
    public sealed partial class PracticeApp
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private const int AccessibilityScale = 10000;
        private AndroidJavaClass accessibilityBridge;
        private AndroidJavaObject accessibilityActivity;
        private Transform accessibilityPage;
        private float accessibilityCheck;
        private int accessibilityRevision, nextAccessibleId;
        private readonly Vector3[] accessibleCorners = new Vector3[4];
        private readonly Dictionary<RectTransform, int> accessibleIds = new Dictionary<RectTransform, int>();
        private readonly Dictionary<int, Button> accessibleButtons = new Dictionary<int, Button>();
        private readonly Dictionary<Button, string> accessibleNames = new Dictionary<Button, string>();
        private string[] publishedLabels = System.Array.Empty<string>();
        private int[] publishedItems = System.Array.Empty<int>();

        private Transform AccessibilityRoot =>
            launchArtwork != null ? launchArtwork.transform.parent : pauseOverlay != null ? pauseOverlay : page;
#endif

        private void StartAndroidAccessibility()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
#if UNITY_6000_0_OR_NEWER
                accessibilityActivity = UnityEngine.Android.AndroidApplication.currentActivity;
#else
                using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                accessibilityActivity = unity.GetStatic<AndroidJavaObject>("currentActivity");
#endif
                if (accessibilityActivity == null) return;
                accessibilityBridge = new AndroidJavaClass("com.gamecube.taltalk.TaltalkAccessibility");
                accessibilityBridge.CallStatic("attach", accessibilityActivity, gameObject.name);
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("TalkBack 연결을 시작할 수 없습니다. " + exception.Message);
                StopAndroidAccessibility();
            }
#endif
        }

        private void StopAndroidAccessibility()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (accessibilityBridge != null && accessibilityActivity != null)
                    accessibilityBridge.CallStatic("detach", accessibilityActivity);
            }
            catch (AndroidJavaException exception)
            {
                Debug.LogWarning(exception.Message);
            }
            finally
            {
                accessibilityBridge?.Dispose();
#if !UNITY_6000_0_OR_NEWER
                accessibilityActivity?.Dispose();
#endif
                accessibilityBridge = null;
                accessibilityActivity = null;
            }
#endif
        }

        private void AccessibilityName(Button button, string label)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            accessibleNames[button] = label;
#endif
        }

        private void ClearAccessibleNames()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            accessibleNames.Clear();
#endif
        }

        private void TickAndroidAccessibility()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (accessibilityBridge == null || Time.unscaledTime < accessibilityCheck || !Application.isFocused) return;
            accessibilityCheck = Time.unscaledTime + .20f;
            try
            {
                if (!accessibilityBridge.CallStatic<bool>("isActive"))
                {
                    accessibilityPage = null;
                    accessibleButtons.Clear();
                    accessibleIds.Clear();
                    return;
                }
                PublishAccessiblePage();
            }
            catch (AndroidJavaException exception)
            {
                Debug.LogWarning("TalkBack에 현재 화면을 전달할 수 없습니다. " + exception.Message);
                StopAndroidAccessibility();
            }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private void PublishAccessiblePage()
        {
            Transform root = AccessibilityRoot;
            if (root == null) return;
            var labels = new List<string>();
            var packed = new List<int>();
            bool pageChanged = root != accessibilityPage;
            if (pageChanged)
            {
                accessibilityPage = root;
                accessibilityRevision++;
                accessibleIds.Clear();
                nextAccessibleId = 0;
            }

            accessibleButtons.Clear();
            foreach (var item in root.GetComponentsInChildren<RectTransform>())
            {
                var button = item.GetComponent<Button>();
                var text = item.GetComponent<Text>();
                string caption;
                if (button != null)
                {
                    if (!button.IsInteractable() || item.name == "World") continue;
                    if (!accessibleNames.TryGetValue(button, out caption))
                        caption = button.GetComponentInChildren<Text>()?.text ?? item.name;
                }
                else
                {
                    if (text == null || text.GetComponentInParent<Button>() != null) continue;
                    caption = text.text;
                }
                if (string.IsNullOrWhiteSpace(caption)) continue;
                item.GetWorldCorners(accessibleCorners);
                Vector2 bottomLeft = RectTransformUtility.WorldToScreenPoint(null, accessibleCorners[0]);
                Vector2 topRight = RectTransformUtility.WorldToScreenPoint(null, accessibleCorners[2]);
                int left = ScaleToDisplay(bottomLeft.x, Screen.width);
                int top = ScaleToDisplay(Screen.height - topRight.y, Screen.height);
                int right = ScaleToDisplay(topRight.x, Screen.width);
                int bottom = ScaleToDisplay(Screen.height - bottomLeft.y, Screen.height);
                if (right <= left || bottom <= top) continue;

                // Keep focus on the same control when its label or bounds change.
                if (!accessibleIds.TryGetValue(item, out int id))
                {
                    id = ++nextAccessibleId;
                    accessibleIds.Add(item, id);
                }
                labels.Add(caption);
                packed.Add(id);
                packed.Add(button != null ? 1 : 0);
                packed.Add(left);
                packed.Add(top);
                packed.Add(right);
                packed.Add(bottom);
                if (button != null) accessibleButtons[id] = button;
            }
            if (!pageChanged && labels.SequenceEqual(publishedLabels) && packed.SequenceEqual(publishedItems)) return;
            publishedLabels = labels.ToArray();
            publishedItems = packed.ToArray();
            accessibilityBridge.CallStatic("publish", accessibilityRevision, publishedLabels, publishedItems);
        }

        private static int ScaleToDisplay(float position, int size) =>
            Mathf.RoundToInt(Mathf.Clamp01(position / Mathf.Max(1, size)) * AccessibilityScale);
#endif

        [Preserve]
        public void ActivateAccessibleControl(string command)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Application.isFocused || AccessibilityRoot != accessibilityPage || string.IsNullOrEmpty(command)) return;
            string[] parts = command.Split(':');
            if (parts.Length != 2 || !int.TryParse(parts[0], out int pageId) || pageId != accessibilityRevision ||
                !int.TryParse(parts[1], out int id) || !accessibleButtons.TryGetValue(id, out Button button) ||
                button == null || !button.isActiveAndEnabled || !button.IsInteractable()) return;
            button.onClick.Invoke();
#endif
        }
    }
}
