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
    def oval(bone, color, x,y,z, w,h,d, tilt=0, taper=0, rings=10, density=0, mark=255):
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
                    (c*A+s*B)/length,(-s*A+c*B)/length,C/length,*rgb,mark))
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
                eye = .210 if name == 'Owl' else .168
                if ((abs(px)-.254)/eye)**2+((py-1.15)/(eye+.040))**2 < 1: continue
                if abs(px)<.145 and .860<py<1.120: continue
                if abs(abs(px)-.407)<.095 and abs(py-1.015)<.06: continue
            if name in ('Dragonling', 'MintBat') and abs(px) > .50 and .46 < py < 1.24 and pz > .02:
                continue
            if bone in (4,5) and pz < -.465: continue
            if bone in (10,11) and pz < -.102: continue
            A,B,C = u/(w*k),(v+taper*radius*radius/k)/h,t/(d*k)
            length = math.sqrt(A*A+B*B+C*C)
            nx,ny,nz = (c*A+s*B)/length,(-s*A+c*B)/length,C/length
            # Front coat is shaded as short fur. Mesh tufts stay on the silhouette.
            if nz < -.62 and abs(nx) < .58 and bone in (0, 1):
                continue
            # Comb down and away from the nose. The root sits below the skin.
            dx,dy,dz = .82*px+groom.uniform(-.39,.39), -.85, groom.uniform(-.37,.37)
            if bone in (10,11): dy = .85
            bx,by,bz = dy*nz-dz*ny,dz*nx-dx*nz,dx*ny-dy*nx
            mag = math.sqrt(bx*bx+by*by+bz*bz)
            if mag < .12: continue
            bx,by,bz = bx/mag,by/mag,bz/mag
            tx,ty,tz = ny*bz-nz*by,nz*bx-nx*bz,nx*by-ny*bx
            half = groom.uniform(.0040,.0080)
            rise = pile*groom.uniform(.004,.008)
            sweep = pile*groom.uniform(.008,.016)
            shade = groom.uniform(.98,1.02)
            first = len(vertices)
            for width,up,bend,gain in ((-half,-.003,0,.99),(half,-.003,0,.99),(0,rise,sweep,1.015)):
                tint = [min(255,round(ch*gain*shade)) for ch in rgb]
                vertices.append((px+width*bx+up*nx+bend*tx,py+width*by+up*ny+bend*ty,
                                 pz+width*bz+up*nz+bend*tz,nx,ny,nz,*tint,255))
                joints.append(bone)
            faces.append((first,first+1,first+2))
    def sheet(bone, color, outline, side, thick=.016, mark=255):
        # Concave outline, so a center fan would fill the scallops into a flat kite.
        rgb = bytes.fromhex(color)
        def cross(a, b, c):
            return (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
        def inside(p, a, b, c):
            c1, c2, c3 = cross(a, b, p), cross(b, c, p), cross(c, a, p)
            return (c1 >= 0 and c2 >= 0 and c3 >= 0) or (c1 <= 0 and c2 <= 0 and c3 <= 0)
        pts2 = [(pt[0], pt[1]) for pt in outline]
        area = sum(pts2[i][0] * pts2[(i + 1) % len(pts2)][1] - pts2[(i + 1) % len(pts2)][0] * pts2[i][1] for i in range(len(pts2)))
        order = list(range(len(outline)))
        if area < 0:
            order.reverse()
        ears = []
        guard = 0
        while len(order) > 3 and guard < 64:
            guard += 1
            clipped = False
            for i in range(len(order)):
                i0, i1, i2 = order[i - 1], order[i], order[(i + 1) % len(order)]
                a, b, c = pts2[i0], pts2[i1], pts2[i2]
                if cross(a, b, c) <= 1e-8:
                    continue
                if any(inside(pts2[j], a, b, c) for j in order if j not in (i0, i1, i2)):
                    continue
                ears.append((i0, i1, i2))
                del order[i]
                clipped = True
                break
            if not clipped:
                break
        if len(order) == 3:
            ears.append((order[0], order[1], order[2]))
        rings = []
        for lift, sign in ((-thick, -1), (thick, 1)):
            ids = []
            for x, y, z in outline:
                # Front sheet sits toward the camera and faces -Z.
                nx, ny, nz = 0.0, 0.12 * sign, -0.94 if sign < 0 else 0.94
                length = math.sqrt(nx * nx + ny * ny + nz * nz)
                vertices.append((x * side, y, z + lift, nx / length, ny / length, nz / length, *rgb, mark))
                joints.append(bone)
                ids.append(len(vertices) - 1)
            rings.append(ids)
        front, back = rings
        for i0, i1, i2 in ears:
            if side > 0:
                faces.append((front[i0], front[i2], front[i1]))
                faces.append((back[i0], back[i1], back[i2]))
            else:
                faces.append((front[i0], front[i1], front[i2]))
                faces.append((back[i0], back[i2], back[i1]))
        count = len(outline)
        for i in range(count):
            f0, f1 = front[i], front[(i + 1) % count]
            b0, b1 = back[i], back[(i + 1) % count]
            if side > 0:
                faces.append((f0, f1, b1))
                faces.append((f0, b1, b0))
            else:
                faces.append((f0, b1, f1))
                faces.append((f0, b0, b1))
    def wing_membrane(bone, color, side, mark=220):
        # Thin bowed membrane with a rounded outer edge. Flat pointed sheets read as leaves.
        rgb = bytes.fromhex(color)
        cols, rows = 23, 12
        front, back = [], []
        grid = []
        for j in range(rows):
            v = j / (rows - 1)
            row = []
            for i in range(cols):
                u = i / (cols - 1)
                # Fan out from the shoulder, then round the tip instead of ending in a point.
                # Rounded membrane fan. The outer edge stays curved, with no leaf tip.
                reach = .36 + u * .58
                tip = 0.0
                if u > .62:
                    tip = (u - .62) / .38
                    reach -= tip * tip * .04
                lead = 1.14 - .06 * u + .05 * math.sin(u * math.pi)
                trail = .72 - .10 * u - .04 * u * u
                # Three soft lobes, kept shallow so the edge stays a membrane.
                lobe = 0.0
                for centre in (.30, .55, .78):
                    d = (u - centre) / .16
                    if abs(d) < 1.0:
                        lobe = max(lobe, math.sqrt(1.0 - d * d))
                trail -= .035 * (1.0 - lobe) * math.sin(min(1.0, u * 1.2) * math.pi)
                if tip > 0.0:
                    mid = .5 * (lead + trail)
                    lead = mid + (lead - mid) * (1.0 - tip * tip)
                    trail = mid + (trail - mid) * (1.0 - tip * tip)
                y = lead * (1 - v) + trail * v
                bow = math.sin(u * math.pi) * .16
                cup = math.sin(v * math.pi) * .03
                z = .00 + bow - cup
                nx = side * (.10 + u * .22)
                ny = .16 - v * .22
                nz = -.90
                length = math.sqrt(nx * nx + ny * ny + nz * nz)
                row.append((reach, y, z, nx / length, ny / length, nz / length))
            grid.append(row)
        def emit(lift, sign, bucket):
            ids = []
            for row in grid:
                line = []
                for x, y, z, nx, ny, nz in row:
                    vertices.append((x * side, y, z + lift, nx * sign if sign < 0 else -nx, ny, -nz if sign > 0 else nz, *rgb, mark))
                    joints.append(bone)
                    line.append(len(vertices) - 1)
                ids.append(line)
            bucket.extend(ids)
        emit(-.012, -1, front)
        emit(.012, 1, back)
        for j in range(rows - 1):
            for i in range(cols - 1):
                a, b = front[j][i], front[j][i + 1]
                c, d = front[j + 1][i], front[j + 1][i + 1]
                if side > 0:
                    faces.append((a, c, b)); faces.append((b, c, d))
                else:
                    faces.append((a, b, c)); faces.append((b, d, c))
                a, b = back[j][i], back[j][i + 1]
                c, d = back[j + 1][i], back[j + 1][i + 1]
                if side > 0:
                    faces.append((a, b, c)); faces.append((b, d, c))
                else:
                    faces.append((a, c, b)); faces.append((b, c, d))
        # Rim so the membrane has a thin edge instead of a paper cut.
        for i in range(cols - 1):
            for ring_f, ring_b in ((front[0], back[0]), (front[-1], back[-1])):
                f0, f1 = ring_f[i], ring_f[i + 1]
                b0, b1 = ring_b[i], ring_b[i + 1]
                faces.append((f0, b0, f1)); faces.append((f1, b0, b1))
        for j in range(rows - 1):
            for ring_f, ring_b in (([front[j][0], front[j + 1][0]], [back[j][0], back[j + 1][0]]),
                                   ([front[j][-1], front[j + 1][-1]], [back[j][-1], back[j + 1][-1]])):
                faces.append((ring_f[0], ring_f[1], ring_b[0]))
                faces.append((ring_f[1], ring_b[1], ring_b[0]))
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
            oval(4+bone,'fff6e4',.30*side,.150,-.514,.158,.118,.046,rings=14)
            oval(4+bone,'f0b49a',.30*side,.140,-.544,.102,.076,.024,rings=12)
            oval(4+bone,'ffe0d0',.30*side,.134,-.560,.048,.034,.014,rings=10)
            for toe in (-1.5,-0.5,0.5,1.5):
                oval(4+bone,'f3c2a4',(.30+.050*toe)*side,.228+.012*(1-abs(toe)),-.530,.030,.034,.022,rings=8)
                oval(4+bone,'ffe8d8',(.30+.050*toe)*side,.234+.012*(1-abs(toe)),-.546,.013,.015,.009,rings=6)
            oval(2+bone,body,.49*side,.622,-.186,.147,.251,.16,side*29,.13,16,density=590)
            eye=6+bone
            oval(eye,'1a120e',.254*side,1.164,-.478,.168,.174,.078,rings=22)
            oval(eye,'623018',.254*side,1.154,-.560,.138,.142,.108,rings=22)
            oval(eye,'0a0808',.254*side,1.156,-.628,.046,.050,.040,rings=16)
            oval(eye,'fffdf8',.254*side-.048,1.226,-.668,.046,.050,.024)
            oval(eye,'d7ecff',.254*side+.042,1.122,-.656,.016,.018,.010)
            oval(1,'ed8da9',.407*side,1.015,-.417,.076,.045,.025,-side*16)
        oval(1,'e08aaa',0,1.078,-.628,.074,.056,.062,rings=16)
        oval(1,'c45c80',0,1.072,-.664,.056,.038,.036,rings=14)
        oval(1,'3a1820',-.028,1.086,-.688,.018,.014,.012,rings=8)
        oval(1,'3a1820',.028,1.086,-.688,.018,.014,.012,rings=8)
        oval(1,'fff6f8',-.012,1.098,-.692,.010,.007,.006,rings=6)
        oval(1,'4a2430',0,.948,-.612,.152,.088,.064,0,-.14,rings=16)
        oval(1,'2a1218',0,.942,-.640,.116,.054,.036,rings=12)
        oval(1,'f08aa0',0,.916,-.662,.096,.040,.028,rings=12)
        oval(1,'ffd4dc',0,.908,-.676,.056,.020,.014,rings=10)
        oval(1,'fff8f2',-.046,.978,-.652,.020,.032,.014,8,-.2,8)
        oval(1,'fff8f2',.046,.978,-.652,.020,.032,.014,-8,-.2,8)
        for side in (-1,1):
            oval(1,'fff8f2',side*.046,.992,-.556,.014,.022,.012,side*8,-.3,8)
    for side in (() if name=='LilacBunny' else (-1,1)):
        b=int(side>0)
        def pair(color,x,y,z,w,h,d,angle=0,taper=0,bone=1,r=10,density=0,mark=255):
            oval(bone,color,x*side,y,z,w,h,d,side*angle,taper,r,density,mark)
        foot=dark if name in ('Calf','RedPanda','Raccoon','LeafFox','Lamb') else body
        pair(foot,.297,.18,-.24,.208,.18,.248,12,0,4+b,14,density=530)
        pair('fff6e4',.297,.128,-.512,.156,.120,.046,0,0,4+b,14)
        pair('f0b49a',.297,.118,-.542,.100,.074,.024,0,0,4+b,12)
        pair('ffe0d0',.297,.112,-.558,.048,.034,.014,0,0,4+b,10)
        for i in (-1.5,-0.5,0.5,1.5):
            pair('f3c2a4',.297+.052*i,.228+.012*(1-abs(i)),-.528,.030,.034,.022,0,0,4+b,8)
            pair('ffe8d8',.297+.052*i,.234+.012*(1-abs(i)),-.544,.013,.015,.009,0,0,4+b,6)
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
            pair('ffefba' if name!='SnowYeti' else dark,.335,1.646,0,.092,.214,.086,18,.62,r=16)
        if name=='Elephant':
            pair(body,.645,1.151,.065,.348,.429,.156,14,-.18,10+b,15,density=820)
            pair('e7a9b6',.678,1.137,-.017,.258,.338,.106,14,-.18,10+b,13)
        if name=='Axolotl':
            for i in range(3):
                pair(dark,.682,1.365-.223*i,.05,.088,.296,.083,51+30*i,.4,10+b,density=135)
                pair('ff819a',.687,1.39-.223*i,-.011,.04,.239,.041,51+30*i,.45,10+b)
        if name in ('Bee','WingPig'):
            for i in range(3):
                tint='d1efff' if name=='Bee' else 'fff0fa'
                pair(tint,.714-.073*i,.845-.125*i,.16,.135,.397-.06*i,.077,44+20*i,.32,8+b,mark=220)
        if name in ('Dragonling','MintBat'):
            # Thin bowed membrane in the coat colour. Alpha marks the sheet for lighting.
            membrane = 'f3f0b8' if name=='Dragonling' else 'd4f4e4'
            bone = 8 + b
            pair(body,.42,.98,.04,.12,.16,.09,18,.10,bone,12,density=40)
            wing_membrane(bone, membrane, side)
        if name=='Bee':
            pair(dark,.239,1.72,0,.026,.198,.026,31)
            pair(body,.335,1.879,0,.103,.103,.103)
        if name in ('RedPanda','LeafFox','Raccoon'):
            pair(cream,.286,.984,-.39,.327,.172,.122,16,.1,1,14,density=210)
            pair(cream,.242,1.34,-.434,.09,.04,.041,18)
        if name in ('Calf','Raccoon','Owl'):
            pair(cream if name=='Owl' else dark,.291,1.179,-.414,.246,.243,.108,19,.16,1,14)
        # Optical layers share a single eyelid joint, including the two catchlights.
        rad=.168 if name=='Owl' else .132
        depth=-.538 if name in ('Calf','Raccoon','Owl') else -.499
        # Glass eye: dark socket, warm iris, pupil, and two catchlights on the same blink joint.
        pair('1a120e',.254,1.172,depth+.008,rad*1.24,rad*1.28,.078,0,0,6+b,22)
        pair('623018',.254,1.156,depth-.078,rad*1.06,rad*1.08,.110,0,0,6+b,22)
        pair('0a0808',.254,1.160,depth-.146,rad*.34,rad*.36,.042,0,0,6+b,16)
        pair('fffdf8',.254-side*.046,1.232,depth-.176,.046,.050,.024,0,0,6+b)
        pair('d7ecff',.254+side*.040,1.128,depth-.164,.016,.018,.010,0,0,6+b,8)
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
        # Muzzle, nose and smile stay on the head joint with the eyes.
        oval(1,'ffe6b4',0,1.018,-.668,.176,.118,.150,0,-.04,18,density=180)
        oval(1,'f3d39a',0,1.086,-.792,.070,.050,.056,0,-.06,16)
        oval(1,'3a241c',0,1.082,-.832,.052,.036,.034,0,-.10,14)
        oval(1,'1a100e',-.030,1.094,-.856,.020,.016,.014,rings=8)
        oval(1,'1a100e',.030,1.094,-.856,.020,.016,.014,rings=8)
        oval(1,'6a4a3c',-.030,1.100,-.864,.009,.007,.006,rings=6)
        oval(1,'6a4a3c',.030,1.100,-.864,.009,.007,.006,rings=6)
        oval(1,'fff6ee',-.012,1.108,-.860,.010,.007,.006,rings=6)
        oval(1,'4a2428',0,.922,-.742,.156,.086,.066,0,-.12,16)
        oval(1,'2a1218',0,.918,-.768,.118,.052,.036,rings=12)
        oval(1,'f08aa0',0,.900,-.790,.100,.042,.030,rings=12)
        oval(1,'ffd0c4',0,.892,-.804,.062,.022,.016,rings=10)
        for side in (-1,1):
            oval(1,'fff8ea',side*.046,.962,-.792,.020,.034,.016,side*8,-.16,8)
            oval(1,'f6e2c8',side*.092,.948,-.760,.028,.016,.014,side*18,0,8)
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
        oval(1,'3a2420',0,.990,-.548,.070,.042,.036,rings=14)
        oval(1,'1a100e',-.020,1.006,-.572,.014,.010,.008,rings=6)
        oval(1,'1a100e',.020,1.006,-.572,.014,.010,.008,rings=6)
        oval(1,'4a2428',0,.948,-.540,.078,.040,.030,rings=12)
        oval(1,'e87888',0,.936,-.558,.046,.020,.014,rings=10)
    elif name=='Owl':
        oval(1,'fda23a',0,1.008,-.568,.080,.098,.096,0,-.62)
        oval(1,'c56a22',0,.986,-.640,.046,.028,.022,0,-.4)
        oval(1,'2a1810',-.018,1.030,-.658,.014,.010,.008,rings=6)
        oval(1,'2a1810',.018,1.030,-.658,.014,.010,.008,rings=6)
        oval(1,'ffe2b0',0,1.018,-.652,.012,.008,.006,rings=6)
        oval(1,'4a2428',0,.930,-.560,.070,.036,.028,rings=12)
        oval(1,'e87888',0,.918,-.578,.042,.018,.014,rings=10)
    elif name in ('Calf','WingPig'):
        oval(1,'ff9997',0,1.012,-.522,.226,.132,.1,rings=16)
        for side in (-1,1):
            oval(1,'6a2428',side*.079,1.018,-.628,.034,.046,.024)
            oval(1,'2a1014',side*.079,1.016,-.652,.018,.024,.012)
            oval(1,'c46868',side*.072,1.028,-.656,.008,.007,.005,rings=6)
        oval(1,'4a2428',0,.930,-.560,.090,.040,.030,rings=12)
        oval(1,'f08aa0',0,.918,-.578,.056,.022,.016,rings=10)
    else:
        if name not in ('JellyCat','Dragonling','MintTurtle','Axolotl','SnowYeti'):
            oval(1,cream,0,.996,-.548,.232,.164,.132,rings=16)
            oval(1,'4a3028',0,1.094,-.700,.084,.056,.062,0,-.08,16)
            oval(1,'2c1c18',0,1.088,-.738,.062,.038,.036,0,-.12,14)
            oval(1,'140e0c',-.032,1.104,-.762,.022,.016,.014,rings=8)
            oval(1,'140e0c',.032,1.104,-.762,.022,.016,.014,rings=8)
            oval(1,'6a4a3c',-.032,1.110,-.770,.009,.007,.006,rings=6)
            oval(1,'6a4a3c',.032,1.110,-.770,.009,.007,.006,rings=6)
            oval(1,'fff4ea',-.014,1.116,-.768,.012,.008,.006,rings=6)
            z=-.670
        else:
            z=-.548
            if name!='Dragonling':
                oval(1,'3a2428',0,1.058,z-.056,.058,.040,.042,0,-.16,14)
                oval(1,'221418',0,1.052,z-.080,.044,.028,.026,0,-.16,12)
                oval(1,'100c10',-.022,1.066,z-.098,.016,.012,.010,rings=8)
                oval(1,'100c10',.022,1.066,z-.098,.016,.012,.010,rings=8)
                oval(1,'fff4f0',-.010,1.074,z-.100,.008,.006,.005,rings=6)
        if name!='Dragonling':
            oval(1,'4a2428',0,.944,z-.040,.154,.088,.064,0,-.12,16)
            oval(1,'2a1218',0,.938,z-.066,.116,.054,.036,rings=12)
            oval(1,'fa7788',0,.914,z-.088,.098,.040,.028,rings=12)
            oval(1,'ffd0c8',0,.906,z-.100,.058,.020,.014,rings=10)
            for side in (-1,1):
                oval(1,'fff8ea',side*.048,.972,z-.078,.018,.032,.014,side*8,-.18,8)
    assert len(vertices)<65535
    path=folder/(name+'.bytes')
    with path.open('wb') as f:
        f.write(struct.pack('<4sII',b'TRN1',len(vertices),3*len(faces)))
        for v in vertices: f.write(struct.pack('<6f4B',*v))
        for face in faces: f.write(struct.pack('<3H',*face))
    return joints
