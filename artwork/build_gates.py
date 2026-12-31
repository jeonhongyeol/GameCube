"""Blender 4.3. Run from the repository root with blender -b -P artwork/build_gates.py."""
import bpy
from pathlib import Path
import sys, uuid
from math import sin, cos, pi, tau
from mathutils import Vector
root = Path(__file__).resolve().parent
sys.path.insert(0,str(root))
from mesh_export import export

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0
dest = root.parent / 'Taltalk/Assets/Taltalk/Resources/Taltalk/Models'
parts, colors = {}, {}
gold, honey, wood, bark, cream = 'ffcf56','e99735','a25a32','6a3627','fff3bd'
jade = '1e9090'

def paint(obj, color, bevel=0):
    if color not in colors:
        colors[color] = tuple(bytes.fromhex(color))
        mat = bpy.data.materials.new(color)
        mat.diffuse_color = (*[(v/255)**2.2 for v in colors[color]],1)
        mat.roughness = .56
    obj.data.materials.append(bpy.data.materials[color])
    if bevel:
        rim = obj.modifiers.new('Carved edge', 'BEVEL')
        rim.width, rim.segments = bevel, 2
        for poly in obj.data.polygons:
            poly.use_smooth = True
        obj.modifiers.new('Smooth planes','WEIGHTED_NORMAL')
    else:
        for poly in obj.data.polygons: poly.use_smooth=True
    parts.setdefault(group,[]).append(obj)
    return obj

def block(x,h,d,w,y,z,c,angle=0,bevel=.04):
    bpy.ops.mesh.primitive_cube_add(location=(x,d,h))
    obj = bpy.context.object
    obj.scale = (w/2,z/2,y/2)
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    obj.rotation_euler.y = -angle
    return paint(obj,c,bevel)

def oval(x,h,d,w,y,z,c,angle=0):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12,ring_count=6,location=(x,d,h))
    obj = bpy.context.object
    obj.scale = w,z,y
    obj.rotation_euler.y = -angle
    return paint(obj,c)

def flower(x,h,d,r,c):
    for i in range(5):
        a=i*tau/5
        oval(x+r*.59*cos(a),h+r*.59*sin(a),d,.51*r,.34*r,.21*r,c,a)
    oval(x,h,d-.06,.41*r,.41*r,.27*r,gold)

def medal(x,h,d,r,back):
    oval(x,h,d,r,r,.105,honey)
    oval(x,h,d-.044,r*.89,r*.89,.105,gold)
    oval(x,h,d-.078,r*.76,r*.76,.105,back)
    for i in range(5):
        a=i*tau/5+pi*.5
        oval(x+.28*r*cos(a),h+.28*r*sin(a),d-.17,r*.41,r*.19,.05,cream,a)
    oval(x,h,d-.19,.29*r,.29*r,.07,gold)

def arc(rise,base,thickness,depth,d,c,segments,breaks=0):
    # Rounded elliptical arch with a constant-height passage through its centre.
    for k in range(segments):
        a,b=(k+breaks)*pi/segments,(k+1-breaks)*pi/segments
        x1,h1=2.22*cos(a),base+rise*sin(a)
        x2,h2=2.22*cos(b),base+rise*sin(b)
        v=Vector((x2-x1,h2-h1))
        block((x1+x2)/2,(h1+h2)/2,d,v.length+(.045 if not breaks else 0),thickness,depth,
              c[k%len(c)],Vector((1,0)).angle_signed(v)*-1,min(.052,depth*.2))

def leaf(x,h,d,size,angle,c):
    # Raised centre vein and tapered ends on both sides of the canopy.
    v,f=[],[]
    for i in range(9):
        t=i/8
        for s in (-1,0,1):
            u=t*size
            w=(.01+sin(pi*t)**.8)*size*s*.23
            v.append((x+cos(angle)*u-sin(angle)*w,d-.11*sin(t*pi)+abs(w)*.45,
                      h+sin(angle)*u+cos(angle)*w-.18*t*t))
        if i:
            for j in (0,1):
                n=3*(i-1)+j
                f.append((n,n+3,n+4,n+1))
    mesh=bpy.data.meshes.new('Leaf')
    mesh.from_pydata(v,[],f)
    obj=bpy.data.objects.new('Leaf',mesh)
    bpy.context.collection.objects.link(obj)
    obj.modifiers.new('Leaf underside','SOLIDIFY').thickness=.028
    paint(obj,c)

