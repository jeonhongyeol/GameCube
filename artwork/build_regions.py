"""Blender 4.3: blender -b -t 2 --python-exit-code 1 -P artwork/build_regions.py"""
import bpy, math, random, sys, uuid
from math import sin, cos, pi
from pathlib import Path
from mathutils import Vector
folder = Path(__file__).resolve().parent
sys.path.insert(0,str(folder))
from mesh_export import export
assets = folder.parent/'Taltalk/Assets/Taltalk/Resources/Taltalk'
bpy.ops.wm.read_factory_settings(use_empty=True)
parts, colors = {}, {}

def paint(o, color):
    if color not in colors:
        colors[color] = tuple(bytes.fromhex(color))
        m = bpy.data.materials.new(color)
        m.diffuse_color = (*[(x/255)**2.2 for x in colors[color]],1)
        m.roughness = .78
    o.data.materials.append(bpy.data.materials[color])
    for face in o.data.polygons:
        face.use_smooth = len(face.vertices) <= 4
    if group:
        parts.setdefault(group,[]).append(o)
    return o

def ball(x,y,z,w,d,h,c,tilt=0):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12,ring_count=8,location=(x,y,z))
    obj = bpy.context.object
    obj.scale = (w,d,h)
    obj.rotation_euler.y = tilt
    return paint(obj,c)

def taper(x,y,z,low,high,h,c):
    bpy.ops.mesh.primitive_cone_add(vertices=14,radius1=low,radius2=high,depth=h,location=(x,y,z+h/2))
    obj=bpy.context.object
    mod=obj.modifiers.new('Weathered rim','BEVEL')
    mod.width=min(low*.13,h*.16)
    mod.segments=2
    return paint(obj,c)

def frond(x,y,z,a,length,width,rise,drop,c):
    # Curved leaf with a raised midrib and pointed tip.
    pts, faces = [], []
    for i in range(9):
        t=i/8
        for k in (-1,0,1):
            r=length*t
            w=k*width*(.028+sin(t*pi)**.65)
            pts.append((x+r*cos(a)-w*sin(a),y+r*sin(a)+w*cos(a),
                        z+rise*t-drop*t*t-abs(w)*.42))
        if i:
            for j in (0,1):
                n=3*(i-1)+j
                face=(n,n+3,n+4,n+1)
                faces.append(face)
    mesh=bpy.data.meshes.new('Leaf')
    mesh.from_pydata(pts, [], faces)
    obj=bpy.data.objects.new('Leaf',mesh)
    bpy.context.collection.objects.link(obj)
    mod=obj.modifiers.new('Lamina','SOLIDIFY')
    mod.thickness=.024
    paint(obj,c)

group='RedMesa'
for x,y,s in [(0,0,1),(1.45,.45,.61),(-1.3,.3,.46)]:
    for z,lo,hi,h,c in [(0,1.75,1.22,1.6,'ae5039'),(1.5,1.3,1.16,.66,'d97245'),
        (2.12,1.18,1.12,.32,'f3a660'),(2.39,1.16,.93,1.6,'ca5936'),
        (3.93,1.04,1.08,.42,'ef8646'),(4.27,1.09,.93,.23,'ffbb6d')]:
        taper(x,y,z*s,lo*s,hi*s,h*s,c)
group='BloomCactus'
for x,z,h in [(0,1.05,1.16),(-.58,1.2,.44),(.54,1.48,.44)]:
    ball(x,0,z,.21,.205,h,'379672')
    for i in range(6):
        a=i*pi/3
        ball(x+.137*cos(a),.137*sin(a),z,.086,.087,h*.96,'72bc68')
    if x:
        ball(x*.49,0,z-h*.67,.4,.17,.17,'469963')
    for i in range(5):
        ball(x+.083*cos(1.257*i),.083*sin(1.257*i),z+h,.077,.075,.11,'ff5267',.5*cos(1.257*i))
    ball(x,0,z+h+.075,.063,.06,.06,'ffd456')
group='Agave'
for i in range(12):
    frond(0,0,.02,i*2.4,.6-.03*i,.116,.58+.05*i,.43,['388577','6dba8d','a1cf7b'][i%3])
for i in range(3):
    ball(.42-.33*i,.32,.06,.24,.17,.144,'c57248')
group='FanPalm'
for i in range(12):
    taper(.22*sin(i*.26),0,.33*i,.27-i*.008,.225-i*.008,.43,'85502c' if i%2 else 'a56a35')
for i in range(15):
    frond(0,0,4,i*2.4,2.4-.068*i,.45,1.6+i*.08,2.46,['126657','248340','5bae40'][i%3])
for i in range(3):
    ball(.29*cos(i*2.1),.29*sin(i*2.1),3.86,.19,.18,.25,'dc8228')
group='Heliconia'
for i in range(9):
    frond(0,0,.01,i*2.4,.95-i*.056,.21,1.1+i*.12,1.06,['126e58','209754','84c447'][i%3])
