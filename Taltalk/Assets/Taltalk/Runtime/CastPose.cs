using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Taltalk
{
    internal sealed partial class ToyStage
    {
        // Blender-authored, local joint deltas. A clip is shared by every costume on the page.
        private sealed class CastPose
        {
            public readonly Vector3[] Pivot;
            public readonly int[] Parent;
            public readonly Matrix4x4[] Bind;
            private readonly Quaternion[] rotation;
            private readonly float[] stretch;
            private readonly int frames;

            public static CastPose Load(string name, int joints, int count)
            {
                var file = Resources.Load<TextAsset>("Taltalk/Rigs/" + name);
                if (!file) return null;
                using var reader = new BinaryReader(new MemoryStream(file.bytes));
                if (reader.BaseStream.Length != 12 + joints * (13 + 20 * count) ||
                    reader.ReadUInt32() != 0x31534F50 || reader.ReadInt32() != joints ||
                    reader.ReadInt32() != count) return null;
                return new CastPose(reader, joints, count);
            }

            private CastPose(BinaryReader r, int n, int count)
            {
                frames = count;
                Pivot = new Vector3[n];
                Parent = new int[n];
                Bind = new Matrix4x4[n];
                for (int i = 0; i < n; i++)
                {
                    Parent[i] = r.ReadSByte();
                    Pivot[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    Bind[i] = Matrix4x4.Translate(-Pivot[i]);
                }
                rotation = new Quaternion[n * frames];
                stretch = new float[n * frames];
                for (int i = 0; i < rotation.Length; i++)
                {
                    rotation[i] = new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    stretch[i] = r.ReadSingle();
                }
            }

            // Small-angle Z rotations of root, branch and crown in radians.
            public Vector4 Wind(float cycle, float intensity)
            {
                float at = Mathf.Repeat(cycle,1) * frames;
                int first = (int)at % frames, next = (first+1) % frames;
                var result = Vector4.zero;
                for (int i = 0; i < 3; i++)
                    result[i] = 2 * intensity * Mathf.Lerp(rotation[first*3+i].z, rotation[next*3+i].z, at-(int)at);
                return result;
            }

            public void Apply(Transform[] joints, float cycle, float weight = 1, bool additive = false)
            {
                float at = Mathf.Repeat(cycle, 1) * frames;
                int first = (int)at % frames, next = (first+1) % frames;
                float mix = at - (int)at;
                for (int i = 0; i < joints.Length; i++)
                {
                    var joint = joints[i];
                    if (!joint) continue;
                    int a = first * joints.Length + i, b = next * joints.Length + i;
                    var q = Quaternion.Slerp(rotation[a], rotation[b], mix);
                    if (additive)
                    {
                        joint.localRotation *= Quaternion.Slerp(Quaternion.identity, q, weight);
                        continue;
                    }
                    joint.localRotation = q;
                    if (stretch[a] != 1 || stretch[b] != 1 || joint.localScale.y != 1)
                        joint.localScale = new Vector3(1, Mathf.Lerp(stretch[a], stretch[b], mix), 1);
                }
            }
        }

        private sealed class PlushActor
        {
            public readonly Transform[] Bones;
            public float Cycle;
            public PlushActor(Transform parent, CastPose clip, float phase)
            {
                Cycle = phase;
                Bones = new Transform[clip.Pivot.Length];
                for (int i = 0; i < Bones.Length; i++)
                {
                    int p = clip.Parent[i];
                    Bones[i] = Joint("Plush joint " + i, p < 0 ? parent : Bones[p],
                        p < 0 ? clip.Pivot[i] : clip.Pivot[i] - clip.Pivot[p]);
                }
            }
        }

        private static CastPose plushClip, walkClip, windClip;
        private Material coatPaint, plantPaint;
        private Material CoatPaint
        {
            get
            {
                if (!coatPaint)
                {
                    coatPaint = new Material(VertexPaint);
                    coatPaint.EnableKeyword("SOFT_COAT");
                    // Draw after the trail so clipped wings blend with the vista already in the stage.
                    coatPaint.renderQueue = 3000;
                    NatureLight(coatPaint);
                }
                return coatPaint;
            }
        }
        private readonly List<PlushActor> plushActors = new();
        private readonly Dictionary<string,int> plushParents = new();
        private Transform[] walkingJoints;

        private void AnimatePlush(float dt)
        {
            for (int i = plushActors.Count-1; i >= 0; i--)
            {
                var actor = plushActors[i];
                if (!actor.Bones[0]) { plushActors.RemoveAt(i); continue; }
                actor.Cycle = Mathf.Repeat(actor.Cycle + Mathf.Min(dt,.05f) / 5, 1);
                plushClip.Apply(actor.Bones, actor.Cycle);
            }
        }

        // Only the four parts spanning several joints need skinning. All other accessories
        // are rigid children and share a single cached mesh per style across the shelf.
        private int FitPlush(string part, Mesh mesh)
        {
            var fit = Resources.Load<TextAsset>("Taltalk/Rigs/Fit" + part);
            if (!fit) return 0;
            using var r = new BinaryReader(new MemoryStream(fit.bytes));
            if (r.BaseStream.Length < 9 || r.ReadUInt32() != 0x31544946 || r.ReadInt32() != mesh.vertexCount)
                return 0;
            if (r.BaseStream.Length == 9)
            {
                int index = r.ReadByte();
                return index < plushClip.Parent.Length ? index : 0;
            }
            if (r.BaseStream.Length != 8 + mesh.vertexCount) return 0;
            var weights = new BoneWeight[mesh.vertexCount];
            for (int i = 0; i < weights.Length; i++)
            {
                int index = r.ReadByte();
                if (index >= plushClip.Parent.Length) return 0;
                weights[i] = new BoneWeight { boneIndex0 = index, weight0 = 1 };
            }
            mesh.bindposes = plushClip.Bind;
            mesh.boneWeights = weights;
            return -1;
        }

        private Renderer PlushPart(Toy toy, PlushActor actor, string part, Mesh mesh, int index)
        {
            if (index >= 0)
            {
                var piece = Model(toy, part, mesh, Color.white);
                if (actor != null)
                {
                    piece.SetParent(actor.Bones[index], false);
                    piece.localPosition = -plushClip.Pivot[index];
                }
                return piece.GetComponent<MeshRenderer>();
            }
            var obj = new GameObject(part) { layer = Layer };
            obj.transform.SetParent(toy.Root, false);
            var skin = obj.AddComponent<SkinnedMeshRenderer>();
            skin.rootBone = toy.Root;
            skin.bones = actor.Bones;
            skin.quality = SkinQuality.Bone1;
            skin.sharedMesh = mesh;
            skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            skin.receiveShadows = false;
            var bounds = mesh.bounds;
            bounds.Expand(.65f);
            skin.localBounds = bounds;
            return skin;
        }
    }
}
