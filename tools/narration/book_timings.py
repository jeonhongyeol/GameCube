"""Render storybook audio and timing from the same speech stream, with a local retry cache."""
import asyncio
import hashlib
import json
from pathlib import Path
import re
import sys
import tempfile

import edge_tts
import numpy as np
import soundfile as sf

from build_narration import AUDIO, VOICE_PROFILES, sentences, master_and_write_ogg, render_all

BOOKS = AUDIO.parent / "Books"


def letters(text: str) -> str:
    return re.sub("[^a-z]", "", text.lower())


async def render(text: str, limit: asyncio.Semaphore):
    voice, rate, pitch, filters = VOICE_PROFILES["storybook"]
    cache = Path(tempfile.gettempdir()) / "bori-storybook-voice"
    cache.mkdir(exist_ok=True)
    name = hashlib.sha256(repr((voice, rate, pitch, filters, text)).encode()).hexdigest()
    ogg, meta = cache / (name + ".ogg"), cache / (name + ".json")
    if ogg.exists() and meta.exists():
        return ogg, json.loads(meta.read_text())
    async with limit:
        for attempt in range(5):
            try:
                request = edge_tts.Communicate(text, voice=voice, rate=rate, pitch=pitch, boundary="WordBoundary")
                with tempfile.TemporaryDirectory() as temp:
                    mp3 = Path(temp) / "voice.mp3"
                    words = []
                    with mp3.open("wb") as audio:
                        async for part in request.stream():
                            if part["type"] == "WordBoundary":
                                words.append(part)
                            elif part["type"] == "audio":
                                audio.write(part["data"])
                    if not words:
                        raise ValueError(f"No word boundaries: {text}")
                    await asyncio.to_thread(master_and_write_ogg, mp3, ogg, filters)
                    meta.write_text(json.dumps(words))
                    return ogg, words
            except Exception:
                if attempt == 4:
                    raise
                await asyncio.sleep(1 + attempt)


def align(marked, cue, source):
    if "*" not in marked:
        return "-"
    words = [w.copy() for w in source]
    before, target, after = marked.strip().split("*")
    text = before + target + after
    start = len(letters(before))
    end = start + len(letters(target))
    all_letters = ""
    selected = []
    for word in words:
        index = len(all_letters)
        all_letters += letters(word["text"])
        if index < end and len(all_letters) > start:
            selected.append(word)
    if all_letters != letters(text) or not selected:
        raise ValueError(f"{cue}: {text} does not match {all_letters}")

    # Normalize the spoken span, not the MP3 container (mastering trims silence).
    first = words[0]["offset"]
    span = words[-1]["offset"] + words[-1]["duration"] - first
    duration = sf.info(AUDIO / f"{cue}.ogg").duration
    # build_narration.tighten_pauses cuts long interior pauses. Remove the excess
    # from the largest gap rather than shifting words that come before it.
    excess = span - round((duration - .15) * 10_000_000)
    if excess > 1_500_000 and len(words) > 1:
        gap, split = max((right["offset"] - left["offset"] - left["duration"], i)
                         for i, (left, right) in enumerate(zip(words, words[1:]), 1))
        cut = min(excess, max(0, gap - 3_600_000))
        span -= cut
        for word in words[split:]:
            word["offset"] -= cut
    # The master trims very soft trailing consonants (especially "th" in
    # "breath"/"mouth"). Keep earlier word onsets fixed when only the tail shrinks.
    voiced_ticks = round((duration - .15) * 10_000_000)
    last_start = words[-1]["offset"] - first
    if 2_500_000 < span - voiced_ticks < 4_000_000 and voiced_ticks - last_start > 1_200_000:
        words[-1]["duration"] = voiced_ticks - last_start
        span = voiced_ticks
    if abs(duration - .15 - span / 10_000_000) > .25:
        raise ValueError(f"Recheck audio for {cue}: {duration} vs {span / 10_000_000}")

    def position(ticks: int) -> int:
        return round(1000 * (.055 + (duration - .15) * (ticks - first) / span) / duration)

    return f'{position(selected[0]["offset"])}:{position(selected[-1]["offset"] + selected[-1]["duration"])}'


def check_audio(clips):
    """Decode complete files, including short word prompts, without contacting the speech service."""
    checked = 0
    for cue, (_, profile) in clips.items():
        if not cue.startswith("Book"):
            continue
        if cue.endswith("Ko") and profile != clips["ListenInstruction"][1]:
            raise ValueError(f"{cue}: expected the question teacher's voice")
        path = AUDIO / f"{cue}.ogg"
        samples, rate = sf.read(path, dtype="float32")
        if (rate != 24000 or samples.ndim != 1 or len(samples) != sf.info(path).frames
                or len(samples) < .2 * rate or not .05 < np.max(np.abs(samples)) < 1):
            raise ValueError(f"{cue}: invalid duration, channel count, sample rate or decoded level")
        checked += 1
    print(f"Decoded {checked} story clips")


async def main() -> None:
    limit = asyncio.Semaphore(8)
    out = BOOKS / "timing"
    out.mkdir(exist_ok=True)
    clips = sentences()
    if sys.argv[1:] == ["--check"]:
        check_audio(clips)
        return
    failed = []
    for book in sorted(BOOKS.glob("*.txt")):
        if sys.argv[1:] and book.stem not in sys.argv[1:]:
            continue
        lines = {f"Book{book.stem}{page}{beat}": line
                 for page, row in enumerate(book.read_text(encoding="utf-8").strip().splitlines())
                 for beat, line in enumerate(row.split("|"))}
        cues = {key + suffix: clips[key + suffix][0] for key in lines
                for suffix in ("", "Key", "Find") if key + suffix in clips}
        texts = sorted(set(cues.values()))
        results = await asyncio.gather(*(render(t, limit) for t in texts), return_exceptions=True)
        rendered = dict(zip(texts, results))
        try:
            for cue,text in cues.items():
                item = rendered[text]
                if isinstance(item, Exception):
                    raise item
                (AUDIO / f"{cue}.ogg").write_bytes(item[0].read_bytes())
            times = [align(sentence, cue, rendered[cues[cue]][1]) for cue,sentence in lines.items()]
            translations = [(clips[cue + "Ko"][0], clips[cue + "Ko"][1],
                             AUDIO / f"{cue}Ko.ogg", cue + "Ko")
                            for cue in cues if cue + "Ko" in clips]
            await render_all(translations)
        except Exception as error:
            print(book.stem, repr(error), flush=True)
            failed.append(book.stem)
            continue
        (out / book.name).write_text("".join("|".join(times[i:i + 4]) + "\n" for i in range(0, 32, 4)),
                                     encoding="utf-8")
        print(book.stem, "aligned", flush=True)
    if failed:
        raise SystemExit(f"Timing generation failed for {failed}")


if __name__ == "__main__":
    asyncio.run(main())
