using Taltalk.Core;
using System.Collections.Generic;
using UnityEngine;

namespace Taltalk
{
    internal sealed partial class ToyStage
    {
        private Transform leftLatch, rightLatch;
        private float previousGateAngle = -1;

        private void BuildPassage(Toy grove, AdventureTrail trail)
        {
            var center = Vector3.forward * trail.GateZ;
            if (!AttachModel(grove, "Passage" + trail.Forest, center, Vector3.one)) return;
            leftLatch = AttachRegionModel(grove, "LatchLeft", center + Vector3.left * AdventureTrail.Hinge, 1);
            rightLatch = AttachRegionModel(grove, "LatchRight", center + Vector3.right * AdventureTrail.Hinge, 1);
        }

        private void TurnLatches(float run)
        {
            if (!leftLatch || !rightLatch) return;
            float angle = AdventureTrail.OpenAngle(run);
            if (angle == previousGateAngle) return;
            previousGateAngle = angle;
            leftLatch.localRotation = Quaternion.Euler(0, -angle, 0);
            rightLatch.localRotation = Quaternion.Euler(0, angle, 0);
            if (trailGround != null)
            {
                float a = angle * Mathf.Deg2Rad;
                trailGround.SetVector("_Gate", new Vector4(trackedTrail.GateZ,
                    AdventureTrail.Hinge, Mathf.Cos(a), Mathf.Sin(a)));
            }
        }

        // Pack the root and canopy footprints into one draw rather than allocating a
        // transparency renderer for every plant. Heights are measured in stage space.
        private void BakeTrailShade(Toy grove)
        {
            var effect = Resources.Load<Shader>("Taltalk/ToyContact");
            if (!effect || !effect.isSupported) return;
            if (!contactShadow) contactShadow = new Material(effect);
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            void Patch(Vector3 p, float width, float depth, float angle = 0)
            {
                int start = vertices.Count;
                var turn = Quaternion.Euler(0, angle, 0);
                var u = turn * Vector3.right * (.5f * width);
                var v = turn * Vector3.forward * (.5f * depth);
                p.y = .009f;
                vertices.Add(p-u-v);
                vertices.Add(p-u+v);
                vertices.Add(p+u+v);
                vertices.Add(p+u-v);
                uv.Add(Vector2.zero);
                uv.Add(Vector2.up);
                uv.Add(Vector2.one);
                uv.Add(Vector2.right);
                triangles.Add(start); triangles.Add(start+1); triangles.Add(start+2);
                triangles.Add(start); triangles.Add(start+2); triangles.Add(start+3);
            }
            foreach (Transform child in grove.Root)
            {
                if (!child.TryGetComponent(out MeshRenderer renderer) ||
                    !child.TryGetComponent(out MeshFilter filter) || !filter.sharedMesh) continue;
                if (renderer.sharedMaterial != plantPaint && child.name != "Blender WindTower" &&
                    child.name != "Blender RedMesa" && child.name != "Blender TrailLight") continue;
                var bounds = filter.sharedMesh.bounds;
                var p = child.localPosition + bounds.center * child.localScale.x;
                var size = bounds.size * child.localScale.x;
                float width = Mathf.Max(.45f, size.x);
                Patch(p, width*1.24f, Mathf.Max(.55f, size.z*1.15f));
                if (size.y > 1.4f)
                    Patch(p + new Vector3(.37f,0,.31f)*size.y, width*1.2f, size.y*.97f, 49);
            }
            if (leftLatch && rightLatch)
            {
                foreach (int side in new[] {-1,1})
                {
                    var p = new Vector3(2.22f*side,0,trackedTrail.GateZ);
                    Patch(p,2.32f,1.55f);
                    Patch(p + new Vector3(.84f,0,.74f),1.12f,3.64f,49);
                }
                Patch(new Vector3(1.86f,0,trackedTrail.GateZ+1.72f),6.46f,1.59f);
            }
            if (vertices.Count == 0) return;
            var mesh = new Mesh { name = "Trail shade" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(triangles,0);
            mesh.UploadMeshData(true);
            rigidMeshes.Add(mesh);
            Model(grove,mesh.name,mesh,Color.white).GetComponent<MeshRenderer>().sharedMaterial = contactShadow;
        }
    }
}
