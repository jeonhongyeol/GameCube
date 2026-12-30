"""Run blender -b --python-exit-code 1 -P artwork/build_portals.py from the repository root."""
import sys
import uuid
from pathlib import Path
import bpy
from mathutils import Vector
sys.path.insert(0, str(Path(__file__).parent))
from mesh_export import export

bpy.ops.wm.read_factory_settings(use_empty=True)
root = Path("Taltalk/Assets/Taltalk/Resources/Taltalk").resolve()
font = bpy.data.fonts.load(str(root / "NotoSansKR.ttf"))
for glyph, key, rgb in zip("ㄱㄴㅏ123ABC", ["G","N","Vowel","1","2","3","A","B","C"],
                           ["f5b15d","ffbd68","e8a04a","ea9b4b","ffc052","93cc52","ff624d","4bb5e5","ffbf32"]):
    name = "Portal" + key
    bpy.ops.object.text_add()
    obj = bpy.context.object
    curve = obj.data
    curve.body, curve.font = glyph, font
    # Intersecting font contours can leave holes in the front cap after extrusion.
    outlines = {
        "ㄱ": [[(0,.73),(.76,.73),(.76,0),(.61,0),(.61,.58),(0,.58)]],
        "ㄴ": [[(0,0),(0,.73),(.15,.73),(.15,.15),(.76,.15),(.76,0)]],
        "ㅏ": [[(0,0),(0,.84),(.14,.84),(.14,.49),(.35,.49),(.35,.36),(.14,.36),(.14,0)]],
        "A": [[(0,0),(.235,.72),(.415,.72),(.65,0),(.49,0),(.44,.17),(.21,.17),(.16,0)],
              [(.245,.295),(.405,.295),(.325,.565)]]
    }
    if glyph in outlines:
        curve = bpy.data.curves.new(name, 'CURVE')
        curve.dimensions = '2D'
        curve.fill_mode = 'BOTH'
        bpy.data.objects.remove(obj, do_unlink=True)
        obj = bpy.data.objects.new(name, curve)
        bpy.context.collection.objects.link(obj)
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        for loop in outlines[glyph]:
            spline = curve.splines.new('POLY')
            spline.points.add(len(loop)-1)
            for point, (x,y) in zip(spline.points,loop):
                point.co = (x,y,0,1)
            spline.use_cyclic_u = True
    curve.resolution_u = 10
    curve.extrude, curve.bevel_depth, curve.bevel_resolution = .074, .017, 4
    bpy.ops.object.convert(target='MESH')
    obj = bpy.context.object
    obj.name = name
    mesh = obj.data
    low, high = [Vector([func(v.co[i] for v in mesh.vertices) for i in range(3)]) for func in (min,max)]
    center = (low + high) / 2
    for v in mesh.vertices:
        x,y,z = (v.co - center)/(high.y-low.y)
        v.co = (x*.88,-z,y)
    mesh.update()
    colors = {}
    for i, value in enumerate((.64,1,1.16)):
        mat = bpy.data.materials.new(name + str(i))
        color = tuple(min(255,int(c*value)) for c in bytes.fromhex(rgb))
        colors[mat.name] = color
        mat.diffuse_color = (*[(v/255)**2.2 for v in color],1)
        mesh.materials.append(mat)
    for face in mesh.polygons:
        face.material_index = 0 if face.normal.y > -.25 else 1 if face.normal.y < -.98 else 2
    bpy.context.view_layer.update()
    export(name,{name:[obj]},colors,root/"Models")
    meta = root / "Models" / (name+".bytes.meta")
    if not meta.exists():
        meta.write_text(f"fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nTextScriptImporter:\n  externalObjects: {{}}\n")
