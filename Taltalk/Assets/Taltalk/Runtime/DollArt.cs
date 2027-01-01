using Taltalk.Core;
using UnityEngine;

namespace Taltalk
{
    // Blender portraits share the mesh and fabric definitions used in the live display.
    internal static class DollArt
    {
        // Keep two gallery pages plus the machine artwork during transitions.
        private static readonly PngCache Icons = new PngCache(2 * DollCatalog.PageSize + 8);

        internal static Texture2D Load(int id) => Icons.Load("DollBytes/Doll" + id.ToString("00"));
        internal static Texture2D Machine(string name) => Icons.Load("Models/" + name);
        internal static void Release() => Icons.Release();
    }
}
