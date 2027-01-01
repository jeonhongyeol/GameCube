"""Bake TrailCactus.png: a full-stem saguaro skin, not the small atlas stamp."""
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Taltalk/Assets/Taltalk/Resources/Taltalk/TrailCactus.png"
WIDTH, HEIGHT = 768, 1024
RIBS = 12


def main():
    rng = np.random.default_rng(214)
    yy, xx = np.mgrid[0:HEIGHT, 0:WIDTH]
    u = xx / WIDTH
    v = yy / HEIGHT
    wander = 0.010 * np.sin(v * 14.0 + 0.4) + 0.005 * np.sin(v * 33.0 + 1.2)
    phase = (u + wander) * RIBS
    rib = np.cos(phase * 2.0 * np.pi)
    crest = np.clip(rib, 0, 1) ** 1.35
    groove = np.clip(-rib, 0, 1) ** 1.05
    # Dusty olive, red beside green, so the stem matches the vista saguaros.
    flesh = np.array([88.0, 81.0, 47.0], np.float32)
    shade = np.array([57.0, 53.0, 31.0], np.float32)
    rgb = flesh * (1.0 - 0.40 * groove)[:, :, None] + shade * (0.40 * groove)[:, :, None]
    rgb *= (0.97 + 0.06 * crest)[:, :, None]
    rgb += rng.normal(0, 1.4, (HEIGHT, WIDTH, 1)).astype(np.float32)

    # Vista spines are dusty areole tufts spread across the ridge.
    # A single fleck per station lines up into a dashed column on the stem.
    hair = np.zeros((HEIGHT, WIDTH), np.float32)
    yy_i, xx_i = np.mgrid[0:HEIGHT, 0:WIDTH]
    for rib_id in range(RIBS):
        base = (rib_id + 0.5) / RIBS
        y = 12 + int(rng.integers(0, 40))
        while y < HEIGHT - 10:
            if rng.random() < 0.30:
                y += 18 + int(rng.integers(0, 28))
                continue
            vv = y / HEIGHT
            au = base - 0.010 * np.sin(vv * 14.0 + 0.4) + 0.004 * np.sin(vv * 29.0 + rib_id)
            cx = (au % 1.0) * WIDTH + float(rng.normal(0.0, 6.4))
            cy = y + int(rng.integers(-18, 19))
            # One soft pad per areole. Stacked dots blur back into a ridge dash.
            rad_x = 4.2 + 3.4 * float(rng.random())
            rad_y = 2.2 + 1.4 * float(rng.random())
            dx = np.minimum(np.abs(xx_i - cx), WIDTH - np.abs(xx_i - cx))
            dy = yy_i - cy
            blob = np.exp(-0.5 * ((dx / rad_x) ** 2 + (dy / rad_y) ** 2))
            hair = np.maximum(hair, blob * (0.55 + 0.28 * float(rng.random())))
            y += 28 + int(rng.integers(0, 36))
    hair = np.array(
        Image.fromarray((np.clip(hair, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.45))
    ).astype(np.float32) / 255.0
    # Dusty tufts. Enough contrast to read at trail distance, not a pale dash.
    ridge = np.clip(hair, 0, 1)
    pale = np.array([176.0, 164.0, 118.0], np.float32)
    rgb = rgb * (1.0 - 0.46 * ridge)[:, :, None] + pale * (0.46 * ridge)[:, :, None]
    rgba = np.dstack([rgb.clip(0, 255), np.full((HEIGHT, WIDTH), 255.0)])
    Image.fromarray(rgba.astype(np.uint8), "RGBA").save(OUT, optimize=True)
    luma = rgb.mean(2)
    print(
        "wrote", OUT,
        "mean", rgb.mean((0, 1)).round(1),
        "luma50", float(np.median(luma)),
        "p90", float(np.percentile(luma, 90)),
        "max", float(luma.max()),
        "frac>110", float((luma > 110).mean()),
    )


if __name__ == "__main__":
    main()
