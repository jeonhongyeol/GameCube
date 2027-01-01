using System;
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
            "WordChokollit" => "WordSatang",
            "WordDubu" => "WordAiseu",
            "WordJujeonja" => "WordHongcha",
            "WordBoksunga" => "WordJadu",
            "WordPungseon" => "WordYeolgigu",
            "WordWanggwan" => "WordTiara",
            "WordDeungdae" => "WordTawo",
            "WordMokdori" => "WordSugeon",
            "WordSillopon" => "WordEumakga",
            _ => cue
        };

        private static readonly WordEntry[] Entries =
        {
            new WordEntry("나비", "Butterfly", "animal"),
            new WordEntry("사과", "Apple", "fruit"),
            new WordEntry("기차", "Train", "vehicle"),
            new WordEntry("딸기", "Strawberry", "fruit"),
            new WordEntry("판다", "PandaPortrait", "animal"),
            new WordEntry("여우", "MoriPortrait", "animal"),
            new WordEntry("로켓", "StickerRocket", "vehicle"),
            new WordEntry("가방", "WordGabang", "object"),
            new WordEntry("가위", "WordGawi", "object"),
            new WordEntry("가지", "WordGaji", "food"),
            new WordEntry("가재", "WordGajae", "animal"),
            new WordEntry("가면", "WordGamyeon", "object"),
            new WordEntry("가수", "WordGasu", "people"),
            new WordEntry("가게", "WordGage", "nature"),
            new WordEntry("가을", "WordGaeul", "nature"),
            new WordEntry("요가", "WordYoga", "sport"),
            new WordEntry("화가", "WordHwaga", "people"),
            new WordEntry("가마솥", "WordGamasot", "object"),
            new WordEntry("가을비", "WordGaeulbi", "nature"),
            new WordEntry("음악가", "WordEumakga", "people"),
            new WordEntry("나무", "WordNamu", "nature"),
            new WordEntry("나팔", "WordNapal", "music"),
            new WordEntry("나사", "WordNasa", "object"),
            new WordEntry("하나", "WordHana", "object"),
            new WordEntry("나침반", "WordNachimban", "object"),
            new WordEntry("나뭇잎", "WordNamunnip", "nature"),
            new WordEntry("나룻배", "WordNarutbae", "vehicle"),
            new WordEntry("바나나", "WordBanana", "fruit"),
            new WordEntry("소나무", "WordSonamu", "nature"),
            new WordEntry("대나무", "WordDaenamu", "nature"),
            new WordEntry("다리", "WordDari", "nature"),
            new WordEntry("다트", "WordDateu", "sport"),
            new WordEntry("바다", "WordBada", "nature"),
            new WordEntry("다람쥐", "WordDaramjwi", "animal"),
            new WordEntry("다이아", "WordDaia", "object"),
            new WordEntry("사이다", "WordSaida", "food"),
            new WordEntry("다육이", "WordDayugi", "nature"),
            new WordEntry("사다리", "WordSadari", "object"),
            new WordEntry("라면", "WordRamyeon", "food"),
            new WordEntry("라켓", "WordRaket", "sport"),
            new WordEntry("라마", "WordRama", "animal"),
            new WordEntry("소라", "WordSora", "nature"),
            new WordEntry("라디오", "WordRadio", "object"),
            new WordEntry("카메라", "WordKamera", "object"),
            new WordEntry("고릴라", "WordGorilla", "animal"),
            new WordEntry("코알라", "WordKoala", "animal"),
            new WordEntry("티아라", "WordTiara", "object"),
            new WordEntry("마늘", "WordManeul", "food"),
            new WordEntry("마술", "WordMasul", "object"),
            new WordEntry("하마", "WordHama", "animal"),
            new WordEntry("엄마", "WordEomma", "people"),
            new WordEntry("악마", "WordAngma", "people"),
            new WordEntry("마스크", "WordMaseukeu", "object"),
            new WordEntry("마법사", "WordMabeopsa", "people"),
            new WordEntry("마우스", "WordMauseu", "object"),
            new WordEntry("고구마", "WordGoguma", "food"),
            new WordEntry("바지", "WordBaji", "object"),
            new WordEntry("바위", "WordBawi", "nature"),
            new WordEntry("바늘", "WordBaneul", "object"),
            new WordEntry("바람", "WordBaram", "nature"),
            new WordEntry("바퀴", "WordBakwi", "vehicle"),
            new WordEntry("바구니", "WordBaguni", "object"),
            new WordEntry("바게트", "WordBageteu", "food"),
            new WordEntry("바닷게", "WordBadatge", "animal"),
            new WordEntry("사자", "WordSaja", "animal"),
            new WordEntry("사슴", "WordSaseum", "animal"),
            new WordEntry("사탕", "WordSatang", "food"),
            new WordEntry("사막", "WordSamak", "nature"),
            new WordEntry("사원", "WordSawon", "nature"),
            new WordEntry("주사", "WordJusa", "object"),
            new WordEntry("의사", "WordUisa", "people"),
            new WordEntry("천사", "WordCheonsa", "people"),
            new WordEntry("요리사", "WordYorisa", "people"),
            new WordEntry("간호사", "WordGanhosa", "people"),
            new WordEntry("아기", "WordAgi", "people"),
            new WordEntry("아빠", "WordAppa", "people"),
            new WordEntry("아령", "WordAryeong", "sport"),
            new WordEntry("치아", "WordChia", "object"),
            new WordEntry("아파트", "WordApateu", "nature"),
            new WordEntry("아이스", "WordAiseu", "nature"),
            new WordEntry("코코아", "WordKokoa", "food"),
            new WordEntry("아기곰", "WordAgigom", "object"),
            new WordEntry("피아노", "WordPiano", "music"),
            new WordEntry("자석", "WordJaseok", "object"),
            new WordEntry("자두", "WordJadu", "fruit"),
            new WordEntry("모자", "WordMoja", "object"),
            new WordEntry("의자", "WordUija", "object"),
            new WordEntry("피자", "WordPija", "food"),
            new WordEntry("감자", "WordGamja", "food"),
            new WordEntry("과자", "WordGwaja", "food"),
            new WordEntry("상자", "WordSangja", "object"),
            new WordEntry("왕자", "WordWangja", "people"),
            new WordEntry("자전거", "WordJajeongeo", "vehicle"),
            new WordEntry("자동차", "WordJadongcha", "vehicle"),
            new WordEntry("자물쇠", "WordJamulsoe", "object"),
            new WordEntry("차표", "WordChapyo", "object"),
            new WordEntry("녹차", "WordNokcha", "food"),
            new WordEntry("전차", "WordJeoncha", "vehicle"),
            new WordEntry("홍차", "WordHongcha", "food"),
            new WordEntry("소방차", "WordSobangcha", "vehicle"),
            new WordEntry("구급차", "WordGugeupcha", "vehicle"),
            new WordEntry("경찰차", "WordGyeongchalcha", "vehicle"),
            new WordEntry("카드", "WordKadeu", "object"),
            new WordEntry("카레", "WordKare", "food"),
            new WordEntry("카트", "WordKateu", "object"),
            new WordEntry("파카", "WordPaka", "object"),
            new WordEntry("카카오", "WordKakao", "food"),
            new WordEntry("알파카", "WordAlpaka", "animal"),
            new WordEntry("카라반", "WordKaraban", "vehicle"),
            new WordEntry("타코", "WordTako", "food"),
            new WordEntry("타워", "WordTawo", "nature"),
            new WordEntry("기타", "WordGita", "music"),
            new WordEntry("치타", "WordChita", "animal"),
            new WordEntry("산타", "WordSanta", "people"),
            new WordEntry("낙타", "WordNakta", "animal"),
            new WordEntry("타이어", "WordTaieo", "object"),
            new WordEntry("파스타", "WordPaseuta", "food"),
            new WordEntry("타르트", "WordTareuteu", "food"),
            new WordEntry("타자기", "WordTajagi", "object"),
            new WordEntry("파도", "WordPado", "nature"),
            new WordEntry("파리", "WordPari", "animal"),
            new WordEntry("파전", "WordPajeon", "food"),
            new WordEntry("소파", "WordSopa", "object"),
            new WordEntry("양파", "WordYangpa", "food"),
            new WordEntry("대파", "WordDaepa", "food"),
            new WordEntry("파우치", "WordPauchi", "object"),
            new WordEntry("파슬리", "WordPaseulli", "nature"),
            new WordEntry("하늘", "WordHaneul", "nature"),
            new WordEntry("하트", "WordHateu", "object"),
            new WordEntry("하프", "WordHapeu", "music"),
            new WordEntry("하키", "WordHaki", "sport"),
            new WordEntry("은하", "WordEunha", "nature"),
            new WordEntry("하품", "WordHapum", "people"),
            new WordEntry("하우스", "WordHauseu", "nature"),
            new WordEntry("하얀눈", "WordHayannun", "nature"),
            new WordEntry("거미", "WordGeomi", "animal"),
            new WordEntry("거울", "WordGeoul", "object"),
            new WordEntry("거북이", "WordGeobugi", "animal"),
            new WordEntry("너구리", "WordNeoguri", "animal"),
            new WordEntry("더위", "WordDeowi", "nature"),
            new WordEntry("머리", "WordMeori", "people"),
            new WordEntry("머핀", "WordMeopin", "food"),
            new WordEntry("버섯", "WordBeoseot", "food"),
            new WordEntry("버스", "WordBeoseu", "vehicle"),
            new WordEntry("버터", "WordBeoteo", "food"),
            new WordEntry("선물", "WordSeonmul", "object"),
            new WordEntry("서랍", "WordSeorap", "object"),
            new WordEntry("어묵", "WordEomuk", "food"),
            new WordEntry("어린이", "WordEorini", "people"),
            new WordEntry("저울", "WordJeoul", "object"),
            new WordEntry("젓가락", "WordJeotgarak", "object"),
            new WordEntry("처마", "WordCheoma", "nature"),
            new WordEntry("커피", "WordKeopi", "food"),
            new WordEntry("터널", "WordTeoneol", "vehicle"),
            new WordEntry("퍼즐", "WordPeojeul", "object"),
            new WordEntry("허리띠", "WordHeoritti", "object"),
            new WordEntry("고래", "WordGorae", "animal"),
            new WordEntry("고추", "WordGochu", "food"),
            new WordEntry("고양이", "WordGoyangi", "animal"),
            new WordEntry("노래", "WordNorae", "music"),
            new WordEntry("노트북", "WordNoteubuk", "object"),
            new WordEntry("도넛", "WordDoneot", "food"),
            new WordEntry("도끼", "WordDokki", "object"),
            new WordEntry("도토리", "WordDotori", "nature"),
            new WordEntry("로봇", "WordRobot", "object"),
            new WordEntry("보석", "WordBoseok", "object"),
            new WordEntry("보트", "WordBoteu", "vehicle"),
            new WordEntry("오리", "WordOri", "animal"),
            new WordEntry("오이", "WordOi", "food"),
            new WordEntry("오징어", "WordOjingeo", "animal"),
            new WordEntry("오렌지", "WordOrenji", "fruit"),
            new WordEntry("조개", "WordJogae", "animal"),
            new WordEntry("초밥", "WordChobap", "food"),
            new WordEntry("촛불", "WordChotbul", "object"),
            new WordEntry("초콜릿", "WordChokollit", "food"),
            new WordEntry("코끼리", "WordKokkiri", "animal"),
            new WordEntry("토끼", "WordTokki", "animal"),
            new WordEntry("토마토", "WordTomato", "food"),
            new WordEntry("토성", "WordToseong", "nature"),
            new WordEntry("포도", "WordPodo", "fruit"),
            new WordEntry("포크", "WordPokeu", "object"),
            new WordEntry("호박", "WordHobak", "food"),
            new WordEntry("호두", "WordHodu", "food"),
            new WordEntry("호랑이", "WordHorangi", "animal"),
            new WordEntry("구름", "WordGureum", "nature"),
            new WordEntry("구두", "WordGudu", "object"),
            new WordEntry("두부", "WordDubu", "food"),
            new WordEntry("두꺼비", "WordDukkeobi", "animal"),
            new WordEntry("무지개", "WordMujigae", "nature"),
            new WordEntry("부엉이", "WordBueongi", "animal"),
            new WordEntry("부채", "WordBuchae", "object"),
            new WordEntry("수박", "WordSubak", "fruit"),
            new WordEntry("수건", "WordSugeon", "object"),
            new WordEntry("우산", "WordUsan", "object"),
            new WordEntry("우유", "WordUyu", "food"),
            new WordEntry("우주선", "WordUjuseon", "vehicle"),
            new WordEntry("주스", "WordJuseu", "food"),
            new WordEntry("주사위", "WordJusawi", "object"),
            new WordEntry("주전자", "WordJujeonja", "object"),
            new WordEntry("쿠키", "WordKuki", "food"),
            new WordEntry("투구", "WordTugu", "object"),
            new WordEntry("푸딩", "WordPuding", "food"),
            new WordEntry("기린", "WordGirin", "animal"),
            new WordEntry("펭귄", "WordPenggwin", "animal"),
            new WordEntry("문어", "WordMuneo", "animal"),
            new WordEntry("홍학", "WordHonghak", "animal"),
            new WordEntry("꿀벌", "WordKkulbeol", "animal"),
            new WordEntry("강아지", "WordGangaji", "animal"),
            new WordEntry("병아리", "WordByeongari", "animal"),
            new WordEntry("원숭이", "WordWonsungi", "animal"),
            new WordEntry("달팽이", "WordDalpaengi", "animal"),
            new WordEntry("물고기", "WordMulgogi", "animal"),
            new WordEntry("앵무새", "WordAengmusae", "animal"),
            new WordEntry("잠자리", "WordJamjari", "animal"),
            new WordEntry("망고", "WordMango", "fruit"),
            new WordEntry("체리", "WordCheri", "fruit"),
            new WordEntry("레몬", "WordRemon", "fruit"),
            new WordEntry("키위", "WordKiwi", "fruit"),
            new WordEntry("멜론", "WordMellon", "fruit"),
            new WordEntry("복숭아", "WordBoksunga", "fruit"),
            new WordEntry("옥수수", "WordOksusu", "food"),
            new WordEntry("당근", "WordDanggeun", "food"),
            new WordEntry("식빵", "WordSikppang", "food"),
            new WordEntry("와플", "WordWapeul", "food"),
            new WordEntry("팝콘", "WordPapkon", "food"),
            new WordEntry("김밥", "WordGimbap", "food"),
            new WordEntry("케이크", "WordKeikeu", "food"),
            new WordEntry("햄버거", "WordHaembeogeo", "food"),
            new WordEntry("비행기", "WordBihaenggi", "vehicle"),
            new WordEntry("잠수함", "WordJamsuham", "vehicle"),
            new WordEntry("열기구", "WordYeolgigu", "vehicle"),
            new WordEntry("트랙터", "WordTeuraekteo", "vehicle"),
            new WordEntry("스쿠터", "WordSeukuteo", "vehicle"),
            new WordEntry("택시", "WordTaeksi", "vehicle"),
            new WordEntry("풍선", "WordPungseon", "object"),
            new WordEntry("리본", "WordRibon", "object"),
            new WordEntry("왕관", "WordWanggwan", "object"),
            new WordEntry("안경", "WordAngyeong", "object"),
            new WordEntry("시계", "WordSigye", "object"),
            new WordEntry("열쇠", "WordYeolsoe", "object"),
            new WordEntry("연필", "WordYeonpil", "object"),
            new WordEntry("침대", "WordChimdae", "object"),
            new WordEntry("칫솔", "WordChitsol", "object"),
            new WordEntry("비누", "WordBinu", "object"),
            new WordEntry("냄비", "WordNaembi", "object"),
            new WordEntry("접시", "WordJeopsi", "object"),
            new WordEntry("숟가락", "WordSutgarak", "object"),
            new WordEntry("돋보기", "WordDotbogi", "object"),
            new WordEntry("망원경", "WordMangwongyeong", "object"),
            new WordEntry("손전등", "WordSonjeondeung", "object"),
            new WordEntry("건전지", "WordGeonjeonji", "object"),
            new WordEntry("헤드폰", "WordHedeupon", "music"),
            new WordEntry("드럼", "WordDeureom", "music"),
            new WordEntry("축구공", "WordChukgugong", "sport"),
            new WordEntry("농구공", "WordNonggugong", "sport"),
            new WordEntry("야구공", "WordYagugong", "sport"),
            new WordEntry("볼링공", "WordBollinggong", "sport"),
            new WordEntry("트로피", "WordTeuropi", "sport"),
            new WordEntry("메달", "WordMedal", "sport"),
            new WordEntry("텐트", "WordTenteu", "nature"),
            new WordEntry("화산", "WordHwasan", "nature"),
            new WordEntry("등대", "WordDeungdae", "nature"),
            new WordEntry("눈사람", "WordNunsaram", "nature"),
            new WordEntry("선인장", "WordSeoninjang", "nature"),
            new WordEntry("장미", "WordJangmi", "nature"),
            new WordEntry("튤립", "WordTyullip", "nature"),
            new WordEntry("연꽃", "WordYeonkkot", "nature"),
            new WordEntry("태양", "WordTaeyang", "nature"),
            new WordEntry("달님", "WordDallim", "nature"),
            new WordEntry("지구", "WordJigu", "nature"),
            new WordEntry("번개", "WordBeongae", "nature"),
            new WordEntry("빗방울", "WordBitbangul", "nature"),
            new WordEntry("달력", "WordDallyeok", "object"),
            new WordEntry("편지", "WordPyeonji", "object"),
            new WordEntry("지갑", "WordJigap", "object"),
            new WordEntry("전구", "WordJeongu", "object"),
            new WordEntry("목도리", "WordMokdori", "object"),
            new WordEntry("지우개", "WordJiugae", "object"),
            new WordEntry("실로폰", "WordSillopon", "music"),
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
