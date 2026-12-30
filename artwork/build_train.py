"""Run with blender -b -t 4 -P artwork/build_train.py from the repository."""
import math
import struct
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[1]
EXPORT = ROOT / "Taltalk/Assets/Taltalk/Resources/Taltalk/Models"
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)

colors = {
    "Ivory": (252, 221, 159), "Oak": (196, 121, 61), "Maple": (237, 173, 99),
    "Copper": (186, 108, 58), "Brass": (248, 191, 77), "Cream": (255, 237, 188),
    "Red": (209, 73, 48), "Ruby": (150, 47, 33), "Blue": (62, 141, 183),
    "Teal": (45, 132, 113), "Dark": (82, 50, 42),
}
materials = {}
for name, rgb in colors.items():
    material = bpy.data.materials.new(name)
    material.diffuse_color = (*[c / 255 for c in rgb], 1)
    material.use_nodes = True
    shader = material.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (
        *[(v / 255 / 12.92 if v <= 10 else ((v / 255 + .055) / 1.055) ** 2.4) for v in rgb], 1
    )
    shader.inputs["Roughness"].default_value = .31 if name == "Brass" else .43
    shader.inputs["Metallic"].default_value = .45 if name in {"Brass", "Copper"} else .04
    materials[name] = material

parts = {}

def finish(group, name, color, bevel, smooth):
    obj = bpy.context.object
    obj.name = name
    obj.data.materials.append(materials[color])
    if bevel:
        modifier = obj.modifiers.new("Rounded edges", "BEVEL")
        modifier.width = bevel
        modifier.segments = 2
        modifier.harden_normals = True
    if smooth:
        for polygon in obj.data.polygons:
            polygon.use_smooth = len(polygon.vertices) <= 4
    modifier = obj.modifiers.new("Face-weighted normals", "WEIGHTED_NORMAL")
    modifier.keep_sharp = True
    parts.setdefault(group, []).append(obj)
    return obj

def box(group, name, xyz, size, color, bevel=.024):
    bpy.ops.mesh.primitive_cube_add(size=1, location=xyz)
    bpy.context.object.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(group, name, color, bevel, False)

def cylinder(group, name, xyz, radius, length, color, axis="X", bevel=.012):
    rotation = {"X": (0, math.pi/2, 0), "Y": (math.pi/2, 0, 0), "Z": (0, 0, 0)}[axis]
    bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=radius, depth=length, location=xyz, rotation=rotation)
    return finish(group, name, color, bevel, True)

# Blender X is the track direction, Y points away from the viewer, and Z points up.
engine = "Locomotive"
def e(name, xyz, size, color, bevel=.024):
    return box(engine, name, xyz, size, color, bevel)

e("Teal chassis", (.03, 0, -.20), (1.67, .70, .23), "Teal")
e("Maple running board", (.02, 0, -.077), (1.68, .76, .096), "Maple")
e("Cab lower body", (-.41, 0, .098), (.66, .56, .31), "Oak")
for x in (-.68, -.14):
    for side in (-1, 1):
        e("Cab window pillar", (x, side*.238, .421), (.102, .091, .41), "Maple")
for side in (-1, 1):
    e("Cab window sill", (-.41, side*.245, .25), (.62, .086, .064), "Brass", .017)
    e("Cab window header", (-.41, side*.245, .579), (.64, .10, .088), "Oak")
e("Cab canopy", (-.41, 0, .672), (.83, .705, .18), "Red", .078)
e("Canopy lower trim", (-.41, 0, .604), (.81, .707, .049), "Ruby", .020)
for y in (-.21, 0, .21):
    e("Raised roof seam", (-.41, y, .760), (.63, .025, .014), "Red", .005)
cylinder(engine, "Enamel boiler", (.254, 0, .215), .279, .829, "Blue")
for x in (.018, .392):
    cylinder(engine, "Brass boiler strap", (x, 0, .215), .289, .045, "Brass")
cylinder(engine, "Rounded smokebox", (.654, 0, .215), .295, .137, "Red", bevel=.030)
cylinder(engine, "Door rim", (.730, 0, .215), .242, .042, "Brass")
cylinder(engine, "Inset door", (.754, 0, .215), .197, .035, "Ruby")
for angle in range(0, 360, 60):
    theta = math.radians(angle)
    cylinder(engine, "Door rivet", (.778, .206*math.cos(theta), .215+.206*math.sin(theta)), .021, .025, "Brass", bevel=.006)
