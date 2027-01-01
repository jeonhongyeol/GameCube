#!/usr/bin/env python3
"""Build Taltalk's illustrated Korean vocabulary catalog and sticker art.

Generates:
1. Crisp 256x256 transparent PNG sticker illustrations under
   ``Taltalk/Assets/Taltalk/Resources/Taltalk/PictureBytes/{PictureKey}.bytes``
   (preserving the 8 bespoke wooden illustrations already shipped in the repo).
2. ``Taltalk/Assets/Taltalk/Core/WordCatalog.cs`` as the single source of truth
   shared by gameplay, tests, audio generation, and verification.
"""

from __future__ import annotations

import json
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[2]
PICTURE_BYTES = ROOT / "Taltalk/Assets/Taltalk/Resources/Taltalk/PictureBytes"
CATALOG_CS = ROOT / "Taltalk/Assets/Taltalk/Core/WordCatalog.cs"
MANIFEST_JSON = ROOT / "tools/words/word_bank.json"
EMOJI_FONT_PATH = "/usr/share/fonts/truetype/noto/NotoColorEmoji.ttf"

# (word, cue, emoji_or_None_for_existing_art, category)
# Existing bespoke wooden-toy illustrations preserved verbatim:
# Butterfly (나비), Apple (사과), Train (기차), Strawberry (딸기),
# MoriPortrait (여우), PandaPortrait (판다), StickerRocket (로켓).
WORDS: list[tuple[str, str, str | None, str]] = [
    # --- Flagship existing bespoke art ---
    ("나비", "Butterfly", None, "animal"),
    ("사과", "Apple", None, "fruit"),
    ("기차", "Train", None, "vehicle"),
    ("딸기", "Strawberry", None, "fruit"),
    ("판다", "PandaPortrait", None, "animal"),
    ("여우", "MoriPortrait", None, "animal"),
    ("로켓", "StickerRocket", None, "vehicle"),

    # --- 가 (starts or ends with 가) ---
    ("가방", "WordGabang", "🎒", "object"),
    ("가위", "WordGawi", "✂️", "object"),
    ("가지", "WordGaji", "🍆", "food"),
    ("가재", "WordGajae", "🦞", "animal"),
    ("가면", "WordGamyeon", "🎭", "object"),
    ("가수", "WordGasu", "🎤", "people"),
    ("가게", "WordGage", "🏪", "nature"),
    ("가을", "WordGaeul", "🍂", "nature"),
    ("요가", "WordYoga", "🧘", "sport"),
    ("화가", "WordHwaga", "🎨", "people"),
    ("가마솥", "WordGamasot", "🫕", "object"),
    ("가을비", "WordGaeulbi", "🌧️", "nature"),
    ("음악가", "WordEumakga", "🎼", "people"),

    # --- 나 (starts or ends with 나) ---
    ("나무", "WordNamu", "🌳", "nature"),
    ("나팔", "WordNapal", "🎺", "music"),
    ("나사", "WordNasa", "🔩", "object"),
    ("하나", "WordHana", "1️⃣", "object"),
    ("나침반", "WordNachimban", "🧭", "object"),
    ("나뭇잎", "WordNamunnip", "🍃", "nature"),
    ("나룻배", "WordNarutbae", "🛶", "vehicle"),
    ("바나나", "WordBanana", "🍌", "fruit"),
    ("소나무", "WordSonamu", "🌲", "nature"),
    ("대나무", "WordDaenamu", "🎋", "nature"),

    # --- 다 (starts or ends with 다) ---
    ("다리", "WordDari", "🌉", "nature"),
    ("다트", "WordDateu", "🎯", "sport"),
    ("바다", "WordBada", "🌊", "nature"),
    ("다람쥐", "WordDaramjwi", "🐿️", "animal"),
    ("다이아", "WordDaia", "💎", "object"),
    ("사이다", "WordSaida", "🥤", "food"),
    ("다육이", "WordDayugi", "🪴", "nature"),
    ("사다리", "WordSadari", "🪜", "object"),

    # --- 라 (starts or ends with 라) ---
    ("라면", "WordRamyeon", "🍜", "food"),
    ("라켓", "WordRaket", "🎾", "sport"),
    ("라마", "WordRama", "🦙", "animal"),
    ("소라", "WordSora", "🐚", "nature"),
    ("라디오", "WordRadio", "📻", "object"),
    ("카메라", "WordKamera", "📷", "object"),
    ("고릴라", "WordGorilla", "🦍", "animal"),
    ("코알라", "WordKoala", "🐨", "animal"),
    ("티아라", "WordTiara", "👑", "object"),

    # --- 마 (starts or ends with 마) ---
    ("마늘", "WordManeul", "🧄", "food"),
    ("마술", "WordMasul", "🪄", "object"),
    ("하마", "WordHama", "🦛", "animal"),
    ("엄마", "WordEomma", "👩", "people"),
    ("악마", "WordAngma", "😈", "people"),
    ("마스크", "WordMaseukeu", "😷", "object"),
    ("마법사", "WordMabeopsa", "🧙", "people"),
    ("마우스", "WordMauseu", "🖱️", "object"),
    ("고구마", "WordGoguma", "🍠", "food"),

    # --- 바 (starts or ends with 바) ---
    ("바지", "WordBaji", "👖", "object"),
    ("바위", "WordBawi", "🪨", "nature"),
    ("바늘", "WordBaneul", "🪡", "object"),
    ("바람", "WordBaram", "💨", "nature"),
    ("바퀴", "WordBakwi", "🛞", "vehicle"),
    ("바구니", "WordBaguni", "🧺", "object"),
    ("바게트", "WordBageteu", "🥖", "food"),
    ("바닷게", "WordBadatge", "🦀", "animal"),

    # --- 사 (starts or ends with 사) ---
    ("사자", "WordSaja", "🦁", "animal"),
    ("사슴", "WordSaseum", "🦌", "animal"),
    ("사탕", "WordSatang", "🍬", "food"),
    ("사막", "WordSamak", "🏜️", "nature"),
    ("사원", "WordSawon", "🛕", "nature"),
    ("주사", "WordJusa", "💉", "object"),
    ("의사", "WordUisa", "🩺", "people"),
    ("천사", "WordCheonsa", "👼", "people"),
    ("요리사", "WordYorisa", "🧑‍🍳", "people"),
    ("간호사", "WordGanhosa", "👩‍⚕️", "people"),

    # --- 아 (starts or ends with 아) ---
    ("아기", "WordAgi", "👶", "people"),
    ("아빠", "WordAppa", "👨", "people"),
    ("아령", "WordAryeong", "🏋️", "sport"),
    ("치아", "WordChia", "🦷", "object"),
    ("아파트", "WordApateu", "🏢", "nature"),
    ("아이스", "WordAiseu", "🧊", "nature"),
    ("코코아", "WordKokoa", "☕", "food"),
    ("아기곰", "WordAgigom", "🧸", "object"),
    ("피아노", "WordPiano", "🎹", "music"),

    # --- 자 (starts or ends with 자) ---
    ("자석", "WordJaseok", "🧲", "object"),
    ("자두", "WordJadu", "🍑", "fruit"),
    ("모자", "WordMoja", "🧢", "object"),
    ("의자", "WordUija", "🪑", "object"),
    ("피자", "WordPija", "🍕", "food"),
    ("감자", "WordGamja", "🥔", "food"),
    ("과자", "WordGwaja", "🍪", "food"),
    ("상자", "WordSangja", "📦", "object"),
    ("왕자", "WordWangja", "🤴", "people"),
    ("자전거", "WordJajeongeo", "🚲", "vehicle"),
    ("자동차", "WordJadongcha", "🚗", "vehicle"),
    ("자물쇠", "WordJamulsoe", "🔒", "object"),

    # --- 차 (starts or ends with 차) ---
    ("차표", "WordChapyo", "🎫", "object"),
    ("녹차", "WordNokcha", "🍵", "food"),
    ("전차", "WordJeoncha", "🚋", "vehicle"),
    ("홍차", "WordHongcha", "🫖", "food"),
    ("소방차", "WordSobangcha", "🚒", "vehicle"),
    ("구급차", "WordGugeupcha", "🚑", "vehicle"),
    ("경찰차", "WordGyeongchalcha", "🚓", "vehicle"),

    # --- 카 (starts or ends with 카) ---
    ("카드", "WordKadeu", "💳", "object"),
    ("카레", "WordKare", "🍛", "food"),
    ("카트", "WordKateu", "🛒", "object"),
    ("파카", "WordPaka", "🧥", "object"),
    ("카카오", "WordKakao", "🍫", "food"),
    ("알파카", "WordAlpaka", "🐑", "animal"),
    ("카라반", "WordKaraban", "🚐", "vehicle"),

    # --- 타 (starts or ends with 타) ---
    ("타코", "WordTako", "🌮", "food"),
    ("타워", "WordTawo", "🗼", "nature"),
    ("기타", "WordGita", "🎸", "music"),
    ("치타", "WordChita", "🐆", "animal"),
    ("산타", "WordSanta", "🎅", "people"),
    ("낙타", "WordNakta", "🐪", "animal"),
    ("타이어", "WordTaieo", "⚙️", "object"),
    ("파스타", "WordPaseuta", "🍝", "food"),
    ("타르트", "WordTareuteu", "🥧", "food"),
    ("타자기", "WordTajagi", "⌨️", "object"),

    # --- 파 (starts or ends with 파) ---
    ("파도", "WordPado", "🏄", "nature"),
    ("파리", "WordPari", "🪰", "animal"),
    ("파전", "WordPajeon", "🥞", "food"),
    ("소파", "WordSopa", "🛋️", "object"),
    ("양파", "WordYangpa", "🧅", "food"),
    ("대파", "WordDaepa", "🥬", "food"),
    ("파우치", "WordPauchi", "👝", "object"),
    ("파슬리", "WordPaseulli", "🌿", "nature"),

    # --- 하 (starts or ends with 하) ---
    ("하늘", "WordHaneul", "🌤️", "nature"),
    ("하트", "WordHateu", "❤️", "object"),
    ("하프", "WordHapeu", "🪕", "music"),
    ("하키", "WordHaki", "🏒", "sport"),
    ("은하", "WordEunha", "🌌", "nature"),
    ("하품", "WordHapum", "🥱", "people"),
    ("하우스", "WordHauseu", "🏠", "nature"),
    ("하얀눈", "WordHayannun", "❄️", "nature"),

    # --- 거~허 (ㅓ-row coverage & everyday favorites) ---
    ("거미", "WordGeomi", "🕷️", "animal"),
    ("거울", "WordGeoul", "🪞", "object"),
    ("거북이", "WordGeobugi", "🐢", "animal"),
    ("너구리", "WordNeoguri", "🦝", "animal"),
    ("더위", "WordDeowi", "☀️", "nature"),
    ("머리", "WordMeori", "💆", "people"),
    ("머핀", "WordMeopin", "🧁", "food"),
    ("버섯", "WordBeoseot", "🍄", "food"),
    ("버스", "WordBeoseu", "🚌", "vehicle"),
    ("버터", "WordBeoteo", "🧈", "food"),
    ("선물", "WordSeonmul", "🎁", "object"),
    ("서랍", "WordSeorap", "🗄️", "object"),
    ("어묵", "WordEomuk", "🍢", "food"),
    ("어린이", "WordEorini", "🧒", "people"),
    ("저울", "WordJeoul", "⚖️", "object"),
    ("젓가락", "WordJeotgarak", "🥢", "object"),
    ("처마", "WordCheoma", "🏯", "nature"),
    ("커피", "WordKeopi", "🧋", "food"),
    ("터널", "WordTeoneol", "🚇", "vehicle"),
    ("퍼즐", "WordPeojeul", "🧩", "object"),
    ("허리띠", "WordHeoritti", "🥋", "object"),

    # --- 고~호 (ㅗ-row coverage & beloved kid nouns) ---
    ("고래", "WordGorae", "🐳", "animal"),
    ("고추", "WordGochu", "🌶️", "food"),
    ("고양이", "WordGoyangi", "🐱", "animal"),
    ("노래", "WordNorae", "🎵", "music"),
    ("노트북", "WordNoteubuk", "💻", "object"),
    ("도넛", "WordDoneot", "🍩", "food"),
    ("도끼", "WordDokki", "🪓", "object"),
    ("도토리", "WordDotori", "🌰", "nature"),
    ("로봇", "WordRobot", "🤖", "object"),
    ("보석", "WordBoseok", "💍", "object"),
    ("보트", "WordBoteu", "🚤", "vehicle"),
    ("오리", "WordOri", "🦆", "animal"),
    ("오이", "WordOi", "🥒", "food"),
    ("오징어", "WordOjingeo", "🦑", "animal"),
    ("오렌지", "WordOrenji", "🍊", "fruit"),
    ("조개", "WordJogae", "🦪", "animal"),
    ("초밥", "WordChobap", "🍣", "food"),
    ("촛불", "WordChotbul", "🕯️", "object"),
    ("초콜릿", "WordChokollit", "🍬", "food"),
    ("코끼리", "WordKokkiri", "🐘", "animal"),
    ("토끼", "WordTokki", "🐰", "animal"),
    ("토마토", "WordTomato", "🍅", "food"),
    ("토성", "WordToseong", "🪐", "nature"),
    ("포도", "WordPodo", "🍇", "fruit"),
    ("포크", "WordPokeu", "🍴", "object"),
    ("호박", "WordHobak", "🎃", "food"),
    ("호두", "WordHodu", "🥜", "food"),
    ("호랑이", "WordHorangi", "🐯", "animal"),

    # --- 구~후 (ㅜ-row coverage) ---
    ("구름", "WordGureum", "☁️", "nature"),
    ("구두", "WordGudu", "👞", "object"),
    ("두부", "WordDubu", "🧊", "food"),
    ("두꺼비", "WordDukkeobi", "🐸", "animal"),
    ("무지개", "WordMujigae", "🌈", "nature"),
    ("부엉이", "WordBueongi", "🦉", "animal"),
    ("부채", "WordBuchae", "🪭", "object"),
    ("수박", "WordSubak", "🍉", "fruit"),
    ("수건", "WordSugeon", "🧣", "object"),
    ("우산", "WordUsan", "☂️", "object"),
    ("우유", "WordUyu", "🥛", "food"),
    ("우주선", "WordUjuseon", "🛸", "vehicle"),
    ("주스", "WordJuseu", "🧃", "food"),
    ("주사위", "WordJusawi", "🎲", "object"),
    ("주전자", "WordJujeonja", "🫖", "object"),
    ("쿠키", "WordKuki", "🥨", "food"),
    ("투구", "WordTugu", "🪖", "object"),
    ("푸딩", "WordPuding", "🍮", "food"),

    # --- Extra beloved 2- & 3-syllable words (animals, fruits, toys, transport, nature) ---
    ("기린", "WordGirin", "🦒", "animal"),
    ("펭귄", "WordPenggwin", "🐧", "animal"),
    ("문어", "WordMuneo", "🐙", "animal"),
    ("홍학", "WordHonghak", "🦩", "animal"),
    ("꿀벌", "WordKkulbeol", "🐝", "animal"),
    ("강아지", "WordGangaji", "🐶", "animal"),
    ("병아리", "WordByeongari", "🐥", "animal"),
    ("원숭이", "WordWonsungi", "🐵", "animal"),
    ("달팽이", "WordDalpaengi", "🐌", "animal"),
    ("물고기", "WordMulgogi", "🐠", "animal"),
    ("앵무새", "WordAengmusae", "🦜", "animal"),
    ("잠자리", "WordJamjari", "🪲", "animal"),
    ("망고", "WordMango", "🥭", "fruit"),
    ("체리", "WordCheri", "🍒", "fruit"),
    ("레몬", "WordRemon", "🍋", "fruit"),
    ("키위", "WordKiwi", "🥝", "fruit"),
    ("멜론", "WordMellon", "🍈", "fruit"),
    ("복숭아", "WordBoksunga", "🍑", "fruit"),
    ("옥수수", "WordOksusu", "🌽", "food"),
    ("당근", "WordDanggeun", "🥕", "food"),
    ("식빵", "WordSikppang", "🍞", "food"),
    ("와플", "WordWapeul", "🧇", "food"),
    ("팝콘", "WordPapkon", "🍿", "food"),
    ("김밥", "WordGimbap", "🍙", "food"),
    ("케이크", "WordKeikeu", "🎂", "food"),
    ("햄버거", "WordHaembeogeo", "🍔", "food"),
    ("비행기", "WordBihaenggi", "✈️", "vehicle"),
    ("잠수함", "WordJamsuham", "🚢", "vehicle"),
    ("열기구", "WordYeolgigu", "🎈", "vehicle"),
    ("트랙터", "WordTeuraekteo", "🚜", "vehicle"),
    ("스쿠터", "WordSeukuteo", "🛵", "vehicle"),
    ("택시", "WordTaeksi", "🚕", "vehicle"),
    ("풍선", "WordPungseon", "🎈", "object"),
    ("리본", "WordRibon", "🎀", "object"),
    ("왕관", "WordWanggwan", "👑", "object"),
    ("안경", "WordAngyeong", "👓", "object"),
    ("시계", "WordSigye", "⏰", "object"),
    ("열쇠", "WordYeolsoe", "🔑", "object"),
    ("연필", "WordYeonpil", "✏️", "object"),
    ("침대", "WordChimdae", "🛏️", "object"),
    ("칫솔", "WordChitsol", "🪥", "object"),
    ("비누", "WordBinu", "🧼", "object"),
    ("냄비", "WordNaembi", "🍲", "object"),
    ("접시", "WordJeopsi", "🍽️", "object"),
    ("숟가락", "WordSutgarak", "🥄", "object"),
    ("돋보기", "WordDotbogi", "🔍", "object"),
    ("망원경", "WordMangwongyeong", "🔭", "object"),
    ("손전등", "WordSonjeondeung", "🔦", "object"),
    ("건전지", "WordGeonjeonji", "🔋", "object"),
    ("헤드폰", "WordHedeupon", "🎧", "music"),
    ("드럼", "WordDeureom", "🥁", "music"),
    ("축구공", "WordChukgugong", "⚽", "sport"),
    ("농구공", "WordNonggugong", "🏀", "sport"),
    ("야구공", "WordYagugong", "⚾", "sport"),
    ("볼링공", "WordBollinggong", "🎳", "sport"),
    ("트로피", "WordTeuropi", "🏆", "sport"),
    ("메달", "WordMedal", "🏅", "sport"),
    ("텐트", "WordTenteu", "⛺", "nature"),
    ("화산", "WordHwasan", "🌋", "nature"),
    ("등대", "WordDeungdae", "🗼", "nature"),
    ("눈사람", "WordNunsaram", "⛄", "nature"),
    ("선인장", "WordSeoninjang", "🌵", "nature"),
    ("장미", "WordJangmi", "🌹", "nature"),
    ("튤립", "WordTyullip", "🌷", "nature"),
    ("연꽃", "WordYeonkkot", "🪷", "nature"),
    ("태양", "WordTaeyang", "🌞", "nature"),
    ("달님", "WordDallim", "🌙", "nature"),
    ("지구", "WordJigu", "🌍", "nature"),
    ("번개", "WordBeongae", "⚡", "nature"),
    ("빗방울", "WordBitbangul", "💧", "nature"),
    ("달력", "WordDallyeok", "📅", "object"),
    ("편지", "WordPyeonji", "✉️", "object"),
    ("지갑", "WordJigap", "👛", "object"),
    ("전구", "WordJeongu", "💡", "object"),
    ("목도리", "WordMokdori", "🧣", "object"),
    ("지우개", "WordJiugae", "🧽", "object"),
    ("실로폰", "WordSillopon", "🎼", "music"),
]


