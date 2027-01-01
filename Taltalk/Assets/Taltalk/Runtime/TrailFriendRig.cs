using System.Collections.Generic;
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
            internal const int Head = 1, LeftEye = 6, RightEye = 7;
            private enum Clip { Idle, Wave, Cheer, Run }
            private readonly Transform[] joints;
            private readonly FriendMotion motion;
            private Clip clip;
            private float frame;
            private float transition;
            private readonly Vector3 rest;
            private float age, puzzled = -1, excited = -1;
            private readonly Quaternion[] previous = new Quaternion[FriendMotion.Count];
            private readonly float[] previousY = new float[FriendMotion.Count];

            public FriendRig(Transform[] bones, FriendMotion source, bool quiz)
            {
                joints = bones;
                rest = joints[0].localPosition;
                motion = source;
                clip = quiz ? Clip.Idle : Clip.Wave;
                Tick(0, false);
            }

            public void Cheer()
            {
                puzzled = -1;
                excited = 0;
                Begin(Clip.Cheer);
            }

            public void Encourage()
            {
                if (puzzled < 0 || puzzled > .85f) puzzled = 0;
            }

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
                age += dt;
                if (puzzled >= 0) puzzled += dt;
                if (excited >= 0) excited += dt;
                float question = Gesture(puzzled, .89f);
                float hop = Gesture(excited - .14f, .52f);
                float settle = Gesture(excited - .61f, .22f);
                float glance = clip == Clip.Idle ? Gesture(Mathf.Repeat(age + 2, 7.7f), 1.64f) : 0;
                joints[0].localPosition = rest + Vector3.up * (.31f * hop);
                if (leaving && clip != Clip.Run)
                    Begin(Clip.Run);
                frame += dt * motion.Fps;
                int start = motion.Start[(int)clip], end = motion.Start[(int)clip + 1];
                if (frame >= end - start)
                {
                    frame %= end - start;
                    if (clip == Clip.Wave || clip == Clip.Cheer)
                    {
                        Begin(Clip.Idle);
                        start = 0;
                        end = motion.Start[1];
                    }
                }
                int current = start + (int)frame;
                bool loop = clip == Clip.Idle || clip == Clip.Run;
                int next = current + 1 < end ? current + 1 : loop ? start : current;
                float t = frame - (int)frame;
                transition = Mathf.Max(0, transition - dt);
                float blend = Mathf.SmoothStep(0, 1, 1 - transition / .12f);
                for (int i = 0; i < joints.Length; i++)
                {
                    int a = current * joints.Length + i, b = next * joints.Length + i;
                    Quaternion rotation = Quaternion.Slerp(motion.Rotation[a], motion.Rotation[b], t);
                    float height = Mathf.Lerp(motion.Stretch[a], motion.Stretch[b], t);
                    // Keep the face round during a deep breath or landing. Only the
                    // blink pivots can squash the eyes, never slide them across the face.
                    if (i == 0) height = Mathf.Lerp(1, height, .48f) - .047f * settle;
                    if (i == Head)
                        rotation = Quaternion.Slerp(Quaternion.identity, rotation, .72f) *
                            Quaternion.Euler(4 * question - 5 * hop, -9 * glance, 12 * question);
                    // Secondary motion trails the head, without changing facial pivots.
                    if (i == 10 || i == 11)
                    {
                        float delay = i == 10 ? .08f : .16f;
                        float perk = Gesture(puzzled - delay, .64f) - Gesture(excited - delay, .53f);
                        rotation *= Quaternion.Euler(5 * perk, 0, (i == 10 ? 9 : -9) * perk);
                    }
                    if (i == 12) rotation *= Quaternion.Euler(0, 11 * Mathf.Sin(age * 4.2f) * (glance + hop), 0);
                    if (i == LeftEye || i == RightEye) rotation = Quaternion.identity;
                    joints[i].localRotation = transition > 0 ? Quaternion.Slerp(previous[i], rotation, blend) : rotation;
                    joints[i].localScale = new Vector3(1, transition > 0 ? Mathf.Lerp(previousY[i], height, blend) : height, 1);
                }
            }
        }

        // TRN1 contains disjoint solid pieces. Render the skull, muzzle, nose,
        // mouth, cheeks and markings as ONE rigid object under the head joint.
        // Each eye (including its highlights) is a child of that same joint.
        // Leave only articulated geometry, including the elephant trunk, on the skin.
        private void MountFace(Mesh mesh, BoneWeight[] weights, Vector3[] pivots, Transform[] joints)
        {
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var colors = mesh.colors32;
            var indices = mesh.triangles;
            var parts = new[] { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
            var remap = new int[vertices.Length];
            var owners = new byte[vertices.Length];
            var sizes = new int[parts.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                var w = weights[i];
                // Blended trunk vertices can have head as their strongest influence.
                byte part = 0;
                if (w.weight0 == 1)
                {
                    if (w.boneIndex0 == FriendRig.Head) part = 1;
                    if (w.boneIndex0 == FriendRig.LeftEye) part = 2;
                    if (w.boneIndex0 == FriendRig.RightEye) part = 3;
                }
                owners[i] = part;
                remap[i] = sizes[part]++;
            }
            for (int i = 0; i < indices.Length; i += 3)
            {
                int a = indices[i], b = indices[i+1], c = indices[i+2];
                int part = owners[a];
                if (part != owners[b] || part != owners[c]) return; // Future continuous mesh: keep the authored skin.
                parts[part].Add(remap[a]);
                parts[part].Add(remap[b]);
                parts[part].Add(remap[c]);
            }
            var bounds = mesh.bounds;
            var bind = mesh.bindposes;
            var bodyWeights = new BoneWeight[sizes[0]];
            for (int part = 0; part < parts.Length; part++)
            {
                int joint = part == 0 ? 0 : part == 1 ? FriendRig.Head : part == 2 ? FriendRig.LeftEye : FriendRig.RightEye;
                var points = new Vector3[sizes[part]];
                var directions = new Vector3[points.Length];
                var paint = new Color32[points.Length];
                for (int i = 0; i < vertices.Length; i++)
                {
                    if (owners[i] != part) continue;
                    int k = remap[i];
                    points[k] = part == 0 ? vertices[i] : vertices[i] - pivots[joint];
                    if (part == 0) bodyWeights[k] = weights[i];
                    directions[k] = normals[i];
                    paint[k] = colors[i];
                }
                // Don't keep skinning a second, invisible copy of the head on mobile.
                if (part == 0)
                {
                    mesh.Clear(false);
                    mesh.vertices = points;
                    mesh.normals = directions;
                    mesh.colors32 = paint;
                    mesh.SetTriangles(parts[0], 0, false);
                    mesh.bindposes = bind;
                    mesh.boneWeights = bodyWeights;
                    mesh.bounds = bounds; // quiz scale uses the entire animal, including its face
                    continue;
                }
                string name = part == 1 ? "Locked face" : "Blink eye";
                var solid = new Mesh { name = name, vertices = points, normals = directions, colors32 = paint };
                solid.SetTriangles(parts[part], 0);
                solid.UploadMeshData(true);
                rigidMeshes.Add(solid);
                var node = new GameObject(name) { layer = Layer };
                node.transform.SetParent(joints[joint], false);
                // Seat the protruding eye caps slightly deeper in the skull.
                if (part != 1) node.transform.localPosition = Vector3.forward * .014f;
                node.AddComponent<MeshFilter>().sharedMesh = solid;
                var renderer = node.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = CoatPaint;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        // Short tufts on the skinned body so the silhouette is fur, not a plastic outline.
        // Face and eye meshes stay separate and keep moving with the head joint.
        private void GroomSkin(Mesh mesh)
        {
            var positions = new List<Vector3>(mesh.vertices);
            var normals = new List<Vector3>(mesh.normals);
            var colors = new List<Color32>(mesh.colors32);
            var weights = new List<BoneWeight>(mesh.boneWeights);
            var indices = new List<int>(mesh.triangles);
            var bind = mesh.bindposes;
            int source = positions.Count;
            if (source < 3 || weights.Count != source || bind == null || bind.Length == 0) return;
            var random = new System.Random(source ^ 0x51F);
            float Next() => (float)random.NextDouble();
            int step = highDetail ? 2 : 3;
            for (int i = 0; i < source; i += step)
            {
                Color32 paint = colors[i];
                int peak = Mathf.Max(paint.r, Mathf.Max(paint.g, paint.b));
                if (peak < 46) continue;
                Vector3 n = normals[i].normalized;
                Vector3 side = Vector3.Cross(n, Vector3.up);
                if (side.sqrMagnitude < .2f) side = Vector3.Cross(n, Vector3.right);
                side.Normalize();
                float len = .012f + .016f * Next();
                Vector3 root = positions[i] - n * .002f;
                Vector3 tip = positions[i] + n * len + side * ((Next() - .5f) * .01f);
                int first = positions.Count;
                positions.Add(root - side * .0035f);
                positions.Add(root + side * .0035f);
                positions.Add(tip);
                normals.Add(n); normals.Add(n); normals.Add(n);
                colors.Add(paint); colors.Add(paint); colors.Add(paint);
                weights.Add(weights[i]); weights.Add(weights[i]); weights.Add(weights[i]);
                indices.Add(first); indices.Add(first + 1); indices.Add(first + 2);
            }
            if (positions.Count > 65535 && !SystemInfo.supports32bitsIndexBuffer) return;
            if (positions.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.Clear(false);
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.boneWeights = weights.ToArray();
            mesh.bindposes = bind;
            mesh.SetTriangles(indices, 0, false);
            var bounds = mesh.bounds;
            bounds.Expand(.06f);
            mesh.bounds = bounds;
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
                if ((i == FriendRig.LeftEye || i == FriendRig.RightEye) && parent != FriendRig.Head) return false;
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
            importedModels[model] = mesh; // Trail and quiz placement read the full authored bounds.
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
            MountFace(mesh, weights, pivots, bones);
            GroomSkin(mesh);
            var skin = root.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMaterial = CoatPaint;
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