cylinder(engine, "Chimney foot", (.43, 0, .503), .116, .093, "Brass", "Z")
cylinder(engine, "Chimney", (.43, 0, .635), .090, .259, "Blue", "Z")
cylinder(engine, "Chimney lip", (.43, 0, .767), .144, .078, "Copper", "Z")
cylinder(engine, "Chimney bore", (.43, 0, .810), .095, .012, "Dark", "Z", .004)
cylinder(engine, "Steam dome", (.073, 0, .518), .109, .152, "Brass", "Z", .040)
e("Front bumper", (.823, 0, -.245), (.335, .72, .17), "Red", .048)
e("Drive rod", (-.02, -.434, -.379), (1.12, .046, .057), "Maple", .016)
for x in (-.52, -.06, .48):
    cylinder(engine, "Drive rod pin", (x, -.460, -.379), .029, .018, "Brass", "Y", .006)

wagon = "Wagon"
box(wagon, "Blue wagon bed", (0, 0, -.145), (.985, .74, .217), "Blue", .040)
box(wagon, "Maple floor", (0, 0, .086), (1.018, .81, .151), "Maple", .032)
for y in (-.295, -.148, 0, .148, .295):
    box(wagon, "Individual deck board", (0, y, .169), (.979, .143, .048), "Ivory", .013)
for y in (-.386, .386):
    box(wagon, "Low wooden side rail", (0, y, .047), (1.017, .080, .11), "Oak", .020)
    for x in (-.455, .455):
        box(wagon, "Corner brace", (x, y, .069), (.032, .102, .132), "Brass", .009)
box(wagon, "Back stop", (-.48, 0, .202), (.040, .75, .14), "Maple", .016)

wheel = "Wheel"
cylinder(wheel, "Wooden tire", (0, 0, 0), .5, .28, "Ruby", "Y", .033)
cylinder(wheel, "Painted rim", (0, -.128, 0), .436, .094, "Red", "Y", .021)
cylinder(wheel, "Hub recess", (0, -.180, 0), .350, .036, "Ruby", "Y", .013)
for angle in range(0, 360, 60):
    theta = math.radians(angle)
    spoke = box(wheel, "Oak spoke", (.164*math.cos(theta), -.207, .164*math.sin(theta)),
                (.316, .045, .077), "Maple", .021)
    spoke.rotation_euler.y = -theta
cylinder(wheel, "Brass hub", (0, -.247, 0), .118, .093, "Brass", "Y", .024)

def export(group):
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
    with (EXPORT / (group + ".bytes")).open("wb") as output:
        output.write(struct.pack("<4sII", b"TRN1", len(vertices), len(indices)))
        for vertex in vertices:
            output.write(struct.pack("<6f4B", *vertex))
        output.write(struct.pack(f"<{len(indices)}H", *indices))
    print(group, len(vertices), len(indices)//3, flush=True)

for group in parts:
    export(group)

for obj in parts[wagon]:
    obj.location.x = obj.location.x * 2.96 - 2.48
    obj.scale.x *= 2.96
wheel_positions = [
    ((-.52, -.35, -.38), .38), ((-.06, -.35, -.38), .43), ((.48, -.35, -.38), .36),
    ((-3.457, -.35, -.38), .34), ((-1.503, -.35, -.38), .34),
]
for obj in parts[wheel]:
    location, scale = obj.location.copy(), obj.scale.copy()
    for index, (center, diameter) in enumerate(wheel_positions):
        copy = obj if index == 0 else obj.copy()
        if index != 0:
            bpy.context.collection.objects.link(copy)
        copy.location = Vector(center) + location * diameter
        copy.scale = scale * diameter

box("Studio", "Wagon coupling", (-.83, 0, -.13), (.40, .16, .08), "Brass", .022)

scene = bpy.context.scene
scene.world.color = (.26, .26, .26)
def aim(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat("-Z", "Y").to_euler()

def light(name, position, power, size, color):
    bpy.ops.object.light_add(type="AREA", location=position)
    obj = bpy.context.object
    obj.name = name
    obj.data.energy = power
    obj.data.shape = "DISK"
    obj.data.size = size
    obj.data.color = color
    aim(obj, (-1.3, 0, 0))

box("Studio", "Studio floor", (0, 0, -.65), (200, 200, .05), "Cream", 0)
light("Softbox", (0, -4, 5), 550, 4, (1, .88, .70))
light("Cool fill", (-4, -1, 2.4), 180, 3, (.70, .84, 1))
light("Edge light", (-1, 3, 4), 420, 3, (1, .90, .78))
bpy.ops.object.camera_add(location=(1.45, -6.7, 2.25))
camera = bpy.context.object
aim(camera, (-1.35, 0, .02))
camera.data.type = "ORTHO"
camera.data.ortho_scale = 5.7
scene.camera = camera
scene.render.engine = "CYCLES"
scene.cycles.samples = 32
scene.cycles.use_denoising = False
scene.render.resolution_x = 1400
scene.render.resolution_y = 740
scene.render.resolution_percentage = 100
scene.view_settings.view_transform = "AgX"
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "artwork/wooden-train.blend"), compress=True)
scene.render.filepath = "/workspace/scratch/taltalk-blender-train.png"
bpy.ops.render.render(write_still=True)
