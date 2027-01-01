using System.Collections.Generic;
using Taltalk.Core;
using UnityEngine;

namespace Taltalk
{
    internal sealed class LandscapeMeshes
    {
        internal sealed class Region
        {
            internal Mesh Sky, Land, Props, Shadows;
            internal Color32 Horizon;
            internal List<(System.Numerics.Vector3 Root, float Scale)> Oaks;
        }

        private readonly Dictionary<(Landscape Kind, int Width), Region> regions =
            new Dictionary<(Landscape Kind, int Width), Region>();

        internal Region For(Landscape kind, float aspect)
        {
            int width = Mathf.Clamp(Mathf.RoundToInt(aspect * 4), 5, 10);
            if (regions.TryGetValue((kind, width), out var existing)) return existing;
            var scenery = StageLandscape.Build(kind, width / 4f);
            var region = new Region
            {
                Sky = Import("Sky and distant light", scenery.Sky),
                Oaks = scenery.Oaks,
                Land = Import("Ground and distant hills", scenery.Land),
                Props = Import("Foreground trees and structures", scenery.Props),
                Shadows = scenery.Shadows.Vertices.Count > 0 ? Import("Ground shadow mesh", scenery.Shadows, shadows: true) : null,
                Horizon = ColorOf(scenery.Horizon)
            };
            regions.Add((kind, width), region);
            return region;
        }

        internal void Release()
        {
            foreach (var region in regions.Values)
            {
                Object.Destroy(region.Sky);
                Object.Destroy(region.Land);
                Object.Destroy(region.Props);
                if (region.Shadows != null) Object.Destroy(region.Shadows);
            }
            regions.Clear();
        }

        private static Mesh Import(string name, StageMesh data, bool shadows = false)
        {
            var positions = new Vector3[data.Vertices.Count];
            var colors = new Color32[data.Colors.Count];
            bool linear = !shadows && QualitySettings.activeColorSpace == ColorSpace.Linear;
            for (int i = 0; i < positions.Length; i++)
            {
                var vertex = data.Vertices[i];
                positions[i] = new Vector3(vertex.X, vertex.Y, vertex.Z);
                Color tint = ColorOf(data.Colors[i]);
                colors[i] = linear ? tint.linear : tint;
            }
            var mesh = new Mesh { name = name, vertices = positions, colors32 = colors };
            if (!shadows && data.Motion.Exists(m => m.X != 0))
            {
                var motion = new List<Vector3>(positions.Length);
                foreach (var m in data.Motion) motion.Add(new Vector3(m.X, m.Y, m.Z));
                mesh.SetUVs(0, motion);
            }
            mesh.SetTriangles(data.Triangles, 0);
            var bounds = mesh.bounds;
            bounds.Expand(new Vector3(3, 0, 0));
            mesh.bounds = bounds;
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            return mesh;
        }

        private static Color32 ColorOf(uint rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }

    internal sealed partial class ToyStage
    {
        private const float CameraDistance = StageLandscape.InteractionDistance;
        private LandscapeMeshes landscapes;
        private Landscape landscape;
        private MeshFilter skyShape, landShape, propShape, shadowShape;
        private MeshFilter oakShape;
        private LandscapeMeshes.Region oakRegion;
        private Transform millRotor;
        private Material groundPaint, skyPaint, shadowPaint;
        private float landscapeTime;
        private bool landscapeMotion;
        private Rect canvasSize, designSize, canvasSafeArea;
        private Vector4 sceneryWindow = new Vector4(-6.4f, 6.4f, -3.6f, 3.6f);

