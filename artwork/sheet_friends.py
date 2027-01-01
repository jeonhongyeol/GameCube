"""Round-bodied trail cast, in reading order of the two supplied character sheets.
Dimensions are radii. Generate through rig_friends.py so every part gets a pivot.
"""
import math
import random
import struct


# body, contrast, muzzle
palette = {
    'Dragonling': ('99cd59','438652','ffe497'),
    'LeafFox': ('eb7938','76371f','fff0d6'),
    'BerryBear': ('70afed','3868a8','fff0d3'),
    'LionCub': ('ffcb61','ae5628','ffe6b4'),
    'SnowYeti': ('edf6ff','98bfea','c4e5ff'),
    'WingPig': ('ffadbb','ef6c89','ffe0dc'),
    'AcornSquirrel': ('c17a43','753b27','ffdfac'),
    'MintTurtle': ('66d9c2','54a9ac','fff1bb'),
    'Lamb': ('fff8e8','b19abf','f7e7ef'),
    'Owl': ('89563e','4d2e26','ffe8bb'),
    'Elephant': ('aaa6c5','81779d','eee2df'),
    'Bee': ('ffd364','663829','ffe8a3'),
    'Seal': ('6ec5d5','397e9e','e2fcff'),
    'Hedgehog': ('ffdeac','794732','fff1d9'),
    'JellyCat': ('ff91be','ff61a7','ffde79'),
    'Calf': ('fff6dd','724635','ffbeaf'),
    'MintBat': ('88e3c7','327779','c2ffe0'),
    'Raccoon': ('af9174','4e352d','ffeac9'),
    'Axolotl': ('ffb5c7','e7547b','ffe7e1'),
    'RedPanda': ('be5325','64261c','fff2de'),
    'LilacBunny': ('c39ae4','9169b5','fff1dc')
}

