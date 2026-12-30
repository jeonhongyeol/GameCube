"""Run from the project root. Pass -- 41 for the reference shelf, -- icons for all portraits, or -- source for an editable library."""
import bpy, struct, math
from pathlib import Path
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.render.engine='CYCLES'
scene.cycles.samples=16
scene.cycles.max_bounces=1
scene.cycles.sample_clamp_indirect=1.5
scene.cycles.use_denoising=False
scene.render.resolution_x=1500
scene.render.resolution_y=1000
scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new("Soft")
scene.world.color=(.65,.66,.69)
scene.view_settings.view_transform='Khronos PBR Neutral'


import sys
icons=sys.argv[-1]=='icons'
source=sys.argv[-1]=="source"
first=1 if icons or source else int(sys.argv[-1])
rows=Path('Taltalk/Assets/Taltalk/Resources/Taltalk/PlushCollection.txt').read_text().splitlines()
def material(c):
    m=bpy.data.materials.new('Cotton')
    m.diffuse_color=(*[(x/255)**2.2 for x in c],1)
    return m

def panel(x,y,z,w,d,h,c):
    bpy.ops.mesh.primitive_cube_add(location=(x,y,z),scale=(w,d,h))
    ob=bpy.context.object
    wood=material(c)
    wood.use_nodes=True
    shader=wood.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value=wood.diffuse_color
    shader.inputs["Emission Color"].default_value=wood.diffuse_color
    shader.inputs["Emission Strength"].default_value=.52
    shader.inputs["Roughness"].default_value=.88
    ob.data.materials.append(wood)
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    edge=ob.modifiers.new('Round','BEVEL')
    edge.width=.028
    edge.segments=3
