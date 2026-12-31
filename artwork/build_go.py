"""Render the adventure control. Run blender -b --python-exit-code 1 -P artwork/build_go.py"""
from pathlib import Path
import bpy
import math

assets = Path(__file__).resolve().parents[1] / "Taltalk/Assets/Taltalk/Resources/Taltalk"
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.samples = 64
scene.cycles.use_denoising = False
scene.render.film_transparent = True
scene.render.resolution_x, scene.render.resolution_y = 512, 192
scene.render.resolution_percentage = 100
scene.render.image_settings.color_mode = 'RGBA'
scene.view_settings.view_transform = 'Standard'
scene.world = bpy.data.worlds.new('Sky')
scene.world.color = (.46, .46, .46)
bpy.ops.object.camera_add(location=(0, 0, 10))
scene.camera = bpy.context.object
scene.camera.data.type = 'ORTHO'
scene.camera.data.ortho_scale = 8

def finish(obj, rgb):
    mat = bpy.data.materials.new("Candy")
    mat.diffuse_color = (*rgb, 1)
    mat.roughness = .31
    obj.data.materials.append(mat)

def slab(w, h, y, z, bevel, color):
    bpy.ops.mesh.primitive_cube_add(location=(0, y, z))
    obj = bpy.context.object
    obj.dimensions = (w, h, bevel*2.1)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    mod = obj.modifiers.new("Soft corners", 'BEVEL')
    mod.width, mod.segments = bevel, 16
    obj.modifiers.new("Normals", 'WEIGHTED_NORMAL')
    finish(obj, color)

slab(7.78, 2.8, -.035, -.61, .58, (.27,.083,.024))
slab(7.7, 2.64, .08, -.23, .49, (1,.49,.085))
slab(7.38, 2.38, .07, .02, .4, (.013,.15,.043))
slab(7.29, 2.25, .12, .18, .38, (.095,.51,.054))
font = bpy.data.fonts.load(str(assets / "ForestTitle.ttf"))
for z, depth, color in [(.64,.095,(.012,.105,.025)),(.73,.025,(1,.93,.57))]:
    bpy.ops.object.text_add(location=(0,.12,z))
    obj = bpy.context.object
    t = obj.data
    t.body, t.font, t.size = "GO!", font, 2.05
    t.align_x = t.align_y = 'CENTER'
    t.shear = .13
    t.extrude = .065
    t.bevel_depth, t.bevel_resolution = depth, 6
    bpy.context.view_layer.update()
    obj.location.x -= sum(p[0] for p in obj.bound_box)/8
    obj.location.y -= sum(p[1] for p in obj.bound_box)/8
    finish(obj, color)

for x in (-2.72, 2.72):
    for side in (-1,1):
        bpy.ops.mesh.primitive_uv_sphere_add(location=(x+.161*side,.145,.578))
        obj = bpy.context.object
        obj.scale = (.115,.36,.09)
        obj.rotation_euler.z = side * math.radians(38)
        finish(obj, (.96,.99,.55))

for pos, power, size in [((-3,5,6),530,4),((4,2,5),185,3)]:
    bpy.ops.object.light_add(type='AREA', location=pos)
    light = bpy.context.object
    light.data.energy, light.data.size = power, size
    light.rotation_euler = (-light.location).to_track_quat('-Z','Y').to_euler()
scene.render.filepath = str(assets / "TrailGo.png")
bpy.ops.render.render(write_still=True)
