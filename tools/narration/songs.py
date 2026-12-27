"""Render original sing-alongs: one syllable per note, 24 bars at 96 bpm.

Requires build_narration's dependencies plus praat-parselmouth and scipy.
Only the final mix and the score ship in the app.
"""
import asyncio
from pathlib import Path
import tempfile

import numpy as np
import parselmouth
from parselmouth.praat import call
import soundfile as sf
from scipy.signal import butter, sosfilt

from build_narration import AUDIO, synth_one, SR, VOICE_PROFILES

OUT = AUDIO.parent / "Songs"
CACHE = Path(tempfile.gettempdir()) / "bori-syllables-ava-v1"
VOICE_PROFILES["singer"] = ("en-US-AvaNeural", "-8%", "+24Hz", "highpass=f=92")
BEAT = int(.625 * SR)
SCALE = [0, 2, 4, 5, 7, 9, 11, 12]
CHORDS = {"C": (0, 4, 7), "F": (-7, -3, 0), "G": (-5, -1, 2), "A": (-3, 0, 4)}


def score():
    for block in (OUT / "Score.txt").read_text(encoding="utf-8").strip().split("\n\n"):
        header, *rows = block.splitlines()
        key, title, cover, transpose, chords = header.split("|")
        assert len(rows) == len(chords) == 8
        lines = []
        for row in rows:
            lyric, _, notes = row.split("|")
            words = [w.lower().strip(".,?!") for w in lyric.split()]
            assert len(words) == len(notes) in (3, 4), row
            lines.append(list(zip(words, [SCALE[int(n)-1] for n in notes])))
        yield key, int(transpose), chords, lines


async def samples():
    CACHE.mkdir(exist_ok=True)
    limit = asyncio.Semaphore(6)
    words = sorted({word for _, _, _, lines in score() for line in lines for word, _ in line})
    with tempfile.TemporaryDirectory() as temp:
        jobs = []
        for word in words:
            target = CACHE / f"{word}.ogg"
            if not target.exists():
                jobs.append(synth_one(limit, word + "!", "singer", target, Path(temp), word))
        await asyncio.gather(*jobs)
    print(len(words), "syllables ready", flush=True)


def sing(word, hz, beats, previous):
    # TD-PSOLA preserves formants and the articulation of unvoiced consonants.
    x, rate = sf.read(CACHE / f"{word}.ogg")
    assert rate == SR
    active = np.flatnonzero(np.abs(x) > .012)
    x = x[max(0, active[0]-360):active[-1]+480]
    source = parselmouth.Sound(x, SR)
    pitch = source.to_pitch(.005, 100, 530)
    voiced = pitch.xs()[pitch.selected_array["frequency"] > 0]
    if len(voiced) < 8:
        raise ValueError(f"Missing vowel: {word}")
    start, end = voiced[0], voiced[-1]
    duration = source.duration
    target = .565 if beats == 1 else 1.03
    # Leave the attack and release close to natural speed; hold the vowel.
    outer = min(1., target / duration)
    stretch = (target - (duration - end + start) * outer) / (end-start)
    manip = call(source, "To Manipulation", .005, 100, 530)
    lengths = call(manip, "Extract duration tier")
    for t, ratio in [(start-.005, outer), (start, stretch), (end, stretch), (end+.005, outer)]:
        call(lengths, "Add point", t, ratio)
    call([lengths, manip], "Replace duration tier")
    tune = call(manip, "Extract pitch tier")
    call(tune, "Remove points between", 0, duration)
    for t in np.arange(0, duration, .006):
        age = max(0, t-start) * stretch
        glide = np.clip(previous/hz-1, -.074, .046) * np.exp(-age/.04)
        vibrato = .009*np.sin(33*age)*min(1, age/.38)
        call(tune, "Add point", t, hz*(1 + glide + vibrato))
    call([tune, manip], "Replace pitch tier")
    y = call(manip, "Get resynthesis (overlap-add)").values[0].copy()[:beats*BEAT]
    y[:180] *= np.linspace(0, 1, 180)
    y[-500:] *= np.linspace(1, 0, 500)
    return y * (.137 / np.sqrt(np.mean(y*y)))


def render(number, key, transpose, chords, lines):
    rng = np.random.default_rng(number)
    base = 220 * 2**(transpose/12)
    def hz(interval):
        return base * 2**(interval/12)

    backing = np.zeros(96*BEAT)
    voice = np.zeros_like(backing)
    def add(track, beat, wave, gain):
        i = round(beat*BEAT)
        track[i:i+len(wave)] += wave[:len(track)-i] * gain

    def pluck(beat, note, gain, decay, bell=False):
        t = np.arange(int(min(1.8, 5/decay)*SR))/SR
        phase = 2*np.pi*hz(note)*t
        wave = np.sin(phase) + .29*np.sin((3.01 if bell else 2)*phase)*np.exp(-3*t)
        wave += .13*np.sin((5.03 if bell else 3)*phase)*np.exp(-4*t)
        add(backing, beat, wave*(1-np.exp(-230*t))*np.exp(-decay*t), gain)

    t = np.arange(SR//4)/SR
    kick = np.sin(2*np.pi*(60*t+2.8*(1-np.exp(-30*t))))*np.exp(-19*t)
    noise = sosfilt(butter(2, 3200, fs=SR, btype="highpass", output="sos"), rng.normal(size=len(t)))
    gentle = key in ("Bedtime", "Ocean", "Space")
    previous = base
    for bar in range(24):
        line = lines[bar % 8]
        chord = CHORDS[chords[bar % 8]]
        beat = bar * 4
        for i, (word, note) in enumerate(line):
            length = 4-i if i == len(line)-1 else 1
            melody = hz(note)
            sung = sing(word, melody, length, previous)
            add(voice, beat+i, sung, (1., .92, 1., .94)[i])
            if bar >= 16:
                pluck(beat+i, note+12, .028, 4.5, True)
            previous = melody
        for i in range(4):
            if i % 2 == 0:
                pluck(beat+i, chord[0]-12+(7 if i == 2 and bar < 23 else 0), .086, 2.7)
                if not gentle:
                    add(backing, beat+i, kick, .127)
            if not gentle:
                add(backing, beat+i+.5, noise*np.exp(-38*t), .019)
                if i%2:
                    add(backing, beat+i, noise*np.exp(-24*t), .026)
            if gentle or number%3 == 0 or 8 <= bar < 16:
                pluck(beat+i, chord[(0,1,2,1)[i]]+12, .055, 3.4, True)
            else:
                for j,note in enumerate(chord):
                    pluck(beat+i+.018*j, note+12, .032 if i%2 else .023, 6.)
        if len(line) == 3:
            pluck(beat+3, chord[2]+12, .043, 4., True)
            if bar%2 == 1:
                pluck(beat+3.5, chord[0]+12, .041, 5., True)
    mix = voice + backing
    for delay, gain in ((.045,.065),(.083,.05),(.17,.036),(.25,.025)):
        n = int(delay*SR)
        mix[n:] += voice[:-n]*gain
    mix = np.tanh(mix*1.35)
    mix[-2400:] *= np.linspace(1,0,2400)
    path = OUT / f"{key}.ogg"
    sf.write(path, .87*mix, SR, subtype="VORBIS")
    data, rate = sf.read(path)
    assert len(data) == 60*rate and np.max(np.abs(data)) < 1
    print(key, "rendered", flush=True)


if __name__ == "__main__":
    asyncio.run(samples())
    for index, song in enumerate(score()):
        render(index, *song)
