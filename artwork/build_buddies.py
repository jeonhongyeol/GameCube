"""Build the trail friends. blender -b --python-exit-code 1 -P artwork/build_buddies.py
For a catalogue of the exported meshes run preview_buddies.py afterwards.
"""
import math
from pathlib import Path
import sys
import uuid
import bpy

folder = Path(__file__).resolve().parent
sys.path.insert(0, str(folder))
from mesh_export import export

output = folder.parent / 'Taltalk/Assets/Taltalk/Resources/Taltalk/Models'
bpy.ops.wm.read_factory_settings(use_empty=True)
parts, colors = {}, {}
cream, ink, pink, white = 'fff2cd', '3e2333', 'ff9291', 'ffffff'
gold, brown, cocoa = 'ffb226', '995332', '673833'
animals = {
    'Koala': ('94b4cf', 'b0cee1', 'fec43e'),
    'Calf': ('fff8e4', '92503d', 'f05453'),
    'PandaCub': ('fff8e5', '423444', '54c89b'),
    'TigerCub': ('ffa32e', '773631', '47b9be'),
    'Puppy': ('ffdb87', 'aa5732', '629feb'),
    'Lamb': ('fff9e7', 'f1bf91', 'ea7192'),
    'Elephant': ('90baff', '678dd1', 'ffd456'),
    'Giraffe': ('ffce54', 'ac5331', '83c652'),
    'LionCub': ('ffce59', 'e76832', '50b9ba'),
    'Duckling': ('ffdd4b', 'ff9327', 'f47758'),
    'Otter': ('b96b40', '7a392b', '66cadb'),
    'Seal': ('b7e3ef', '69aeca', 'fa7a95'),
}

def bead(x, h, z, w, r, d, tint, tilt=0, fine=False):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=28 if fine else 14,
        ring_count=18 if fine else 9, location=(x,z,h))
    obj=bpy.context.object
    obj.scale=(w,d,r)
    obj.rotation_euler.y=math.radians(tilt)
    if tint not in colors:
        colors[tint]=tuple(bytes.fromhex(tint))
        bpy.data.materials.new(tint)
    obj.data.materials.append(bpy.data.materials[tint])
    for face in obj.data.polygons:
        face.use_smooth=True
    parts.setdefault(name,[]).append(obj)

def smile(z):
    for i in range(-5,6):
        bead(i*.016,H-(.185 if name=='Koala' else .168)+i*i*.0016,z,.016,.014,.015,ink)

