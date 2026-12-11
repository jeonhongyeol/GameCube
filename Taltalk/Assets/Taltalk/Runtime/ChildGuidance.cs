using System;
using Taltalk.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    public sealed partial class PracticeApp
    {
        private sealed class ChildGuide
        {
            public string Cue, Detail, LastCue, LastDetail;
            public readonly ChildGuideClock Clock;
            public bool SpeakWhenQuiet;
            public RectTransform Target;
            public GuidePointer Pointer;
            public Action ShowStep;
            public Func<bool> Busy;

            public ChildGuide(bool menu) => Clock = new ChildGuideClock(menu);
        }

        private ChildGuide childGuide, suspendedGuide;
        private bool guideAppPaused;

        private void StartChildGuide(string cue, string detail = null, bool autoplay = true, bool menu = false)
        {
            EndChildGuide();
            childGuide = new ChildGuide(menu) { Cue = cue, Detail = detail };
            if (autoplay) SpeakChildGuide();
        }

        private void ChangeChildGuide(string cue, string detail = null, bool speakWhenQuiet = false, ChildGuide plan = null)
        {
            plan = plan ?? childGuide;
            if (plan == null) return;
            plan.Cue = cue;
            plan.Detail = detail;
            plan.SpeakWhenQuiet = speakWhenQuiet;
            plan.Clock.ObserveInput();
        }

        private void ChildCueNow(string cue, string detail = null)
        {
            ChangeChildGuide(cue, detail);
            SpeakChildGuide();
        }

        private void GuideToward(RectTransform target, ChildGuide plan = null)
        {
            plan = plan ?? childGuide;
            if (plan == null || plan.Target == target) return;
            RemoveGuidePointer(plan);
            plan.Target = target;
            if (target != null && !ReduceMotion) stage?.PointAt(target);
        }

        private void SpeakChildGuide(bool replay = false, bool point = false)
        {
            var guide = childGuide;
            if (guide == null) return;
            guide.SpeakWhenQuiet = false;
            guide.Clock.ObserveInput();
            if (point)
            {
                PointChildGuide();
                guide.ShowStep?.Invoke();
            }
            if (!replay && sound.HasNarration && guide.LastCue == guide.Cue && guide.LastDetail == guide.Detail) return;
            guide.LastCue = guide.Cue;
            guide.LastDetail = guide.Detail;
            sound.Prompt(guide.Cue, guide.Detail);
        }

        private void TickChildGuide()
        {
            var guide = childGuide;
            if (guide == null || guideAppPaused || launchArtwork != null ||
                (Application.isMobilePlatform && !Application.isFocused)) return;

            if (Input.touchCount > 0 || Input.GetMouseButton(0) || demo != null || guide.Busy?.Invoke() == true)
            {
                guide.Clock.ObserveInput();
                RemoveGuidePointer();
                return;
            }

            bool quiet = !sound.HasNarration;
            if (guide.SpeakWhenQuiet && quiet)
            {
                SpeakChildGuide(point: true);
                return;
            }
            if (!guide.Clock.Advance(Mathf.Min(Time.unscaledDeltaTime, .15f), quiet)) return;
            PointChildGuide();
            guide.ShowStep?.Invoke();
            sound.Prompt(guide.Cue, guide.Detail);
            guide.LastCue = guide.Cue;
            guide.LastDetail = guide.Detail;
        }

        private void PointChildGuide()
        {
            var guide = childGuide;
            if (guide?.Target == null || !guide.Target.gameObject.activeInHierarchy) return;
            RemoveGuidePointer();
            if (!ReduceMotion) stage?.PointAt(guide.Target);
            var marker = Rect(guide.Target, "Child guide pointer", .89f, .13f, .89f, .13f);
            marker.sizeDelta = new Vector2(58, 58);
            guide.Pointer = marker.gameObject.AddComponent<GuidePointer>();
            guide.Pointer.raycastTarget = false;
            guide.Pointer.Motion = !ReduceMotion;
        }

        private void RemoveGuidePointer(ChildGuide plan = null)
        {
            plan = plan ?? childGuide;
            if (plan?.Pointer == null) return;
            plan.Pointer.gameObject.SetActive(false);
            Destroy(plan.Pointer.gameObject);
            plan.Pointer = null;
        }

        private void EndChildGuide()
        {
            RemoveGuidePointer();
            childGuide = null;
        }
    }

    internal sealed class GuidePointer : MaskableGraphic
    {
        internal bool Motion;
        private float elapsed;

        private void LateUpdate()
        {
            elapsed += Time.unscaledDeltaTime;
            if (elapsed >= 2.7f)
            {
                Destroy(gameObject);
                return;
            }
            if (Motion)
                rectTransform.anchoredPosition = new Vector2(6, -6) * (.5f + .5f * Mathf.Sin(elapsed * 7));
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var box = rectTransform.rect;
            var fill = new Color32(255, 244, 180, 255);
            var edge = new Color32(137, 81, 37, 255);
            Point(new Vector2(-.24f, .20f), fill, 1.18f);
            Point(new Vector2(-.24f, .20f), edge, .95f);
            Point(new Vector2(-.24f, .20f), fill, .75f);

            void Point(Vector2 offset, Color32 tint, float scale)
            {
                Vector2 a = box.center + offset * box.width;
                float length = box.width * scale;
                int start = mesh.currentVertCount;
                mesh.AddVert(a, tint, Vector2.zero);
                mesh.AddVert(a + new Vector2(.62f, -.21f) * length, tint, Vector2.zero);
                mesh.AddVert(a + new Vector2(.38f, -.31f) * length, tint, Vector2.zero);
                mesh.AddVert(a + new Vector2(.22f, -.56f) * length, tint, Vector2.zero);
                mesh.AddTriangle(start, start + 1, start + 2);
                mesh.AddTriangle(start, start + 2, start + 3);
            }
        }
    }
}
