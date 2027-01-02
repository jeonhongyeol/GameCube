"""Round-bodied trail cast, in reading order of the two supplied character sheets.
Dimensions are radii. Generate through rig_friends.py so every part gets a pivot.
"""
import math
import random
import struct


# body, contrast, muzzle
palette = {
    'Dragonling': ('a6d464','4a8a52','f3e2a4'),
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
    # Short pile on every friend. A lower multiplier left quiz coats looking smooth.
    pile = (1.04 if name in ('Axolotl','MintTurtle','Dragonling','Seal','Elephant','WingPig')
            else 1.12 if name in ('Lamb','SnowYeti','LionCub') else 1.06)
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
                eye = .210 if name == 'Owl' else (.188 if name == 'Dragonling' else .152)
                if ((abs(px)-.250)/eye)**2+((py-1.164)/(eye+.028))**2 < 1: continue
                if abs(px)<.070 and .955<py<1.055: continue
                if name=='Dragonling' and abs(px)<.115 and .900<py<1.055: continue
                if abs(abs(px)-.407)<.062 and abs(py-1.015)<.040: continue
            if name in ('Dragonling', 'MintBat') and abs(px) > .50 and .46 < py < 1.24 and pz > .02:
                continue
            # Cream pads stay smooth. The green rim keeps short fur so the foot is not a hard disk.
            if bone in (4,5) and pz < -.562: continue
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
            # Short pile across the front. Tall cards quilted the coat into plastic diamonds.
            rise = pile*groom.uniform(.0066,.0104)
            sweep = pile*groom.uniform(.0046,.0080)
            half = groom.uniform(.0052,.0082)
            # Front cards stay on the skin. Silhouette cards stay short, wide and low so the outline stays round.
            edge = 1.0 - abs(nz)
            if edge >= .12 or ny <= -.12:
                # Short overlapping cards. A tall tip printed a thin sawtooth; a flat card left a hard rim.
                # Short overlapping cards. Tall tips printed teeth; flat cards left a hard rim.
                # Overlapping rim cards. Flat cards left a hard polygon; tall tips printed teeth.
                rise *= .16 * groom.uniform(.86, 1.06)
                half *= 2.20
                sweep *= .04
            elif bone in (4, 5) or (name == 'Dragonling' and py > 1.52):
                # Horns, feet and the crown keep a round fur rim, not a hard disk.
                rise *= .28 * groom.uniform(.86, 1.06)
                half *= 2.10
                sweep *= .08
            elif nz < -.34 and bone in (0, 1):
                # Front nap stays in the coat. Raised cards printed scratches across the face.
                rise *= .34
                sweep *= .28
                half *= 1.8
            # Cream horns stay the photographed cream. Coat cards speckled them gray.
            if name == 'Dragonling' and rgb[0] > 220 and rgb[1] > 190 and rgb[2] > 140 and py < 1.52:
                continue
            shade = groom.uniform(.995,1.005)
            first = len(vertices)
            for width,up,bend,gain in ((-half,-.002,0,.999),(half,-.002,0,.999),(0,rise,sweep,1.001)):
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
    def wing_membrane(bone, color, vein, side, mark=220, scale=1.0, drop=0.0):
        # Soft membrane wing. Broad veins stay in the animal hue; the rim stays lighter.
        base = bytes.fromhex(color)
        rib = bytes.fromhex(vein)
        glow = bytes(min(214, round(base[k] * 1.04 + 8)) for k in range(3))
        cols, rows = 29, 17
        front, back = [], []
        grid = []
        for j in range(rows):
            v = j / (rows - 1)
            row = []
            for i in range(cols):
                u = i / (cols - 1)
                root = .40
                tip = .94 * scale
                reach = root + (tip - root) * (u ** .88)
                lead = 1.16 + .10 * u
                trail = .84 - .05 * u
                if u > .78:
                    tip_k = math.sqrt(max(0.0, 1.0 - ((u - .78) / .22) ** 2))
                    mid_y = (lead + trail) * .5
                    half = (lead - trail) * .5 * max(.34, tip_k)
                    lead, trail = mid_y + half, mid_y - half
                y = (lead * (1 - v) + trail * v) * scale + drop * (1.0 - scale)
                y -= drop
                y += .08 * (u ** 1.2) * scale
                across = v * 2.0 - 1.0
                mid = math.exp(-(across / .18) ** 2) * (.94 - .16 * u)
                side_v = 0.0
                for centre, reach_v, aim, width in ((.28, .64, .58, .10), (.48, .72, .74, .095), (.66, .60, .60, .085)):
                    t = (u - centre) / reach_v
                    if t < -.04 or t > 1.12:
                        continue
                    target = .10 + (aim - .10) * min(1.0, max(0.0, t))
                    spoke = abs(abs(across) - target)
                    fade = math.sin(min(1.0, max(0.0, t)) * math.pi) ** .65
                    side_v = max(side_v, math.exp(-(spoke / width) ** 2) * fade * .92)
                vein_w = min(1.0, mid * 1.00 + side_v * .96)
                edge_w = max(0.0, abs(across) - .50) / .50
                edge_w = max(edge_w, max(0.0, u - .70) / .30)
                blade = [base[k] for k in range(3)]
                tint = bytes(min(220, max(0, round(
                    blade[k] * (1.0 - .36 * vein_w) + rib[k] * (.36 * vein_w)
                    + (glow[k] - blade[k]) * (.42 * edge_w) * (1.0 - .40 * vein_w)
                ))) for k in range(3))
                bow = math.sin(u * math.pi) * .078 * scale
                cup = math.sin(v * math.pi) * .055
                z = .04 + bow - cup
                slope = (v * 2.0 - 1.0) * .28
                nx = side * (.12 + u * .16 + slope * .20)
                ny = .16 - v * .18
                nz = -.90 + cup + abs(slope) * .04
                length = math.sqrt(nx * nx + ny * ny + nz * nz)
                row.append((reach, y, z, nx / length, ny / length, nz / length, tint))
            grid.append(row)
        def emit(lift, sign, bucket):
            ids = []
            for j, row in enumerate(grid):
                line = []
                for i, (x, y, z, nx, ny, nz, tint) in enumerate(row):
                    edge = min(i, cols - 1 - i, j, rows - 1 - j)
                    # Continuous rim fade. Stepped marks printed a dotted leaf edge.
                    # Only the outer rim fades. A 22-cell gate marked the whole leaf as an edge.
                    # Stay inside the wing alpha band. A mark below .72 rendered as a hard opaque rim.
                    rim_mark = mark if edge >= 10 else int(round(190 + (mark - 190) * (edge / 10.0)))
                    vertices.append((x * side, y, z + lift, nx * sign if sign < 0 else -nx, ny, -nz if sign > 0 else nz, *tint, rim_mark))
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
    def leaf_sheet(bone, color, vein, side, cx, cy, cz, length, width, ang, mark=214):
        # Soft leaf blade. Midrib and side veins are broad bands, not scratched lines.
        base = bytes.fromhex(color)
        rib = bytes.fromhex(vein)
        glow = bytes(min(230, round(base[k] * .98 + (28 if k == 1 else 22 if k == 0 else 8))) for k in range(3))
        cols, rows = 45, 31
        ca, sa = math.cos(math.radians(ang)), math.sin(math.radians(ang))
        samples = []
        for j in range(rows):
            v = j / (rows - 1)
            across = v * 2.0 - 1.0
            row = []
            for i in range(cols):
                u = i / (cols - 1)
                # Oval leaf. The outline stays round at the base and the tip.
                oval = ((u - .50) / .50) ** 2
                taper = math.sqrt(max(0.0, 1.0 - oval))
                taper = max(.08, taper)
                along = (u - .18) * length
                lat = across * width * .5 * taper
                # Veins stay wider than one mesh cell so they read as continuous ribs.
                mid = math.exp(-(across / .046) ** 2) * (1.0 - .02 * u)
                side_v = 0.0
                for centre, reach_v, aim, span in (
                    (.14, .52, .58, .038),
                    (.30, .56, .74, .034),
                    (.46, .50, .68, .032),
                    (.62, .36, .50, .030),
                ):
                    t = (u - centre) / reach_v
                    if t < -.02 or t > 1.08:
                        continue
                    target = .04 + (aim - .04) * min(1.0, max(0.0, t))
                    spoke = abs(abs(across) - target)
                    fade = math.sin(min(1.0, max(0.0, t)) * math.pi) ** .42
                    side_v = max(side_v, math.exp(-(spoke / span) ** 2) * fade)
                vein_w = min(1.0, mid * .16 + side_v * .09)
                margin = max(0.0, abs(across) - .56) / .44
                margin = max(margin, max(0.0, u - .72) / .28)
                margin *= .28 + .50 * math.sin(min(1.0, max(0.0, (u - .02) / .96)) * math.pi)
                margin = min(1.0, margin * 0.16)
                # Veins stop before the rim so the leaf edge stays a soft sheet.
                vein_w *= 1.0 - margin * .92
                # Blade stays a leaf green. The rim lightens so transmission can read.
                blade = [min(228, base[k] + (10 if k == 1 else 8 if k == 0 else 2)) for k in range(3)]
                tint = bytes(min(242, max(0, round(
                    blade[k] * (1.0 - .24 * vein_w) + rib[k] * (.24 * vein_w)
                    + (min(246, glow[k] + 16) - blade[k]) * (1.15 * margin) * (1.0 - .12 * vein_w)
                ))) for k in range(3))
                # Cup and bow so the blade shades as a curved leaf, not a flat sheet.
                cup = (across * across) * .28
                bow = math.sin(u * math.pi) * .18
                curl = math.sin(u * math.pi) * across * .070
                ridge = mid * .028 + side_v * .014
                x = cx + ca * along - sa * lat
                y = cy + sa * along + ca * lat
                z = cz + cup - bow + curl - ridge
                row.append([x, y, z, tint])
            samples.append(row)
        grid = []
        for j in range(rows):
            out = []
            for i in range(cols):
                i0, i1 = max(0, i - 1), min(cols - 1, i + 1)
                j0, j1 = max(0, j - 1), min(rows - 1, j + 1)
                du = [samples[j][i1][k] - samples[j][i0][k] for k in range(3)]
                dv = [samples[j1][i][k] - samples[j0][i][k] for k in range(3)]
                nx = du[1] * dv[2] - du[2] * dv[1]
                ny = du[2] * dv[0] - du[0] * dv[2]
                nz = du[0] * dv[1] - du[1] * dv[0]
                # Front faces the camera. Emit mirrors the blade with the wing side.
                if nz > 0:
                    nx, ny, nz = -nx, -ny, -nz
                length_n = math.sqrt(nx * nx + ny * ny + nz * nz) or 1.0
                x, y, z, tint = samples[j][i]
                out.append((x, y, z, side * nx / length_n, ny / length_n, nz / length_n, tint))
            grid.append(out)
        front, back = [], []
        def emit(lift, sign, bucket):
            ids = []
            for j, row in enumerate(grid):
                line = []
                for i, (x, y, z, nx, ny, nz, tint) in enumerate(row):
                    edge = min(i, cols - 1 - i, j, rows - 1 - j)
                    # Rim marks stay inside the wing band and fade the geometric edge.
                    # Continuous rim fade. Stepped marks printed a dotted leaf edge.
                    # Only the outer rim fades. A 22-cell gate marked the whole leaf as an edge.
                    # Stay inside the wing alpha band. A mark below .72 rendered as a hard opaque rim.
                    rim_mark = mark if edge >= 10 else int(round(190 + (mark - 190) * (edge / 10.0)))
                    vertices.append((x * side, y, z + lift,
                                     nx * sign if sign < 0 else -nx,
                                     ny, -nz if sign > 0 else nz, *tint, rim_mark))
                    joints.append(bone)
                    line.append(len(vertices) - 1)
                ids.append(line)
            bucket.extend(ids)
        emit(-.007, -1, front)
        emit(.007, 1, back)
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
    def leaf_fan(bone, color, vein, side):
        # Two round leaves beside the head. All vertices stay on the wing joint.
        for ang, cx, cy, cz, length, width in (
            (22, .30, 1.10, -.10, .74, .70),
            (-12, .32, .82, -.08, .70, .66),
        ):
            leaf_sheet(bone, color, vein, side, cx, cy, cz, length, width, ang)
    ink='301826'
    blush='f0a4a6'
    oval(0,body,0,.51,0,.461,.496,.409,0,.12,16,density=1280)
    # Cream belly is painted on the body. A second oval left a hard rim in front of the coat.
    face = dark if name in ('SnowYeti','Lamb') else body
    # Hedgehog spines already fill the vertex budget. A lighter face keeps the mesh under 65535.
    oval(1,face,0,1.13,0,.668,.56,.535,0,.14 if name=='LilacBunny' else .08,22,density=3600 if name=='Hedgehog' else (4920 if name=='Dragonling' else 5400))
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
            oval(eye,body,.254*side,1.162,-.468,.214,.220,.076,rings=16)
            oval(eye,body,.254*side,1.214,-.540,.168,.042,.036,rings=12)
            oval(eye,body,.254*side,1.118,-.528,.160,.038,.032,rings=12)
            oval(eye,'2a221c',.254*side,1.164,-.508,.148,.154,.062,rings=22)
            oval(eye,'6b3418',.254*side,1.154,-.574,.128,.134,.112,rings=22)
            oval(eye,'3a2014',.254*side,1.156,-.636,.108,.112,.080,rings=18)
            oval(eye,'1a1410',.254*side,1.156,-.664,.034,.036,.028,rings=16)
            oval(eye,'fff6ee',.254*side-.028,1.208,-.694,.012,.013,.008)
            oval(eye,'e7f4ff',.254*side+.020,1.122,-.678,.006,.007,.004)
            oval(1,'e8a0b4',.407*side,1.015,-.417,.084,.052,.028,-side*16)
        oval(1,cream,0,1.010,-.560,.178,.128,.116,rings=16)
        oval(1,'e08aaa',0,1.086,-.668,.082,.062,.070,rings=16)
        oval(1,'b44868',0,1.078,-.708,.060,.042,.042,rings=14)
        oval(1,'3a1820',-.030,1.092,-.732,.020,.016,.014,rings=8)
        oval(1,'3a1820',.030,1.092,-.732,.020,.016,.014,rings=8)
        oval(1,'fff6f8',-.014,1.104,-.736,.012,.008,.007,rings=6)
        oval(1,'4a2430',0,.952,-.640,.080,.030,.026,0,-.10,rings=14)
        oval(1,'2a1218',0,.946,-.652,.054,.016,.012,rings=10)
        oval(1,'e87890',0,.942,-.658,.034,.010,.008,rings=8)
    for side in (() if name=='LilacBunny' else (-1,1)):
        b=int(side>0)
        def pair(color,x,y,z,w,h,d,angle=0,taper=0,bone=1,r=10,density=0,mark=255):
            oval(bone,color,x*side,y,z,w,h,d,side*angle,taper,r,density,mark)
        foot=dark if name in ('Calf','RedPanda','Raccoon','LeafFox','Lamb') else body
        pair(foot,.297,.18,-.24,.208,.18,.248,12,0,4+b,14,density=530)
        # Pads stay close to the foot coat. A bright cream disk read as a hard plate.
        pad = cream if name in ('RedPanda','Raccoon','LeafFox','Calf','Lamb') else body
        pair(pad,.297,.128,-.512,.118,.088,.028,0,0,4+b,14)
        pair(cream,.297,.118,-.538,.062,.046,.014,0,0,4+b,12)
        pair('e8c8b0',.297,.112,-.552,.028,.020,.008,0,0,4+b,10)
        for i in (-1.5,-0.5,0.5,1.5):
            pair('f3c2a4',.297+.052*i,.228+.012*(1-abs(i)),-.528,.030,.034,.022,0,0,4+b,8)
            pair('ffe8d8',.297+.052*i,.234+.012*(1-abs(i)),-.544,.013,.015,.009,0,0,4+b,6)
        pair(foot if name in ('RedPanda','Raccoon') else body,.456,.516,-.133,.15,.259,.151,32,0,2+b,12,density=590)
        if name in ('LeafFox','RedPanda','Raccoon','JellyCat','MintBat','Owl','AcornSquirrel'):
            large=name=='MintBat'
            # Rounder ear tips. A sharp taper printed teeth on the silhouette.
            pair(body,.455,1.549,.035,.19,.385 if large else .282,.14,24,.42,10+b,18,density=660)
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
                     .168,.16 if name=='Lamb' else .17,.18,math.degrees(a),0 if name=='Lamb' else .18,density=100)
        if name in ('Lamb','Calf','WingPig'):
            pair(dark if name=='Calf' else body,.644,1.302,0,.131,.241,.12,96,.33,10+b,density=340)
            pair(blush,.665,1.295,-.07,.081,.185,.068,96,.3,10+b)
        if name in ('Dragonling','Calf','LionCub','SnowYeti'):
            # Cream horns match the photographed plush. Short fur cards keep the rim round.
            horn = 'f7e6b0' if name=='Dragonling' else ('ffefba' if name!='SnowYeti' else dark)
            # Soft cream horn on the front crown. Green cards painted the photographed horn gray.
            horn_density = 180 if name=='Dragonling' else 640
            # Round cream horns. A sharp taper printed a hard spike on the crown.
            horn_taper = .10 if name=='Dragonling' else .04
            horn_h = .150 if name=='Dragonling' else .132
            # Mark 236 is smooth cream. Coat shading turned the photographed horn gray.
            pair(horn,.292,1.628,-.176,.102,horn_h,.090,10,horn_taper,r=18,density=horn_density,mark=236 if name=='Dragonling' else 255)
        if name=='Elephant':
            pair(body,.645,1.151,.065,.348,.429,.156,14,-.18,10+b,15,density=820)
            pair('e7a9b6',.678,1.137,-.017,.258,.338,.106,14,-.18,10+b,13)
        if name=='Axolotl':
            for i in range(3):
                pair(dark,.682,1.365-.223*i,.05,.088,.296,.083,51+30*i,.4,10+b,density=135)
                pair('ff819a',.687,1.39-.223*i,-.011,.04,.239,.041,51+30*i,.45,10+b)
        if name in ('Bee','WingPig'):
            # Membrane keeps the animal hue. Light passes through without bleaching it.
            tint, vein = ('3d7eae', '163e66') if name=='Bee' else ('d45678', '8a2848')
            bone = 8 + b
            wing_membrane(bone, tint, vein, side, scale=1.02, drop=.02)
        if name=='Dragonling':
            # Round plush ears on the head. A pointed oval printed teeth on the crown.
            pair(body,.46,1.50,.02,.20,.26,.15,18,.04,10+b,22,density=220)
            pair(cream,.48,1.50,-.04,.13,.18,.08,18,.03,10+b,18)
            pair('f0a4a6',.49,1.50,-.08,.08,.12,.05,18,.02,10+b,16)
        if name in ('Dragonling','MintBat'):
            # Leaf green stays close to the coat. Pale paint reads as a white membrane.
            membrane, vein = ('8fbe58', '3a6a2c') if name=='Dragonling' else ('8ec8a8', '356858')
            bone = 8 + b
            pair(body,.42,.98,.04,.10,.12,.07,16,.10,bone,12,density=28)
            leaf_fan(bone, membrane, vein, side)
        if name=='Bee':
            pair(dark,.239,1.72,0,.026,.198,.026,31)
            pair(body,.335,1.879,0,.103,.103,.103)
        if name in ('RedPanda','LeafFox','Raccoon'):
            pair(cream,.286,.984,-.39,.327,.172,.122,16,.1,1,14,density=210)
            pair(cream,.242,1.34,-.434,.09,.04,.041,18)
        if name in ('Calf','Raccoon','Owl'):
            pair(cream if name=='Owl' else dark,.291,1.179,-.414,.246,.243,.108,19,.16,1,14)
        # Optical layers share a single eyelid joint, including the two catchlights.
        rad=.146 if name=='Owl' else (.150 if name=='Dragonling' else .136)
        depth=-.548 if name in ('Calf','Raccoon','Owl') else (-.590 if name=='Dragonling' else -.538)
        # Glass eye sits in a fur rim. Socket, iris, pupil and catchlights blink together.
        pair(body,.250,1.164,depth+.090,rad*1.62,rad*1.56,.096,0,0,6+b,16)
        # Soft upper lid only. A lower rim cut the eye into an angry slit.
        pair(body,.250,1.186+rad*.10,depth-.004,rad*1.02,rad*.045,.016,0,0,6+b,12)
        if name=='LeafFox':
            pair(cream,.250,1.164,depth+.070,rad*1.42,rad*1.36,.080,0,0,6+b,14)
        iris = '5a3a28' if name=='Dragonling' else '3a2c24'
        pair(iris,.250,1.164,depth+.004,rad*.94,rad*.96,.052,0,0,6+b,28)
        pair('4a3024' if name=='Dragonling' else '4a3830',.250,1.162,depth-.078,rad*.58,rad*.60,.120,0,0,6+b,26)
        pair('2c1c14' if name=='Dragonling' else '32241c',.250,1.162,depth-.150,rad*.38,rad*.40,.070,0,0,6+b,22)
        pair('1c120c' if name=='Dragonling' else '241810',.250,1.162,depth-.196,rad*.22,rad*.24,.046,0,0,6+b,20)
        pair('140e0a',.250,1.164,depth-.236,rad*.10,rad*.11,.030,0,0,6+b,18)
        glint = .042 if name=='Dragonling' else .036
        pair('fffaf4',.250-side*.032,1.210,depth-.262,glint,glint*1.12,.010,0,0,6+b)
        pair('e7f2ff',.250+side*.028,1.134,depth-.248,glint*.30,glint*.34,.006,0,0,6+b,8)
        # Soft cheek. A hard pink oval read as a sticker on a toy face.
        if name != 'Dragonling':
            cheek = 'e0a8aa'
            pair(cheek,.392,1.012,-.486,.150,.084,.016,-4)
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
        # Fur muzzle, nose and smile stay on the head joint and move with the head.
        oval(1,body,0,.986,-.760,.360,.210,.250,0,-.02,22,density=320)
        oval(1,body,0,.972,-.940,.278,.156,.176,0,-.02,18,density=240)
        oval(1,body,-.206,.994,-.930,.164,.126,.140,0,0,14,density=90)
        oval(1,body,.206,.994,-.930,.164,.126,.140,0,0,14,density=90)
        oval(1,'6a4a38',0,1.048,-1.150,.078,.046,.036,0,-.12,16)
        oval(1,'4a3228',0,1.040,-1.178,.056,.028,.022,0,-.10,14)
        oval(1,'2a1c16',-.042,1.054,-1.228,.030,.022,.014,rings=12)
        oval(1,'2a1c16',.042,1.054,-1.228,.030,.022,.014,rings=12)
        oval(1,'f7ebe2',-.020,1.068,-1.224,.014,.010,.007,rings=6)
        oval(1,'e4cfc2',.016,1.064,-1.216,.012,.008,.006,rings=6)
        # Soft open smile. A thin slot read as a toy mouth.
        oval(1,'6a4038',0,.898,-1.196,.086,.022,.014,0,-.06,16)
        oval(1,'d9898c',0,.890,-1.204,.040,.012,.008,0,-.04,12)
        oval(1,'5c4034',-.052,.908,-1.186,.024,.010,.007,18,0,12)
        oval(1,'5c4034',.052,.908,-1.186,.024,.010,.007,-18,0,12)
        # Soft crown tufts. Pointed spikes printed teeth along the head.
        for j in range(3):
            oval(1,body,0,1.500+.060*j,-.330+.090*j,.046,.050,.048,0,.08,density=16)
    if name=='JellyCat':
        for side in (-1,1):
            for i in range(3):
                oval(1,'fff5ae',side*(.42-.057*i),1.362+.044*i,-.345,.025,.023,.018)
            oval(0,'ffdf76',side*.268,.472,-.383,.072,.046,.027,side*32,.42)
        oval(1,cream,0,1.000,-.600,.150,.100,.090,rings=14)
        oval(1,'3a2428',0,1.062,-.680,.052,.036,.040,rings=12)
        oval(1,'1a1216',-.018,1.070,-.704,.013,.010,.009,rings=8)
        oval(1,'1a1216',.018,1.070,-.704,.013,.010,.009,rings=8)
        oval(1,'fff6f4',-.008,1.078,-.706,.008,.006,.005,rings=6)
    if name=='LeafFox':
        for i in range(-2,3):
            oval(0,cream,i*.094,.59+.018*abs(i),-.389,.083,.198-.03*abs(i),.073,i*-14,-.54)

        oval(1,'739c39',.034,1.668,-.223,.119,.235,.061,62,.54)
        oval(1,'a9c745',.087,1.69,-.271,.018,.154,.019,62)
        oval(1,cream,0,1.004,-.640,.236,.154,.148,rings=16,density=160)
        oval(1,'2e1c16',0,1.080,-.790,.072,.050,.054,0,-.08,14)
        oval(1,'1a100e',0,1.074,-.818,.052,.032,.032,0,-.12,12)
        oval(1,'100c0a',-.024,1.086,-.834,.017,.013,.011,rings=8)
        oval(1,'100c0a',.024,1.086,-.834,.017,.013,.011,rings=8)
        oval(1,'fff4ea',-.012,1.098,-.836,.012,.008,.006,rings=6)
        oval(1,'4a2428',0,.946,-.720,.088,.034,.030,0,-.10,14)
        oval(1,'2a1218',0,.940,-.734,.060,.016,.014,rings=10)
        oval(1,'e87888',0,.936,-.740,.040,.010,.008,rings=10)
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
        oval(1,cream,0,1.010,-.590,.210,.140,.120,rings=16)
        oval(1,'2c2428',0,1.070,-.700,.064,.044,.046,0,-.10,14)
        oval(1,'161214',0,1.064,-.728,.046,.028,.026,rings=12)
        oval(1,'0c0a0c',-.022,1.076,-.744,.015,.012,.010,rings=8)
        oval(1,'0c0a0c',.022,1.076,-.744,.015,.012,.010,rings=8)
        oval(1,'f4f8fa',-.012,1.086,-.746,.010,.007,.006,rings=6)
        oval(1,'3a2428',0,.948,-.640,.078,.028,.024,rings=12)
        oval(1,'e87888',0,.942,-.654,.046,.014,.012,rings=10)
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
            oval(0,dark,.500*math.sin(a),.610+.470*math.cos(a),.03,.142,.156,.150,math.degrees(a),.02,16)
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
        oval(1,'ffb0ae' if name=='WingPig' else 'ff9997',0,1.008,-.560,.248,.148,.128,rings=16)
        oval(1,'f08a96' if name=='WingPig' else 'e87880',0,1.012,-.640,.200,.112,.070,rings=14)
        for side in (-1,1):
            oval(1,'6a2428',side*.084,1.020,-.690,.038,.050,.028)
            oval(1,'2a1014',side*.084,1.018,-.716,.020,.026,.014)
            oval(1,'f0b0b0',side*.076,1.032,-.720,.010,.008,.006,rings=6)
        oval(1,'4a2428',0,.922,-.620,.098,.044,.034,rings=12)
        oval(1,'f08aa0',0,.908,-.642,.062,.024,.018,rings=10)
    else:
        if name not in ('JellyCat','Dragonling','MintTurtle','Axolotl','SnowYeti','Seal','LeafFox'):
            oval(1,cream,0,.994,-.572,.198,.136,.128,rings=16)
            oval(1,'4a3028',0,1.086,-.708,.060,.042,.048,0,-.08,14)
            oval(1,'2c1c18',0,1.082,-.712,.044,.028,.028,0,-.12,12)
            oval(1,'140e0c',-.020,1.092,-.724,.014,.011,.010,rings=8)
            oval(1,'140e0c',.020,1.092,-.724,.014,.011,.010,rings=8)
            oval(1,'6a4a3c',-.032,1.110,-.770,.009,.007,.006,rings=6)
            oval(1,'6a4a3c',.032,1.110,-.770,.009,.007,.006,rings=6)
            oval(1,'fff4ea',-.014,1.116,-.768,.012,.008,.006,rings=6)
            z=-.670
        else:
            z=-.548
            if name=='Axolotl':
                oval(1,cream,0,1.000,-.600,.150,.104,.092,rings=14)
                oval(1,'3a2428',0,1.060,-.690,.056,.040,.042,rings=12)
                oval(1,'221418',0,1.054,-.716,.042,.026,.024,rings=12)
                oval(1,'100c10',-.020,1.066,-.736,.015,.012,.010,rings=8)
                oval(1,'100c10',.020,1.066,-.736,.015,.012,.010,rings=8)
                oval(1,'fff4f0',-.010,1.074,-.738,.009,.007,.006,rings=6)
            elif name not in ('Dragonling','Seal','JellyCat'):
                oval(1,'3a2428',0,1.058,z-.056,.058,.040,.042,0,-.16,14)
                oval(1,'221418',0,1.052,z-.080,.044,.028,.026,0,-.16,12)
                oval(1,'100c10',-.022,1.066,z-.098,.016,.012,.010,rings=8)
                oval(1,'100c10',.022,1.066,z-.098,.016,.012,.010,rings=8)
                oval(1,'fff4f0',-.010,1.074,z-.100,.008,.006,.005,rings=6)
        if name not in ('Dragonling','Seal','LeafFox'):
            oval(1,'4a2428',0,.956,z-.028,.078,.028,.024,0,-.10,14)
            oval(1,'2a1218',0,.952,z-.040,.052,.014,.012,rings=10)
            oval(1,'e87888',0,.948,z-.046,.034,.008,.008,rings=10)
    if name in ('JellyCat', 'Seal', 'Axolotl'):
        # Smooth skin. Alpha stays above the wing band and below the fur batch.
        for i, v in enumerate(vertices):
            if v[9] == 255:
                vertices[i] = v[:9] + (236,)
    # The muzzle hangs in front of the chest and lights as a shelf. Bring the
    # upper chest forward so the chin underside meets the body.
    if name == 'Dragonling':
        for i, bone in enumerate(joints):
            if bone != 0:
                continue
            v = vertices[i]
            if v[9] < 240 or v[2] > -.02 or not (.46 < v[1] < .80) or abs(v[0]) > .38:
                continue
            paint = v[6:9]
            if paint[1] < paint[0] or paint[1] < 90:
                continue
            wy = max(0.0, 1.0 - abs(v[1] - .66) / .20)
            wx = max(0.0, 1.0 - abs(v[0]) / .38)
            wz = max(0.0, min(1.0, (-v[2] - .02) / .36))
            t = wy * wx * wz
            t = t * t * (3.0 - 2.0 * t)
            if t <= .02:
                continue
            # A deep chest shelf hid the cream belly from the camera.
            z = v[2] - .22 * t
            y = v[1] + .018 * t
            nz = min(-.35, v[5] - .35 * t)
            length = math.sqrt(v[3] * v[3] + v[4] * v[4] + nz * nz) or 1.0
            vertices[i] = (v[0], y, z, v[3] / length, v[4] / length, nz / length) + v[6:]
    # Soft cream patch on the body itself. The edge fades into the coat instead of an oval rim.
    body_rgb = bytes.fromhex(body)
    cream_rgb = bytes.fromhex(cream)
    for i, v in enumerate(vertices):
        if v[9] < 240 or v[2] > .22 or v[1] < .02 or v[1] > 1.02:
            continue
        # Paws sit low and outboard. A cream wash there reads as a second belly.
        if v[1] < .20 and abs(v[0]) > .24:
            continue
        paint = v[6:9]
        bodyish = abs(paint[0] - body_rgb[0]) < 56 and abs(paint[1] - body_rgb[1]) < 56 and abs(paint[2] - body_rgb[2]) < 56
        if not bodyish or v[5] > .34:
            continue
        # Wide uneven fade. A compact ellipse left a cream panel with a readable rim.
        wobble = .48 * math.sin(v[0] * 2.4 + v[1] * 1.6) + .28 * math.sin(v[1] * 4.8 - v[0] * 2.8)
        if name == 'Dragonling':
            wobble = .78 * math.sin(v[0] * 3.1 + v[1] * 2.2) + .46 * math.sin(v[1] * 5.4 - v[0] * 3.6)
        if name == 'Dragonling':
            dx = v[0] / .30
            dy = (v[1] - .36) / .28
        else:
            dx = v[0] / .30
            dy = (v[1] - .34) / .28
        radial = math.sqrt(dx * dx + dy * dy)
        # Cream stays in the middle. The rim reaches coat colour before the side.
        # Wide fade. A compact ellipse left a cream rim on the coat.
        edge = (1.92 if name == 'Dragonling' else 1.80) + wobble * (.22 if name == 'Dragonling' else .20)
        inner = .22 if name == 'Dragonling' else .20
        if radial < edge:
            t = 1.0 if radial < inner else (edge - radial) / (edge - inner)
            t = t * t * (3.0 - 2.0 * t)
        else:
            t = 0.0
        front = max(0.0, min(1.0, (-v[2] + .08) / .70))
        front = front * front * (3.0 - 2.0 * front)
        grain = .5 + .5 * math.sin(v[0] * 9.0 + v[1] * 6.0) * math.sin(v[1] * 5.0 - v[0] * 4.0)
        # Keep the cream on the belly. A chest wash made a bright band under the chin.
        if name == 'Dragonling':
            neck = 1.0 if v[1] < .48 else max(0.0, (.74 - v[1]) / .26)
        else:
            neck = 1.0 if v[1] < .44 else max(0.0, (.78 - v[1]) / .34)
        neck = neck * neck * (3.0 - 2.0 * neck)
        # Cream belly reads as fur, with the wide fade keeping the rim off the coat.
        # The coat light eats a light wash, so the centre has to reach the cream paint.
        mix = .78 if name == 'Dragonling' else .68
        t *= mix * max(front, .82) * neck * (.96 + .04 * grain)
        t = min(1.0, t)
        if t <= .012:
            continue
        mixed = tuple(int(round(paint[k] * (1.0 - t) + cream_rgb[k] * t)) for k in range(3))
        vertices[i] = v[:6] + mixed + (v[9],)
    # Blush is a wash on the cheek fur. A separate pink disk sat on the face.
    if name == 'Dragonling':
        blush_rgb = (236, 142, 148)
        for i, bone in enumerate(joints):
            if bone != 1:
                continue
            v = vertices[i]
            if v[9] < 240 or v[2] > -.28 or not (.94 < v[1] < 1.12):
                continue
            paint = v[6:9]
            if paint[1] < paint[0] or paint[1] < 80:
                continue
            wash = 0.0
            for side in (-1.0, 1.0):
                dx = (v[0] - side * .36) / .20
                dy = (v[1] - 1.00) / .13
                radial = math.sqrt(dx * dx + dy * dy)
                if radial >= 1.0:
                    continue
                t = 1.0 - radial
                wash = max(wash, t * t * (3.0 - 2.0 * t))
            if wash <= .03:
                continue
            mixed = tuple(int(round(paint[k] * (1.0 - .72 * wash) + blush_rgb[k] * .72 * wash)) for k in range(3))
            vertices[i] = v[:6] + mixed + (v[9],)
    # The chin oval overlaps the chest. Carry the chest colour up onto that rim
    # so the join is a coat, not a cut panel. Eyes, nose and mouth stay painted.
    chest = [
        vertices[i][6:9] for i, bone in enumerate(joints)
        if bone == 0 and vertices[i][9] >= 240 and vertices[i][2] < -.08
        and .32 < vertices[i][1] < .56 and abs(vertices[i][0]) < .28
    ]
    if chest:
        target = tuple(int(round(sum(c[k] for c in chest) / len(chest))) for k in range(3))
        for i, bone in enumerate(joints):
            if bone != 1:
                continue
            v = vertices[i]
            if v[9] < 240 or v[2] > -.22 or not (.62 < v[1] < .92) or abs(v[0]) > .30:
                continue
            paint = v[6:9]
            if max(paint) < 78 or paint[1] + 6 < paint[0]:
                continue
            w = max(0.0, min(1.0, (.94 - v[1]) / .32))
            w = w * w * (3.0 - 2.0 * w)
            if w <= .04:
                continue
            # Soft join only. A strong chest carry printed a pale oval under the chin.
            mixed = tuple(int(round(paint[k] * (1.0 - .28 * w) + target[k] * .28 * w)) for k in range(3))
            vertices[i] = v[:6] + mixed + (v[9],)
    # The chin rim points down and lights as a dark shelf. Tip those normals
    # toward the chest so the oval join reads as one coat.
    for i, bone in enumerate(joints):
        if bone != 1:
            continue
        v = vertices[i]
        # The visible shelf is the chin rim near y .89, not the lower head.
        if v[2] > -.40 or not (.78 < v[1] < 1.00) or abs(v[0]) > .34:
            continue
        paint = v[6:9]
        if paint[1] < paint[0] or paint[1] < 90:
            continue
        t = max(0.0, min(1.0, 1.0 - abs(v[1] - .89) / .12))
        t = t * t * (3.0 - 2.0 * t)
        if t <= .02:
            continue
        nx = v[3] * (1.0 - t)
        ny = v[4] * (1.0 - t) + .18 * t
        nz = v[5] * (1.0 - t) + (-.92) * t
        length = math.sqrt(nx * nx + ny * ny + nz * nz) or 1.0
        vertices[i] = (v[0], v[1], v[2], nx / length, ny / length, nz / length) + v[6:]
    # Dragonling chin rim hangs as a shelf under the mouth. Slope only that
    # green underside into the chest. Mouth, nose and eyes stay put.
    if name == 'Dragonling':
        for i, bone in enumerate(joints):
            if bone != 1:
                continue
            v = vertices[i]
            if v[9] < 240 or v[2] > -.20 or not (.610 < v[1] < .860) or abs(v[0]) > .42:
                continue
            paint = v[6:9]
            # Mouth and tongue stay put. The dark shelf is the downward green rim.
            if paint[1] < paint[0] + 8 or paint[1] < 90 or paint[0] < 110 or v[4] > -.28:
                continue
            t = max(0.0, min(1.0, (.860 - v[1]) / .22))
            t = t * t * (3.0 - 2.0 * t)
            if t <= .02:
                continue
            # Drop the ledge onto the chest and face it forward.
            y = v[1] - .028 * t
            z = v[2] + .18 * t
            ny = .06 * t
            nz = -1.0
            length = math.sqrt(v[3] * v[3] + ny * ny + nz * nz) or 1.0
            chest = (146, 188, 84)
            paint = tuple(int(round(paint[k] * (1.0 - .88 * t) + chest[k] * .88 * t)) for k in range(3))
            vertices[i] = (v[0], y, z, v[3] / length, ny / length, nz / length) + paint + (v[9],)
    # The chest crown faces up under the chin and lights as a separate shelf.
    # Turn that crown toward the camera so the join stays one coat.
    if name == 'Dragonling':
        for i, bone in enumerate(joints):
            if bone != 0:
                continue
            v = vertices[i]
            if v[9] < 240 or v[2] > -.04 or not (.62 < v[1] < .92) or abs(v[0]) > .36:
                continue
            paint = v[6:9]
            if paint[1] < paint[0] or paint[1] < 80:
                continue
            if v[4] < .12:
                continue
            t = max(0.0, min(1.0, (v[4] - .12) / .50))
            t *= max(0.0, 1.0 - abs(v[1] - .78) / .18)
            t *= max(0.0, 1.0 - abs(v[0]) / .36)
            t = t * t * (3.0 - 2.0 * t)
            if t <= .02:
                continue
            ny = v[4] * (1.0 - .72 * t) + .08 * t
            nz = v[5] * (1.0 - t) + (-.96) * t
            length = math.sqrt(v[3] * v[3] + ny * ny + nz * nz) or 1.0
            vertices[i] = (v[0], v[1], v[2], v[3] / length, ny / length, nz / length) + v[6:]
    # Drop the green chin onto the chest so the muzzle no longer sits on a dark shelf.
    if name == 'Dragonling':
        for i, bone in enumerate(joints):
            v = vertices[i]
            if v[9] < 240 or v[2] > -.28 or abs(v[0]) > .40:
                continue
            paint = v[6:9]
            if paint[1] < paint[0] + 6 or paint[1] < 90 or paint[0] < 100:
                continue
            if bone == 1 and .72 < v[1] < .86 and v[2] < -.62:
                t = max(0.0, min(1.0, (.86 - v[1]) / .12))
                t *= max(0.0, min(1.0, (-v[2] - .62) / .40))
                t = t * t * (3.0 - 2.0 * t)
                if t <= .02:
                    continue
                y = v[1] - .055 * t
                z = v[2] - .04 * t
                vertices[i] = (v[0], y, z) + v[3:]
            elif bone == 0 and .68 < v[1] < .84 and v[2] < -.20:
                t = max(0.0, 1.0 - abs(v[1] - .76) / .10)
                t *= max(0.0, 1.0 - abs(v[0]) / .40)
                t = t * t * (3.0 - 2.0 * t)
                if t <= .02:
                    continue
                y = v[1] + .030 * t
                z = v[2] - .06 * t
                vertices[i] = (v[0], y, z) + v[3:]
        # The band under the mouth reads darker than the chest. Match that coat.
        chest = [
            vertices[i][6:9] for i, bone in enumerate(joints)
            if bone == 0 and vertices[i][9] >= 240 and vertices[i][2] < -.20
            and .64 < vertices[i][1] < .74 and abs(vertices[i][0]) < .22
        ]
        if chest:
            target = tuple(int(round(sum(c[k] for c in chest) / len(chest))) for k in range(3))
            for i, bone in enumerate(joints):
                if bone != 1:
                    continue
                v = vertices[i]
                if v[9] < 240 or v[2] > -.70 or not (.74 < v[1] < .85) or abs(v[0]) > .28:
                    continue
                paint = v[6:9]
                if paint[1] < paint[0] + 6 or paint[1] < 90:
                    continue
                t = max(0.0, 1.0 - abs(v[1] - .79) / .06)
                t = t * t * (3.0 - 2.0 * t)
                if t <= .04:
                    continue
                mixed = tuple(int(round(paint[k] * (1.0 - .70 * t) + target[k] * .70 * t)) for k in range(3))
                vertices[i] = v[:6] + mixed + (v[9],)
        # Soften the chin shelf normals so the join does not draw a hard line.
        for i, bone in enumerate(joints):
            if bone != 1:
                continue
            v = vertices[i]
            if v[9] < 240 or v[2] > -.55 or not (.74 < v[1] < .90) or abs(v[0]) > .30:
                continue
            paint = v[6:9]
            if paint[1] < paint[0] + 4 or paint[1] < 88:
                continue
            t = max(0.0, 1.0 - abs(v[1] - .82) / .10)
            t *= max(0.0, 1.0 - abs(v[0]) / .30)
            t = t * t * (3.0 - 2.0 * t)
            if t <= .03:
                continue
            nx = v[3] * (1.0 - .55 * t)
            ny = v[4] * (1.0 - .55 * t) + .10 * t
            nz = v[5] * (1.0 - .55 * t) + (-.95) * t
            length = math.sqrt(nx * nx + ny * ny + nz * nz) or 1.0
            vertices[i] = (v[0], v[1], v[2], nx / length, ny / length, nz / length) + v[6:]
    assert len(vertices)<65535
    path=folder/(name+'.bytes')
    with path.open('wb') as f:
        f.write(struct.pack('<4sII',b'TRN1',len(vertices),3*len(faces)))
        for v in vertices: f.write(struct.pack('<6f4B',*v))
        for face in faces: f.write(struct.pack('<3H',*face))
    return joints
