using System.Collections.Generic;
using UnityEngine;

namespace Taltalk
{
    internal sealed partial class ToyStage
    {
        private Mesh roundedBox, contactQuad;
        private readonly Dictionary<Color32, Material> bubbleMaterials = new Dictionary<Color32, Material>();

        private Mesh ToyBox()
        {
            if (roundedBox != null) return roundedBox;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            float[] marks = { -.5f, -.472f, -.426f, -.37f, .37f, .426f, .472f, .5f };
            int sides = marks.Length;
            foreach (Vector3 face in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
            {
                Vector3 right = Vector3.Cross(Mathf.Abs(face.y) > .9f ? Vector3.forward : Vector3.up, face);
                Vector3 up = Vector3.Cross(face, right);
                int start = vertices.Count;
                foreach (float y in marks)
                {
                    foreach (float x in marks)
                    {
                        Vector3 point = face * .5f + right * x + up * y;
                        var core = new Vector3(Mathf.Clamp(point.x, -.39f, .39f),
                            Mathf.Clamp(point.y, -.39f, .39f), Mathf.Clamp(point.z, -.39f, .39f));
                        Vector3 outward = (point - core).normalized;
                        vertices.Add(core + outward * .11f);
                        normals.Add(outward);
                    }
                }
                for (int row = 0; row < sides - 1; row++)
                {
                    for (int col = 0; col < sides - 1; col++)
                    {
                        int first = start + row * sides + col;
                        triangles.Add(first);
                        triangles.Add(first + 1);
                        triangles.Add(first + sides);
                        triangles.Add(first + 1);
                        triangles.Add(first + sides + 1);
                        triangles.Add(first + sides);
                    }
                }
            }
            roundedBox = new Mesh { name = "Rounded wood blocks" };
            roundedBox.SetVertices(vertices);
            roundedBox.SetNormals(normals);
            roundedBox.SetTriangles(triangles, 0);
            roundedBox.RecalculateBounds();
            roundedBox.UploadMeshData(false);
            return roundedBox;
        }

        private Mesh ShadowQuad()
        {
            if (contactQuad != null) return contactQuad;
            contactQuad = new Mesh
            {
                name = "Toy contact shadow",
                vertices = new[] { new Vector3(-.5f,-.5f,0), new Vector3(-.5f,.5f,0), new Vector3(.5f,.5f,0), new Vector3(.5f,-.5f,0) },
                uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            contactQuad.UploadMeshData(true);
            return contactQuad;
        }

        private void BindBubbleSky(Material glass)
        {
            glass.SetTexture("_Environment", Resources.Load<Texture2D>("Taltalk/NatureSky" + probeRegion));
        }

        private Material BubbleGlass(Color32 color)
        {
            if (bubbleMaterials.TryGetValue(color, out Material material)) return material;
            var glass = Resources.Load<Shader>("Taltalk/ToyBubble");
            if (glass == null || !glass.isSupported) return Paint(color);
            material = new Material(glass) { color = color };
            BindBubbleSky(material);
            bubbleMaterials.Add(color, material);
            return material;
        }

        private void ReleaseSurfaces()
        {
            if (roundedBox != null) Destroy(roundedBox);
            if (contactQuad != null) Destroy(contactQuad);
            foreach (Material glass in bubbleMaterials.Values) Destroy(glass);
        }
    }
}
