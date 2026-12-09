using System.Collections.Generic;
using Taltalk.Core;
using UnityEngine;

namespace Taltalk
{
    internal sealed partial class ToyStage
    {
        private readonly Dictionary<FruitKind, Mesh> fruitMeshes = new Dictionary<FruitKind, Mesh>();
        private Material contactShadow;

        private Transform Model(Toy toy, string title, Mesh mesh, Color32 color)
        {
            var part = new GameObject(title, typeof(MeshFilter), typeof(MeshRenderer));
            part.layer = Layer;
            part.transform.SetParent(toy.Root, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            part.GetComponent<Renderer>().sharedMaterial = Paint(color);
            return part.transform;
        }

        private Material Paint(Color32 color)
        {
            if (!materials.TryGetValue(color, out Material material))
            {
                material = new Material(shader) { color = color };
                materials.Add(color, material);
            }
            return material;
        }

        private static Vector3 FruitSurface(FruitKind fruit, float latitude, float rotation)
        {
            float vertical = Mathf.Cos(latitude);
            float radial = Mathf.Sin(latitude);
            float pocket = Mathf.Pow(Mathf.Abs(vertical), 12f);
            float profile, y;
            switch (fruit)
            {
                case FruitKind.Pear:
                    profile = .47f * (1 - .35f * vertical - .12f * vertical * vertical);
                    y = .59f * vertical;
                    break;
                case FruitKind.Strawberry:
                    profile = .47f * (1 + .45f * vertical);
                    y = .52f * vertical - .055f * Mathf.Max(0, vertical) * pocket;
                    break;
                default:
                    profile = .52f * (1 + .075f * vertical);
                    profile *= 1 + .051f * Mathf.Pow(Mathf.Abs(vertical), 1.45f) * Mathf.Cos(5 * rotation);
                    y = .50f * vertical - (vertical >= 0 ? .100f : -.037f) * pocket;
                    break;
            }
            float radius = profile * radial;
            return new Vector3(radius * Mathf.Cos(rotation), y, radius * Mathf.Sin(rotation));
        }

        private Mesh FruitMesh(FruitKind fruit)
        {
            if (fruitMeshes.TryGetValue(fruit, out Mesh shared)) return shared;
            const int rings = 24, sides = 40;
            var vertices = new List<Vector3> { FruitSurface(fruit, 0, 0) };
            var indices = new List<int>();
            for (int ring = 1; ring < rings; ring++)
            {
                float latitude = Mathf.PI * ring / rings;
                for (int i = 0; i < sides; i++)
                    vertices.Add(FruitSurface(fruit, latitude, Mathf.PI * 2 * i / sides));
            }
            int bottom = vertices.Count;
            vertices.Add(FruitSurface(fruit, Mathf.PI, 0));
            for (int i = 0; i < sides; i++)
            {
                int after = (i + 1) % sides;
                Triangle(0, after + 1, i + 1);
                for (int ring = 0; ring < rings - 2; ring++)
                {
                    int a = 1 + ring * sides + i, b = 1 + ring * sides + after;
                    Triangle(a, b, a + sides);
                    Triangle(b, b + sides, a + sides);
                }
                Triangle(bottom, bottom - sides + i, bottom - sides + after);
            }

            var mesh = new Mesh { name = fruit + " smoothed surface" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            fruitMeshes.Add(fruit, mesh);
            return mesh;

            void Triangle(int a, int b, int c) { indices.Add(a); indices.Add(b); indices.Add(c); }
        }

        private void GroundShadow(Toy toy, float y)
        {
            if (contactShadow == null)
            {
                var effect = Resources.Load<Shader>("Taltalk/ToyContact");
                if (effect == null || !effect.isSupported) return;
                contactShadow = new Material(effect);
            }
            var shadow = Model(toy, "Contact shadow", ShadowQuad(), Color.white);
            shadow.localPosition = new Vector3(0, y, .54f);
            shadow.localScale = new Vector3(1.48f, .28f, 1);
            shadow.GetComponent<Renderer>().sharedMaterial = contactShadow;
        }
    }
}
