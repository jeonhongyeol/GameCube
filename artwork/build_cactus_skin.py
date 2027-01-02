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
    # Far-right trunk. The window starts above the bloom so the crown is a dome.
    (1432, 318, 1504, 576),
    # Left arm of the mid-left saguaro. Full upright face and bloom, stop before the elbow.
    (314, 302, 370, 408),
    # Right arm crown and upright ribs. The window stops before the elbow curve.
    (1174, 338, 1206, 392),
    # Left trunk. The right edge stops before the side arm that used to stain the flank.
    (70, 308, 128, 556),
)


def luma_of(rgb):
    return rgb @ np.array([0.299, 0.587, 0.114], np.float32)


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
    """Salmon crown bloom. Tan rock is warmer and less red against green."""
    r, g, b = face[:, :, 0], face[:, :, 1], face[:, :, 2]
    luma = luma_of(face)
    return (r > 130) & (r > g + 52) & (r > b + 70) & (g > 60) & (b > 40) & (luma > 70) & (luma < 200)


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


def extract_column(vista, box):
    x0, y0, x1, y1 = box
    column = vista[y0:y1, x0:x1].astype(np.float32)
    column = track_face(column)
    keep = stem_pixel(column) | bloom_pixel(column)
    # Width comes from the mid stem so a flower or a rock fleck cannot widen the face.
    mid = keep[column.shape[0] // 4: (3 * column.shape[0]) // 4]
    col_hit = mid.mean(axis=0) > 0.42
    xs = np.where(col_hit)[0]
    if len(xs) >= 16:
        column = column[:, int(xs[0]):int(xs[-1]) + 1]
        keep = stem_pixel(column) | bloom_pixel(column)
    # Crown trim lives in the dome heal. A stem-only trim dropped the bloom
    # or kept rock above it, and the cap read as a flat lid.
    column = fill_edge_flesh(column)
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
    keep = bloom | dome | flesh | stem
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
    # Crown rows keep photographed flesh to the column edge. Rock beside the dome
    # wrapped onto the shoulder and read as a brown lid.
    crown_rows = max(8, height // 8)
    for y in range(crown_rows):
        row_keep = keep[y]
        # Olive flesh and the salmon bloom stay. A warm pixel that is redder than
        # green is rock beside the dome, even when the tan test missed it.
        bloom_row = bloom_pixel(out[y:y + 1])[0]
        flesh_row = flesh_pixel(out[y:y + 1])[0] | stem_pixel(out[y:y + 1])[0]
        olive = flesh_row & (out[y, :, 1] + 6 >= out[y, :, 0])
        row_keep = bloom_row | olive
        xs = np.where(row_keep)[0]
        if len(xs) < 3:
            continue
        for x in range(width):
            if row_keep[x]:
                continue
            nearest = int(xs[np.argmin(np.abs(xs - x))])
            out[y, x] = out[y, nearest]
            rim = abs((x / max(1, width - 1)) - 0.5) * 2.0
            out[y, x] = out[y, x] * (0.88 + 0.10 * (1.0 - rim))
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


def main():
    vista = np.array(Image.open(VISTA).convert("RGB"))
    raws = [drop_margin(extract_column(vista, box)) for box in WINDOWS]
    # One atlas height, but each trunk keeps its own photographed length.
    # Stretching a short face to that height pulled areoles into vertical dashes.
    height = max(raw.shape[0] for raw in raws)
    columns = []
    v_spans = []
    for raw in raws:
        piece = raw
        canvas = np.zeros((height, piece.shape[1], 3), np.float32)
        # Crown stays at the top of the atlas. The unused base repeats the photographed foot.
        canvas[: piece.shape[0]] = piece
        if piece.shape[0] < height:
            # Repeat a flesh row from above the foot. The last row can still be dusty rock.
            foot = piece[-1]
            olive_rows = np.where(flesh_pixel(piece).mean(axis=1) > 0.72)[0]
            if len(olive_rows):
                foot = piece[int(olive_rows[-1])]
            canvas[piece.shape[0] :] = foot
        columns.append(canvas)
        v_base = (height - piece.shape[0]) / float(height)
        v_spans.append((round(v_base, 4), 1.0))
    fitted = []
    for column in columns:
        # Shared lift puts every trunk near the trail light. Rib contrast stays.
        med = max(float(np.median(luma_of(column))), 1.0)
        column = column * (67.0 / med)
        fitted.append(np.clip(column, 0, 255))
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
    rgb *= 67.0 / max(float(np.median(luma_of(np.clip(rgb, 0, 255)))), 1.0)
    rgb = np.clip(rgb, 0, 255)
    rgba = np.dstack([rgb, np.full((height, width), 255.0)])
    atlas = Image.fromarray(rgba.astype(np.uint8), "RGBA")
    # Native columns are only a few dozen pixels wide. A 2x atlas keeps the photographed ribs
    # from smearing when the stem is drawn large.
    atlas = atlas.resize((atlas.width * 2, atlas.height * 2), Image.Resampling.LANCZOS)
    atlas.save(OUT, optimize=True)

    rolled = [(a / width, b / width) for a, b in ranges]
    print("ranges", [(round(a, 4), round(b, 4)) for a, b in rolled])
    print("vspans", v_spans)
    names = ("front", "armL", "armR", "back")
    for name, raw, (a, b) in zip(names, raws, ranges):
        print(name, "ridges", ridge_us(raw, a / width, b / width), "u", round(a / width, 4), round(b / width, 4))
        # Rib light comes from the photographed rows. Padded foot rows flattened short arms.
        print(name, "rib", rib_samples(raw))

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
        Image.fromarray(piece, "RGB").resize((piece.shape[1] * 2, height), Image.Resampling.NEAREST).save(
            f"/tmp/round8-cactus-ui/col-{name}.png"
        )


if __name__ == "__main__":
    main()
