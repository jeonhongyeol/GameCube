"""Bake TrailCactus.png from distinct TrailVista1 saguaro columns.

Each panel is the photographed flesh of one trunk. The crop is trimmed to that
trunk's own stem so rock, agave and a neighbour stay out. Columns are scaled
uniformly, so rib spacing stays the vista spacing. The camera face is one trunk.
Joins sit off that face. Arms sample a different column.
"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
VISTA = ROOT / "Taltalk/Assets/Taltalk/Resources/Taltalk/TrailVista1.jpg"
OUT = ROOT / "Taltalk/Assets/Taltalk/Resources/Taltalk/TrailCactus.png"
HEIGHT = 512

# Camera trunk, two photographed arms, and a second trunk for the back.
# Arm windows keep the bloom and the rising ribs, and stop before the elbow curve.
WINDOWS = (
    # Far-right trunk. The window starts on the salmon bloom, not the rock above it.
    (1441, 334, 1506, 576),
    # Mid saguaro left arm. Full photographed face, flower and upright ribs, before the elbow.
    (268, 346, 324, 428),
    # Left saguaro arm. The widest ribbed face in the vista, stopping before the grass.
    (158, 336, 214, 446),
    # Left trunk. The right edge stops before the side arm that used to stain the flank.
    (76, 331, 128, 556),
)

# Upright photographed arm faces inside TrailVista1. The wider windows kept the elbow
# curve and the rock beside the crown, and the arm mesh then read as a smooth tube.
ARM_FACES = {
    (268, 346, 324, 428): (282, 358, 318, 404),
    (158, 336, 214, 446): (158, 362, 196, 424),
}


def luma_of(rgb):
    return rgb @ np.array([0.299, 0.587, 0.114], np.float32)


def lift_arm_grain(face):
    """Put the photographed arm ribs back. A narrow face went soft on the curved arm."""
    src = np.clip(face, 0, 255).astype(np.float32)
    # Horizontal blur only. A round blur mixed neighbouring ribs into one tube.
    kernel = np.array([0.18, 0.64, 0.18], np.float32)
    blur = src.copy()
    blur[:, 1:-1] = src[:, :-2] * kernel[0] + src[:, 1:-1] * kernel[1] + src[:, 2:] * kernel[2]
    # Keep neighbouring ribs apart. A hard lift turned the photographed arm into a lime tube.
    sharp = src + (src - blur) * 1.08
    luma = luma_of(sharp)
    mid = float(np.median(luma))
    sharp = mid + (sharp - mid) * 1.06
    return np.clip(sharp, 0, 255)


def stem_pixel(face):
    """Trunk extent, including the shaded grooves and the sunlit dome.

    A red cap at 176 dropped the photographed crown and left a modeled lid.
    Rock stays out because its red sits well above green.
    """
    r, g, b = face[:, :, 0], face[:, :, 1], face[:, :, 2]
    luma = luma_of(face)
    # Warm arm flesh sits a little redder than the trunk. A tight red cap dropped those ribs.
    return (g + 28 >= r) & (r > b + 6) & (g > b + 10) & (b < 140) & (g > 32) & (luma > 28) & (luma < 200)


def flesh_pixel(face):
    """Olive flesh. Agave leaves are greener-blue and sit under the trunks."""
    r, g, b = face[:, :, 0], face[:, :, 1], face[:, :, 2]
    luma = luma_of(face)
    return stem_pixel(face) & (g > b + 14) & (b < 96) & (luma < 168)


def longest_run(mask_row):
    xs = np.where(mask_row)[0]
    if len(xs) < 8:
        return None
    best = (0, 0)
    i = 0
    while i < len(xs):
        j = i
        while j + 1 < len(xs) and xs[j + 1] == xs[j] + 1:
            j += 1
        if j - i > best[1] - best[0]:
            best = (i, j)
        i = j + 1
    a, b = int(xs[best[0]]), int(xs[best[1]])
    if b - a < 10:
        return None
    return a, b


def trim_face(column):
    """Keep the inner photographed face. A loose window still held rock and a neighbour."""
    mask = stem_pixel(column)
    runs = [longest_run(mask[y]) for y in range(column.shape[0])]
    good = [run for run in runs if run is not None]
    if len(good) < 24:
        return column
    # Width comes from the mid stem. Keep the photographed ribs; a narrow slice smeared them.
    mid = good[len(good) // 5: max(len(good) // 5 + 1, (4 * len(good)) // 5)]
    widths = np.array([b - a + 1 for a, b in mid], np.float32)
    centers = np.array([(a + b) * 0.5 for a, b in mid], np.float32)
    # Keep the photographed face. A mid-rib percentile dropped the shaded flank
    # and left too few ribs, so the wrap read as a narrow striped slice.
    width = int(round(float(np.percentile(widths, 86))))
    width = max(22, min(width, column.shape[1]))
    cx = float(np.median(centers))
    # Keep the photographed face. A one-pixel inset only drops the sky rim.
    inset = 1
    x0 = int(round(cx - width * 0.5)) + inset
    x1 = int(round(cx + width * 0.5)) - inset
    if x0 < 0:
        x1 -= x0
        x0 = 0
    if x1 > column.shape[1]:
        x0 -= x1 - column.shape[1]
        x1 = column.shape[1]
    x0 = max(0, x0)
    face = column[:, x0:x1]
    # Crown flowers are not olive flesh. Keep them so the cap is the photographed dome.
    stem = stem_pixel(face)
    r, g, b = face[:, :, 0], face[:, :, 1], face[:, :, 2]
    flower = (r > 128) & (r > g + 22) & (b > 60) & (r > b)
    # Flower rows fail the olive test. Dropping them left a flat stem top and a modeled lid.
    row_ok = (stem.mean(axis=1) > 0.22) | (flower.mean(axis=1) > 0.06)
    ys = np.where(row_ok)[0]
    if len(ys) < 24:
        return face
    y0, y1 = int(ys[0]), int(ys[-1])
    # Agave leaves sit in front of the base. Drop them so the stem does not end in a leaf.
    agave = (b > 52) & (g > r + 2) & (b + 8 >= g)
    flesh = flesh_pixel(face)
    while y1 > y0 + 24 and (
        float(agave[y1].mean()) > 0.03
        or float(stem[y1].mean()) < 0.46
        or float(flesh[y1].mean()) < 0.50
        # Agave is blue-green. A stem foot stays olive.
        or float(((b[y1] + 6 >= g[y1]) & (g[y1] > 40)).mean()) > 0.18
    ):
        y1 -= 1
    # Crown rows must stay the photographed dome. Sky above the bloom is not flesh.
    sky = (b[y0] > g[y0] + 4) | ((r[y0] > 140) & (g[y0] > 110) & (b[y0] > 80) & (np.abs(r[y0] - g[y0]) < 28))
    while y0 + 24 < y1 and float(stem[y0].mean()) < 0.28 and float(flower[y0].mean()) < 0.04 and float(sky.mean()) > 0.12:
        y0 += 1
        sky = (b[y0] > g[y0] + 4) | ((r[y0] > 140) & (g[y0] > 110) & (b[y0] > 80) & (np.abs(r[y0] - g[y0]) < 28))
    return face[y0:y1 + 1]


def fill_holes(column):
    """Fill only gaps inside the stem. Copying flesh across the background smeared a neighbour."""
    out = column.copy()
    mask = stem_pixel(column)
    if float(mask.mean()) > 0.96:
        return out
    height, width = mask.shape
    for y in range(height):
        xs = np.where(mask[y])[0]
        if len(xs) < 4:
            continue
        left, right = int(xs[0]), int(xs[-1])
        for x in range(left, right + 1):
            if mask[y, x]:
                continue
            nearest = xs[np.argmin(np.abs(xs - x))]
            out[y, x] = column[y, nearest]
    return out


def bloom_pixel(face):
    """Salmon crown bloom. Sunlit olive ribs are warm, but green stays close to red."""
    r, g, b = face[:, :, 0], face[:, :, 1], face[:, :, 2]
    luma = luma_of(face)
    return (r > 145) & (r > g + 48) & (r > b + 64) & (g > 55) & (g < 150) & (b > 40) & (luma > 70) & (luma < 210)


def merge_runs(runs, gap=3):
    """Join spine gaps. A split groove made the face width collapse onto one rib."""
    if not runs:
        return []
    merged = [runs[0]]
    for start, end in runs[1:]:
        prev_start, prev_end = merged[-1]
        if start - prev_end <= gap:
            merged[-1] = (prev_start, end)
        else:
            merged.append((start, end))
    return merged


def row_runs(mask_row):
    xs = np.where(mask_row)[0]
    runs = []
    if len(xs) == 0:
        return runs
    start = int(xs[0])
    prev = int(xs[0])
    for x in xs[1:]:
        x = int(x)
        if x == prev + 1:
            prev = x
            continue
        runs.append((start, prev))
        start = prev = x
    runs.append((start, prev))
    return runs


def sample_span(row, x0, face_w):
    """Read a fixed-width face. A whole-pixel jump sheared the photographed ribs."""
    width = row.shape[0]
    xs = np.clip(np.arange(face_w, dtype=np.float32) + float(x0), 0.0, width - 1.001)
    left = np.floor(xs).astype(np.int32)
    frac = xs - left
    right = np.minimum(left + 1, width - 1)
    out = np.empty((face_w, 3), np.float32)
    for c in range(3):
        out[:, c] = row[left, c] * (1.0 - frac) + row[right, c] * frac
    return out


def track_face(column):
    """Follow one leaning trunk with a straight edge fit.

    Per-row mask centres jumped and tore the ribs. An arm widens only some rows,
    so those rows stay out of the fit and the face keeps the stem width.
    """
    height, width = column.shape[:2]
    stem = stem_pixel(column) | bloom_pixel(column)
    lefts, rights, rows = [], [], []
    prev = width * 0.5
    for y in range(height):
        # Stem mask keeps the shaded grooves. Flesh alone split the face into ribs.
        runs = [run for run in merge_runs(row_runs(stem[y]), 4) if run[1] - run[0] >= 10]
        if not runs:
            continue
        near = [run for run in runs if abs(0.5 * (run[0] + run[1]) - prev) < 14]
        run = min(near or runs, key=lambda item: abs(0.5 * (item[0] + item[1]) - prev))
        lefts.append(run[0])
        rights.append(run[1])
        rows.append(y)
        prev = 0.5 * (run[0] + run[1])
    if len(rows) < 16:
        return column
    lefts = np.array(lefts, np.float32)
    rights = np.array(rights, np.float32)
    rows = np.array(rows, np.float32)
    spans = rights - lefts + 1.0
    med = float(np.median(spans))
    # Arm joins and a neighbour run wider than the stem. Crown rows run narrower.
    clean = (spans >= med * 0.82) & (spans <= med * 1.08)
    if int(clean.sum()) < 12:
        clean = spans >= med * 0.70
    if int(clean.sum()) < 8:
        return column
    # An arm pushes the right edge out. Fit the stem from rows that stay inside it.
    upper = clean & (rows <= rows[clean][len(rows[clean]) // 2])
    if int(upper.sum()) >= 8:
        right_cap = float(np.median(rights[upper])) + 2.5
        clean = clean & (rights <= right_cap)
    if int(clean.sum()) < 8:
        return column
    # Straight lean. A wiggly centre reprinted the tracker tears.
    left_fit = np.polyfit(rows[clean], lefts[clean], 1)
    right_fit = np.polyfit(rows[clean], rights[clean], 1)
    face_w = int(round(float(np.median(spans[clean]))))
    face_w = max(16, min(face_w, width))
    tracked = np.zeros((height, face_w, 3), np.float32)
    for y in range(height):
        left = float(np.polyval(left_fit, y))
        right = float(np.polyval(right_fit, y))
        # Keep the photographed width. Centring a shorter span slides the ribs.
        x0 = left + max(0.0, (right - left + 1.0 - face_w) * 0.5)
        if x0 < 0:
            x0 = 0.0
        if x0 + face_w > width:
            x0 = float(width - face_w)
        tracked[y] = sample_span(column[y], x0, face_w)
    return tracked


def crown_keep(row):
    """Bloom and olive flesh. A brown band above the flower is not a crown."""
    bloom = bloom_pixel(row[None, ...])[0]
    flesh = stem_pixel(row[None, ...])[0] | dome_pixel(row[None, ...])[0] | flesh_pixel(row[None, ...])[0]
    rock = rock_pixel(row[None, ...])[0]
    # Shaded crown flowers sit under the bloom gate. Dropping them cut the photographed cap.
    flower = (row[:, 0] > 118) & (row[:, 0] > row[:, 1] + 16) & (row[:, 0] > row[:, 2] + 18) & (row[:, 1] > 40)
    # Tan ledge above the bloom. Photographed salmon stays redder against blue.
    ledge = (row[:, 0] > row[:, 1] + 18) & (row[:, 0] < row[:, 2] + 64) & ~bloom & ~flower
    return (bloom | flesh | flower) & ~rock & ~ledge


def drop_lid(column):
    """Drop rock above the flower and copied rows that flatten the crown.

    A tan cliff row can trip the bloom gate. Leaving it wraps a brown lid
    onto the dome. Copied olive rows above the flower read as a flat cap.
    """
    out = column
    olive = (stem_pixel(out) | dome_pixel(out)).mean(axis=1)
    dome_rows = np.where(olive > 0.42)[0]
    # Rock sits above the flower. The flower itself stays in the rows just over the dome.
    if len(dome_rows) and int(dome_rows[0]) > 16:
        start = int(dome_rows[0]) - 16
        warm = float((out[:start, :, 0] - out[:start, :, 1]).mean())
        if warm > 28:
            out = out[start:]
    # A leftover tan row above the flower still reads as a brown rim.
    while out.shape[0] > 18:
        row = out[0]
        warm = float((row[:, 0] - row[:, 1]).mean())
        bloom = float(bloom_pixel(row[None]).mean())
        olive = float((stem_pixel(row[None]) | dome_pixel(row[None])).mean())
        if warm > 34 and bloom < 0.20 and olive < 0.20:
            out = out[1:]
            continue
        break
    # A copied prefix sits above the photographed flower and prints a flat lid.
    while out.shape[0] > 16 and float(np.abs(out[0] - out[1]).mean()) < 1.2:
        later = float(np.abs(out[0] - out[min(6, out.shape[0] - 1)]).mean())
        if later < 4.0:
            break
        out = out[1:]
    return out


def trim_elbow(column):
    """Stop an arm face before the elbow. The bend painted a curve onto the upright arm."""
    if column.shape[0] < 28:
        return column
    width = []
    for y in range(column.shape[0]):
        hit = stem_pixel(column[y:y + 1])[0] | bloom_pixel(column[y:y + 1])[0]
        xs = np.where(hit)[0]
        width.append(int(xs[-1] - xs[0] + 1) if len(xs) else 0)
    mid = width[column.shape[0] // 3: (2 * column.shape[0]) // 3]
    span = float(np.median(mid)) if mid else 0.0
    if span < 8:
        return column
    end = column.shape[0]
    while end > 18 and width[end - 1] < span * 0.74:
        end -= 1
    # The elbow also walks the face sideways. Stop before that bend lands on the upright arm.
    centres = []
    for y in range(column.shape[0]):
        hit = stem_pixel(column[y:y + 1])[0] | bloom_pixel(column[y:y + 1])[0]
        xs = np.where(hit)[0]
        centres.append(float(xs.mean()) if len(xs) else np.nan)
    mid_c = [c for c in centres[column.shape[0] // 3:(2 * column.shape[0]) // 3] if np.isfinite(c)]
    if mid_c:
        base = float(np.median(mid_c))
        while end > 18 and np.isfinite(centres[end - 1]) and abs(centres[end - 1] - base) > max(3.0, span * 0.28):
            end -= 1
    return column[:end]


def heal_crown(column):
    """Keep the photographed bloom and rounded flesh. Rock beside the crown reads as a brown lid."""
    out = drop_lid(column)
    height = out.shape[0]
    # Drop the rock ledge above the flower. Leaving it wrapped a brown lid onto the dome.
    start = 0
    while start < height - 12:
        keep = crown_keep(out[start])
        contrast = float(out[start].std(axis=0).mean())
        warm = float((out[start, :, 0] - out[start, :, 1]).mean())
        bloom = float(bloom_pixel(out[start:start + 1]).mean())
        olive = float(stem_pixel(out[start:start + 1]).mean())
        # Tan rock is warm too. Only the salmon bloom counts as the photographed flower.
        flower = bloom
        # Rock and a tan ledge sit above the dome. The salmon bloom and olive crown stay.
        tan_lid = warm > 12.0 and bloom < 0.04 and olive < 0.28
        flat_lid = contrast < 11.5 and warm > 14.0 and bloom < 0.04
        if (int(keep.sum()) >= max(3, out.shape[1] // 6) or bloom >= 0.06) and not flat_lid and not tan_lid:
            break
        start += 1
    if start:
        out = out[start:]
    crown = max(14, out.shape[0] // 7)
    last = None
    for y in range(min(crown, out.shape[0])):
        keep = crown_keep(out[y])
        xs = np.where(keep)[0]
        if len(xs) < 3:
            if last is not None:
                out[y] = last
            continue
        left, right = int(xs[0]), int(xs[-1])
        for x in range(out.shape[1]):
            if keep[x]:
                continue
            # Interior gaps stay. Filling them copied one flower pixel across the dome.
            if left < x < right:
                continue
            nearest = left if x < left else right
            out[y, x] = out[y, nearest]
        last = out[y].copy()
    # A crown row that was all rock borrows the first photographed dome row.
    if last is not None:
        for y in range(min(crown, out.shape[0])):
            if int(crown_keep(out[y]).sum()) < 3:
                out[y] = last
            else:
                break
    return out


def upright_face(column):
    """Keep one arm's photographed width. A lean fit sheared the short upright ribs."""
    height, width = column.shape[:2]
    stem = stem_pixel(column) | bloom_pixel(column)
    lefts, rights = [], []
    for y in range(height):
        runs = [run for run in merge_runs(row_runs(stem[y]), 3) if run[1] - run[0] >= 8]
        if not runs:
            continue
        run = max(runs, key=lambda item: item[1] - item[0])
        lefts.append(run[0])
        rights.append(run[1])
    if len(lefts) < 8:
        return column
    left = int(np.median(lefts))
    right = int(np.median(rights))
    left = max(0, left)
    right = min(width - 1, right)
    if right - left < 12:
        return column
    return column[:, left:right + 1]


