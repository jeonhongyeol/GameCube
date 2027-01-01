using System.Collections.Generic;
using UnityEngine;

namespace Taltalk
{
    internal sealed partial class ToyStage
    {
        private Material botanyPaint, canopyShade;

        internal void BuildBotany(int region, int seed, bool high)
        {
            if (botanyPaint != null) return;
            var effect = Resources.Load<Shader>("Taltalk/TrailBotany");
            var atlas = Resources.Load<Texture2D>("Taltalk/TrailFoliage");
            if (!effect || !effect.isSupported || !atlas) return;
            botanyPaint = new Material(effect) { mainTexture = atlas };
            botanyPaint.SetColor("_Mist", horizon);
            var batch = new TrailPlants(region, seed, high);
            batch.Grow(trackedTrail.StartZ, trackedTrail.GateZ);
            var root = new Toy { Root = world.transform };
            void Attach(Mesh mesh, Material paint)
            {
                rigidMeshes.Add(mesh);
                Model(root, mesh.name, mesh, Color.white).GetComponent<MeshRenderer>().sharedMaterial = paint;
            }
            Attach(batch.Surface(), botanyPaint);
            if (high && region != 1)
            {
                var shadeShader = Resources.Load<Shader>("Taltalk/CanopyShade");
                if (shadeShader && shadeShader.isSupported)
                {
                    canopyShade = new Material(shadeShader) { mainTexture = atlas };
                    Attach(batch.CrownProjection(), canopyShade);
                }
            }
            if (!contactShadow)
            {
                var contact = Resources.Load<Shader>("Taltalk/ToyContact");
                if (contact && contact.isSupported) contactShadow = new Material(contact);
            }
            if (contactShadow) Attach(batch.Shade(), contactShadow);
        }

        // One atlas, vertex-baked light and a single cutout pass for the whole verge.
        // Colour alpha is the wind lever: the ground and branch attachments stay pinned.
        private sealed class TrailPlants
        {
            private readonly System.Random random;
            private readonly int region;
            private readonly bool high;
            private readonly bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            private readonly List<Vector3> points;
            private readonly List<Color32> colors;
            private readonly List<Vector2> uv;
            private readonly List<int> indices;
            private readonly List<Vector3> shade = new List<Vector3>(368);
            private readonly List<Vector2> shadeUV = new List<Vector2>(368);
            private readonly List<int> shadeIndices = new List<int>(552);
            private readonly List<int> crowns = new List<int>(96);

            // Pixel bounds from build_botany.py, inset to isolate adjacent mip levels.
            private static readonly Rect Wood = new Rect(5, 261, 246, 246);
            private static readonly Rect Crown = new Rect(258, 258, 252, 252);
            private static readonly Rect Grass = new Rect(3, 131, 250, 122);
            private static readonly Rect Moss = new Rect(262, 134, 116, 116);
            private static readonly Rect Stone = new Rect(390, 134, 116, 116);
            private static readonly Rect Bloom = new Rect(3, 3, 250, 122);
            private static readonly Rect Fan = new Rect(259, 3, 250, 122);

            internal TrailPlants(int region, int seed, bool high)
            {
                this.region = region;
                this.high = high;
                random = new System.Random(seed ^ 0x5B43);
                int capacity = high ? 6400 : 3900;
                points = new List<Vector3>(capacity);
                colors = new List<Color32>(capacity);
                uv = new List<Vector2>(capacity);
                indices = new List<int>(capacity * 4);
            }

            private float Range(float a, float b) => a + (b - a) * (float)random.NextDouble();

            private void Vertex(Vector3 p, Rect tile, float u, float v, Color light, float bend = 0)
            {
                points.Add(p);
                uv.Add(new Vector2(tile.x + u * tile.width, tile.y + v * tile.height) / 512);
                if (linear) light = light.linear;
                light.a = bend;
                colors.Add(light);
            }

            private static void Quad(List<int> triangles, int a, int b, int c, int d)
            {
                triangles.Add(a); triangles.Add(b); triangles.Add(c);
                triangles.Add(a); triangles.Add(c); triangles.Add(d);
            }

