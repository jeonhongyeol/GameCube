"""Preview the forest exit in Blender Workbench using the game's TRN1 foliage."""
import bpy, sys, struct
from pathlib import Path
from math import radians, sin, atan, pi
from mathutils import Vector

root = Path(__file__).resolve().parent
out = Path(sys.argv[-1])
out.mkdir(exist_ok=True,parents=True)
scene = bpy.context.scene
scene.frame_set(1)
for obj in list(scene.objects):
    if obj.parent and obj.parent.name.startswith('Passage') and obj.parent.name != 'Passage0':
        obj.hide_render=True
    if obj.type=='MESH' and not obj.hide_render:
        rgb = obj.data.materials[0].diffuse_color
        paint = obj.data.color_attributes.new(name='Paint',type='FLOAT_COLOR',domain='POINT')
        paint.data.foreach_set('color',list(rgb)*len(obj.data.vertices))
with bpy.data.libraries.load(str(root/'TrailFriends.blend')) as (source, cast):
    cast.objects=['Giraffe','Giraffe coat']
for obj in cast.objects:
    scene.collection.objects.link(obj)
animal=cast.objects[0]
animal.scale=(1.06,)*3
animal.animation_data_clear()
for name in ['LatchLeft','LatchRight']:
    bpy.data.objects[name].animation_data_clear()

def terrain(name,x,y,z,sx,sy,rgb):
    bpy.ops.mesh.primitive_plane_add(size=2,location=(x,y,z))
    obj=bpy.context.object
    obj.name=name
    obj.scale=(sx,sy,1)
    tint=obj.data.color_attributes.new(name='Paint',type='FLOAT_COLOR',domain='POINT')
    tint.data.foreach_set('color',[*rgb,1]*4)

terrain('Grass',0,2,-.04,24,35,(.29,.55,.09))
terrain('Path',0,2,-.022,1.83,35,(.88,.54,.24))

def plant(model):
    buf = (root.parent/'Taltalk/Assets/Taltalk/Resources/Taltalk/Models'/(model+'.bytes')).read_bytes()
    n=struct.unpack_from('<I',buf,4)[0]
    vertices=list(struct.iter_unpack('<6f4B',buf[12:12+n*28]))
    mesh=bpy.data.meshes.new(model)
    mesh.from_pydata([(v[0],v[2],v[1]) for v in vertices],[],list(struct.iter_unpack('<3H',buf[12+28*n:])))
    mesh.polygons.foreach_set('use_smooth',[True]*len(mesh.polygons))
    tint=mesh.color_attributes.new(name='Paint',type='FLOAT_COLOR',domain='POINT')
    tint.data.foreach_set('color',[(c/255)**2.2 for v in vertices for c in v[6:]])
    return mesh

for name, x, start, gap, scale in [('Grove',5.8,-2,5,1.2),('DaisyBank',2.66,-5,2,1),('Pine',8,0,6,1.6)]:
    mesh=plant(name)
    for s in [-1,1]:
        for i in range(7):
            obj=bpy.data.objects.new(name,mesh)
            scene.collection.objects.link(obj)
            obj.location=(s*(x+.41*sin(i*7)),start+i*gap,-.024)
            obj.scale=(scale*(1+.19*sin(i*3.4)),)*3
bpy.ops.object.camera_add(location=(-2.6,-11,2.74))
cam=scene.camera=bpy.context.object
cam.data.lens=32
scene.render.engine='BLENDER_WORKBENCH'
sh=scene.display.shading
sh.color_type='VERTEX'
sh.light='STUDIO'
sh.show_cavity=True
sh.show_shadows=True
scene.display.render_aa='FXAA'
scene.view_settings.view_transform='Standard'
scene.render.resolution_x=960
scene.render.resolution_y=540
scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('Sky')
scene.world.color=(.38,.74,1)
def smooth(t):
    t=min(1,max(0,t))
    return t*t*(3-2*t)

poses=cast.objects[0].pose.bones
# The exported rig uses the same Blender-to-Unity axis mapping as rig_friends.py.
action=bpy.data.actions.get('Trail greetings')
assert action
for f in range(54):
    t=max(0,min(1,(f-9)/40))
    d=smooth(t)
    a=98*smooth((t-.04)/.42)-7*smooth((t-.46)/.14)
    bpy.data.objects['LatchLeft'].rotation_euler.z=radians(a)
    bpy.data.objects['LatchRight'].rotation_euler.z=radians(-a)
    z=8*d
    hop=(.09+.29*min(1,abs(z-5.35)/2.4)**2)*abs(sin(t*5*pi))
    animal.location=(-1.12*(1-d)**4,z-5.35,.018+hop)
    animal.rotation_euler.z=-(pi+atan(.56*(1-d)**3))*smooth(t*5)
    for curve in action.fcurves:
        target=animal.path_resolve(curve.data_path)
        target[curve.array_index]=curve.evaluate(133+(f-9)%16 if t>0 else 1+f)
    cam.location=(-2.6,-12+1.35*d,2.74)
    cam.rotation_euler=(Vector((-.4+.4*d,-2.9+2.6*d,1.36))-cam.location).to_track_quat('-Z','Y').to_euler()
    scene.render.filepath=str(out/f'frame{f:03}.png')
    bpy.ops.render.render(write_still=True)
