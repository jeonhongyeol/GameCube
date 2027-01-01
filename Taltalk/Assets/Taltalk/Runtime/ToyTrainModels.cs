using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Taltalk
{
    internal sealed partial class ToyStage
    {
        private readonly Dictionary<string, Mesh> importedModels = new Dictionary<string, Mesh>();

        private bool AttachModel(Toy toy, string model, Vector3 offset, Vector3 scale)
            => AttachMesh(toy, model, offset, scale) != null;

        private Transform AttachRegionModel(Toy toy, string model, Vector3 offset, float scale)
            => AttachMesh(toy, model, offset, Vector3.one * scale);

        private Transform AttachMesh(Toy toy, string model, Vector3 offset, Vector3 scale)
        {
            if (!importedModels.TryGetValue(model, out Mesh mesh))
            {
                mesh = ReadModel(model);
                importedModels.Add(model, mesh);
                if (mesh != null) rigidMeshes.Add(mesh);
            }
            if (mesh == null) return null;

            var piece = Model(toy, "Blender " + model, mesh, Color.white);
            piece.localPosition = offset;
            piece.localScale = scale;
            bool wood = model.StartsWith("Passage") || model.StartsWith("Latch") ||
                model is "WindTower" or "WindSails" or "WoodlandFence";
            piece.GetComponent<MeshRenderer>().sharedMaterial = model == "TrailLight" ? Weathered(true) :
                wood ? Weathered(false) :
                cabinetPaint && model.StartsWith("Claw") ? cabinetPaint : VertexPaint;
            return piece;
        }

        private static Mesh ReadModel(string model, bool plush = false, bool keepReadable = false)
        {
            var asset = Resources.Load<TextAsset>("Taltalk/Models/" + model);
            if (asset == null) return null;

            // TRN1 is written by artwork/mesh_export.py. Positions and normals are already Unity-local.
            using var data = new BinaryReader(new MemoryStream(asset.bytes, writable: false));
            if (data.BaseStream.Length < 12 || data.ReadUInt32() != 0x314E5254) return null;
            int vertexCount = data.ReadInt32();
            int indexCount = data.ReadInt32();
            if (vertexCount < 3 || vertexCount > 65535 || indexCount < 3 || indexCount % 3 != 0 ||
                data.BaseStream.Length != 12L + vertexCount * 28L + indexCount * 2L)
                return null;

            var positions = new Vector3[vertexCount];
            var normals = new Vector3[vertexCount];
            var colors = new Color32[vertexCount];
            bool cabinet = model.StartsWith("Claw");
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            for (int i = 0; i < vertexCount; i++)
            {
                positions[i] = new Vector3(data.ReadSingle(), data.ReadSingle(), data.ReadSingle());
                normals[i] = new Vector3(data.ReadSingle(), data.ReadSingle(), data.ReadSingle());
                Color32 paint = new Color32(data.ReadByte(), data.ReadByte(), data.ReadByte(), data.ReadByte());
                // Match build_claw.py palette before linear conversion. Alpha encodes finish.
                if (cabinet)
                    paint.a = (paint.r << 16 | paint.g << 8 | paint.b) switch
                    {
                        0xb36438 or 0x753925 or 0xefa459 => 0,
                        0xffbf4f or 0xbdd6e7 => 170,
                        0xfff7ce => 255,
                        _ => 85
                    };
                // Plush kits reserve (slot, 0, 1) for the catalog's fabric and eye colors.
                if (plush && paint.g == 0 && paint.b == 1 && paint.r < 6)
                    colors[i] = new Color32(0, 0, 0, (byte)(paint.r * 32));
                else
                    colors[i] = linear ? (Color32)((Color)paint).linear : paint;
            }

            var indices = new int[indexCount];
            for (int i = 0; i < indexCount; i++)
            {
                indices[i] = data.ReadUInt16();
                if (indices[i] >= vertexCount) return null;
            }

            // Legacy Blender TRN1 files swap Y/Z without reversing the triangle order.
            // Use the supplied outward normals to distinguish them from native Unity meshes.
            int orientation = 0;
            for (int i = 0; i < indexCount; i += 3)
            {
                int a = indices[i], b = indices[i + 1], c = indices[i + 2];
                Vector3 face = Vector3.Cross(positions[b] - positions[a], positions[c] - positions[a]);
                float alignment = Vector3.Dot(face, normals[a] + normals[b] + normals[c]);
                if (alignment != 0) orientation += alignment > 0 ? 1 : -1;
            }
            if (orientation < 0)
                for (int i = 0; i < indexCount; i += 3)
                    (indices[i + 1], indices[i + 2]) = (indices[i + 2], indices[i + 1]);

            var mesh = new Mesh { name = model, vertices = positions, normals = normals, colors32 = colors };
            mesh.SetTriangles(indices, 0);
            if (!keepReadable) mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
