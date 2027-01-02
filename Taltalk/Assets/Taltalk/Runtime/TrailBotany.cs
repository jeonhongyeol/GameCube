using System.Collections.Generic;
using UnityEngine;

namespace Taltalk
{
    internal sealed partial class ToyStage
    {
        private Material botanyPaint, canopyShade, cactusPaint;

        internal void BuildBotany(int region, int seed, bool high)
        {
            if (botanyPaint != null) return;
            var effect = Resources.Load<Shader>("Taltalk/TrailBotany");
            var atlas = Resources.Load<Texture2D>("Taltalk/TrailFoliage");
            var skin = Resources.Load<Texture2D>("Taltalk/TrailCactus");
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
            // Saguaro skin is its own wrap. The atlas stamp is too small for ridge spines.
            if (region == 1 && skin)
            {
                cactusPaint = new Material(effect) { mainTexture = skin };
                cactusPaint.EnableKeyword("CACTUS_SKIN");
                cactusPaint.SetColor("_Mist", horizon);
                Attach(batch.CactusSurface(), cactusPaint);
            }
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
            if (contactShadow)
            {
                // Desert sand throws a warm umber contact, not the cool trail shade.
                if (region == 1) contactShadow.SetColor("_Tint", new Color(.17f, .10f, .055f, 1f));
                else contactShadow.SetColor("_Tint", new Color(.115f, .079f, .082f, 1f));
                Attach(batch.Shade(), contactShadow);
            }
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
            private readonly List<Vector3> cactusPoints = new List<Vector3>(4096);
            private readonly List<Color32> cactusColors = new List<Color32>(4096);
            private readonly List<Vector2> cactusUv = new List<Vector2>(4096);
            private readonly List<int> cactusIndices = new List<int>(8192);

            // Pixel bounds from build_botany.py, inset so neighbouring mips stay apart.
            private static readonly Rect Wood = new Rect(16, 528, 480, 480);
            private static readonly Rect Crown = new Rect(528, 528, 480, 480);
            private static readonly Rect Grass = new Rect(18, 274, 176, 208);
            private static readonly Rect Straw = new Rect(220, 274, 176, 208);
            private static readonly Rect Cap = new Rect(422, 274, 176, 208);
            private static readonly Rect Moss = new Rect(626, 274, 208, 208);
            private static readonly Rect Stone = new Rect(826, 274, 208, 208);
            private static readonly Rect Bloom = new Rect(18, 22, 176, 208);
            private static readonly Rect Fern = new Rect(220, 22, 176, 208);
            private static readonly Rect Fan = new Rect(422, 22, 176, 208);
            private static readonly Rect Cactus = new Rect(626, 22, 176, 208);
            private static readonly Rect Broad = new Rect(826, 22, 176, 208);

            internal TrailPlants(int region, int seed, bool high)
            {
                this.region = region;
                this.high = high;
                random = new System.Random(seed ^ 0x5B43);
                int capacity = high ? 48000 : 24000;
                points = new List<Vector3>(capacity);
                colors = new List<Color32>(capacity);
                uv = new List<Vector2>(capacity);
                indices = new List<int>(capacity * 4);
            }

            private float Range(float a, float b) => a + (b - a) * (float)random.NextDouble();

            // Mirror-repeat the photographed ribs inside the cactus tile. Values outside
            // the tile would sample the neighbouring atlas stamp.
            private static float SkinUV(float t, float scale)
            {
                float m = Mathf.Repeat(t * scale, 2f);
                return m > 1f ? 2f - m : m;
            }

            private void Vertex(Vector3 p, Rect tile, float u, float v, Color light, float bend = 0)
            {
                points.Add(p);
                uv.Add(new Vector2(tile.x + u * tile.width, tile.y + v * tile.height) / 1024);
                if (linear) light = light.linear;
                light.a = bend;
                colors.Add(light);
            }

            private void SkinVertex(Vector3 p, float u, float v, Color light, float bend = 0)
            {
                cactusPoints.Add(p);
                cactusUv.Add(new Vector2(u, v));
                if (linear) light = light.linear;
                light.a = bend;
                cactusColors.Add(light);
            }

            private void SkinQuad(int a, int b, int c, int d)
            {
                cactusIndices.Add(a); cactusIndices.Add(b); cactusIndices.Add(c);
                cactusIndices.Add(a); cactusIndices.Add(c); cactusIndices.Add(d);
            }

            // Radial areole tufts. A card drawn along the ridge reprints a pale dash.
            private void SpineCluster(Vector3 root, Vector3 radial, Vector3 along, float bend, Color flesh)
            {
                radial.Normalize();
                along.Normalize();
                Vector3 side = Vector3.Cross(along, radial);
                if (side.sqrMagnitude < 1e-6f) side = Vector3.Cross(Vector3.up, radial);
                side.Normalize();
                // Vista areoles are short dusty tufts standing on the ridge, not pale dots or dashes.
                Color hair = Color.Lerp(flesh, new Color(.56f, .54f, .36f), .48f);
                Color tipHair = Color.Lerp(hair, new Color(.64f, .61f, .40f), .16f);
                int hairs = high ? 8 : 6;
                Vector3 seat = root + along * Range(-.0008f, .0008f) + side * Range(-.0005f, .0005f);
                // Wide enough to read as a short tuft. A hair-thin card vanished into pale dots.
                float wide = high ? .0028f : .0022f;
                Vector3 lift = radial * .0014f;
                for (int h = 0; h < hairs; h++)
                {
                    float fan = (h - (hairs - 1) * .5f) * .28f + Range(-.04f, .04f);
                    float reach = Range(high ? .014f : .011f, high ? .022f : .017f);
                    Vector3 origin = seat + side * fan * .0014f + along * Range(-.0012f, .0012f) + lift;
                    Vector3 tip = origin + radial * reach * .90f + along * reach * .16f + side * fan * .0024f;
                    int first = cactusPoints.Count;
                    SkinVertex(origin - along * wide, 1.5f, .42f, hair, bend);
                    SkinVertex(origin + along * wide, 1.5f, .42f, hair, bend);
                    SkinVertex(tip, 1.5f, .24f, tipHair, bend);
                    cactusIndices.Add(first);
                    cactusIndices.Add(first + 1);
                    cactusIndices.Add(first + 2);
                }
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

            private Vector3 KeepBank(Vector3 p, float reach)
            {
                float sign = p.x < 0 ? -1f : 1f;
                p.x = sign * Mathf.Max(Mathf.Abs(p.x), 1.45f + reach);
                return p;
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
                    p.x = sign * System.Math.Max(Mathf.Abs(p.x), 1.45f + Mathf.Abs(right.x) + .04f);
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
                Vertex(p - right, tile, 0, 0, tint * .68f);
                Vertex(p + right, tile, 1, 0, tint * .68f);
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
                => Limb(a, b, c, root, waist, tip, sides, Wood, Color.white, 0);

            private void Limb(Vector3 a, Vector3 b, Vector3 c, float root, float waist, float tip, int sides,
                Rect tile, Color tint, float bend, bool close = true)
            {
                Vector3 axis = (c - a).normalized;
                Vector3 east = Vector3.Cross(axis, Mathf.Abs(axis.z) < .88f ? Vector3.forward : Vector3.right).normalized;
                Vector3 north = Vector3.Cross(east, axis);
                float phase = Range(0, 6);
                bool cactus = tile.Equals(Cactus);
                // Deep ribs so a trail-distance stem still reads as a saguaro, not a smooth column.
                // Vista saguaros show many shallow ribs, not a few deep toy grooves.
                if (cactus)
                {
                    CactusColumn(a, b, c, root, waist, tip, sides, tint, bend, close);
                    return;
                }
                float fluteAmp = .21f;
                int ribs = 8;
                int capStart = points.Count;
                for (int i = 0; i <= sides; i++)
                {
                    float u = (float)i / sides;
                    float angle = 2 * Mathf.PI * u + phase;
                    var r = (east * Mathf.Cos(angle) + north * Mathf.Sin(angle));
                    float flute = fluteAmp * Mathf.Sin(ribs * angle + phase)
                        + (cactus ? .016f : .07f) * Mathf.Cos((cactus ? 5 : 3) * angle + phase * .4f)
                        + (cactus ? .006f : .035f) * Mathf.Sin((cactus ? 20 : 11) * angle);
                    // Left-high key matches TrailVista1: warm ridge, cooler groove.
                    float sun = Mathf.Clamp01(.52f - r.x * .58f + r.y * .46f - r.z * .22f);
                    float ridge = Mathf.Clamp01(flute / Mathf.Max(.001f, fluteAmp));
                    var light = cactus
                        ? tint * (.76f + .22f * sun + .08f * ridge - .05f * (1f - ridge))
                        : tint * (.58f + .34f * (-r.x * .62f - r.z * .48f + r.y * .62f) + flute * .62f);
                    int n = points.Count;
                    float v0 = cactus || root > .4f ? 0 : .29f;
                    float su = cactus ? SkinUV(u, 2.15f) : u;
                    Vertex(a + r * (root * (1 + flute * (cactus ? 1.12f : 1.6f))), tile, su, cactus ? SkinUV(v0, 2.8f) : v0, light * (cactus ? .98f : .82f));
                    Vertex(b + r * (waist * (1 + flute)), tile, su, cactus ? SkinUV(.51f, 2.8f) : .51f, light, bend * .35f);
                    Vertex(c + r * (tip * (1 + flute)), tile, su, cactus ? SkinUV(1f, 2.8f) : 1, light, bend);
                    if (i == 0) continue;
                    Quad(indices, n-3, n-2, n+1, n);
                    Quad(indices, n-2, n-1, n+2, n+1);
                }
                if (!cactus || !close) return;
                // A hemisphere crown, not a two-ring lid. The vista stems end in a rounded dome.
                int previous = capStart + 2, stride = 3;
                const int crownRows = 5;
                for (int row = 1; row <= crownRows; row++)
                {
                    float angle = row * (Mathf.PI * .5f) / crownRows;
                    int first = points.Count;
                    for (int i = 0; i <= sides; i++)
                    {
                        Vector3 radial = points[capStart + 2 + 3*i] - c;
                        float shade = .90f + .04f * Mathf.Sin(angle);
                        // Ribs continue over the crown so the top is a rounded saguaro, not a smooth lid.
                        float crownAngle = 2 * Mathf.PI * i / sides + phase;
                        float crownFlute = .026f * Mathf.Sin(16 * crownAngle + phase) * Mathf.Cos(angle);
                        Vector3 crownRadial = radial.normalized;
                        Vertex(c + (radial + crownRadial * (tip * crownFlute)) * Mathf.Cos(angle) + axis * (tip * .92f * Mathf.Sin(angle)),
                            tile, SkinUV((float)i / sides, 2.15f), SkinUV(1 - .03f * row, 2.8f), tint * shade, bend);
                        if (i > 0) Quad(indices, previous + (i-1)*stride, first+i-1, first+i, previous+i*stride);
                    }
                    previous = first;
                    stride = 1;
                }
                int peak = points.Count;
                Vertex(c + axis * (tip * .94f), tile, SkinUV(.5f, 2.15f), SkinUV(.87f, 2.8f), tint * 1.02f, bend);
                for (int i = 0; i < sides; i++)
                {
                    indices.Add(previous+i);
                    indices.Add(peak);
                    indices.Add(previous+i+1);
                }
            }

            internal void Tree(Vector3 p, int side, float size)
            {
                float girth = size * (region == 2 ? .61f : 1);
                Color bark = new Color(.78f,.70f,.58f) * Range(.82f,.98f);
                var fork = p + new Vector3(side * Range(-.38f,.38f), 2.34f, Range(-.12f,.16f)) * size;
                var elbow = p + new Vector3(-side * Range(.12f,.28f), .70f, Range(-.1f,.12f)) * size;
                var knee = Vector3.Lerp(elbow, fork, .48f) + new Vector3(side * Range(-.16f,.16f), 0, Range(-.1f,.1f)) * size;
                Limb(p - Vector3.up * (.18f*size), elbow, knee, 1.22f*girth, .62f*girth, .50f*girth, high ? 18 : 12,
                    Wood, bark, 0);
                Limb(elbow, knee, fork, .62f*girth, .50f*girth, .40f*girth, high ? 16 : 11,
                    Wood, bark * .96f, 0);
                Contact(p, girth*2.7f, girth*2.02f);
                Contact(p + new Vector3(.9f,0,.82f)*size, size*3.5f, size*2.48f);
                int roots = high ? 8 : 6;
                for (int i = 0; i < roots; i++)
                {
                    float a = i * (Mathf.PI * 2 / roots) + Range(-.34f,.34f);
                    var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * girth;
                    Limb(elbow + dir * .18f, p + dir * Range(.78f,1.08f) + Vector3.up * (.12f*size),
                        p + dir * Range(1.36f,2.18f) - Vector3.up * (.10f*size),
                        .30f*girth,.15f*girth,.024f*girth, high ? 6 : 5, Wood, bark * Range(.82f,1), 0);
                    Rock(p + dir * .82f, Range(.22f,.48f) * girth, true);
                }
                Color leaves = region == 3 ? new Color(.82f,.94f,.90f) :
                               region == 2 ? new Color(.96f,.97f,.90f) : new Color(.92f,.96f,.86f);
                // Spreading boughs, mid-trunk limbs, then interior shade cards and edge silhouettes.
                for (int i = -1; i <= 1; i++)
                {
                    var bend = fork + new Vector3(i*1.02f + Range(-.16f,.16f), i == 0 ? 1.52f : .68f, Range(-.7f,.64f)) * size;
                    var end = bend + new Vector3(i*1.38f + Range(-.38f,.38f), .38f, Range(-.64f,.72f)) * size;
                    Limb(fork - Vector3.up*(.18f*size), bend, end, (i == 0 ? .50f : .34f)*girth, .18f*girth,.042f*girth, high ? 9 : 6,
                        Wood, bark * .94f, 0);
                    for (int j = -1; j <= 1; j += 2)
                    {
                        var bud = Vector3.Lerp(bend, end, .5f) + new Vector3(j*.78f,.70f,j*.64f) * size;
                        Limb(bend, Vector3.Lerp(bend, bud, .46f) + Vector3.up*(.13f*size), bud, .14f*girth,.078f*girth,.018f*girth,5,
                            Wood, bark * .9f, 0);
                        Spray(bud - Vector3.up*(.22f*size), Crown, Range(1.7f,2.2f)*size, Range(1.35f,1.75f)*size,
                            Range(-.7f,.7f), j*.78f, leaves * Range(.52f,.78f), .87f);
                        Spray(bud + Vector3.up*(.16f*size), Crown, Range(1.15f,1.6f)*size, Range(.95f,1.35f)*size,
                            Range(-.9f,.9f), j*.42f, leaves * Range(.78f,1.04f), .8f);
                    }
                    int sprays = high ? 6 : 4;
                    for (int k = 0; k < sprays; k++)
                    {
                        var basePoint = Vector3.Lerp(bend, end, Range(.38f,1));
                        bool edge = k%2 == 0;
                        Spray(basePoint, Crown, Range(edge ? 1.15f : 1.55f, edge ? 1.7f : 2.15f)*size,
                            Range(edge ? .9f : 1.15f, edge ? 1.4f : 1.85f)*size,
                            Range(-.96f,.96f), (k%2 == 0 ? 1 : -1)*Range(.22f,1.32f),
                            leaves * Range(edge ? .74f : .5f, edge ? 1.05f : .82f), .82f);
                    }
                }
                for (int s = 0; s < (high ? 4 : 2); s++)
                {
                    float a = Range(0, Mathf.PI * 2);
                    var stub = Vector3.Lerp(knee, fork, Range(.15f,.7f));
                    var tip = stub + new Vector3(Mathf.Cos(a), Range(.15f,.45f), Mathf.Sin(a)) * Range(.55f,.95f) * size;
                    Limb(stub, Vector3.Lerp(stub, tip, .5f), tip, .12f*girth, .07f*girth, .02f*girth, 5, Wood, bark * .88f, 0);
                    Spray(tip, Crown, Range(1.05f,1.45f)*size, Range(.85f,1.2f)*size, a, Range(-.4f,.4f),
                        leaves * Range(.7f,.95f), .76f);
                }
            }

            private void Rock(Vector3 p, float radius, bool moss)
            {
                Rect tile = moss ? Moss : Stone;
                Color tint = moss ? Color.white : region == 1 ? new Color(1.04f,.76f,.50f) : new Color(.86f,.80f,.68f);
                tint *= Range(.77f,1);
                p = KeepBank(p, radius * 1.05f);
                // Desert mesas are layered sandstone. Extra rings keep the silhouette from reading as a six-sided chip.
                int sides = high ? 10 : 8;
                float h = radius * Range(.46f,.88f);
                float squash = Range(.74f, .96f);
                float yaw = Range(0, 6);
                int apex = points.Count;
                Vertex(p + new Vector3(-.11f*radius, h, .04f*radius), tile, .5f, .62f, tint * 1.04f);
                for (int ring = 0; ring < 3; ring++)
                {
                    float t = (ring + 1) / 3f;
                    float y = h * (1f - t) * (ring == 2 ? .02f : .92f);
                    float band = ring == 1 ? .18f : 0f;
                    for (int i = 0; i < sides; i++)
                    {
                        float a = yaw + i * (Mathf.PI * 2f / sides);
                        float x = Mathf.Cos(a), z = Mathf.Sin(a);
                        float reach = radius * Mathf.Lerp(.42f, 1.08f, t) * Range(.86f, 1.12f);
                        var offset = new Vector3(x * reach, y - band * radius * .08f, z * reach * squash);
                        float shade = .58f + .28f * (1f - t) - .16f * x - .05f * z;
                        if (region == 1 && ring == 1) shade *= .88f;
                        if (region == 1) shade = Mathf.Lerp(shade, shade * 1.06f, Mathf.Clamp01(-x));
                        Vertex(p + offset, tile, .5f + .46f * x, .28f + .42f * (1f - t) + .08f * z, tint * shade);
                    }
                }
                for (int i = 0; i < sides; i++)
                {
                    int next = (i + 1) % sides;
                    indices.Add(apex); indices.Add(apex + 1 + i); indices.Add(apex + 1 + next);
                    for (int ring = 0; ring < 2; ring++)
                    {
                        int a = apex + 1 + ring * sides + i;
                        int b = apex + 1 + ring * sides + next;
                        Quad(indices, a, a + sides, b + sides, b);
                    }
                }
            }

            // Several rings and a full dome. Three stations and a shallow lid read as a cut toy tube.
            private void CactusColumn(Vector3 a, Vector3 b, Vector3 c, float root, float waist, float tip,
                int sides, Color tint, float bend, bool close)
            {
                Vector3 axis = (c - a).normalized;
                Vector3 east = Vector3.Cross(axis, Mathf.Abs(axis.z) < .88f ? Vector3.forward : Vector3.right).normalized;
                Vector3 north = Vector3.Cross(east, axis);
                // Keep the photographed lit face toward the trail camera. A free phase spun the shade into view.
                float phase = .40f + Range(-.10f, .10f);
                const float fluteAmp = .092f;
                const int ribs = 12;
                sides = Mathf.Max(sides, high ? 48 : 28);
                const int stations = 22;
                int previous = -1;
                int last = -1;
                for (int station = 0; station < stations; station++)
                {
                    float t = station / (float)(stations - 1);
                    Vector3 center = a * (1f - t) * (1f - t) + b * 2f * (1f - t) * t + c * t * t;
                    float radius = t < .5f
                        ? Mathf.Lerp(root, waist, t * 2f)
                        : Mathf.Lerp(waist, tip, (t - .5f) * 2f);
                    radius *= 1f + .035f * Mathf.Sin(t * Mathf.PI) + .012f * Mathf.Sin(t * 11.3f + phase);
                    // Rib depth wanders up the stem. A constant flute reads as a machined pipe.
                    float fluteHere = fluteAmp * (.78f + .22f * Mathf.Sin(t * 7.6f + phase)
                        + .10f * Mathf.Sin(t * 15.2f + phase * 1.7f));
                    int first = cactusPoints.Count;
                    for (int i = 0; i <= sides; i++)
                    {
                        float u = (float)i / sides;
                        // Crests follow the skin UVs so the pale ridge fringe stays on the rib.
                        float angle = 2f * Mathf.PI * u + phase;
                        var radial = east * Mathf.Cos(angle) + north * Mathf.Sin(angle);
                        float wave = Mathf.Cos(ribs * 2f * Mathf.PI * u);
                        float ribBias = .86f + .14f * Mathf.Sin(angle * 3.0f + phase + t * 4.4f);
                        float flute = fluteHere * ribBias * wave;
                        float sun = Mathf.Clamp01(.52f - radial.x * .58f + radial.y * .46f - radial.z * .22f);
                        float ridge = Mathf.Clamp01(flute / Mathf.Max(fluteHere, .001f));
                        // Photographed flesh already carries the vista light. A dark multiply sank the stem.
                        var light = tint * (.97f + .03f * sun + .03f * ridge - .05f * (1f - ridge));
                        Vector3 skin = center + radial * (radius * (1f + flute));
                        SkinVertex(skin, u, t, light, bend * t);
                        // One cluster on the rib crest. Neighbouring crest vertices reprinted a dotted column.
                        int scatter = (i * 17 + station * 11 + (int)(phase * 13f)) & 15;
                        float wavePrev = Mathf.Cos(ribs * 2f * Mathf.PI * ((float)(i - 1) / sides));
                        float waveNext = Mathf.Cos(ribs * 2f * Mathf.PI * ((float)(i + 1) / sides));
                        bool crest = i > 0 && i < sides && wave >= wavePrev && wave >= waveNext && wave > .72f;
                        // Ridge clusters at the vista spacing. Sparse crests left pale dots.
                        if (crest)
                            SpineCluster(skin, radial, axis, bend * t, tint);
                        // A second areole between rings. One row per station left wide gaps.
                        if (crest && station + 1 < stations && (scatter & 1) == 0)
                        {
                            float tMid = (station + .5f) / (stations - 1);
                            Vector3 mid = a * (1f - tMid) * (1f - tMid) + b * 2f * (1f - tMid) * tMid + c * tMid * tMid;
                            float midRadius = tMid < .5f
                                ? Mathf.Lerp(root, waist, tMid * 2f)
                                : Mathf.Lerp(waist, tip, (tMid - .5f) * 2f);
                            midRadius *= 1f + .035f * Mathf.Sin(tMid * Mathf.PI) + .012f * Mathf.Sin(tMid * 11.3f + phase);
                            float midFlute = fluteAmp * (.78f + .22f * Mathf.Sin(tMid * 7.6f + phase)
                                + .10f * Mathf.Sin(tMid * 15.2f + phase * 1.7f)) * ribBias * wave;
                            SpineCluster(mid + radial * (midRadius * (1f + midFlute)), radial, axis, bend * tMid, tint);
                        }
                    }
                    if (previous >= 0)
                    {
                        for (int i = 0; i < sides; i++)
                            SkinQuad( previous + i, first + i, previous + i + 1, first + i + 1);
                    }
                    previous = first;
                    last = first;
                }
                if (!close) return;
                int crown = last;
                const int crownRows = 7;
                for (int row = 1; row <= crownRows; row++)
                {
                    float angle = row * (Mathf.PI * .5f) / crownRows;
                    int first = cactusPoints.Count;
                    for (int i = 0; i <= sides; i++)
                    {
                        Vector3 radial = cactusPoints[last + i] - c;
                        float crownAngle = 2f * Mathf.PI * i / sides + phase;
                        float crownFlute = .080f * Mathf.Sin(ribs * 2f * Mathf.PI * i / sides) * Mathf.Cos(angle);
                        Vector3 crownRadial = radial.sqrMagnitude > 1e-6f ? radial.normalized : east;
                        SkinVertex(c + (radial + crownRadial * (tip * crownFlute)) * Mathf.Cos(angle) + axis * (tip * 1.08f * Mathf.Sin(angle)), (float)i / sides, 1f - .02f * row, tint * (.92f + .03f * Mathf.Sin(angle)), bend);
                        if (i > 0) SkinQuad( crown + i - 1, first + i - 1, first + i, crown + i);
                    }
                    crown = first;
                }
                int peak = cactusPoints.Count;
                SkinVertex(c + axis * (tip * 1.10f), .5f, .87f, tint * 1.02f, bend);
                for (int i = 0; i < sides; i++)
                {
                    cactusIndices.Add(crown + i);
                    cactusIndices.Add(peak);
                    cactusIndices.Add(crown + i + 1);
                }
            }

            private void Agave(Vector3 p, float size, Color tint)
            {
                p = KeepBank(p, size * .72f);
                int leaves = high ? 10 : 6;
                for (int i = 0; i < leaves; i++)
                {
                    float angle = i * (Mathf.PI * 2f / leaves) + Range(-.14f, .14f);
                    float lean = Range(.38f, .88f) * (i % 2 == 0 ? 1f : -1f);
                    // Left faces catch the same desert key as the painted agaves.
                    float lit = .92f + .10f * Mathf.Clamp01(-Mathf.Cos(angle));
                    Spray(p, Fan, size * Range(.50f, .80f), size * Range(.60f, .96f), angle, lean, tint * lit * Range(.94f, 1.04f), .1f);
                }
                Spray(p + Vector3.up * .01f, Fan, size * .64f, size * .92f, Range(-.35f, .35f), Range(-.12f, .12f), tint, .08f);
                Contact(p, size * .78f, size * .60f);
            }

            // One swept tube so a curved arm keeps a shared ring at every bend.
            // Separate limbs each pick their own frame and leave a gap at the elbow.
            private void Tube(Vector3[] centers, float[] radii, int sides, Color tint, float bend)
            {
                float fluteAmp = .088f;
                int ribs = 12;
                float phase = Range(0, 6);
                Vector3 axis = (centers[1] - centers[0]).normalized;
                Vector3 east = Vector3.Cross(axis, Mathf.Abs(axis.z) < .88f ? Vector3.forward : Vector3.right).normalized;
                Vector3 north = Vector3.Cross(east, axis);
                int previous = -1;
                int lastRing = -1;
                for (int station = 0; station < centers.Length; station++)
                {
                    if (station > 0)
                    {
                        Vector3 next = station + 1 < centers.Length
                            ? centers[station + 1] - centers[station - 1]
                            : centers[station] - centers[station - 1];
                        next.Normalize();
                        var turn = Quaternion.FromToRotation(axis, next);
                        east = turn * east;
                        north = turn * north;
                        axis = next;
                    }
                    int first = cactusPoints.Count;
                    float v = station / (float)(centers.Length - 1);
                    for (int i = 0; i <= sides; i++)
                    {
                        float u = (float)i / sides;
                        float angle = 2 * Mathf.PI * u + phase;
                        var radial = east * Mathf.Cos(angle) + north * Mathf.Sin(angle);
                        float fluteHere = fluteAmp * (.84f + .24f * Mathf.Sin(v * 8.1f + phase));
                        float wave = Mathf.Cos(ribs * 2f * Mathf.PI * u);
                        float flute = fluteHere * wave;
                        float sun = Mathf.Clamp01(.52f - radial.x * .58f + radial.y * .46f - radial.z * .22f);
                        float ridge = Mathf.Clamp01(flute / Mathf.Max(fluteHere, .001f));
                        var light = tint * (.97f + .03f * sun + .03f * ridge - .05f * (1f - ridge));
                        Vector3 skin = centers[station] + radial * (radii[station] * (1 + flute));
                        SkinVertex(skin, u, v, light, bend * v);
                        int scatter = (i * 17 + station * 11 + (int)(phase * 13f)) & 15;
                        bool crest = wave > .46f && i < sides;
                        if (crest && (scatter & 3) != 0)
                            SpineCluster(skin, radial, axis, bend * v, tint);
                        if (crest && station + 1 < centers.Length && (scatter & 1) == 0)
                        {
                            Vector3 mid = (centers[station] + centers[station + 1]) * .5f;
                            float midRadius = (radii[station] + radii[station + 1]) * .5f;
                            float midFlute = fluteAmp * (.84f + .24f * Mathf.Sin((v + .5f / (centers.Length - 1)) * 8.1f + phase)) * wave;
                            SpineCluster(mid + radial * (midRadius * (1f + midFlute)), radial, axis, bend * v, tint);
                        }
                    }
                    if (previous >= 0)
                    {
                        for (int i = 0; i < sides; i++)
                            SkinQuad( previous + i, first + i, previous + i + 1, first + i + 1);
                    }
                    previous = first;
                    lastRing = first;
                }
                // Rounded arm tip, sharing the last ring.
                Vector3 tip = centers[centers.Length - 1];
                float tipRadius = radii[radii.Length - 1];
                int crown = lastRing;
                for (int row = 1; row <= 4; row++)
                {
                    float angle = row * (Mathf.PI * .5f) / 4;
                    int first = cactusPoints.Count;
                    for (int i = 0; i <= sides; i++)
                    {
                        Vector3 radial = cactusPoints[lastRing + i] - tip;
                        SkinVertex(tip + radial * Mathf.Cos(angle) + axis * (tipRadius * .92f * Mathf.Sin(angle)), (float)i / sides, 1 - .03f * row, tint * (.92f + .03f * row), bend);
                        if (i > 0) SkinQuad( crown + i - 1, first + i - 1, crown + i, first + i);
                    }
                    crown = first;
                }
                int peak = cactusPoints.Count;
                SkinVertex(tip + axis * (tipRadius * .94f), .5f, .87f, tint, bend);
                for (int i = 0; i < sides; i++)
                {
                    cactusIndices.Add(crown + i);
                    cactusIndices.Add(peak);
                    cactusIndices.Add(crown + i + 1);
                }
            }

            private void Arm(Vector3 joint, float side, float girth, float rise, Color flesh)
            {
                // Vista arms leave the stem on a continuous curve, stand clear, then rise.
                // A short reach or a straight vertical pipe reads as a toy handle.
                float reach = girth * 2.35f;
                const int stations = 22;
                var centers = new Vector3[stations];
                var radii = new float[stations];
                for (int i = 0; i < stations; i++)
                {
                    float turn = i / (float)(stations - 1);
                    // Quarter ellipse: outward first, then a rounded climb beside the column.
                    float a = turn * Mathf.PI * .5f;
                    float outward = reach * Mathf.Sin(a);
                    float lift = rise * (1f - Mathf.Cos(a));
                    // Slight lean so the rising arm is not a machined pipe.
                    float lean = .018f * Mathf.Sin(turn * Mathf.PI);
                    centers[i] = joint + new Vector3(side * outward, lift, lean);
                    radii[i] = girth * (.74f - .10f * turn);
                }
                Tube(centers, radii, high ? 36 : 22, flesh * .96f, .06f);
            }

            private void Saguaro(Vector3 p, float height, float girth)
            {
                p = KeepBank(p, girth * 2.8f);
                // Dusty olive. A green multiply read darker and greener than the painted saguaros.
                Color flesh = new Color(.98f, 1.00f, .90f) * Range(.97f, 1.02f);
                int sides = high ? 36 : 22;
                var waist = p + new Vector3(Range(-.04f,.04f), height * .50f, Range(-.03f,.03f));
                var tip = waist + new Vector3(Range(-.05f,.05f), height * .50f, Range(-.03f,.03f));
                // Slight taper and a rounded crown. The old .62 tip plus a shallow cap read as a cut tube.
                Limb(p - Vector3.up * .04f, waist, tip, girth * 1.04f, girth * 1.00f, girth * .90f, sides, Cactus, flesh, .08f);
                Contact(p, girth * 3.1f, girth * 2.2f);
                if (height > 1.18f)
                {
                    float side = random.NextDouble() < .5 ? -1f : 1f;
                    var joint = Vector3.Lerp(p, waist, Range(.38f,.52f)) + new Vector3(side * girth * .42f, 0, 0);
                    Arm(joint, side, girth, height * Range(.42f, .56f), flesh);
                    if (height > 1.85f && random.NextDouble() > .35)
                    {
                        var other = Vector3.Lerp(p, waist, Range(.54f, .68f)) + new Vector3(-side * girth * .38f, 0, 0);
                        Arm(other, -side, girth * .88f, height * Range(.30f, .44f), flesh * .98f);
                    }
                }
            }

            internal void Grow(float start, float gate)
            {
                bool desert = region == 1;
                float end = gate - 1.85f;
                Color blade = region switch
                {
                    1 => new Color(.96f,.90f,.74f), 2 => new Color(.90f,.96f,.78f),
                    3 => new Color(.78f,.92f,.80f), _ => new Color(.88f,.94f,.76f)
                };
                Rect blades = desert ? Straw : Grass;
                for (int side = -1; side <= 1; side += 2)
                {
                    if (!desert)
                    {
                        Tree(new Vector3(side < 0 ? -4.68f : 5.81f,0,start + (side < 0 ? 3.28f : 2.64f)), side, 1);
                        if (high && region != 2)
                            Tree(new Vector3(side < 0 ? -5.36f : 7.3f,0,gate-3.8f), side,.94f);
                    }
                    int tufts = desert ? (high ? 128 : 70) : (high ? 320 : 176);
                    for (int i = 0; i < tufts; i++)
                    {
                        float z = Mathf.Lerp(start-1.83f, end, Mathf.Pow(Range(0,1),1.38f));
                        float edge = 1.83f + .12f*Mathf.Sin(z*1.3f);
                        float x = side * (edge + Range(0,1)*Range(.38f,4.8f)) + .17f*Mathf.Sin(z*.48f);
                        var p = new Vector3(x,-.014f,z);
                        float h = Range(.14f,.42f) * (region == 3 ? 1.28f : desert ? .9f : 1);
                        Color tint = blade * Range(.58f,1.08f);
                        if (!desert && random.NextDouble() < .28) tint = Color.Lerp(tint, new Color(.72f,.64f,.36f), Range(.15f,.4f));
                        Spray(p, blades, h*Range(1.9f,3.5f), h, Range(-1.05f,1.05f), 0, tint, .48f);
                        if (i%3 == 0)
                            Spray(p + new Vector3(side*Range(.04f,.2f),0,Range(-.14f,.14f)), blades,
                                h*Range(1.4f,2.5f), h*Range(.62f,1.08f), Range(-.9f,.9f), 0, tint*Range(.78f,1.05f), .42f);
                    }
                    int clumps = high ? 28 : 16;
                    for (int i = 0; i < clumps; i++)
                    {
                        float z = Mathf.Lerp(start-1.4f, end, (i + Range(.08f,.92f)) / clumps);
                        var verge = new Vector3(side * Range(1.72f, 2.55f), 0, z);
                        var bank = new Vector3(side * Range(2.7f, 5.4f), 0, z + Range(-.4f,.4f));
                        if (desert)
                        {
                            if (i%2 == 0) Saguaro(bank, Range(1.28f, 2.42f), Range(.22f, .34f));
                            else if (i%5 == 1) Saguaro(bank, Range(.92f, 1.28f), Range(.16f, .22f));
                            Agave(verge, Range(.48f, .76f), new Color(1.02f,1.00f,.92f) * Range(.94f,1.04f));
                            if (i%3 == 0)
                                Agave(bank, Range(.60f, .90f), new Color(.98f,.97f,.88f) * Range(.92f,1.02f));
                            if (i%2 == 1)
                                Spray(verge + Vector3.forward * Range(-.2f,.2f), Straw, Range(.28f,.5f), Range(.16f,.3f),
                                    Range(-.7f,.7f), 0, new Color(.96f,.90f,.74f) * Range(.82f,1), .36f);
                        }
                        else if (region == 0)
                        {
                            if (i%2 == 0)
                                Spray(verge, Fern, Range(.55f,.86f), Range(.42f,.7f), Range(-.4f,.4f), 0,
                                    new Color(.90f,.96f,.84f) * Range(.86f,1), .28f);
                            if (i%3 == 0)
                                Spray(verge + Vector3.forward * .18f, Bloom, Range(.42f,.62f), Range(.38f,.58f),
                                    Range(-.5f,.5f), 0, Color.white, .34f);
                            if (i%3 == 1)
                            {
                                float face = Range(-.35f,.35f);
                                Color capTint = Color.white * Range(.90f,1.04f);
                                Spray(bank, Cap, Range(.42f,.64f), Range(.34f,.54f), face, 0, capTint, .06f);
                                Spray(bank, Cap, Range(.40f,.60f), Range(.32f,.50f), face + 1.18f, .08f, capTint * .94f, .05f);
                            }
                            if (high && i%5 == 2)
                            {
                                var small = bank + new Vector3(side*Range(.08f,.22f),0,Range(-.16f,.16f));
                                float face = Range(-.4f,.4f);
                                Spray(small, Cap, Range(.28f,.42f), Range(.24f,.36f), face, 0,
                                    new Color(.96f,.94f,.90f), .05f);
                                Spray(small, Cap, Range(.26f,.38f), Range(.22f,.34f), face + 1.12f, .06f,
                                    new Color(.92f,.90f,.86f), .04f);
                            }
                            if (high && i%4 == 0)
                                Spray(bank, Fern, Range(.7f,1.05f), Range(.5f,.78f), Range(-.5f,.5f), 0,
                                    new Color(.86f,.94f,.80f), .3f);
                        }
                        else if (region == 2)
                        {
                            Spray(verge, Bloom, Range(.48f,.74f), Range(.36f,.58f), Range(-.55f,.55f), 0,
                                i%2 == 0 ? Color.white : new Color(1f,.82f,.9f), .36f);
                            if (i%2 == 0)
                                Spray(bank, Bloom, Range(.56f,.84f), Range(.4f,.62f), Range(-.6f,.6f), 0,
                                    new Color(1f,.9f,.96f), .32f);
                        }
                        else
                        {
                            Spray(verge, Broad, Range(.7f,1.12f), Range(.62f,1.02f), Range(-.45f,.45f),
                                Range(-.18f,.18f), new Color(.90f,.96f,.84f) * Range(.86f,1), .26f);
                            if (i%2 == 0)
                                Spray(bank, Broad, Range(.95f,1.4f), Range(.8f,1.22f), Range(-.5f,.5f),
                                    Range(-.22f,.22f), new Color(.86f,.94f,.80f), .24f);
                        }
                    }
                    for (int i = 0; i < (high ? 54 : 32); i++)
                    {
                        float z = Range(start-1.68f, end);
                        bool bank = i%3 == 0;
                        var p = new Vector3(side * (bank ? Range(2.75f,5.6f) : Range(1.62f,2.49f)),0,z);
                        float r = bank ? Range(.18f,desert ? .72f : .4f) : Range(.04f,.15f);
                        Rock(p,r,bank && !desert && i%2 == 0);
                        if (bank || r > .11f) Contact(p,r*1.66f,r*1.28f);
                    }
                }
            }

            internal Mesh CactusSurface()
            {
                var mesh = new Mesh { name = "Trail • saguaro skin" };
                if (cactusPoints.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(cactusPoints);
                mesh.SetUVs(0, cactusUv);
                mesh.SetColors(cactusColors);
                mesh.SetTriangles(cactusIndices, 0);
                mesh.RecalculateNormals();
                var bounds = mesh.bounds;
                bounds.Expand(.16f);
                mesh.bounds = bounds;
                mesh.UploadMeshData(true);
                return mesh;
            }

            internal Mesh Surface()
            {
                var mesh = new Mesh { name = "Trail • foliage and stone" };
                if (points.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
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
