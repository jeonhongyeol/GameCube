using System.Collections.Generic;
using UnityEngine;

namespace Taltalk
{
    // Blender portraits share the mesh and fabric definitions used in the live display.
    internal static class DollArt
    {
        private static readonly Dictionary<string, Texture2D> icons = new Dictionary<string, Texture2D>();

        internal static Texture2D Load(int id) => Texture("DollBytes/Doll" + id.ToString("00"));
        internal static Texture2D Machine(string name) => Texture("Models/" + name);

        private static Texture2D Texture(string path)
        {
            if (icons.TryGetValue(path, out Texture2D cached) && cached != null) return cached;
            var asset = Resources.Load<TextAsset>("Taltalk/" + path);
            if (asset == null || asset.bytes == null || asset.bytes.Length < 32) return null;
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                name = path,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            if (!texture.LoadImage(asset.bytes, markNonReadable: true) || texture.width < 8 || texture.height < 8)
            {
                Object.Destroy(texture);
                return null;
            }
            icons[path] = texture;
            return texture;
        }
    }
}