            private void Contact(Vector3 p, float w, float d)
            {
                int n = shade.Count;
                p.y += .011f;
                var x = Vector3.right * w;
                var z = Vector3.forward * d;
                shade.Add(p - x - z); shade.Add(p - x + z);
                shade.Add(p + x + z); shade.Add(p + x - z);
                shadeUV.Add(Vector2.zero); shadeUV.Add(Vector2.up);
                shadeUV.Add(Vector2.one); shadeUV.Add(Vector2.right);
                Quad(shadeIndices, n, n+1, n+2, n+3);
            }

            private void Spray(Vector3 p, Rect tile, float width, float height, float angle,
                float tilt, Color tint, float bend)
            {
                var side = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                var right = (side * Mathf.Cos(tilt) - Vector3.up * Mathf.Sin(tilt)) * (.5f * width);
                var rise = (Vector3.up * Mathf.Cos(tilt) + side * Mathf.Sin(tilt)) * height;
                // Keep the gate and the walking lane clear even at maximum wind.
                // Shift tufts outwards; compress inward boughs to keep their tips attached.
                float sign = p.x < 0 ? -1 : 1;
                if (!tile.Equals(Crown))
                    p.x = sign * System.Math.Max(Mathf.Abs(p.x), 1.47f + Mathf.Abs(right.x));
                else
                {
                    float span = Mathf.Abs(right.x) + System.Math.Max(0, -sign*rise.x);
                    float room = System.Math.Max(.18f, Mathf.Abs(p.x)-1.86f);
                    if (span > room)
                    {
                        right.x *= room/span;
                        rise.x *= room/span;
                    }
                }
                var top = p + rise;
                int n = points.Count;
                Vertex(p - right, tile, 0, 0, tint * .72f);
                Vertex(p + right, tile, 1, 0, tint * .72f);
                Vertex(top + right, tile, 1, 1, tint, bend);
                Vertex(top - right, tile, 0, 1, tint, bend);
                Quad(indices, n, n+1, n+2, n+3);
                if (high && tile.Equals(Crown)) crowns.Add(n);
            }

            // Reuse only the canopy cards, projected along the trail's directional light.
            internal Mesh CrownProjection()
            {
                var positions = new List<Vector3>(4 * crowns.Count);
                var coords = new List<Vector2>(4 * crowns.Count);
                var triangles = new List<int>(6 * crowns.Count);
                foreach (int start in crowns)
                {
                    int first = positions.Count;
                    for (int i = start; i < start + 4; i++)
                    {
                        var v = points[i];
                        positions.Add(new Vector3(v.x + v.y*.695f, .007f, v.z - v.y*.585f));
                        coords.Add(uv[i]);
                    }
                    Quad(triangles, first, first+1, first+2, first+3);
                }
                var mesh = new Mesh { name = "Afternoon crown shadows" };
                mesh.SetVertices(positions);
                mesh.SetUVs(0, coords);
                mesh.SetTriangles(triangles, 0);
                mesh.UploadMeshData(true);
                return mesh;
            }

            // Draw fluted, tapering tubes along a bent centreline. Share ring vertices
            // except at the UV seam; radial shade is baked while forming each ring.
            private void Limb(Vector3 a, Vector3 b, Vector3 c, float root, float waist, float tip, int sides)
            {
                Vector3 axis = (c - a).normalized;
                Vector3 east = Vector3.Cross(axis, Mathf.Abs(axis.z) < .88f ? Vector3.forward : Vector3.right).normalized;
                Vector3 north = Vector3.Cross(east, axis);
                float phase = Range(0, 6);
                for (int i = 0; i <= sides; i++)
                {
                    float u = (float)i / sides;
                    float angle = 2 * Mathf.PI * u + phase;
                    var r = (east * Mathf.Cos(angle) + north * Mathf.Sin(angle));
                    float flute = .12f * Mathf.Sin(5 * angle + phase) + .055f * Mathf.Cos(3 * angle);
                    var light = Color.white * (.75f + .24f * (-r.x * .62f - r.z * .48f + r.y * .62f) + flute * .36f);
                    int n = points.Count;
                    Vertex(a + r * (root * (1 + flute * 1.6f)), Wood, u, root > .4f ? 0 : .29f, light * .82f);
                    Vertex(b + r * (waist * (1 + flute)), Wood, u, .51f, light);
                    Vertex(c + r * (tip * (1 + flute)), Wood, u, 1, light);
                    if (i == 0) continue;
                    Quad(indices, n-3, n-2, n+1, n);
                    Quad(indices, n-2, n-1, n+2, n+1);
                }
            }