for j in range(5):
    ball((1 if j%2 else -1)*.067,0,.58+j*.12,.085,.108,.184,'ff5523' if j<3 else 'ffb42e',.67*(-1)**j)
group='RainCanopy'
taper(0,0,-.2,.72,.32,6,'684532')
for i in range(7):
    a=i*2.4
    ball(.6*cos(a),.6*sin(a),.47,.94,.3,.34,'664129',-.57).rotation_euler.z=a
    ball(1.6*cos(a),1.6*sin(a),5+.25*i,1.97,1.74,1.56,['115b4d','147251','318d47'][i%3])
    length=1.37+.65*(i%4)
    x,y=2.3*cos(a),2.3*sin(a)
    ball(x,y,5-length/2,.036,.036,length/2,'386a2e')
    for j in range(5):
        ball(x+.07*(-1)**j,y,5-length+.18*j,.108,.068,.17,'80b83c',.49*(-1)**j)
group='WindTower'
taper(0,0,0,1.05,.68,3.75,'ffe6b5')
taper(0,0,3.62,1.12,.08,1.27,'c54a33')
for z in [.18,2.05,3.54]:
    taper(0,0,z,1.12-z*.093,1.12-z*.093,.15,'a95636')
for i in range(6):
    a=i*pi/3
    ball(.80*sin(a),.80*cos(a),2.66,.145,.135,.26,'385469')
ball(0,-.95,.57,.39,.16,.72,'874331')
group='WindSails'
for i in range(4):
    a=i*pi/2
    ball(sin(a)*1.05,0,cos(a)*1.05,.068,.084,1.15,'8b472d',a)
    ball(sin(a)*1.44,-.04,cos(a)*1.44,.236,.065,.88,'fff1c9',a)
ball(0,-.07,0,.276,.19,.276,'f9a337')
group='Toadstools'
for x,y,s in [(0,0,1),(.39,.36,.73),(-.21,.6,.47)]:
    taper(x,y,0,.16*s,.1*s,.51*s,'ffedb9')
    ball(x,y,.53*s,.39*s,.39*s,.276*s,'ed4834')
    for j in range(7):
        a=j*2.4
        ball(x+.28*s*cos(a),y+.28*s*sin(a),.706*s,.061*s,.068*s,.05*s,'fff5d4')
