"""From the repository root run blender -b -t 4 --python-exit-code 1 -P artwork/build_claw.py"""
import math
import sys
from pathlib import Path
import uuid
import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).parent))
from mesh_export import export

directory = Path('Taltalk/Assets/Taltalk/Resources/Taltalk/Models').resolve()
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.samples = 48
scene.cycles.max_bounces = 2
scene.cycles.use_denoising = False
scene.render.film_transparent = True
scene.render.resolution_percentage = 100
scene.render.use_file_extension = False
scene.world = bpy.data.worlds.new('Daylight')
scene.world.color = (.62,.66,.76)
scene.view_settings.view_transform = 'Khronos PBR Neutral'
materials, colors, parts = {}, {}, {}
for key, color in dict(oak='b36438',nut='753925',maple='efa459',gold='ffbf4f',cream='ffebbd',
                       lamp='fff7ce',sky='45759a',blue='36527e',jade='218a89',mint='77daca',
                       rose='fa7462',wine='a5383d',steel='bdd6e7',ink='344358').items():
    rgb = tuple(bytes.fromhex(color))
    colors[key] = rgb
    mat = materials[key] = bpy.data.materials.new(key)
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get('Principled BSDF')
    mat.diffuse_color = (*[(v/255)**2.2 for v in rgb],1)
    shader.inputs['Base Color'].default_value = mat.diffuse_color
    shader.inputs['Roughness'].default_value = .32
    if key in ('gold','steel'):
        shader.inputs['Metallic'].default_value = .38
    if key == 'lamp':
        shader.inputs['Emission Color'].default_value = mat.diffuse_color
        shader.inputs['Emission Strength'].default_value = 2

def finish(key):
    obj = bpy.context.object
    obj.data.materials.append(materials[key])
    obj.name = group+' '+key
    parts.setdefault(group,[]).append(obj)
    return obj

# Coordinates are horizontal, height and distance toward the player.
def box(key,x,h,d,w,b,t,r=.055,angle=0):
    bpy.ops.mesh.primitive_cube_add(location=(x,-d,h),scale=(w/2,t/2,b/2))
    obj = finish(key)
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    obj.rotation_euler.y = math.radians(angle)
    bevel = obj.modifiers.new('Roundover','BEVEL')
    bevel.width, bevel.segments = r, 3
    for face in obj.data.polygons:
        face.use_smooth = True
    obj.modifiers.new('Soft edges','WEIGHTED_NORMAL')

def pearl(key,x,h,d,w,b=None,t=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=10,location=(x,-d,h))
    obj = finish(key)
    obj.scale = (w,t or w,b or w)
    for face in obj.data.polygons:
        face.use_smooth = True

def star(key,x,h,d,r,n=5):
    verts = []
    for z in [-.045,.045]:
        for i in range(n*2):
            a = i*math.pi/n
            l = r if i%2==0 else r*.52
            verts.append((l*math.sin(a),z,l*math.cos(a)))
    m = 2*n
    faces = [list(reversed(range(m))),list(range(m,2*m))]
    faces += [(i,(i+1)%m,(i+1)%m+m,i+m) for i in range(m)]
    mesh = bpy.data.meshes.new('Star')
    mesh.from_pydata(verts,[],faces)
    obj = bpy.data.objects.new('Star',mesh)
    scene.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.location = (x,-d,h)
    finish(key)
    bevel = obj.modifiers.new('Sugar edge','BEVEL')
    bevel.width, bevel.segments = .03, 2

group = 'ClawCabinet'
box('nut',0,0,-1.08,7.36,4.92,.48,.21)
box('blue',0,0,-.85,6.85,4.35,.2)
for i in range(-6,7):
    box('sky',i*.5,0,-.78,.5,4.07,.18,.088)
    for j in range(3):
        star('cream' if j==2 else 'mint',i*.5,j*1.03-.96+.16*math.cos(i*3+j),-.61,.062+.036*((i+j)%3),4)
box('ink',0,1.83,.16,6.72,.21,.27)
box('steel',0,1.8,.32,6.72,.083,.09)
for s in [-1,1]:
    box('nut',s*2.95,-2.56,0,.94,.46,1.7,.19)
    box('gold',s*2.95,-2.6,.7,.86,.10,.36)
    box('oak',s*3.46,0,0,.52,4.86,2.23,.2)
    box('maple',s*3.46,0,1.09,.43,4.42,.22,.105)
    box('jade',s*3.46,0,1.21,.28,3.98,.12)
    box('mint',s*3.46,0,1.27,.14,3.8,.055)
    for k in [-1,1]:
        box('gold',s*3.46,k*1.65,0,.6,.22,2.58,.10)
        pearl('cream',s*3.46,k*1.44,1.31,.082)
