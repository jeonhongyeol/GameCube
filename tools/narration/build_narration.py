#!/usr/bin/env python3
"""Stage 24 kHz mono Vorbis narration in output_audio before quality review.
Korean cues share one teacher. Preserve native English readings and timed stories.
"""

from __future__ import annotations

import os
import argparse
import asyncio
import json
import re
import subprocess
import tempfile
from pathlib import Path

import edge_tts
import numpy as np
import soundfile as sf

ROOT = Path(__file__).resolve().parents[2]
AUDIO = ROOT / "Taltalk/Assets/Taltalk/Resources/Taltalk/Audio"
PANDA_AUDIO = AUDIO / "Panda"
CATALOG = ROOT / "Taltalk/Assets/Taltalk/Core/GlyphCatalog.cs"
WORD_MANIFEST = ROOT / "tools/words/word_bank.json"
SR = 24000

CONSONANTS = "ㄱㄴㄷㄹㅁㅂㅅㅇㅈㅊㅋㅌㅍㅎ"
VOWELS = "ㅏㅑㅓㅕㅗㅛㅜㅠㅡㅣ"
SINO = "영일이삼사오육칠팔구"
NATIVE = [
    "", "하나", "둘", "셋", "넷", "다섯", "여섯", "일곱", "여덟", "아홉", "열",
    "열하나", "열둘", "열셋", "열넷", "열다섯", "열여섯", "열일곱", "열여덟", "열아홉", "스물",
]
COUNTER = [
    "", "한", "두", "세", "네", "다섯", "여섯", "일곱", "여덟", "아홉", "열",
    "열한", "열두", "열세", "열네", "열다섯", "열여섯", "열일곱", "열여덟", "열아홉", "스무",
]

# Only greetings and menu invitations are companion-specific.
# The words change for Panda, while the voice stays the same.
CHARACTER_CUES = {
    "GuideHome", "GuideCompanion", "GalleryGuide", "Rest", "GuideRest", "CompanionJoin",
}

PANDA_CUSTOM_TEXT = {
    "CompanionJoin": "판다가 기다리고 있었어요. 같이 출발해 볼까요?",
    "GuideHome": "만나서 반가워요! 오늘은 판다랑 어디로 가 볼까요? 초록색 버튼을 톡, 눌러 봐요.",
    "Rest": "잠깐 쉬어도 괜찮아요. 준비되면 초록색 버튼을 눌러 주세요.",
}

VOICE_PROFILES = {
    "teacher_short": ("ko-KR-SunHiNeural", "-10%", "+5Hz",
                      "highpass=f=85,equalizer=f=240:width_type=q:w=1.2:g=1.2,equalizer=f=3200:width_type=q:w=1.4:g=1.5,acompressor=threshold=-18dB:ratio=2.4:attack=12:release=120"),
    "teacher":       ("ko-KR-SunHiNeural", "-10%", "+5Hz",
                      "highpass=f=80,equalizer=f=240:width_type=q:w=1.2:g=1,acompressor=threshold=-17dB:ratio=1.5:attack=20:release=160"),
    "en":            ("en-US-AvaNeural", "-4%", "+2Hz",
                      "highpass=f=85,equalizer=f=240:width_type=q:w=1.2:g=1.0,equalizer=f=3400:width_type=q:w=1.4:g=1.2,acompressor=threshold=-18dB:ratio=2.4:attack=12:release=120"),
}
VOICE_PROFILES["mori"] = VOICE_PROFILES["panda"] = VOICE_PROFILES["teacher"]

