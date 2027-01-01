"""Bake TrailFoliage.png: procedural bark, moss and stone, plus keyed photo cutouts."""
from collections import deque
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
out = ROOT / 'Taltalk/Assets/Taltalk/Resources/Taltalk'
SRC = Path(__file__).resolve().parent / 'botany_src'
noise_rng = np.random.default_rng(709)
SIZE = 1024
atlas = Image.new('RGBA', (SIZE, SIZE))


def noise(cols, rows, size=496):
    grid = noise_rng.standard_normal((rows, cols)).astype('float32')
    return np.array(Image.fromarray(grid).resize((size, size), Image.Resampling.BICUBIC))


def surface(values):
    return Image.fromarray(values.clip(0, 255).astype('uint8'))


def paste_rgb(image, ux, uy):
    atlas.paste(image.convert('RGBA'), (ux, SIZE - uy - image.size[1]))


def materials():
    y, x = np.mgrid[:496, :496]
    fleck = noise(256, 256)
    pits = noise(95, 95)
    grain = noise(210, 48)
    waviness = noise(11, 4) * 4.2 + noise(38, 18) * 1.4 + fleck * .35
    phase = x * .51 + waviness + noise(28, 6) * 1.1
    split = (1 - np.abs(np.sin(phase * .5))) ** 3.4
    ridge = np.sin(phase) * 16 - split * 68 + noise(54, 11) * 22
    cork = noise(90, 22) * 14 + grain * 9
    value = ridge + cork + fleck * 8
    wood = np.array([92, 68, 46]) + value[:, :, None]
    wood[:, :, 0] += split * 8
    wood[:, :, 2] -= split * 6
    lichen = np.array([118, 124, 78]) + (noise(18, 16) * 11 + pits * 9)[:, :, None]
    moss = np.array([62, 86, 38]) + (
        noise(12, 12) * 16 + pits * 18 + fleck * 22 + np.maximum(fleck, 0) * 12
    )[:, :, None]
    patch = noise(12, 5) * .28 + pits * .12 + fleck * .07 - split * .22
    cover = np.clip((patch + (y / 496) ** 3.4 - .42) * 3.2, 0, 1)[:, :, None]
    lichen_mask = np.clip((noise(22, 8) * .35 + fleck * .08 - .42) * 2.4, 0, 1)[:, :, None]
    bark = wood * (1 - lichen_mask * .35) + lichen * (lichen_mask * .35)
    paste_rgb(surface(bark * (1 - cover) + moss * cover), 8, 520)

    moss_tile = np.array([58, 84, 36]) + (
        noise(10, 10, 220) * 18 + noise(36, 34, 220) * 14 + noise(80, 70, 220) * 10
    )[:, :, None]
    moss_tile[:, :, 1] += np.clip(noise(14, 12, 220), 0, 1) * 10
    paste_rgb(surface(moss_tile), 620, 268)

    grit = 148 + noise(16, 15, 220) * 16 + noise(48, 44, 220) * 11 + noise(90, 80, 220) * 7
    yy = np.mgrid[:220, :220][0]
    strata = np.sin(yy * .21 + noise(7, 18, 220) * 1.6) * 18 + np.sin(yy * .07) * 11
    # Warm sandstone, close to the TrailVista1 desert rocks rather than cool gray chip.
    stone = np.stack([
        grit * 1.22 + strata * .72,
        grit * .80 + strata * .24,
        grit * .50 - strata * .06,
    ], axis=-1)
    paste_rgb(surface(stone), 820, 268)


def flood_background(near):
    h, w = near.shape
    bg = np.zeros((h, w), dtype=bool)
    queue = deque()
    for x in range(w):
        if near[0, x]:
            queue.append((0, x))
        if near[h - 1, x]:
            queue.append((h - 1, x))
    for y in range(h):
        if near[y, 0]:
            queue.append((y, 0))
        if near[y, w - 1]:
            queue.append((y, w - 1))
    while queue:
        y, x = queue.popleft()
        if bg[y, x] or not near[y, x]:
            continue
        bg[y, x] = True
        if y:
            queue.append((y - 1, x))
        if y + 1 < h:
            queue.append((y + 1, x))
        if x:
            queue.append((y, x - 1))
        if x + 1 < w:
            queue.append((y, x + 1))
    return bg


