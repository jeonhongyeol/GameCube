using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Taltalk
{
    internal sealed partial class ToyStage
    {
        private readonly List<Transform> progressLights = new List<Transform>();
        private readonly List<Transform> bridgeSteps = new List<Transform>();
        private readonly List<(Toy Bubble, float Scale)> floatingBubbles = new List<(Toy, float)>();
        private readonly List<Toy> seesawWeights = new List<Toy>();

        internal void PutOnSeesaw(Toy block)
        {
            if (block != null) seesawWeights.Add(block);
        }

        private void PlaceSeesawWeights()
        {
            if (scaleBeam == null || scaleBeam.Tilt == 0) return;
            float verdict = Mathf.Sin(scaleBeam.Root.localEulerAngles.z * Mathf.Deg2Rad);
            foreach (var block in seesawWeights)
            {
                Position(block);
                float offset = (block.Position.x - scaleBeam.Position.x) * StageHeight * lastAspect;
                block.Root.localPosition += Vector3.up * (offset * verdict);
            }
        }

        internal void SetOutBlockTrays()
        {
            foreach (float x in new[] { .46f, .76f })
            {
                var tray = Root("Block sorting tray", x, .345f, 1.12f);
                tray.KeepOnRefresh = true;
                Piece(tray, PrimitiveType.Cube, 0, 0, .05f, 2.5f, .18f, .76f, TrainWood);
                Piece(tray, PrimitiveType.Cube, 0, .095f, -.31f, 2.5f, .16f, .13f, Walnut);
                foreach (int side in new[] { -1, 1 })
                    Piece(tray, PrimitiveType.Cube, side * 1.18f, .105f, 0, .14f, .15f, .75f, TrainWood);
            }
        }

        internal void MeadowProgress(int total, int completed)
        {
            for (int i = 0; i < total; i++)
            {
                float x = .62f + (i - (total - 1) / 2f) * .076f;
                progressLights.Add(MakeLantern(x, .291f, .55f, i < completed));
            }
        }

        private Transform MakeLantern(float x, float y, float size, bool lit)
        {
            var lantern = Root("Meadow lantern", x, y, size);
            Piece(lantern, PrimitiveType.Cube, 0, .35f, 0, .61f, .13f, .49f, Walnut);
            Piece(lantern, PrimitiveType.Cube, 0, -.33f, 0, .61f, .13f, .49f, Walnut);
            Piece(lantern, PrimitiveType.Cube, 0, 0, 0, .49f, .69f, .45f, new Color32(113, 76, 56, 255));
            var light = Piece(lantern, PrimitiveType.Sphere, 0, 0, -.23f, .43f, .56f, .27f,
                lit ? Glow : new Color32(172, 143, 109, 255));
            light.gameObject.name = "Lantern flame";
            foreach (int side in new[] { -1, 1 })
                Piece(lantern, PrimitiveType.Cube, .23f * side, .0f, -.24f, .064f, .57f, .055f, Walnut);
            Piece(lantern, PrimitiveType.Sphere, 0, .445f, 0, .23f, .15f, .20f, Glow);
            return light;
        }

        internal void LightNextLantern(int index, bool animate)
        {
            if (index < 0 || index >= progressLights.Count) return;
            var flame = progressLights[index];
            flame.GetComponent<Renderer>().sharedMaterial = Paint(Glow);
            if (animate) StartCoroutine(GlowOnce(flame));
        }

        internal void WritingProgress(int total, int completed)
        {
            for (int i = 0; i < total; i++)
            {
                float x = .84f + (i - (total - 1) / 2f) * .033f;
                var toy = Root("Writing bridge step", x, .698f, .36f);
                bridgeSteps.Add(Piece(toy, PrimitiveType.Cube, 0, 0, 0, .90f, .22f, .46f,
                    i < completed ? Glow : new Color32(170, 198, 201, 255)));
            }
        }

        internal void PlaceBridgeStep(int index, bool animate)
        {
            if (index < 0 || index >= bridgeSteps.Count) return;
            var plank = bridgeSteps[index];
            plank.GetComponent<Renderer>().sharedMaterial = Paint(Glow);
            if (animate) StartCoroutine(GlowOnce(plank));
        }

        private static IEnumerator GlowOnce(Transform piece)
        {
            Vector3 size = piece.localScale;
            for (float t = 0; t < .41f && piece != null; t += Time.unscaledDeltaTime)
            {
                piece.localScale = size * (1 + .38f * Mathf.Sin(Mathf.PI * t / .41f));
                yield return null;
            }
            if (piece != null) piece.localScale = size;
        }

        internal void AnimateBubble(Toy bubble, bool animate)
        {
            if (bubble != null && animate) floatingBubbles.Add((bubble, bubble.Root.localScale.x));
        }

        internal void ReleaseBubble(Toy bubble) => floatingBubbles.RemoveAll(item => item.Bubble == bubble);

        private void BreatheBubbles()
        {
            foreach (var (bubble, scale) in floatingBubbles)
            {
                if (bubble.Root == null || !bubble.Root.gameObject.activeSelf) continue;
                float wave = Mathf.Sin(Time.unscaledTime * 2.5f + bubble.Position.x * 8);
                bubble.Root.localScale = new Vector3(1 + .021f * wave, 1 - .021f * wave, 1) * scale;
            }
        }
    }
}
