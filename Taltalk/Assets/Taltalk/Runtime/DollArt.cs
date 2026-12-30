using System.Collections.Generic;
using UnityEngine;

namespace Taltalk
{
    // Blender portraits share the mesh and fabric definitions used in the live display.
    internal static class DollArt
    {
        private static readonly Dictionary<int, Texture2D> icons = new Dictionary<int, Texture2D>();

        internal static Texture2D Load(int id)
        {
            if (icons.TryGetValue(id, out Texture2D cached) && cached != null) return cached;
            var asset = Resources.Load<TextAsset>("Taltalk/DollBytes/Doll" + id.ToString("00"));
            if (asset == null || asset.bytes == null || asset.bytes.Length < 32) return null;
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                name = "Doll" + id.ToString("00"),
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            if (!texture.LoadImage(asset.bytes, markNonReadable: true) || texture.width < 8 || texture.height < 8)
            {
                Object.Destroy(texture);
                return null;
            }
            icons[id] = texture;
            return texture;
        }
    }
}
