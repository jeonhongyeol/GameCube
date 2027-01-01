using System;
using System.Collections.Generic;
using System.Numerics;

namespace Taltalk.Core
{
    public enum Landscape { Meadow, Orchard, Railway, Clouds, Creek, Space }

    public sealed class StageMesh
    {
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<int> Triangles = new List<int>();
        public readonly List<uint> Colors = new List<uint>();
        // UV0 stores local wind amplitude, angular speed and phase. Rigid geometry stays zero.
        public readonly List<Vector3> Motion = new List<Vector3>();

        internal void Breeze(int first, Vector3 root, float bend, float speed, bool floating = false)
        {
            float phase = root.X * .83f + root.Z * .47f;
            for (int i = first; i < Vertices.Count; i++)
            {
                float height = floating ? 1 : Math.Max(0, Vertices[i].Y - root.Y);
                Motion[i] = new Vector3(height * bend, speed, phase);
            }
        }

        internal int Vertex(Vector3 position, uint color)
        {
            Vertices.Add(position);
            Motion.Add(Vector3.Zero);
            Colors.Add(color);
            return Vertices.Count - 1;
        }

        internal void Triangle(int a, int b, int c)
        {
            Triangles.Add(a);
            Triangles.Add(b);
            Triangles.Add(c);
        }

        internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, uint lower, uint upper)
        {
            int i = Vertex(a, lower);
            Vertex(b, lower);
            Vertex(c, upper);
            Vertex(d, upper);
            Triangle(i, i + 1, i + 2);
            Triangle(i, i + 2, i + 3);
        }

        internal void Box(Vector3 center, Vector3 half, uint color)
        {
            Vector3 P(float x, float y, float z) => center + half * new Vector3(x, y, z);
            Quad(P(-1,-1,-1), P(-1,1,-1), P(1,1,-1), P(1,-1,-1), color, color);
            Quad(P(1,-1,1), P(1,1,1), P(-1,1,1), P(-1,-1,1), color, color);
            Quad(P(-1,-1,1), P(-1,1,1), P(-1,1,-1), P(-1,-1,-1), color, color);
            Quad(P(1,-1,-1), P(1,1,-1), P(1,1,1), P(1,-1,1), color, color);
            Quad(P(-1,1,-1), P(-1,1,1), P(1,1,1), P(1,1,-1), color, color);
            Quad(P(1,-1,-1), P(1,-1,1), P(-1,-1,1), P(-1,-1,-1), color, color);
        }

