"""Bake TrailCactus.png from a photographed TrailVista1 saguaro face.

The crop keeps several photographed ribs, groove shade and short areole
stitches. The face is scaled in the vista ratio and repeated around the
stem so the wrap stays a photograph, not a procedural blotch.
"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
VISTA = ROOT / "Taltalk/Assets/Taltalk/Resources/Taltalk/TrailVista1.jpg"
OUT = ROOT / "Taltalk/Assets/Taltalk/Resources/Taltalk/TrailCactus.png"
WIDTH, HEIGHT = 512, 1024

# Left TrailVista1 trunk. Three photographed ribs, short of the arm and sand.
SRC = (102, 400, 126, 560)


def luma_of(rgb):
    return rgb @ np.array([0.299, 0.587, 0.114], np.float32)


def flesh_mask(face):
    r, g, b = face[:, :, 0], face[:, :, 1], face[:, :, 2]
    return (g + 10 >= r) & (g > b + 8) & (b < 70) & (g > 24) & (g < 130) & (r < 130)


def fill_flesh(face):
    """Replace sand and rock with the nearest photographed flesh in that row."""
    out = face.copy()
    mask = flesh_mask(face)
    height, width = mask.shape
    for y in range(height):
        xs = np.where(mask[y])[0]
        if len(xs) == 0:
            continue
        for x in range(width):
            if mask[y, x]:
                continue
            nearest = xs[np.argmin(np.abs(xs - x))]
            out[y, x] = face[y, nearest]
    row_ok = mask.any(axis=1)
    good = np.where(row_ok)[0]
    if len(good):
        for y in range(height):
            if row_ok[y]:
                continue
            nearest = good[np.argmin(np.abs(good - y))]
            out[y] = out[nearest]
    return out


def resize_rgb(face, width, height):
    image = Image.fromarray(np.clip(face, 0, 255).astype(np.uint8), "RGB")
    scaled = image.resize((max(2, width), max(2, height)), Image.Resampling.LANCZOS)
    sharp = scaled.filter(ImageFilter.UnsharpMask(radius=0.9, percent=80, threshold=2))
    return np.array(sharp).astype(np.float32)


def stack_vertical(face, height):
    tall_h = face.shape[0]
    if tall_h >= height:
        y0 = max(0, (tall_h - height) // 2)
        return face[y0:y0 + height]
    out = np.zeros((height, face.shape[1], 3), np.float32)
    weight = np.zeros((height, 1, 1), np.float32)
    overlap = min(22, max(8, tall_h // 8))
    step = max(1, tall_h - overlap)
    y = 0
    tile = 0
    while y < height:
        y1 = min(height, y + tall_h)
        take = y1 - y
        fade = np.ones((take, 1, 1), np.float32)
        if y > 0:
            n = min(overlap, take)
            fade[:n, 0, 0] = np.linspace(0.0, 1.0, n, dtype=np.float32)
        # Roll the photographed strip so a short crop does not freeze one band.
        rolled = np.roll(face, shift=(tile * 17) % max(1, tall_h), axis=0)
        piece = rolled[:take]
        out[y:y1] += piece * fade
        weight[y:y1] += fade
        y += step
        tile += 1
    return out / np.maximum(weight, 1e-3)


def wrap_face(face, width, repeats):
    tile_w = width // repeats
    scale = tile_w / face.shape[1]
    tall = max(8, int(round(face.shape[0] * scale)))
    scaled = resize_rgb(face, tile_w, tall)
    tiles = []
    for i in range(repeats):
        # Each quarter keeps the same photographed ribs, shifted so stitches do not lock.
        tiles.append(np.roll(scaled, shift=i * 11, axis=0))
    row = np.concatenate(tiles, axis=1)[:, :width]
    seam = 4
    for k in range(repeats):
        x = (k * tile_w) % width
        for s in range(seam):
            t = (s + 1) / (seam + 1)
            left = row[:, (x - 1 - s) % width]
            right = row[:, (x + s) % width]
            mix = (left + right) * 0.5
            row[:, (x - 1 - s) % width] = left * t + mix * (1.0 - t)
            row[:, (x + s) % width] = right * t + mix * (1.0 - t)
    return row


def main():
    vista = np.array(Image.open(VISTA).convert("RGB"))
    raw = vista[SRC[1]:SRC[3], SRC[0]:SRC[2]].astype(np.float32)
    face = fill_flesh(raw)
    print("face", face.shape, "src median", round(float(np.median(luma_of(face))), 2), "mean", face.mean((0, 1)).round(1))

    band = wrap_face(face, WIDTH, 4)
    rgb = stack_vertical(band, HEIGHT)

    # Keep photographed colour. Lift only enough for the composite median near 67.
    target = 68.5
    rgb *= target / max(float(np.median(luma_of(rgb))), 1.0)
    mid = float(np.median(luma_of(rgb)))
    rgb = mid + (rgb - mid) * 1.08
    rgb *= target / max(float(np.median(luma_of(rgb))), 1.0)
    rgb[:, :, 0] = np.minimum(rgb[:, :, 0], rgb[:, :, 1] * 1.05 + 3.0)
    rgb = np.clip(rgb, 0, 255)
    rgba = np.dstack([rgb, np.full((HEIGHT, WIDTH), 255.0)])
    Image.fromarray(rgba.astype(np.uint8), "RGBA").save(OUT, optimize=True)
    luma = luma_of(rgb)
    print(
        "wrote", OUT,
        "median", round(float(np.median(luma)), 2),
        "mean", rgb.mean((0, 1)).round(1),
        "std", round(float(luma.std()), 2),
    )


if __name__ == "__main__":
    main()
