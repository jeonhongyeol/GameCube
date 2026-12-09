using UnityEngine;

namespace Taltalk
{
    internal sealed partial class ToyStage
    {
        private readonly Transform[] companionEyes = new Transform[2];
        private readonly Transform[] companionArms = new Transform[2];
        private Transform headJoint;
        private bool companionMotion;
        private float companionScale, companionEntrance;
        private float progressReaction = float.NegativeInfinity;
        private float victoryReaction = float.NegativeInfinity;

        private static Transform Joint(string name, Transform parent, Vector3 position)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = position;
            return pivot;
        }

        private void RigEye(int side, Vector3 center, Transform white, Transform pupil, Transform light)
        {
            var joint = Joint("Eyelid pivot", mascot.Root, center);
            white.SetParent(joint, true);
            pupil.SetParent(joint, true);
            light.SetParent(joint, true);
            companionEyes[side < 0 ? 0 : 1] = joint;
        }

        private void RigArm(int side, Color32 arm, Color32 tip)
        {
            var joint = Joint("Shoulder pivot", mascot.Root, new Vector3(side * .258f, -.19f, -.074f));
            var limb = new Toy { Root = joint };
            Piece(limb, PrimitiveType.Sphere, .141f * side, -.11f, -.035f, .39f, .20f, .24f, arm, -side * 27);
            Piece(limb, PrimitiveType.Sphere, .269f * side, -.166f, -.135f, .193f, .178f, .15f, arm);
            Piece(limb, PrimitiveType.Sphere, .285f * side, -.166f, -.205f, .11f, .09f, .047f, tip);
            companionArms[side < 0 ? 0 : 1] = joint;
        }

        internal void ReactToProgress() => progressReaction = Time.unscaledTime;
        internal void Celebrate() => victoryReaction = Time.unscaledTime;

        private void AnimateCompanion()
        {
            if (mascot == null || !companionMotion) return;
            float now = Time.unscaledTime;
            float sceneTime = now - companionEntrance;
            float breath = Mathf.Sin(sceneTime * 2.6f);
            float greeting = Gesture(sceneTime - .18f, 1.56f);
            float nod = Gesture(now - progressReaction, .52f);
            float jump = Gesture(now - victoryReaction, .85f);
            float blink = Mathf.Repeat(sceneTime + .8f, 4.9f);
            float eyes = blink < .17f ? 1 - .91f * Mathf.Sin(blink * Mathf.PI / .17f) : 1;

            Position(mascot);
            mascot.Root.localPosition += Vector3.up * (.025f * breath + .40f * jump);
            mascot.Root.localScale = new Vector3(1 + .018f * breath, 1 - .013f * breath + .064f * jump, 1) * companionScale;
            mascot.Root.localRotation = Quaternion.Euler(0, -8 + 8 * Mathf.Sin(sceneTime * 1.2f) - 11 * nod, -4 * jump);
            headJoint.localRotation = Quaternion.Euler(4 * breath + 21 * nod - 9 * jump, -8 * nod, 5 * breath - 7 * jump);
            companionEyes[0].localScale = companionEyes[1].localScale = new Vector3(1, eyes, 1);
            companionArms[0].localRotation = Quaternion.Euler(0, 0, -5 * breath - 45 * jump);
            companionArms[1].localRotation = Quaternion.Euler(0, -15 * nod,
                5 * breath + 69 * greeting + 14 * greeting * Mathf.Sin(sceneTime * 18) + 49 * nod + 73 * jump);
        }

        private static float Gesture(float seconds, float duration) =>
            seconds >= 0 && seconds < duration ? Mathf.Sin(seconds * Mathf.PI / duration) : 0;
    }
}
