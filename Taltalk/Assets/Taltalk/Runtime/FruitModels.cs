using System.Collections.Generic;
using Taltalk.Core;
using UnityEngine;

namespace Taltalk
{
    internal sealed partial class ToyStage
    {
        private readonly Dictionary<FruitKind, Mesh> fruitMeshes = new Dictionary<FruitKind, Mesh>();
        private Material contactShadow;
        private Mesh sphereMesh, smoothSphereMesh, cylinderMesh;

        private Transform Model(Toy toy, string title, Mesh mesh, Color32 color)
        {
            var part = new GameObject(title, typeof(MeshFilter), typeof(MeshRenderer));
            part.layer = Layer;
            part.transform.SetParent(toy.Root, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Paint(color);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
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
            var mesh = RoundMesh(fruit + " smoothed surface", 32, 56, (latitude, rotation) => FruitSurface(fruit, latitude, rotation));
            fruitMeshes.Add(fruit, mesh);
            return mesh;
        }

        private Mesh ToySphere(bool detailed = false)
        {
            ref Mesh cached = ref (detailed ? ref smoothSphereMesh : ref sphereMesh);
            if (cached == null)
            {
                cached = RoundMesh("Rounded toy part", detailed ? 24 : 16, detailed ? 48 : 24, (latitude, rotation) =>
                    new Vector3(Mathf.Sin(latitude) * Mathf.Cos(rotation), Mathf.Cos(latitude),
                        Mathf.Sin(latitude) * Mathf.Sin(rotation)) * .5f);
                // Radial normals keep highlights smooth at poles and across triangle diagonals.
                var normals = cached.vertices;
                for (int i = 0; i < normals.Length; i++) normals[i] = normals[i].normalized;
                cached.normals = normals;
            }
            return cached;
        }

        private static Mesh RoundMesh(string name, int rings, int sides, System.Func<float, float, Vector3> surface)
        {
            var vertices = new List<Vector3> { surface(0, 0) };
            var indices = new List<int>();
            for (int ring = 1; ring < rings; ring++)
            {
                float latitude = Mathf.PI * ring / rings;
                for (int i = 0; i < sides; i++)
                    vertices.Add(surface(latitude, Mathf.PI * 2 * i / sides));
            }
            int bottom = vertices.Count;
            vertices.Add(surface(Mathf.PI, 0));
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

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);
            return mesh;

            void Triangle(int a, int b, int c) { indices.Add(a); indices.Add(b); indices.Add(c); }
        }

        private Mesh ToyCylinder()
        {
            if (cylinderMesh != null) return cylinderMesh;
            const int sides = 40;
            var vertices = new Vector3[sides * 4 + 2];
            var normals = new Vector3[vertices.Length];
            var triangles = new List<int>(sides * 12);
            int top = sides * 4, bottom = top + 1;
            vertices[top] = normals[top] = Vector3.up;
            vertices[bottom] = normals[bottom] = Vector3.down;
            for (int i = 0; i < sides; i++)
            {
                float angle = Mathf.PI * 2 * i / sides;
                Vector3 radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                vertices[i] = vertices[2 * sides + i] = radial * .5f + Vector3.up;
                vertices[sides + i] = vertices[3 * sides + i] = radial * .5f + Vector3.down;
                normals[i] = normals[sides + i] = radial;
                normals[2 * sides + i] = Vector3.up;
                normals[3 * sides + i] = Vector3.down;
                int next = (i + 1) % sides;
                triangles.Add(i); triangles.Add(next); triangles.Add(sides + i);
                triangles.Add(next); triangles.Add(sides + next); triangles.Add(sides + i);
                triangles.Add(top); triangles.Add(2 * sides + next); triangles.Add(2 * sides + i);
                triangles.Add(bottom); triangles.Add(3 * sides + i); triangles.Add(3 * sides + next);
            }
            cylinderMesh = new Mesh { name = "Cylindrical toy part", vertices = vertices, normals = normals };
            cylinderMesh.SetTriangles(triangles, 0);
            cylinderMesh.UploadMeshData(false);
            return cylinderMesh;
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
            if (landscapes != null)
            {
                shadow.localPosition = new Vector3(0, y + .008f, .09f);
                shadow.localRotation = Quaternion.Euler(90, 0, 0);
                shadow.localScale = new Vector3(1.48f, .81f, 1);
                toy.SurfaceShadow = shadow;
                toy.ShadowHeight = y + .008f;
            }
            shadow.GetComponent<Renderer>().sharedMaterial = contactShadow;
        }

        private Material characterShadow;

        private void GroundCharacterShadow(Toy toy, float y, bool hover)
        {
            if (characterShadow == null)
            {
                var effect = Resources.Load<Shader>("Taltalk/ToyContact");
                if (effect == null || !effect.isSupported) return;
                characterShadow = new Material(effect);
                characterShadow.SetFloat("_Gain", hover ? 1.15f : 1.85f);
                characterShadow.SetColor("_Tint", new Color(.12f, .07f, .04f, 1f));
            }
            var shadow = Model(toy, "Contact shadow", ShadowQuad(), Color.white);
            shadow.localPosition = new Vector3(0, y, .54f);
            shadow.localScale = hover ? new Vector3(1.22f, .26f, 1) : new Vector3(1.86f, .38f, 1);
            if (landscapes != null)
            {
                shadow.localPosition = new Vector3(0, y + .006f, .08f);
                shadow.localRotation = Quaternion.Euler(90, 0, 0);
                shadow.localScale = hover ? new Vector3(1.22f, .68f, 1) : new Vector3(1.86f, 1.05f, 1);
                toy.SurfaceShadow = shadow;
                toy.ShadowHeight = y + .006f;
            }
            shadow.GetComponent<Renderer>().sharedMaterial = characterShadow;
        }

        private void SetFruitShadow(Toy fruit)
        {
            var root = fruit.Root;
            var anchor = new Vector3(root.localPosition.x,
                (fruit.Position.y - .5f) * StageHeight + fruit.ShadowHeight * root.localScale.y, .09f);
            fruit.SurfaceShadow.localPosition = root.InverseTransformPoint(world.transform.TransformPoint(anchor));
            fruit.SurfaceShadow.localRotation = Quaternion.Inverse(root.localRotation) * Quaternion.Euler(90, 0, 0);
        }
    }
}