def key_black(path, floor=18, soft=42):
    rgb = np.array(Image.open(path).convert('RGB'))
    peak = rgb.max(axis=2).astype(np.int16)
    bg = flood_background(peak < floor + 8)
    holes = peak < floor
    alpha = np.clip((peak - floor) / max(1, soft - floor), 0, 1)
    alpha[bg | holes] = 0
    # Keep dark leaf interiors that are not background.
    alpha[(~bg) & (~holes) & (peak >= soft)] = 1
    fringe = (~bg) & (peak < soft)
    alpha[fringe] = np.clip((peak[fringe] - floor) / max(1, soft - floor), 0, 1)
    out_rgba = np.dstack([rgb, (alpha * 255).astype(np.uint8)])
    # Knock black spill off the cut edge so mips do not carry a halo.
    spill = (out_rgba[:, :, 3] > 0) & (out_rgba[:, :, 3] < 220)
    if spill.any():
        lift = np.clip(220 / np.maximum(out_rgba[:, :, 3], 1), 1, 1.35)
        for c in range(3):
            ch = out_rgba[:, :, c].astype(np.float32)
            ch[spill] = np.clip(ch[spill] * lift[spill], 0, 255)
            out_rgba[:, :, c] = ch.astype(np.uint8)
    return out_rgba


def fit_cutout(rgba, width, height, align='bottom', pad=5, cover_height=False):
    alpha = rgba[:, :, 3]
    ys, xs = np.where(alpha > 18)
    if len(xs) == 0:
        raise RuntimeError('empty cutout')
    crop = rgba[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    ch, cw = crop.shape[:2]
    inner_w, inner_h = width - pad * 2, height - pad * 2
    if cover_height:
        scale = inner_h / ch
        nw, nh = max(1, int(round(cw * scale))), inner_h
        piece = Image.fromarray(crop, 'RGBA').resize((nw, nh), Image.Resampling.LANCZOS)
        if nw > inner_w:
            x0 = (nw - inner_w) // 2
            piece = piece.crop((x0, 0, x0 + inner_w, nh))
            nw = inner_w
    else:
        scale = min(inner_w / cw, inner_h / ch)
        nw, nh = max(1, int(round(cw * scale))), max(1, int(round(ch * scale)))
        piece = Image.fromarray(crop, 'RGBA').resize((nw, nh), Image.Resampling.LANCZOS)
    tile = Image.new('RGBA', (width, height))
    x = (width - nw) // 2
    y = height - nh - pad if align == 'bottom' else (height - nh) // 2
    tile.paste(piece, (x, max(0, y)), piece)
    return tile


def stamp_photo(name, ux, uy, width, height, align='bottom', cover_height=False):
    cut = key_black(SRC / name)
    tile = fit_cutout(cut, width, height, align=align, cover_height=cover_height)
    atlas.paste(tile, (ux, SIZE - uy - height), tile)


def stamp_opaque(name, ux, uy, width, height):
    photo = Image.open(SRC / name).convert('RGBA').resize((width, height), Image.Resampling.LANCZOS)
    atlas.paste(photo, (ux, SIZE - uy - height))


def dilate_alpha(image):
    arr = np.array(image)
    alpha = arr[:, :, 3]
    mask = alpha > 12
    rgb = arr[:, :, :3].astype(np.int16)
    for _ in range(2):
        grown = np.array(Image.fromarray((mask * 255).astype('uint8')).filter(ImageFilter.MaxFilter(3))) > 0
        edge = grown & ~mask
        if not edge.any():
            break
        blur = np.array(Image.fromarray(arr[:, :, :3]).filter(ImageFilter.BoxBlur(1)))
        rgb[edge] = blur[edge]
        mask = grown
        arr[:, :, :3] = rgb.clip(0, 255).astype('uint8')
    arr[:, :, 3] = np.where(alpha > 12, alpha, 0)
    return Image.fromarray(arr)


materials()
stamp_photo('crown.jpg', 528, 528, 480, 480, align='center')
stamp_photo('grass.jpg', 12, 268, 188, 220)
stamp_photo('straw.jpg', 214, 268, 188, 220)
stamp_photo('bloom.jpg', 12, 16, 188, 220)
stamp_photo('fern.jpg', 214, 16, 188, 220)
stamp_photo('agave.jpg', 416, 16, 188, 220)
stamp_photo('mushroom.jpg', 416, 268, 188, 220)
stamp_photo('broad.jpg', 820, 16, 188, 220)
# Keep the cactus stamp left of Broad's UV inset at x=826.
stamp_opaque('cactus.jpg', 620, 16, 200, 220)
atlas = dilate_alpha(atlas)
atlas.save(out / 'TrailFoliage.png', optimize=True)
print('wrote', out / 'TrailFoliage.png', atlas.size, atlas.mode)
