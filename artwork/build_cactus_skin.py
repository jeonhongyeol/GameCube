"""Bake TrailCactus.png: a full-stem saguaro skin, not the small atlas stamp."""
from pathlib import Path

import numpy as np
from PIL import Image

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
    flesh = np.array([89.4, 82.3, 47.8], np.float32)
    shade = np.array([57.9, 53.9, 31.5], np.float32)
    rgb = flesh * (1.0 - 0.40 * groove)[:, :, None] + shade * (0.40 * groove)[:, :, None]
    rgb *= (0.97 + 0.06 * crest)[:, :, None]
    rgb += rng.normal(0, 1.4, (HEIGHT, WIDTH, 1)).astype(np.float32)

    # Spines are geometry on the ridges. Painted flecks lined up into a dashed column
    # as soon as the wrap narrowed onto the stem. Rib grain stays as baked above.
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