# One continuous reading with exactly the same profile as the questions.
REACTIONS = {
    "Good": "우와, 딱 맞혔어요!",
    "Nice": "와, 잘 찾았어요!",
    "PraiseFound": "어머, 딱 찾았네요!",
    "PraiseGreat": "이야, 정말 멋진데요?",
    "PraiseRetry": "한 번 더 해 보니까, 해냈네요!",
    "PraiseRetryAgain": "우와, 끝까지 해냈어요!",
    "PraiseWord": "짠, 낱말이 완성됐어요!",
    "PraiseWordAgain": "와, 글자가 딱 맞네요!",
    "Excellent": "우와, 마지막까지 해냈네요!",
    "WritingPraise": "와, 또박또박 잘 썼어요!",
    "WritingShape": "어머, 모양이 참 예뻐요!",
    "WritingFinish": "짜잔, 다 썼네요!",
    "WritingDone": "마지막까지 잘 썼어요. 또 써 볼까요?",
    "ChapterContinue": "와, 다 해냈어요! 더 놀고 싶으면 다음 탐험을 눌러 봐요.",
    "ChapterDone": "어머, 스티커가 생겼어요! 도감에서 같이 볼까요?",
    "ChapterStop": "오늘 참 잘했어요. 이제 그만을 눌러 쉬어도 돼요.",
    "DailyDone": "오늘도 해냈네요! 한 번 더 해 볼까요? 복습을 눌러 봐요.",
    "ReviewDone": "와, 아까 배운 걸 기억했네요!",
    "EnglishFinish": "이야, 영어 모험을 다 했어요! 또 놀아 볼까요?",
    "BuildNext": "그렇죠, 다음 글자도 찾아볼까요?",
    "GuideWriteNextStroke": "좋아요, 다음 동그라미에서 시작해 볼까요?",
    "WrongLetterPicked": "이번엔 이 소리를 찾아볼까요?",
    "WrongWordPicked": "우리, 이 낱말을 다시 들어 봐요.",
    "ClawWon": "짜잔, 새 인형이에요! 손가락으로 살살 돌려 보세요!",
    "ClawAgain": "이 인형은 전에 만났어요. 도감에서 다시 볼 수 있어요.",
}


def spoken_names() -> dict[str, str]:
    text = CATALOG.read_text(encoding="utf-8")
    block = re.search(r'Letters\("ㄱㄴㄷㄹㅁㅂㅅㅇㅈㅊㅋㅌㅍㅎ",\s*([^)]+)\)', text).group(1)
    names = re.findall(r'"([^"]+)"', block)
    if len(names) != len(CONSONANTS):
        raise SystemExit(f"expected {len(CONSONANTS)} consonant names, found {names}")
    mapping = dict(zip(CONSONANTS, names))
    mapping.update(zip(VOWELS, list("아야어여오요우유으이")))
    return mapping


def has_batchim(word: str) -> bool:
    code = ord(word[-1]) - 0xAC00
    return 0 <= code <= 11171 and code % 28 != 0


def sino(number: int) -> str:
    if number < 10:
        return SINO[number]
    tens, ones = divmod(number, 10)
    text = "십" if tens == 1 else SINO[tens] + "십"
    if ones:
        text += SINO[ones]
    return text


def decode_stem(stem: str) -> str:
    return "".join(chr(int(stem[i:i + 4], 16)) for i in range(0, len(stem), 4))


VOICE_PROFILES["storybook"] = ("en-US-AvaNeural", "-13%", "+2Hz", VOICE_PROFILES["en"][3])


def find_prompt(word: str, meaning: str) -> str:
    if word == "orange" and meaning == "오렌지":
        return "Can you find the orange?"
    bare = {"Bori", "Dad", "Grandma", "Teddy", "Earth", "red", "blue", "yellow", "green", "orange", "purple"}
    return f"Can you find {'' if word in bare else 'the '}{word}?"


