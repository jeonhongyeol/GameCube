"""Bake seamless trail materials: python3 artwork/build_trail_ground.py

Requires numpy, scipy, opencv-python-headless and Pillow. No source imagery.
One texel of height is one texel in the plane. Detail = normal XZ, roughness,
occlusion; all channels are linear. The top of each PNG is Unity's +V (+Z).
"""
import math
from pathlib import Path
import uuid

import cv2
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter


OUTPUT = Path(__file__).resolve().parents[1] / "Taltalk/Assets/Taltalk/Resources/Taltalk"
N = 1024
RNG = np.random.default_rng(243107)
Y, X = np.indices((N, N), dtype=np.float32)
TAU = 2 * math.pi


def noise(cells):
    lattice = RNG.standard_normal((cells, cells), dtype=np.float32)
    field = cv2.remap(lattice, X * (cells / N), Y * (cells / N),
                      cv2.INTER_CUBIC, borderMode=cv2.BORDER_WRAP)
    return (field - field.mean()) / field.std()


def blur(a, radius):
    return gaussian_filter(a, radius, mode="wrap")


def unit(a):
    return np.clip(a, 0, 1)


def write(name, data, linear):
    path = OUTPUT / f"Trail{name}.png"
    pixels = np.round(unit(data) * 255).astype(np.uint8)
    # A cut along the repeat seam should behave like an ordinary interior cut.
    for axis in (0, 1):
        diff = np.abs(np.diff(pixels.astype(np.int16), axis=axis))
        seam = np.abs(pixels.take(0, axis).astype(np.int16) - pixels.take(-1, axis))
        assert seam.mean() < 1.6 * diff.mean(), (name, axis, seam.mean(), diff.mean())
    Image.fromarray(pixels).save(path)
    guid = uuid.uuid5(uuid.NAMESPACE_URL, "Taltalk/ground/" + path.name).hex
    path.with_suffix(".png.meta").write_text(f"""fileFormatVersion: 2
guid: {guid}
TextureImporter:
  serializedVersion: 12
  mipmaps:
    enableMipMap: 1
    sRGBTexture: {int(not linear)}
  isReadable: 0
  nPOTScale: 0
  maxTextureSize: {pixels.shape[0]}
  textureType: 0
  alphaSource: {int(linear)}
  alphaIsTransparency: 0
  textureSettings:
    serializedVersion: 2
    filterMode: 2
    aniso: 4
    wrapU: 0
    wrapV: 0
  platformSettings:
  - serializedVersion: 3
    buildTarget: DefaultTexturePlatform
    maxTextureSize: {pixels.shape[0]}
    textureFormat: -1
    textureCompression: 1
    compressionQuality: 70
    overridden: 0
""", encoding="utf-8")
    print(path.name, pixels.shape, "mean:", pixels.mean(axis=(0, 1)).round(1))


