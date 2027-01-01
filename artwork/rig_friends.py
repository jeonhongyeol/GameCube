"""Build the editable Blender armatures plus Unity weights and clips.
blender -b -t 2 --python-exit-code 1 -P artwork/rig_friends.py
"""
from pathlib import Path
from math import sin, cos, pi, radians
from mathutils import Euler, Matrix, Vector
import struct
import bpy
import uuid
import sys

source = Path(__file__).resolve().parent
assets = source.parent / 'Taltalk/Assets/Taltalk/Resources/Taltalk'
out = assets / 'Rigs'
out.mkdir(exist_ok=True)
names = 'Bunny Koala LionCub Puffin TigerCub Duckling Elephant Otter Calf PandaCub Giraffe Bee Seal StarFox Puppy Lamb'.split()
legacy = {'Bunny','Bee','Puffin','StarFox'}
bones = ['Body','Head','Arm.L','Arm.R','Foot.L','Foot.R','Eye.L','Eye.R','Wing.L','Wing.R','Ear.L','Ear.R','Tail','Trunk']
parents = [-1,0,0,0,0,0,1,1,0,0,1,1,0,1]
# A single action strip shared by all 16 armatures. End poses meet the next idle.
clips = [('Idle',72),('Wave',36),('Cheer',24),('Run',16)]
export_only = '--' in sys.argv and 'export' in sys.argv[sys.argv.index('--')+1:]
if not export_only:
    bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.fps = 24
scene.frame_start = 1
scene.frame_end = sum(n for _,n in clips)

