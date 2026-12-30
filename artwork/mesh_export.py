import struct
import bpy

def export(group, parts, colors, directory):
    """TRN1 holds Unity-local positions, split normals, sRGB colors and triangle indices."""
    vertices, indices, lookup = [], [], {}
    graph = bpy.context.evaluated_depsgraph_get()
    for item in parts[group]:
        evaluated = item.evaluated_get(graph)
        mesh = evaluated.to_mesh()
        mesh.calc_loop_triangles()
        matrix = evaluated.matrix_world
        normals = matrix.to_3x3().inverted().transposed()
        for triangle in mesh.loop_triangles:
            rgb = colors[mesh.materials[triangle.material_index].name]
            for index in triangle.loops:
                position = matrix @ mesh.vertices[mesh.loops[index].vertex_index].co
                normal = (normals @ mesh.corner_normals[index].vector).normalized()
                # The axis swap mirrors handedness. The loop winding is clockwise in Unity.
                vertex = (*map(lambda v: round(v, 6), (position.x, position.z, position.y,
                                                         normal.x, normal.z, normal.y)), *rgb, 255)
                if vertex not in lookup:
                    lookup[vertex] = len(vertices)
                    vertices.append(vertex)
                indices.append(lookup[vertex])
        evaluated.to_mesh_clear()
    assert len(vertices) < 65536
    with (directory / (group + ".bytes")).open("wb") as output:
        output.write(struct.pack("<4sII", b"TRN1", len(vertices), len(indices)))
        for vertex in vertices:
            output.write(struct.pack("<6f4B", *vertex))
        output.write(struct.pack(f"<{len(indices)}H", *indices))
    print(group, len(vertices), len(indices)//3, flush=True)
