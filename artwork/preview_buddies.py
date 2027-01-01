"""blender -b --python-exit-code 1 -P artwork/preview_buddies.py -- /tmp/friends.png"""
import bpy
import math
from pathlib import Path
import sys
import struct
from mathutils import Vector

bpy.ops.wm.read_factory_settings(use_empty=True)
assets=Path(__file__).resolve().parents[1]/'Taltalk/Assets/Taltalk/Resources/Taltalk/Models'
scene=bpy.context.scene
scene.render.engine='CYCLES'
scene.cycles.samples=16
scene.cycles.max_bounces=1
scene.cycles.use_denoising=False
scene.render.resolution_x=1500
scene.render.resolution_y=1240
scene.render.resolution_percentage=100
scene.view_settings.view_transform='Standard'
scene.world=bpy.data.worlds.new('Studio')
scene.world.color=(.55,.52,.50)
bpy.ops.object.camera_add(location=(0,-28,3.4))
camera=scene.camera=bpy.context.object
camera.rotation_euler=(-camera.location).to_track_quat('-Z','Y').to_euler()
camera.data.type='ORTHO'
camera.data.ortho_scale=12.2
for loc,power in [((-4,-7,7),790),((6,-5,2),370)]:
    bpy.ops.object.light_add(type='AREA',location=loc)
    bulb=bpy.context.object
    bulb.rotation_euler=(-bulb.location).to_track_quat('-Z','Y').to_euler()
    bulb.data.energy=power*.49
    bulb.data.size=4

def shelf(z,y,w,h,c):
    bpy.ops.mesh.primitive_cube_add(location=(0,y,z))
    o=bpy.context.object
    o.scale=(6,w,h)
    mat=bpy.data.materials.new('Wood')
    mat.diffuse_color=(*c,1)
    o.data.materials.append(mat)
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    m=o.modifiers.new('Soft edge','BEVEL')
    m.width=.028
    m.segments=3

shelf(0,1.42,.05,7,(.92,.81,.72))
mat=bpy.data.materials.new('Game colors')
mat.use_nodes=True
attr=mat.node_tree.nodes.new('ShaderNodeVertexColor')
attr.layer_name='Coat'
bsdf=mat.node_tree.nodes.get('Principled BSDF')
mat.node_tree.links.new(attr.outputs[0],bsdf.inputs['Base Color'])
bsdf.inputs['Roughness'].default_value=.54
sys.path.insert(0,str(Path(__file__).resolve().parent))
from sheet_friends import palette
names=list(palette)[:20]  # original two sheets
if "--bunny" in sys.argv:
    names=["LilacBunny"]
    camera.data.ortho_scale=3.3
    scene.render.resolution_x=720
    scene.render.resolution_y=640
for i,name in enumerate(names):
    buf=(assets/(name+'.bytes')).read_bytes()
    _,n,m=struct.unpack_from('<4sII',buf)
    verts=list(struct.iter_unpack('<6f4B',buf[12:12+28*n]))
    faces=list(struct.iter_unpack('<3H',buf[12+28*n:]))
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata([(v[0],v[2],v[1]) for v in verts],[],[(a,c,b) for a,b,c in faces])
    mesh.materials.append(mat)
    mesh.polygons.foreach_set('use_smooth',[True]*len(faces))
    mesh.normals_split_custom_set_from_vertices([(v[3],v[5],v[4]) for v in verts])
    paint=mesh.color_attributes.new(name='Coat',type='FLOAT_COLOR',domain='POINT')
    paint.data.foreach_set('color',[(c/255)**2.2 for v in verts for c in v[6:]])
    actor=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(actor)
    height=max(v[1] for v in verts)
    scale=min(1.12,1.98/height)
    actor.scale=(scale,)*3
    base=2.48-2.34*(i//5)
    if len(names)==1: base=-1.02
    actor.location=((i%5-2)*2.4 if len(names)>1 else 0,0,base)
    actor.rotation_euler.z=math.radians([10,5,0,-5,-10][i%5])
    if i%5==0:
        shelf(base-.061,.04,1.22,.061,(.96,.63,.39))
scene.render.filepath=sys.argv[sys.argv.index('--')+1]
bpy.ops.render.render(write_still=True)
