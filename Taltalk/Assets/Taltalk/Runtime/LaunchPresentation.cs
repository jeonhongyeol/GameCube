using System.Collections;
using Taltalk.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    public sealed partial class PracticeApp
    {
        private RawImage launchArtwork;
        private RectTransform launchSafeArea;
        private bool skipLaunch;
        private bool buildingFirstMenu = true;

        private void ReadMenu(string cue)
        {
            StartChildGuide(cue, autoplay: !buildingFirstMenu && launchArtwork == null, menu: true);
        }

        private void ShowLaunchPresentation(Transform canvas)
        {
            var art = Resources.Load<Texture2D>("Taltalk/Launch");
            if (art == null)
            {
                ReplayActivityInstruction();
                return;
            }

            RectTransform cover = Rect(canvas, "Launch presentation", 0, 0, 1, 1);
            var fade = cover.gameObject.AddComponent<CanvasGroup>();
            launchArtwork = Rect(cover, "Launch artwork", 0, 0, 1, 1).gameObject.AddComponent<RawImage>();
            launchArtwork.texture = art;
            var skip = launchArtwork.gameObject.AddComponent<Button>();
            skip.targetGraphic = launchArtwork;
            skip.transition = Selectable.Transition.None;
            skip.onClick.AddListener(() => skipLaunch = true);
            AccessibilityName(skip, "시작 화면 건너뛰기");

            launchSafeArea = Rect(cover, "Launch title safe area", 0, 0, 1, 1);
            LaunchWord(AppIdentity.Callout, new Color32(255, 218, 134, 255), 54, .27f, .735f, .73f, .883f);
            LaunchWord(AppIdentity.Name, Cream, 78, .09f, .552f, .91f, .750f);

            FrameLaunchPresentation();
            StartCoroutine(RevealHome(fade));
        }

        private void LaunchWord(string word, Color color, int size, float left, float bottom, float right, float top)
        {
            Text label = Label(launchSafeArea, word, size, left, bottom, right, top, Color.clear);
            label.fontStyle = FontStyle.Bold;
            label.color = color;
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = Wood;
            outline.effectDistance = new Vector2(4, -4);
        }

        private void FrameLaunchPresentation()
        {
            if (launchArtwork == null) return;
            launchSafeArea.anchorMin = safe.anchorMin;
            launchSafeArea.anchorMax = safe.anchorMax;
            FitArtwork(launchArtwork, .5f, .16f);
        }

        private IEnumerator RevealHome(CanvasGroup fade)
        {
            float started = Time.unscaledTime;
            while (!skipLaunch && Time.unscaledTime - started < .90f)
            {
                if (!ReduceMotion)
                {
                    float t = Mathf.Clamp01((Time.unscaledTime - started) / .57f);
                    float scale = Mathf.Lerp(.92f, 1f, t) + Mathf.Sin(t * Mathf.PI) * .085f;
                    launchSafeArea.localScale = Vector3.one * scale;
                }
                yield return null;
            }

            if (!ReduceMotion)
            {
                const float fadeSeconds = .22f;
                float start = Time.unscaledTime;
                while (Time.unscaledTime - start < fadeSeconds)
                {
                    fade.alpha = Mathf.Clamp01(1 - (Time.unscaledTime - start) / fadeSeconds);
                    yield return null;
                }
            }

            launchArtwork = null;
            launchSafeArea = null;
            fade.gameObject.SetActive(false);
            Destroy(fade.gameObject);
            SpeakChildGuide(point: true);
        }
    }
}
