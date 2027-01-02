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
                // Head coat is split off the skin. Baked pile already sits on this mesh
                // and stays parented to the head joint with the eyes, nose and mouth.
                // Eyes stay smooth.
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

        // Visible tufts on the skinned body. The locked face is groomed separately
        // and stays on the head joint with the eyes, nose, mouth and cheeks.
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
            int step = GroomStep(source, CountTufts(positions, normals, colors, source), 3);
            AppendTufts(positions, normals, colors, weights, indices, source, step, face: false);
            if (positions.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.Clear(false);
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.boneWeights = weights.ToArray();
            mesh.bindposes = bind;
            mesh.SetTriangles(indices, 0, false);
            var bounds = mesh.bounds;
            bounds.Expand(.18f);
            mesh.bounds = bounds;
        }

        private void GroomRigid(Mesh mesh, bool face)
        {
            var positions = new List<Vector3>(mesh.vertices);
            var normals = new List<Vector3>(mesh.normals);
            var colors = new List<Color32>(mesh.colors32);
            var indices = new List<int>(mesh.triangles);
            var sourceWeights = mesh.boneWeights;
            var bind = mesh.bindposes;
            int source = positions.Count;
            if (source < 3) return;
            int step = GroomStep(source, CountTufts(positions, normals, colors, source), 3);
            bool skinned = sourceWeights != null && sourceWeights.Length == source;
            var weights = skinned ? new List<BoneWeight>(sourceWeights) : null;
            AppendTufts(positions, normals, colors, weights, indices, source, step, face);
            if (positions.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.Clear(false);
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            if (skinned)
            {
                mesh.bindposes = bind;
                mesh.boneWeights = weights.ToArray();
            }
            mesh.SetTriangles(indices, 0, false);
            var bounds = mesh.bounds;
            bounds.Expand(.16f);
            mesh.bounds = bounds;
        }

        // Stay inside 16-bit indices when the device cannot draw a 32-bit mesh.
        private static int GroomStep(int source, int tufts, int extra)
        {
            int step = 1;
            // Budget the tufts that will actually grow. Counting every vertex
            // skipped the outline and left a smooth quiz silhouette.
            while (step < 12 && source + ((tufts + step - 1) / step) * extra > 65535) step++;
            return step;
        }

        private static bool SilhouetteTuft(Vector3 position, Vector3 normal, Color32 paint)
        {
            // Mouth, nose and the chin shelf stay painted. Front tufts there printed a dark jagged line.
            if (position.y > .84f && position.y < .93f && position.z < -1.08f && Mathf.Abs(position.x) < .14f)
                return false;
            // Paw pads stay soles. Outline tufts there read as white spikes.
            if (position.y < .28f)
            {
                float luma = (paint.r * .30f + paint.g * .59f + paint.b * .11f) / 255f;
                if (luma > .72f && paint.r > paint.b + 8) return false;
            }
            float edge = 1f - Mathf.Abs(normal.z);
            return edge >= .16f || normal.y <= -.16f;
        }

        private static bool FrontTuft(Vector3 position, Vector3 normal, Color32 paint)
        {
            // Short fur on the camera-facing coat. The shell alone left a smooth front.
            if (position.y > .84f && position.y < .93f && position.z < -1.08f && Mathf.Abs(position.x) < .14f)
                return false;
            if (position.y < .28f)
            {
                float luma = (paint.r * .30f + paint.g * .59f + paint.b * .11f) / 255f;
                if (luma > .72f && paint.r > paint.b + 8) return false;
            }
            return normal.z < -.34f;
        }

        private static bool LeafPaint(Color32 paint)
            => paint.g > paint.r + 28 && paint.g > paint.b + 40 && paint.b < 90 && paint.r < 180;

        private static bool CoatIsGreen(List<Color32> colors, int source)
        {
            int green = 0;
            int step = Mathf.Max(1, source / 400);
            int samples = 0;
            for (int i = 0; i < source; i += step)
            {
                Color32 paint = colors[i];
                samples++;
                if (paint.g > paint.r + 8 && paint.g > paint.b) green++;
            }
            return green * 2 > samples;
        }

        // Plush kits store fabric as black RGB plus an alpha slot. The shader paints that slot.
        private static bool FabricSlot(Color32 paint)
            => paint.r < 8 && paint.g < 8 && paint.b < 8 && paint.a >= 16;

        private static bool CoatTuft(Color32 paint, bool skipLeaf)
        {
            if (FabricSlot(paint)) return true;
            int peak = Mathf.Max(paint.r, Mathf.Max(paint.g, paint.b));
            int low = Mathf.Min(paint.r, Mathf.Min(paint.g, paint.b));
            // Cream belly and muzzle stay below near-white. Only catchlights are skipped.
            if (peak < 52 || low > 246) return false;
            if (skipLeaf && LeafPaint(paint)) return false;
            // Cream horns stay the photographed cream. A coat tuft speckled them gray.
            if (paint.r > 220 && paint.g > 190 && paint.b > 140 && paint.r > paint.b + 40) return false;
            // Cheek blush is darker than a pink body coat, so pink friends keep their fur.
            bool blush = paint.r > paint.g + 28 && paint.r > paint.b + 32 && Mathf.Abs(paint.g - paint.b) < 36 && paint.g < 148;
            return !blush;
        }

        private static Color32 Shade(Color32 paint, float scale)
        {
            return new Color32(
                (byte)Mathf.Clamp(Mathf.RoundToInt(paint.r * scale), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(paint.g * scale), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(paint.b * scale), 0, 255),
                paint.a);
        }

        private static int CountTufts(List<Vector3> positions, List<Vector3> normals, List<Color32> colors, int source)
        {
            bool skipLeaf = !CoatIsGreen(colors, source);
            int tufts = 0;
            for (int i = 0; i < source; i++)
            {
                Color32 paint = colors[i];
                if (!CoatTuft(paint, skipLeaf) || paint.a < 240) continue;
                Vector3 n = normals[i].normalized;
                if (!SilhouetteTuft(positions[i], n, paint) && !FrontTuft(positions[i], n, paint)) continue;
                tufts++;
            }
            return tufts;
        }

        private void AppendTufts(List<Vector3> positions, List<Vector3> normals, List<Color32> colors,
            List<BoneWeight> weights, List<int> indices, int source, int step, bool face)
        {
            var random = new System.Random(source ^ (face ? 0x2C1 : 0x51F));
            float Next() => (float)random.NextDouble();
            // A worn leaf is a small green patch. A green coat, like the dragon, keeps its fur.
            bool skipLeaf = !CoatIsGreen(colors, source);
            bool plush = false;
            for (int i = 0; i < source && !plush; i += Mathf.Max(1, source / 80))
                plush = FabricSlot(colors[i]);
            if (plush) skipLeaf = false;
            for (int i = 0; i < source; i += step)
            {
                Color32 paint = colors[i];
                if (!CoatTuft(paint, skipLeaf)) continue;
                // Dark eye paint on a plush body stays smooth. Fabric slots are black RGB.
                if (plush && !FabricSlot(paint) && Mathf.Max(paint.r, Mathf.Max(paint.g, paint.b)) < 96) continue;
                Vector3 n = normals[i].normalized;
                // Dark eyes, nose, mouth and catchlights are already skipped by CoatTuft.
                // Cheeks and the centre of the coat still grow short fur, and the face
                // tufts stay on the head joint with the eyes, nose and mouth.
                Vector3 side = Vector3.Cross(n, Vector3.up);
                if (side.sqrMagnitude < .2f) side = Vector3.Cross(n, Vector3.right);
                side.Normalize();
                Vector3 comb = Vector3.Cross(side, n);
                if (comb.sqrMagnitude < .2f) comb = Vector3.down;
                comb.Normalize();
                if (comb.y > 0f) comb = -comb;
                // Front faces grow short fur. The outline keeps the soft fringe.
                bool silhouette = SilhouetteTuft(positions[i], n, paint);
                if (!silhouette && !FrontTuft(positions[i], n, paint)) continue;
                // Wing membranes stay smooth. Alpha 220 marks those sheets.
                if (paint.a < 240) continue;
                // Stay inside 16-bit meshes even if a later friend grows a denser outline.
                if (positions.Count + 3 > 65535) break;
                float luma = (paint.r * .30f + paint.g * .59f + paint.b * .11f) / 255f;
                // Cream belly, muzzle and paw pads grow a little longer so they read as fluff.
                float fluff = luma > .78f && paint.r > paint.b + 12 ? 1.04f : 1f;
                // Short coat tips. Long cards read as spikes once the quiz shrinks the friend.
                // Wide blunt cards keep a round outline. A narrow tip printed a sawtooth.
                float len = silhouette
                    ? ((face ? .0046f : .0054f) + .0012f * Next()) * fluff
                    : ((face ? .0048f : .0056f) + .0012f * Next()) * fluff;
                float wide = silhouette ? (face ? .050f : .058f) : (face ? .034f : .038f);
                Vector3 root = positions[i] - n * .0008f;
                // Root and tip stay close to the coat colour so the fringe does not hatch.
                Color32 rootPaint = Shade(paint, .97f);
                Color32 tipPaint = Shade(paint, 1.03f);
                float lift = len * (.78f + .14f * Next());
                Vector3 tip = root + n * lift + comb * (len * .16f)
                    + side * ((Next() - .5f) * .010f);
                int first = positions.Count;
                positions.Add(root - side * wide);
                positions.Add(root + side * wide);
                positions.Add(tip);
                normals.Add(n); normals.Add(n); normals.Add((n + comb * .12f).normalized);
                colors.Add(rootPaint); colors.Add(rootPaint); colors.Add(tipPaint);
                if (weights != null)
                {
                    weights.Add(weights[i]); weights.Add(weights[i]); weights.Add(weights[i]);
                }
                indices.Add(first); indices.Add(first + 1); indices.Add(first + 2);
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
            // Baked pile already covers the skinned coat. A second groom speckled the front.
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
