"""blender -b -P artwork/build_plush.py. Color slots are filled by DollPalette in Unity."""
import math
from pathlib import Path
import sys
import uuid
import bpy

folder = Path(__file__).resolve().parent
sys.path.insert(0, str(folder))
from mesh_export import export

bpy.ops.wm.read_factory_settings(use_empty=True)
output = folder.parent / "Taltalk/Assets/Taltalk/Resources/Taltalk/Models"
parts, colors = {}, {}
body, dress, hair, trim, iris, face = range(6)
cocoa, peach, milk, rose, honey = "502f39", "ffadad", "fff6e2", "ed859c", "ffd263"


def puff(color, x, up, front, width, height, depth, angle=0, quality=16, cone=False):
    key = str(color)
    if key not in colors:
        colors[key] = (color, 0, 1) if isinstance(color, int) else tuple(bytes.fromhex(color))
        bpy.data.materials.new(key)
    if cone:
        bpy.ops.mesh.primitive_cone_add(vertices=24, radius1=1, radius2=.085, depth=2)
    else:
        bpy.ops.mesh.primitive_uv_sphere_add(segments=quality, ring_count=quality//2+2)
    item = bpy.context.object
    item.location = (x, -front, up)
    item.rotation_euler.y = math.radians(angle)
    item.scale = (width, depth, height)
    item.data.materials.append(bpy.data.materials[key])
    for polygon in item.data.polygons:
        polygon.use_smooth = len(polygon.vertices) <= 4
    parts.setdefault(group, []).append(item)


def star(x, y, z, size):
    for i in range(5):
        a = math.radians(i*72)
        puff(honey, x+size*.38*math.sin(a), y+size*.38*math.cos(a), z,
             size*.36, size*.64, size*.26, i*72, 12)


sides = (-1, 1)
group = "PlushBase"
puff(dress, 0,-.36,0,.297,.309,.25,quality=32)
puff(body, 0,.223,0,.49,.444,.411,quality=40)
puff(face, 0,.168,.21,.424,.335,.27,quality=40)
for s in sides:
    puff(dress,s*.301,-.29,.048,.09,.218,.108,-s*44,24)
    puff(body,s*.416,-.41,.054,.088,.092,.097)
    puff(body,s*.197,-.54,.169,.142,.164,.198,s*14,24)
    puff(milk,s*.197,-.55,.333,.103,.119,.049,s*14,24)
    puff(peach,s*.197,-.555,.37,.076,.087,.018,s*14)
    puff(rose,s*.084,-.171,.25,.09,.058,.047,-s*12)
    puff(rose,s*.05,-.23,.254,.023,.076,.019,-s*23)
    puff(peach,s*.285,.089,.399,.064,.036,.023,s*16)
    puff(cocoa,s*.188,.19,.446,.086,.109,.035,s*5,24)
    puff(iris,s*.188,.181,.458,.074,.092,.031,s*5,24)
    puff(cocoa,s*.188,.204,.473,.057,.066,.024)
    puff("ffffff",s*.188-.031,.236,.496,.023,.024,.011)
    puff("ffffff",s*.188+.026,.154,.49,.012,.012,.008)
    puff(cocoa,s*.26,.249,.454,.01,.032,.011,s*52,12)
    puff(hair,s*.179,.334,.423,.055,.012,.017,s*9)
puff(honey,0,-.175,.298,.038,.037,.025)
for i in range(-4,5):
    puff(cocoa,i*.012,.088+i*i*.00135,.472,.011,.01,.012,quality=12)

group="PlushWings"
for s in sides:
    for i in range(2):
        puff("b4dcec",s*.41,-.122-i*.101,-.104,.106,.244-i*.05,.044,s*(51+i*23),24)
        puff("e3f5fa",s*.43,-.116-i*.104,-.065,.075,.18-i*.045,.02,s*(51+i*23))
    for i in range(4):
        puff("ffffff",s*(.412+i*.038),-.065+i*.025,-.039,.013,.013,.01,quality=12)
group="PlushFringe"
for s in sides:
    puff(hair,s*.144,.463,.307,.193,.105,.094,s*28,24)
    puff(hair,s*.328,.331,.226,.063,.142,.074,-s*17)
group="PlushBraids"
for s in sides:
    for i in range(6):
        puff(hair,s*(.436+.065*math.sin(i*.56)),.347-.087*i,.159,.087,.099,.094,s*(28 if i%2 else -28))
    puff(trim,s*.452,-.14,.168,.077,.031,.084)
    puff(hair,s*.443,-.205,.175,.084,.058,.084)
    for j in sides:
        puff(trim,s*.384+j*.053,.492,.257,.065,.042,.036,j*29)
    puff(milk,s*.384,.492,.29,.036,.035,.025)
group="PlushBangs"
for s in sides:
    puff(hair,s*.407,.091,-.068,.12,.34,.201,-s*8)
group="PlushBun"
puff(hair,0,.648,-.036,.18,.145,.164,quality=24)
for n in range(1,7):
    group="PlushEar"+str(n)
    for s in sides:
        if n==1:
            puff(body,s*.214,.717,0,.097,.228,.078,s*14,24)
            puff(peach,s*.214,.72,.057,.063,.171,.031,s*14,24)
        elif n==5:
            puff(body,s*.329,.603,0,.177,.214,.147,s*34,cone=True)
            puff(milk,s*.351,.634,.08,.105,.135,.062,s*34,cone=True)
        elif n==2:
            puff(body,s*.314,.582,0,.159,.182,.131,s*27,cone=True)
            puff(peach,s*.326,.606,.068,.092,.115,.061,s*27,cone=True)
        elif n==4:
            puff(hair,s*.466,.312,.015,.112,.239,.137,-s*25,24)
        else:
            puff(body,s*.348,.556,0,.144,.142,.098,quality=24)
            puff(peach,s*.348,.556,.069,.098,.096,.044)
            if n==6:
                for k in range(4):
                    puff(milk,s*(.049+.09*k),.554-.014*k*k,.225,.102,.096,.108)
group="PlushMuzzle"
puff(milk,0,.116,.462,.131,.098,.063,quality=24)
puff(cocoa,0,.15,.522,.045,.032,.017)
for s in sides:
    puff(cocoa,s*.028,.099,.525,.034,.009,.01,-s*18)
group="PlushCrown"
puff(honey,0,.658,.067,.181,.065,.153,quality=24)
for i in range(6):
    a=i*math.pi/3
    for y,r in [(.71,.042),(.755,.029)]:
        puff(honey,.139*math.sin(a),y,.067+.12*math.cos(a),r,r*1.55,r)
puff(rose,0,.674,.219,.029,.036,.017)
group="PlushWitch"
puff(dress,0,.515,0,.647,.064,.525,8,32)
puff(dress,-.065,.698,0,.406,.302,.365,-14,cone=True)
puff(rose,-.023,.58,0,.356,.072,.335,8,32)
star(-.09,.726,.209,.077)
star(.147,.626,.237,.05)
group="PlushCap"
puff("ed635c",0,.592,0,.593,.261,.498,quality=36)
for i in range(10):
    a=i*math.pi/5
    puff(milk,.471*math.sin(a),.723,.398*math.cos(a),.077,.062,.071)
group="PlushWand"
puff(honey,-.501,-.25,.198,.016,.237,.016,-16)
star(-.566,-.026,.198,.112)
group="PlushTail"
puff(body,.298,-.394,-.284,.115,.305,.115,48)
puff(milk,.477,-.237,-.284,.094,.123,.096,48)
group="PlushSprout"
for s in sides:
    puff(trim,s*.088,.689,0,.049,.125,.075,s*65)
group="PlushFlower"
for i in range(5):
    a=i*math.pi*.4
    puff(trim,.292+.053*math.sin(a),.523+.053*math.cos(a),.249,.041,.053,.04,i*72)
puff(milk,.292,.523,.282,.043,.043,.027)

group="PlushHeart"
for s in sides:
    puff(milk,s*.033,-.366,.242,.052,.087,.024,s*39)
    puff(rose,s*.025,-.366,.26,.041,.063,.017,s*39)
group="PlushPom"
puff(body,0,-.475,-.245,.116,.116,.115,quality=24)
group="PlushCloud"
for i in range(-2,3):
    puff(milk,.145*i,.697-.031*i*i,0,.159,.14,.208,quality=24)
group="PlushScout"
puff(dress,0,.543,0,.564,.052,.446,quality=32)
puff(dress,0,.604,0,.383,.202,.338,quality=32)
puff(trim,0,.605,0,.394,.055,.349,quality=32)
puff(honey,0,.605,.349,.054,.054,.02)
group="PlushBerry"
puff("f05b71",0,.631,0,.185,.169,.172,quality=24)
for s in sides:
    puff("84b874",s*.071,.786,0,.098,.033,.065,s*23)
    puff(milk,s*.089,.666,.148,.015,.021,.017)
puff(milk,0,.726,.139,.015,.021,.017)
group="PlushApple"
puff(cocoa,0,.706,0,.03,.093,.027,13)
puff("87be55",.094,.743,0,.042,.099,.059,69)
group="PlushBee"
for s in sides:
    puff(cocoa,s*.178,.666,0,.017,.139,.018,s*29)
    puff(honey,s*.239,.777,0,.063,.069,.068)
for up in (-.327,-.433):
    puff(cocoa,0,up,0,.299,.056,.254,quality=32)
group="PlushStar"
star(0,.65,.128,.158)
group="PlushSun"
for i in range(11):
    a=math.radians((i-5)*24)
    puff(honey,.485*math.sin(a),.23+.442*math.cos(a),0,.069,.115,.084,(i-5)*24)
group="PlushPanda"
for s in sides:
    puff("443541",s*.188,.178,.424,.127,.145,.031,s*32,24)
    puff("443541",s*.348,.556,0,.152,.15,.109,quality=24)
group="PlushBeak"
puff("ffa050",0,.114,.479,.073,.043,.055)
group="PlushSatchel"
puff("945739",.316,-.409,.242,.138,.103,.069,-9,24)
puff("c48753",.316,-.374,.284,.132,.058,.044,-9)
puff(honey,.316,-.388,.328,.024,.024,.011)

bpy.context.view_layer.update()
for group in parts:
    export(group, parts, colors, output)
    meta = output / (group+".bytes.meta")
    if not meta.exists():
        meta.write_text("fileFormatVersion: 2\nguid: "+uuid.uuid4().hex+"\nTextScriptImporter:\n  externalObjects: {}\n")
