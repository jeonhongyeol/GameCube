"""Render Unity's exported LilacBunny in the forest. Run blender -b -P artwork/preview_forest.py"""
import bpy
from pathlib import Path
import struct
from mathutils import Vector

root = Path(__file__).resolve().parents[1]
assets = root/'Taltalk/Assets/Taltalk/Resources/Taltalk'
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.samples = 48
scene.cycles.adaptive_threshold = .025
scene.cycles.sample_clamp_indirect = 1.2
scene.cycles.blur_glossy = 1.0
scene.cycles.max_bounces = 2
scene.cycles.use_denoising = False
scene.render.resolution_x, scene.render.resolution_y = 1280,720
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
scene.view_settings.view_transform = 'Standard'
scene.world = bpy.data.worlds.new('Skylight')
scene.world.color = (.167,.158,.193)

buf = (assets/'Models/LilacBunny.bytes').read_bytes()
_,n,m = struct.unpack_from('<4sII',buf)
verts = list(struct.iter_unpack('<6f4B',buf[12:12+28*n]))
faces = list(struct.iter_unpack('<3H',buf[12+28*n:]))
mesh = bpy.data.meshes.new('LilacBunny')
mesh.from_pydata([(v[0],v[2],v[1]) for v in verts],[],[(a,c,b) for a,b,c in faces])
mesh.polygons.foreach_set('use_smooth',[True]*len(faces))
mesh.normals_split_custom_set_from_vertices([(v[3],v[5],v[4]) for v in verts])
paint = mesh.color_attributes.new(name='Coat',type='FLOAT_COLOR',domain='POINT')
paint.data.foreach_set('color',[(c/255)**2.2 for v in verts for c in v[6:]])
for label,rough in [('Pile',.88),('Glass',.21)]:
    mat = bpy.data.materials.new(label)
    mat.use_nodes = True
    attr = mat.node_tree.nodes.new('ShaderNodeVertexColor')
    attr.layer_name = 'Coat'
    bsdf = mat.node_tree.nodes.get('Principled BSDF')
    mat.node_tree.links.new(attr.outputs[0],bsdf.inputs['Base Color'])
    bsdf.inputs['Roughness'].default_value = rough
    mesh.materials.append(mat)
mesh.polygons.foreach_set('material_index',[int(max(verts[i][6:9])<110) for i,j,k in faces])
bpy.context.collection.objects.link(bpy.data.objects.new('Bunny',mesh))
bpy.ops.object.camera_add(location=(0,-12,2.25))
cam = scene.camera = bpy.context.object
cam.rotation_euler = (Vector((0,0,1.1))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type = 'ORTHO'
cam.data.ortho_scale = 6.85
for loc,power,radius in [((-3,-3,5),122,3),((-2,1.5,4),235,2),((3,-3,2),26,4)]:
    bpy.ops.object.light_add(type='AREA',location=loc)
    light = bpy.context.object
    light.rotation_euler = (-light.location).to_track_quat('-Z','Y').to_euler()
    light.data.energy = power
    light.data.color = (1,.94,.83) if loc[0]<0 else (.77,.85,1)
    light.data.size = radius
bpy.ops.mesh.primitive_plane_add(size=12)
bpy.context.object.is_shadow_catcher = True
scene.use_nodes = True
tree = scene.node_tree
tree.nodes.clear()
photo = tree.nodes.new('CompositorNodeImage')
photo.image = bpy.data.images.load(str(assets/'TrailVista0.jpg'))
scale = tree.nodes.new('CompositorNodeScale')
scale.space = 'RENDER_SIZE'
blend = tree.nodes.new('CompositorNodeAlphaOver')
tree.links.new(photo.outputs[0],scale.inputs[0])
tree.links.new(scale.outputs[0],blend.inputs[1])
tree.links.new(tree.nodes.new('CompositorNodeRLayers').outputs[0],blend.inputs[2])
tree.links.new(blend.outputs[0],tree.nodes.new('CompositorNodeComposite').inputs[0])
scene.render.filepath = str(root/'docs/lilac-bunny.png')
bpy.ops.render.render(write_still=True)