for name,(fur,trim,scarf) in animals.items():
    H=1.42 if name=='Giraffe' else 1.04 if name=='Seal' else 1.13
    head='ffd1aa' if name=='Lamb' else fur
    paws=trim if name in ('PandaCub','Calf','Giraffe','Duckling') else fur
    bead(0,.54,.035,.474,.503,.41,fur,fine=True)
    bead(0,.48,-.249,.35,.354,.16,cream,fine=True)
    if name=='Giraffe':
        bead(0,.97,0,.287,.55,.264,fur)
    # Scarf and a small enamel button are visible when turning away too.
    bead(0,H-.466,0,.488,.125,.448,scarf,fine=True)
    badge=-1 if name=='Elephant' else 1
    bead(.244*badge,H-.568,-.366,.091,.194,.056,scarf,-27*badge)
    bead(.16*badge,H-.492,-.428,.089,.089,.05,white)
    bead(.16*badge,H-.492,-.463,.057,.057,.026,gold)
    bead(0,H,0,.68,.57,.542,head,fine=True)
    if name in ('LionCub','Lamb'):
        for i in range(15):
            a=i*2*math.pi/15
            bead(.637*math.sin(a),H+.53*math.cos(a),.10,.226,.226,.246,
                 fur if name=='Lamb' else ('f58232' if i%2 else trim))
    for side in (-1,1):
        def pair(x,h,z,w,r,d,c,a=0,detail=False):
            bead(side*x,H+h,z,w,r,d,c,side*a,detail)
        bead(side*.305,.165,-.21,.219,.166,.29,paws,fine=True)
        bead(side*.305,.152,-.467,.111,.087,.033,cream if name=='Duckling' else pink)
        bead(side*.455,.50,-.084,.152,.256,.161,paws,side*(58 if name=='Seal' else 35))
        if name in ('Koala','PandaCub','TigerCub','Otter','LionCub'):
            radius={'Koala':.287,'Otter':.133}.get(name,.19)
            pair(.502,.342,.051,radius,radius,.159,trim,0,True)
            pair(.502,.348,-.061,radius*.72,radius*.72,.067,pink)
        if name in ('Giraffe','Calf','Lamb'):
            pair(.624,.235,0,.139,.257,.121,head if name=='Lamb' else fur,64)
            pair(.655,.25,-.084,.082,.175,.064,pink,64)
            if name!='Lamb':
                pair(.295,.507,0,.07,.193,.068,trim if name=='Giraffe' else 'ffcb71',12)
                pair(.32,.66,0,.093,.091,.094,trim if name=='Giraffe' else 'ffcb71')
        if name=='Puppy':
            pair(.613,.021,-.066,.202,.414,.221,trim,-17,True)
        if name=='Elephant':
            pair(.646,.024,.064,.325,.404,.151,fur,17,True)
            pair(.654,.024,-.028,.236,.297,.089,'efa5c7',17,True)
        if name=='PandaCub':
            pair(.271,.04,-.439,.195,.225,.088,trim,35,True)
        if name in ('Giraffe','Calf'):
            pair(.443,.346,-.205,.148,.115,.119,trim,34)
            pair(.588,.125,-.219,.091,.085,.083,trim)
            pair(.405,.429-H,.105,.073,.119,.113,trim)
        if name=='TigerCub':
            pair(.542,.008,-.302,.107,.040,.057,trim,-19)
            pair(.527,-.088,-.30,.080,.032,.047,trim,-16)
            pair(.208,.41,-.331,.042,.147,.056,trim,14)
        if name=='Seal':
            pair(.168,.368-H,.522,.168,.379,.132,trim,51)
        if name in ('Otter','Puppy','LionCub','TigerCub','Seal'):
            pair(.092,-.125,-.507,.139,.117,.07,cream,0,True)
        # Warm irises, two catchlights and a soft embroidered cheek.
        pair(.261,.043,-.494,.104,.129,.069,ink,0,True)
        pair(.261,-.002,-.542,.077,.061,.031,'995238')
        pair(.261,.048,-.55,.079,.084,.028,'301d2e')
        pair(.261-.032*side,.088,-.573,.035,.035,.014,white)
        pair(.261+.039*side,.006,-.572,.016,.016,.011,cream)
        pair(.404,-.092,-.42,.092,.046,.034,pink)
        if name in ('Seal','Otter'):
            for j in range(2):
                pair(.276,-.16-j*.05,-.502,.092,.012,.013,cocoa,8+j*12)
    if name=='TigerCub':
        bead(0,H+.423,-.333,.055,.151,.061,trim)
    if name=='Puppy':
        bead(-.36,H+.13,-.382,.202,.229,.108,trim,-30,True)
    if name=='Lamb':
        for j in range(-2,3):
            bead(j*.185,H+.45-j*j*.025,-.24,.169,.165,.186,fur)
    if name=='Duckling':
        bead(0,H-.116,-.549,.195,.059,.118,trim)
        bead(0,H-.163,-.542,.154,.039,.094,'dc592f')
        bead(0,H+.57,0,.076,.144,.083,fur,37)
    elif name=='Elephant':
        for i in range(8):
            bead(.0023*i*i,H-.072-.081*i+.005*i*i,-.526-i*.018,.12-.004*i,.115,.096,fur)
        bead(.14,H-.388,-.679,.104,.098,.072,trim)
        bead(.14,H-.381,-.731,.071,.063,.032,'735b93')
    elif name in ('Calf','Giraffe'):
        bead(0,H-.14,-.504,.254,.145,.112,'ffb6ac' if name=='Calf' else cream,fine=True)
        for side in (-1,1):
            bead(side*.09,H-.098,-.606,.024,.029,.015,brown)
        smile(-.618)
    else:
        muzzle=name in ('Otter','Puppy','LionCub','TigerCub','Seal')
        if name=='Koala':
            bead(0,H-.029,-.531,.105,.134,.084,ink)
        else:
            bead(0,H-.077,-.576 if muzzle else -.542,.063,.041,.037,ink)
        smile(-.577 if muzzle else -.524)
    if name not in ('Seal','Elephant'):
        bead(0,.389,.422,.156,.174,.16,trim if name!='Lamb' else fur)
    bpy.context.view_layer.update()
    export(name,parts,colors,output)
    meta=output/(name+'.bytes.meta')
    if not meta.exists():
        meta.write_text(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nTextScriptImporter:\n  externalObjects: {{}}\n')
    for obj in parts[name]:
        bpy.data.objects.remove(obj,do_unlink=True)