def sentences() -> dict[str, tuple[str, str]]:
    """cue -> (text, profile)."""
    ko_teacher = {
        "Apple": "사과.",
        "Ba": "바.",
        "Butterfly": "나비.",
        "Da": "다.",
        "Ga": "가.",
        "Ma": "마.",
        "Na": "나.",
        "Train": "기차.",
        "CatalogGuide": "오늘은 어떤 글자를 써 볼까요? 써 보고 싶은 글자나 숫자를 골라 보세요!",
        "CountApple": "사과가 몇 개일까요? 하나씩 톡톡 눌러서 같이 세어 봐요!",
        "CountPear": "이번엔 배가 몇 개일까요? 하나씩 눌러서 함께 세어 봐요!",
        "CountStrawberry": "맛있는 딸기가 보이네요! 하나씩 톡 눌러서 세어 볼까요?",
        "DailyGuide": "어려우면 건너뛰어도 괜찮아요. 준비되면 초록색 버튼을 눌러 보세요!",
        "Fewer": "어느 쪽이 더 적을까요? 천천히 살펴보고 골라 보세요!",
        "GuideAdded": "아주 잘 옮겼어요! 바구니 안에 모두 몇 개가 됐는지 세어 볼까요?",
        "GuideCompareFewer": "이번엔 블록이 더 적은 쪽이 어디인지 찾아 볼까요?",
        "GuideCompareMore": "양쪽을 잘 살펴볼까요? 블록이 더 많은 쪽을 눌러 보세요!",
        "GuideCountChoose": "모두 다 세었네요! 몇 개였는지 아래에서 숫자를 골라 보세요!",
        "GuideCountEmpty": "접시가 텅 비었네요! 몇 개인지 아래 숫자에서 찾아 볼까요?",
        "GuideCountTouch": "아직 누르지 않은 과일이 있어요. 하나씩 톡 눌러 볼까요?",
        "GuideDailyMore": "오늘 추천한 만큼 다 해냈어요! 더 하고 싶으면 계속하고, 쉬어도 좋아요.",
        "GuideDailyPlan": "한글 놀이와 수학 놀이를 하고 글자도 써 볼까요? 초록색 버튼을 눌러 보세요!",
        "GuideDailyRepeat": "함께 출발해 볼까요? 초록색 버튼을 톡 눌러 보세요!",
        "GuideEndWorld": "스티커를 보고 싶으면 도감을 눌러 보세요. 쉬고 싶으면 그만을 누르면 돼요.",
        "GuideHangulNext": "다음 마을로 떠나 볼까요? 카드를 옆으로 밀면 다른 놀이도 있어요!",
        "GuideHomePaths": "안녕하세요! 초록색은 오늘의 학습이에요. 그 옆에서 글자와 숫자를 따라 써 보세요!",
        "GuideListenTap": "선생님 목소리를 한 번 더 들어 볼까요? 같은 글자 방울을 톡 눌러 주세요!",
        "GuideMathNext": "블록을 모으거나 덜어 보고, 시소에서는 어느 쪽이 더 많은지 살펴봐요!",
        "GuideMoveOne": "반짝이는 블록이 보이죠? 하나씩 눌러서 옮겨 볼까요?",
        "GuideNextWorld": "다음 모험도 떠나 볼까요? 초록색 다음 탐험을 눌러 보세요!",
        "GuidePictureMap": "초원에서 소리를 찾아볼까요? 카드를 옆으로 밀어서 다른 놀이도 만나 봐요!",
        "GuideRemoved": "잘했어요! 이번엔 남아 있는 블록만 세어 볼까요?",
        "GuideStartOver": "하던 곳에서 이어 할까요? 그러면 왼쪽을, 처음부터 하려면 오른쪽을 눌러 주세요!",
        "GuideWordPick": "아래 글자 블록 중에서 어울리는 글자를 톡 눌러 볼까요?",
        "GuideWordPlace": "알맞은 글자 블록을 톡 눌러 볼까요?",
        "GuideWriteLeft": "먼저 왼쪽 칸에 있는 글자부터 써 볼까요?",
        "GuideWriteRight": "좋아요! 이제 오른쪽 칸도 써 볼까요?",
        "GuideWriteRound": "동그랗게 돌아서 처음 그은 곳 가까이 가 볼까요?",
        "GuideWriteSolo": "기억나는 대로 천천히 써 보세요. 필요하면 시범도 다시 볼 수 있어요!",
        "GuideWriteStart": "작은 동그라미에 손가락을 올려 보세요. 화살표를 따라 천천히 써 봐요!",
        "GuideWritingList": "다른 글자를 쓰려면 왼쪽 위 목록을 눌러 보세요!",
        "HangulMapGuide": "여기는 한글 모험이에요! 반짝이는 반딧불 초원부터 먼저 만나 볼까요?",
        "Larger": "자, 이번엔 어느 숫자가 더 클까요?",
        "ListenInstruction": "귀를 기울여 볼까요? 선생님이 읽는 글자와 똑같은 방울을 찾아 보세요!",
        "MathMapGuide": "와, 과일이 주렁주렁 열렸네요! 과일 숲에 가서 하나씩 세어 볼까요?",
        "More": "어느 쪽에 더 많이 있을까요? 천천히 살펴봐요!",
        "PictureListen": "그림을 한번 볼까요? 선생님이 읽는 낱말을 잘 듣고 같은 방울을 찾아 보세요!",
        "Smaller": "어느 숫자가 더 작을까요? 천천히 생각해 봐요!",
        "WordInstruction": "그림을 볼까요? 빈자리에 어떤 글자가 들어갈지 함께 찾아 봐요!",
        "WritingDemo": "선생님이 먼저 보여 줄게요! 동그라미에서 어디로 가는지 잘 보세요.",
        "WritingSecondLetter": "첫 글자를 참 잘 썼어요! 이제 오른쪽 글자도 써 볼까요?",
        "WritingSecondNumber": "왼쪽 숫자를 잘 썼어요! 이제 오른쪽 칸도 써 볼까요?",
        "EnglishPair": "소리를 듣고, 대문자와 소문자가 함께 있는 방울을 찾아봐요.",
        "EnglishHomeGuide": "한글, 수학, 영어 중에 어디로 떠나 볼까요? 초록색 버튼은 오늘의 학습이에요!",
        "EnglishMapGuide": "알파벳과 그림 단어를 만나 볼까요? 가운데는 돼지 가족의 영어 극장이에요!",
        "EnglishPictureGuide": "그림을 보고 영어 단어를 잘 들어 보세요! 같은 단어 방울을 톡 눌러 주세요!",
        "WordToPictureGuide": "낱말을 잘 들어 볼까요? 알맞은 그림 카드를 톡 눌러 주세요!",
        "InitialSoundGuide": "그림을 잘 볼까요? 이 낱말의 첫소리는 어떤 자음일까요?",
        "WordBuildGuide": "그림을 보고 글자 블록을 순서대로 톡톡 눌러 낱말을 만들어 봐요!",
        "SequenceGuide": "숫자가 순서대로 놓여 있어요! 빈자리에 들어갈 숫자를 골라 볼까요?",
        "EquationAddGuide": "더하기 식을 함께 풀어 볼까요? 두 수를 더하면 얼마가 될까요?",
        "EquationSubGuide": "빼기 식을 함께 풀어 볼까요? 앞에서 뒤를 빼면 얼마가 남을까요?",
        "ClawGuide": "별 하나로 인형을 뽑아 볼까요? 초록색 뽑기를 눌러 보세요!",
        "ClawEmpty": "별이 아직 모자라요. 모험을 끝내면 별을 받을 수 있어요.",
        "ClawBusy": "집게가 움직이는 동안 잠깐만 기다려 주세요.",
        "DollBookGuide": "여기는 인형 도감이에요. 모은 인형을 누르면 빙글 돌려 볼 수 있어요.",
    }

    ko_character = {
        "CompanionJoin": "모리가 기다리고 있었어요. 같이 출발해 볼까요?",
        "GuideHome": "만나서 반가워요! 오늘은 모리랑 어디로 가 볼까요? 초록색 버튼을 톡, 눌러 봐요.",
        "GuideCompanion": "모리와 판다가 기다리고 있어요. 누구랑 같이 갈까요?",
        "GalleryGuide": "짜잔, 우리가 모은 스티커예요! 하나씩 살펴볼까요?",
        "Rest": "우리 잠깐 쉬어 갈까요? 준비되면 초록색 버튼을 눌러 주세요.",
        "GuideRest": "다시 놀 준비가 됐나요? 초록색 이어 하기를 눌러 봐요.",
        "CountAgain": "좋아요, 우리 처음부터 다시 세어 봐요.",
        "CountEmpty": "어라, 접시가 비었네요. 그럼 몇 개일까요?",
        "GuideWordHint": "반짝이는 블록을 눌러 봐요. 기차에 쏙 들어가요!",
        "GuideWordRetry": "그림을 한 번 더 보고 골라 볼까요?",
        "GuideListenHint": "반짝이는 글자 방울이 보이죠? 같이 눌러 봐요.",
        "GuideListenRetry": "이번엔 소리를 한 번 더 들어 봐요.",
        "GuideCountRetry": "우리 하나씩 다시 세어 볼까요?",
        "GuideCountNoTapRetry": "먼저 과일을 하나씩 눌러 봐요. 같이 세어 줄게요.",
        "GuideCompareRetry": "왼쪽부터 하나씩 같이 세어 볼까요?",
        "GuideCompareDigitsRetry": "양쪽 숫자를 천천히 살펴봐요.",
        "GuideBlocksRetry": "괜찮아요, 블록을 한 번 더 같이 세어 봐요.",
        "GuideUnlockHangul": "반짝이는 곳부터 가 볼까요? 그러면 새 모험이 열려요.",
        "GuideUnlockFruit": "먼저 과일 숲으로 가 볼까요? 과일 세기를 눌러 봐요.",
        "GuideUnlockBlocks": "블록을 더하고 빼는 놀이부터 해 볼까요?",
        "WritingRetry": "같은 자리에서 시작해서 선 끝까지 같이 가 봐요.",
        "WritingStart": "동그란 시작점에 손가락을 올려 볼까요?",
        "WritingDirection": "화살표가 어디를 보고 있죠? 그쪽으로 천천히 가 봐요.",
        "GuideWordToPictureRetry": "낱말을 한 번 더 듣고 그림을 골라 볼까요?",
        "GuideInitialSoundRetry": "첫 글자 소리를 천천히 들어 봐요.",
        "GuideWordBuildRetry": "첫 글자부터 차례대로 눌러 볼까요?",
        "GuideSequenceRetry": "앞뒤 숫자를 차례대로 세어 볼까요?",
        "GuideEquationRetry": "괜찮아요, 천천히 다시 계산해 봐요.",
    }

    lines: dict[str, tuple[str, str]] = {}
    for key, text in ko_teacher.items():
        syllables = sum(1 for ch in text if "가" <= ch <= "힣")
        lines[key] = (text, "teacher_short" if syllables <= 3 else "teacher")
    for key, text in ko_character.items():
        lines[key] = (text, "mori" if key in CHARACTER_CUES else "teacher")
    for cue, text in REACTIONS.items():
        lines[cue] = (text, "teacher")

    for amount in range(1, 21):
        lines[f"Count{amount:02d}"] = (NATIVE[amount] + ".", "teacher_short")
    lines["CountTotal00"] = ("하나도 없어요. 숫자로는 영이에요.", "teacher")
    for amount in range(21):
        reading = sino(amount)
        lines[f"MathAnswer{amount:02d}"] = (f"정답은 {reading}{'이에요' if has_batchim(reading) else '예요'}!", "teacher")
    lines["SequencePairs"] = ("숫자가 둘씩 커져요. 두 칸씩 뛰어 세어 볼까요?", "teacher")
    lines["HintSum"] = ("노란 구슬과 파란 구슬을 모두 세어 봐요.", "teacher")
    lines["HintDifference"] = ("흐려진 구슬은 빼고, 남은 노란 구슬만 세어 봐요.", "teacher")
    for amount in range(1, 21):
        lines[f"CountTotal{amount:02d}"] = (f"모두 {COUNTER[amount]} 개예요!", "teacher")

    counters = ["한 개", "두 개", "세 개", "네 개", "다섯 개"]
    for index, label in enumerate(counters, start=1):
        lines[f"GuideAdd{index}"] = (f"반짝이는 블록을 {label} 눌러서 더 담아 볼까요?", "teacher")
        lines[f"GuideRemove{index}"] = (f"반짝이는 블록을 {label} 눌러서 덜어 볼까요?", "teacher")

    for side, word in (("Left", "왼쪽"), ("Right", "오른쪽")):
        for activity, phrase in (("More", "더 많아요"), ("Fewer", "더 적어요"), ("Larger", "더 커요"), ("Smaller", "더 작아요")):
            lines[f"Compare{side}{activity}"] = (f"{word}이 {phrase}!", "teacher")

    names = spoken_names()
    syllable_write = {
        "가": "가를 같이 써 볼까요? 왼쪽에 있는 기역부터 시작해 봐요!",
        "나": "이건 나예요! 천천히 같이 써 볼까요?",
        "다": "이건 다예요! 천천히 같이 써 볼까요?",
        "고": "이건 고예요! 천천히 같이 써 볼까요?",
        "비": "이건 비예요! 천천히 같이 써 볼까요?",
        "나비": "나비를 써 볼까요? 왼쪽에 있는 나부터 시작해요!",
    }
    syllable_name = {
        "가": "이 글자는 가예요.",
        "나": "이 글자는 나예요.",
        "다": "이 글자는 다예요.",
        "고": "이 글자는 고예요.",
        "비": "이 글자는 비예요.",
        "나비": "이 낱말은 나비예요.",
    }
    for path in AUDIO.glob("Write*.ogg"):
        glyph = decode_stem(path.stem[5:])
        if glyph in syllable_write:
            text = syllable_write[glyph]
        elif len(glyph) <= 2 and glyph[0] in CONSONANTS:
            text = f"{names[glyph]}, 천천히 같이 써 볼까요?"
        elif len(glyph) == 1 and glyph in VOWELS:
            text = f"모음 {names[glyph]}, 천천히 같이 써 볼까요?"
        elif glyph.isdigit():
            reading = sino(int(glyph))
            text = f"숫자 {reading}{('을' if has_batchim(reading) else '를')} 같이 써 볼까요?"
        else:
            raise SystemExit(f"no writing line for {path.name} ({glyph})")
        lines[path.stem] = (text, "teacher")

    for path in AUDIO.glob("Name*.ogg"):
        glyph = decode_stem(path.stem[4:])
        if glyph in syllable_name:
            text = syllable_name[glyph]
        elif len(glyph) == 1 and glyph in CONSONANTS:
            text = f"{names[glyph]}이라고 읽어요."
        elif len(glyph) == 1 and glyph in VOWELS:
            text = f"이 글자는 {names[glyph]}예요."
        else:
            raise SystemExit(f"no name line for {path.name} ({glyph})")
        lines[path.stem] = (text, "teacher")

    # Spell the sound, not a description of the glyph or its case.
    names_en = ("A", "bee", "see", "dee", "ee", "eff", "gee", "aitch", "eye", "jay", "kay", "ell", "em",
                "en", "oh", "pea", "cue", "are", "ess", "tea", "you", "vee", "double you", "ex", "why", "zee")
    for letter, name in enumerate(names_en):
        upper = chr(ord("A") + letter)
        lines[f"EnglishLetter{upper}"] = (name + "!", "en")
    words = {
        "Apple": "apple", "Butterfly": "butterfly", "Fox": "fox", "Panda": "panda",
        "Pear": "pear", "Rocket": "rocket", "Strawberry": "strawberry", "Train": "train",
    }
    english = CATALOG.with_name("EnglishLessons.cs").read_text(encoding="utf-8")
    for word in re.findall(r'\("([a-z]+)", "[가-힣]+"\)', english):
        words[word.capitalize()] = word
    for key, word in words.items():
        lines[f"EnglishWord{key}"] = (word, "en")
    # The same page scripts drive the subtitles. Asterisks mark vocabulary, never speech.
    for book in sorted((AUDIO.parent / "Books").glob("*.txt")):
        pages = book.read_text(encoding="utf-8").strip().splitlines()
        translations = (book.parent / "ko" / book.name).read_text(encoding="utf-8").strip().splitlines()
        if len(pages) != 8 or len(translations) != len(pages):
            raise ValueError(f"{book}: expected eight pages")
        for page, script in enumerate(pages):
            sentences_on_page = script.split("|")
            korean = translations[page].split("|")
            if len(sentences_on_page) != 4 or len(korean) != 4:
                raise ValueError(f"{book}:{page + 1}: expected four sentences")
            for beat, marked in enumerate(sentences_on_page):
                if marked.count("*") != (2 if beat % 2 == 0 else 0) or not 3 <= len(marked.split()) <= 6:
                    raise ValueError(f"{book}:{page + 1}: use 3–6 words and mark beats 1 and 3")
                cue = f"Book{book.stem}{page}{beat}"
                lines[cue] = (marked.replace("*", "").strip(), "storybook")
                translation = korean[beat].replace("*", "").strip()
                if not translation:
                    raise ValueError(f"{cue}: empty Korean translation")
                lines[cue + "Ko"] = (translation, "teacher")
                if beat % 2 == 0:
                    word = marked.split("*")[1].strip()
                    lines[cue + "Key"] = (word + ".", "storybook")
                    if beat == 0:
                        target = korean[beat].split("*")[1].strip()
                        lines[cue + "Find"] = (find_prompt(word, target), "storybook")
                        particle = "을" if has_batchim(target) else "를"
                        lines[cue + "FindKo"] = (f"그림에서 {target}{particle} 찾아볼까요?", "teacher")

    # All 56 progressive Hangul syllables + all distractor & word syllables for wrong-choice reading
    named_syllables = {
        "가": "Ga", "나": "Na", "다": "Da", "라": "Ra", "마": "Ma", "바": "Ba", "사": "Sa",
        "아": "A", "자": "Ja", "차": "Cha", "카": "Ka", "타": "Ta", "파": "Pa", "하": "Ha",
    }
    syllable_pool = set(
        "가나다라마바사아자차카타파하"
        "거너더러머버서어저처커터퍼허"
        "고노도로모보소오조초코토포호"
        "구누두루무부수우주추쿠투푸후"
        "기니디리미비시이지치키티피히과비차리소모자마바다"
    )
    # Short consonant readings for wrong-choice feedback on initial-sound games
    for ch in CONSONANTS:
        lines[f"ConsonantU{ord(ch):04X}"] = (f"{names[ch]}.", "teacher_short")

    # All 279 illustrated Korean words from WordCatalog manifest
    if WORD_MANIFEST.exists():
        for entry in json.loads(WORD_MANIFEST.read_text(encoding="utf-8")):
            lines[entry["cue"]] = (f"{entry['word']}.", "teacher_short")
            for ch in entry["word"]:
                if 0xAC00 <= ord(ch) <= 0xD7A3:
                    syllable_pool.add(ch)

    for ch in sorted(syllable_pool):
        cue = named_syllables.get(ch, f"Syl{ord(ch):04X}")
        lines[cue] = (f"{ch}.", "teacher_short")

    return lines