        // Use the procedural sky and ground only when the regional backdrop is missing.
        internal void BuildLandscape(string theme, LandscapeMeshes assets, bool animate, bool illustrated)
        {
            landscape = theme switch
            {
                "OrchardClean" => Landscape.Orchard,
                "RailwayMeadow" => Landscape.Railway,
                "WritingGarden" => Landscape.Clouds,
                "CreekClean" => Landscape.Creek,
                "SpaceClean" => Landscape.Space,
                _ => Landscape.Meadow
            };
            landscapes = assets;
            landscapeMotion = animate;
            stageCamera.orthographic = false;
            stageCamera.farClipPlane = 86;
            var worldShader = illustrated ? null : Resources.Load<Shader>("Taltalk/StageLandscape");
            if (worldShader != null && worldShader.isSupported) BuildScenery(worldShader);
            requestedSize = default;
            Resize();
        }

        private void BuildScenery(Shader worldShader)
        {
            groundPaint = new Material(worldShader);
            NatureLight(groundPaint);
            bool outdoor = landscape != Landscape.Space && landscape != Landscape.Clouds;
            groundPaint.SetFloat("_Outdoor", outdoor ? 1 : 0);
            if (outdoor)
                groundPaint.SetTexture("_Ground", Resources.Load<Texture2D>("Taltalk/TrailMoss"));
            groundPaint.SetFloat("_Night", landscape == Landscape.Meadow ? 1 : 0);
            skyPaint = new Material(worldShader);
            skyPaint.SetFloat("_Sky", 1);
            string vista = landscape switch
            {
                Landscape.Meadow => "MoonHollow", Landscape.Orchard => "HoneyVale",
                Landscape.Railway => "TrailVista2", Landscape.Space => "StarHarbor",
                Landscape.Clouds => "SkyTerrace", _ => "WillowCreek"
            };
            skyPaint.SetTexture("_Environment", Resources.Load<Texture2D>("Taltalk/" + vista));
            var root = new GameObject("Interactive 3D landscape").transform;
            root.SetParent(world.transform, false);
            skyShape = RenderRegion(root, "3D sky", skyPaint);
            landShape = RenderRegion(root, "3D terrain", groundPaint);
            propShape = RenderRegion(root, "3D landscape props", groundPaint);
            if (outdoor)
            {
                var foliage = Resources.Load<Shader>("Taltalk/TrailBotany");
                if (foliage && foliage.isSupported)
                {
                    botanyPaint = new Material(foliage) { mainTexture = Resources.Load<Texture2D>("Taltalk/TrailFoliage") };
                    oakShape = RenderRegion(root, "Oak canopy", botanyPaint);
                }
                shadowPaint = new Material(worldShader) { renderQueue = 2990 };
                shadowPaint.SetFloat("_GroundShadow", 1);
                shadowPaint.SetFloat("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                shadowPaint.SetFloat("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                shadowPaint.SetFloat("_DepthWrite", 0);
                shadowShape = RenderRegion(root, "3D ground shadows", shadowPaint);
            }
            if (landscape == Landscape.Railway) BuildRotor(root);
        }

        private MeshFilter RenderRegion(Transform root, string title, Material paint)
        {
            var part = Model(new Toy { Root = root }, title, null, Color.white);
            part.GetComponent<MeshRenderer>().sharedMaterial = paint;
            return part.GetComponent<MeshFilter>();
        }

        private void BuildRotor(Transform root)
        {
            var pivot = StageLandscape.WindmillPivot;
            millRotor = Joint("Turning windmill sails", root, new Vector3(pivot.X, pivot.Y, pivot.Z));
            var axle = new Toy { Root = millRotor };
            var tan = new Color32(245, 222, 173, 255);
            var oak = new Color32(172, 124, 78, 255);
            for (int i = 0; i < 4; i++)
            {
                var arm = Joint("Sail", millRotor, Vector3.zero);
                arm.localRotation = Quaternion.Euler(0, 0, 45 + 90 * i);
                var sail = new Toy { Root = arm };
                Piece(sail, PrimitiveType.Cube, 0, .62f, 0, .10f,1.25f,.096f, oak);
                Piece(sail, PrimitiveType.Cube, .10f,.85f,-.03f, .31f,.71f,.074f, tan);
                Piece(sail, PrimitiveType.Cube, .245f,.84f,-.045f,.049f,.69f,.084f, oak);
            }
            Piece(axle, PrimitiveType.Sphere,0,0,-.08f,.33f,.33f,.21f,oak);
            BakeRigidPieces(millRotor);
        }

        private Toy fullBleedShelf;

        private void UpdateLandscapeFrame()
        {
            // Trail and shelf fill the panel behind the cutout. UI stays on pageSpace.
            if (image.canvas == null || (landscapes == null && trackedTrail == null && fullBleedShelf == null)) return;
            var canvas = (RectTransform)image.canvas.rootCanvas.transform;
            Rect logical = pageSpace.rect, screen = canvas.rect;
            if (logical.width <= 1 || logical.height <= 1 || screen.width <= 1 || screen.height <= 1) return;
            if (screen == canvasSize && logical == designSize && canvasSafeArea == Screen.safeArea) return;
            canvasSize = screen;
            designSize = logical;
            canvasSafeArea = Screen.safeArea;
            var rendered = (RectTransform)transform;
            Vector2 min = pageSpace.InverseTransformPoint(canvas.TransformPoint(screen.min));
            Vector2 max = pageSpace.InverseTransformPoint(canvas.TransformPoint(screen.max));
            rendered.offsetMin = min - logical.min;
            rendered.offsetMax = max - logical.max;
            if (fullBleedShelf != null)
            {
                // Keep the dolls in safe-area coordinates so the catalog hit boxes still line up.
                float units = StageHeight / logical.height;
                Vector2 center = ((min + max) * .5f - logical.center) * units;
                stageCamera.orthographicSize = (max.y - min.y) * units * .5f;
                stageCamera.transform.localPosition = new Vector3(center.x, center.y, -CameraDistance);
                fullBleedShelf.Position = new Vector2(.5f + center.x / (logical.width * units), .5f);
                fullBleedShelf.FitWidth = (max.x - min.x) / logical.width;
                Position(fullBleedShelf);
            }
            if (landscapes == null) return;
            float unit = StageHeight / Mathf.Max(1, logical.height);
            sceneryWindow = new Vector4((min.x - logical.center.x) * unit, (max.x - logical.center.x) * unit,
                (min.y - logical.center.y) * unit, (max.y - logical.center.y) * unit);
            ApplyLandscapeCamera();
            if (skyShape == null) return;
            var mesh = landscapes.For(landscape, logical.width / Mathf.Max(1, logical.height));
            skyShape.sharedMesh = mesh.Sky;
            landShape.sharedMesh = mesh.Land;
            propShape.sharedMesh = mesh.Props;
            if (shadowShape != null) shadowShape.sharedMesh = mesh.Shadows;
            groundPaint.SetColor("_Horizon", mesh.Horizon);
            if (oakShape && oakRegion != mesh)
            {
                oakRegion = mesh;
                var trees = new TrailPlants(landscape == Landscape.Railway ? 2 : 0, 101 + (int)landscape, highDetail);
                foreach (var tree in mesh.Oaks)
                {
                    var p = tree.Root;
                    if (!highDetail && p.Z > 13) continue;
                    trees.Tree(new Vector3(p.X, p.Y, p.Z), p.X < 0 ? -1 : 1, tree.Scale);
                }
                if (oakShape.sharedMesh != null) Destroy(oakShape.sharedMesh);
                oakShape.sharedMesh = trees.Surface();
                botanyPaint.SetColor("_Mist", mesh.Horizon);
            }
        }

        private void AnimateLandscapeProps(float delta)
        {
            if (landscapes == null || !landscapeMotion) return;
            landscapeTime += Mathf.Min(.05f, delta);
            if (groundPaint != null) groundPaint.SetFloat("_Daylight", landscapeTime);
            if (botanyPaint != null) botanyPaint.SetFloat("_Seconds", landscapeTime);
            if (millRotor != null) millRotor.localRotation = Quaternion.Euler(0, 0, landscapeTime * 23);
        }

        // Reframe only on layout changes. The touch plane and painted background stay registered.
        private void ApplyLandscapeCamera()
        {
            if (adventureActor != null) return;
            stageCamera.transform.localPosition = Vector3.back * CameraDistance;
            float near = stageCamera.nearClipPlane;
            var window = new System.Numerics.Vector4(sceneryWindow.x, sceneryWindow.y, sceneryWindow.z, sceneryWindow.w);
            var edges = StageLandscape.NearPlane(window, System.Numerics.Vector2.Zero, near);
            stageCamera.projectionMatrix = Matrix4x4.Frustum(edges.X, edges.Y, edges.Z, edges.W, near, stageCamera.farClipPlane);
        }

        internal static float CountingFruitSize(int quantity) =>
            quantity > 10 ? .66f : quantity > 5 ? .76f : quantity > 3 ? 1.05f : 1.49f;

        internal static float CountingFruitY(int quantity, int row) =>
            quantity <= 5 ? .583f : .648f - row * .137f;

        internal void CountingFurniture(FruitKind kind, int quantity)
        {
            if (skyShape == null) return;
            var table = Root("Orchard counting table", .605f, .5f, 1);
            table.FitWidth = 1;
            Position(table);
            var oak = new Color32(204, 144, 75, 255);
            var edge = new Color32(167, 105, 57, 255);
            var maple = new Color32(243, 185, 104, 255);
            bool twoRows = quantity > 5;
            float fruitBase = quantity == 0 ? 0 : FruitMesh(kind).bounds.min.y * CountingFruitSize(quantity);
            float tableTop = quantity == 0 ? -.19f : (CountingFruitY(quantity, twoRows ? 1 : 0) - .5f) * StageHeight + fruitBase;
            Piece(table, PrimitiveType.Cube, 0,tableTop-.13f,.31f, 8.7f,.26f,2.36f,maple);
            Piece(table, PrimitiveType.Cube, 0,tableTop-.39f,-.56f, 8.16f,.40f,.27f,oak);
            float legHeight = tableTop - .5f - StageLandscape.GroundLevel;
            foreach (float x in new[] { -3.78f, 3.78f })
            foreach (float z in new[] { -.51f, 1.26f })
                Piece(table, PrimitiveType.Cube, x,StageLandscape.GroundLevel+legHeight*.5f,z, .44f,legHeight,.49f,edge);
            if (twoRows)
            {
                float upperTop = (CountingFruitY(quantity, 0) - .5f) * StageHeight + fruitBase;
                float rise = upperTop - tableTop - .12f;
                Piece(table, PrimitiveType.Cube, 0,tableTop+rise*.5f,.96f, 8.25f,rise,.84f,oak);
                Piece(table, PrimitiveType.Cube, 0,upperTop-.06f,.47f, 8.46f,.12f,1.42f,maple);
            }
            if (quantity == 0)
            {
                var plate = Piece(table, PrimitiveType.Cylinder,0,-.095f,-.34f,1.82f,.115f,1.15f,new Color32(245,228,186,255));
                plate.localRotation = Quaternion.Euler(-17, 0, 0);
                Piece(table, PrimitiveType.Cylinder,0,-.05f,-.36f,1.54f,.042f,.97f,new Color32(190,213,163,255))
                    .localRotation = plate.localRotation;
            }
            BakeRigidPieces(table.Root);
        }

        private void ReleaseLandscape()
        {
            if (oakShape && oakShape.sharedMesh) Destroy(oakShape.sharedMesh);
            if (groundPaint != null) Destroy(groundPaint);
            if (skyPaint != null) Destroy(skyPaint);
            if (shadowPaint != null) Destroy(shadowPaint);
        }
    }
}
