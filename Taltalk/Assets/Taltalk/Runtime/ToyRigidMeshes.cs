using System.Collections.Generic;
using UnityEngine;

namespace Taltalk
{
    internal sealed partial class ToyStage
    {
        private sealed class MeshData
        {
            internal readonly Vector3[] Positions;
            internal readonly Vector3[] Normals;
            internal readonly int[] Indices;

            internal MeshData(Mesh mesh)
            {
                Positions = mesh.vertices;
                Normals = mesh.normals;
                Indices = mesh.GetTriangles(0);
            }
        }

        private readonly Dictionary<Mesh, MeshData> sourceMeshes = new Dictionary<Mesh, MeshData>();
        private readonly List<Mesh> rigidMeshes = new List<Mesh>();
        private Material vertexPaint;
        private int probeRegion;
        private Material timber, lantern;

        // Multi-material tails keep their light tips when the rest of the body is batched.
        private readonly Dictionary<Color32, Material> coatTints = new Dictionary<Color32, Material>();
        private Material CoatTint(Color32 tint)
        {
            if (coatTints.TryGetValue(tint, out var paint)) return paint;
            paint = new Material(CoatPaint) { color = tint };
            paint.SetFloat("_VertexPaint", 0);
            coatTints.Add(tint, paint);
            return paint;
        }

        private void NatureLight(Material paint)
        {
            paint.SetTexture("_Environment", Resources.Load<Texture2D>("Taltalk/NatureSky" + probeRegion));
            paint.SetTexture("_Detail", Resources.Load<Texture2D>("Taltalk/NatureDetail"));
            paint.SetFloat("_High", highDetail ? 1 : 0);
        }

        private void UseProbe(int region)
        {
            if (probeRegion == region) return;
            probeRegion = region;
            if (vertexPaint) NatureLight(vertexPaint);
            if (coatPaint) NatureLight(coatPaint);
            foreach (var tint in coatTints.Values) NatureLight(tint);
            if (timber) NatureLight(timber);
            if (lantern) NatureLight(lantern);
            foreach (var glass in bubbleMaterials.Values) BindBubbleSky(glass);
        }

        private Material Weathered(bool lamp)
        {
            if (lamp && lantern) return lantern;
            if (!lamp && timber) return timber;
            var paint = new Material(VertexPaint);
            paint.EnableKeyword("OUTDOOR");
            paint.SetFloat("_Lamp", lamp ? 1 : 0);
            if (lamp) lantern = paint;
            else timber = paint;
            return paint;
        }

        private Material VertexPaint
        {
            get
            {
                if (vertexPaint == null)
                {
                    vertexPaint = new Material(shader);
                    vertexPaint.SetFloat("_VertexPaint", 1);
                    NatureLight(vertexPaint);
                    vertexPaint.enableInstancing = SystemInfo.supportsInstancing;
                }
                return vertexPaint;
            }
        }

        // Bake static pieces together inside each moving joint. Eyes, arms and wheels keep their own pivots.
        private void BakeRigidPieces(Transform root, Transform skull = null, Transform torso = null)
        {
            var parts = new List<MeshRenderer>(24);
            foreach (Transform joint in root.GetComponentsInChildren<Transform>(true))
            {
                parts.Clear();
                foreach (Transform child in joint)
                {
                    if (child.childCount != 0 || !child.TryGetComponent(out MeshFilter filter) ||
                        !child.TryGetComponent(out MeshRenderer renderer)) continue;
                    // Keep hats, leaves and the satchel off the fur batch.
                    if (child.name.Contains("Explorer") || child.name.Contains("leaf") || child.name.Contains("Leaf")
                        || child.name.Contains("Satchel") || child.name.Contains("Bag"))
                        continue;
                    var mesh = filter.sharedMesh;
                    var paint = renderer.sharedMaterial;
                    if (renderer.enabled && mesh != null && mesh.isReadable && mesh.subMeshCount == 1 &&
                        paint != null && paint.shader == shader)
                        parts.Add(renderer);
                }
                if (parts.Count >= 2) BakeJoint(joint, parts, skull, torso);
            }
        }

