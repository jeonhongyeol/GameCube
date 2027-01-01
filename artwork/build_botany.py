"""Generate the entire TrailFoliage atlas from shapes and seeded noise (Pillow + NumPy)."""
from math import cos, pi, sin
from pathlib import Path
from random import Random

import numpy as np
from PIL import Image, ImageDraw


out = Path(__file__).resolve().parents[1] / 'Taltalk/Assets/Taltalk/Resources/Taltalk'
rng = Random(583)
noise_rng = np.random.default_rng(709)
rand = rng.uniform
atlas = Image.new('RGBA', (512, 512))


def noise(cols, rows):
    grid = noise_rng.standard_normal((rows, cols)).astype('float32')
    return np.array(Image.fromarray(grid).resize((256, 256), Image.Resampling.BICUBIC))


def surface(values):
    return Image.fromarray(values.clip(0, 255).astype('uint8'))


def materials():
    y, x = np.mgrid[:256, :256]
    fleck = noise(256, 256)
    pits = noise(95, 95)
    waviness = noise(15, 5) * 3 + noise(45, 24) + fleck * .4
    phase = x * .46 + waviness + noise(36, 8)
    split = (1 - np.abs(np.sin(phase * .5))) ** 4
    relief = np.sin(phase) * 13 - split * 52 + noise(68, 14) * 18
    value = relief + noise(130, 38) * 11 + fleck * 11
    wood = np.array([131, 102, 77]) + value[:, :, None]
    moss = np.array([118, 142, 55]) + (
        noise(14, 14) * 13 + pits * 15 + fleck * 21 + np.maximum(fleck, 0) * 10
    )[:, :, None]
    patch = noise(14, 6) * .25 + pits * .1 + fleck * .06 - split * .3
    cover = np.clip((patch + (y / 256) ** 4 - .37) * 3.6, 0, 1)[:, :, None]
    atlas.paste(surface(wood * (1 - cover) + moss * cover), (0, 0))
    atlas.paste(surface(moss[:128, :128]), (256, 256))
    granite = 211 + noise(19, 18) * 14 + pits * 10 + fleck * 9
    atlas.paste(surface(granite[:128, :128]).convert('RGB'), (384, 256))


def tint(rgb, scale):
    return tuple(min(255, int(c * scale)) for c in rgb)


def leaf(p, angle, length, width, color):
    axis = np.array([cos(angle), sin(angle)])
    side = np.array([-axis[1], axis[0]]) * width
    tip = p + length * axis + rand(-.35, .35) * side
    mid = p + length * .53 * axis
    for sign in [-1, 1]:
        draw.polygon([tuple(k) for k in (
            p, mid - length * .24 * axis + sign * side * .8, mid + sign * side, tip
        )], tint(color, 1 + sign * .1))
    draw.line([tuple(p), tuple(mid)], tint(color, 1.23))


def canopy():
    base = np.array([383, 246])
    for i in range(13):
        t = i * pi / 12
        tip = np.array([383 - cos(t) * rand(84, 103), 154 - sin(t) * rand(89, 127)])
        fork = np.array([383 + (tip[0] - 383) * .15, 185 + rand(-23, 19)])
        draw.line([tuple(base), tuple(fork), tuple(tip)], (86, 66, 35), 3)
        for step in range(3, 11):
            p = fork + (tip - fork) * ((step - 3) / 7)
            angle = t - pi + (-1) ** step * rand(.55, 1.26)
            q = p + rand(9, 23) * np.array([cos(angle), sin(angle)])
            q = np.clip(q, [281, 26], [486, 224])
            draw.line([tuple(p), tuple(q)], (106, 90, 42), 2)
            for j in range(5):
                a = angle + (j - 2) * .75 + rand(-.2, .2)
                tone = rand(.62, 1.27) * (1.12 - q[1] / 735)
                leaf(q, a, rand(11, 19), rand(3, 6), tint((136, 172, 57), tone))


def meadow():
    # Neutral blades take their seasonal colour from the mesh.
    for i in range(98):
        x = rand(51, 205)
        h = rand(23, 100) * (1 - abs(128 - x) * .003)
        slope = (x - 128) * .36 + rand(-17, 17)
        brightness = rand(.59, 1)
        for j in range(6):
            v = j / 6
            w = (j + 1) / 6
            draw.line((x + slope * v * v, 380 - h * v, x + slope * w * w, 380 - h * w),
                      tint((255, 255, 236), brightness * (.47 + .63 * w)), 4 - j // 2)
    for x, y, radius in [(54, 424, 21), (130, 414, 24), (201, 442, 18)]:
        draw.line((x + 9, 508, x, y), (111, 150, 49), 4)
        for i in range(3):
            leaf(np.array([x + 6, 498 - 11 * i]), -1.5 + (-1) ** i * 1.13,
                 31, 6, (95, 134, 40))
        for i in range(15):
            a = i * 2 * pi / 15
            leaf(np.array([x, y]), a, radius * rand(.85, 1.1), radius * .17,
                 tint((255, 252, 231), rand(.91, 1.17)))
        draw.ellipse((x-8, y-7, x+8, y+7), (232, 142, 16))
        draw.ellipse((x-6, y-7, x+7, y+3), (255, 206, 42))
        for _ in range(16):
            draw.point((x + rand(-6, 6), y + rand(-5, 4)), (255, 244, 113))
    for i in range(23):
        a = pi * (.07 + .86 * i / 22)
        p = np.array([383 + rand(-9, 9), 504])
        leaf(p, -a, rand(53, 108), rand(4, 11), tint((189, 225, 170), rand(.6, 1.14)))


materials()
draw = ImageDraw.Draw(atlas)
canopy()
meadow()
atlas.save(out / 'TrailFoliage.png', optimize=True)