def render_sticker(font: ImageFont.FreeTypeFont, emoji_char: str, size: int = 256) -> Image.Image:
    raw = Image.new("RGBA", (220, 220), (0, 0, 0, 0))
    d = ImageDraw.Draw(raw)
    d.text((110, 110), emoji_char, font=font, anchor="mm", embedded_color=True)
    bbox = raw.getbbox()
    if not bbox:
        raise RuntimeError(f"Blank glyph for emoji {emoji_char!r}")
    cropped = raw.crop(bbox)
    w, h = cropped.size
    if w < 16 or h < 16:
        raise RuntimeError(f"Suspiciously small glyph ({w}x{h}) for {emoji_char!r}")
    inner = int(size * 0.78)
    scale = min(inner / w, inner / h)
    nw, nh = max(1, int(round(w * scale))), max(1, int(round(h * scale)))
    resized = cropped.resize((nw, nh), Image.Resampling.LANCZOS)

    canvas = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    ox = (size - nw) // 2
    oy = (size - nh) // 2 - 4

    alpha = resized.split()[3]
    shadow = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    shadow_layer = Image.new("RGBA", (nw, nh), (92, 58, 34, 72))
    shadow.paste(shadow_layer, (ox, oy + 10), alpha)
    shadow = shadow.filter(ImageFilter.GaussianBlur(7))

    halo_mask = Image.new("L", (size, size), 0)
    halo_mask.paste(alpha, (ox, oy))
    halo_mask = halo_mask.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(1.5))
    halo = Image.new("RGBA", (size, size), (255, 252, 242, 235))
    halo.putalpha(halo_mask)

    canvas = Image.alpha_composite(canvas, shadow)
    canvas = Image.alpha_composite(canvas, halo)
    canvas.paste(resized, (ox, oy), resized)
    return canvas


