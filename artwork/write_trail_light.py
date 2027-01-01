"""Write TrailLight.bytes without Blender: wooden post, glass panes, bronze cap.

TRN1 matches artwork/mesh_export.py: Unity-local positions, split normals, sRGB, UInt16 indices.
Winding is clockwise when viewed from outside, same as the existing roadside meshes.
"""
from math import cos, pi, sin
from pathlib import Path
import struct

out = Path(__file__).resolve().parents[1] / 'Taltalk/Assets/Taltalk/Resources/Taltalk/Models/TrailLight.bytes'

WOOD = (152, 77, 45)
BRASS = (255, 196, 87)
GLASS = (255, 246, 172)
DARK = (92, 58, 36)

verts = []
indices = []


def add_tri(a, b, c, color):
    ax, ay, az = a
    bx, by, bz = b
    cx, cy, cz = c
    ux, uy, uz = bx - ax, by - ay, bz - az
    vx, vy, vz = cx - ax, cy - ay, cz - az
    nx, ny, nz = uy * vz - uz * vy, uz * vx - ux * vz, ux * vy - uy * vx
    length = (nx * nx + ny * ny + nz * nz) ** .5 or 1
    nx, ny, nz = nx / length, ny / length, nz / length
    # Existing TrailLight stores a normal opposite the right-hand cross of the winding.
    nx, ny, nz = -nx, -ny, -nz
    base = len(verts)
    for p in (a, b, c):
        verts.append((round(p[0], 6), round(p[1], 6), round(p[2], 6),
                      round(nx, 6), round(ny, 6), round(nz, 6), *color, 255))
    indices.extend((base, base + 1, base + 2))


def add_quad(p0, p1, p2, p3, color):
    add_tri(p0, p1, p2, color)
    add_tri(p0, p2, p3, color)


def cylinder(y0, y1, r0, r1, sides, color, wobble=0.0):
    for i in range(sides):
        a0 = 2 * pi * i / sides
        a1 = 2 * pi * (i + 1) / sides
        w0 = 1 + wobble * sin(a0 * 3 + y0)
        w1 = 1 + wobble * sin(a1 * 3 + y0)
        p00 = (cos(a0) * r0 * w0, y0, sin(a0) * r0 * w0)
        p10 = (cos(a1) * r0 * w1, y0, sin(a1) * r0 * w1)
        p01 = (cos(a0) * r1 * w0, y1, sin(a0) * r1 * w0)
        p11 = (cos(a1) * r1 * w1, y1, sin(a1) * r1 * w1)
        add_quad(p00, p10, p11, p01, color)


def box(cx, cy, cz, sx, sy, sz, color):
    x0, x1 = cx - sx, cx + sx
    y0, y1 = cy - sy, cy + sy
    z0, z1 = cz - sz, cz + sz
    add_quad((x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1), color)
    add_quad((x1, y0, z0), (x0, y0, z0), (x0, y1, z0), (x1, y1, z0), color)
    add_quad((x1, y0, z1), (x1, y0, z0), (x1, y1, z0), (x1, y1, z1), color)
    add_quad((x0, y0, z0), (x0, y0, z1), (x0, y1, z1), (x0, y1, z0), color)
    add_quad((x0, y1, z1), (x1, y1, z1), (x1, y1, z0), (x0, y1, z0), color)
    add_quad((x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1), color)


def pane(axis, sign, y0, y1, half, inset, color):
    # Thin glass plate on one face of the lantern house.
    t = .008
    if axis == 'z':
        z = sign * inset
        z0, z1 = z - t, z + t
        add_quad((-half, y0, z1 if sign > 0 else z0), (half, y0, z1 if sign > 0 else z0),
                 (half, y1, z1 if sign > 0 else z0), (-half, y1, z1 if sign > 0 else z0), color)
        add_quad((half, y0, z0 if sign > 0 else z1), (-half, y0, z0 if sign > 0 else z1),
                 (-half, y1, z0 if sign > 0 else z1), (half, y1, z0 if sign > 0 else z1), color)
    else:
        x = sign * inset
        x0, x1 = x - t, x + t
        add_quad((x1 if sign > 0 else x0, y0, half), (x1 if sign > 0 else x0, y0, -half),
                 (x1 if sign > 0 else x0, y1, -half), (x1 if sign > 0 else x0, y1, half), color)
        add_quad((x0 if sign > 0 else x1, y0, -half), (x0 if sign > 0 else x1, y0, half),
                 (x0 if sign > 0 else x1, y1, half), (x0 if sign > 0 else x1, y1, -half), color)


def pyramid(y0, y1, half, color):
    apex = (0, y1, 0)
    corners = ((-half, y0, -half), (half, y0, -half), (half, y0, half), (-half, y0, half))
    for i in range(4):
        add_tri(corners[i], corners[(i + 1) % 4], apex, color)
    add_quad(corners[0], corners[3], corners[2], corners[1], DARK)


# Weathered wooden post, slightly irregular, sitting on the path.
cylinder(-.02, 1.28, .07, .052, 14, WOOD, wobble=.09)
cylinder(.05, .13, .088, .088, 14, BRASS)
cylinder(1.20, 1.30, .08, .08, 14, BRASS)

# Lantern house: bronze frame, four glass windows, metal cap.
box(0, 1.345, 0, .205, .03, .205, BRASS)
box(0, 1.785, 0, .205, .028, .205, BRASS)
for x in (-.178, .178):
    for z in (-.178, .178):
        box(x, 1.565, z, .024, .205, .024, BRASS)
pane('z', 1, 1.40, 1.75, .148, .162, GLASS)
pane('z', -1, 1.40, 1.75, .148, .162, GLASS)
pane('x', 1, 1.40, 1.75, .148, .162, GLASS)
pane('x', -1, 1.40, 1.75, .148, .162, GLASS)
pyramid(1.81, 2.00, .225, BRASS)
cylinder(1.99, 2.10, .03, .016, 8, BRASS)

assert 100 <= len(verts) < 65536
assert len(indices) % 3 == 0
with out.open('wb') as handle:
    handle.write(struct.pack('<4sII', b'TRN1', len(verts), len(indices)))
    for vertex in verts:
        handle.write(struct.pack('<6f4B', *vertex))
    handle.write(struct.pack(f'<{len(indices)}H', *indices))
print('wrote', out, 'verts', len(verts), 'tris', len(indices) // 3)