class Tile:
    def __init__(self, color, height, roughness):
        self.rgb = np.asarray(color, dtype=np.float32)
        self.height = height
        self.roughness = roughness

    def stamp(self, x, y, mask, color, relief, roughness):
        # Write through both edges of the torus, including corner crossings.
        h, w = mask.shape
        ij = np.ix_((np.arange(h) + y - h // 2) % N, (np.arange(w) + x - w // 2) % N)
        self.rgb[ij] += mask[..., None] * (color - self.rgb[ij])
        self.height[ij] += mask * relief
        self.roughness[ij] += mask * (roughness - self.roughness[ij])

    def bake(self, name):
        height = blur(self.height, .63)
        nx = (np.roll(height, 1, axis=1) - np.roll(height, -1, axis=1)) * .5
        nz = (np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)) * .5
        normal = .5 / np.sqrt(1 + nx * nx + nz * nz)
        # Multiscale cavity term, not directional shading. The light can turn.
        ao = np.exp(-.38 * np.maximum(0, blur(height, 2) - height)
                    - .18 * np.maximum(0, blur(height, 8) - height))
        detail = np.stack((.5 + nx * normal, .5 + nz * normal,
                           np.clip(self.roughness, .38, .99), ao), axis=-1)
        write(name, self.rgb / 255, False)
        write(name + "Detail", detail, True)


def axes(size, angle):
    r = math.ceil(size)
    y, x = np.mgrid[-r:r+1, -r:r+1].astype(np.float32)
    c, s = math.cos(angle), math.sin(angle)
    return c * x + s * y, c * y - s * x


def stones(tile, count, max_radius, palette):
    clusters = noise(12) + noise(41) * .6
    for _ in range(count):
        x, y = RNG.integers(N, size=2)
        radius = 1.25 + max_radius * RNG.random() ** 5
        if clusters[y, x] < -.2 and RNG.random() < .75:
            continue
        u, v = axes(radius * 1.3 + 1, TAU * RNG.random())
        v /= RNG.uniform(.48, .98)
        a = np.arctan2(v, u)
        boundary = radius * (1 + .115 * np.cos(3*a) + .085 * np.sin(5*a) + .05 * np.cos(8*a))
        depth = boundary - np.hypot(u, v)
        cap = np.sqrt(unit(depth / radius))
        grain = RNG.standard_normal(a.shape, dtype=np.float32)
        color = palette[RNG.integers(len(palette))] * (
            .81 + .27 * cap + .072 * grain + RNG.uniform(-.12, .12))[..., None]
        relief = cap * radius * RNG.uniform(.28, .78) + .16 * grain
        tile.stamp(x, y, unit(depth + .5), color, relief, RNG.uniform(.52, .84))


def litter(tile, count):
    leaves = np.array([[180, 109, 45], [130, 78, 34], [208, 157, 73],
                       [144, 112, 54], [155, 147, 64], [111, 94, 46]])
    for _ in range(count):
        x, y = RNG.integers(N, size=2)
        r = RNG.uniform(6, 24)
        u, v = axes(r * 1.42 + 2, TAU * RNG.random())
        t = u / r
        v += r * RNG.uniform(-.18, .18) * (1 - t*t)
        if RNG.random() < .36:
            # Splintered sticks with a tapered fork.
            split = np.abs(v + u * .5) + np.maximum(0, -u) + np.maximum(0, u - .61*r)
            width = RNG.uniform(.7, 1.6) * (1 - .34*t)
            depth = np.maximum(np.minimum(width - np.abs(v), r - np.abs(u)), .7 - split)
            rgb = np.array([89, 58, 34]) * RNG.uniform(.65, 1.42)
            tile.stamp(x, y, unit(depth + .5), rgb, 1 + depth, .83)
            continue
        span = r * RNG.uniform(.3, .57) * unit(1 - t*t)**.82
        span *= 1 + .12 * np.sin(t * 17) + .08 * np.cos(t * 27)
        depth = np.minimum(span - np.abs(v), r - np.abs(u))
        stem = np.minimum(.55 - np.abs(v), np.minimum(u + r*1.35, -u))
        vein = np.abs(np.sin((u - .76 * np.abs(v)) * 1.01))
        relief = .89 + .15 * np.abs(v) + .5 * unit(1-np.abs(v)) + .17 * vein
        light = .93 + .11 * np.sign(v) + .16 * unit(1-np.abs(v)) + .1 * vein
        color = leaves[RNG.integers(len(leaves))] * light[..., None]
        tile.stamp(x, y, unit(np.maximum(depth, stem) + .5), color, relief, .68)


def soil():
    silt, clods, grit, grain = (noise(f) for f in (7, 46, 186, N))
    value = 1 + .077*silt + .064*clods + .086*grit + .113*grain + .045*noise(364)
    rgb = value[..., None] * [158, 121, 86] + noise(17)[..., None] * [6, 1, -4]
    tile = Tile(rgb, 1.6*silt + .69*clods + .39*grit + .38*grain,
                .86 + .042*clods + .06*grain)
    stones(tile, 4600, 10, np.array([[121, 95, 72], [102, 86, 77], [189, 167, 138],
                                    [203, 172, 134], [141, 130, 111], [135, 112, 88]]))
    litter(tile, 172)
    tile.bake("Soil")


def moss():
    turf, hummock, tips, grain = (noise(f) for f in (9, 44, 230, N))
    value = .96 + .13*turf + .12*hummock + .14*tips + .14*grain
    rgb = value[..., None]*[94, 111, 45] + noise(16)[..., None]*[14, 5, 0]
    tile = Tile(rgb, 3*turf + 1.8*hummock + .71*tips + .47*grain, .87 + .065*tips)
    stones(tile, 540, 13, np.array([[124, 107, 82], [109, 104, 82], [147, 137, 109]]))
    for _ in range(2050):
        x, y = RNG.integers(N, size=2)
        angle = TAU * RNG.random()
        color = (np.array([117, 137, 51]) + np.array([25, 11, 2])*RNG.normal())
        for _ in range(7):
            length = RNG.uniform(5, 22)
            u, v = axes(length + 2, angle + RNG.normal())
            t = u / length
            v += RNG.uniform(-.26, .26)*t*u
            width = RNG.uniform(.65, 1.95)*(1 - t*t)
            mask = unit(.5 + np.minimum(width - np.abs(v), np.minimum(u, length - u)))
            blade = color * (RNG.uniform(.42, .99) + .56*t + .12*np.sign(v))[..., None]
            tile.stamp(x, y, mask, blade, .69 + t + .38*mask, .69)
    litter(tile, 93)
    tile.bake("Moss")


def sand():
    drift, dune, grain = (noise(f) for f in (5, 18, N))
    phase = (Y * 24 + X * 6) * TAU/N + 2.1*drift + .61*dune
    ridges = (.76*np.sin(phase) + .24*np.sin(2*phase+.53)) * unit(.6+.27*noise(6))
    value = 1 + .035*drift + .024*dune + .034*ridges + .078*grain + .028*noise(292)
    tile = Tile(value[..., None] * [219, 169, 106], 3.1*ridges + 1.4*drift + .31*grain,
                .85 + .037*dune + .075*grain)
    stones(tile, 1200, 8, np.array([[184, 123, 65], [150, 99, 60], [242, 210, 163]]))
    tile.bake("Sand")


def variation():
    # Independent broad domain warp, mottled canopy shadows and eroded margins.
    a = .5 + .15*noise(5) + .046*noise(13)
    b = .5 + .15*noise(6) + .046*noise(15)
    canopy = .53 + .13*noise(5) + .09*noise(15) + .065*noise(46) + .047*noise(127)
    edge = .5 + .095*noise(11) + .08*noise(47) + .06*noise(124) + .05*noise(314)
    data = np.stack((a, b, canopy, edge), axis=-1)
    write("Variation", cv2.resize(data, (512, 512), interpolation=cv2.INTER_AREA), True)


if __name__ == "__main__":
    soil()
    moss()
    sand()
    variation()
