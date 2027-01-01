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
    flesh = np.array([82.0, 78.0, 44.0], np.float32)
    shade = np.array([54.0, 52.0, 31.0], np.float32)
    rgb = flesh * (1.0 - 0.38 * groove)[:, :, None] + shade * (0.38 * groove)[:, :, None]
    rgb *= (0.96 + 0.08 * crest)[:, :, None]
    rgb += rng.normal(0, 1.6, (HEIGHT, WIDTH, 1)).astype(np.float32)

    # Vista spines are a soft pale fringe on each ridge, not a dashed stroke.
    hair = np.zeros((HEIGHT, WIDTH), np.float32)
    for rib_id in range(RIBS):
        base = (rib_id + 0.5) / RIBS
        y = 0
        while y < HEIGHT:
            vv = y / HEIGHT
            au = base - 0.010 * np.sin(vv * 14.0 + 0.4) + 0.004 * np.sin(vv * 29.0 + rib_id)
            cx = (au % 1.0) * WIDTH
            cluster = 7 + int(rng.integers(0, 4))
            for k in range(cluster):
                yy_i = y + k
                if yy_i >= HEIGHT:
                    break
                # Short hairs lean off the crest so the ridge reads as fuzz, not a line.
                for hair_i in range(3):
                    reach = 4.5 + 5.5 * rng.random()
                    side = -1.0 if hair_i == 0 else (1.0 if hair_i == 1 else rng.choice([-1.0, 1.0]))
                    lean = rng.normal(0.0, 0.35)
                    steps = int(reach) + 1
                    for s in range(steps):
                        t = s / max(steps - 1, 1)
                        x = int(cx + side * reach * t + lean * s) % WIDTH
                        fall = (1.0 - 0.45 * t) * (0.78 + 0.22 * rng.random())
                        hair[yy_i, x] = max(hair[yy_i, x], fall)
                        if 0 < x < WIDTH - 1:
                            hair[yy_i, (x + 1) % WIDTH] = max(hair[yy_i, (x + 1) % WIDTH], fall * 0.45)
            y += max(3, cluster - 3)
    hair = np.array(
        Image.fromarray((np.clip(hair, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.85))
    ).astype(np.float32) / 255.0
    # A faint ridge catch under the hairs. A solid pale band reads as a racing stripe.
    ridge = np.clip(crest * 0.22 + hair * 0.70, 0, 1)
    pale = np.array([148.0, 142.0, 104.0], np.float32)
    rgb = rgb * (1.0 - 0.42 * ridge)[:, :, None] + pale * (0.42 * ridge)[:, :, None]
    rgba = np.dstack([rgb.clip(0, 255), np.full((HEIGHT, WIDTH), 255.0)])
    Image.fromarray(rgba.astype(np.uint8), "RGBA").save(OUT, optimize=True)
    luma = rgb.mean(2)
    print("wrote", OUT, "mean", rgb.mean((0, 1)).round(1), "luma50", float(np.median(luma)))


if __name__ == "__main__":
    main()