bpy.context.view_layer.update()
for name,objects in parts.items():
    export(name,parts,colors,assets/'Models')
    meta=assets/'Models'/(name+'.bytes.meta')
    if not meta.exists():
        meta.write_text(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nTextScriptImporter:\n  externalObjects: {{}}\n')
    for obj in objects:
        obj.hide_render = True

# Use the same assets for the quiet, pre-rendered question clearing.
import struct
group=None
scene=bpy.context.scene
scene.render.engine='CYCLES'
scene.cycles.samples=10
scene.cycles.use_denoising=False
scene.cycles.max_bounces=1
scene.render.resolution_x=1536
scene.render.resolution_y=864
scene.render.resolution_percentage=100
scene.render.image_settings.file_format='JPEG'
scene.render.image_settings.quality=94
scene.view_settings.view_transform='Standard'
scene.world=bpy.data.worlds.new('Sky')
scene.world.use_nodes=True
nodes=scene.world.node_tree.nodes
links=scene.world.node_tree.links
sky=nodes.get('Background')
ray=nodes.new('ShaderNodeTexCoord')
xyz=nodes.new('ShaderNodeSeparateXYZ')
links.new(ray.outputs['Normal'],xyz.inputs[0])
gain=nodes.new('ShaderNodeMath')
gain.operation='MULTIPLY'
gain.inputs[1].default_value=-2.9
links.new(xyz.outputs['Z'],gain.inputs[0])
ramp=nodes.new('ShaderNodeValToRGB')
links.new(gain.outputs[0],ramp.inputs[0])
links.new(ramp.outputs[0],sky.inputs[0])
bpy.ops.object.camera_add(location=(0,-9,2.15))
scene.camera=bpy.context.object
scene.camera.rotation_euler=Vector((0,1,-.105)).to_track_quat('-Z','Y').to_euler()
scene.camera.data.lens=24
bpy.ops.object.light_add(type='SUN',location=(-7,-4,10))
sun=bpy.context.object
sun.rotation_euler=Vector((.62,.42,-1)).to_track_quat('-Z','Y').to_euler()
sun.data.energy=2.05
sun.data.angle=.18
sun.data.color=(1,.89,.71)

def load(name):
    buf=(assets/'Models'/(name+'.bytes')).read_bytes()
    _,n,m=struct.unpack_from('<4sII',buf)
    verts=list(struct.iter_unpack('<6f4B',buf[12:12+28*n]))
    faces=list(struct.iter_unpack('<3H',buf[12+28*n:]))
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata([(v[0],v[2],v[1]) for v in verts],[],faces)
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    idx={}
    for face,tri in zip(mesh.polygons,faces):
        c=bytes(verts[tri[0]][6:9]).hex()
        if c not in idx:
            idx[c]=len(idx)
            if c not in colors:
                colors[c]=tuple(bytes.fromhex(c))
                mat=bpy.data.materials.new(c)
                mat.diffuse_color=(*[(v/255)**2.2 for v in colors[c]],1)
            mesh.materials.append(bpy.data.materials[c])
        face.material_index=idx[c]
        face.use_smooth=True
    obj.hide_render=True
    parts[name]=[obj]

def place(name,x,y,s,z=0):
    if name not in parts:
        load(name)
    for original in parts[name]:
        obj=original.copy()
        bpy.context.collection.objects.link(obj)
        obj.hide_render=False
        obj.location=obj.location*s+Vector((x,y,z))
        obj.scale*=s

def rgba(c):
    return (*[(i/255)**2.2 for i in bytes.fromhex(c)],1)

for region,(label,blue,mist,field,dust) in enumerate([["햇살 숲길","75cafa","fff5c8","84bd51","efc687"],["붉은 모래 협곡","59c5ed","fff0b6","e6a053","ffdc93"],["바람 언덕","799ff0","ffeacc","a7ce60","efd196"],["안개 열대우림","55babb","c7f5d9","3b9467","ce975b"]]):
    before=set(bpy.data.objects)
    rng=random.Random(region+700)
    rand=rng.uniform
    ramp.color_ramp.elements[0].color=rgba(mist)
    ramp.color_ramp.elements[1].color=rgba(blue)
    ball(0,5,-.55,58,55,.56,field)
    points, faces = [], []
    for i in range(121):
        y=-9+i*.3
        x=.65*sin(y*.41+region)+max(0,y-6)*.41
        w=1.68+.088*cos(y*1.4)
        for u in [-1,1]:
            points.append((x+u*w,y,.018))
        if i:
            k=2*i
            faces.append((k-2,k-1,k+1,k))
    mesh=bpy.data.meshes.new("Winding trail")
    mesh.from_pydata(points,[],faces)
    obj=bpy.data.objects.new("Trail",mesh)
    bpy.context.collection.objects.link(obj)
    paint(obj,dust)
    for i in range(36):
        x=rand(-5.7,5.7)
        y=rand(-4,12)
        if abs(x)>2.45:
            for j in range(4):
                ball(x+.065*j,y,.085,.038,.05,.092+rand(0,.106),
                     ['83b845','cc8748','7faf40','247641'][region],(j-1.5)*.34)
    for i in range(11):
        ball((i-5)*6.65,43,-1,9,10,rand(5.2,9.3),['8ab598','e9af80','99baaa','75ab94'][region])
    for i in range(20):
        x=rand(-30,30)
        y=rand(19,38)
        ball(x,y,-.98,rand(5,9),7,rand(2.2,4.5),['75ad67','d97a45','79b259','329074'][region])
        if i%4==0:
            for j in range(4):
                ball(x+j*1.82,35,8+.19*i,2.43,1.87,[.85,1.75,1.3,.66][j],'fffcf1')
    for side in (-1,1):
        for j in range(11):
            y=1+j*1.98
            x=side*(5.99+rand(0,1+j*.62))
            name=['Grove','RedMesa','Pine','RainCanopy'][region]
            if region==2 and j<7: continue
            if region==1 and j<3: continue
            place(name,x,y,rand(.97,1.86))
        for j in range(12):
            y=-3.75+j*1.62
            x=side*rand(2.72,3.57)
            place(['DaisyBank','Agave','AsterBank','Heliconia'][region],x,y,rand(.69,1.29))
        for j in range(4):
            place(['Toadstools','BloomCactus','WoodlandFence','FanPalm'][region],side*(4.7+j*.28),-1.55+j*4.64,rand(.75,1.28))
    if region==2:
        for x,y,s in [(-6,6,1.01),(7,11,.98)]:
            place('WindTower',x,y,s)
            place('WindSails',x,y-1.15*s,s,3.15*s)
    if region==0:
        for x in [-4,4]:
            place('TrailLight',x,1.3,1.33)
    if region==3:
        for j in range(16):
            place("RainCanopy",(-1)**j*(2.8+j*.71),18+rand(0,6),rand(.72,1.03))
    if region==0:
        for j in range(12):
            place("Pine",(-1)**j*(3.7+j*.86),15+rand(0,5),rand(.7,1.18))
    path=assets/f'TrailVista{region}.jpg'
    scene.render.filepath=str(path)
    bpy.ops.render.render(write_still=True)
    meta=Path(str(path)+'.meta')
    if not meta.exists():
        meta.write_text(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nTextureImporter:\n  serializedVersion: 12\n  maxTextureSize: 2048\n  textureType: 0\n')
    for obj in set(bpy.data.objects)-before:
        if not obj.hide_render:
            bpy.data.objects.remove(obj,do_unlink=True)
