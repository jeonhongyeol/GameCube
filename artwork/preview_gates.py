"""Blender still for checking gateway silhouettes, clearances and colour contrast."""
import bpy, sys, math
from mathutils import Vector
scene=bpy.context.scene
scene.frame_set(1)
def board(x,h,color):
    bpy.ops.mesh.primitive_cube_add(location=(x,0,h-.145))
    o=bpy.context.object
    o.scale=(3.44,1.86,.145)
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    m=bpy.data.materials.new('Verge')
    m.diffuse_color=(*color,1)
    o.data.materials.append(m)
    bevel=o.modifiers.new('Bevel','BEVEL')
    bevel.width=.135
    bevel.segments=5

for i in range(4):
    x=(i%2-.5)*7.3
    h=5.08 if i<2 else 0
    gate=bpy.data.objects['Passage'+str(i)]
    gate.location=(x,0,h)
    board(x,h,[(.4,.64,.12),(.87,.48,.19),(.58,.76,.21),(.15,.52,.3)][i])
    for label,d in [('LatchLeft',1),('LatchRight',-1)]:
        hinge=bpy.data.objects[label]
        if i==0:
            hinge.animation_data_clear()
            hinge.location=(x-1.93*d,0,h)
            hinge.rotation_euler.z=0
        else:
            clone=hinge.copy()
            bpy.context.collection.objects.link(clone)
            clone.location=(x-1.93*d,0,h)
            clone.rotation_euler.z=math.radians(d*[0,35,62,91][i])
            for mesh in list(hinge.children):
                child=mesh.copy()
                child.parent=clone
                bpy.context.collection.objects.link(child)
bpy.ops.object.camera_add(location=(1.7,-29,10.6))
scene.camera=bpy.context.object
scene.camera.rotation_euler=(Vector((0,0,4.45))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
scene.camera.data.type='ORTHO'
scene.camera.data.ortho_scale=15.6
scene.world=bpy.data.worlds.new('Dawn')
scene.world.color=(.39,.61,.78)
for x,y,z,strength,size in [(-5,-6,11,1100,6),(5,3,10,1350,5),(1,-5,3,340,6)]:
    bpy.ops.object.light_add(type='AREA',location=(x,y,z))
    o=bpy.context.object
    o.data.energy=strength
    o.data.shape='DISK'
    o.data.size=size
    o.rotation_euler=(Vector((0,0,4))-o.location).to_track_quat('-Z','Y').to_euler()
scene.render.engine='CYCLES'
scene.cycles.samples=36
scene.cycles.max_bounces=3
scene.cycles.use_denoising=False
scene.render.resolution_x=1280
scene.render.resolution_y=864
scene.render.resolution_percentage=100
scene.render.filepath=sys.argv[-1]
scene.view_settings.look='AgX - Medium High Contrast'
bpy.ops.render.render(write_still=True)
