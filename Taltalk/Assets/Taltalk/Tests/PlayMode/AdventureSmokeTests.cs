using System.Collections;
using System.Globalization;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Taltalk.Tests
{
    public sealed class AdventureSmokeTests
    {
        private const string Daily = "Taltalk.lesson.Today";
        private const string Counting = "Taltalk.lesson.Counting";
        private const string Skill = "Taltalk.math.skill";
        private const string Minutes = "Taltalk.daily.minutes";
        private const string Mute = "Taltalk.settings.mute";
        private const string Hangul = "Taltalk.lesson.Hangul";
        private const string Operations = "Taltalk.lesson.Operations";
        private const string Comparing = "Taltalk.lesson.Comparing";
        private const string PracticeZero = "Taltalk.practice.1.3.0";
        private const string Companion = "Taltalk.companion";
        private readonly string[] stringKeys =
        {
            Daily, Counting, Hangul, Operations, Comparing, "Taltalk.lesson.HangulSounds",
            "Taltalk.lesson.HangulWords", "Taltalk.lesson.HangulWriting",
            "Taltalk.lesson.Review", "Taltalk.learning.reviewNeeds"
        };
        private readonly string[] integerKeys =
        {
            Skill, Minutes, Mute, PracticeZero, "Taltalk.practice.1.3.12", "Taltalk.adventure.awards", Companion
        };
        private string[] oldStrings;
        private int[] oldIntegers;

        [UnitySetUp]
        public IEnumerator StartGame()
        {
            oldStrings = stringKeys.Select(key => PlayerPrefs.GetString(key, null)).ToArray();
            oldIntegers = integerKeys.Select(key => PlayerPrefs.GetInt(key, -1)).ToArray();
            foreach (string key in stringKeys.Concat(integerKeys)) PlayerPrefs.DeleteKey(key);
            PlayerPrefs.SetInt(Mute, 1);
            PlayerPrefs.SetInt(Companion, 0);
            yield return SceneManager.LoadSceneAsync("Game");
        }

        [TearDown]
        public void RestorePreferences()
        {
            for (int i = 0; i < stringKeys.Length; i++)
            {
                if (string.IsNullOrEmpty(oldStrings[i])) PlayerPrefs.DeleteKey(stringKeys[i]);
                else PlayerPrefs.SetString(stringKeys[i], oldStrings[i]);
            }
            for (int i = 0; i < integerKeys.Length; i++)
            {
                if (oldIntegers[i] == -1) PlayerPrefs.DeleteKey(integerKeys[i]);
                else PlayerPrefs.SetInt(integerKeys[i], oldIntegers[i]);
            }
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator LaunchArtworkAndTitleLeadToTheHomeScreen()
        {
            var artwork = GameObject.Find("Launch artwork");
            Assert.That(artwork, Is.Not.Null);
            var image = artwork.GetComponent<RawImage>();
            Assert.That(image.texture, Is.Not.Null);
            Assert.That(image.texture.width / (float)image.texture.height, Is.EqualTo(16f / 9).Within(.01f));
            See("톡톡!");
            See("숫자한글 탐험대");
            artwork.GetComponent<Button>().onClick.Invoke();
            yield return WaitForHome();
            See("오늘의 학습");
        }

        [UnityTest]
        public IEnumerator ApplesCountOnceAndContinueToNextQuestion()
        {
            yield return WaitForHome();
            Tap("수학 탐험");
            Tap("더하고 빼기");
            See("먼저 과일 세기를 끝내 봐!");
            Tap("과일 세기");
            See("사과가 몇 개일까?");
            var first = GameObject.Find("사과 1").GetComponent<Button>();
            first.onClick.Invoke();
            first.onClick.Invoke();
            See("1개 세었어!");
            GameObject.Find("사과 2").GetComponent<Button>().onClick.Invoke();
            See("2개 세었어!");
            GameObject.Find("사과 3").GetComponent<Button>().onClick.Invoke();
            See("모두 몇 개일까? 숫자를 골라 봐!");
            Tap("2");
            See("괜찮아. 우리 함께 다시 세어 볼까?");
            Tap("3");
            See("사과가 세 개야!");
            Tap("다음");
            yield return null;
            See("2번째 · 전체 6");
        }

        [UnityTest]
        public IEnumerator DailyRouteResumesAndFreeWritingIsAlwaysAvailable()
        {
            yield return WaitForHome();
            Tap("오늘의 학습");
            Tap("시작하기");
            See("들은 글자 방울을 찾아 봐!");
            Tap("가");
            Tap("다음");
            See("2번째 · 전체 10");
            Tap("잠깐 쉬기");
            var shade = (RectTransform)GameObject.Find("Full screen pause shade").transform;
            Assert.That(shade.anchorMin, Is.EqualTo(Vector2.zero));
            Assert.That(shade.anchorMax, Is.EqualTo(Vector2.one));
            Assert.That(GameObject.Find("Rest glade").GetComponent<RawImage>().texture, Is.Not.Null);
            Assert.That(GameObject.Find("Practice").GetComponent<CanvasGroup>().alpha, Is.Zero);
            See("완료 1개 · 전체 10개");
            Tap("나");
            Tap("자유 따라쓰기");
            Tap("숫자");
            Tap("0");
            See("0 따라 써 봐!");
            Tap("목록");
            Tap("학습으로");
            See("2번째 · 전체 10");
            Tap("홈");
            Tap("오늘의 학습");
            Tap("이어 하기");
            yield return null;
            See("2번째 · 전체 10");
        }

        [UnityTest]
        public IEnumerator DoubleDigitCatalogShowsPlaceBeforeWriting()
        {
            yield return WaitForHome();
            Tap("자유 따라쓰기");
            Tap("숫자");
            Tap("10부터 20까지");
            Tap("12");
            See("십의 자리     1/1 획");
            Tap("다음");
            See("13 따라 써 봐!");
            Tap("이전");
            See("12 따라 써 봐!");
        }

        [UnityTest]
        public IEnumerator FirstLaunchLetsAChildChoosePanda()
        {
            yield return WaitForHome();
            PlayerPrefs.DeleteKey(Companion);
            yield return SceneManager.LoadSceneAsync("Game");
            yield return WaitForHome();
            See("함께 갈 친구를 골라 봐!");
            Canvas.ForceUpdateCanvases();
            foreach (string card in new[] { "모리 그림", "판다 그림" })
            {
                var portrait = GameObject.Find(card).GetComponentInChildren<RawImage>();
                Assert.That(portrait, Is.Not.Null, card);
                Assert.That(portrait.texture, Is.Not.Null, card);
                Assert.That(portrait.rectTransform.rect.width, Is.GreaterThan(0), card);
                Assert.That(portrait.rectTransform.rect.height, Is.GreaterThan(0), card);
            }
            Tap("판다와 탐험");
            Assert.That(PlayerPrefs.GetInt(Companion), Is.EqualTo(1));
            Tap("도감");
            See("판다의 도감");
            foreach (string world in new[] { "반딧불 초원", "장난감 기차 마을", "구름 정원", "과일 숲", "블록 우주", "시소 계곡" })
                Assert.That(GameObject.Find(world + " 스티커").GetComponent<RawImage>().texture, Is.Not.Null, world);
        }

        [UnityTest]
        public IEnumerator CaregiverControlsRequireAFreshConfirmation()
        {
            yield return WaitForHome();
            Tap("설정");
            Assert.That(FindButton("추천 20분"), Is.Null);
            Tap("보호자 설정");
            Tap(CaregiverOptions().Wrong);
            See("다시 확인해 주세요.");
            Assert.That(FindButton("추천 20분"), Is.Null);
            Tap(CaregiverOptions().Right);
            Tap("추천 20분");
            Assert.That(PlayerPrefs.GetInt(Minutes), Is.EqualTo(20));
            Tap("나가기");
            Tap("보호자 설정");
            Assert.That(FindButton("추천 20분"), Is.Null);
        }

        [UnityTest]
        public IEnumerator SuggestedReviewKeepsTheDailyCheckpoint()
        {
            yield return WaitForHome();
            Tap("오늘의 학습");
            Tap("시작하기");
            Tap("나");
            Tap("가");
            Tap("홈");
            Tap("오늘의 학습");
            Tap("소리 방울 복습");
            See("1번째 · 전체 3");
            Tap("가");
            Tap("다음");
            Tap("홈");
            Tap("오늘의 학습");
            See("복습 이어 하기");
            Tap("이어 하기");
            See("2번째 · 전체 10");
        }

        [UnityTest]
        public IEnumerator HangulMapPreservesLegacyUnlocksAndOpensTheNextWorld()
        {
            yield return WaitForHome();
            Tap("한글 모험");
            Tap("장난감 기차 마을");
            See("앞에 있는 모험부터 끝내 봐!");
            Tap("홈");
            PlayerPrefs.SetString(Hangul, "{\"Version\":1,\"Index\":5,\"Minutes\":15}");
            Tap("한글 모험");
            Tap("장난감 기차 마을");
            See("낱말을 완성해 봐!");
            foreach (string syllable in new[] { "비", "과", "차" })
            {
                Tap(syllable);
                Tap("빈칸");
                Tap("다음");
            }
            See("장난감 기차 마을 완료!");
            See("기차가 화물을 배달했어!");
            Tap("다음 탐험");
            yield return null;
            See("ㄱ 따라 써 봐!");
        }

        [UnityTest]
        public IEnumerator RewardsAndBackdropsImportFromResources()
        {
            var countingCues = Enumerable.Range(1, 20).Select(value => "Count" + value.ToString("00", CultureInfo.InvariantCulture));
            foreach (string cue in new[] { "Good", "Nice", "Excellent", "Chime", "Ga", "Count", "CountAgain", "CountEmpty", "Rest" }.Concat(countingCues))
            {
                var clip = Resources.Load<AudioClip>("Taltalk/Audio/" + cue);
                Assert.That(clip, Is.Not.Null, cue);
                Assert.That(clip.channels, Is.EqualTo(1), cue);
            }
            foreach (string art in new[] { "Launch", "Meadow", "OrchardClean", "TrainClean", "SpaceClean", "CreekClean",
                "Butterfly", "Train", "MoriPortrait", "PandaPortrait", "Rest", "StickerLantern", "StickerTrain",
                "StickerBridge", "StickerFruit", "StickerRocket", "StickerSeesaw" })
                Assert.That(Resources.Load<Texture2D>("Taltalk/" + art), Is.Not.Null, art);
            yield return null;
        }

        private static IEnumerator WaitForHome()
        {
            float timeout = Time.realtimeSinceStartup + 4f;
            while (GameObject.Find("Launch presentation") != null && Time.realtimeSinceStartup < timeout)
                yield return null;
            Assert.That(GameObject.Find("Launch presentation"), Is.Null);
        }

        private static Text[] FindTextLabels()
        {
#if UNITY_6000_6_OR_NEWER
            return Object.FindObjectsByType<Text>();
#else
            return Object.FindObjectsByType<Text>(FindObjectsSortMode.None);
#endif
        }

        private static (string Right, string Wrong) CaregiverOptions()
        {
            string prompt = FindTextLabels().Single(label => label.text.Contains("해당하는 숫자")).text;
            if (prompt.Contains("여든둘")) return ("82", "72");
            if (prompt.Contains("일흔다섯")) return ("75", "65");
            return ("96", "86");
        }

        private static Button FindButton(string caption) => FindTextLabels()
                .Where(label => label.text == caption)
                .Select(label => label.GetComponentInParent<Button>())
                .FirstOrDefault(candidate => candidate != null);

        private static void Tap(string caption)
        {
            var button = FindButton(caption);
            Assert.That(button, Is.Not.Null, caption);
            button.onClick.Invoke();
        }

        private static void See(string caption) => Assert.That(
            FindTextLabels().Any(label => label.text == caption), Is.True, caption);
    }
}