def lantern(x,h):
    block(x,h+.44,-.24,.04,.75,.04,bark,bevel=.009)
    block(x,h,-.24,.245,.34,.245,'ffdf78')
    for a in [-1,1]:
        block(x+a*.13,h,-.36,.036,.37,.04,wood,bevel=.009)
        block(x,h+a*.184,-.24,.345,.075,.345,bark,bevel=.02)
    oval(x,h+.245,-.24,.121,.09,.12,honey)

def gate(region):
    for s in [-1,1]:
        x=2.22*s
        if region==0:
            block(x,1.4,0,.49,2.84,.56,wood,s*.025)
            for offset in (-.13,0,.13):
                oval(x+offset,1.4,-.274,.029,.92,.022,'cb7842',s*.025)
            for h in [.42,2.43]:
                block(x,h,0,.59,.14,.65,honey)
            for i in range(7):
                a=i*1.28
                oval(x+.263*cos(a),.6+.256*i,.29*sin(a),.21,.095,.09,['6aab40','a2cc4a'][i%2],a*.53)
            for i in range(4):
                oval(x+s*(i-1.5)*.265,2.93-.135*abs(i-1.6),0,.48,.43,.47,
                     ['628d35','83b43e','a4c648','8ab842'][i])
            for i in range(3):
                flower(x+(i-1)*.39,2.88+.14*(i%2),-.465,.19,['ff8880',cream,'ffa75d'][i])
            lantern(x-s*.59,2.34)
        if region==1:
            for i in range(6):
                block(x,.23+i*.435,0,.69-i*.044,.441,.8-i*.038,
                      ['ba5536','e77d42','ee9655'][i%3],s*.018*(-1)**i,.067)
            for h in (.54,2.4):
                block(x,h,0,.81,.19,.85,jade)
                for j in [-1,1]:
                    block(x,h+j*.103,0,.83,.045,.88,gold,bevel=.015)
            block(x,1.45,-.38,.405,.405,.105,honey,.785)
            block(x,1.45,-.45,.29,.29,.09,'48cecc',.785)
            oval(x,2.83,0,.36,.39,.34,jade)
            oval(x,3.23,0,.081,.145,.08,gold)
        if region==2:
            block(x,1.48,0,.51,2.96,.58,'f9d893')
            for y in [.65,2.28,2.89]:
                block(x,y,0,.65,.126,.73,'bd5037')
            for i in range(3):
                block(x,3.02+.146*i,0,1.11-.25*i,.196,1-.18*i,['b14639','ea6952','ff9367'][i])
            oval(x,3.51,0,.122,.136,.122,gold)
            for i in range(8):
                a=i*pi/4
                oval(x+.30*cos(a),2.26+.30*sin(a),-.365,.24,.107,.065,cream,a)
            oval(x,2.26,-.43,.20,.20,.125,'f1a235')
        if region==3:
            for i in range(5):
                block(x,.28+i*.535,0,.71-.023*i,.535,.77,['266662','3c9182','7bb487'][i%3],s*.03*(-1)**i,.082)
            for y in [.48,2.52]:
                block(x,y,0,.82,.142,.90,gold)
            for i in range(7):
                a=i*pi/6-.35
                leaf(x,2.66,-.2,1.04-(i%2)*.28,.45+i*.37,['327549','62b343','82d464'][i%3])
            for i in range(3):
                oval(x+.18*(i-1),2.81+.09*(i%2),-.52,.13,.32,.106,['ff594a','ffbb27','ff7156'][i],-.58*(i-1))
            lantern(x-s*.56,2.51)
        block(x,.178,0,.87,.39,.94,['855139','aa4d33','975437','275a58'][region],bevel=.085)
        for i in range(5):
            a=pi*(i+.5)/5
            oval(x+.52*cos(a),.128,-.5*sin(a),.24,.18+.07*(i%2),.244,
                 ['76a336','e69247','87b944','24825e'][region])
        if region!=1:
            flower(x+.29*s,.36,-.48,.192,['ff7877',cream,'fffbee','ef61aa'][region])
    if region==0:
        arc(.83,2.67,.38,.5,0,[bark],14)
        arc(.83,2.73,.17,.12,-.25,[honey],14)
        for i in range(11):
            x=(i-5)*.34
            oval(x,3.68-.096*x*x,0,.35,.253,.34,['84b643','b2d951','5a9e45'][i%3])
    if region==1:
        arc(1.04,2.53,.55,.64,0,['f8b65b','e98946','ffcb77'],13,.006)
        arc(.998,2.38,.10,.09,-.33,[jade],15)
    if region==2:
        for side in [-1,1]:
            block(1.13*side,3.24,0,2.62,.34,.68,'9a432b',-side*.28)
            block(1.13*side,3.36,-.02,2.726,.176,.79,'ed6144',-side*.28)
            block(side*1.13,2.99,-.26,2.49,.043,.044,bark,-side*.28,.01)
            for j in range(4):
                x=side*(.53+j*.38)
                block(x,3.218-.29*abs(x),-.307,.24,.24,.077,
                      [jade,'ffcf52','ef6652','86be51'][j],pi/4)
    if region==3:
        arc(.78,2.59,.38,.57,0,['276e60','479889'],11)
        for i in range(13):
            x=(i-6)*.253
            leaf(x,3.60-.045*x*x,-.26,.51+.075*(i%3),-.68-(i%2)*1.84,['44943b','83c840','298354'][i%3])
    medal(0,[3.48,3.58,3.56,3.42][region],-.48,.414,['d9563a',jade,'368bb2','b04574'][region])