        private void BakeJoint(Transform joint, List<MeshRenderer> parts, Transform skull, Transform torso)
        {
            var positions = new List<Vector3>();
            var normals = new List<Vector3>();
            var colors = new List<Color32>();
            var indices = new List<int>();
            var toJoint = joint.worldToLocalMatrix;
            foreach (var part in parts)
            {
                var mesh = part.GetComponent<MeshFilter>().sharedMesh;
                if (!sourceMeshes.TryGetValue(mesh, out var source))
                    sourceMeshes.Add(mesh, source = new MeshData(mesh));
                var transform = toJoint * part.localToWorldMatrix;
                var normalTransform = transform.inverse.transpose;
                int offset = positions.Count;
                var color = part.sharedMaterial.color;
                if (QualitySettings.activeColorSpace == ColorSpace.Linear) color = color.linear;
                for (int i = 0; i < source.Positions.Length; i++)
                {
                    positions.Add(transform.MultiplyPoint3x4(source.Positions[i]));
                    normals.Add(normalTransform.MultiplyVector(source.Normals[i]).normalized);
                    colors.Add(color);
                }
                bool mirrored = transform.determinant < 0;
                for (int i = 0; i < source.Indices.Length; i += 3)
                {
                    indices.Add(source.Indices[i] + offset);
                    indices.Add(source.Indices[i + (mirrored ? 2 : 1)] + offset);
                    indices.Add(source.Indices[i + (mirrored ? 1 : 2)] + offset);
                }
                float coatMax = Mathf.Max(color.r, Mathf.Max(color.g, color.b));
                float coatMin = Mathf.Min(color.r, Mathf.Min(color.g, color.b));
                bool accessory = part.name.Contains("Explorer") || part.name.Contains("Leaf") || part.name.Contains("leaf")
                    || part.name.Contains("Satchel") || part.name.Contains("Bag")
                    || joint.name.Contains("Mouth") || joint.name.Contains("Blink") || joint.name.Contains("Gaze")
                    || joint.name.Contains("Bag");
                bool blush = color.r > color.g + .10f && color.r > color.b + .12f && Mathf.Abs(color.g - color.b) < .14f;
                bool leafPaint = color.g > color.r + .10f && color.g > color.b + .16f && color.b < .36f;
                // Head, cheeks, cream belly and body keep fur. Eyes, mouth, catchlights, pads and leaves stay smooth.
                if (!accessory && !blush && !leafPaint && coatMax > .22f && coatMin < .965f
                    && (skull != null || part.transform == skull || part.transform == torso))
                    GroomGuide(offset, source.Indices, part.transform == skull, color);
            }

            // Sample by surface area so extra topology at the poles doesn't form a dark ring.
            // Keep the tufts in the same draw call and joint as the underlying skin.
            void GroomGuide(int start, int[] triangles, bool head, Color tint)
            {
                var random = new System.Random(head ? 918 : 122);
                float Next() => (float)random.NextDouble();
                float density = highDetail ? 3400 : 2200;
                for (int j = 0; j < triangles.Length; j += 3)
                {
                    int a = start + triangles[j], b = start + triangles[j+1], c = start + triangles[j+2];
                    Vector3 ab = positions[b] - positions[a], ac = positions[c] - positions[a];
                    int count = Mathf.FloorToInt(Vector3.Cross(ab, ac).magnitude * .5f * density + Next());
                    for (int k = 0; k < count; k++)
                    {
                        float u = Next(), v = Next();
                        if (u + v > 1) { u = 1-u; v = 1-v; }
                        Vector3 point = positions[a] + ab*u + ac*v;
                        Vector3 n = (normals[a]*(1-u-v) + normals[b]*u + normals[c]*v).normalized;
                        Vector3 comb = new Vector3(point.x + Next()*.6f-.3f, -1, Next()*.6f-.3f);
                        Vector3 side = Vector3.Cross(comb, n).normalized;
                        if (side.sqrMagnitude < .5f) continue;
                        Vector3 along = Vector3.Cross(side, n).normalized;
                        if (along.sqrMagnitude < .5f) along = Vector3.down;
                        if (along.y > 0f) along = -along;
                        float len = (head ? .016f : .030f) + .008f * Next();
                        // Cheeks and the front of the torso keep a short lifted pile.
                        // Eyes, nose and mouth stay on their own joints and are not groomed.
                        bool front = n.z < -.18f;
                        if (front) len *= head ? .92f : 1f;
                        float wide = head ? .0058f : .0080f;
                        float lift = front ? (head ? .015f : .024f) + .006f * Next() : len;
                        Vector3 tip = point + n * lift + along * (len * (front ? .52f : .26f))
                            + side * ((Next() - .5f) * .010f);
                        Vector3 foot = point - n*.002f;
                        int first = positions.Count;
                        positions.Add(foot - side * wide);
                        positions.Add(foot + side * wide);
                        positions.Add(tip);
                        for (int m = 0; m < 3; m++)
                        {
                            indices.Add(first+m);
                            normals.Add(m == 2 ? (n + along * .30f).normalized : n);
                            colors.Add(tint * (m == 2 ? 1.10f : .78f));
                        }
                        // A crossing stroke keeps the cheek and torso centre from staying bare.
                        Vector3 tip2 = point + n * (lift * .70f) - along * (len * .42f)
                            + side * ((Next() - .5f) * .010f);
                        int second = positions.Count;
                        positions.Add(foot - side * (wide * .76f) + n * .003f);
                        positions.Add(foot + side * (wide * .76f) + n * .003f);
                        positions.Add(tip2);
                        for (int m = 0; m < 3; m++)
                        {
                            indices.Add(second+m);
                            normals.Add(n);
                            colors.Add(tint * (m == 2 ? 1.04f : .80f));
                        }
                    }
                }
            }

            // Preserve the original renderers if the device cannot index this many vertices.
            bool wide = positions.Count > 65535;
            if (wide && !SystemInfo.supports32bitsIndexBuffer) return;
            var combined = new Mesh { name = "Batched toy surfaces" };
            if (wide) combined.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            combined.SetVertices(positions);
            combined.SetNormals(normals);
            combined.SetColors(colors);
            combined.SetTriangles(indices, 0);
            combined.UploadMeshData(true);
            rigidMeshes.Add(combined);
            var piece = Model(new Toy { Root = joint }, "Batched toy surfaces", combined, Color.white);
            piece.GetComponent<MeshRenderer>().sharedMaterial = VertexPaint;
            foreach (var part in parts) part.enabled = false;
        }

        private void ReleaseRigidMeshes()
        {
            foreach (var mesh in rigidMeshes) Destroy(mesh);
            foreach (var tint in coatTints.Values) Destroy(tint);
            coatTints.Clear();
            if (vertexPaint != null) Destroy(vertexPaint);
            if (timber != null) Destroy(timber);
            if (lantern != null) Destroy(lantern);
        }
    }
}