def main() -> None:
    # Validate uniqueness, syllable lengths, and coverage
    seen_words: set[str] = set()
    seen_cues: set[str] = set()
    for word, cue, emoji, cat in WORDS:
        assert len(word) in (2, 3), f"Word must be 2 or 3 syllables: {word}"
        assert all("가" <= ch <= "힣" for ch in word), f"Non-Hangul char in {word}"
        assert word not in seen_words, f"Duplicate word: {word}"
        assert cue not in seen_cues, f"Duplicate cue: {cue}"
        seen_words.add(word)
        seen_cues.add(cue)

    # Check coverage of all 14 core syllables 가~하 (starts or ends with!)
    core14 = list("가나다라마바사아자차카타파하")
    for syl in core14:
        matches = [w for w, _, _, _ in WORDS if w.startswith(syl) or w.endswith(syl)]
        two = [w for w in matches if len(w) == 2]
        three = [w for w in matches if len(w) == 3]
        assert len(matches) >= 6, f"Not enough start/end matches for {syl}: {matches}"
        assert len(two) >= 2 and len(three) >= 2, f"Need both 2- & 3-syllable words for {syl}: 2={two}, 3={three}"
        print(f"  {syl}: {len(matches):2d} words (2-syl: {len(two)}, 3-syl: {len(three)}) -> {', '.join(matches[:6])}")

    # Render all new sticker PNGs
    font = ImageFont.truetype(EMOJI_FONT_PATH, 109)
    PICTURE_BYTES.mkdir(parents=True, exist_ok=True)
    aliases = []
    owners = {}
    rendered = 0
    failed = []
    for word, cue, emoji, cat in WORDS:
        out = PICTURE_BYTES / f"{cue}.bytes"
        if emoji is None:
            assert out.exists(), f"Missing existing bespoke art: {out}"
            continue
        owner = owners.setdefault(emoji, cue)
        if owner != cue:
            aliases.append(f'            "{cue}" => "{owner}",')
            continue
        try:
            img = render_sticker(font, emoji, 256)
            img.save(out, format="PNG", optimize=True)
            rendered += 1
        except Exception as exc:
            failed.append((word, cue, emoji, str(exc)))

    if failed:
        for item in failed:
            print("FAILED:", item)
        raise SystemExit(f"{len(failed)} emoji renders failed!")

    two_count = sum(1 for w, _, _, _ in WORDS if len(w) == 2)
    three_count = sum(1 for w, _, _, _ in WORDS if len(w) == 3)
    print(f"\nTotal words: {len(WORDS)} (2-syllable: {two_count}, 3-syllable: {three_count}), rendered {rendered} PNG stickers.")

    # Save manifest JSON for audio build script
    manifest = [{"word": w, "cue": c, "category": cat} for w, c, _, cat in WORDS]
    MANIFEST_JSON.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

    # Emit C# WordCatalog.cs
    entries = []
    for w, c, _, cat in WORDS:
        entries.append(f'            new WordEntry("{w}", "{c}", "{cat}"),')

    cs = """using System;
using System.Collections.Generic;
using System.Linq;

namespace Taltalk.Core
{
    public sealed class WordEntry
    {
        public string Word { get; }
        public string Cue { get; }
        public string Category { get; }
        public int Length => Word.Length;
        public char FirstSyllable => Word[0];
        public char LastSyllable => Word[Word.Length - 1];
        public char InitialConsonant => HangulPhonetics.InitialConsonant(Word[0]);

        public WordEntry(string word, string cue, string category)
        {
            Word = word;
            Cue = cue;
            Category = category;
        }

        public bool StartsOrEndsWith(char syllable) => FirstSyllable == syllable || LastSyllable == syllable;
    }

    public static class HangulPhonetics
    {
        public const string Consonants = "ㄱㄴㄷㄹㅁㅂㅅㅇㅈㅊㅋㅌㅍㅎ";
        private static readonly char[] Choseong =
        {
            'ㄱ', 'ㄲ', 'ㄴ', 'ㄷ', 'ㄸ', 'ㄹ', 'ㅁ', 'ㅂ', 'ㅃ', 'ㅅ', 'ㅆ', 'ㅇ', 'ㅈ', 'ㅉ', 'ㅊ', 'ㅋ', 'ㅌ', 'ㅍ', 'ㅎ'
        };

        public static char InitialConsonant(char syllable)
        {
            int code = syllable - 0xAC00;
            if (code < 0 || code > 11171) return syllable;
            char c = Choseong[code / 588];
            return c switch
            {
                'ㄲ' => 'ㄱ',
                'ㄸ' => 'ㄷ',
                'ㅃ' => 'ㅂ',
                'ㅆ' => 'ㅅ',
                'ㅉ' => 'ㅈ',
                _ => c
            };
        }

        public static string SyllableCue(char syllable)
        {
            return syllable switch
            {
                '가' => "Ga",
                '나' => "Na",
                '다' => "Da",
                '라' => "Ra",
                '마' => "Ma",
                '바' => "Ba",
                '사' => "Sa",
                '아' => "A",
                '자' => "Ja",
                '차' => "Cha",
                '카' => "Ka",
                '타' => "Ta",
                '파' => "Pa",
                '하' => "Ha",
                _ => "Syl" + ((int)syllable).ToString("X4")
            };
        }
    }

    public static class WordCatalog
    {
        // Share identical illustrations while keeping distinct narration keys.
        public static string PictureKey(string cue) => cue switch
        {
""" + "\n".join(aliases) + """
            _ => cue
        };

        private static readonly WordEntry[] Entries =
        {
""" + "\n".join(entries) + """
        };

        public static IReadOnlyList<WordEntry> All { get; } = Array.AsReadOnly(Entries);

        private static readonly Dictionary<string, WordEntry> ByCueMap = Entries.ToDictionary(e => e.Cue);
        private static readonly Dictionary<string, WordEntry> ByWordMap = Entries.ToDictionary(e => e.Word);

        public static WordEntry ByCue(string cue) =>
            cue != null && ByCueMap.TryGetValue(cue, out var entry) ? entry : null;

        public static WordEntry ByWord(string word) =>
            word != null && ByWordMap.TryGetValue(word, out var entry) ? entry : null;

        public static IReadOnlyList<WordEntry> StartingOrEndingWith(char syllable) =>
            Entries.Where(e => e.StartsOrEndsWith(syllable)).ToArray();

        public static IReadOnlyList<WordEntry> WithInitialConsonant(char consonant) =>
            Entries.Where(e => e.InitialConsonant == consonant).ToArray();

        // Pick a word strictly starting or ending with `syllable` (falling back to containing
        // or matching initial consonant only for rarer non-ㅏ vowels when needed).
        public static WordEntry PickForSyllable(char syllable, int variant, bool preferThreeSyllables)
        {
            var exact = Entries.Where(e => e.StartsOrEndsWith(syllable)).ToArray();
            if (exact.Length == 0)
                exact = Entries.Where(e => e.Word.IndexOf(syllable) >= 0).ToArray();
            if (exact.Length == 0)
            {
                char initial = HangulPhonetics.InitialConsonant(syllable);
                exact = Entries.Where(e => e.InitialConsonant == initial).ToArray();
            }
            var preferred = preferThreeSyllables
                ? exact.Where(e => e.Length == 3).ToArray()
                : exact.Where(e => e.Length == 2).ToArray();
            var pool = preferred.Length > 0 ? preferred : exact;
            if (pool.Length == 0) pool = Entries;
            return pool[Math.Abs(variant % pool.Length)];
        }

        public static string[] SyllableDistractors(char answer, int seed)
        {
            const string pool = "가나다라마바사아자차카타파하고노도로모보소오조초코토포호구누두루무부수우주추쿠투푸후기니디리미비시이지치키티피히과비차리소모자마바다";
            var list = new List<string>(2);
            int start = Math.Abs(unchecked(seed * 7 + answer) % pool.Length);
            for (int step = 0; step < pool.Length && list.Count < 2; step++)
            {
                char candidate = pool[(start + step * 5) % pool.Length];
                string s = candidate.ToString();
                if (candidate != answer && !list.Contains(s)) list.Add(s);
            }
            return list.ToArray();
        }

        public static WordEntry[] WordDistractors(WordEntry target, int seed)
        {
            var list = new List<WordEntry>(2);
            int start = Math.Abs(unchecked(seed * 13 + target.Word[0]) % Entries.Length);
            for (int step = 0; step < Entries.Length && list.Count < 2; step++)
            {
                var candidate = Entries[(start + step * 11) % Entries.Length];
                if (candidate.Word != target.Word && PictureKey(candidate.Cue) != PictureKey(target.Cue) &&
                    !list.Any(x => PictureKey(x.Cue) == PictureKey(candidate.Cue)))
                    list.Add(candidate);
            }
            return list.ToArray();
        }
    }
}
"""
    CATALOG_CS.write_text(cs, encoding="utf-8")
    print(f"Wrote {CATALOG_CS} and {MANIFEST_JSON}")


if __name__ == "__main__":
    main()