def meta(path, folder=False):
    m = Path(str(path)+'.meta')
    if not m.exists():
        kind = 'folderAsset: yes\nDefaultImporter' if folder else 'TextScriptImporter'
        m.write_text(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n{kind}:\n  externalObjects: {{}}\n')

def pose(clip, f, length):
    a = 2*pi*f/length
    pulse = sin(a/2)**2
    run = sin(a*2) if clip=='Run' else 0
    cheer = pulse if clip=='Cheer' else 0
    wave = pulse**.55 if clip=='Wave' else 0
    blink = max(.085,1-max(0,1-abs(f-48)/2)**1.5) if clip=='Idle' else 1
    chest = .025*(1-cos(2*a)) + .07*cheer
    yield (0,0,2*run), 1+chest
    yield (3.5*sin(a*2)+5*cheer,7*sin(a),4*sin(a)+6*wave), 1
    for s in (-1,1):
        greeting = (69+20*sin(3*a))*wave if s==1 else 0
        yield (s*35*run,0,s*(-69+greeting+76*cheer+5*sin(2*a))), 1
    for s in (-1,1):
        yield (-s*34*run,0,s*5*cheer), 1
    for _ in range(2):
        yield (0,0,0), blink
    for s in (-1,1):
        yield (0,s*27*sin(a*max(2,length//6)),0), 1
    for s in (-1,1):
        yield (0,0,s*(4*sin(3*a)+9*cheer)), 1
    yield (0,22*sin(3*a),11*sin(2*a)), 1
    yield (6*sin(a*2),0,12*sin(a)+19*cheer), 1

def islands(n, faces):
    # Keep each separate, rounded part intact, including eye reflections and paw pads.
    roots = list(range(n))
    def root(i):
        while i != roots[i]:
            roots[i] = roots[roots[i]]
            i = roots[i]
        return i
    for a,b,c in faces:
        roots[root(a)] = root(b)
        roots[root(c)] = root(b)
    groups = {}
    for i in range(n):
        groups.setdefault(root(i), []).append(i)
    return groups.values()

def joint(name, x,h,z, span, head):
    side = int(x>0)
    # The lowest four locks of the mane sit below the neck height cutoff.
    if name in ('LionCub','Lamb') and abs(z-.1)<.005 and .40<span<.45 and h>.60: return 1
    if h<.23 and z<0: return 4+side
    if z>.39: return 12
    if name in ('Bee','StarFox') and z>.11 and abs(x)>.58: return 8+side
    if abs(abs(x)-.46)<.03 and z<0 and .46<h<.6: return 2+side
    if name=='Elephant' and abs(x)<.17 and z<-.52: return 13
    if abs(abs(x)-.254)<.061 and abs(h-head-.04)<.076 and z<-.47 and span<.27: return 6+side
    if name in ('Bunny','StarFox','Bee') and h>1.44: return 10+side
    if name in ('Elephant','Puppy') and abs(x)>.6 and h>1: return 10+side
    if h>head-.415 or (abs(x)>.49 and h>.68): return 1
    return 0

def build(name):
    buf=(assets/'Models'/(name+'.bytes')).read_bytes()
    magic,n,m=struct.unpack_from('<4sII',buf)
    assert magic==b'TRN1'
    verts=list(struct.iter_unpack('<6f4B',buf[12:12+n*28]))
    faces=list(struct.iter_unpack('<3H',buf[12+n*28:]))
    head=1.03 if name in legacy else 1.42 if name=='Giraffe' else 1.04 if name=='Seal' else 1.13
    arm=bpy.data.armatures.new(name)
    rig=bpy.data.objects.new(name,arm)
    bpy.context.collection.objects.link(rig)
    rig.show_in_front=True
    bpy.context.view_layer.objects.active=rig
    bpy.ops.object.mode_set(mode='EDIT')
    pivots=[(0,.16,0),(0,head-.34,0)]
    for x,h,z in [(.335,.435,-.10),(.30,.23,-.09),(.254,head+.04,-.5),
                  (.49,.64,.16),(.46,head+.22,0)]:
        pivots.extend([(s*x,h,z) for s in (-1,1)])
    pivots.extend([(0,.38,.32),(0,head-.08,-.53)])
    for i,(x,h,z) in enumerate(pivots):
        bone=arm.edit_bones.new(bones[i])
        bone.head=(x,z,h)
        bone.tail=(x,z,h+.15)
        if i: bone.parent=arm.edit_bones[bones[parents[i]]]
    bpy.ops.object.mode_set(mode='OBJECT')
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata([(v[0],v[2],v[1]) for v in verts],[],faces)
    mesh.polygons.foreach_set('use_smooth',[True]*len(faces))
    paint=mesh.color_attributes.new(name='Coat',type='FLOAT_COLOR',domain='POINT')
    paint.data.foreach_set('color',[(c/255)**2.2 for v in verts for c in v[6:]])
    obj=bpy.data.objects.new(name+' coat',mesh)
    bpy.context.collection.objects.link(obj)
    obj.parent=rig
    mod=obj.modifiers.new('Friend skin','ARMATURE')
    mod.object=rig
    groups=[obj.vertex_groups.new(name=b) for b in bones]
    for group in islands(n, faces):
        bounds=[(min(axis),max(axis)) for axis in zip(*(verts[i][:3] for i in group))]
        x,h,z=[(lo+hi)/2 for lo,hi in bounds]
        j=joint(name,x,h,z,bounds[0][1]-bounds[0][0],head)
        if j == 13:
            for i in group:
                t=min(1,max(.18,(pivots[j][1]-verts[i][1])/.18+.58))
                groups[j].add([i],t,'REPLACE')
                if t<1: groups[parents[j]].add([i],1-t,'REPLACE')
        else:
            groups[j].add(group,1,'REPLACE')
    return rig

def export_skin(name):
    arm=bpy.data.objects[name].data
    obj=bpy.data.objects[name+' coat']
    mesh=obj.data
    # Upgrade the existing editable file on export too, without resetting hand-authored poses.
    if export_only and name in ('LionCub','Lamb'):
        for group in islands(len(mesh.vertices), (face.vertices for face in mesh.polygons)):
            bounds=[(min(axis),max(axis)) for axis in zip(*(mesh.vertices[i].co for i in group))]
            x,z,h=[(lo+hi)/2 for lo,hi in bounds]
            if abs(z-.1)<.005 and .40<bounds[0][1]-bounds[0][0]<.45 and h>.60:
                obj.vertex_groups['Body'].remove(group)
                obj.vertex_groups['Head'].add(group,1,'REPLACE')
    n=len(mesh.vertices)
    buf=(assets/'Models'/(name+'.bytes')).read_bytes()
    assert struct.unpack_from('<I',buf,4)[0]==n
    assert [g.name for g in obj.vertex_groups]==bones
    path=out/(name+'.bytes')
    meta(path)
    used=set()
    with path.open('wb') as file:
        file.write(struct.pack('<4sII',b'RIG1',n,len(bones)))
        for i,key in enumerate(bones):
            b=arm.bones[key]
            assert (b.parent.name if b.parent else None)==(bones[parents[i]] if i else None)
            v=b.head_local
            file.write(struct.pack('<b3f',parents[i],v.x,v.z,v.y))
        for vertex in mesh.vertices:
            x,h,z=struct.unpack_from('<3f',buf,12+vertex.index*28)
            assert (vertex.co-Vector((x,z,h))).length < .0001, 'Rebuild TRN1 after geometry edits'
            weights=sorted((w for w in vertex.groups if w.weight>0),key=lambda w:-w.weight)
            assert 1<=len(weights)<=2 and abs(sum(w.weight for w in weights)-1)<.0001
            first=weights[0]
            used.add(first.group)
            file.write(bytes((first.group,weights[-1].group,round(first.weight*255))))
    print(name,sorted(used), flush=True)
    assert set(range(8))<=used

meta(out,True)
if export_only:
    master=bpy.data.objects[names[0]]
else:
    actors=[build(name) for name in names]
    master=actors[0]
    frame=1
    for clip,length in clips:
        scene.timeline_markers.new(clip,frame=frame)
        for f in range(length):
            for key,(angles,scale) in zip(bones,pose(clip,f,length)):
                pb=master.pose.bones[key]
                x,y,z=map(radians,angles)
                pb.rotation_quaternion=Euler((-x,-y,z)).to_quaternion()
                pb.scale=(1,scale,1)
                pb.keyframe_insert(data_path='rotation_quaternion',frame=frame)
                pb.keyframe_insert(data_path='scale',frame=frame)
            frame+=1
    master.animation_data.action.name='Trail greetings'
    for actor in actors[1:]:
        actor.animation_data_create().action=master.animation_data.action

    for i,rig in enumerate(actors):
        rig.location=((i%4-1.5)*2.42,0,(1.5-i//4)*2.4-1)
        rig.show_in_front=False
    scene.frame_set(1)
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(source/'TrailFriends.blend'),compress=True)

for name in names:
    export_skin(name)

# Vertices switch from Blender XYZ to Unity XZY. Convert each posed bone's
# local delta back into the unrotated Unity rest basis before serializing.
swap=Matrix(((1,0,0),(0,0,1),(0,1,0)))
frames=out/'Motion.bytes'
meta(frames)
with frames.open('wb') as file:
    file.write(struct.pack('<4sII4B',b'ACT1',len(bones),scene.render.fps,*[n for _,n in clips]))
    for f in range(1,scene.frame_end+1):
        scene.frame_set(f)
        for key in bones:
            pb=master.pose.bones[key]
            base=swap @ pb.bone.matrix_local.to_3x3()
            q=(base @ pb.rotation_quaternion.to_matrix() @ base.transposed()).to_quaternion()
            file.write(struct.pack('<5f',q.x,q.y,q.z,q.w,pb.scale.y))
scene.frame_set(1)
