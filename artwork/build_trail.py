"""blender -b -P artwork/build_trail.py"""
import math
import sys
from pathlib import Path
import bpy

folder = Path(__file__).resolve().parent
sys.path.insert(0, str(folder))
from mesh_export import export

output = folder.parent / "Taltalk/Assets/Taltalk/Resources/Taltalk/Models"
bpy.ops.wm.read_factory_settings(use_empty=True)
parts, colors = {}, {}
cream, ink, pink, gold = "fff0cf", "452339", "fa8c89", "ffc54e"


def shape(name, x, height, depth, width, tall, thick, tint, tilt=0, cone=False):
    location = (x, depth, height)
    if cone:
        bpy.ops.mesh.primitive_cone_add(vertices=16, radius1=1, radius2=.12, depth=2, location=location)
    else:
        detail = 32 if name in ("Head", "Cheek", "Bean", "Cap") else 16
        bpy.ops.mesh.primitive_uv_sphere_add(segments=detail, ring_count=detail//2+2, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.scale = (width, thick, tall)
    obj.rotation_euler.y = math.radians(tilt)
    if tint not in colors:
        colors[tint] = tuple(bytes.fromhex(tint))
        mat = bpy.data.materials.new(tint)
        mat.diffuse_color = (*[v / 255 for v in colors[tint]], 1)
    obj.data.materials.append(bpy.data.materials[tint])
    for poly in obj.data.polygons:
        poly.use_smooth = len(poly.vertices) <= 4
    parts.setdefault(group, []).append(obj)


def finish():
    bpy.context.view_layer.update()
    export(group, parts, colors, output)
    for obj in parts[group]:
        obj.location.x += len(parts) * 4


for group, fur, trim in [
    ("Sprout", "67bd85", "b2e952"), ("Bunny", "c490e8", "ffb5cb"),
    ("Puffin", "5381b9", gold), ("Toadstool", "ffdfac", "ed5450"),
    ("Dragon", "39bcb4", "ffad47"), ("Bee", "ffca4a", "684032"),
    ("StarFox", "f79147", "fff4d7")
]:
    fox = group == "StarFox"
    shape("Bean", 0, .56, 0, .49, .48, .42, fur)
    if group != "Bee":
        shape("Bib", 0, .47, -.267, .36, .32, .18, cream)
    shape("Head", 0, 1.03, 0, .69, .55, .54, fur)
    for side in (-1, 1):
        shape("Foot", side*.32, .17, -.24, .214, .176, .23, trim if group=="Puffin" else fur)
        shape("Pad", side*.32, .17, -.44, .111, .11, .041, pink)
        shape("Paw", side*.47, .57, -.18, .146, .27, .16, fur, side*38)
        if group in ("Bee", "Dragon", "StarFox"):
            shape("Wing", side*.68, .73, .16, .19, .44, .092, "c2f0ff", side*48)
            shape("Winglet", side*.68, .56, .17, .14, .31, .08, "fff6e0", side*76)
        if group in ("Bunny", "Dragon") or fox:
            shape("Ear", side*.394, 1.50, 0, .176, .43, .156, fur if group!="Dragon" else gold, side*19, group!="Bunny")
            shape("Inner ear", side*.405, 1.52, -.084, .10, .286, .092, pink, side*19, group!="Bunny")
        if group == "Sprout":
            shape("Leaf", side*.164, 1.63, 0, .139, .34, .092, trim, side*57)
        if group == "Bee":
            shape("Antenna", side*.27, 1.56, 0, .035, .256, .035, trim, side*24)
            shape("Ball", side*.36, 1.76, 0, .084, .084, .084, trim)
            shape("Stripe", 0, .423+side*.102, 0, .488 if side>0 else .434, .072, .443 if side>0 else .394, trim)
        if fox or group=="Puffin":
            shape("Cheek", side*.224, .963, -.364, .35, .304, .18, cream, side*25)
        shape("Eye", side*.248, 1.065, -.492, .119, .143, .083, ink)
        shape("Iris", side*.248, 1.017, -.546, .079, .074, .032, "88423a")
        shape("Glint", side*.248-.034, 1.124, -.562, .035, .035, .019, "ffffff")
        shape("Blush", side*.393, .924, -.483 if fox or group=="Puffin" else -.401, .092, .044, .036, pink)
    shape("Smile", 0, .916, -.536, .085, .061, .026, ink)
    shape("Tongue", 0, .892, -.551, .049, .025, .016, pink)
    if group=="Puffin":
        shape("Beak", 0, .969, -.56, .126, .081, .113, gold)
    if group=="Toadstool":
        shape("Cap", 0, 1.51, 0, .89, .39, .73, trim)
        for i in range(8):
            a = i*math.pi/4
            shape("Spot", .704*math.cos(a), 1.687, .57*math.sin(a), .136, .095, .123, cream)
    if fox:
        shape("Nose", 0, 1.014, -.541, .069, .044, .042, ink)
        shape("Tail", .43, .39, .47, .23, .53, .22, fur, 56)
        shape("Tip", .773, .636, .47, .18, .24, .174, cream, 56)
        for side in (-1, 1):
            shape("Heart", side*.062, .468, -.454, .089, .153, .053, pink, side*37)
    finish()

for group, base, light in [("Grove","388359","8dc94e"),("Maple","d85c39","ffb634"),
                           ("Pine","246569","63ba99"),("Blossom","d96997","ffb6b8")]:
    shape("Bark", 0, 1.41, 0, .27, 1.58, .25, "884e35", cone=True)
    for i in range(3):
        if group=="Pine":
            shape("Needles", 0, 2+i*.82, 0, 1.45-i*.28, 1.28, 1.45-i*.28, base if i==0 else light, cone=True)
        else:
            shape("Crown", i*.78-.78, 3.1-abs(i-1)*.55, 0, 1.14, 1.26, 1.36, light if i==1 else base)
            shape("Tuft", i*.64-.64, 3.15, -.83, .73, .71, .68, light)
    shape("Fern", .35, .18, .1, .69, .41, .52, base)
    finish()
