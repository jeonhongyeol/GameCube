"""Build the plush skin library, companion walk cycle and ambient breeze in Blender.
blender -b -t 3 --python-exit-code 1 -P artwork/build_cast.py
"""
import bpy
import struct
import uuid
from math import sin, cos, tau, radians
from mathutils import Euler, Matrix
from pathlib import Path

root = Path(__file__).resolve().parent
assets = root.parent / 'Taltalk/Assets/Taltalk/Resources/Taltalk'
output = assets / 'Rigs'
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.fps = 24
scene.frame_end = 120
bpy.context.preferences.filepaths.save_version = 0

def store(name, data):
    path = output / (name + '.bytes')
    path.write_bytes(data)
    meta = Path(str(path) + '.meta')
    if not meta.exists():
        meta.write_text(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nTextScriptImporter:\n  externalObjects: {{}}\n')

# Joint origins are expressed in the same Unity rest space as the TRN1 assets.
plush = [
    ('Chest', -1, 0,-.51,0), ('Head',0,0,-.126,0),
    ('Arm.L',0,-.209,-.193,-.049), ('Arm.R',0,.209,-.193,-.049),
    ('Wing.L',0,-.235,-.193,.118), ('Wing.R',0,.235,-.193,.118),
    ('Eye.L',1,-.188,.19,-.446), ('Eye.R',1,.188,.19,-.446),
    ('Tail',0,.192,-.454,.23), ('Foot.L',0,-.183,-.50,-.088), ('Foot.R',0,.183,-.50,-.088)]
hero = [
    ('Body',-1,0,0,0), ('Head',0,0,.202,-.025),
    ('Arm.L',0,-.266,-.105,-.048), ('Arm.R',0,.266,-.105,-.048),
    ('Step.L',0,-.176,-.53,-.018), ('Step.R',0,.176,-.53,-.018),
    ('Tail',0,-.197,-.448,.229), ('Pouch',0,-.153,-.348,-.28),
    ('Ear.L',1,-.369,.58,.019), ('Ear.R',1,.369,.58,.019)]

def skeleton(name, layout):
    arm = bpy.data.armatures.new(name)
    rig = bpy.data.objects.new(name, arm)
    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    for label, parent, x,y,z in layout:
        b = arm.edit_bones.new(label)
        b.head = (x,z,y)
        b.tail = (x,z,y+.15)
        if parent >= 0:
            b.parent = arm.edit_bones[layout[parent][0]]
    bpy.ops.object.mode_set(mode='OBJECT')
    arm.display_type = 'STICK'
    return rig

def cuddles(f):
    t = tau*f/120
    wave = sin(min(1,f/42)*tau/2)**2
    blink = max(.09, min(1, abs(f-76)/2))
    yield (1.2*sin(2*t),0,0), 1+.009*(1-cos(2*t))
    yield (3.5*sin(2*t),6*sin(t),3.5*sin(t)+5*wave), 1
    for s in (-1,1):
        lift = wave*(43+14*sin(8*t)) if s==1 else 0
        yield (-9*wave,0,s*(2.5*sin(2*t)+lift)),1
    for s in (-1,1):
        yield (0,s*(14+6*wave)*sin(7*t),s*3*sin(7*t)),1
    for _ in range(2):
        yield (0,0,0), blink
    yield (0,18*sin(3*t),9*sin(2*t)),1
    for s in (-1,1):
        yield (-4*wave,0,s*3*wave),1

def trot(f):
    t = tau*f/12
    yield (-6+2*cos(2*t),6*sin(t),3*cos(t)),1
    yield (4-3*cos(2*t-.65),-5*sin(t),-3*cos(t)),1
    for s in (-1,1):
        yield (s*33*sin(t-.19),s*5, s*(9+4*cos(t*2))),1
    for s in (-1,1):
        yield (-s*38*sin(t),0,s*3),1
    yield (7*sin(2*t-.48),18*sin(t-.62),7*cos(2*t)),1
    yield (8*sin(t*2-.73),0,6*sin(t-.55)),1
    for s in (-1,1):
        yield (7*cos(2*t-.56),0,s*4*sin(2*t-.56)),1

def clip(rig, layout, count, func):
    for f in range(count+1):
        for joint,(angles,scale) in zip(layout,func(f),strict=True):
            p = rig.pose.bones[joint[0]]
            x,y,z = map(radians, angles)
            p.rotation_quaternion = Euler((-x,-y,z)).to_quaternion()
            p.scale = (1,scale,1)
            p.keyframe_insert(data_path='rotation_quaternion',frame=f+1)
            p.keyframe_insert(data_path='scale',frame=f+1)
    rig.animation_data.action.name = func.__name__
    for curve in rig.animation_data.action.fcurves:
        curve.modifiers.new('CYCLES')
    data = bytearray(struct.pack('<4sII',b'POS1',len(layout),count))
    for label,parent,*_ in layout:
        x,z,y = rig.data.bones[label].head_local
        data.extend(struct.pack('<b3f',parent,x,y,z))
    swap = Matrix(((1,0,0),(0,0,1),(0,1,0)))
    for f in range(count):
        scene.frame_set(f+1)
        for label,*_ in layout:
            p = rig.pose.bones[label]
            base = swap @ p.bone.matrix_local.to_3x3()
            q = (base @ p.rotation_quaternion.to_matrix() @ base.transposed()).to_quaternion()
            data.extend(struct.pack('<5f',q.x,q.y,q.z,q.w,p.scale.y))
    store(rig.name,data)

def assignment(part,x,h,z):
    side = int(x>0)
    if part == 'Base':
        if h > 0:
            if .1 < h < .29 and z < -.42: return 6+side
            return 1
        if h < -.52: return 9+side
        if abs(x) > .27: return 2+side
        return 0
    if part == 'Wings': return 4+side
    if part in ('Ice','Bee'): return int(h > 0)
    if part in ('Tail','Pom'): return 8
    if part in ('Sprinkles','Belly','Lace','Heart','ScoutCoat','Satchel'): return 0
    if part in ('Music','Wand','Macaron','Cookie','Candy','Cane','Stick','Orb','MiniFlower'): return 2
    return 1

def skin(part):
    buf = (assets/'Models'/('Plush'+part+'.bytes')).read_bytes()
    magic,n,m = struct.unpack_from('<4sII',buf)
    assert magic == b'TRN1'
    vertices = list(struct.iter_unpack('<6f4B',buf[12:12+n*28]))
    faces = list(struct.iter_unpack('<3H',buf[12+n*28:]))
    mesh = bpy.data.meshes.new(part)
    mesh.from_pydata([(v[0],v[2],v[1]) for v in vertices],[],faces)
    mesh.polygons.foreach_set('use_smooth',[True]*len(faces))
    # Classify connected pieces together so that stitches cannot tear during a blink.
    parent = list(range(n))
    def find(v):
        while v != parent[v]:
            parent[v] = parent[parent[v]]
            v = parent[v]
        return v
    for a,b,c in faces:
        parent[find(a)] = find(b)
        parent[find(c)] = find(b)
    islands = {}
    for v in range(n):
        islands.setdefault(find(v),[]).append(v)
    indices = bytearray(n)
    for group in islands.values():
        center = [(min(axis)+max(axis))*.5 for axis in zip(*(vertices[v][:3] for v in group))]
        joint = assignment(part,*center)
        for v in group: indices[v] = joint
    assert part != 'Base' or set(indices) == {0,1,2,3,6,7,9,10}
    # One influence per vertex. Rigid accessories store just their parent.
    store('Fit'+part, struct.pack('<4sI',b'FIT1',n) + (indices[:1] if len(set(indices))==1 else indices))
    return mesh,vertices,indices

# Three normalized bending zones. Unity scales the flexible spine to each plant
# and evaluates the small-angle skin in its vertex shader (no per-tree CPU animator).
def gust(f):
    t = tau*f/120
    yield (0,0,.6*sin(t)+.3*sin(2*t)),1
    yield (0,0,1.25*sin(t-.5)+.48*sin(3*t)),1
    yield (0,0,1.75*sin(t-1)+.7*sin(4*t-.8)),1

spine = [('Root',-1,0,0,0), ('Branch',0,0,.36,0), ('Crown',1,0,.70,0)]
wind = skeleton('GroveWind',spine)
wind.location = (-2,0,2.4)
clip(wind,spine,120,gust)
guide = skeleton('GuideWalk',hero)
guide.location = (0,0,2.4)
clip(guide,hero,12,trot)
master = skeleton('PlushPose',plush)
clip(master,plush,120,cuddles)
catalog = [s.split() for s in (assets/'PlushCollection.txt').read_text().splitlines() if s]
parts = {k:skin(k) for k in sorted({k for row in catalog for k in row[7:]})}
# Show sample outfits with their actual thread colours on the shared armature.
for i,num in enumerate([41,53,64,69,88]):
    row = catalog[num-1]
    assert int(row[0]) == num
    rig = master if not i else master.copy()
    if i: bpy.context.collection.objects.link(rig)
    rig.location = ((i-2)*1.58,0,0)
    colors = [bytes.fromhex(hexcode) for hexcode in row[1:7]]
    for k in row[7:]:
        mesh,verts,indices = parts[k]
        obj = bpy.data.objects.new(str(num)+' '+k,mesh.copy())
        bpy.context.collection.objects.link(obj)
        obj.parent = rig
        paint = obj.data.color_attributes.new(name='Thread',type='FLOAT_COLOR',domain='POINT')
        def rgb(v):
            return colors[v[6]] if v[7:9]==(0,1) and v[6]<6 else v[6:9]
        paint.data.foreach_set('color',[c for v in verts for c in (*[(b/255)**2.2 for b in rgb(v)],1)])
        obj.modifiers.new('Toy','ARMATURE').object = rig
        for j,(key,*_) in enumerate(plush):
            group = obj.vertex_groups.new(name=key)
            if j in indices: group.add([v for v,b in enumerate(indices) if b==j],1,'REPLACE')
scene.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Cast.blend'),compress=True)