if icons:
    scene.render.film_transparent=True
    scene.render.resolution_x=scene.render.resolution_y=192
    scene.cycles.samples=8
    bpy.ops.object.camera_add(location=(0,-8,1.2))
    scene.camera=bpy.context.object
    scene.camera.rotation_euler=(Vector((0,0,.80))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
    scene.camera.data.type='ORTHO'
    scene.camera.data.ortho_scale=1.84
    bpy.ops.object.light_add(type='AREA',location=(-2,-4,5))
    light=bpy.context.object
    light.rotation_euler=(Vector((0,0,.8))-light.location).to_track_quat('-Z','Y').to_euler()
    light.data.energy=215
    light.data.size=5
    scene.render.use_file_extension=False
    directory=Path("Taltalk/Assets/Taltalk/Resources/Taltalk/DollBytes").resolve()
templates={}
paints={}
def part_model(part, palette):
    if part not in templates:
        data=Path("Taltalk/Assets/Taltalk/Resources/Taltalk/Models/Plush"+part+".bytes").read_bytes()
        tag,n,m=struct.unpack_from("<4sII",data)
        assert tag==b"TRN1" and len(data)==12+28*n+2*m
        vertices=list(struct.iter_unpack("<6f4B",data[12:12+28*n]))
        faces=list(struct.iter_unpack("<3H",data[12+28*n:]))
        mesh=bpy.data.meshes.new(part)
        mesh.from_pydata([(v[0],v[2],v[1]) for v in vertices],[],faces)
        colors={}
        for face in mesh.polygons:
            rgb=vertices[face.vertices[0]][6:9]
            if rgb not in colors:
                colors[rgb]=len(mesh.materials)
                mesh.materials.append(None)
            face.material_index=colors[rgb]
            face.use_smooth=True
        templates[part]=(mesh,colors)
    mesh,colors=templates[part]
    obj=bpy.data.objects.new(part,mesh)
    for rgb,index in colors.items():
        if rgb[1:]==(0,1): rgb=palette[rgb[0]]
        if rgb not in paints:
            mat=material(rgb)
            mat.name="Cotton "+bytes(rgb).hex()
            if not icons:
                mat.roughness=.87
                mat.use_nodes=True
                bsdf=mat.node_tree.nodes.get("Principled BSDF")
                bsdf.inputs["Base Color"].default_value=mat.diffuse_color
                bsdf.inputs["Roughness"].default_value=.87
                bsdf.inputs["Sheen Weight"].default_value=.21
                if not source:
                    bsdf.inputs["Emission Color"].default_value=mat.diffuse_color
                    bsdf.inputs["Emission Strength"].default_value=.19
            paints[rgb]=mat
        slot=obj.material_slots[index]
        slot.link='OBJECT'
        slot.material=paints[rgb]
    return obj

if source:
    names=Path("Taltalk/Assets/Taltalk/Resources/Taltalk/DollCards.txt").read_text().splitlines()[1:]
    library=[]
for i in range(100 if icons or source else 50):
   created=[]
   k=first+i
   words=rows[k-1].split()
   assert int(words[0])==k
   palette=[tuple(bytes.fromhex(c)) for c in words[1:7]]
   x=(i%10-4.5)*1.59
   floor=(4-i//10)*2.03
   if icons: x=floor=0
   collection=scene.collection
   if source:
       title="%03d "%k+names[i].split("\t")[1]
       collection=bpy.data.collections.new(title)
       library.append(collection)
       scene.collection.children.link(collection)
       root=bpy.data.objects.new(title,None)
       collection.objects.link(root)
       root.empty_display_size=.13
       root.location=(x,0,floor+.705)
   for part in words[7:]:
       obj=part_model(part,palette)
       collection.objects.link(obj)
       created.append(obj)
       if source: obj.parent=root
       else: obj.location=(x,0,floor+.705)
   if source: continue
   if icons:
       scene.render.filepath=str(directory/("Doll%02d.bytes"%i))
       bpy.ops.render.render(write_still=True)
       for obj in created:
           bpy.data.objects.remove(obj,do_unlink=True)

       continue
   panel(x,-.832,floor-.121,.236,.026,.113,(255,242,216))
   bpy.ops.object.text_add(location=(x,-.865,floor-.125),rotation=(math.pi/2,0,0))
   label=bpy.context.object.data
   label.body=str(k)
   label.align_x='CENTER'
   label.align_y='CENTER'
   label.size=.201
   label.materials.append(material((77,44,29)))
if source:
    for area in bpy.context.screen.areas:
        if area.type=="VIEW_3D":
            view=area.spaces.active
            view.overlay.show_overlays=False
            view.shading.color_type="MATERIAL"
            view.region_3d.view_distance=21
            view.region_3d.view_perspective="ORTHO"
            view.region_3d.view_rotation=(.70710678,.70710678,0,0)
    assert len(library)==100
    bpy.ops.wm.save_as_mainfile(filepath=str(Path("artwork/PlushCollection.blend").resolve()),compress=True)
elif not icons:
    scene.world.color=(.32,.34,.37)
    for j in range(6):
        panel(0,0,j*2.03-.114,7.95,.8,.114,(247,203,159))
    panel(0,1,5,8.3,.12,5.3,(255,217,201))
    for side in (-1,1):
        panel(side*8.06,0,5,.106,.8,5.24,(245,201,163))
    bpy.ops.object.camera_add(location=(0,-24,5.55))
    scene.camera=bpy.context.object
    scene.camera.rotation_euler=(Vector((0,0,4.95))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
    scene.camera.data.type='ORTHO'
    scene.camera.data.ortho_scale=16.5
    bpy.ops.object.light_add(type='AREA',location=(-2,-7,7))
    light=bpy.context.object
    light.rotation_euler=(Vector((0,0,4))-light.location).to_track_quat('-Z','Y').to_euler()
    light.data.energy=425
    light.data.shape='DISK'
    light.data.size=10
    scene.render.filepath=str(Path('collection-%d.png'%first).resolve())
    bpy.ops.render.render(write_still=True)
