using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Taltalk
{
    internal sealed class BubbleChoiceMotion : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private ToyStage stage;
        private ToyStage.Toy bubble;
        private RectTransform hit;
        private CanvasGroup label;
        private Text glyphText;
        private Color baseGlyphColor;
        private Vector2 center;
        private Vector2 drift;
        private float age, phase;
        private float burst = -1, wobble = -1;
        private Func<bool> clockRunning;
        private int? heldPointer;

        internal Vector2 Center => center + drift;

        internal void Setup(ToyStage toyStage, ToyStage.Toy toy, Vector2 point, int index, Func<bool> running)
        {
            stage = toyStage;
            bubble = toy;
            hit = (RectTransform)transform;
            center = point;
            phase = index * 1.87f;
            label = gameObject.AddComponent<CanvasGroup>();
            glyphText = GetComponentInChildren<Text>();
            if (glyphText != null) baseGlyphColor = glyphText.color;
            clockRunning = running;
        }

        internal void Flutter() => wobble = 0;

        public void OnPointerDown(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left && !heldPointer.HasValue) heldPointer = data.pointerId;
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (heldPointer == data.pointerId) heldPointer = null;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) heldPointer = null;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) heldPointer = null;
        }

        internal void Pop()
        {
            burst = 0;
            label.blocksRaycasts = false;
            stage?.LightBubble(bubble);
        }

        private void LateUpdate()
        {
            if (hit == null || !clockRunning() || (heldPointer.HasValue && burst < 0)) return;
            float step = Mathf.Min(Time.unscaledDeltaTime, .075f);
            age += step;
            float squash = 1 + Mathf.Sin(age * 2.25f + phase) * .026f;
            if (burst < 0)
            {
                drift = new Vector2(.011f * Mathf.Cos(age * 1.8f + phase), .024f * Mathf.Sin(age * 1.55f + phase));
                float shakeScale = 1;
                if (wobble >= 0 && wobble < .48f)
                {
                    wobble += step;
                    float decay = Mathf.Clamp01(1 - wobble / .48f);
                    drift.x += .028f * Mathf.Sin(wobble * 56f) * decay;
                    drift.y += .007f * Mathf.Cos(wobble * 48f) * decay;
                    shakeScale = 1 + .04f * Mathf.Sin(wobble * 42f) * decay;
                    if (glyphText != null)
                        glyphText.color = Color.Lerp(baseGlyphColor, new Color32(255, 132, 118, 255), decay * .72f);
                }
                else if (wobble >= .48f)
                {
                    wobble = -1;
                    if (glyphText != null) glyphText.color = baseGlyphColor;
                }
                Move(squash, shakeScale);
                return;
            }

            burst += step;
            float t = burst / .61f;
            float swell = t < .39f ? Mathf.Lerp(1, 1.34f, Mathf.SmoothStep(0, 1, t / .39f)) :
                Mathf.Lerp(1.34f, .15f, Mathf.SmoothStep(0, 1, (t - .39f) / .61f));
            label.alpha = 1 - Mathf.SmoothStep(0, 1, (t - .38f) / .62f);
            Move(1, swell);
            if (t < 1) return;
            if (bubble != null) bubble.Root.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        private void Move(float squash, float scale)
        {
            var area = ((RectTransform)hit.parent).rect;
            hit.anchoredPosition = Vector2.Scale(drift, area.size);
            hit.localScale = new Vector3(scale * squash, scale / squash, 1);
            stage?.PoseBubble(bubble, Center, squash, scale);
        }
    }

    internal sealed class BubbleIllustration : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect area = rectTransform.rect;
            float radius = Mathf.Min(area.width, area.height) * .48f;
            StrokePad.Box(mesh, new Rect(area.center - Vector2.one * radius, Vector2.one * radius * 2),
                radius, new Color32(253, 250, 218, 250), color);
            var glint = area.center + new Vector2(-.35f, .46f) * radius;
            StrokePad.Box(mesh, new Rect(glint, new Vector2(radius * .37f, radius * .21f)), radius * .10f,
                new Color32(255, 255, 248, 222));
        }
    }

    internal sealed class WrongShakeEffect : MonoBehaviour
    {
        private Vector2 restPosition;
        private bool hasRest;
        private float elapsed = -1;
        private float duration = .46f;
        private float amplitude = 16f;
        private Action onStep;

        internal static void Trigger(RectTransform target, Action onStep = null, float amplitude = 16f)
        {
            if (target == null) return;
            var fx = target.GetComponent<WrongShakeEffect>() ?? target.gameObject.AddComponent<WrongShakeEffect>();
            fx.Begin(onStep, amplitude);
        }

        private void Begin(Action stepCallback, float shakeAmplitude)
        {
            var rect = (RectTransform)transform;
            if (!hasRest)
            {
                restPosition = rect.anchoredPosition;
                hasRest = true;
            }
            else if (elapsed < 0)
            {
                restPosition = rect.anchoredPosition;
            }
            onStep = stepCallback;
            amplitude = shakeAmplitude;
            elapsed = 0;
        }

        private void LateUpdate()
        {
            if (elapsed < 0) return;
            var rect = (RectTransform)transform;
            elapsed += Mathf.Min(Time.unscaledDeltaTime, .05f);
            if (elapsed >= duration)
            {
                elapsed = -1;
                rect.anchoredPosition = restPosition;
                onStep?.Invoke();
                return;
            }
            float decay = Mathf.Clamp01(1 - elapsed / duration);
            float dx = Mathf.Sin(elapsed * 58f) * amplitude * decay;
            float dy = Mathf.Cos(elapsed * 46f) * (amplitude * .22f) * decay;
            rect.anchoredPosition = restPosition + new Vector2(dx, dy);
            onStep?.Invoke();
        }
    }
}
