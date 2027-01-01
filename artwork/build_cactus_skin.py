"""Bake TrailCactus.png from photographed vista stems. Spines stay geometry."""
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
VISTA = ROOT / "Taltalk/Assets/Taltalk/Resources/Taltalk/TrailVista1.jpg"
OUT = ROOT / "Taltalk/Assets/Taltalk/Resources/Taltalk/TrailCactus.png"
WIDTH, HEIGHT = 768, 1024


def stem_pixels(vista):
    h, w = vista.shape[:2]
    boxes = [
        (300, 530, 145, 235),
        (250, 470, 430, 530),
        (280, 560, 1320, 1450),
        (250, 500, 1210, 1320),
    ]
    chunks = []
    for y0, y1, x0, x1 in boxes:
        crop = vista[y0:y1, x0:x1].astype(np.float32)
        luma = crop.mean(2)
        mask = (
            (crop[:, :, 1] > crop[:, :, 0] + 2)
            & (crop[:, :, 1] > crop[:, :, 2] + 16)
            & (luma > 46)
            & (luma < 140)
        )
        if mask.any():
            chunks.append(crop[mask])
    if not chunks:
        raise SystemExit("no vista stem pixels")
    return np.concatenate(chunks, axis=0)


def main():
    vista = np.array(Image.open(VISTA).convert("RGB"))
    samples = stem_pixels(vista)
    flesh = np.median(samples, axis=0)
    grain = samples - samples.mean(0)
    rng = np.random.default_rng(214)
    yy, xx = np.mgrid[0:HEIGHT, 0:WIDTH]
    u = xx / WIDTH
    v = yy / HEIGHT
    # Weak irregular ribs. A strong sine wrap reprinted a painted hose.
    wander = 0.034 * np.sin(v * 6.4 + 0.3) + 0.018 * np.sin(v * 15.0 + 1.4) + 0.010 * np.sin(v * 29.0 + u * 8.0)
    rib = np.cos((u + wander) * 12.0 * 2.0 * np.pi)
    groove = np.clip(-rib, 0, 1) ** 1.15
    crest = np.clip(rib, 0, 1) ** 1.05
    rgb = np.broadcast_to(flesh, (HEIGHT, WIDTH, 3)).copy()
    rgb *= (1.0 - 0.16 * groove)[:, :, None]
    rgb *= (0.96 + 0.07 * crest)[:, :, None]
    # Photographic mottling. Each texel borrows a vista stem residual.
    pick = rng.integers(0, len(grain), size=(HEIGHT, WIDTH))
    rgb += grain[pick] * 0.85
    # Break the tile with a second, shifted sample so the wrap is not a flat wash.
    pick2 = rng.integers(0, len(grain), size=(HEIGHT, WIDTH))
    rgb += grain[pick2] * 0.25
    luma = rgb.mean(2)
    target = float(np.median(samples.mean(1)))
    rgb *= target / max(float(np.median(luma)), 1.0)
    rgba = np.dstack([rgb.clip(0, 255), np.full((HEIGHT, WIDTH), 255.0)])
    Image.fromarray(rgba.astype(np.uint8), "RGBA").save(OUT, optimize=True)
    luma = rgb.mean(2)
    print(
        "wrote", OUT,
        "n", len(samples),
        "flesh", flesh.round(1),
        "mean", rgb.mean((0, 1)).round(1),
        "luma50", round(float(np.median(luma)), 2),
        "p10", round(float(np.percentile(luma, 10)), 1),
        "p90", round(float(np.percentile(luma, 90)), 1),
        "std", round(float(luma.std()), 2),
    )


if __name__ == "__main__":
    main()