            internal void Tree(Vector3 p, int side, float size)
            {
                float girth = size * (region == 2 ? .61f : 1);
                var fork = p + new Vector3(side * Range(-.24f,.24f), 2.22f, .04f) * size;
                var elbow = p + new Vector3(-side * .12f, .85f, .05f) * size;
                Limb(p - Vector3.up * (.12f*size), elbow, fork, .91f*girth, .53f*girth, .48f*girth, high ? 15 : 10);
                Contact(p, girth*2.55f, girth*1.89f);
                Contact(p + new Vector3(.9f,0,.82f)*size, size*3.5f, size*2.48f);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 1.0472f + Range(-.2f,.2f);
                    var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * girth;
                    Limb(elbow + dir * .26f, p + dir * .8f + Vector3.up * (.20f*size),
                        p + dir * Range(1.24f,1.82f) - Vector3.up * (.07f*size), .23f*girth,.18f*girth,.036f*girth,5);
                    Rock(p + dir * .82f, Range(.24f,.51f) * girth, true);
                }
                Color leaves = region == 3 ? new Color(.56f,.90f,.86f) :
                               region == 2 ? new Color(1,.96f,.82f) : new Color(.89f,.94f,.81f);
                // Two spreading boughs and an upright leader, with twigs at the tips.
                for (int i = -1; i <= 1; i++)
                {
                    var bend = fork + new Vector3(i*.86f, i == 0 ? 1.38f : .78f, Range(-.57f,.54f)) * size;
                    var end = bend + new Vector3(i*1.24f + Range(-.3f,.3f), .51f, Range(-.52f,.61f)) * size;
                    Limb(fork - Vector3.up*(.21f*size), bend, end, (i == 0 ? .46f : .31f)*girth, .21f*girth,.058f*girth, high ? 8 : 6);
                    for (int j = -1; j <= 1; j += 2)
                    {
                        var bud = Vector3.Lerp(bend, end, .53f) + new Vector3(j*.68f,.62f,j*.57f) * size;
                        Limb(bend, Vector3.Lerp(bend, bud, .46f) + Vector3.up*(.13f*size), bud, .15f*girth,.084f*girth,.02f*girth,5);
                        Spray(bud - Vector3.up*(.14f*size), Crown, 2.24f*size, 1.71f*size,
                            Range(-.53f,.53f), j*.67f, leaves * Range(.72f,1), .87f);
                    }
                    for (int k = 0; k < (high ? 5 : 3); k++)
                    {
                        var basePoint = Vector3.Lerp(bend, end, Range(.55f,1));
                        Spray(basePoint, Crown, 1.89f*size, Range(1.22f,1.82f)*size,
                            Range(-.71f,.71f), (k%2 == 0 ? 1 : -1)*Range(.21f,1.24f),
                            leaves * Range(.67f,1), .82f);
                    }
                }
            }

