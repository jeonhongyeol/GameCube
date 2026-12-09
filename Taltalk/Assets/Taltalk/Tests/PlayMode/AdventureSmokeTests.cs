using System.Collections;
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
        private readonly string[] stringKeys = { Daily, Counting, Hangul, Operations, Comparing };
        private readonly string[] integerKeys = { Skill, Minutes, Mute, PracticeZero };
        private string[] oldStrings;
        private int[] oldIntegers;

        [UnitySetUp]
        public IEnumerator StartGame()
        {
            oldStrings = stringKeys.Select(key => PlayerPrefs.GetString(key, null)).ToArray();
            oldIntegers = integerKeys.Select(key => PlayerPrefs.GetInt(key, -1)).ToArray();
            foreach (string key in stringKeys.Concat(integerKeys)) PlayerPrefs.DeleteKey(key);
            PlayerPrefs.SetInt(Mute, 1);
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
            Tap("2");
            See("하나씩 다시 세어 볼까?");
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
            Tap("시작 · 이어 하기");
            See("들은 글자 방울을 찾아 봐!");
            Tap("가");
            Tap("다음");
            See("2번째 · 전체 10");
            Tap("홈");
            Tap("자유 따라쓰기");
            Tap("숫자");
            Tap("0");
            See("0 따라 써 봐!");
            Tap("목록");
            Tap("홈");
            Tap("오늘의 학습");
            Tap("시작 · 이어 하기");
            yield return null;
            See("2번째 · 전체 10");
        }

        [UnityTest]
        public IEnumerator RewardsAndBackdropsImportFromResources()
        {
            foreach (string cue in new[] { "Good", "Nice", "Excellent", "Chime", "Ga", "Count" })
            {
                var clip = Resources.Load<AudioClip>("Taltalk/Audio/" + cue);
                Assert.That(clip, Is.Not.Null, cue);
                Assert.That(clip.channels, Is.EqualTo(1), cue);
            }
            foreach (string art in new[] { "Launch", "Meadow", "OrchardClean", "TrainClean", "SpaceClean", "CreekClean" })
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

        private static void Tap(string caption)
        {
            var button = Object.FindObjectsOfType<Text>()
                .Where(label => label.text == caption)
                .Select(label => label.GetComponentInParent<Button>())
                .FirstOrDefault(candidate => candidate != null);
            Assert.That(button, Is.Not.Null, caption);
            button.onClick.Invoke();
        }

        private static void See(string caption) => Assert.That(
            Object.FindObjectsOfType<Text>().Any(label => label.text == caption), Is.True, caption);
    }
}
