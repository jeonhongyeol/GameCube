"""Align story vocabulary to Ava word boundaries after rendering the English story audio."""
import asyncio
import re
import sys

import edge_tts
import soundfile as sf

from build_narration import AUDIO, VOICE_PROFILES

BOOKS = AUDIO.parent / "Books"


def letters(text: str) -> str:
    return re.sub("[^a-z]", "", text.lower())


async def align(marked: str, cue: str, limit: asyncio.Semaphore) -> str:
    voice, rate, pitch, _ = VOICE_PROFILES["en"]
    before, target, after = marked.strip().split("*")
    text = before + target + after
    start = len(letters(before))
    end = start + len(letters(target))
    async with limit:
        for attempt in range(4):
            try:
                request = edge_tts.Communicate(text, voice=voice, rate=rate, pitch=pitch, boundary="WordBoundary")
                words = [part async for part in request.stream() if part["type"] == "WordBoundary"]
                if words:
                    break
                raise ValueError(f"No word boundaries: {cue}")
            except Exception:
                if attempt == 3:
                    raise
                await asyncio.sleep(1 + attempt)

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
    if abs(duration - .15 - span / 10_000_000) > .25:
        raise ValueError(f"Recheck audio for {cue}: {duration} vs {span / 10_000_000}")

    def position(ticks: int) -> int:
        return round(1000 * (.055 + (duration - .15) * (ticks - first) / span) / duration)

    return f'{position(selected[0]["offset"])}:{position(selected[-1]["offset"] + selected[-1]["duration"])}'


async def main() -> None:
    limit = asyncio.Semaphore(5)
    out = BOOKS / "timing"
    out.mkdir(exist_ok=True)
    failed = []
    for book in sorted(BOOKS.glob("*.txt")):
        if sys.argv[1:] and book.stem not in sys.argv[1:]:
            continue
        tasks = [align(line, f"Book{book.stem}{page}{beat}", limit)
                 for page, row in enumerate(book.read_text(encoding="utf-8").strip().splitlines())
                 for beat, line in enumerate(row.split("|"))]
        times = await asyncio.gather(*tasks, return_exceptions=True)
        failures = [str(result) for result in times if isinstance(result, Exception)]
        if failures:
            print(book.stem, failures, flush=True)
            failed.append(book.stem)
            continue
        (out / book.name).write_text("".join("|".join(times[i:i + 4]) + "\n" for i in range(0, 32, 4)),
                                     encoding="utf-8")
        print(book.stem, "aligned", flush=True)
    if failed:
        raise SystemExit(f"Timing generation failed for {failed}")


if __name__ == "__main__":
    asyncio.run(main())