def coverage(lines: dict[str, tuple[str, str]]) -> None:
    assert all(lines[key][1] == lines["ListenInstruction"][1] == "teacher" for key in REACTIONS)
    stale = {p.stem for p in PANDA_AUDIO.glob("*.ogg")} - CHARACTER_CUES
    if stale:
        raise SystemExit(f"obsolete companion overrides: {sorted(stale)}")
    files = {path.stem for path in AUDIO.glob("*.ogg") if path.stem != "Chime"}
    missing = sorted(files - lines.keys())
    if missing:
        raise SystemExit(f"untracked audio files: {missing}")


def tighten_pauses(audio: np.ndarray, max_pause_sec: float = 0.48, target_pause_sec: float = 0.36) -> np.ndarray:
    """Shorten overly long synthetic sentence gaps from TTS without clipping speech tails."""
    win = int(0.01 * SR)
    n_frames = len(audio) // win
    if n_frames < 10:
        return audio
    frames = audio[:n_frames * win].reshape(n_frames, win)
    rms = np.sqrt(np.mean(frames * frames, axis=1))
    silent = rms < 0.0045
    max_frames = int(max_pause_sec / 0.01)
    keep_frames = int(target_pause_sec / 0.01)
    fade = int(0.012 * SR)

    out_chunks: list[np.ndarray] = []
    i = 0
    while i < n_frames:
        if not silent[i]:
            j = i
            while j < n_frames and not silent[j]:
                j += 1
            out_chunks.append(audio[i * win:j * win])
            i = j
        else:
            j = i
            while j < n_frames and silent[j]:
                j += 1
            run = j - i
            if run > max_frames and i > 0 and j < n_frames:
                head = keep_frames // 2
                tail = keep_frames - head
                left = audio[i * win:(i + head) * win].copy()
                right = audio[(j - tail) * win:j * win].copy()
                f = min(fade, len(left), len(right))
                if f > 1:
                    ramp = np.linspace(0, 1, f, dtype=np.float32)
                    left[-f:] *= (1.0 - ramp)
                    right[:f] *= ramp
                out_chunks.append(left)
                out_chunks.append(right)
            else:
                out_chunks.append(audio[i * win:j * win])
            i = j
    tail_rem = audio[n_frames * win:]
    if len(tail_rem):
        out_chunks.append(tail_rem)
    return np.concatenate(out_chunks) if out_chunks else audio


