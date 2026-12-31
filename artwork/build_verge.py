"""Blender 4: blender -b -t 4 --python-exit-code 1 -P artwork/build_verge.py"""
import bpy
import math
import random
import sys
import uuid
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
from mesh_export import export

bpy.ops.wm.read_factory_settings(use_empty=True)
out = Path(__file__).resolve().parents[1]/'Taltalk/Assets/Taltalk/Resources/Taltalk/Models'
parts, colors = {}, {}
rng = random.Random(72)

def part(name, x, y, z, size, tint, lean=0, wood=False):
    if wood:
        bpy.ops.mesh.primitive_cube_add(location=(x,z,y))
    else:
        bpy.ops.mesh.primitive_uv_sphere_add(segments=9,ring_count=6,location=(x,z,y))
    o=bpy.context.object
    o.scale=(size[0],size[2],size[1])
    o.rotation_euler.y=lean
    if wood:
        bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
        edge=o.modifiers.new('Soft carving','BEVEL')
        edge.width=.024
        edge.segments=2
        o.modifiers.new('Planed edges','WEIGHTED_NORMAL')
    else:
        for f in o.data.polygons:
            f.use_smooth=True
    if tint not in colors:
        colors[tint]=tuple(bytes.fromhex(tint))
        mat=bpy.data.materials.new(tint)
        mat.diffuse_color=(*[(n/255)**2.2 for n in colors[tint]],1)
    o.data.materials.append(bpy.data.materials[tint])
    parts.setdefault(name,[]).append(o)

for name,petal,leaf in [('DaisyBank','fff5d8','92c44e'),('AsterBank','fa96b7','5cab72')]:
    for i in range(7):
        x=rng.uniform(-.28,.28)
        z=rng.uniform(-1.2,1.2)
        for side in [-1,0,1]:
            part(name,x+side*.066,.079,z,(.043,rng.uniform(.104,.175),.059),leaf if side else '498648',side*.63)
    for i in range(4):
        x=rng.uniform(-.27,.27)
        z=(i-1.5)*.56
        h=rng.uniform(.16,.32)
        part(name,x,h*.5,z,(.022,h*.5,.021),'5b943c')
        for j in range(6):
            a=j*math.pi/3
            part(name,x+.084*math.sin(a),h+.039*math.cos(a),z+.068*math.cos(a),(.05,.048,.063),petal,a)
        part(name,x,h+.036,z-.022,(.065,.066,.067),'ffbc2f')
    for i in range(5):
        part(name,-.52,.007,rng.uniform(-1,1),(rng.uniform(.06,.16),.043,.08),'d5b38a' if i%2 else 'f8d89c')
name='WoodlandFence'
for z in [-1.5,0,1.5]:
    part(name,0,.39,z,(.09,.42,.09),'ae6031',wood=True)
    part(name,0,.785,z,(.119,.06,.118),'e9a44d',wood=True)
    part(name,0,.85,z,(.103,.093,.103),'ffca60')
for y in [.27,.59]:
    part(name,0,y,0,(.063,.074,1.49),'d89048',wood=True)
    for side in [-1,1]:
        for z in [-1.5,0,1.5]:
            part(name,.095*side,y,z,(.027,.04,.04),'713c2a')
name='TrailLight'
part(name,0,.69,0,(.081,.71,.08),'984d2d',wood=True)
for h in [.1,1.26,1.41]:
    part(name,0,h,0,(.126,.053,.128),'ffc457',wood=True)
part(name,0,1.59,0,(.17,.213,.17),'fff6ac',wood=True)
for h in [1.39,1.81]:
    part(name,0,h,0,(.225,.044,.225),'844225',wood=True)
for x in [-.16,.16]:
    for z in [-.16,.16]:
        part(name,x,1.6,z,(.025,.21,.025),'bc7735',wood=True)
part(name,0,1.84,0,(.224,.16,.224),'ce5a36')
part(name,0,2.005,0,(.061,.095,.061),'ffd780')
bpy.context.view_layer.update()
for name in parts:
    export(name, parts,colors,out)
    meta=out/(name+'.bytes.meta')
    if not meta.exists():
        meta.write_text(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nTextScriptImporter:\n  externalObjects: {{}}\n')