def door(side):
    # Hinge origin. Each half turns toward the far side of the path.
    for i in range(6):
        x=side*(.196+i*.308)
        y=1.09+.32*(i/5)**2
        block(x,.124+y/2,0,.291,y,.118,['bf7140','d38a4c','e39b56'][i%3])
        oval(x,.124+y,0,.145,.105,.059,'efb361')
    for h in [.31,.914]:
        block(side*.962,h,-.085,1.916,.154,.113,bark)
        for x in [.146,1.776]:
            oval(side*x,h,-.15,.054,.054,.037,gold)
    block(side*.95,.627,-.105,1.656,.118,.098,wood,.384*side)
    block(side*1.78,.75,-.158,.15,1.414,.113,honey)
    medal(side*1.48,1.10,-.154,.226,jade)

for i in range(4):
    group='Passage'+str(i)
    gate(i)
for side in [1,-1]:
    group='LatchLeft' if side==1 else 'LatchRight'
    door(side)
bpy.context.view_layer.update()
for name,items in parts.items():
    export(name,parts,colors,dest)
    meta=dest/(name+'.bytes.meta')
    if not meta.exists():
        meta.write_text(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nTextScriptImporter:\n  externalObjects: {{}}\n')
    pivot=bpy.data.objects.new(name,None)
    bpy.context.collection.objects.link(pivot)
    for obj in items: obj.parent=pivot
    if name.startswith('Passage'):
        pivot.location.x=int(name[-1])*7.7
    else:
        s=1 if name=='LatchLeft' else -1
        pivot.location=(-s*1.93,0,0)
        for f,a in [(1,0),(12,0),(38,98),(46,91),(60,91)]:
            pivot.rotation_euler.z=s*a*pi/180
            pivot.keyframe_insert(data_path='rotation_euler',frame=f)
scene=bpy.context.scene
scene.frame_end=60
scene.render.fps=24
bpy.ops.wm.save_as_mainfile(filepath=str(root/'TrailGates.blend'),compress=True)