def shape(audio: np.ndarray) -> np.ndarray:
    audio = np.asarray(audio, dtype=np.float32).reshape(-1)
    if audio.size == 0:
        return np.zeros(int(SR * 0.35), dtype=np.float32)
    loud = np.flatnonzero(np.abs(audio) > 0.008)
    if loud.size:
        start = max(0, int(loud[0]) - int(0.055 * SR))
        end = min(audio.size, int(loud[-1]) + int(0.095 * SR))
        audio = audio[start:end]
    audio = tighten_pauses(audio)
    speech = audio[np.abs(audio) > 0.012]
    if speech.size > 8:
        level = float(np.sqrt(np.mean(np.square(speech))))
        if level > 1e-4:
            audio = audio * (0.19 / level)
    peak = float(np.max(np.abs(audio))) if audio.size else 0
    if peak > 0.95:
        audio = audio * (0.95 / peak)
    fade_in = min(int(0.008 * SR), audio.size // 4)
    fade_out = min(int(0.022 * SR), audio.size // 4)
    if fade_in > 1:
        audio[:fade_in] *= np.linspace(0, 1, fade_in, dtype=np.float32)
    if fade_out > 1:
        audio[-fade_out:] *= np.linspace(1, 0, fade_out, dtype=np.float32)
    return audio


def master_and_write_ogg(mp3_path: Path, ogg_path: Path, af: str) -> None:
    ogg_path.parent.mkdir(parents=True, exist_ok=True)
    wav_path = mp3_path.with_suffix(".wav")
    subprocess.run(
        ["ffmpeg", "-y", "-v", "error", "-i", str(mp3_path),
         "-af", af, "-ar", str(SR), "-ac", "1", str(wav_path)],
        check=True,
    )
    audio, _ = sf.read(wav_path, dtype="float32")
    shaped = shape(audio)
    # Vorbis can overshoot even a peak-limited input. Retry from the original PCM.
    for gain in (1.0, .85, .7):
        subprocess.run(
            ["ffmpeg", "-y", "-v", "error", "-f", "f32le", "-ar", str(SR), "-ac", "1", "-i", "pipe:0",
             "-c:a", "libvorbis", "-ar", str(SR), "-ac", "1", "-q:a", "5", str(ogg_path)],
            input=np.ascontiguousarray(shaped * gain, dtype=np.float32).tobytes(),
            check=True,
        )
        decoded, _ = sf.read(ogg_path, dtype="float32")
        if .05 < np.max(np.abs(decoded)) < 1:
            return
    raise ValueError(f"invalid decoded level: {ogg_path}")


async def synth_one(sem: asyncio.Semaphore, text: str, profile: str, target: Path, tmp_dir: Path, tag: str) -> None:
    voice, rate, pitch, af = VOICE_PROFILES[profile]
    mp3_path = tmp_dir / f"{tag}.mp3"
    async with sem:
        for attempt in range(4):
            try:
                await edge_tts.Communicate(text, voice=voice, rate=rate, pitch=pitch, proxy=os.getenv("HTTPS_PROXY")).save(str(mp3_path))
                if mp3_path.exists() and mp3_path.stat().st_size > 200:
                    break
            except Exception:
                if attempt == 3:
                    raise
                await asyncio.sleep(1.5 * (attempt + 1))
    # Publish only fully decoded files so an interrupted job can be resumed.
    staged = target.with_suffix(".partial.ogg")
    await asyncio.to_thread(master_and_write_ogg, mp3_path, staged, af)
    staged.replace(target)


async def render_all(jobs: list[tuple[str, str, Path, str]]) -> None:
    sem = asyncio.Semaphore(8)
    if os.getenv("HTTPS_PROXY"):
        from edge_tts.network import SSL_CTX
        SSL_CTX.load_default_certs()
    failed = []
    completed = 0
    total = len(jobs)
    with tempfile.TemporaryDirectory(prefix="taltalk-voice-") as tmp:
        tmp_dir = Path(tmp)

        async def run_job(text: str, profile: str, target: Path, tag: str) -> None:
            nonlocal completed
            try:
                await synth_one(sem, text, profile, target, tmp_dir, tag)
            except Exception as error:
                failed.append(tag)
                print(tag, type(error).__name__, flush=True)
                return
            completed += 1
            if completed % 25 == 0 or completed == total:
                print(f"{completed}/{total} {tag}", flush=True)

        await asyncio.gather(*(run_job(t, p, out, tag) for t, p, out, tag in jobs))


    if failed:
        raise SystemExit(f"{len(failed)} failed. Retry with --resume.")


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--plan", action="store_true", help="check that every clip has a line")
    parser.add_argument("--limit", type=int, default=0, help="render only the first N clips")
    parser.add_argument("--only-missing", action="store_true", help="render only clips not yet on disk")
    parser.add_argument("--dialogue", action="store_true", help="render Korean sentences, keeping isolated sounds and English unchanged")
    parser.add_argument("--output", type=Path, default=ROOT / "output_audio")
    parser.add_argument("--resume", action="store_true")
    parser.add_argument("--korean", action="store_true")
    args = parser.parse_args()
    lines = sentences()
    coverage(lines)
    if args.plan:
        panda_count = sum(1 for cue in lines if cue in CHARACTER_CUES)
        print(f"{len(lines)} base clips ({panda_count} character cues with Panda variants) cover every clip except Chime")
        return

    jobs: list[tuple[str, str, Path, str]] = []
    out_base = args.output.resolve()
    if out_base == AUDIO.resolve():
        raise ValueError("Use a staging folder")
    out_panda = out_base / "Panda"
    out_base.mkdir(parents=True, exist_ok=True)
    out_panda.mkdir(parents=True, exist_ok=True)

    items = sorted(lines)
    if args.limit:
        items = items[:args.limit]
    for cue in items:
        text, profile = lines[cue]
        if args.korean and profile in ("en", "storybook"):
            continue
        if args.dialogue and profile not in ("teacher", "mori"):
            continue
        if not args.only_missing or not (AUDIO / f"{cue}.ogg").exists():
            jobs.append((text, profile, out_base / f"{cue}.ogg", cue))
        if cue in CHARACTER_CUES:
            if not args.only_missing or not (PANDA_AUDIO / f"{cue}.ogg").exists():
                panda_text = PANDA_CUSTOM_TEXT.get(cue, text)
                jobs.append((panda_text, "panda", out_panda / f"{cue}.ogg", f"Panda_{cue}"))

    import hashlib
    def signature(text, profile):
        return hashlib.sha256(repr((text, VOICE_PROFILES[profile])).encode()).hexdigest()
    manifest = out_base / "scripts.json"
    previous = json.loads(manifest.read_text()) if manifest.exists() else {}
    pending = []
    for job in sorted(jobs, key=lambda j: j[3].startswith("Book")):
        text, profile, path, tag = job
        name = str(path.relative_to(out_base))
        entry = {"text": text, "profile": profile, "signature": signature(text, profile)}
        if not (args.resume and previous.get(name) == entry and path.exists() and path.stat().st_size > 1000):
            path.unlink(missing_ok=True)
            pending.append(job)
        previous[name] = entry
    manifest.write_text(json.dumps(previous, ensure_ascii=False, indent=2))
    asyncio.run(render_all(pending))


if __name__ == "__main__":
    main()