for h in [2.27,-2.07]:
    box('nut',0,h,0,7.66,.86,2.53,.23)
    box('maple',0,h+.05,.02,7.62,.81,2.57,.22)
    box('gold',0,h+.04,1.24,7.37,.63,.26,.13)
    box('jade',0,h+.04,1.34,7.24,.52,.21,.1)
    box('mint',0,h+.18,1.432,7,.065,.04)
box('cream',0,-1.72,0,7.43,.16,2.45,.075)
for s in [-1,1]:
    for i in range(6):
        x = s*(1.12+i*.43)
        pearl('oak',x,2.31,1.46,.139)
        pearl('lamp',x,2.31,1.52,.104)
    for i in range(3):
        box('cream',s*(.52-i*.06),2.38-i*.093,1.48,.84-i*.14,.091,.11,.045,-s*9)
        box('ink',s*1.65,-1.92-i*.111,1.45,.68,.06,.065)
    for i in range(2):
        star('lamp',s*(.55+.29*i),-2.02,1.48,.14-.035*i,4)
    pearl('gold',s*2.78,-2.04,1.49,.26,.26,.10)
    pearl('wine',s*2.78,-2.04,1.57,.2,.2,.09)
    pearl('rose',s*2.78,-2.01,1.62,.172,.17,.10)
    pearl('cream',s*2.84,-1.95,1.70,.035)
pearl('oak',0,2.30,1.51,.49,.49,.12)
pearl('cream',0,2.30,1.58,.43,.43,.09)
star('gold',0,2.29,1.7,.395)
for s in [-1,1]:
    pearl('nut',s*.086,2.31,1.76,.026,.044,.02)
    pearl('rose',s*.136,2.25,1.76,.04,.025,.02)
star('gold',0,-2.04,1.51,.28)

group = 'ClawHead'
box('ink',0,.135,0,.38,.31,.35,.10)
box('gold',0,.16,.11,.54,.26,.37,.11)
box('rose',0,.04,.2,.61,.23,.34,.105)
star('cream',0,.085,.43,.135)
for side, group in [(-1,'ClawLeft'),(1,'ClawRight')]:
    box('steel',side*.125,-.13,0,.105,.42,.13,.05,-side*44)
    box('steel',side*.242,-.39,0,.104,.30,.14,.05,side*16)
    pearl('ink',side*.28,-.28,0,.083)
    pearl('gold',side*.28,-.28,.055,.056)
    pearl('gold',side*.20,-.53,0,.08)
    pearl('ink',0,0,0,.092)
    pearl('gold',0,0,.055,.069)

bpy.context.view_layer.update()
for group in parts:
    export(group,parts,colors,directory)
for name in [*parts,'CabinetView','GripperView']:
    meta = directory/(name+'.bytes.meta')
    if not meta.exists():
        meta.write_text(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nTextScriptImporter:\n  externalObjects: {{}}\n')
for side,group in [(-1,'ClawLeft'),(1,'ClawRight')]:
    for obj in parts[group]:
        obj.location += Vector((side*.20,-1.15,1.08))
for obj in parts['ClawHead']:
    obj.location += Vector((0,-1,1.08))
bpy.ops.object.camera_add(location=(0,-14,0),rotation=(math.pi/2,0,0))
camera = scene.camera = bpy.context.object
camera.data.type = 'ORTHO'
camera.data.sensor_fit = 'HORIZONTAL'
for pos,energy in [((-4,-6,6),550),((5,-4,2),280)]:
    bpy.ops.object.light_add(type='AREA',location=pos)
    light = bpy.context.object
    light.rotation_euler = (-light.location).to_track_quat('-Z','Y').to_euler()
    light.data.energy,light.data.size = energy,5
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(Path('artwork/ClawCabinet.blend').resolve()),compress=True)

def render(path,w,h,scale):
    scene.render.resolution_x,scene.render.resolution_y = w,h
    camera.data.ortho_scale = scale
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)

def visible(cabinet,arm):
    for group,items in parts.items():
        for obj in items:
            obj.hide_render = not (cabinet if group=='ClawCabinet' else arm)
visible(False,True)
camera.location.z = 1.08
render(directory/'GripperView.bytes',192,192,1.3)
visible(True,False)
camera.location.z = 0
render(directory/'CabinetView.bytes',1092,784,7.8)
visible(True,True)
group = 'Preview'
box('ink',0,1.61,1,.075,.51,.08)
with bpy.data.libraries.load(str(Path('artwork/PlushCollection.blend').resolve())) as (src,dst):
    dst.collections = [next(c for c in src.collections if c.startswith(k)) for k in ('042','053','064')]
for i,col in enumerate(dst.collections):
    scene.collection.children.link(col)
    root = next(o for o in col.objects if o.type=='EMPTY')
    root.location = ((i-1)*2.06,0,-.75)
    root.scale = (1.27,)*3
render(Path('claw-preview.png').resolve(),936,672,7.8)