        internal void Oval(Vector3 center, Vector3 radius, uint color, int sides = 12, int rings = 6)
        {
            int top = Vertex(center + Vector3.UnitY * radius.Y, color);
            for (int row = 1; row < rings; row++)
            {
                float latitude = MathF.PI * row / rings;
                for (int i = 0; i < sides; i++)
                {
                    float longitude = i * 2 * MathF.PI / sides;
                    Vertex(center + radius * new Vector3(MathF.Sin(latitude) * MathF.Cos(longitude),
                        MathF.Cos(latitude), MathF.Sin(latitude) * MathF.Sin(longitude)), color);
                }
            }
            int bottom = Vertex(center - Vector3.UnitY * radius.Y, color);
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                Triangle(top, top + 1 + next, top + 1 + i);
                for (int row = 0; row < rings - 2; row++)
                {
                    int a = top + 1 + row * sides + i, b = top + 1 + row * sides + next;
                    Triangle(a, b, a + sides);
                    Triangle(b, b + sides, a + sides);
                }
                Triangle(bottom, bottom - sides + i, bottom - sides + next);
            }
        }

        internal void Branch(Vector3 start, Vector3 end, float foot, float tip, uint color, bool closed = false)
        {
            int points = foot >= .15f ? 16 : 8;
            var direction = Vector3.Normalize(end - start);
            var reference = MathF.Abs(direction.Z) < .95f ? Vector3.UnitZ : Vector3.UnitY;
            var x = Vector3.Normalize(Vector3.Cross(reference, direction));
            var y = Vector3.Cross(direction, x);
            int first = Vertices.Count;
            for (int i = 0; i < points; i++)
            {
                float angle = 2 * MathF.PI * i / points;
                var arm = x * MathF.Cos(angle) + y * MathF.Sin(angle);
                Vertex(start + arm * foot, color);
                Vertex(end + arm * tip, color);
            }
            for (int i = 0; i < points; i++)
            {
                int a = first + 2 * i, b = first + 2 * ((i + 1) % points);
                Triangle(a, b, a + 1);
                Triangle(a + 1, b, b + 1);
            }
            if (!closed) return;
            int bottom = Vertex(start, color);
            int top = Vertex(end, color);
            int caps = Vertices.Count;
            for (int i = 0; i < points; i++)
            {
                Vertex(Vertices[first + 2 * i], color);
                Vertex(Vertices[first + 2 * i + 1], color);
            }
            for (int i = 0; i < points; i++)
            {
                int a = caps + 2 * i, b = caps + 2 * ((i + 1) % points);
                Triangle(bottom, b, a);
                Triangle(top, a + 1, b + 1);
            }
        }
    }

    public sealed class LandscapeScene
    {
        public StageMesh Sky { get; } = new StageMesh();
        public StageMesh Land { get; } = new StageMesh();
        public StageMesh Props { get; } = new StageMesh();
        public StageMesh Shadows { get; } = new StageMesh();
        public uint Horizon { get; internal set; }
    }

    public static class StageLandscape
    {
        public const float InteractionDistance = 16;
        public const float FrameHeight = 7.2f;
        public const float GroundLevel = -2.76f;
        public static Vector3 WindmillPivot => new Vector3(9.5f, .67f, 14.28f);

        // Answer blocks sit ahead of the terrain while retaining their UI projection.
        public const float ChoiceBlockDepth = -12f;
        public const float LetterTrayDepth = -11.3f;
        // Keep the companion and its pedestal well ahead of railway tracks, counting tables and foreground props.
        public const float CompanionDepth = -4.2f;

        public static Vector3 PlaceAtDepth(Vector2 anchor, Vector3 camera, float depth, out float scale)
        {
            scale = (depth - camera.Z) / InteractionDistance;
            return new Vector3(camera.X + (anchor.X - camera.X) * scale,
                camera.Y + (anchor.Y - camera.Y) * scale, depth);
        }

        public static Vector3 PlaceChoiceBlock(Vector2 anchor, Vector3 camera, float lift, out float scale) =>
            PlaceAtDepth(anchor, camera, ChoiceBlockDepth - .2f * lift, out scale);

        // The reward meets the raised paw at the apex of the companion's jump.
        public const float CatchTime = .545f;
        public static Vector3 RewardArc(Vector3 origin, Vector3 hand, float time)
        {
            float t = Math.Clamp(time / CatchTime, 0f, 1f);
            float arch = 4f * t * (1f - t);
            return Vector3.Lerp(origin, hand, t * t * (3f - 2f * t)) + new Vector3(0, .86f, -1.15f) * arch;
        }

        public static Vector4 NearPlane(Vector4 window, Vector2 lateralCameraOffset, float nearDistance)
        {
            float scale = nearDistance / InteractionDistance;
            return (window - new Vector4(lateralCameraOffset.X, lateralCameraOffset.X,
                lateralCameraOffset.Y, lateralCameraOffset.Y)) * scale;
        }

        public static LandscapeScene Build(Landscape kind, float aspect = 16f / 9)
        {
            var scene = new LandscapeScene();
            bool night = kind == Landscape.Meadow || kind == Landscape.Space;
            bool clouds = kind == Landscape.Clouds;
            uint top = kind switch
            {
                Landscape.Meadow => 0x23395D, Landscape.Space => 0x221C50, Landscape.Clouds => 0x62BDE9, _ => 0x63B9E4
            };
            uint middle = kind switch
            {
                Landscape.Meadow => 0x586293, Landscape.Space => 0x4C3974, Landscape.Clouds => 0x9FDDF3, _ => 0xA7DCEA
            };
            scene.Horizon = kind switch
            {
                Landscape.Meadow => 0xD39D90, Landscape.Space => 0xA070A4, Landscape.Clouds => 0xE0EDF9, _ => 0xE3F2D2
            };
            SkyBand(scene.Sky, -36, -2, scene.Horizon, scene.Horizon);
            SkyBand(scene.Sky, -2, 8, scene.Horizon, middle);
            SkyBand(scene.Sky, 8, 26, middle, top);
            SkyBand(scene.Sky, 26, 40, top, top);

            var random = new Random(913 + (int)kind * 119);
            Ground(scene.Land, kind, random);
            if (night)
            {
                for (int i = 0; i < 26; i++)
                    scene.Sky.Oval(new Vector3(Next(random, -31, 31), Next(random, 2, 18), 49 + i % 4),
                        new Vector3(.06f + i % 3 * .023f), i % 5 == 0 ? 0xFFE4A2u : 0xA6B4D4u, 6, 4);
                scene.Sky.Oval(new Vector3(13, 8.2f, 42), kind == Landscape.Space ? new Vector3(3.1f, 2.5f, 1.5f) : new Vector3(1.6f),
                    kind == Landscape.Space ? 0xEBD08Cu : 0xFFF0C0u, 24, 10);
            }
            else
            {
                Cloud(scene.Land, new Vector3(-12, 4.8f, 31), 2.35f, clouds);
                Cloud(scene.Land, new Vector3(12, 5.2f, 36), 2.8f, clouds);
                Cloud(scene.Land, new Vector3(2, 7.1f, 35), 1.4f, clouds);
            }

            if (kind == Landscape.Space) SpaceProps(scene.Props);
            else if (clouds) CloudProps(scene.Props);
            else
            {
                Hills(scene.Land, night);
                Trees(scene.Props, scene.Shadows, kind, aspect);
                GardenEdge(scene.Props, night, random);
                MeadowGrass(scene.Props, night, random);
                if (kind == Landscape.Meadow || kind == Landscape.Orchard)
                    Trail(scene.Land, night);
                if (kind == Landscape.Meadow)
                {
                    Cottage(scene.Props);
                    LanternArch(scene.Props);
                    Mushrooms(scene.Props, aspect);
                }
                if (kind == Landscape.Orchard) Fence(scene.Props);
                if (kind == Landscape.Railway)
                {
                    Rails(scene.Props);
                    Shadow(scene.Shadows, 0, .36f, MathF.Max(8f, aspect * 4), 1.8f, 94);
                    Mill(scene.Props);
                }
                if (kind == Landscape.Creek) Creek(scene.Props);
            }
            return scene;
        }

        private static void SkyBand(StageMesh mesh, float bottom, float top, uint lowColor, uint highColor)
            => mesh.Quad(new Vector3(54, bottom, 54), new Vector3(-54, bottom, 54),
                new Vector3(-54, top, 54), new Vector3(54, top, 54), lowColor, highColor);

        private static void Ground(StageMesh mesh, Landscape kind, Random random)
        {
            const int rows = 22, columns = 24;
            int start = mesh.Vertices.Count;
            for (int z = 0; z <= rows; z++)
            for (int x = 0; x <= columns; x++)
            {
                float width = -35 + x * (70f / columns), distance = -8 + z * (58f / rows);
                uint color = kind switch
                {
                    Landscape.Meadow => 0x79984F, Landscape.Space => 0x7287B1,
                    Landscape.Clouds => 0xC7E2EA, Landscape.Creek => 0x9BAE59, _ => 0xA7BF67
                };
                mesh.Vertex(new Vector3(width, Ground(width, distance), distance), Tint(color, Next(random, .97f, 1.03f)));
                int i = start + z * (columns + 1) + x;
                if (z == 0 || x == 0) continue;
                mesh.Triangle(i - columns - 2, i - 1, i - columns - 1);
                mesh.Triangle(i - 1, i, i - columns - 1);
            }
        }

        public static float Ground(float x, float z) => GroundLevel + (z < 3 ? 0 :
            .12f * MathF.Sin(x * .39f + z * .22f) * MathF.Sin(z * .41f));

        public static float TrailCenter(float z)
        {
            float fraction = Math.Clamp((z + 4) / 25, 0, 1);
            return 4.7f - 4.3f * fraction + 1.45f * MathF.Sin(fraction * 2 * MathF.PI);
        }

        private static void Trail(StageMesh mesh, bool night)
        {
            uint earth = night ? 0xA29B63u : 0xE6C57Eu;
            const int segments = 24;
            int start = mesh.Vertices.Count;
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float z = -4 + 25*t;
                float x = TrailCenter(z);
                float width = .82f + .53f * (1-t);
                foreach (float offset in new[] { -width,0,width })
                {
                    float side = x + offset;
                    mesh.Vertex(new Vector3(side, Ground(side,z)+.034f, z), offset==0 ? earth : Tint(earth,.92f));
                }
                if (i == 0) continue;
                for (int j = 0; j < 2; j++)
                {
                    int a = start+(i-1)*3+j;
                    mesh.Triangle(a, a+3, a+1);
                    mesh.Triangle(a+1, a+3, a+4);
                }
            }
        }

        private static void Hills(StageMesh mesh, bool night)
        {
            for (int i = 0; i < 7; i++)
            {
                float z = 20 + i * 2.7f;
                mesh.Oval(new Vector3((i - 3) * 8.1f, -4.35f - i % 2 * .46f, z),
                    new Vector3(10.3f, 4.8f + i % 3 * .63f, 6.4f),
                    night ? Tint(0x557366, .80f + i * .052f) : Tint(0x85A967, .9f + i * .032f), 24, 11);
            }
        }

        private static void Cloud(StageMesh mesh, Vector3 p, float scale, bool clouds)
        {
            int start = mesh.Vertices.Count;
            uint tint = clouds ? 0xF4FCFFu : 0xEEF8F2u;
            mesh.Oval(p, new Vector3(1.65f, .46f, .61f) * scale, tint, 32, 16);
            mesh.Oval(p + new Vector3(-.56f,.20f,.07f)*scale, new Vector3(.8f,.58f,.58f)*scale, tint, 24, 12);
            mesh.Oval(p + new Vector3(.38f,.30f,.02f)*scale, new Vector3(.84f,.72f,.63f)*scale, tint, 24, 12);
            mesh.Breeze(start, p, .49f * scale, .12f, true);
        }

        private static void Trees(StageMesh mesh, StageMesh shadows, Landscape kind, float aspect)
        {
            bool night = kind == Landscape.Meadow, fruit = kind == Landscape.Orchard;
            for (int i = 0; i < 12; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                float z = (i < 2 ? 1.9f : 5.7f + i * 1.35f);
                float x = side * (aspect * (i < 2 ? 3.30f : 2.12f) * (1 + z / InteractionDistance) + (i < 2 ? .1f : i % 4 * .91f));
                float h = i < 2 ? 5.4f : 2.7f + i % 3 * .53f;
                float width = i < 2 ? 1.64f : 1.12f + i % 3 * .14f;
                var basePoint = new Vector3(x, Ground(x, z), z);
                if (i >= 2 && (i % 5 == 2 || i % 5 == 4))
                    Fir(mesh, basePoint, h * 1.18f, width, night);
                else
                    Tree(mesh, basePoint, h, width, night, fruit && (i % 3 != 0), foreground: i < 2);
                Shadow(shadows, x + width*.52f, z+width*.81f, width*1.58f, width*1.93f, night ? 75 : 104);
            }
        }

        private static void Shadow(StageMesh mesh, float x, float z, float width, float length, int opacity)
        {
            const int parts = 20;
            int center = mesh.Vertex(new Vector3(x, Ground(x,z)+.062f,z), (uint)opacity<<16);
            for (int ring = 1; ring <= 2; ring++)
            for (int i = 0; i < parts; i++)
            {
                float angle = i*2*MathF.PI/parts;
                float extent = ring == 1 ? .51f : 1;
                float px = x+MathF.Cos(angle)*width*extent;
                float pz = z+MathF.Sin(angle)*length*extent;
                mesh.Vertex(new Vector3(px,Ground(px,pz)+.062f,pz),ring==1 ? (uint)(opacity*.64f)<<16 : 0u);
            }
            for (int i=0;i<parts;i++)
            {
                int a=center+1+i, b=center+1+(i+1)%parts;
                mesh.Triangle(center,b,a);
                mesh.Triangle(b,a+parts,a);
                mesh.Triangle(b,b+parts,a+parts);
            }
        }

        private static void Fir(StageMesh mesh, Vector3 foot, float height, float width, bool night)
        {
            mesh.Branch(foot, foot + Vector3.UnitY * height * .70f, width * .17f, width * .08f, 0x876549);
            // Rounded skirt, shoulder, and taper of each overlapping bough.
            ReadOnlySpan<float> widths = stackalloc float[] { .78f, .94f, 1, .96f, .73f, .42f, .13f };
            ReadOnlySpan<float> levels = stackalloc float[] { -.03f, -.02f, .015f, .067f, .165f, .262f, .367f };
            for (int layer = 0; layer < 3; layer++)
            {
                float radius = width * (1.12f - .24f * layer);
                var baseRing = foot + Vector3.UnitY * height * (.23f + .205f * layer);
                uint tint = Tint(night ? 0x376558u : 0x55935Cu, 1 + layer * .09f);
                const int sides = 20;
                int first = mesh.Vertices.Count;
                for (int ring = 0; ring < widths.Length; ring++)
                for (int i = 0; i < sides; i++)
                {
                    float angle = i * 2 * MathF.PI / sides + layer * .28f;
                    float scallop = .92f + .08f * MathF.Cos(angle * 5);
                    float r = radius * scallop * widths[ring];
                    float y = height * levels[ring];
                    mesh.Vertex(baseRing + new Vector3(r * MathF.Cos(angle), y, r * MathF.Sin(angle)),
                        Tint(tint, .74f + .42f * MathF.Sqrt(ring / (float)(widths.Length - 1))));
                }
                int tip = mesh.Vertex(baseRing + Vector3.UnitY * height * .43f, Tint(tint, 1.18f));
                int underside = mesh.Vertex(baseRing, Tint(tint, .62f));
                for (int i = 0; i < sides; i++)
                {
                    int a = first + i, b = first + (i + 1) % sides;
                    mesh.Triangle(underside, a, b);
                    for (int ring = 0; ring < widths.Length - 1; ring++, a += sides, b += sides)
                    {
                        mesh.Triangle(a, a + sides, b);
                        mesh.Triangle(b, a + sides, b + sides);
                    }
                    mesh.Triangle(a, tip, b);
                }
            }
        }

        private static void MeadowGrass(StageMesh mesh, bool night, Random random)
        {
            for (int clump = 0; clump < 88; clump++)
            {
                float side = clump % 2 == 0 ? -1 : 1;
                float x = side * Next(random, 3.3f, 15);
                float z = Next(random, -3.4f, 16);
                var root = new Vector3(x, Ground(x,z) + .015f, z);
                uint color = night ? 0x779951u : 0xA0BE57u;
                for (int blade = 0; blade < 5; blade++)
                {
                    float lean = Next(random, -.23f, .23f);
                    float h = Next(random, .17f, .49f);
                    var basePoint = root + new Vector3(lean * .62f, 0, Next(random, -.12f, .12f));
                    int left = mesh.Vertex(basePoint - Vector3.UnitX * .055f, Tint(color,.62f));
                    int fold = mesh.Vertex(basePoint + new Vector3(lean * .18f,h * .38f,-.046f), color);
                    int right = mesh.Vertex(basePoint + Vector3.UnitX * .055f, Tint(color,.82f));
                    int tip = mesh.Vertex(basePoint + new Vector3(lean,h,.04f), Tint(color,1.21f));
                    mesh.Triangle(left, tip, fold);
                    mesh.Triangle(fold, tip, right);
                    mesh.Breeze(left, basePoint, .22f, 2.4f + .13f * blade);
                }
            }
        }

        private static void Tree(StageMesh mesh, Vector3 bottom, float height, float width, bool night, bool fruit, bool foreground)
        {
            int start = mesh.Vertices.Count;
            uint wood = night ? 0x5E4D46u : 0x967049u;
            uint leaves = night ? 0x477455u : 0x80AC45u;
            mesh.Oval(bottom + new Vector3(.07f, height*.39f, 0), new Vector3(width*.23f,height*.43f,width*.25f), wood, foreground ? 20 : 12, foreground ? 12 : 7);
            mesh.Branch(bottom + new Vector3(0,height*.43f,.02f), bottom+new Vector3(-width*.64f,height*.78f,.15f),
                width*.13f,width*.052f,wood);
            mesh.Branch(bottom + new Vector3(.08f,height*.51f,0), bottom+new Vector3(width*.64f,height*.84f,.34f),
                width*.12f,width*.045f,wood);
            for (int i = 0; i < 5; i++)
            {
                float angle = i * 2 * MathF.PI / 5;
                var offset = new Vector3(MathF.Cos(angle)*width*.55f, height*(.76f+i%3*.05f), MathF.Sin(angle)*width*.45f);
                mesh.Oval(bottom+offset, new Vector3(width*.74f,height*.23f,width*.62f),
                    Tint(leaves,.86f+i*.062f), foreground ? 20 : 12, foreground ? 10 : 7);
                // Raised leaf pairs follow the outside of each canopy lobe.
                var outward = new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle));
                var tangent = new Vector3(-outward.Z, 0, outward.X);
                for (int pair = 0; pair < 3; pair++)
                {
                    var spray = bottom + offset + outward * width * .57f
                        + tangent * width * ((pair - 1) * .24f) + Vector3.UnitY * height * (.045f + (pair % 2) * .046f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var axis = tangent * side + Vector3.UnitY * .82f + outward * .48f;
                        Leaf(mesh, spray, axis * width * .23f, outward, Tint(leaves, 1.15f + pair * .055f));
                    }
                }
                if (fruit && i < 4)
                    mesh.Oval(bottom+offset+new Vector3(0,-height*.17f,-width*.49f),
                        new Vector3(width*.11f,height*.037f,width*.11f), 0xDD5546, 8, 5);
            }
            mesh.Oval(bottom + Vector3.UnitY * (height*.95f), new Vector3(width*.67f,height*.23f,width*.61f),
                Tint(leaves,1.15f), foreground ? 20 : 12, foreground ? 10 : 7);
            mesh.Breeze(start, bottom, .033f, 1.15f);
        }

        private static void Leaf(StageMesh mesh, Vector3 root, Vector3 axis, Vector3 facing, uint color)
        {
            var cross = Vector3.Normalize(Vector3.Cross(facing, axis)) * axis.Length() * .23f;
            var center = root + axis * .46f;
            int baseVertex = mesh.Vertex(root, Tint(color,.8f));
            int left = mesh.Vertex(center - cross, color);
            int ridge = mesh.Vertex(center + facing * axis.Length() * .11f, Tint(color,1.1f));
            int right = mesh.Vertex(center + cross, Tint(color,.86f));
            int tip = mesh.Vertex(root + axis, color);
            mesh.Triangle(baseVertex, left, ridge);
            mesh.Triangle(left, tip, ridge);
            mesh.Triangle(ridge, tip, right);
            mesh.Triangle(baseVertex, ridge, right);
        }

        private static void GardenEdge(StageMesh mesh, bool night, Random random)
        {
            for (int i = 0; i < 32; i++)
            {
                float side = i % 2 == 0 ? -1 : 1;
                float x = side * Next(random, 3.8f, 11);
                float z = Next(random, -.6f, 15);
                float s = Next(random, .12f, .36f);
                mesh.Oval(new Vector3(x, GroundLevel+.09f, z), new Vector3(s*1.45f,s*.65f,s), night ? 0x566C68u : 0x9C9D78u, 8, 4);
                if (i % 3 != 0)
                {
                    var stem = new Vector3(x+.12f,Ground(x+.12f,z),z);
                    Flower(mesh, stem, s, i % 2 == 0 ? 0xFFF0C9u : 0xF3A8B6u);
                    if (i % 4 == 0) Flower(mesh, stem + new Vector3(s * 1.2f, 0, -s * .44f), s * .74f, 0xE5CEF3);
                }
            }
        }

        private static void Flower(StageMesh mesh, Vector3 stem, float size, uint petals)
        {
            int start = mesh.Vertices.Count;
            var top = stem + new Vector3(size * .19f, size * 1.48f, 0);
            mesh.Branch(stem,top,size*.10f,size*.065f,0x668D4F);
            mesh.Oval(stem+new Vector3(-size*.17f,size*.61f,0),new Vector3(size*.33f,size*.13f,size*.19f),0x7BA654,8,4);
            mesh.Oval(top,new Vector3(size*.21f,size*.13f,size*.21f),0xFFCE67,8,4);
            for (int i=0;i<5;i++)
            {
                float angle=i*2*MathF.PI/5;
                var offset=new Vector3(MathF.Cos(angle),-.14f,MathF.Sin(angle))*size*.36f;
                mesh.Oval(top+offset,new Vector3(size*.245f,size*.075f,size*.245f),petals,8,4);
            }
            mesh.Breeze(start, stem, .15f, 2.1f);
        }

        private static void Mushrooms(StageMesh mesh, float aspect)
        {
            for (int i=0;i<4;i++)
            {
                float side=i<2 ? -1f : 1f;
                float z=-2.15f + i%2*.76f;
                float edge=3.6f*aspect*(1+z/InteractionDistance);
                float x=side*(edge*(i%2==0 ? .94f : 1.02f));
                float size=i%2==0 ? .81f : .48f;
                var baseOfMushroom=new Vector3(x,Ground(x,z),z);
                int start = mesh.Vertices.Count;
                mesh.Oval(baseOfMushroom+Vector3.UnitY*(size*.45f),new Vector3(.18f,.48f,.19f)*size,0xD7BD9F,12,6);
                var cap=baseOfMushroom+Vector3.UnitY*(size*.93f);
                mesh.Oval(cap,new Vector3(.60f,.23f,.48f)*size,0x96635C,14,7);
                mesh.Oval(cap+Vector3.UnitY*(size*.15f),new Vector3(.58f,.38f,.47f)*size,0xDC7965,14,7);
                for (int spot=0;spot<4;spot++)
                {
                    float angle=(.23f+spot*.67f)*MathF.PI;
                    var offset=new Vector3(MathF.Cos(angle)*.34f,.398f,MathF.Sin(angle)*.26f)*size;
                    mesh.Oval(cap+offset,new Vector3(.071f,.035f,.065f)*size,0xFDE7AE,8,5);
                }
                mesh.Breeze(start, baseOfMushroom, .052f, 1.65f);
            }
        }

        private static void Rails(StageMesh mesh)
        {
            for (int i = -17; i <= 17; i++)
                mesh.Box(new Vector3(i*.51f,-1.31f,.02f), new Vector3(.105f,.064f,.89f), i%3==0 ? 0xB18052u : 0x9E7149u);
            mesh.Box(new Vector3(0,-1.48f,.06f),new Vector3(9.1f,.11f,.87f),0xA2917C);
            foreach (float z in new[] { -.56f, .60f })
                mesh.Box(new Vector3(0,-1.21f,z),new Vector3(9.3f,.046f,.057f),0xC6D1D5);
            foreach (float x in new[] { -7.3f,-3.6f,0f,3.6f,7.3f })
            {
                mesh.Box(new Vector3(x,-1.65f,.08f),new Vector3(.33f,.10f,.82f),0xA9784B);
                foreach (float z in new[] { -.46f,.62f })
                {
                    mesh.Box(new Vector3(x,-2.21f,z),new Vector3(.112f,.58f,.128f),0x997153);
                    mesh.Box(new Vector3(x,-2.70f,z),new Vector3(.22f,.09f,.22f),0xA59A7E);
                    mesh.Branch(new Vector3(x,-2.37f,z),new Vector3(x+.6f,-1.60f,z),.074f,.074f,0xB68D66);
                    mesh.Branch(new Vector3(x,-2.37f,z),new Vector3(x-.6f,-1.60f,z),.074f,.074f,0xAA805B);
                }
            }
        }

        private static void Cottage(StageMesh mesh)
        {
            var p = new Vector3(8.25f, GroundLevel, 15);
            mesh.Box(p + new Vector3(0,1.36f,0),new Vector3(1.37f,1.36f,.85f),0xAB886B);
            uint roof=0x744958;
            Vector3 R(float x,float y,float z) => p+new Vector3(x,y,z);
            mesh.Quad(R(0,3.82f,-1.17f),R(-1.66f,2.51f,-1.17f),R(-1.66f,2.51f,1.12f),R(0,3.82f,1.12f),roof,roof);
            mesh.Quad(R(1.66f,2.51f,-1.17f),R(0,3.82f,-1.17f),R(0,3.82f,1.12f),R(1.66f,2.51f,1.12f),roof,roof);
            int a=mesh.Vertex(R(-1.52f,2.48f,-.92f),0x927465);
            int b=mesh.Vertex(R(0,3.76f,-.92f),0x927465);
            int c=mesh.Vertex(R(1.52f,2.48f,-.92f),0x927465);
            mesh.Triangle(a,b,c);
            mesh.Box(p+new Vector3(.8f,3.22f,.29f),new Vector3(.21f,.74f,.22f),0x9D7970);
            mesh.Box(p+new Vector3(0,.72f,-.92f),new Vector3(.36f,.72f,.074f),0x654E4E);
            foreach (float x in new[] { -.79f,.79f })
            {
                mesh.Box(p+new Vector3(x,1.65f,-.85f),new Vector3(.31f,.36f,.093f),0x815C4B);
                mesh.Box(p+new Vector3(x,1.65f,-.951f),new Vector3(.21f,.26f,.047f),0xFFE29F);
                mesh.Box(p+new Vector3(x,1.65f,-1.01f),new Vector3(.023f,.26f,.025f),0x856341);
            }
        }

        private static void Mill(StageMesh mesh)
        {
            var center = WindmillPivot;
            float z = center.Z+.66f;
            var foot = new Vector3(center.X,Ground(center.X,z),z);
            var top = new Vector3(center.X,1.13f,z);
            mesh.Branch(foot,top,.82f,.48f,0xEAD1A2);
            mesh.Oval(top+Vector3.UnitY*.23f, new Vector3(.64f,.47f,.62f),0xCE765B,12,7);
            mesh.Box(foot+new Vector3(0,.57f,-.67f),new Vector3(.28f,.57f,.08f),0xA48058);
            mesh.Box(foot+new Vector3(0,.64f,-.75f),new Vector3(.17f,.40f,.05f),0xAB8857);
        }

        private static void LanternArch(StageMesh mesh)
        {
            const int parts = 13;
            var center = new Vector3(-5.6f, .68f, 13);
            var left = center - Vector3.UnitX * 1.42f;
            var right = center + Vector3.UnitX * 1.42f;
            uint bark = 0x94705A;
            mesh.Branch(new Vector3(left.X, GroundLevel,left.Z),left,.23f,.17f,bark);
            mesh.Branch(new Vector3(right.X, GroundLevel,right.Z),right,.23f,.17f,bark);
            var last = right;
            for (int i=1;i<=parts;i++)
            {
                float angle=i*MathF.PI/parts;
                var next=center+new Vector3(1.42f*MathF.Cos(angle),1.38f*MathF.Sin(angle),0);
                mesh.Branch(last,next,.17f,.17f,bark);
                mesh.Oval(next,new Vector3(.18f),bark,8,5);
                if (i % 2 == 0)
                    mesh.Oval(next+new Vector3(.1f,.16f,-.03f),new Vector3(.26f,.15f,.15f),0x709264,8,5);
                last=next;
            }
            foreach (float x in new[] { left.X, right.X })
            {
                var lamp = new Vector3(x,-.02f,12.62f);
                mesh.Box(lamp,new Vector3(.154f,.23f,.11f),0xFBDA8D);
                mesh.Box(lamp+Vector3.UnitY*.257f,new Vector3(.22f,.065f,.17f),0x7F6654);
                mesh.Box(lamp-Vector3.UnitY*.257f,new Vector3(.186f,.044f,.15f),0x7F6654);
            }
        }

        private static void Fence(StageMesh mesh)
        {
            for (int side = -1; side <= 1; side += 2)
            for (int i=0;i<5;i++)
            {
                float x=side*(5.6f+i*1.18f), z=7.5f+i*.62f;
                float y=Ground(x,z);
                mesh.Box(new Vector3(x,y+.63f,z),new Vector3(.10f,.64f,.10f),0xCBAC79);
                mesh.Oval(new Vector3(x,y+1.30f,z),new Vector3(.13f,.17f,.13f),0xE4C797,8,4);
                if (i==4) continue;
                foreach (float rail in new[] { .36f,.86f })
                    mesh.Branch(new Vector3(x,y+rail,z),new Vector3(x+side*1.18f,y+rail,z+.62f),.066f,.066f,0xD9BD88, closed: true);
            }
        }

        private static void Creek(StageMesh mesh)
        {
            var a = new Vector3(-18,GroundLevel+.15f,6);
            var b = new Vector3(18,GroundLevel+.15f,15);
            mesh.Quad(a, a+new Vector3(0,0,3), b+new Vector3(0,0,3), b, 0x5DAEB3, 0x8DD0CA);
            for (int i = 0; i < 16; i++)
            {
                float t=i/15f;
                var p=Vector3.Lerp(a,b,t);
                int start = mesh.Vertices.Count;
                mesh.Oval(p + new Vector3(0,.018f,1.2f+i%3*.4f),new Vector3(.53f,.025f,.12f),0xB7E4D4,8,4);
                mesh.Breeze(start, p, .39f, 1.1f, true);
            }
            var crossing = new Vector3(6.35f, GroundLevel, 12.1f);
            for (int i=0;i<13;i++)
            {
                float height = .27f+.50f*MathF.Sin(i*MathF.PI/12);
                var step = crossing+new Vector3(0,height,i*.307f);
                mesh.Box(step,new Vector3(.87f,.079f,.159f),i%2==0 ? 0xBE905Bu : 0xC79B63u);
                if (i%3!=0) continue;
                foreach (float side in new[] { -.89f,.89f })
                    mesh.Box(step+new Vector3(side,.45f,0),new Vector3(.075f,.46f,.075f),0xAE8253);
            }
            foreach (float side in new[] { -.89f,.89f })
            {
                Vector3 start = crossing+new Vector3(side,1.11f,0), end=start+new Vector3(0,0,3.684f);
                Vector3 peak=crossing+new Vector3(side,1.61f,1.842f);
                mesh.Branch(start,peak,.067f,.067f,0xC49663, closed: true);
                mesh.Branch(peak,end,.067f,.067f,0xC49663, closed: true);
            }
        }

        private static void CloudProps(StageMesh mesh)
        {
            for (int i=0;i<5;i++)
            {
                float z = 8+i*3.7f;
                float x = (i%2==0?-1:1)*(5.4f+i*.87f);
                Cloud(mesh, new Vector3(x,-1.65f+i%3*.8f,z), 1.75f+i%3*.25f, true);
            }
            uint[] ribbons = { 0xEFA8B4, 0xF3BD9D, 0xF3DC9D, 0xAFD6A8, 0x91C9E1 };
            for (int band = 0; band < ribbons.Length; band++)
            for (int i=0;i<26;i++)
            {
                float from=i*MathF.PI/26, to=(i+1)*MathF.PI/26;
                float r=4.63f-band*.23f;
                Vector3 Point(float angle,float radius) => new Vector3(-3.8f+MathF.Cos(angle)*radius,-1.3f+MathF.Sin(angle)*radius,12.9f+band*.025f);
                uint color=ribbons[band];
                mesh.Quad(Point(to,r),Point(from,r),Point(from,r-.235f),Point(to,r-.235f),color,color);
            }
        }

        private static void SpaceProps(StageMesh mesh)
        {
            for (int i=0;i<10;i++)
            {
                float x=(i%2==0?-1:1)*(4.9f+i*.8f);
                float z=3+i*1.8f;
                mesh.Oval(new Vector3(x,GroundLevel+.35f,z),new Vector3(.68f+i%3*.14f,.43f+i%3*.25f,.63f),
                    i%3==0 ? 0x929DDBu : 0xAAA5CEu, 10, 6);
            }
        }

        private static float Next(Random random, float min, float max) => min+(float)random.NextDouble()*(max-min);

        private static uint Tint(uint rgb, float gain)
        {
            uint Channel(uint value) => (uint)Math.Clamp((int)(value * gain),0,255);
            return Channel((rgb>>16)&255)<<16 | Channel((rgb>>8)&255)<<8 | Channel(rgb&255);
        }
    }
}