            private void Rock(Vector3 p, float radius, bool moss)
            {
                Rect tile = moss ? Moss : Stone;
                Color tint = moss ? Color.white : region == 1 ? new Color(1,.69f,.48f) : new Color(.93f,.86f,.73f);
                tint *= Range(.77f,1);
                int apex = points.Count;
                float h = radius * Range(.41f,.83f);
                Vertex(p + new Vector3(-.17f*radius,h,0), tile, .5f,.5f, tint);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3;
                    float x = Mathf.Cos(a), z = Mathf.Sin(a);
                    var r = new Vector3(x,0,z*.82f) * (radius * Range(.8f,1.18f));
                    int n = points.Count;
                    Vertex(p + r*.78f + Vector3.up*(h*Range(.48f,.8f)), tile,
                        .5f+.34f*x, .5f+.34f*z, tint*(.77f-.18f*x-.09f*z));
                    Vertex(p + r - Vector3.up*.025f, tile, .5f+.5f*x, .5f+.5f*z, tint*.47f);
                    int next = i == 5 ? apex+1 : n+2;
                    indices.Add(apex); indices.Add(n); indices.Add(next);
                    Quad(indices, n, n+1, next+1, next);
                }
            }

            internal void Grow(float start, float gate)
            {
                bool desert = region == 1;
                Color blade = region switch
                {
                    1 => new Color(.96f,.76f,.45f), 2 => new Color(.76f,.91f,.41f),
                    3 => new Color(.39f,.82f,.49f), _ => new Color(.66f,.84f,.31f)
                };
                for (int side = -1; side <= 1; side += 2)
                {
                    if (!desert)
                    {
                        Tree(new Vector3(side < 0 ? -4.68f : 5.81f,0,start + (side < 0 ? 3.28f : 2.64f)), side, 1);
                        if (high && region != 2)
                            Tree(new Vector3(side < 0 ? -5.36f : 7.3f,0,gate-3.8f), side,.94f);
                    }
                    int tufts = desert ? (high ? 68 : 36) : (high ? 220 : 118);
                    for (int i = 0; i < tufts; i++)
                    {
                        float z = Mathf.Lerp(start-1.83f, gate, Mathf.Pow(Range(0,1),1.44f));
                        float edge = 1.83f + .12f*Mathf.Sin(z*1.3f);
                        float x = side * (edge + Range(0,1)*Range(.38f,4.8f)) + .17f*Mathf.Sin(z*.48f);
                        var p = new Vector3(x,-.014f,z);
                        float h = Range(.15f,.37f) * (region == 3 ? 1.31f : 1);
                        Spray(p, Grass, h*Range(2.25f,3.5f), h, Range(-.96f,.96f), 0, blade*Range(.65f,1), .51f);
                        if (i%5 == 0 && (desert || region == 3))
                            Spray(p, Fan, h*3.61f, h*1.78f, Range(-.66f,.66f), 0,
                                desert ? new Color(.78f,.9f,.88f) : new Color(.49f,.86f,.57f), .21f);
                        if (!desert && i%11 == 0)
                            Spray(p, Bloom, .79f, Range(.31f,.52f), Range(-.86f,.86f), 0,
                                region == 2 ? new Color(1,.72f,.94f) : Color.white, .41f);
                    }
                    for (int i = 0; i < (high ? 42 : 25); i++)
                    {
                        float z = Range(start-1.68f,gate);
                        bool bank = i%3 == 0;
                        var p = new Vector3(side * (bank ? Range(2.75f,5.6f) : Range(1.62f,2.49f)),0,z);
                        float r = bank ? Range(.21f,desert ? .79f : .44f) : Range(.04f,.16f);
                        Rock(p,r,bank && !desert && i%2 == 0);
                        if (bank || r > .11f) Contact(p,r*1.66f,r*1.28f);
                    }
                }
            }

            internal Mesh Surface()
            {
                var mesh = new Mesh { name = "Trail • foliage and stone" };
                mesh.SetVertices(points);
                mesh.SetUVs(0,uv);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices,0);
                var bounds = mesh.bounds;
                bounds.Expand(.16f);
                mesh.bounds = bounds;
                mesh.UploadMeshData(true);
                return mesh;
            }

            internal Mesh Shade()
            {
                var mesh = new Mesh { name = "Trail • root shade" };
                mesh.SetVertices(shade);
                mesh.SetUVs(0,shadeUV);
                mesh.SetTriangles(shadeIndices,0);
                mesh.UploadMeshData(true);
                return mesh;
            }
        }
    }
}