def sculpt(name, folder):
    body, dark, cream = palette[name]
    vertices, faces, joints = [], [], []
    groom = random.Random(7187)
    # Short velvet on smooth animals, longer wool around the mane and fleece.
    pile = (.52 if name in ('Axolotl','MintTurtle','Dragonling','Seal','Elephant','WingPig')
            else 1.18 if name in ('Lamb','SnowYeti','LionCub') else 1.)
    def oval(bone, color, x,y,z, w,h,d, tilt=0, taper=0, rings=10, density=0):
        # Local Y is up. Taper shapes ear tips and tufts, with analytic normals.
        rgb = bytes.fromhex(color)
        start = len(vertices)
        cols = rings*2
        c,s = math.cos(math.radians(tilt)),math.sin(math.radians(tilt))
        for j in range(rings+1):
            angle = math.pi*j/rings
            v,r = math.cos(angle), math.sin(angle)
            k = 1-taper*v
            for i in range(cols if 0<j<rings else 1):
                a = 2*math.pi*i/cols
                u,t = r*math.cos(a),r*math.sin(a)
                X,Y = u*w*k,v*h
                A,B,C = u/(w*k),(v+taper*r*r/k)/h,t/(d*k)
                length = math.sqrt(A*A+B*B+C*C)
                vertices.append((x+c*X+s*Y,y-s*X+c*Y,z+t*d*k,
                    (c*A+s*B)/length,(-s*A+c*B)/length,C/length,*rgb,255))
                joints.append(bone)
        def index(j,i):
            if j==0: return start
            if j==rings: return len(vertices)-1
            return start+1+(j-1)*cols+i%cols
        for j in range(rings):
            for i in range(cols):
                a,b,e,f=index(j,i),index(j,i+1),index(j+1,i),index(j+1,i+1)
                # TRN1 stores outward winding. Blender reverses it when swapping Y and Z.
                if j: faces.append((a,b,e))
                if j<rings-1: faces.append((b,f,e))
        # Bake tapered tufts into the existing skin. No extra render pass or particles.
        if not density:
            return
        for _ in range(density):
            v = groom.uniform(-1, 1)
            a = groom.random()*math.tau
            radius = math.sqrt(1-v*v)
            u,t = radius*math.cos(a), radius*math.sin(a)
            k = 1-taper*v
            X,Y = u*w*k,v*h
            px,py,pz = x+c*X+s*Y,y-s*X+c*Y,z+t*d*k
            if py < .042 or (bone == 0 and py > .74): continue
            if bone == 1 and pz < -.28:
                # Keep eyelids, lips and blush clean throughout their animation.
                eye = .197 if name == 'Owl' else .155
                if ((abs(px)-.254)/eye)**2+((py-1.15)/(eye+.035))**2 < 1: continue
                if abs(px)<.125 and .891<py<1.101: continue
                if abs(abs(px)-.407)<.095 and abs(py-1.015)<.06: continue
            if bone in (4,5) and pz < -.465: continue
            if bone in (10,11) and pz < -.102: continue
            A,B,C = u/(w*k),(v+taper*radius*radius/k)/h,t/(d*k)
            length = math.sqrt(A*A+B*B+C*C)
            nx,ny,nz = (c*A+s*B)/length,(-s*A+c*B)/length,C/length
            # Comb down and away from the nose. The root sits below the skin.
            dx,dy,dz = .82*px+groom.uniform(-.39,.39), -.85, groom.uniform(-.37,.37)
            if bone in (10,11): dy = .85
            bx,by,bz = dy*nz-dz*ny,dz*nx-dx*nz,dx*ny-dy*nx
            mag = math.sqrt(bx*bx+by*by+bz*bz)
            if mag < .12: continue
            bx,by,bz = bx/mag,by/mag,bz/mag
            tx,ty,tz = ny*bz-nz*by,nz*bx-nx*bz,nx*by-ny*bx
            half = groom.uniform(.0027,.006)
            rise = pile*groom.uniform(.009,.024)
            sweep = pile*groom.uniform(.014,.039)
            shade = groom.uniform(.89,1.055)
            first = len(vertices)
            for width,up,bend,gain in ((-half,-.005,0,.93),(half,-.005,0,.93),(0,rise,sweep,1.07)):
                tint = [min(255,round(ch*gain*shade)) for ch in rgb]
                vertices.append((px+width*bx+up*nx+bend*tx,py+width*by+up*ny+bend*ty,
                                 pz+width*bz+up*nz+bend*tz,nx,ny,nz,*tint,255))
                joints.append(bone)
            faces.append((first,first+1,first+2))
    ink='301826'
    blush='ff8891'
    oval(0,body,0,.51,0,.461,.496,.409,0,.12,16,density=1580)
    oval(0,cream,0,.436,-.267 if name=='LilacBunny' else -.214,.355,.347,.219,0,.08,18 if name=='LilacBunny' else 14,density=1580)
    face = dark if name in ('SnowYeti','Lamb') else body
    oval(1,face,0,1.13,0,.668,.56,.535,0,.14 if name=='LilacBunny' else .08,22,density=7450)
    if name=='LilacBunny':
        oval(12,cream,0,.352,.451,.18,.18,.18,rings=15,density=290)
        for side in (-1,1):
            bone=int(side>0)
            # The outer lip overlaps a recessed warm pink centre.
            x=.344*side
            oval(10+bone,body,x,1.626,.015,.173,.439,.16,side*5,.16,20,density=830)
            oval(10+bone,dark,x,1.646,-.073,.117,.348,.089,side*5,.19,18)
            oval(10+bone,'e490b0',x,1.647,-.09,.092,.304,.079,side*5,.19,18)
            oval(4+bone,body,.30*side,.196,-.251,.211,.196,.259,rings=16,density=530)
            oval(4+bone,'ec91a3',.30*side,.177,-.498,.119,.112,.033,rings=14)
            oval(2+bone,body,.49*side,.622,-.186,.147,.251,.16,side*29,.13,16,density=590)
            eye=6+bone
            oval(eye,'29172b',.254*side,1.144,-.496,.12,.159,.083,rings=18)
            oval(eye,'50232a',.254*side,1.081,-.539,.094,.083,.044,rings=14)
            oval(eye,'1d1120',.254*side,1.153,-.55,.105,.123,.046,rings=14)
            oval(eye,'fffaff',.254*side-.035,1.209,-.59,.028,.033,.015)
            oval(eye,'ffe4f0',.254*side+.046,1.119,-.593,.009,.009,.007)
            oval(1,'ed8da9',.407*side,1.015,-.417,.076,.045,.025,-side*16)
        oval(1,'9a5779',0,1.059,-.538,.034,.019,.021)
        oval(1,ink,0,.983,-.518,.086,.061,.027)
        oval(1,'ed879c',0,.952,-.537,.051,.02,.013)
    for side in (() if name=='LilacBunny' else (-1,1)):
        b=int(side>0)
        def pair(color,x,y,z,w,h,d,angle=0,taper=0,bone=1,r=10,density=0):
            oval(bone,color,x*side,y,z,w,h,d,side*angle,taper,r,density)
        foot=dark if name in ('Calf','RedPanda','Raccoon','LeafFox','Lamb') else body
        pair(foot,.297,.18,-.24,.208,.18,.248,12,0,4+b,14,density=530)
        pair(cream,.297,.155,-.476,.092,.076,.026,0,0,4+b)
        for i in (-1,0,1):
            pair(cream,.297+.068*i,.233+.02*(1-abs(i)),-.465,.027,.033,.018,0,0,4+b,6)
        pair(foot if name in ('RedPanda','Raccoon') else body,.456,.516,-.133,.15,.259,.151,32,0,2+b,12,density=590)
        if name in ('LeafFox','RedPanda','Raccoon','JellyCat','MintBat','Owl','AcornSquirrel'):
            large=name=='MintBat'
            pair(body,.455,1.549,.035,.19,.385 if large else .282,.14,24,.71,10+b,14,density=660)
            pair(cream,.471,1.59,-.039,.146,.28 if large else .2,.095,24,.69,10+b)
            pair('f7959c',.483,1.62,-.093,.095,.213 if large else .144,.061,24,.64,10+b)
        if name in ('BerryBear','LionCub','Bee','Hedgehog'):
            pair(body,.469,1.508,0,.194,.195,.146,0,0,10+b,14,density=390)
            pair(dark,.469,1.518,-.078,.129,.13,.091,0,0,10+b)
        if name in ('LionCub','SnowYeti','Hedgehog','Lamb'):
            for i in range(10):
                a=(i+.5)*math.pi/10
                color=body if name in ('Lamb','SnowYeti') else dark
                pair(color,.563*math.sin(a),1.134+.459*math.cos(a),-.046,
                     .157,.18 if name=='Lamb' else .255,.214,math.degrees(a),0 if name=='Lamb' else .64,density=100)
        if name in ('Lamb','Calf','WingPig'):
            pair(dark if name=='Calf' else body,.644,1.302,0,.131,.241,.12,96,.33,10+b,density=340)
            pair(blush,.665,1.295,-.07,.081,.185,.068,96,.3,10+b)
        if name in ('Dragonling','Calf','LionCub','SnowYeti'):
            pair('ffefba' if name!='SnowYeti' else dark,.335,1.646,0,.098,.227,.09,21,.73)
        if name=='Elephant':
            pair(body,.645,1.151,.065,.348,.429,.156,14,-.18,10+b,15,density=820)
            pair('e7a9b6',.678,1.137,-.017,.258,.338,.106,14,-.18,10+b,13)
        if name=='Axolotl':
            for i in range(3):
                pair(dark,.682,1.365-.223*i,.05,.088,.296,.083,51+30*i,.4,10+b,density=135)
                pair('ff819a',.687,1.39-.223*i,-.011,.04,.239,.041,51+30*i,.45,10+b)
        if name in ('Bee','WingPig','Dragonling','MintBat'):
            for i in range(3):
                tint='d1efff' if name=='Bee' else 'fff0fa' if name=='WingPig' else dark
                pair(tint,.714-.073*i,.845-.125*i,.16,.135,.397-.06*i,.077,44+20*i,.32,8+b)
                if name in ('MintBat','Dragonling'):
                    pair(body,.716-.073*i,.842-.125*i,.12,.099,.333-.06*i,.059,44+20*i,.34,8+b)
        if name=='Bee':
            pair(dark,.239,1.72,0,.026,.198,.026,31)
            pair(body,.335,1.879,0,.103,.103,.103)
        if name in ('RedPanda','LeafFox','Raccoon'):
            pair(cream,.286,.984,-.39,.327,.172,.122,16,.1,1,14,density=210)
            pair(cream,.242,1.34,-.434,.09,.04,.041,18)
        if name in ('Calf','Raccoon','Owl'):
            pair(cream if name=='Owl' else dark,.291,1.179,-.414,.246,.243,.108,19,.16,1,14)
        # Optical layers share a single eyelid joint, including the two catchlights.
        rad=.153 if name=='Owl' else .111
        depth=-.538 if name in ('Calf','Raccoon','Owl') else -.499
        pair('241625',.254,1.17,depth,rad,rad*1.13,.073,0,0,6+b,14)
        pair('884329',.254,1.13,depth-.043,rad*.819,rad*.72,.036,0,0,6+b)
        pair('24131c',.254,1.184,depth-.056,rad*.796,rad*.87,.036,0,0,6+b,12)
        pair('ffffff',.254-side*.036,1.219,depth-.087,.033,.036,.014,0,0,6+b)
        pair('fff3cc',.254+side*.045,1.135,depth-.088,.014,.015,.01,0,0,6+b,6)
        pair(blush,.396,1.016,-.435,.084,.041,.032,-18)
    if name in ('LeafFox','RedPanda','AcornSquirrel','Raccoon'):
        for i in range(8):
            stripe=cream if name=='LeafFox' and i>4 else dark if name in ('RedPanda','Raccoon') and i%4<2 else body
            radius=.168+.075*math.sin(math.pi*i/7)
            oval(12,stripe,.32+.104*i-.005*i*i,.3+.037*i+.009*i*i,.321,radius,radius*1.16,radius,22,.16,density=205)
    if name=='Owl':
        for row in range(3):
            for j in range(3-row):
                oval(0,'c49661',(j-1+row*.5)*.122,.547-.099*row,-.433,.032,.057,.016,0,-.58,rings=7)
    if name=='Dragonling':
        for side in (-1,1):
            oval(1,'fff3d9',side*.104,.965,-.526,.025,.044,.02,side*12,-.65)
        for j in range(3):
            oval(1,dark,0,1.511+.074*j,-.344+.115*j,.044,.074,.072,0,.4)
    if name=='JellyCat':
        for side in (-1,1):
            for i in range(3):
                oval(1,'fff5ae',side*(.42-.057*i),1.362+.044*i,-.345,.025,.023,.018)
            oval(0,'ffdf76',side*.268,.472,-.383,.072,.046,.027,side*32,.42)
    if name=='LeafFox':
        for i in range(-2,3):
            oval(0,cream,i*.094,.59+.018*abs(i),-.389,.083,.198-.03*abs(i),.073,i*-14,-.54)

        oval(1,'739c39',.034,1.668,-.223,.119,.235,.061,62,.54)
        oval(1,'a9c745',.087,1.69,-.271,.018,.154,.019,62)
    if name=='MintTurtle':
        oval(0,'40878c',.203,.548,.205,.574,.503,.525,rings=16)
        for side in (-1,1):
            oval(0,'388c8e',side*.409,.48,-.108,.162,.29,.291,side*22)
            for j in range(3):
                oval(0,'97d989',side*(.492-.028*abs(j-1)),.318+.157*j,-.277,.1,.098,.096)
            for j in range(3):
                oval(1,'369e94',side*(.058+.085*j),1.467-.037*j,-.409,.038,.046,.034)
        for i in range(7):
            a=math.pi*i/7
            oval(0,'92d899',.21+.504*math.cos(a),.552+.433*math.sin(a),.207,.154,.121,.264,-math.degrees(a))
    if name=='Seal':
        for side in (-1,1):
            oval(12,body,.613+side*.119,.367,.327,.111,.276,.09,side*42)
            for i in range(3):
                oval(1,dark,side*.339,1-.044*i,-.507,.218,.007,.008,side*(10*i-12))
    if name=='Bee':
        oval(0,'9b5727',-.148,.365,-.543,.026,.282,.026,46)
        for j in range(4):
            oval(0,'f7a126',.041+j*.036,.56+j*.036,-.567,.114,.031,.086,46)
        for i in range(2):
            oval(0,dark,0,.295+.239*i,0,.475,.077,.444,rings=16)
    if name in ('BerryBear','Hedgehog','AcornSquirrel','Bee','Raccoon'):
        color={'Raccoon':'72ab45','Bee':'f5a329','AcornSquirrel':'bc7339'}.get(name,'e84155')
        oval(0,color,0,.492,-.46,.153,.185,.127,-22,-.28)
        for side in (-1,1):
            oval(0,dark if name in ('Bee','AcornSquirrel') else '74a738',side*.055,.64,-.485,.048,.104,.042,side*58)
            oval(0,body,side*.197,.482,-.435,.134,.099,.107,side*32)
        if name in ('Hedgehog','BerryBear'):
            for i in range(7):
                oval(0,'ffe6aa',.077*math.sin(i*2.4),.413+.024*i,-.579,.01,.016,.012,rings=5)
    if name=='Hedgehog':
        for i in range(17):
            a=(i-8)*.22
            oval(0,dark,.518*math.sin(a),.621+.517*math.cos(a),.03,.133,.253,.186,math.degrees(a),.6)
    if name in ('Lamb','SnowYeti','Calf','LionCub'):
        for i in range(-2,3):
            oval(1,body,i*.117,1.589-i*i*.015,-.258,.102,.134,.15,-i*24,.27,density=85)
    if name=='LilacBunny':
        pass  # Face and paws are modeled together above.
    elif name=='Elephant':
        for i in range(11):
            oval(13,body,.002*i*i,1.064-.052*i+.0013*i*i,-.536-.017*i,.109-.003*i,.104,.093,density=54)
        oval(13,dark,.204,.674,-.766,.041,.037,.024)
    elif name=='MintTurtle':
        for i in range(-5,6):
            oval(1,ink,i*.028,.984+.0015*i*i,-.526,.023,.014,.014,rings=6)
    elif name=='Owl':
        oval(1,'fda23a',0,1.008,-.548,.075,.093,.084,0,-.62)
    elif name in ('Calf','WingPig'):
        oval(1,'ff9997',0,1.012,-.522,.226,.132,.1,rings=16)
        for side in (-1,1): oval(1,'963638',side*.079,1.018,-.619,.03,.041,.019)
    else:
        if name not in ('JellyCat','Dragonling','MintTurtle','Axolotl','SnowYeti'):
            oval(1,cream,0,1.004,-.499,.205,.156,.094,rings=16)
            oval(1,ink,0,1.079,-.587,.07,.043,.036,0,-.34)
            oval(1,'ffdaa7',-.02,1.096,-.619,.017,.007,.007,rings=6)
            z=-.593
        else: z=-.526
        oval(1,ink,0,.98,z,.095,.064,.024,0,-.24)
        oval(1,'fa7788',0,.957,z-.019,.052,.023,.012)
    assert len(vertices)<65535
    path=folder/(name+'.bytes')
    with path.open('wb') as f:
        f.write(struct.pack('<4sII',b'TRN1',len(vertices),3*len(faces)))
        for v in vertices: f.write(struct.pack('<6f4B',*v))
        for face in faces: f.write(struct.pack('<3H',*face))
    return joints
