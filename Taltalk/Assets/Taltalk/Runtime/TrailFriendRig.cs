using System.IO;
using UnityEngine;

namespace Taltalk
{
    internal sealed partial class ToyStage
    {
        private FriendRig friendRig;
        private static FriendMotion sharedMotion;

        // Sampled local bone deltas from artwork/rig_friends.py, shared across stages.
        private sealed class FriendMotion
        {
            public const int Count = 14;
            public readonly int[] Start = new int[5];
            public readonly Quaternion[] Rotation;
            public readonly float[] Stretch;
            public readonly int Fps;

            private FriendMotion(BinaryReader reader)
            {
                Fps = reader.ReadInt32();
                for (int i = 0; i < 4; i++)
                {
                    int length = reader.ReadByte();
                    if (length < 2) throw new InvalidDataException();
                    Start[i+1] = Start[i] + length;
                }
                int samples = Start[4] * Count;
                if (Fps != 24 || reader.BaseStream.Length != 16 + samples * 20)
                    throw new InvalidDataException();
                Rotation = new Quaternion[samples];
                Stretch = new float[samples];
                for (int i = 0; i < samples; i++)
                {
                    Rotation[i] = new Quaternion(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                    Stretch[i] = reader.ReadSingle();
                }
            }

            public static FriendMotion Load()
            {
                var file = Resources.Load<TextAsset>("Taltalk/Rigs/Motion");
                if (!file) return null;
                using var reader = new BinaryReader(new MemoryStream(file.bytes));
                if (reader.BaseStream.Length < 16 || reader.ReadUInt32() != 0x31544341 || reader.ReadInt32() != Count)
                    return null;
                try { return new FriendMotion(reader); }
                catch (InvalidDataException) { return null; }
            }
        }

        private sealed class FriendRig
        {
            private enum Clip { Idle, Wave, Cheer, Run }
            private readonly Transform[] joints;
            private readonly FriendMotion motion;
            private Clip clip;
            private float frame;
            private float transition;
            private readonly Quaternion[] previous = new Quaternion[FriendMotion.Count];
            private readonly float[] previousY = new float[FriendMotion.Count];

            public FriendRig(Transform[] bones, FriendMotion source, bool quiz)
            {
                joints = bones;
                motion = source;
                clip = quiz ? Clip.Idle : Clip.Wave;
                Tick(0, false);
            }

            public void Cheer() => Begin(Clip.Cheer);

            private void Begin(Clip target)
            {
                for (int i = 0; i < joints.Length; i++)
                {
                    previous[i] = joints[i].localRotation;
                    previousY[i] = joints[i].localScale.y;
                }
                transition = .12f;
                clip = target;
                frame = 0;
            }

            public void Tick(float dt, bool leaving)
            {
                if (leaving && clip != Clip.Run)
                    Begin(Clip.Run);
                frame += dt * motion.Fps;
                int start = motion.Start[(int)clip], end = motion.Start[(int)clip + 1];
                if (frame >= end - start)
                {
                    frame -= end - start;
                    if (clip == Clip.Wave || clip == Clip.Cheer)
                    {
                        clip = Clip.Idle;
                        start = 0;
                        end = motion.Start[1];
                    }
                }
                int current = start + (int)frame;
                int next = current + 1 < end ? current + 1 : start;
                float t = frame - (int)frame;
                transition = Mathf.Max(0, transition - dt);
                float blend = Mathf.SmoothStep(0, 1, 1 - transition / .12f);
                for (int i = 0; i < joints.Length; i++)
                {
                    int a = current * joints.Length + i, b = next * joints.Length + i;
                    Quaternion rotation = Quaternion.Slerp(motion.Rotation[a], motion.Rotation[b], t);
                    float height = Mathf.Lerp(motion.Stretch[a], motion.Stretch[b], t);
                    joints[i].localRotation = transition > 0 ? Quaternion.Slerp(previous[i], rotation, blend) : rotation;
                    joints[i].localScale = new Vector3(1, transition > 0 ? Mathf.Lerp(previousY[i], height, blend) : height, 1);
                }
            }
        }

        private bool TryAttachRig(Toy toy, string model, bool quiz)
        {
            var asset = Resources.Load<TextAsset>("Taltalk/Rigs/" + model);
            if (!asset) return false;
            sharedMotion ??= FriendMotion.Load();
            if (sharedMotion == null) return false;
            using var reader = new BinaryReader(new MemoryStream(asset.bytes));
            if (reader.BaseStream.Length < 12 || reader.ReadUInt32() != 0x31474952) return false;
            int count = reader.ReadInt32(), n = reader.ReadInt32();
            if (count < 3 || count > 65535 || n != FriendMotion.Count ||
                reader.BaseStream.Length != 12 + n * 13 + count * 3) return false;

            var parents = new int[n];
            var pivots = new Vector3[n];
            var bind = new Matrix4x4[n];
            for (int i = 0; i < n; i++)
            {
                int parent = parents[i] = reader.ReadSByte();
                if (parent >= i || parent < (i == 0 ? -1 : 0)) return false;
                pivots[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                bind[i] = Matrix4x4.Translate(-pivots[i]);
            }
            var weights = new BoneWeight[count];
            for (int i = 0; i < count; i++)
            {
                int first = reader.ReadByte(), second = reader.ReadByte();
                if (first >= n || second >= n) return false;
                float w = reader.ReadByte() / 255f;
                weights[i] = new BoneWeight { boneIndex0 = first, boneIndex1 = second, weight0 = w, weight1 = 1-w };
            }
            var mesh = ReadModel(model, keepReadable: true);
            if (!mesh) return false;
            rigidMeshes.Add(mesh);
            if (mesh.vertexCount != count) return false;
            importedModels[model] = mesh;
            mesh.bindposes = bind;
            mesh.boneWeights = weights;
            var root = new GameObject("Blender " + model) { layer = Layer };
            root.transform.SetParent(toy.Root, false);
            var bones = new Transform[n];
            for (int i = 0; i < n; i++)
            {
                bones[i] = new GameObject("Joint " + i).transform;
                int p = parents[i];
                bones[i].SetParent(p < 0 ? root.transform : bones[p], false);
                bones[i].localPosition = p < 0 ? pivots[i] : pivots[i] - pivots[p];
            }
            var skin = root.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMaterial = VertexPaint;
            skin.bones = bones;
            skin.rootBone = root.transform;
            skin.quality = SkinQuality.Bone2;
            skin.sharedMesh = mesh;
            skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            skin.receiveShadows = false;
            Bounds bounds = mesh.bounds;
            bounds.Expand(.85f);
            skin.localBounds = bounds;
            mesh.UploadMeshData(true);
            friendRig = new FriendRig(bones, sharedMotion, quiz);
            return true;
        }
    }
}