def keep_rounded_crown(column):
    """Keep the photographed rounded dome. Rock beside it becomes olive, never a lid.

    The mesh crown is already round. Sampling rock on those rows printed a brown rim,
    and spreading the bloom printed a flat pink cap. Side rock takes the nearest
    olive flesh of the same row. The flower stays where the photograph put it.
    """
    out = column.copy()
    height, width = out.shape[:2]
    crown = max(12, height // 6)
    donor = None
    for y in range(crown, min(height, crown + 24)):
        olive = (stem_pixel(out[y:y + 1])[0] | dome_pixel(out[y:y + 1])[0]) & ~bloom_pixel(out[y:y + 1])[0]
        if float(olive.mean()) > 0.42:
            donor = out[y].copy()
            break
    for y in range(min(crown, height)):
        bloom = bloom_pixel(out[y:y + 1])[0]
        olive = (stem_pixel(out[y:y + 1])[0] | dome_pixel(out[y:y + 1])[0] | flesh_pixel(out[y:y + 1])[0])
        olive = olive & ~bloom & (out[y, :, 1] + 6 >= out[y, :, 0])
        rock = rock_pixel(out[y:y + 1])[0]
        xs = np.where(olive)[0]
        if len(xs) < 2:
            if donor is not None and float(bloom.mean()) < 0.04 and float(rock.mean()) > 0.45:
                out[y] = donor
            continue
        left, right = int(xs[0]), int(xs[-1])
        for x in range(width):
            if bloom[x] or olive[x]:
                continue
            if left < x < right and not rock[x]:
                continue
            nearest = int(xs[np.argmin(np.abs(xs - x))])
            out[y, x] = out[y, nearest]
            if x < left or x > right:
                rim = abs((x / max(1, width - 1)) - 0.5) * 2.0
                out[y, x] = out[y, x] * (0.86 + 0.10 * (1.0 - rim))
    return out


def seat_round_crown(column):
    """Replace rock beside the photographed crown. Bloom pixels stay where they were.

    Copying a flower pixel into the margin painted a pink lid. Leaving rock there
    wrapped a brown rim onto the dome. Olive flesh from the same row, or from the
    dome just under the bloom, fills only those margins.
    """
    out = column.copy()
    height, width = out.shape[:2]
    crown = max(10, height // 6)
    donor = None
    for y in range(crown, min(height, crown + 16)):
        olive = (dome_pixel(out[y:y + 1])[0] | flesh_pixel(out[y:y + 1])[0]) & (out[y, :, 1] + 4 >= out[y, :, 0])
        if float(olive.mean()) > 0.50:
            donor = out[y].copy()
            break
    for y in range(crown):
        bloom = bloom_pixel(out[y:y + 1])[0]
        olive = (dome_pixel(out[y:y + 1])[0] | flesh_pixel(out[y:y + 1])[0] | stem_pixel(out[y:y + 1])[0])
        olive = olive & ~bloom & (out[y, :, 1] + 4 >= out[y, :, 0])
        xs = np.where(olive)[0]
        for x in range(width):
            if bloom[x] or olive[x]:
                continue
            if len(xs) >= 3:
                nearest = int(xs[np.argmin(np.abs(xs - x))])
                out[y, x] = out[y, nearest]
            elif donor is not None:
                out[y, x] = donor[x]
        if donor is None and float(olive.mean()) > 0.40:
            donor = out[y].copy()
    return out


def drop_tan_cap(column):
    """Remove rock rows above the flower. A tan band wrapped onto the dome as a brown lid."""
    out = column
    # Drop only rock above the bloom. The flower is warmer and redder than the dome.
    dome = out[max(8, out.shape[0] // 8): max(16, out.shape[0] // 4)]
    mid0 = dome.shape[1] // 4
    mid1 = max(mid0 + 1, (3 * dome.shape[1]) // 4)
    dome_red = float(dome[:, mid0:mid1, 0].mean()) if len(dome) else 80.0
    while out.shape[0] > 20:
        row = out[0]
        mid = row[row.shape[0] // 4: max(row.shape[0] // 4 + 1, (3 * row.shape[0]) // 4)]
        warm = float((mid[:, 0] - mid[:, 1]).mean())
        red = float(mid[:, 0].mean())
        green = float(mid[:, 1].mean())
        blue = float(mid[:, 2].mean())
        olive = green + 10 >= red and green > blue + 8
        flower = warm > 26 and red > dome_red + 28 and red > blue + 36
        if olive or flower:
            break
        if warm > 24 and red <= dome_red + 28:
            out = out[1:]
            continue
        break
    # Identical copied rows flatten the photographed flower into a lid.
    while out.shape[0] > 20 and float(np.abs(out[0] - out[1]).mean()) < 0.8:
        out = out[1:]
    return out


def crown_flower(row):
    """Salmon bloom only. Tan rock beside the dome is warmer than flesh, but it is not a flower."""
    r, g, b = row[:, 0], row[:, 1], row[:, 2]
    bloom = bloom_pixel(row[None, ...])[0]
    salmon = (r > 136) & (r > g + 22) & (r > b + 28) & (g > 62) & (b > 46) & (g + 8 >= b)
    return bloom | salmon


def crown_olive(row):
    olive = stem_pixel(row[None, ...])[0] | dome_pixel(row[None, ...])[0] | flesh_pixel(row[None, ...])[0]
    return olive & ~crown_flower(row) & (row[:, 1] + 8 >= row[:, 0]) & (row[:, 1] > row[:, 2] + 4)


def seat_photo_crown(column):
    """Put the photographed flower back on a rounded olive dome.

    fill_edge_flesh spread bloom sideways and printed a flat lid. Rock left beside
    the flower wrapped a brown rim onto the crown. The flower stays where the
    track put it. Everything else on those rows takes olive from the shoulder.
    """
    out = column.copy()
    height, width = out.shape[:2]
    bloom_rows = np.where(crown_flower_rows(out))[0]
    if len(bloom_rows) == 0:
        return out
    top = int(bloom_rows[0])
    last = int(bloom_rows[-1])
    donor = None
    for y in range(last + 1, min(height, last + 18)):
        if int(crown_olive(out[y]).sum()) >= 6:
            donor = out[y].copy()
            break
    if donor is None:
        return out[top:]
    olive_xs = np.where(crown_olive(donor))[0]
    if len(olive_xs) < 4:
        olive_xs = np.arange(width)
    for y in range(top, min(height, last + 3)):
        flower = crown_flower(out[y])
        olive = crown_olive(out[y])
        for x in range(width):
            if flower[x]:
                continue
            if olive[x] and y > last:
                continue
            # Crown shoulders are olive. A photographed groove stays only below the flower.
            if olive[x] and y > top + 1 and not rock_pixel(out[y:y + 1])[0][x]:
                continue
            nearest = int(olive_xs[np.argmin(np.abs(olive_xs - x))])
            out[y, x] = donor[nearest]
            rim = abs((x / max(1, width - 1)) - 0.5) * 2.0
            out[y, x] = out[y, x] * (0.90 + 0.08 * (1.0 - rim))
    return out[top:]


def crown_flower_rows(column):
    return np.array([float(crown_flower(column[y]).mean()) > 0.04 or int(crown_flower(column[y]).sum()) >= 3 for y in range(column.shape[0])])


def crown_bloom(face):
    """Photographed salmon bloom. Warm rock and olive ribs stay out."""
    return bloom_pixel(face)


def crown_flesh(face):
    return (stem_pixel(face) | dome_pixel(face) | flesh_pixel(face)) & ~crown_bloom(face)


def crown_rock(face):
    # rock_pixel treats salmon as tan because bloom is redder than green.
    return rock_pixel(face) & ~crown_bloom(face)


def flower_start(column):
    """First crown row. Warm cliff above the bloom is not a flower."""
    bloom = crown_bloom(column)
    height, width = column.shape[:2]
    mid0, mid1 = width // 4, max(width // 4 + 1, (3 * width) // 4)
    for y in range(height):
        centre = float(bloom[y, mid0:mid1].mean())
        if centre >= 0.18 and int(bloom[y].sum()) >= 3:
            return y
        if float(bloom[y].mean()) >= 0.22 and int(bloom[y, mid0:mid1].sum()) >= 2:
            return y
    rows = np.where((bloom.mean(axis=1) > 0.08) | (bloom.sum(axis=1) >= 3))[0]
    return int(rows[0]) if len(rows) else 0


def seat_photographed_crown(column):
    """Keep the photographed flower and dome. Rock beside them becomes shoulder olive.

    Copying a bloom pixel into the margin printed a flat pink lid. Leaving rock
    wrapped a brown rim onto the rounded crown. The flower stays where the track
    put it. Only rock and sky take olive from the shoulder under the bloom.
    """
    out = column.copy()
    start = flower_start(out)
    if start > 0:
        out = out[start:]
    bloom = crown_bloom(out)
    rows = np.where((bloom.mean(axis=1) > 0.05) | (bloom.sum(axis=1) >= 3))[0]
    last = int(rows[-1]) if len(rows) else 0
    height, width = out.shape[:2]
    donor = None
    for y in range(last + 1, min(height, last + 18)):
        if float(crown_flesh(out[y:y + 1]).mean()) > 0.40:
            donor = out[y].copy()
            break
    if donor is None:
        for y in range(min(height - 1, last + 1), height):
            if float(crown_flesh(out[y:y + 1]).mean()) > 0.28:
                donor = out[y].copy()
                break
    if donor is None:
        return out
    olive_xs = np.where(crown_flesh(donor[None, ...])[0])[0]
    if len(olive_xs) < 3:
        olive_xs = np.arange(width)
    crown = min(height, last + 4)
    for y in range(crown):
        flower = crown_bloom(out[y:y + 1])[0]
        flesh = crown_flesh(out[y:y + 1])[0]
        for x in range(width):
            if flower[x] or flesh[x]:
                continue
            nearest = int(olive_xs[np.argmin(np.abs(olive_xs - x))])
            out[y, x] = donor[nearest]
            rim = abs((x / max(1, width - 1)) - 0.5) * 2.0
            out[y, x] = out[y, x] * (0.90 + 0.08 * (1.0 - rim))
    # Body margins only. Interior ribs and spine dots stay photographed.
    for y in range(crown, height):
        flesh = crown_flesh(out[y:y + 1])[0] | stem_pixel(out[y:y + 1])[0]
        xs = np.where(flesh)[0]
        if len(xs) < 4:
            continue
        left, right = int(xs[0]), int(xs[-1])
        for x in range(width):
            if flesh[x] or crown_bloom(out[y:y + 1])[0][x]:
                continue
            if left < x < right and not crown_rock(out[y:y + 1])[0][x]:
                continue
            nearest = int(xs[np.argmin(np.abs(xs - x))])
            out[y, x] = out[y, nearest]
    return out


def seat_crown_shoulders(column):
    """Olive shoulders beside the photographed flower. Rock there became a brown lid."""
    out = column.copy()
    height, width = out.shape[:2]
    crown = min(height, max(14, height // 8))
    donor = None
    for y in range(crown, min(height, crown + 16)):
        olive = (stem_pixel(out[y:y + 1])[0] | dome_pixel(out[y:y + 1])[0]) & ~bloom_pixel(out[y:y + 1])[0]
        if int(olive.sum()) >= 6:
            donor = out[y].copy()
            donor_xs = np.where(olive)[0]
            break
    if donor is None:
        return out
    for y in range(crown):
        row = out[y]
        bloom = bloom_pixel(out[y:y + 1])[0]
        salmon = (row[:, 0] > 128) & (row[:, 0] > row[:, 1] + 20) & (row[:, 0] > row[:, 2] + 24) & (row[:, 1] > 48)
        flower = bloom | salmon
        olive = (stem_pixel(out[y:y + 1])[0] | dome_pixel(out[y:y + 1])[0]) & ~flower
        olive = olive & (row[:, 1] + 10 >= row[:, 0])
        xs = np.where(olive)[0]
        if len(xs) < 3:
            xs = donor_xs
        left, right = int(xs[0]), int(xs[-1])
        for x in range(width):
            if flower[x]:
                continue
            if olive[x] and left < x < right:
                continue
            nearest = int(xs[np.argmin(np.abs(xs - x))])
            source = out[y, nearest] if olive[nearest] else donor[min(nearest, len(donor) - 1)]
            out[y, x] = source
            rim = abs((x / max(1, width - 1)) - 0.5) * 2.0
            out[y, x] = out[y, x] * (0.94 + 0.05 * (1.0 - rim))
    return out


def clear_margins(column):
    """Replace rock and sky beside the photographed face.

    A cylinder samples the full column width. Tan rock left on the flank wrapped
    onto the stem as a brown rim, and the crown read as a flat lid.
    """
    out = column.copy()
    height, width = out.shape[:2]
    for y in range(height):
        row = out[y:y + 1]
        bloom = crown_bloom(row)[0]
        flesh = (stem_pixel(row)[0] | dome_pixel(row)[0] | flesh_pixel(row)[0]) & ~bloom
        rock = crown_rock(row)[0]
        keep = bloom | flesh
        xs = np.where(keep)[0]
        if len(xs) < 4:
            continue
        left, right = int(xs[0]), int(xs[-1])
        centre = out[y, left:right + 1]
        centre_red = float((centre[:, 0] - centre[:, 1]).mean())
        for x in range(width):
            if bloom[x]:
                continue
            outside = x < left or x > right
            warm_edge = (x <= left + 2 or x >= right - 2) and float(out[y, x, 0] - out[y, x, 1]) > centre_red + 10.0
            if not outside and not rock[x] and not warm_edge:
                continue
            if left < x < right and not rock[x] and not warm_edge:
                continue
            nearest = int(xs[np.argmin(np.abs(xs - x))])
            out[y, x] = out[y, nearest]
            if outside or x <= left + 1 or x >= right - 1:
                rim = abs((x / max(1, width - 1)) - 0.5) * 2.0
                out[y, x] = out[y, x] * (0.92 + 0.06 * (1.0 - rim))
    return out


def olive_rgb(pixel):
    r, g, b = float(pixel[0]), float(pixel[1]), float(pixel[2])
    luma = 0.299 * r + 0.587 * g + 0.114 * b
    return g + 10 >= r and g > b + 6 and 28 < luma < 190 and b < 120


def repair_photographed_crown(column):
    """Keep the flower on the dome. A smeared bloom and dark holes read as a lid."""
    out = column.copy()
    height, width = out.shape[:2]
    limit = min(height, max(12, height // 7))
    r, g, b = out[:, :, 0], out[:, :, 1], out[:, :, 2]
    salmon = (r > 126) & (r > g + 16) & (r > b + 18) & (g > 46) & (b > 36)
    flower_rows = [y for y in range(limit) if float(salmon[y].mean()) > 0.035 or int(salmon[y].sum()) >= 3]
    if not flower_rows:
        return out
    last = flower_rows[-1]
    donor_y = min(height - 1, last + 4)
    for y in range(last + 1, min(height, last + 16)):
        if sum(olive_rgb(out[y, x]) for x in range(width)) >= max(4, width // 4):
            donor_y = y
            break
    donor = out[donor_y].copy()
    olive_xs = np.array([x for x in range(width) if olive_rgb(donor[x])], np.int32)
    if len(olive_xs) < 3:
        olive_xs = np.arange(width, dtype=np.int32)
    mid = width * 0.5
    for y in range(last + 3):
        xs = np.where(salmon[y])[0]
        keep = np.zeros(width, np.bool_)
        if len(xs):
            # One photographed cluster. Salmon that walked onto the flank was rock.
            centre = float(np.median(xs))
            if abs(centre - mid) > width * 0.28:
                centre = mid
            half = max(2.0, width * 0.28)
            keep = salmon[y] & (np.abs(np.arange(width) - centre) <= half)
        for x in range(width):
            if keep[x]:
                continue
            pixel = out[y, x]
            dark = (0.299 * pixel[0] + 0.587 * pixel[1] + 0.114 * pixel[2]) < 36
            warm = float(pixel[0] - pixel[1]) > 12
            # Below the flower, keep photographed olive. Crown rows fill rock and holes.
            if y > last and olive_rgb(pixel) and not dark and not warm:
                continue
            source_x = x if olive_rgb(donor[min(x, width - 1)]) else int(olive_xs[np.argmin(np.abs(olive_xs - x))])
            out[y, x] = donor[source_x]
    return out


def clean_photo_flanks(column):
    """Drop rock that stayed on the photographed flank and wrapped as a brown seam."""
    out = column.copy()
    height, width = out.shape[:2]
    if width < 8:
        return out
    mid0, mid1 = width // 4, max(width // 4 + 2, (3 * width) // 4)
    for y in range(height):
        centre = out[y, mid0:mid1]
        olive = np.array([olive_rgb(px) for px in centre])
        if int(olive.sum()) < 2:
            continue
        ref = centre[olive]
        ref_rg = float(np.median(ref[:, 0] - ref[:, 1]))
        ref_luma = float(np.median(0.299 * ref[:, 0] + 0.587 * ref[:, 1] + 0.114 * ref[:, 2]))
        xs = [x for x in range(width) if olive_rgb(out[y, x]) and float(out[y, x, 0] - out[y, x, 1]) <= ref_rg + 8]
        if len(xs) < 3:
            continue
        left, right = xs[0], xs[-1]
        for x in range(width):
            pixel = out[y, x]
            rg = float(pixel[0] - pixel[1])
            luma = 0.299 * float(pixel[0]) + 0.587 * float(pixel[1]) + 0.114 * float(pixel[2])
            # The photographed flower is redder than the ribs. Flank cleaning must leave it.
            if float(pixel[0]) > 126 and rg > 16 and float(pixel[0] - pixel[2]) > 18 and pixel[1] > 46:
                continue
            outside = x < left or x > right
            stain = rg > ref_rg + 9 or luma < 30 or (x <= left + 1 or x >= right - 1) and rg > ref_rg + 6
            if not outside and not stain:
                continue
            nearest = xs[int(np.argmin(np.abs(np.array(xs) - x)))]
            out[y, x] = out[y, nearest]
            if outside or x <= left + 1 or x >= right - 1:
                rim = abs((x / max(1, width - 1)) - 0.5) * 2.0
                out[y, x] = out[y, x] * (0.93 + 0.05 * (1.0 - rim))
    return out


def straighten_arm(column):
    """Follow the curved arm and stand its ribs upright.

    A fixed window sheared the photographed ribs into waves, and the arm mesh
    then read as a smooth tube. The centreline is smoothed so a one-row jump
    does not tear a spine.
    """
    height, width = column.shape[:2]
    centres = np.full(height, np.nan, np.float32)
    widths = np.full(height, np.nan, np.float32)
    for y in range(height):
        row = column[y:y + 1]
        hit = stem_pixel(row)[0] | bloom_pixel(row)[0] | flesh_pixel(row)[0]
        xs = np.where(hit)[0]
        if len(xs) < 6:
            continue
        centres[y] = 0.5 * (float(xs[0]) + float(xs[-1]))
        widths[y] = float(xs[-1] - xs[0] + 1)
    good = np.isfinite(centres)
    if int(good.sum()) < 12:
        return column
    ys = np.arange(height, dtype=np.float32)
    centres = np.interp(ys, ys[good], centres[good])
    widths = np.interp(ys, ys[good], widths[good])
    # Wide smooth. A short window followed every spine tick and waved the ribs.
    kernel = np.array([1, 2, 3, 4, 3, 2, 1], np.float32)
    kernel /= kernel.sum()
    pad = len(kernel) // 2
    centres = np.convolve(np.pad(centres, pad, mode="edge"), kernel, mode="valid")
    face_w = int(round(float(np.median(widths[good]))))
    face_w = max(14, min(face_w, width))
    # Keep the photographed width. A narrow slice dropped the outer ribs.
    face_w = max(face_w, min(width, int(round(float(np.percentile(widths[good], 70))))))
    out = np.zeros((height, face_w, 3), np.float32)
    for y in range(height):
        x0 = float(centres[y]) - face_w * 0.5
        if x0 < 0:
            x0 = 0.0
        if x0 + face_w > width:
            x0 = float(max(0, width - face_w))
        out[y] = sample_span(column[y], x0, face_w)
    return out


def arm_flesh(column):
    """Olive arm flesh and the photographed bloom. Rock and dry grass stay out."""
    r, g, b = column[:, :, 0], column[:, :, 1], column[:, :, 2]
    luma = luma_of(column)
    bloom = bloom_pixel(column) | (
        (r > 118) & (r > g + 14) & (r > b + 16) & (g > 40) & (b > 28) & (luma < 200)
    )
    flesh = (g + 16 >= r) & (g > b + 6) & (r > b + 2) & (luma > 28) & (luma < 176) & (b < 120)
    grass = (g > r + 8) & (g > b + 18) & (luma > 70)
    return (flesh & ~grass) | bloom


def photographed_arm(vista, box):
    """Crop the upright photographed arm. Ribs, spine ticks and the round bloom stay."""
    face_box = ARM_FACES.get(tuple(box))
    if face_box is None:
        return extract_arm(vista, box)
    x0, y0, x1, y1 = face_box
    face = vista[y0:y1, x0:x1].astype(np.float32)
    return seat_photo_face(face, face_box, arm=True)


def photo_keep(face):
    """Olive flesh and petals joined to that flesh. Warm rock beside the dome is not a bloom."""
    r, g, b = face[:, :, 0], face[:, :, 1], face[:, :, 2]
    luma = luma_of(face)
    # Arm flesh is warmer than the trunk. A tight red cap dropped those ribs and the dome span.
    flesh = (g + 24 >= r) & (g > b + 3) & (luma > 22) & (luma < 206) & (b < 140) & (r < 168)
    # Rock and petals share a red gap. A petal is kept only when it sits over the dome span.
    warm = (r > 108) & (r > g + 18) & (r > b + 16) & (g > 40) & (b > 32) & (luma > 46) & (luma < 236)
    flesh = flesh & ~warm
    height, width = flesh.shape
    span_lo = np.full(height, width, np.int32)
    span_hi = np.full(height, -1, np.int32)
    for y in range(height):
        xs = np.where(flesh[y])[0]
        if len(xs) >= 3:
            span_lo[y] = int(xs[0])
            span_hi[y] = int(xs[-1])
    seed = np.zeros_like(warm)
    for y in range(height):
        for dy in range(1, 8):
            yy = y + dy
            if yy >= height or span_hi[yy] < 0:
                continue
            lo, hi = int(span_lo[yy]) - 1, int(span_hi[yy]) + 1
            seed[y, max(0, lo):min(width, hi + 1)] |= warm[y, max(0, lo):min(width, hi + 1)]
    bloom = seed.copy()
    crown = max(18, height // 4)
    for _ in range(crown):
        grown = bloom.copy()
        grown[1:] |= bloom[:-1]
        grown[:-1] |= bloom[1:]
        grown[:, 1:] |= bloom[:, :-1]
        grown[:, :-1] |= bloom[:, 1:]
        grown[1:, 1:] |= bloom[:-1, :-1]
        grown[1:, :-1] |= bloom[:-1, 1:]
        grown[:-1, 1:] |= bloom[1:, :-1]
        grown[:-1, :-1] |= bloom[1:, 1:]
        nxt = grown & warm
        nxt[crown:] = False
        # Stay over the dome. Rock beside the crown does not join the flower.
        for y in range(min(crown, height)):
            below = min(height - 1, y + 6)
            if span_hi[below] < 0:
                nxt[y] = False
                continue
            lo, hi = max(0, int(span_lo[below]) - 2), min(width - 1, int(span_hi[below]) + 2)
            nxt[y, :lo] = False
            nxt[y, hi + 1:] = False
        if np.array_equal(nxt, bloom):
            break
        bloom = nxt
    rock = (r > g + 14) & (r > b + 6) & ~bloom & ~flesh
    return (flesh | bloom) & ~rock, bloom


def stem_masks(face):
    """Olive ribs and the petal cluster sitting on that dome."""
    r, g, b = face[:, :, 0], face[:, :, 1], face[:, :, 2]
    luma = luma_of(face)
    olive = (g + 22 >= r) & (g > b + 6) & (luma > 26) & (luma < 198) & (b < 128) & (r < 168)
    warm = (r > 108) & (r > g + 18) & (r > b + 16) & (g > 40) & (b > 32) & (luma > 46) & (luma < 236)
    height, width = olive.shape
    body = olive[height // 3: max(height // 3 + 4, (4 * height) // 5)]
    stem = body.mean(axis=0) > 0.24 if body.shape[0] else olive.mean(axis=0) > 0.18
    xs = np.where(stem)[0]
    petal = np.zeros_like(warm)
    if len(xs) >= 4:
        lo, hi = max(0, int(xs[0]) - 1), min(width - 1, int(xs[-1]) + 1)
        for y in range(height):
            for x in range(lo, hi + 1):
                if not warm[y, x]:
                    continue
                for yy in range(y + 1, min(height, y + 16)):
                    if olive[yy, x] or olive[yy, max(0, x - 1)] or olive[yy, min(width - 1, x + 1)]:
                        petal[y, x] = True
                        break
    return olive, petal


def seat_photo_face(face, box, arm=False):
    """Keep the photographed ribs. Only rock beside the face becomes nearby flesh.

    A crown rewrite painted a flat lid. Leaving rock wrapped a brown rim onto the
    rounded tip. The flower stays where the photograph put it.
    """
    face = keep_round_crown(face)
    olive, bloom = stem_masks(face)
    keep = olive | bloom
    # Drop columns that are mostly rock. Those margins wrapped onto the cylinder.
    col = keep.mean(axis=0)
    body = face[face.shape[0] // 4: max(face.shape[0] // 4 + 4, (3 * face.shape[0]) // 4)]
    body_rg = np.median(body[:, :, 0] - body[:, :, 1], axis=0)
    # Warm rock stays redder than the ribs even when a loose flesh test kept the column.
    good = np.where((col > 0.40) & (body_rg < 18.0))[0]
    if len(good) >= 12:
        face = face[:, int(good[0]):int(good[-1]) + 1]
        keep = keep[:, int(good[0]):int(good[-1]) + 1]
        bloom = bloom[:, int(good[0]):int(good[-1]) + 1]
    out = face.copy()
    height, width = out.shape[:2]
    # Rock above the flower is a brown lid. Stop on the bloom or the ribbed dome.
    start = 0
    olive_only = keep & ~bloom
    while start < height - 16:
        # keep and bloom were measured on the whole face, so the petal rows stay.
        if float(olive_only[start].mean()) > 0.16 or float(bloom[start].mean()) > 0.06:
            break
        start += 1
    if start:
        out = out[start:]
        keep = keep[start:]
        bloom = bloom[start:]
        face = face[start:]
        olive_only = olive_only[start:]
        height = out.shape[0]
    for y in range(height):
        xs = np.where(keep[y])[0]
        if len(xs) < 4:
            continue
        left, right = int(xs[0]), int(xs[-1])
        # Side fill uses olive, not the bloom. Copying a petal sideways printed a pink lid.
        olive_xs = np.where(olive_only[y])[0]
        if len(olive_xs) < 2:
            olive_xs = xs
        for x in range(width):
            if keep[y, x]:
                continue
            if left < x < right:
                # Interior rock. Blend the nearest olive pixels so a petal is not copied across.
                lefts = olive_xs[olive_xs < x]
                rights = olive_xs[olive_xs > x]
                if len(lefts) and len(rights):
                    a, b = int(lefts[-1]), int(rights[0])
                    t = (x - a) / float(max(1, b - a))
                    out[y, x] = face[y, a] * (1.0 - t) + face[y, b] * t
                continue
            nearest = int(olive_xs[np.argmin(np.abs(olive_xs - x))])
            out[y, x] = face[y, nearest]
            rim = abs((x / max(1, width - 1)) - 0.5) * 2.0
            out[y, x] = out[y, x] * (0.94 + 0.04 * (1.0 - rim))
    # Crown rock that is neither petal nor olive becomes the flesh under that column.
    # One donor row painted a flat lid across the round tip.
    crown = min(height, max(12, height // 6))
    for y in range(crown):
        for x in range(width):
            if bloom[y, x] or olive_only[y, x]:
                continue
            source = None
            for yy in range(y + 1, height):
                if olive_only[yy, x]:
                    source = out[yy, x]
                    break
            if source is not None:
                out[y, x] = source
    # Brown flanks wrapped onto the silhouette. Keep the photographed ribs and drop the rock rim.
    luma = luma_of(out)
    red = out[:, :, 0] - out[:, :, 1]
    flesh_col = (luma > 28) & (luma < 190) & (red < 22) & (out[:, :, 1] > out[:, :, 2] + 4)
    col = flesh_col.mean(axis=0)
    good = np.where(col > 0.46)[0]
    if len(good) >= (10 if arm else 16):
        out = out[:, int(good[0]):int(good[-1]) + 1]
    print(
        "arm" if arm else "face", box,
        "native", out.shape[1], "x", out.shape[0],
        "median", round(float(np.median(luma_of(out))), 2),
    )
    return out


def keep_round_crown(face):
    """Keep the photographed dome and its flower. Rock beside the tip is not a lid.

    The vista crown is a round olive dome with a short petal cluster. Copying a
    petal sideways, or lifting one donor row, printed a flat bar and a brown rim.
    Rock is replaced down its own column so the dome curve and the ribs stay.
    """
    out = face.copy()
    r, g, b = out[:, :, 0], out[:, :, 1], out[:, :, 2]
    luma = luma_of(out)
    olive = (g + 22 >= r) & (g > b + 6) & (luma > 26) & (luma < 198) & (b < 128) & (r < 160)
    height, width = olive.shape
    body = olive[height // 3: max(height // 3 + 4, (4 * height) // 5)]
    stem = body.mean(axis=0) > 0.28 if body.shape[0] else olive.mean(axis=0) > 0.28
    stem_xs = np.where(stem)[0]
    if len(stem_xs) < 6:
        stem_xs = np.where(olive.mean(axis=0) > 0.18)[0]
    if len(stem_xs) < 6:
        return out
    lo, hi = int(stem_xs[0]), int(stem_xs[-1])
    # Petals sit over the dome. Warm rock beside the shoulders stays rock until it is filled.
    warm = (r > 112) & (r > g + 26) & (r > b + 28) & (g > 42) & (b > 36) & (luma > 52) & (luma < 220)
    petal = np.zeros_like(warm)
    for y in range(height):
        for x in range(max(0, lo - 1), min(width, hi + 2)):
            if not warm[y, x]:
                continue
            below = False
            for yy in range(y + 1, min(height, y + 14)):
                if olive[yy, x] or (x > 0 and olive[yy, x - 1]) or (x + 1 < width and olive[yy, x + 1]):
                    below = True
                    break
            if below:
                petal[y, x] = True
    # Grow the photographed cluster only onto neighbouring petal pixels.
    for _ in range(6):
        grown = petal.copy()
        grown[1:] |= petal[:-1]
        grown[:-1] |= petal[1:]
        grown[:, 1:] |= petal[:, :-1]
        grown[:, :-1] |= petal[:, 1:]
        petal = grown & warm
        petal[:, :max(0, lo - 1)] = False
        petal[:, min(width, hi + 2):] = False
    keep = olive | petal
    for y in range(height):
        for x in range(width):
            if keep[y, x]:
                continue
            source = None
            # Same column first. A sideways copy dragged the flower into a lid.
            for yy in range(y + 1, height):
                if olive[yy, x]:
                    source = out[yy, x]
                    break
            if source is None:
                nx = int(stem_xs[np.argmin(np.abs(stem_xs - x))])
                for yy in range(y, height):
                    if olive[yy, nx]:
                        source = out[yy, nx]
                        break
            if source is not None:
                out[y, x] = source
    return out


def extract_arm(vista, box):
    """Keep the photographed arm pixels. A centreline resample smeared the ribs into a tube."""
    x0, y0, x1, y1 = box
    column = vista[y0:y1, x0:x1].astype(np.float32)
    r, g, b = column[:, :, 0], column[:, :, 1], column[:, :, 2]
    luma = luma_of(column)
    # Vista petals are softer than the atlas bloom gate. The crown still belongs to the arm.
    bloom = bloom_pixel(column) | (
        (r > 128) & (r > g + 22) & (r > b + 28) & (g > 46) & (luma > 58) & (luma < 210)
    )
    olive = (g + 20 >= r) & (g > b + 3) & (luma > 26) & (luma < 196) & (b < 136) & (r > 28)
    grass = (g > r + 8) & (g > b + 16) & (luma > 72)
    keep = (olive & ~grass) | bloom
    # Rock above the bloom is a brown lid.
    while column.shape[0] > 18 and float(bloom[0].mean()) < 0.04 and float(keep[0].mean()) < 0.18:
        column = column[1:]
        keep = keep[1:]
        bloom = bloom[1:]
        grass = grass[1:]
    # Stop before the elbow or the dry grass. Those rows walk the ribs sideways.
    end = column.shape[0]
    upright = []
    for y in range(column.shape[0]):
        xs = np.where(keep[y])[0]
        if len(xs) >= 10:
            upright.append(int(xs[-1] - xs[0] + 1))
    span = float(np.median(upright)) if upright else 0.0
    while end > 22:
        xs = np.where(keep[end - 1])[0]
        wide = len(xs) >= 8 and span > 0 and (xs[-1] - xs[0] + 1) > span * 1.28
        if float(grass[end - 1].mean()) < 0.16 and not wide and len(xs) >= 8:
            break
        end -= 1
    column = column[:end]
    keep = keep[:end]
    starts, ends = [], []
    cut = max(8, int(column.shape[0] * 0.62))
    for y in range(cut):
        xs = np.where(keep[y])[0]
        if len(xs) >= 10:
            starts.append(int(xs[0]))
            ends.append(int(xs[-1]))
    if len(starts) < 6:
        print("arm", box, "missed flesh", column.shape)
        return column
    left = max(0, int(np.median(starts)) - 1)
    right = min(column.shape[1], int(np.median(ends)) + 2)
    if right - left < 16:
        left = max(0, left - 2)
        right = min(column.shape[1], right + 2)
    # Nearest photographed columns. Interpolating a sliding window sheared the ribs.
    filled = column[:, left:right].copy()
    kept = keep[:, left:right]
    for y in range(filled.shape[0]):
        xs = np.where(kept[y])[0]
        if len(xs) < 4:
            continue
        for x in np.where(~kept[y])[0]:
            filled[y, x] = filled[y, int(xs[np.argmin(np.abs(xs - x))])]
    print(
        "arm", box,
        "native", filled.shape[1], "x", filled.shape[0],
        "median", round(float(np.median(luma_of(filled))), 2),
    )
    return filled


def crop_rock_sides(column):
    """Drop the brown rock beside an arm. A flesh mask that included rock kept that rim."""
    body = column[column.shape[0] // 6: max(column.shape[0] // 6 + 4, (5 * column.shape[0]) // 6)]
    rg = np.median(body[:, :, 0] - body[:, :, 1], axis=0)
    luma = np.median(luma_of(body), axis=0)
    # Warm rock sits redder than the arm flesh. A loose gap kept that rim on the mesh.
    olive = (rg < 16.0) & (luma > 26.0) & (luma < 190.0) & (np.median(body[:, :, 1] - body[:, :, 2], axis=0) > 6.0)
    best = (0, 0)
    run = None
    for i, ok in enumerate(list(olive) + [False]):
        if ok and run is None:
            run = i
        elif not ok and run is not None:
            if i - run > best[1] - best[0]:
                best = (run, i)
            run = None
    if best[1] - best[0] >= 14:
        return column[:, best[0]:best[1]]
    return column


def heal_row_gaps(column):
    """Fill rock holes from the same row's olive. A nearest-mask fill printed saw teeth."""
    out = column.copy()
    height, width = out.shape[:2]
    for y in range(height):
        row = out[y]
        bloom = bloom_pixel(row[None, :, :])[0] | (
            (row[:, 0] > 118) & (row[:, 0] > row[:, 1] + 14) & (row[:, 0] > row[:, 2] + 16) & (row[:, 1] > 40)
        )
        olive = (row[:, 1] + 10 >= row[:, 0]) & (row[:, 1] > row[:, 2] + 4) & (luma_of(row[None, :, :])[0] > 24)
        keep = olive | bloom
        xs = np.where(keep)[0]
        if len(xs) < 4:
            continue
        left, right = int(xs[0]), int(xs[-1])
        for x in range(width):
            if keep[x]:
                continue
            if x < left:
                out[y, x] = row[left]
            elif x > right:
                out[y, x] = row[right]
            else:
                # Interior gap. Blend the nearest olive on each side.
                lefts = xs[xs < x]
                rights = xs[xs > x]
                if len(lefts) and len(rights):
                    a, b = int(lefts[-1]), int(rights[0])
                    t = (x - a) / float(max(1, b - a))
                    out[y, x] = row[a] * (1.0 - t) + row[b] * t
                elif len(lefts):
                    out[y, x] = row[int(lefts[-1])]
                else:
                    out[y, x] = row[int(rights[0])]
    return out


def smooth_silhouette(column, margin_frac=0.08):
    """Ease the photographed fringe inward. Hard outline ticks read as saw teeth on the mesh."""
    out = column.copy()
    height, width = out.shape[:2]
    margin = max(2, int(round(width * margin_frac)))
    if width < margin * 3 + 4:
        return out
    for y in range(height):
        row = out[y]
        bloom = bloom_pixel(row[None, :, :])[0]
        if float(bloom.mean()) > 0.18:
            continue
        left = row[margin:margin + 2].mean(axis=0)
        right = row[width - margin - 2:width - margin].mean(axis=0)
        for k in range(margin):
            t = (k + 1) / float(margin + 1)
            out[y, k] = row[k] * t + left * (1.0 - t)
            out[y, width - 1 - k] = row[width - 1 - k] * t + right * (1.0 - t)
    return out


def crop_flesh_span(column):
    """Drop the rock beside the photographed ribs. A brown margin printed a lid rim."""
    r, g, b = column[:, :, 0], column[:, :, 1], column[:, :, 2]
    bloom = bloom_pixel(column) | (
        (r > 118) & (r > g + 14) & (r > b + 16) & (g > 40)
    )
    flesh = arm_flesh(column) & ~((r > g + 7) & ~bloom)
    body = flesh[column.shape[0] // 5: max(column.shape[0] // 5 + 6, (4 * column.shape[0]) // 5)]
    score = body.mean(axis=0)
    good = score > 0.42
    best = (0, column.shape[1])
    run = None
    for i, ok in enumerate(list(good) + [False]):
        if ok and run is None:
            run = i
        elif not ok and run is not None:
            if i - run > best[1] - best[0] or best == (0, column.shape[1]):
                best = (run, i)
            run = None
    if best[1] - best[0] >= 16:
        column = column[:, best[0]:best[1]]
        flesh = flesh[:, best[0]:best[1]]
        bloom = bloom[:, best[0]:best[1]]
    out = column.copy()
    keep = flesh | bloom
    for y in range(out.shape[0]):
        xs = np.where(keep[y])[0]
        if len(xs) < 4:
            continue
        for x in np.where(~keep[y])[0]:
            out[y, x] = column[y, int(xs[np.argmin(np.abs(xs - x))])]
    return out


def inset_silhouette(column, margin=2):
    """Drop the photographed outline ticks. Those ticks printed saw teeth on the mesh."""
    out = column.copy()
    height, width = out.shape[:2]
    if width < margin * 4 + 8:
        return out
    for y in range(height):
        row = out[y]
        bloom = bloom_pixel(row[None, :, :])[0]
        if float(bloom.mean()) > 0.08:
            continue
        for k in range(margin):
            out[y, k] = row[min(width - 1, margin + 1)]
            out[y, width - 1 - k] = row[max(0, width - 2 - margin)]
    return out


def repair_crown(column):
    """Seat the bloom on the ribbed dome.

    Rock beside the petals printed a brown rim. A dark shelf under the bloom
    read as a flat lid. Petals stay. Everything else on the crown becomes the
    photographed flesh from the first ribbed row.
    """
    out = column.copy()
    height, width = out.shape[:2]
    salmon = bloom_pixel(out) | (
        (out[:, :, 0] > 132)
        & (out[:, :, 0] > out[:, :, 1] + 36)
        & (out[:, :, 0] > out[:, :, 2] + 28)
        & (out[:, :, 1] > 58)
        & (out[:, :, 2] > 36)
    )
    flesh = (
        ((out[:, :, 0] - out[:, :, 1]) < 24.0)
        & (out[:, :, 1] > out[:, :, 2] + 6.0)
        & (out[:, :, 1] > 34.0)
        & (luma_of(out) > 36.0)
        & ~salmon
    )
    donor = None
    for y in range(height):
        if float(flesh[y].mean()) > 0.48 and float(salmon[y].mean()) < 0.20:
            donor = y
            break
    if donor is None or donor < 2:
        return out
    for y in range(donor):
        for x in range(width):
            if salmon[y, x]:
                continue
            if flesh[y, x] and float(luma_of(out[y:y + 1, x:x + 1])[0, 0]) > 42.0:
                continue
            src_y, src_x = donor, x
            if not flesh[donor, x]:
                found = None
                for yy in range(donor, min(height, donor + 10)):
                    if flesh[yy, x]:
                        found = (yy, x)
                        break
                if found is None:
                    xs = np.where(flesh[donor])[0]
                    if len(xs) == 0:
                        continue
                    found = (donor, int(xs[np.argmin(np.abs(xs - x))]))
                src_y, src_x = found
            out[y, x] = column[src_y, src_x]
    return out


def seat_crown(column):
    """Replace rock beside the bloom with the olive shoulder. Donor rows waved the crown."""
    out = column.copy()
    height, width = out.shape[:2]
    crown = max(16, height // 6)
    for y in range(min(crown, height)):
        row = out[y]
        bloom = bloom_pixel(row[None, :, :])[0] | (
            (row[:, 0] > 120) & (row[:, 0] > row[:, 1] + 16) & (row[:, 0] > row[:, 2] + 18) & (row[:, 1] > 42)
        )
        olive = arm_flesh(row[None, :, :])[0] & ~bloom
        xs = np.where(olive)[0]
        if len(xs) < 3:
            continue
        for x in range(width):
            if bloom[x]:
                continue
            pixel = row[x]
            # Vista flesh is warmer than green. A red-green gap of 2 treated ribs as rock.
            rock = (pixel[0] > pixel[1] + 28) or (pixel[1] < 36)
            if olive[x] and not rock:
                continue
            nearest = int(xs[np.argmin(np.abs(xs - x))])
            out[y, x] = row[nearest]
    return out


def keep_face(vista, box, rg_max, arm=False, ledge=False):
    """Keep the photographed trunk. Tracking, lifts and margin copies smeared the ribs into a tube."""
    x0, y0, x1, y1 = box
    column = vista[y0:y1, x0:x1].astype(np.float32)
    # Rock above the flower is not the crown. Stop on the photographed bloom or the ribbed dome.
    # The bloom test looks down the column, so a single top row cannot see the olive under the petals.
    while column.shape[0] > 16:
        keep, bloom = photo_keep(column)
        if float(keep[0].mean()) > 0.18 or float(bloom[0].mean()) > 0.08:
            break
        column = column[1:]
    # The back trunk sits under a tan ledge that the bloom test mistakes for petals.
    if ledge:
        while column.shape[0] > 16:
            keep, bloom = photo_keep(column)
            # Stop on the dome or the pink bloom. The extra slice had cut the flower off.
            if float(keep[0].mean()) > 0.16 or float(bloom[0].mean()) > 0.08:
                break
            column = column[1:]
    body = column[column.shape[0] // 5: max(column.shape[0] // 5 + 8, (4 * column.shape[0]) // 5)]
    gap = (body[:, :, 0] - body[:, :, 1]).mean(axis=0)
    good = gap < rg_max
    best = (0, 0)
    run = None
    for i, ok in enumerate(list(good) + [False]):
        if ok and run is None:
            run = i
        elif not ok and run is not None:
            if i - run > best[1] - best[0]:
                best = (run, i)
            run = None
    if best[1] - best[0] >= 10:
        column = column[:, best[0]:best[1]]
    if arm and column.shape[0] > 28:
        centres = []
        for y in range(column.shape[0]):
            row = column[y]
            hit = ((row[:, 0] - row[:, 1]) < rg_max) & (row[:, 1] > 32)
            xs = np.where(hit)[0]
            centres.append(float(xs.mean()) if len(xs) > 4 else np.nan)
        mid = [c for c in centres[len(centres) // 3: (2 * len(centres)) // 3] if np.isfinite(c)]
        base = float(np.median(mid)) if mid else column.shape[1] * 0.5
        end = column.shape[0]
        while end > 20 and np.isfinite(centres[end - 1]) and abs(centres[end - 1] - base) > 3.6:
            end -= 1
        column = column[:end]
        # Stand the photographed ribs up. The curved arm otherwise smears into a tube.
        column = straighten_arm(column)
    column = keep_round_crown(column)
    # Only the rock beside the flesh. Interior ribs and spine ticks stay photographed.
    out = column.copy()
    bloom = (
        (column[:, :, 0] > 145)
        & (column[:, :, 0] > column[:, :, 1] + 36)
        & (column[:, :, 0] > column[:, :, 2] + 40)
        & (column[:, :, 2] > 62)
        & (column[:, :, 1] > 70)
    )
    rock = ((column[:, :, 0] - column[:, :, 1]) > rg_max + 3) & ~bloom
    olive = ~rock & ~bloom
    for y in range(column.shape[0]):
        xs = np.where(olive[y])[0]
        if len(xs) < 3:
            xs = np.where(~rock[y] & ~bloom[y])[0]
        if len(xs) < 3:
            continue
        for x in np.where(rock[y])[0]:
            # Stay on this column when the dome is under the rock. Sideways bloom printed a lid.
            source = None
            for yy in range(y + 1, column.shape[0]):
                if olive[yy, x]:
                    source = column[yy, x]
                    break
            if source is None:
                source = column[y, int(xs[np.argmin(np.abs(xs - x))])]
            out[y, x] = source
    print(
        "face" if not arm else "arm", box,
        "native", out.shape[1], "x", out.shape[0],
        "median", round(float(np.median(luma_of(out))), 2),
    )
    return out


def prepare_arm(vista, box):
    """Keep the photographed arm face. Tracking and a second scale smeared the ribs into a tube."""
    x0, y0, x1, y1 = box
    column = vista[y0:y1, x0:x1].astype(np.float32)
    column = trim_elbow(column)
    # Rock above the flower is not part of the crown. Stop on the bloom or the olive dome.
    def flower_row(row):
        return bloom_pixel(row)[0] | (
            (row[0, :, 0] > 112)
            & (row[0, :, 0] > row[0, :, 1] + 14)
            & (row[0, :, 0] > row[0, :, 2] + 16)
            & (row[0, :, 1] > 36)
        )

    while column.shape[0] > 16:
        row = column[0:1]
        if float(stem_pixel(row).mean()) > 0.16 or float(flower_row(row).mean()) > 0.03:
            break
        column = column[1:]
    out = column.copy()
    # Olive flesh only. Tan rock passed the loose stem test and stayed as a brown margin.
    olive = (
        (column[:, :, 1] + 6 >= column[:, :, 0])
        & (column[:, :, 1] > column[:, :, 2] + 6)
        & (column[:, :, 1] > 28)
        & (luma_of(column) > 26)
        & (luma_of(column) < 190)
    )
    keep = olive | bloom_pixel(column) | (
        (column[:, :, 0] > 112)
        & (column[:, :, 0] > column[:, :, 1] + 14)
        & (column[:, :, 0] > column[:, :, 2] + 16)
        & (column[:, :, 1] > 36)
    )
    for y in range(column.shape[0]):
        xs = np.where(keep[y])[0]
        if len(xs) < 4:
            continue
        left, right = int(xs[0]), int(xs[-1])
        for x in range(column.shape[1]):
            if keep[y, x]:
                continue
            pixel = column[y, x]
            inside = left < x < right
            groove = inside and pixel[1] + 8 >= pixel[0] and pixel[1] > 28
            if groove:
                continue
            nearest = int(xs[np.argmin(np.abs(xs - x))])
            out[y, x] = column[y, nearest]
    # Sunlit saguaro flesh is warm, so green-over-red misses it. Rock beside the arm is much redder than green.
    body = out[out.shape[0] // 4: max(out.shape[0] // 4 + 8, (3 * out.shape[0]) // 4)].astype(np.float32)
    warm = (body[:, :, 0] - body[:, :, 1]) < 30
    lit = body[:, :, 1] > 40
    score = (warm & lit).mean(axis=0)
    good = score > 0.45
    best = (0, 0)
    run = None
    for i, ok in enumerate(list(good) + [False]):
        if ok and run is None:
            run = i
        elif not ok and run is not None:
            if i - run > best[1] - best[0]:
                best = (run, i)
            run = None
    if best[1] - best[0] >= 12:
        out = out[:, best[0]:best[1]]
    print(
        "arm", box,
        "native", out.shape[1], "x", out.shape[0],
        "stem", round(float(stem_pixel(out).mean()), 3),
        "bloom", round(float(bloom_pixel(out).mean()), 3),
        "median", round(float(np.median(luma_of(out))), 2),
    )
    return out


def heal_crown_lid(column):
    """Replace the dark band under the bloom. That row read as a flat lid and a brown rim."""
    out = column.copy()
    height, width = out.shape[:2]
    flower = bloom_pixel(out) | (
        (out[:, :, 0] > 128)
        & (out[:, :, 0] > out[:, :, 1] + 18)
        & (out[:, :, 0] > out[:, :, 2] + 22)
        & (out[:, :, 1] > 48)
    )
    rows = np.where(flower.mean(axis=1) > 0.04)[0]
    if len(rows) == 0:
        return out
    bloom_end = int(rows[-1])
    donor = None
    for y in range(min(height - 1, bloom_end + 4), min(height, bloom_end + 28)):
        olive = stem_pixel(out[y:y + 1])[0] & ~flower[y]
        if float(olive.mean()) > 0.45:
            donor = out[y].copy()
            break
    if donor is None:
        return out
    # The shadowed shoulder under the flower. Olive ribs continue; a dark row does not.
    for y in range(bloom_end + 1, min(height, bloom_end + 14)):
        luma = luma_of(out[y:y + 1])[0]
        warm = out[y, :, 0] - out[y, :, 1]
        lid = (luma < 62) | ((warm > 10) & (out[y, :, 1] < 78) & ~flower[y])
        if float(lid.mean()) < 0.18:
            continue
        for x in range(width):
            if flower[y, x] or not lid[x]:
                continue
            out[y, x] = donor[x]
    # Brown rim beside the crown. A cylinder samples that margin as an outline.
    top = max(0, int(rows[0]) - 2)
    for y in range(top, min(height, bloom_end + 10)):
        xs = np.where(stem_pixel(out[y:y + 1])[0] | flower[y])[0]
        if len(xs) < 3:
            continue
        for x in range(width):
            if flower[y, x]:
                continue
            pixel = out[y, x]
            brown = pixel[0] > pixel[1] + 8 and pixel[0] > pixel[2] + 6 and pixel[1] < 120
            if not brown and xs[0] <= x <= xs[-1]:
                continue
            if brown or x < xs[0] or x > xs[-1]:
                nearest = int(xs[np.argmin(np.abs(xs - x))])
                if flower[y, nearest]:
                    olive = xs[~flower[y, xs]] if np.any(~flower[y, xs]) else xs
                    nearest = int(olive[np.argmin(np.abs(olive - x))])
                out[y, x] = out[y, nearest]
    return out


def extract_column(vista, box, arm=False):
    x0, y0, x1, y1 = box
    column = vista[y0:y1, x0:x1].astype(np.float32)
    # Arms stop before the bend. The short upright face still leans, and a fixed slice sheared the ribs.
    if arm:
        column = trim_elbow(column)
    # Straighten the photographed lean. Stretching crown rows into a lid happened later, not here.
    column = track_face(column)
    column = seat_photographed_crown(column)
    column = seat_crown_shoulders(column)
    column = clear_margins(column)
    print(
        "face", box,
        "native", column.shape[1], "x", column.shape[0],
        "stem", round(float(stem_pixel(column).mean()), 3),
        "bloom", round(float(bloom_pixel(column).mean()), 3),
        "median", round(float(np.median(luma_of(column))), 2),
    )
    return column


def rock_pixel(face):
    """Tan rock, sky and the dark gap beside a crown. Olive flesh stays out."""
    r, g, b = face[:, :, 0], face[:, :, 1], face[:, :, 2]
    luma = luma_of(face)
    # Rock is tan and low in green. Warm crown flesh keeps a wider green-blue gap.
    tan = (r > g + 22) & (r > b + 22) & (g < b + 20) & (g < 145)
    sky = (b > g + 6) & (luma > 60)
    return tan | sky | (luma < 26)


def dome_pixel(face):
    """Crown flesh, including the shaded dome that fails the olive stem test."""
    r, g, b = face[:, :, 0], face[:, :, 1], face[:, :, 2]
    luma = luma_of(face)
    warm = (g > b + 8) & (g + 8 >= r) & (r < g + 22) & (g > 40) & (luma > 32) & (luma < 185)
    return (stem_pixel(face) | warm) & ~rock_pixel(face)


def fill_edge_flesh(column):
    """Keep photographed ribs, bloom and crown. Fill only the rock beside them.

    Stretching a crown row printed a pink lid. Spreading the bloom squared the
    flower. The dome mesh already rounds the silhouette, so the face keeps the
    photographed width and only the side rock is replaced with nearby flesh.
    """
    bloom = bloom_pixel(column)
    dome = dome_pixel(column)
    flesh = flesh_pixel(column)
    height = column.shape[0]
    bloom_rows = np.where((bloom.mean(axis=1) > 0.03) | (bloom.sum(axis=1) >= 3))[0]
    top = int(bloom_rows[0]) if len(bloom_rows) else 0
    column = column[top:]
    bloom = bloom_pixel(column)
    dome = dome_pixel(column)
    flesh = flesh_pixel(column)
    bot = column.shape[0] - 1
    while bot > 18 and float(flesh[bot].mean()) < 0.36:
        bot -= 1
    column = column[: bot + 1]
    bloom = bloom_pixel(column)
    dome = dome_pixel(column)
    flesh = flesh_pixel(column)
    stem = stem_pixel(column)
    height, width = column.shape[:2]
    # Warm crown flesh fails the olive stem test. Dropping those rows copied one
    # bloom row down the cap and printed a flat lid.
    r, g, b = column[:, :, 0], column[:, :, 1], column[:, :, 2]
    luma = luma_of(column)
    crown_flesh = (luma > 36) & (luma < 210) & (g > 40) & (b < 150) & (r < g + 78) & (g + 18 >= b) & ~((b > g + 6) & (luma > 80))
    keep = bloom | dome | flesh | stem | crown_flesh
    out = column.copy()
    last_good = None
    for y in range(height):
        xs = np.where(keep[y])[0]
        if len(xs) < 3:
            continue
        left, right = int(xs[0]), int(xs[-1])
        # Copy the photographed edge outward. A horizontal stretch flattened the crown.
        out[y, :left] = column[y, left]
        out[y, right + 1:] = column[y, right]
        rock = rock_pixel(column[y:y + 1])[0]
        for x in range(left, right + 1):
            if rock[x] and not bloom[y, x]:
                nearest = int(xs[np.argmin(np.abs(xs - x))])
                out[y, x] = column[y, nearest]
        # Darken only the outer margin so the dome turns away without smearing ribs.
        for x in range(width):
            if left <= x <= right:
                continue
            rim = abs((x / max(1, width - 1)) - 0.5) * 2.0
            out[y, x] = out[y, x] * (0.86 + 0.12 * (1.0 - rim))
        last_good = out[y].copy()
    # Crown rows keep the photographed dome. Spreading one flower row across the
    # face printed a flat pink lid, and rock beside the dome read as a brown rim.
    crown_rows = max(8, height // 8)
    for y in range(crown_rows):
        # A varied row can still be rock beside the dome. Only bloom and olive stay.
        bloom_row = bloom_pixel(out[y:y + 1])[0]
        olive_row = (stem_pixel(out[y:y + 1])[0] | dome_pixel(out[y:y + 1])[0]) & (out[y, :, 1] + 4 >= out[y, :, 0])
        if float((bloom_row | olive_row).mean()) > 0.62 and float(column[y].std(axis=0).mean()) > 12.0:
            out[y] = column[y]
            # Tan margin beside the photographed dome reads as a brown rim on the mesh.
            xs = np.where(bloom_row | olive_row)[0]
            if len(xs) >= 3:
                for x in range(width):
                    if bloom_row[x] or olive_row[x]:
                        continue
                    nearest = int(xs[np.argmin(np.abs(xs - x))])
                    out[y, x] = out[y, nearest]
            continue
        # Keep the photographed crown row. Copying one flower pixel across the
        # face printed a flat lid, and stretching the dome squared the rounded tip.
        bloom_row = bloom_pixel(column[y:y + 1])[0]
        flesh_row = flesh_pixel(column[y:y + 1])[0] | stem_pixel(column[y:y + 1])[0] | dome_pixel(column[y:y + 1])[0]
        olive = flesh_row & (column[y, :, 1] + 8 >= column[y, :, 0])
        row_keep = bloom_row | olive
        xs = np.where(row_keep)[0]
        if len(xs) < 3:
            continue
        out[y] = column[y]
        left, right = int(xs[0]), int(xs[-1])
        for x in range(width):
            if row_keep[x]:
                continue
            # Only the margin beside the dome. Interior grooves stay photographed.
            if left < x < right and not rock_pixel(column[y:y + 1])[0][x]:
                continue
            nearest = int(xs[np.argmin(np.abs(xs - x))])
            out[y, x] = column[y, nearest]
            rim = abs((x / max(1, width - 1)) - 0.5) * 2.0
            out[y, x] = out[y, x] * (0.90 + 0.08 * (1.0 - rim))
    if last_good is None:
        return out
    # Empty rows borrow the nearest photographed row. They are not stretched open.
    carry = last_good
    for y in range(height - 1, -1, -1):
        if int(keep[y].sum()) >= 3:
            carry = out[y].copy()
        else:
            out[y] = carry
    carry = out[0].copy()
    for y in range(height):
        if int(keep[y].sum()) >= 3:
            carry = out[y].copy()
        elif float(np.abs(out[y] - carry).mean()) > 1:
            out[y] = carry
    return out


def resize_rgb(face, width, height):
    image = Image.fromarray(np.clip(face, 0, 255).astype(np.uint8), "RGB")
    scaled = image.resize((max(2, width), max(2, height)), Image.Resampling.LANCZOS)
    # Light sharpen only. A hard mask turned photographed areoles into dashes.
    sharp = scaled.filter(ImageFilter.UnsharpMask(radius=0.6, percent=40, threshold=2))
    return np.array(sharp).astype(np.float32)


def rib_samples(column, count=48):
    """Normalised rib light across the photographed face. Used by the stem flute."""
    luma = luma_of(column)
    band = luma[int(luma.shape[0] * 0.22):int(luma.shape[0] * 0.78)]
    profile = band.mean(axis=0)
    xs = np.linspace(0, max(len(profile) - 1, 1), count)
    sampled = np.interp(xs, np.arange(len(profile)), profile)
    centred = sampled - float(sampled.mean())
    scale = max(float(np.max(np.abs(centred))), 1e-3)
    return [round(float(v / scale), 3) for v in centred]


def drop_margin(column):
    """Cut columns that are mostly rock. A tan rim printed a stripe down the stem."""
    mask = flesh_pixel(column)
    rock = rock_pixel(column)
    if mask.shape[1] < 40:
        # Short arm faces are narrow. Drop the rock rim, and keep the ribs.
        # A 12-column floor left the tan flank when the photographed arm was thin.
        keep = (rock.mean(axis=0) < 0.34) & (mask.mean(axis=0) > 0.38)
        xs = np.where(keep)[0]
        if len(xs) < 8:
            return column
        return column[:, int(xs[0]):int(xs[-1]) + 1]
    # A flank that is only half flesh still carried rock onto the cylinder.
    # Shaded flank still belongs to the face. A high flesh cut dropped outer ribs.
    keep = (mask.mean(axis=0) > 0.58) & (rock.mean(axis=0) < 0.22)
    xs = np.where(keep)[0]
    if len(xs) < 12:
        return column
    return column[:, int(xs[0]):int(xs[-1]) + 1]


def flesh_bleed(column):
    """Extend edge flesh across the rock margin. A cylinder must not sample the background."""
    out = column.copy()
    r, g, b = column[:, :, 0], column[:, :, 1], column[:, :, 2]
    # Pink bloom only. Tan rock is not a flower and must not seed the flesh fill.
    flower = (r > 140) & (r > g + 28) & (b > 70) & (r > b)
    mask = flesh_pixel(column) | flower
    for y in range(column.shape[0]):
        xs = np.where(mask[y])[0]
        if len(xs) < 4:
            continue
        out[y, : xs[0]] = column[y, xs[0]]
        out[y, xs[-1] + 1 :] = column[y, xs[-1]]
        # Only sky and rock inside the span. Photographed grooves are darker flesh
        # and rewriting them smeared the ribs into vertical bands.
        for x in range(xs[0], xs[-1] + 1):
            pr, pg, pb = out[y, x]
            # Pink bloom stays. Copying flesh over it erased the photographed crown.
            if pr > 128 and pr > pg + 22 and pb > 60 and pr > pb:
                continue
            rock = (pr > pg + 8 and pr > pb + 6) or (pb > pg + 4) or (pg < 22)
            if rock:
                nearest = xs[np.argmin(np.abs(xs - x))]
                out[y, x] = column[y, nearest]
    return out


def spread_crown(column):
    """Stretch a narrow photographed crown across the stem width.

    Copying the edge pixel sideways smeared the dome into horizontal bands.
    """
    out = column.copy()
    height, width = column.shape[:2]
    top = max(8, int(height * 0.16))
    mask = stem_pixel(column) | (
        (column[:, :, 0] > 128) & (column[:, :, 0] > column[:, :, 1] + 22) & (column[:, :, 2] > 60)
    )
    for y in range(top):
        xs = np.where(mask[y])[0]
        if len(xs) < 8:
            continue
        left, right = int(xs[0]), int(xs[-1])
        span = right - left + 1
        if span >= width - 2 or span < 8:
            continue
        src = column[y, left:right + 1]
        sample = np.linspace(0, span - 1, width)
        for c in range(3):
            out[y, :, c] = np.interp(sample, np.arange(span), src[:, c])
    return out


def ridge_us(column, u0, u1):
    """Ridge centres in atlas U, from the photographed rib light of this trunk."""
    luma = luma_of(column)
    band = luma[int(luma.shape[0] * 0.16):int(luma.shape[0] * 0.84)]
    profile = band.mean(axis=0)
    smooth = profile.copy()
    if smooth.shape[0] >= 5:
        smooth[2:-2] = (
            profile[:-4] * 0.10 + profile[1:-3] * 0.20 + profile[2:-2] * 0.40
            + profile[3:-1] * 0.20 + profile[4:] * 0.10
        )
    peaks = []
    min_gap = max(3, column.shape[1] // 12)
    floor = float(np.median(smooth)) - 2.0
    for x in range(1, len(smooth) - 1):
        if smooth[x] >= smooth[x - 1] and smooth[x] > smooth[x + 1] and smooth[x] >= floor:
            left = smooth[max(0, x - 4):x].min()
            right = smooth[x + 1:min(len(smooth), x + 5)].min()
            # Soft photographed crests. A hard prominence kept only two ridges.
            if smooth[x] - max(left, right) < 0.7 and smooth[x] - min(left, right) < 1.8:
                continue
            if peaks and x - peaks[-1] < min_gap:
                if smooth[x] > smooth[peaks[-1]]:
                    peaks[-1] = x
                continue
            peaks.append(x)
    width = max(1, column.shape[1] - 1)
    us = [u0 + (x / width) * (u1 - u0) for x in peaks]
    return [round(float(u), 4) for u in us]


def settle_crown(column):
    """Keep the photographed flower in the crown centre. Rock beside it reads as a brown lid.

    A full-width pink row printed a flat cap. The dome mesh rounds the tip, so the
    face only needs olive shoulders and the flower where the photo put it.
    """
    out = column.copy()
    height, width = out.shape[:2]
    crown = max(12, height // 7)
    donor = None
    for y in range(crown, min(height, crown + 20)):
        olive = (stem_pixel(out[y:y + 1])[0] | dome_pixel(out[y:y + 1])[0]) & (out[y, :, 1] + 6 >= out[y, :, 0])
        if float(olive.mean()) > 0.55:
            donor = out[y].copy()
            break
    if donor is None:
        return out
    for y in range(min(crown, height)):
        bloom = bloom_pixel(out[y:y + 1])[0]
        flower = (out[y, :, 0] > 128) & (out[y, :, 0] > out[y, :, 1] + 18) & (out[y, :, 0] > out[y, :, 2] + 16)
        olive = (stem_pixel(out[y:y + 1])[0] | dome_pixel(out[y:y + 1])[0] | flesh_pixel(out[y:y + 1])[0])
        olive = olive & ~bloom & ~flower & (out[y, :, 1] + 4 >= out[y, :, 0])
        xs = np.where(olive)[0]
        for x in range(width):
            if bloom[x] or flower[x] or olive[x]:
                continue
            if len(xs) >= 2:
                nearest = int(xs[np.argmin(np.abs(xs - x))])
                out[y, x] = out[y, nearest]
            else:
                out[y, x] = donor[x]
    return out


def scale_uniform(face, factor):
    """Scale width and height together. A vertical-only stretch turned spine dots into dashes."""
    if abs(factor - 1.0) < 0.02:
        return face
    height = max(2, int(round(face.shape[0] * factor)))
    width = max(2, int(round(face.shape[1] * factor)))
    return resize_rgb(face, width, height)


def clear_crown_rim(column):
    """Olive shoulders around the bloom. Brown rock beside the dome printed a lid rim."""
    out = column.copy()
    height, width = out.shape[:2]
    flower = bloom_pixel(out) | (
        (out[:, :, 0] > 128)
        & (out[:, :, 0] > out[:, :, 1] + 16)
        & (out[:, :, 0] > out[:, :, 2] + 18)
        & (out[:, :, 1] > 46)
    )
    crown = max(22, height // 4)
    donor = None
    for y in range(crown, min(height, crown + 20)):
        olive = stem_pixel(out[y:y + 1])[0] & ~flower[y]
        if float(olive.mean()) > 0.42:
            donor = out[y].copy()
            break
    for y in range(min(crown, height)):
        olive = (stem_pixel(out[y:y + 1])[0] | flesh_pixel(out[y:y + 1])[0]) & ~flower[y]
        xs = np.where(olive)[0]
        for x in range(width):
            if flower[y, x]:
                continue
            pixel = out[y, x]
            brown = (
                (pixel[0] > pixel[1] + 2 and pixel[1] < 158)
                or (pixel[0] > pixel[1] + 8)
                or (pixel[0] > pixel[2] + 16 and pixel[1] + 2 < pixel[0])
            )
            if olive[x] and not brown:
                continue
            if len(xs) >= 3:
                nearest = int(xs[np.argmin(np.abs(xs - x))])
                out[y, x] = out[y, nearest]
            elif donor is not None:
                out[y, x] = donor[min(x, donor.shape[0] - 1)]
            rim = abs((x / max(1, width - 1)) - 0.5) * 2.0
            out[y, x] = out[y, x] * (0.92 + 0.06 * (1.0 - rim))
    return out


def clear_saved_crown(atlas, ranges):
    """Olive crown shoulders. Brown rock beside the bloom printed a lid rim."""
    out = atlas.copy()
    top = max(28, out.shape[0] // 16)
    for a, b in ranges:
        x0 = int(round(a * 3))
        x1 = int(round(b * 3))
        band = out[:top, x0:x1, :3]
        r, g, bch = band[:, :, 0], band[:, :, 1], band[:, :, 2]
        # Petals are pink. A looser red gate kept the brown lid and called it a flower.
        salmon = (r > 128) & (r > g + 28) & (r > bch + 22) & (g > 46) & (bch > 58)
        brown = (~salmon) & (r > g + 8) & (g < 156) & (r > bch + 6)
        donor = out[top:top + 22, x0:x1, :3]
        donor_luma = luma_of(donor)
        olive = (donor[:, :, 1] + 8 >= donor[:, :, 0]) & (donor_luma > 36) & (donor_luma < 120)
        for y in range(top):
            xs = np.where(olive.any(axis=0))[0]
            for x in range(x1 - x0):
                if not brown[y, x]:
                    continue
                if olive[:, x].any():
                    rows = np.where(olive[:, x])[0]
                    band[y, x] = donor[int(rows[len(rows) // 2]), x]
                elif len(xs):
                    nearest = int(xs[np.argmin(np.abs(xs - x))])
                    rows = np.where(olive[:, nearest])[0]
                    band[y, x] = donor[int(rows[len(rows) // 2]), nearest]
        out[:top, x0:x1, :3] = band
    return out


def round_saved_crown(atlas, ranges):
    """Olive dome with a small bloom. A gray lid and brown rim are not a saguaro tip."""
    out = atlas.copy()
    height = out.shape[0]
    for index, (a, b) in enumerate(ranges):
        x0 = int(round(a * 3))
        x1 = int(round(b * 3))
        col = out[:, x0:x1, :3].copy()
        width = col.shape[1]
        # Arm lids sit under the bloom. Clean deeper than the trunk tip.
        top = max(48, height // (8 if index in (1, 2) else 11))
        luma = luma_of(col)
        petal = (
            (col[:, :, 0] > 112)
            & (col[:, :, 0] > col[:, :, 1] + 18)
            & (col[:, :, 0] > col[:, :, 2] + 14)
            & (col[:, :, 1] > 36)
            & (col[:, :, 2] > 40)
        )
        head = petal[: max(8, top // 2)]
        if head.any():
            ys, xs = np.where(head)
            cx = float(np.median(xs))
            cy = float(np.median(ys))
        elif petal[:top].any():
            ys, xs = np.where(petal[:top])
            cx = float(np.median(xs))
            cy = float(np.median(ys))
        else:
            cx = (width - 1) * 0.5
            cy = top * 0.22
        # Photographed petals stay inside a small oval. A wide bar read as a flat lid.
        rx = width * (0.11 if index in (1, 2) else 0.18)
        ry = top * (0.20 if index in (1, 2) else 0.24)
        donor_y0 = min(height - 2, top + 1)
        donor_y1 = min(height, donor_y0 + 26)
        donor = col[donor_y0:donor_y1]
        donor_luma = luma_of(donor)
        # Gray lids have green close to red and blue. Olive flesh keeps a wider green-blue gap.
        olive = (
            (donor[:, :, 1] + 4 >= donor[:, :, 0])
            & (donor[:, :, 1] > donor[:, :, 2] + 16)
            & (donor_luma > 32)
            & (donor_luma < 120)
        )
        fallback = donor[olive].mean(0) if olive.any() else np.array([64.0, 70.0, 38.0], np.float32)
        donors = np.repeat(fallback[None, :], width, axis=0)
        for x in range(width):
            if olive[:, x].any():
                rows = np.where(olive[:, x])[0]
                donors[x] = donor[int(rows[len(rows) // 2]), x]
        for y in range(top):
            for x in range(width):
                pr, pg, pb = float(col[y, x, 0]), float(col[y, x, 1]), float(col[y, x, 2])
                is_petal = pr > 112 and pr > pg + 18 and pr > pb + 14 and pg > 36 and pb > 40
                oval = ((x - cx) / max(rx, 1.0)) ** 2 + ((y - cy) / max(ry, 1.0)) ** 2
                flesh = pg + 4 >= pr and pg > pb + 16 and 30 < float(luma[y, x]) < 124
                # Dark pits inside the bloom read as holes in the lid. Keep only lit petals.
                if is_petal and oval <= 1.0 and float(luma[y, x]) > 72:
                    if oval > 0.68:
                        mix = (oval - 0.68) / 0.32
                        col[y, x] = np.clip(col[y, x] * (1.0 - 0.62 * mix) + donors[x] * (0.62 * mix), 0, 255)
                    continue
                # Lower crown keeps photographed ribs once the lid band is past.
                if flesh and not is_petal and y >= int(top * 0.58):
                    continue
                rim = min(1.0, abs(x - cx) / max(1.0, width * 0.48))
                # Same-column donor keeps the rib. A flat fill printed a smooth cap.
                shade = 0.96 - 0.14 * rim * rim - 0.04 * (1.0 - y / max(1, top - 1))
                col[y, x] = np.clip(donors[x] * shade, 0, 255)
        out[:, x0:x1, :3] = col
    return out


def seat_arm_faces(atlas, ranges, v_spans):
    """Seat the photographed arm face near the vista flesh. Bright ridges read as lime."""
    out = atlas.copy()
    for index, ((a, b), (v0, _v1)) in enumerate(zip(ranges[1:3], v_spans[1:3])):
        x0 = int(round(a * 3))
        x1 = int(round(b * 3))
        y1 = min(out.shape[0], int(round((1.0 - float(v0)) * out.shape[0])) + 4)
        face = out[:y1, x0:x1, :3]
        bloom = (face[:, :, 0] > 128) & (face[:, :, 0] > face[:, :, 1] + 24) & (face[:, :, 0] > face[:, :, 2] + 20) & (face[:, :, 2] > 48)
        flesh = ~bloom
        if not flesh.any():
            continue
        luma = luma_of(face)
        # The camera face is the ribbed span. The dark flank pulled the median down and left lime ridges.
        ribbed = flesh.copy()
        if index == 0:
            ribbed[:, : max(1, face.shape[1] // 12)] = False
            ribbed[:, int(face.shape[1] * 0.62):] = False
        else:
            ribbed[:, : max(1, face.shape[1] // 16)] = False
            ribbed[:, int(face.shape[1] * 0.92):] = False
        sample = ribbed if ribbed.any() else flesh
        med = max(float(np.median(luma[sample])), 1.0)
        held = face[bloom].copy() if bloom.any() else None
        face *= 67.3 / med
        # Keep the photographed grooves. A second hard contrast reprinted lime ribs.
        mid = float(np.median(luma_of(np.clip(face, 0, 255))[sample]))
        face[flesh] = np.clip(mid + (face[flesh] - mid) * 1.14, 0, 255)
        if held is not None:
            face[bloom] = held
        # Seat again after the mild contrast. The bright ridges otherwise stay above 67.
        luma = luma_of(np.clip(face, 0, 255))
        med = max(float(np.median(luma[sample])), 1.0)
        face[flesh] *= 67.3 / med
        # Vista ridges are dusty, not lime. Keep the groove, pull the highlight back.
        luma = luma_of(np.clip(face, 0, 255))
        # Pale areole ticks stay pale. Pulling them with the lime ridges hid the spines.
        tick = sample & (luma > 74.0) & (np.abs(face[:, :, 0] - face[:, :, 1]) < 24.0) & (face[:, :, 1] > face[:, :, 2] + 2.0)
        hot = sample & (luma > 92.0) & ~tick
        if hot.any():
            face[hot] = 78.0 + (face[hot] - 78.0) * 0.42
        luma = luma_of(np.clip(face, 0, 255))
        med = max(float(np.median(luma[sample])), 1.0)
        face[flesh] *= 67.3 / med
        out[:y1, x0:x1, :3] = np.clip(face, 0, 255)
        print("arm face seat", round(a, 4), "median", round(float(np.median(luma_of(out[:y1, x0:x1, :3])[sample])), 2))
    return out


def carry_arm_ribs(atlas, ranges):
    """Copy the photographed arm ribs across a flat flank.

    A side fill left half the arm column smooth, and the camera face read as a tube.
    """
    out = atlas.copy()
    height = out.shape[0]
    for index, (a, b) in enumerate(ranges[1:3], start=1):
        x0 = int(round(a * 3))
        x1 = int(round(b * 3))
        face = out[:, x0:x1, :3]
        luma = luma_of(face)
        # Photographed arm rows sit at the top. The repeated foot is not the face.
        y1 = max(24, height // 4)
        mean = luma[:y1].mean(axis=0)
        energy = np.abs(np.diff(mean, prepend=mean[0]))
        if energy.size >= 5:
            smooth = energy.copy()
            smooth[2:-2] = (energy[:-4] + energy[1:-3] + energy[2:-2] + energy[3:-1] + energy[4:]) / 5.0
            energy = smooth
        floor = max(1.1, float(np.median(energy)) * 0.72)
        ribbed = energy >= floor
        best = (0, 0)
        start = 0
        while start < len(ribbed):
            if not ribbed[start]:
                start += 1
                continue
            end = start
            while end < len(ribbed) and ribbed[end]:
                end += 1
            if end - start > best[1] - best[0]:
                best = (start, end)
            start = end
        left, right = best
        if right - left < max(10, face.shape[1] // 3):
            continue
        if right - left >= int(face.shape[1] * 0.86):
            continue
        src = face[:, left:right]
        width = face.shape[1]
        filled = np.zeros_like(face)
        # Reflect the photographed face so the flank keeps the same rib spacing.
        cursor = 0
        flip = False
        while cursor < width:
            piece = src[:, ::-1] if flip else src
            take = min(piece.shape[1], width - cursor)
            filled[:, cursor:cursor + take] = piece[:, :take]
            cursor += take
            flip = not flip
        bloom = (face[:, :, 0] > 128) & (face[:, :, 0] > face[:, :, 1] + 16) & (face[:, :, 0] > face[:, :, 2] + 18)
        filled[bloom] = face[bloom]
        # Soften only the reflection join. A hard mirror printed a second stem.
        join = min(4, src.shape[1] // 4)
        seam = right if right < width - 2 else left
        for k in range(join):
            x = seam + k if right < width - 2 else seam - 1 - k
            if 0 <= x < width:
                t = (k + 1) / float(join + 1)
                filled[:, x] = filled[:, x] * (1.0 - t) + face[:, min(width - 1, max(0, x))] * t
        out[:, x0:x1, :3] = filled
        print("arm flank", index, "rib", left, right, "of", width)
    return out


def place_photographed(piece, height):
    """Keep the photographed face at the top of the atlas column.

    Repeating a short arm printed horizontal seams and hid the ribs. The mesh
    walks only the photographed rows, so the unused foot is a quiet continuation
    and the crown stays at V = 1.
    """
    canvas = np.zeros((height, piece.shape[1], 3), np.float32)
    take = min(height, piece.shape[0])
    canvas[:take] = piece[:take]
    if take < height:
        band = piece[max(0, take - 14):take]
        if band.shape[0] < 2:
            band = piece[-1:]
        need = height - take
        reps = int(np.ceil(need / max(1, band.shape[0])))
        foot = np.tile(band, (reps, 1, 1))[:need]
        # Soften the join. A hard repeat read as a second crown down the stem.
        canvas[take:] = foot
        blend = min(8, take, need)
        for i in range(blend):
            t = (i + 1) / float(blend + 1)
            canvas[take + i] = piece[take - 1] * (1.0 - t) + foot[i] * t
    v_base = (height - take) / float(height)
    return canvas, (round(v_base, 4), 1.0)


def main():
    vista = np.array(Image.open(VISTA).convert("RGB"))
    # Red-green gap of each photographed face. Rock beside the trunk is much redder.
    gaps = (16.0, 14.0, 24.0, 16.0)
    raws = []
    for index, box in enumerate(WINDOWS):
        if index in (1, 2):
            # Photographed arm face. A tight crop keeps the upright ribs and the round bloom.
            face = photographed_arm(vista, box)
        else:
            # Photographed trunk. A crown rewrite and a silhouette inset flattened the dome.
            face = keep_face(vista, box, gaps[index], arm=False, ledge=index == 3)
            face = seat_photo_face(face, box, arm=False)
        raws.append(face)
    # One later atlas scale. A second arm scale smeared spines before the ribs were placed.
    height = max(raw.shape[0] for raw in raws)
    scaled = []
    for index, raw in enumerate(raws):
        scaled.append(raw)
    raws = scaled
    columns = []
    v_spans = []
    for index, raw in enumerate(raws):
        canvas, span = place_photographed(raw, height)
        v_spans.append(span)
        columns.append(canvas)
    fitted = []
    bloom_masks = []
    for column in columns:
        # Shared lift puts every trunk near the trail light. Rib contrast stays.
        bloom = bloom_pixel(column)
        med = max(float(np.median(luma_of(column))), 1.0)
        scale = 67.0 / med
        lifted = column * scale
        # The crown flower keeps its photographed salmon. A full lift muddied it into a brown lid.
        if bloom.any():
            lifted[bloom] = column[bloom] * (0.78 + 0.22 * scale)
        fitted.append(np.clip(lifted, 0, 255))
        bloom_masks.append(bloom)
    rgb = np.concatenate(fitted, axis=1)
    width = rgb.shape[1]
    widths = [column.shape[1] for column in fitted]
    ranges = []
    start = 0
    for wrap_w in widths:
        ranges.append((start, start + wrap_w))
        start += wrap_w
    # Soften only the join pixels. A wide blend smeared neighbouring trunks together.
    cursor = 0
    seam = 2
    for wrap_w in widths[:-1]:
        cursor += wrap_w
        for s in range(seam):
            t = (s + 1) / (seam + 1)
            left = rgb[:, cursor - 1 - s]
            right = rgb[:, cursor + s]
            mix = left * 0.5 + right * 0.5
            rgb[:, cursor - 1 - s] = left * t + mix * (1.0 - t)
            rgb[:, cursor + s] = right * t + mix * (1.0 - t)

    # Vista trunks are olive: green sits above red. A full chroma replace washed the ribs.
    mean = rgb.reshape(-1, 3).mean(axis=0)
    target = np.array([68.0, 75.0, 41.0], np.float32)
    if mean[1] > 1:
        chroma = target / np.maximum(mean, 1.0)
        rgb *= 0.72 + 0.28 * chroma
    bloom_all = np.concatenate(bloom_masks, axis=1)
    held = rgb[bloom_all].copy() if bloom_all.any() else None
    rgb *= 67.0 / max(float(np.median(luma_of(np.clip(rgb, 0, 255)))), 1.0)
    if held is not None:
        rgb[bloom_all] = held
    rgb = np.clip(rgb, 0, 255)
    rgb = np.clip(rgb, 0, 255)
    # Photographed bloom stays. A red lift painted the crown into a flat pink lid.
    rgba = np.dstack([rgb, np.full((height, width), 255.0)])
    atlas = Image.fromarray(rgba.astype(np.uint8), "RGBA")
    # Native columns are only a few dozen pixels wide. A 2x atlas keeps the photographed ribs
    # from smearing when the stem is drawn large.
    # Nearest keeps the photographed arm ribs. LANCZOS mixed neighbouring grooves into a tube.
    atlas = atlas.resize((atlas.width * 3, atlas.height * 3), Image.Resampling.NEAREST)
    # A light unsharp restores rib contrast. A hard mask printed saw teeth on the outline.
    blur = atlas.filter(ImageFilter.GaussianBlur(radius=0.7))
    sharp = np.clip(
            np.asarray(atlas).astype(np.float32) * 1.08
            - np.asarray(blur).astype(np.float32) * 0.08,
        0,
        255,
    )
    atlas = Image.fromarray(sharp.astype(np.uint8), "RGBA")
    # Crown bloom stays the photographed salmon. The lift had browned the petals.
    pix = np.array(atlas).astype(np.float32)
    r, g, b = pix[:, :, 0], pix[:, :, 1], pix[:, :, 2]
    bloom = (r > 118) & (r > g + 16) & (r > b + 18) & (g > 46) & (b > 36)
    pix[bloom, 0] = np.clip(pix[bloom, 0] * 1.06 + 6.0, 0, 255)
    pix[bloom, 1] = np.clip(pix[bloom, 1] * 0.96, 0, 255)
    atlas = Image.fromarray(pix.astype(np.uint8), "RGBA")
    # The photographed rim carries spine tufts. Sampling that rim printed saw teeth on the outline.
    pix = np.array(atlas).astype(np.float32)
    atlas_w = pix.shape[1]
    for a, b in ranges:
        x0 = int(round(a * 3))
        x1 = int(round(b * 3))
        margin = 1
        for k in range(margin):
            t = (k + 1) / float(margin + 1)
            left = x0 + k
            right = x1 - 1 - k
            inner_l = min(x1 - 1, x0 + margin)
            inner_r = max(x0, x1 - 1 - margin)
            pix[:, left, :3] = pix[:, left, :3] * t + pix[:, inner_l, :3] * (1.0 - t)
            pix[:, right, :3] = pix[:, right, :3] * t + pix[:, inner_r, :3] * (1.0 - t)
    # Arm ribs are only a few pixels wide. Raise their contrast so the curved mesh still reads them.
    for a, b in ranges[1:3]:
        x0 = int(round(a * 3))
        x1 = int(round(b * 3))
        arm = pix[:, x0:x1, :3]
        mid = float(np.median(luma_of(arm)))
        arm[:] = np.clip(mid + (arm - mid) * 1.22, 0, 255)
        # Contrast left the arm brighter than the trunk. Seat it with the vista flesh.
        arm_med = max(float(np.median(luma_of(arm))), 1.0)
        arm[:] = np.clip(arm * (67.0 / arm_med), 0, 255)
        pix[:, x0:x1, :3] = arm
    # Trunk ribs are photographed. A mild lift keeps them readable after the vista settle.
    x0 = int(round(ranges[0][0] * 3))
    x1 = int(round(ranges[0][1] * 3))
    trunk = pix[:, x0:x1, :3]
    mid = float(np.median(luma_of(trunk)))
    trunk[:] = np.clip(mid + (trunk - mid) * 1.16, 0, 255)
    pix[:, x0:x1, :3] = trunk
    pix[:, :, :3] *= 67.0 / max(float(np.median(luma_of(np.clip(pix[:, :, :3], 0, 255)))), 1.0)
    atlas = Image.fromarray(np.clip(pix, 0, 255).astype(np.uint8), "RGBA")
    # Saved atlas stays near the vista flesh. The 3x settle had drifted under 67.
    saved = np.array(atlas).astype(np.float32)
    saved[:, :, :3] *= 67.35 / max(float(np.median(luma_of(np.clip(saved[:, :, :3], 0, 255)))), 1.0)
    atlas = Image.fromarray(np.clip(saved, 0, 255).astype(np.uint8), "RGBA")
    # Crown grooves under the bloom went nearly black and read as a lid. Keep the rib, lift the pit.
    crown = np.array(atlas).astype(np.float32)
    crown_h = max(24, crown.shape[0] // 8)
    for a, b in ranges:
        x0 = int(round(a * 3))
        x1 = int(round(b * 3))
        band = crown[:crown_h, x0:x1, :3]
        bloom = (band[:, :, 0] > 132) & (band[:, :, 0] > band[:, :, 1] + 28) & (band[:, :, 1] > 50)
        luma = luma_of(band)
        dark = (~bloom) & (luma < 64.0) & (luma > 8.0)
        lift = np.ones(luma.shape, np.float32)
        lift[dark] = np.clip(68.0 / np.maximum(luma[dark], 1.0), 1.0, 1.85)
        band *= lift[:, :, None]
        crown[:crown_h, x0:x1, :3] = np.clip(band, 0, 255)
    # The groove lift raised the saved median. Seat the atlas back near the vista flesh.
    crown[:, :, :3] *= 67.35 / max(float(np.median(luma_of(np.clip(crown[:, :, :3], 0, 255)))), 1.0)
    # Photographed crowns stay. A modeled dome and a second arm contrast printed a flat lid.
    flesh = crown[:, :, 3] > 8
    bloom = (crown[:, :, 0] > 132) & (crown[:, :, 0] > crown[:, :, 1] + 22) & (crown[:, :, 0] > crown[:, :, 2] + 24)
    sample = flesh & ~bloom
    held = crown[bloom].copy() if bloom.any() else None
    med = max(float(np.median(luma_of(np.clip(crown[:, :, :3], 0, 255))[sample])), 1.0)
    crown[:, :, :3] *= 67.3 / med
    if held is not None:
        crown[bloom] = held
    atlas = Image.fromarray(np.clip(crown, 0, 255).astype(np.uint8), "RGBA")
    # Arm ribs are only a few pixels wide. A light unsharp keeps them readable on the curved mesh.
    sharp_pix = np.array(atlas).astype(np.float32)
    blur = np.array(atlas.filter(ImageFilter.GaussianBlur(radius=0.8))).astype(np.float32)
    atlas_w = sharp_pix.shape[1]
    for i, (a, b) in enumerate(ranges):
        x0 = int(round(a * 3))
        x1 = int(round(b * 3))
        col = sharp_pix[:, x0:x1, :3]
        soft = blur[:, x0:x1, :3]
        gain = 1.55 if i in (1, 2) else 1.18
        sharp_pix[:, x0:x1, :3] = np.clip(col + (col - soft) * gain, 0, 255)
    flesh_luma = luma_of(np.clip(sharp_pix[:, :, :3], 0, 255))
    flesh = (sharp_pix[:, :, 1] + 8 >= sharp_pix[:, :, 0]) & (flesh_luma > 28) & (flesh_luma < 190)
    if flesh.any():
        sharp_pix[:, :, :3] *= 67.0 / max(float(np.median(flesh_luma[flesh])), 1.0)
    atlas = Image.fromarray(np.clip(sharp_pix, 0, 255).astype(np.uint8), "RGBA")
    # The photographed columns already carry the ribs. A hard mask printed a tube edge.
    atlas.save(OUT, optimize=True)

    rolled = [(a / width, b / width) for a, b in ranges]
    print("ranges", [(round(a, 4), round(b, 4)) for a, b in rolled])
    print("vspans", v_spans)
    names = ("front", "armL", "armR", "back")
    for name, raw, column, (a, b) in zip(names, raws, fitted, ranges):
        print(name, "ridges", ridge_us(raw, a / width, b / width), "u", round(a / width, 4), round(b / width, 4))
        # Rib light comes from the photographed rows. Padded foot rows flattened short arms.
        print(name, "rib", rib_samples(raw))
        # Only the crown. Warm rib highlights farther down tripped the bloom gate.
        crown_limit = max(10, column.shape[0] // 10)
        head = column[:crown_limit]
        salmon = (
            (head[:, :, 0] > 128)
            & (head[:, :, 0] > head[:, :, 1] + 18)
            & (head[:, :, 0] > head[:, :, 2] + 22)
            & (head[:, :, 1] > 48)
        )
        flower = bloom_pixel(head) | salmon
        bloom_rows = []
        for y in range(crown_limit):
            if float(flower[y].mean()) > 0.05 or int(flower[y].sum()) >= 3:
                bloom_rows.append(y)
            elif bloom_rows:
                break
        if bloom_rows:
            # V is 1 at the crown. Bloom is measured on the atlas column the mesh samples.
            bloom_v = 1.0 - float(bloom_rows[-1] + 1) / float(column.shape[0])
            print(name, "bloom_v", round(bloom_v, 4), "rows", int(bloom_rows[0]), int(bloom_rows[-1]), "of", column.shape[0])

    luma = luma_of(rgb)
    print(
        "wrote", OUT,
        "size", width, height,
        "median", round(float(np.median(luma)), 2),
        "mean", rgb.mean((0, 1)).round(1),
        "std", round(float(luma.std()), 2),
        "widths", widths,
        "front share", round(widths[0] / width, 3),
    )
    preview = Image.fromarray(rgb.astype(np.uint8), "RGB")
    preview.resize((width * 2, height), Image.Resampling.NEAREST).save("/tmp/round8-cactus-ui/atlas-now.png")
    for name, column in zip(names, fitted):
        piece = np.clip(column, 0, 255).astype(np.uint8)
        Image.fromarray(piece, "RGB").resize((piece.shape[1] * 3, height * 2), Image.Resampling.NEAREST).save(
            f"/tmp/round8-cactus-ui/col-{name}.png"
        )
        Image.fromarray(piece[:28], "RGB").resize((piece.shape[1] * 6, 28 * 6), Image.Resampling.NEAREST).save(
            f"/tmp/round8-cactus-ui/bake-top-{name}.png"
        )


if __name__ == "__main__":
    main()
