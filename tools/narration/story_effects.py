"""Build the original short, quiet cartoon sounds used in Bori's stories."""
from pathlib import Path

import numpy as np
import soundfile as sf

OUT = Path(__file__).resolve().parents[2] / "Taltalk/Assets/Taltalk/Resources/Taltalk/Books/Effects"
RATE = 24000


def make(name, chirps, noise=0):
    t = np.arange(RATE) / RATE
    wave = np.zeros_like(t)
    for at, length, start, end, loudness in chirps:
        x = np.clip((t - at) / length, 0, 1)
        phase = 2 * np.pi * length * x * (start + (end - start) * x / 2)
        wave += loudness * np.sin(np.pi * x) ** 2 * (np.sin(phase) + .19 * np.sin(phase * 2))
    if noise:
        hiss = np.random.default_rng(122).normal(size=t.size)
        wave += noise * np.convolve(hiss, np.ones(10) / 10, mode="same") * t * np.exp(-9 * t)
    wave *= .75 / np.max(np.abs(wave))
    sf.write(OUT / (name + ".ogg"), wave[:np.flatnonzero(np.abs(wave) > .003)[-1] + 1],
             RATE, format="OGG", subtype="VORBIS")


if __name__ == "__main__":
    OUT.mkdir(exist_ok=True)
    make("Jump", [(0, .29, 250, 980, 1), (.29, .12, 540, 320, .4)])
    make("Pop", [(0, .13, 374, 1080, 1), (.09, .08, 500, 220, .4)])
    make("Boing", [(i * .105, .16, 170 + i * 40, 610 - i * 60, .8 ** i) for i in range(5)])
    make("Whoosh", [(0, .37, 990, 235, .35)], 50)
    make("Splash", [(0, .19, 280, 130, 1), (.14, .12, 550, 1020, .7), (.26, .11, 680, 1300, .5)], 53)
    make("Giggle", [(i * .135, .135, 535 + i * 37, 310 + i * 45, .84 ** i) for i in range(4)])
    make("Twinkle", [(i * .11, .33, hz, hz, .8 ** i) for i, hz in enumerate([659, 831, 988, 1319])])
