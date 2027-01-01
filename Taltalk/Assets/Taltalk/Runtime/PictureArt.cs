using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    // Lesson cards decode the original PNG. Android compression and a broken texture
    // import were leaving the wooden frame empty even though a texture object existed.
    internal sealed class PngCache
    {
        private readonly Dictionary<string, Texture2D> decoded = new Dictionary<string, Texture2D>();
        private readonly List<string> recent;
        private readonly int capacity;
        private readonly string folder;

        internal PngCache(int capacity, string folder = "")
        {
            if (capacity < 1) throw new System.ArgumentOutOfRangeException(nameof(capacity));
            this.folder = folder;
            this.capacity = capacity;
            recent = new List<string>(capacity);
        }

        internal void Release()
        {
            foreach (var texture in decoded.Values)
                if (texture != null) Object.Destroy(texture);
            decoded.Clear();
            recent.Clear();
        }

        internal Texture2D Load(string cue)
        {
            if (string.IsNullOrEmpty(cue)) return null;
            if (decoded.TryGetValue(cue, out Texture2D cached))
            {
                recent.Remove(cue);
                if (cached != null)
                {
                    recent.Add(cue);
                    return cached;
                }
                decoded.Remove(cue);
            }

            var asset = Resources.Load<TextAsset>("Taltalk/" + folder + cue);
            var bytes = asset == null ? null : asset.bytes;
            if (bytes != null && bytes.Length > 32)
            {
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                {
                    name = cue,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                if (texture.LoadImage(bytes, markNonReadable: true) && texture.width > 8 && texture.height > 8)
                {
                    if (recent.Count == capacity)
                    {
                        string old = recent[0];
                        Object.Destroy(decoded[old]);
                        decoded.Remove(old);
                        recent.RemoveAt(0);
                    }
                    recent.Add(cue);
                    decoded[cue] = texture;
                    return texture;
                }
                Object.Destroy(texture);
            }

            return null;
        }
    }

    internal static class PictureArt
    {
        private static readonly PngCache Pictures = new PngCache(18, "PictureBytes/");
        internal static void Release() => Pictures.Release();

        internal static Texture2D Load(string cue)
        {
            if (string.IsNullOrEmpty(cue)) return null;
            var decoded = Pictures.Load(Taltalk.Core.WordCatalog.PictureKey(cue));
            if (decoded != null) return decoded;

            var imported = Resources.Load<Texture2D>("Taltalk/Pictures/" + cue)
                ?? Resources.Load<Texture2D>("Taltalk/" + cue);
            if (imported == null && cue == "Train") imported = Resources.Load<Texture2D>("Taltalk/StickerTrain");
            return imported;
        }
    }

    // A drawn stand-in so a missing file still shows a picture instead of an empty frame.
    internal sealed class DrawnWord : MaskableGraphic
    {
        internal string Word = "";

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect box = GetPixelAdjustedRect();
            if (box.width < 2f || box.height < 2f) box = rectTransform.rect;
            if (box.width < 2f || box.height < 2f) return;
            Vector2 center = box.center;
            float unit = Mathf.Min(box.width, box.height);
            switch (Word)
            {
                case "Pear": Pear(mesh, center, unit); break;
                case "Strawberry": Strawberry(mesh, center, unit); break;
                case "Train": Train(mesh, center, unit); break;
                case "Butterfly": Butterfly(mesh, center, unit); break;
                case "StickerRocket": Rocket(mesh, center, unit); break;
                case "MoriPortrait": Fox(mesh, center, unit); break;
                case "PandaPortrait": Panda(mesh, center, unit); break;
                default: Apple(mesh, center, unit); break;
            }
        }

        private static void Apple(VertexHelper mesh, Vector2 center, float unit)
        {
            Disc(mesh, center + new Vector2(0, -unit * .04f), new Vector2(unit * .34f, unit * .32f), new Color32(214, 48, 42, 255));
            Disc(mesh, center + new Vector2(unit * .16f, unit * .22f), new Vector2(unit * .12f, unit * .07f), new Color32(72, 158, 62, 255));
            Disc(mesh, center + new Vector2(0, unit * .24f), new Vector2(unit * .035f, unit * .07f), new Color32(122, 74, 42, 255));
        }

        private static void Pear(VertexHelper mesh, Vector2 center, float unit)
        {
            Disc(mesh, center + new Vector2(0, -unit * .08f), new Vector2(unit * .28f, unit * .30f), new Color32(196, 196, 62, 255));
            Disc(mesh, center + new Vector2(0, unit * .16f), new Vector2(unit * .16f, unit * .16f), new Color32(176, 184, 58, 255));
            Disc(mesh, center + new Vector2(unit * .1f, unit * .28f), new Vector2(unit * .1f, unit * .06f), new Color32(62, 150, 58, 255));
        }

        private static void Strawberry(VertexHelper mesh, Vector2 center, float unit)
        {
            Disc(mesh, center + new Vector2(0, -unit * .06f), new Vector2(unit * .30f, unit * .34f), new Color32(214, 42, 48, 255));
            Disc(mesh, center + new Vector2(0, unit * .2f), new Vector2(unit * .22f, unit * .1f), new Color32(58, 150, 62, 255));
            Disc(mesh, center + new Vector2(-unit * .08f, 0), new Vector2(unit * .025f, unit * .04f), new Color32(244, 214, 86, 255));
            Disc(mesh, center + new Vector2(unit * .08f, -unit * .08f), new Vector2(unit * .025f, unit * .04f), new Color32(244, 214, 86, 255));
        }

        private static void Train(VertexHelper mesh, Vector2 center, float unit)
        {
            Disc(mesh, center + new Vector2(unit * .02f, unit * .02f), new Vector2(unit * .34f, unit * .16f), new Color32(214, 96, 48, 255));
            Disc(mesh, center + new Vector2(unit * .16f, unit * .14f), new Vector2(unit * .16f, unit * .12f), new Color32(72, 156, 214, 255));
            Disc(mesh, center + new Vector2(-unit * .22f, unit * .16f), new Vector2(unit * .05f, unit * .1f), new Color32(72, 156, 214, 255));
            Disc(mesh, center + new Vector2(-unit * .16f, -unit * .16f), new Vector2(unit * .07f, unit * .07f), new Color32(64, 96, 168, 255));
            Disc(mesh, center + new Vector2(unit * .16f, -unit * .16f), new Vector2(unit * .07f, unit * .07f), new Color32(64, 96, 168, 255));
        }

        private static void Butterfly(VertexHelper mesh, Vector2 center, float unit)
        {
            var wing = new Color32(168, 96, 204, 255);
            Disc(mesh, center + new Vector2(-unit * .16f, unit * .1f), new Vector2(unit * .16f, unit * .14f), wing);
            Disc(mesh, center + new Vector2(unit * .16f, unit * .1f), new Vector2(unit * .16f, unit * .14f), wing);
            Disc(mesh, center + new Vector2(-unit * .14f, -unit * .1f), new Vector2(unit * .13f, unit * .11f), wing);
            Disc(mesh, center + new Vector2(unit * .14f, -unit * .1f), new Vector2(unit * .13f, unit * .11f), wing);
            Disc(mesh, center, new Vector2(unit * .045f, unit * .2f), new Color32(232, 168, 64, 255));
        }

        private static void Rocket(VertexHelper mesh, Vector2 center, float unit)
        {
            Disc(mesh, center + new Vector2(0, unit * .04f), new Vector2(unit * .14f, unit * .28f), new Color32(244, 236, 214, 255));
            Disc(mesh, center + new Vector2(0, unit * .26f), new Vector2(unit * .1f, unit * .1f), new Color32(214, 72, 58, 255));
            Disc(mesh, center + new Vector2(-unit * .14f, -unit * .12f), new Vector2(unit * .08f, unit * .1f), new Color32(72, 156, 214, 255));
            Disc(mesh, center + new Vector2(unit * .14f, -unit * .12f), new Vector2(unit * .08f, unit * .1f), new Color32(72, 156, 214, 255));
        }

        private static void Fox(VertexHelper mesh, Vector2 center, float unit)
        {
            Disc(mesh, center + new Vector2(-unit * .18f, unit * .2f), new Vector2(unit * .1f, unit * .14f), new Color32(232, 120, 48, 255));
            Disc(mesh, center + new Vector2(unit * .18f, unit * .2f), new Vector2(unit * .1f, unit * .14f), new Color32(232, 120, 48, 255));
            Disc(mesh, center, new Vector2(unit * .28f, unit * .26f), new Color32(244, 140, 58, 255));
            Disc(mesh, center + new Vector2(0, -unit * .08f), new Vector2(unit * .16f, unit * .1f), new Color32(255, 232, 204, 255));
            Disc(mesh, center + new Vector2(0, -unit * .02f), new Vector2(unit * .04f, unit * .03f), new Color32(92, 52, 36, 255));
        }

        private static void Panda(VertexHelper mesh, Vector2 center, float unit)
        {
            Disc(mesh, center + new Vector2(-unit * .16f, unit * .2f), new Vector2(unit * .09f, unit * .09f), new Color32(48, 86, 150, 255));
            Disc(mesh, center + new Vector2(unit * .16f, unit * .2f), new Vector2(unit * .09f, unit * .09f), new Color32(48, 86, 150, 255));
            Disc(mesh, center, new Vector2(unit * .26f, unit * .26f), new Color32(255, 236, 214, 255));
            Disc(mesh, center + new Vector2(-unit * .08f, unit * .02f), new Vector2(unit * .07f, unit * .06f), new Color32(48, 86, 150, 255));
            Disc(mesh, center + new Vector2(unit * .08f, unit * .02f), new Vector2(unit * .07f, unit * .06f), new Color32(48, 86, 150, 255));
        }

        private static void Disc(VertexHelper mesh, Vector2 center, Vector2 radius, Color32 color)
        {
            int start = mesh.currentVertCount;
            const int steps = 16;
            mesh.AddVert(center, color, Vector2.zero);
            for (int i = 0; i <= steps; i++)
            {
                float angle = i * Mathf.PI * 2f / steps;
                mesh.AddVert(center + new Vector2(Mathf.Cos(angle) * radius.x, Mathf.Sin(angle) * radius.y), color, Vector2.zero);
            }
            for (int i = 1; i <= steps; i++)
                mesh.AddTriangle(start, start + i, start + i + 1);
        }
    }
}
