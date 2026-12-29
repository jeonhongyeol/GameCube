using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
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
        private const string ReduceMotion = "Taltalk.settings.reduceMotion";
        private const string Hangul = "Taltalk.lesson.Hangul";
        private const string Operations = "Taltalk.lesson.Operations";
        private const string Comparing = "Taltalk.lesson.Comparing";
        private const string LegacyFifteen = "Taltalk.practice.1.3.15";
        private const string LegacyGa = "Taltalk.practice.3.2.0";
        private const string Companion = "Taltalk.companion";
        private readonly string[] stringKeys =
        {
            Daily, Counting, Hangul, Operations, Comparing, "Taltalk.lesson.HangulSounds",
            "Taltalk.lesson.HangulWords", "Taltalk.lesson.HangulWriting",
            "Taltalk.lesson.Review", "Taltalk.learning.reviewNeeds", "Taltalk.lesson.HangulPictures",
            "Taltalk.lesson.EnglishLowercase", "Taltalk.lesson.EnglishUppercase", "Taltalk.lesson.EnglishPictures"
        };
        private readonly string[] integerKeys =
        {
            Skill, Minutes, Mute, ReduceMotion, LegacyFifteen, LegacyGa,
            "Taltalk.adventure.awards", Companion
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
        public IEnumerator HubKeepsBothWorldsAndBothLearningRoutesVisible()
        {
            yield return WaitForHome();
            See("어디로 모험을 떠날까?");
            See("반딧불 초원");
            See("과일 숲");
            Assert.That(GameObject.Find("Fruit forest daylight"), Is.Not.Null);
            Assert.That(FindButton("오늘의 학습"), Is.Not.Null);
            Assert.That(FindButton("자유 따라쓰기"), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator ACorrectBubbleLightsOneLanternWithMotionReduced()
        {
            yield return WaitForHome();
            PlayerPrefs.SetInt(ReduceMotion, 1);
            Tap("한글 모험");
            Tap("반딧불 초원");
            yield return WalkToChallenge();
            var world = GameObject.Find("Toy render stage");
            if (world == null) Assert.Ignore("Realtime toy render targets need a graphics device.");
            var camera = GameObject.Find("Toy camera").GetComponent<Camera>();
            Assert.That(camera.orthographic, Is.False);
            Vector3 fixedCamera = camera.transform.position;
            var lanterns = world.GetComponentsInChildren<Renderer>().Where(item => item.name == "Lantern flame").ToArray();
            Assert.That(lanterns.Length, Is.EqualTo(5));
            Assert.That(lanterns.Count(item => item.sharedMaterial.color.r > .95f), Is.Zero);
            Assert.That(GameObject.Find("Firefly"), Is.Null);
            Tap("나");
            Assert.That(lanterns.Count(item => item.sharedMaterial.color.r > .95f), Is.Zero);
            Tap("가");
            Assert.That(lanterns.Count(item => item.sharedMaterial.color.r > .95f), Is.EqualTo(1));
            Assert.That(GameObject.Find("Success spark"), Is.Null);
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(camera.transform.position, Is.EqualTo(fixedCamera));
        }

        [UnityTest]
        public IEnumerator OrchardCameraMovesThroughDepthWhileFruitControlsStayInPlace()
        {
            yield return WaitForHome();
            Tap("수학 탐험");
            Tap("과일 세기");
            yield return WalkToChallenge();
            if (GameObject.Find("Toy render stage") == null) Assert.Ignore("Realtime toy render targets need a graphics device.");
            var terrain = GameObject.Find("3D terrain").GetComponent<MeshFilter>();
            Assert.That(terrain.sharedMesh.bounds.size.z, Is.GreaterThan(20));
            var table = GameObject.Find("Orchard counting table");
            Assert.That(table.GetComponentInChildren<MeshRenderer>(), Is.Not.Null);
            var camera = GameObject.Find("Toy camera").GetComponent<Camera>();
            Assert.That(camera.orthographic, Is.False);
            var fruitButton = (RectTransform)GameObject.Find("사과 1").transform;
            var control = fruitButton.position;
            var anchor = GameObject.Find("Companion footing").transform.position;
            var farPoint = anchor + Vector3.forward * 17;
            Vector3 nearBefore = camera.WorldToViewportPoint(anchor), farBefore = camera.WorldToViewportPoint(farPoint);
            yield return new WaitForSecondsRealtime(.65f);
            Assert.That(fruitButton.position, Is.EqualTo(control));
            Assert.That(Vector2.Distance(camera.WorldToViewportPoint(anchor), nearBefore), Is.LessThan(.003f));
            Assert.That(Vector2.Distance(camera.WorldToViewportPoint(farPoint), farBefore), Is.GreaterThan(.004f));
            var appleBody = GameObject.Find("Apple").transform.Find("Fruit body").GetComponent<MeshRenderer>();
            var tabletop = table.transform.Find("Wood toy part").GetComponent<MeshRenderer>();
            Assert.That(appleBody.bounds.min.y, Is.EqualTo(tabletop.bounds.max.y).Within(.025f));
            Mesh firstGround = terrain.sharedMesh;
            Tap("3");
            yield return WaitForLabel("2번째 · 전체 6");
            Assert.That(GameObject.Find("3D terrain").GetComponent<MeshFilter>().sharedMesh, Is.SameAs(firstGround));
        }

        [UnityTest]
        public IEnumerator PictureWordBubblesFloatAndBurstWithTheirTouchTargets()
        {
            yield return WaitForHome();
            Tap("한글 모험");
            Tap("그림 방울");
            yield return WalkToChallenge();
            See("그림과 같은 낱말을 찾아 봐!");
            var speech = (RectTransform)GameObject.Find("Companion speech").transform;
            Assert.That(speech.anchorMin.y, Is.GreaterThan(.73f));
            Assert.That(speech.anchorMax.y, Is.LessThan(.842f));
            Assert.That(speech.anchorMax.x, Is.LessThan(.285f));
            Assert.That(GameObject.Find("Picture").GetComponent<RawImage>().texture.name, Is.EqualTo("Butterfly"));
            var answer = (RectTransform)FindButton("나비").transform;
            var firstPosition = answer.anchoredPosition;
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(Vector2.Distance(firstPosition, answer.anchoredPosition), Is.GreaterThan(1f));
            var tap = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, pointerId = -1 };
            ExecuteEvents.Execute(answer.gameObject, tap, ExecuteEvents.pointerDownHandler);
            var heldPosition = answer.anchoredPosition;
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(answer.anchoredPosition, Is.EqualTo(heldPosition));
            ExecuteEvents.Execute(answer.gameObject, tap, ExecuteEvents.pointerUpHandler);
            Tap("사과");
            Assert.That(answer.GetComponent<Button>().interactable, Is.True);
            Tap("나비");
            See("나비! 맞았어!");
            Assert.That(answer.GetComponent<CanvasGroup>().blocksRaycasts, Is.False);
            yield return WaitForLabel("2번째 · 전체 3");
            Assert.That(GameObject.Find("Picture").GetComponent<RawImage>().texture.name, Is.EqualTo("Apple"));
        }

        [UnityTest]
        public IEnumerator EnglishAdventureMatchesBothCasesAndResumesPictureVocabulary()
        {
            yield return WaitForHome();
            Tap("영어 모험");
            Tap("소문자 짝 찾기");
            yield return WalkToChallenge();
            Assert.That(GameObject.Find("English letter card").GetComponentInChildren<Text>().text, Is.EqualTo("A"));
            See("A · a");
            Tap("a");
            See("A · a! 맞았어!");
            Tap("홈");
            Tap("영어 모험");
            Tap("대문자 짝 찾기");
            yield return WalkToChallenge();
            Assert.That(GameObject.Find("English letter card").GetComponentInChildren<Text>().text, Is.EqualTo("a"));
            Tap("A");
            See("a · A! 맞았어!");
            Tap("홈");
            Tap("영어 모험");
            Tap("그림 영어 단어");
            yield return WalkToChallenge();
            Assert.That(GameObject.Find("Picture").GetComponent<RawImage>().texture.name, Is.EqualTo("Apple"));
            Tap("apple");
            See("apple · 사과");
            yield return WaitForLabel("2번째 · 전체 8");
            Tap("홈");
            Tap("영어 모험");
            Tap("그림 영어 단어");
            yield return WalkToChallenge();
            Assert.That(GameObject.Find("Picture").GetComponent<RawImage>().texture.name, Is.EqualTo("Train"));
            Assert.That(PlayerPrefs.HasKey("Taltalk.learning.reviewNeeds"), Is.False);
        }

        [UnityTest]
        public IEnumerator AMonsterBlocksTheTrailUntilItsQuestionIsSolved()
        {
            yield return WaitForHome();
            Tap("수학 탐험");
            Tap("과일 세기");
            Assert.That(FindButton("앞으로"), Is.Not.Null);
            Assert.That(FindButton("도전하기"), Is.Null);
            Assert.That(FindButton("3"), Is.Null);

            var avatar = GameObject.Find("Mori");
            Vector3 start = avatar != null ? avatar.transform.position : Vector3.zero;
            Tap("앞으로");
            yield return new WaitForSecondsRealtime(.32f);
            if (avatar != null)
            {
                Assert.That(avatar.transform.position.z, Is.GreaterThan(start.z));
                Assert.That(GameObject.Find("Trail monster"), Is.Not.Null);
            }
            yield return WalkToChallenge();
            Tap("2");
            Assert.That(PlayerPrefs.GetString(Counting), Does.Contain("\"Index\":0"));
            Assert.That(PlayerPrefs.GetString(Counting), Does.Contain("\"EncounterReached\":true"));
            Tap("홈");
            Tap("수학 탐험");
            Tap("과일 세기");
            Assert.That(FindButton("앞으로"), Is.Null);
            See("사과가 몇 개일까?");
            Tap("3");
            yield return WaitForLabel("길이 열렸어! 다음 모험을 계속하자.", enterEncounter: false);
            Assert.That(FindButton("앞으로"), Is.Not.Null);
            Assert.That(FindButton("도전하기"), Is.Null);
            Assert.That(PlayerPrefs.GetString(Counting), Does.Contain("\"Index\":1"));
        }

        [UnityTest]
        public IEnumerator ApplesCountOnceAndContinueToNextQuestion()
        {
            yield return WaitForHome();
            Tap("수학 탐험");
            Tap("더하고 빼기");
            See("먼저 과일 세기를 끝내 봐!");
            Tap("과일 세기");
            yield return WalkToChallenge();
            See("사과가 몇 개일까?");
            var first = GameObject.Find("사과 1").GetComponent<Button>();
            TapFruitEdge(first, .96f);
            first.onClick.Invoke();
            See("1개 세었어!");
            TapFruitEdge(GameObject.Find("사과 2").GetComponent<Button>(), .04f);
            See("2개 세었어!");
            GameObject.Find("사과 3").GetComponent<Button>().onClick.Invoke();
            See("모두 몇 개일까? 숫자를 골라 봐!");
            Tap("2");
            See("괜찮아. 우리 함께 다시 세어 볼까?");
            Tap("3");
            See("사과가 세 개야!");
            Assert.That(FindButton("다음"), Is.Null);
            yield return WaitForLabel("2번째 · 전체 6");
        }

        [UnityTest]
        public IEnumerator QuietFruitScreenPointsAtTheNextUncountedFruitEvenWhenMuted()
        {
            yield return WaitForHome();
            Tap("수학 탐험");
            Tap("과일 세기");
            yield return WalkToChallenge();
            GameObject.Find("사과 1").GetComponent<Button>().onClick.Invoke();
            See("1개 세었어!");
            var secondFruit = GameObject.Find("사과 2").transform;
            float deadline = Time.realtimeSinceStartup + 10;
            while (secondFruit.Find("Child guide pointer") == null && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(secondFruit.Find("Child guide pointer"), Is.Not.Null);
            Assert.That(GameObject.Find("사과 1").transform.Find("Child guide pointer"), Is.Null);
            Assert.That(secondFruit.Find("Child guide pointer").GetComponent<Graphic>().raycastTarget, Is.False);
        }

        [UnityTest]
        public IEnumerator CountedFruitBadgeAnimatesWithoutDependingOnThe3DCamera()
        {
            yield return WaitForHome();
            Tap("수학 탐험");
            Tap("과일 세기");
            yield return WalkToChallenge();
            var effects = GameObject.Find("Story motion").GetComponent<Graphic>();
            Assert.That(effects.raycastTarget, Is.False);
            GameObject.Find("사과 1").GetComponent<Button>().onClick.Invoke();
            var badge = FindTextLabels().Single(label => label.text == "1").transform.parent;
            yield return new WaitForSecondsRealtime(.12f);
            Assert.That(badge.localScale.x, Is.GreaterThan(1.1f));
            yield return new WaitForSecondsRealtime(.41f);
            Assert.That(badge.localScale, Is.EqualTo(Vector3.one));
        }

        [UnityTest]
        public IEnumerator DailyRouteResumesAndFreeWritingIsAlwaysAvailable()
        {
            yield return WaitForHome();
            Tap("오늘의 학습");
            Assert.That(GameObject.Find("반딧불 초원").transform.Find("World").GetComponent<RawImage>().texture, Is.Not.Null);
            Assert.That(GameObject.Find("반딧불 초원").transform.Find("World").GetComponent<Button>(), Is.Null);
            Assert.That(GameObject.Find("과일 숲").transform.Find("World").GetComponent<RawImage>().texture, Is.Not.Null);
            Assert.That(GameObject.Find("Taltalk canvas").GetComponent<RawImage>().color, Is.EqualTo(Color.white));
            Assert.That(GameObject.Find("Artwork stage"), Is.Null);
            Tap("시작하기");
            yield return WalkToChallenge();
            See("들은 글자 방울을 찾아 봐!");
            Tap("가");
            Tap("잠깐 쉬기");
            yield return new WaitForSecondsRealtime(1.3f);
            See("완료 1개 · 건너뛰기 0개");
            Tap("이어 하기");
            yield return WalkToChallenge();
            yield return WaitForLabel("2번째 · 추천 15분");
            Tap("잠깐 쉬기");
            var shade = (RectTransform)GameObject.Find("Full screen pause shade").transform;
            Assert.That(shade.anchorMin, Is.EqualTo(Vector2.zero));
            Assert.That(shade.anchorMax, Is.EqualTo(Vector2.one));
            Assert.That(GameObject.Find("Rest glade").GetComponent<RawImage>().texture, Is.Not.Null);
            Assert.That(GameObject.Find("Practice").GetComponent<CanvasGroup>().alpha, Is.Zero);
            See("완료 1개 · 건너뛰기 0개");
            Tap("나");
            Tap("자유 따라쓰기");
            Tap("숫자");
            Tap("0");
            See("0 따라 써 봐!");
            Tap("목록");
            Tap("학습으로");
            yield return WalkToChallenge();
            See("2번째 · 추천 15분");
            Tap("홈");
            Tap("오늘의 학습");
            Tap("이어 하기");
            yield return WalkToChallenge();
            yield return null;
            See("2번째 · 추천 15분");
        }

        [UnityTest]
        public IEnumerator DailyTargetTimeDoesNotInterruptTheNextQuestion()
        {
            yield return WaitForHome();
            string today = System.DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            PlayerPrefs.SetString(Daily, $"{{\"Version\":1,\"Index\":0,\"Minutes\":15,\"Seconds\":900,\"Day\":\"{today}\"}}");
            Tap("오늘의 학습");
            Tap("이어 하기");
            yield return WalkToChallenge();
            Tap("가");
            yield return WaitForLabel("2번째 · 계속 학습");
            Assert.That(GameObject.Find("Full screen pause shade"), Is.Null);
            Assert.That(GameObject.Find("Rest glade"), Is.Null);

            Assert.That(FindButton("건너뛰기"), Is.Null);
            Tap("잠깐 쉬기");
            See("완료 1개 · 건너뛰기 0개");
        }

        [UnityTest]
        public IEnumerator DailyContinuationResumesAfterLastRecommendedQuestionAndExtraBatch()
        {
            yield return WaitForHome();
            var now = System.DateTime.Now;
            string today = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            PlayerPrefs.SetString(Daily, $"{{\"Version\":2,\"Index\":56,\"Minutes\":15,\"Attempts\":56,\"Day\":\"{today}\"}}");
            Tap("오늘의 학습");
            Tap("이어 하기");
            yield return WalkToChallenge();
            See("57번째 · 계속 학습");
            Assert.That(PlayerPrefs.GetString(Daily), Does.Contain("\"DailyRound\":1").And.Contain($"\"Day\":\"{today}\""));

            Tap("홈");
            PlayerPrefs.SetString(Daily, $"{{\"Version\":2,\"Index\":12,\"DailyRound\":1,\"Minutes\":15,\"Attempts\":68,\"Day\":\"{today}\"}}");
            Tap("오늘의 학습");
            See("더 하고 싶으면 계속 해 봐!");
            Tap("이어 하기");
            yield return WalkToChallenge();
            See("69번째 · 계속 학습");
            Assert.That(PlayerPrefs.GetString(Daily), Does.Contain("\"DailyRound\":2"));
        }

        [UnityTest]
        public IEnumerator ChieutAndHieutTraceTheUprightStemBeforeTheHorizontalBar()
        {
            yield return WaitForHome();
            Tap("자유 따라쓰기");
            Tap("자음");
            Tap("ㅊ");
            See("1/1 칸  ·  1/4 획");
            TraceInSquare(0, 1, new Vector2(.5f, .33f), new Vector2(.5f, .12f));
            See("1/1 칸  ·  1/4 획");
            TraceInSquare(0, 1, new Vector2(.5f, .12f), new Vector2(.5f, .225f), new Vector2(.5f, .33f));
            See("1/1 칸  ·  2/4 획");
            TraceInSquare(0, 1, new Vector2(.2f, .33f), new Vector2(.5f, .33f), new Vector2(.8f, .33f));
            See("1/1 칸  ·  3/4 획");
            Tap("목록");
            Tap("ㅎ");
            See("1/1 칸  ·  1/3 획");
            TraceInSquare(0, 1, new Vector2(.2f, .33f), new Vector2(.5f, .33f), new Vector2(.8f, .33f));
            See("1/1 칸  ·  1/3 획");
            TraceInSquare(0, 1, new Vector2(.5f, .12f), new Vector2(.5f, .225f), new Vector2(.5f, .33f));
            See("1/1 칸  ·  2/3 획");
            TraceInSquare(0, 1, new Vector2(.2f, .33f), new Vector2(.5f, .33f), new Vector2(.8f, .33f));
            See("1/1 칸  ·  3/3 획");
        }

        [UnityTest]
        public IEnumerator DoubleDigitCatalogShowsPlaceBeforeWriting()
        {
            yield return WaitForHome();
            Tap("자유 따라쓰기");
            Tap("숫자");
            Tap("10부터 20까지");
            Tap("12");
            See("1/2 칸  ·  십의 자리  ·  1/1 획");
            int stages = GameObject.Find("Practice").GetComponentsInChildren<RawImage>()
                .Count(image => image.name == "Live toys");
            Assert.That(stages, Is.LessThanOrEqualTo(1));
            Tap("다음");
            See("13 따라 써 봐!");
            Tap("이전");
            See("12 따라 써 봐!");
        }

        [UnityTest]
        public IEnumerator FourAndFiveShowTheirSecondStrokesBeforeDrawing()
        {
            yield return WaitForHome();
            Tap("자유 따라쓰기");
            Tap("숫자");
            Tap("4");
            See("1/1 칸  ·  1/2 획");
            SeeGuideNear(.63f, .80f);
            Tap("다음");
            See("5 따라 써 봐!");
            See("1/1 칸  ·  1/2 획");
            SeeGuideNear(.70f, .66f);
        }

        [UnityTest]
        public IEnumerator OlderFifteenProgressRestartsFromTheTensCell()
        {
            yield return WaitForHome();
            PlayerPrefs.SetInt(LegacyFifteen, 101);
            Tap("자유 따라쓰기");
            Tap("숫자");
            Tap("10부터 20까지");
            Tap("15");
            See("1/2 칸  ·  십의 자리  ·  1/1 획");
        }

        [UnityTest]
        public IEnumerator FreeAndDailyGaAlwaysRequireAllThreeStrokes()
        {
            yield return WaitForHome();
            PlayerPrefs.SetInt(LegacyGa, 2);
            Tap("자유 따라쓰기");
            Tap("글자");
            Tap("가");
            See("1/1 칸  ·  1/3 획");
            TraceInSquare(0, 1, new Vector2(.682f, .49f), new Vector2(.874f, .49f));
            See("1/1 칸  ·  1/3 획");
            TraceInSquare(0, 1, new Vector2(.138f, .335f), new Vector2(.462f, .335f), new Vector2(.462f, .71f));
            See("1/1 칸  ·  2/3 획");
            Tap("목록");
            Tap("가");
            See("1/1 칸  ·  1/3 획");
            Tap("목록");
            Tap("홈");

            string today = System.DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            PlayerPrefs.SetString(Daily, $"{{\"Version\":2,\"Index\":9,\"Minutes\":15,\"Cell\":0,\"Stroke\":2,\"Day\":\"{today}\"}}");
            Tap("오늘의 학습");
            Tap("이어 하기");
            yield return WalkToChallenge();
            See("가 따라 써 봐!");
            See("1/1 칸  ·  1/3 획");
            TraceInSquare(0, 1, new Vector2(.138f, .335f), new Vector2(.462f, .335f), new Vector2(.462f, .71f));
            TraceInSquare(0, 1, new Vector2(.682f, .49f), new Vector2(.874f, .49f));
            See("1/1 칸  ·  2/3 획");
            TraceInSquare(0, 1, new Vector2(.682f, .208f), new Vector2(.682f, .772f));
            See("1/1 칸  ·  3/3 획");
            TraceInSquare(0, 1, new Vector2(.682f, .49f), new Vector2(.874f, .49f));
            See("다 썼어요! 참 잘했어요!");
        }

        [UnityTest]
        public IEnumerator BieupIsNamedAfterAllFourStrokesAndCanBeReplayed()
        {
            yield return WaitForHome();
            PlayerPrefs.SetInt(Mute, 0);
            Tap("자유 따라쓰기");
            Tap("자음");
            Tap("ㅂ");
            See("ㅂ 따라 써 봐!");
            Assert.That(VoiceCueIsPlaying("Name3142"), Is.True);
            float deadline = Time.realtimeSinceStartup + 4.0f;
            while (!VoiceCueIsPlaying("GuideWriteStart") && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(VoiceCueIsPlaying("GuideWriteStart"), Is.True);
            TraceInSquare(0, 1, new Vector2(.2f, .2f), new Vector2(.2f, .8f));
            TraceInSquare(0, 1, new Vector2(.8f, .2f), new Vector2(.8f, .8f));
            TraceInSquare(0, 1, new Vector2(.2f, .5f), new Vector2(.8f, .5f));
            See("1/1 칸  ·  4/4 획");
            Assert.That(VoiceCueIsPlaying("Name3142"), Is.False);
            TraceInSquare(0, 1, new Vector2(.2f, .8f), new Vector2(.8f, .8f));
            See("ㅂ · 비읍");
            var namePlate = (RectTransform)FindTextLabels().Single(label => label.text == "ㅂ · 비읍").transform.parent;
            Assert.That(namePlate.anchorMin.x, Is.GreaterThan(.65f));
            Assert.That(namePlate.anchorMin.y, Is.GreaterThan(.686f));
            Assert.That(VoiceCueIsPlaying("Name3142"), Is.True, "Say the letter's name before the praise");
            Tap("다시 듣기");
            Assert.That(VoiceCueIsPlaying("Name3142"), Is.True);
        }

        [UnityTest]
        public IEnumerator IndependentBieupAcceptsTheShapeInADifferentOrder()
        {
            yield return WaitForHome();
            Tap("자유 따라쓰기");
            Tap("자음");
            Tap("ㅂ");
            Tap("혼자 쓰기");
            TraceInSquare(0, 1, new Vector2(.8f, .8f), new Vector2(.2f, .8f));
            TraceInSquare(0, 1, new Vector2(.8f, .5f), new Vector2(.2f, .5f));
            TraceInSquare(0, 1, new Vector2(.8f, .8f), new Vector2(.8f, .2f));
            See("1/1 칸  ·  혼자 쓰기");
            TraceInSquare(0, 1, new Vector2(.2f, .8f), new Vector2(.2f, .2f));
            See("ㅂ · 비읍");
        }

        [UnityTest]
        public IEnumerator LeavingDailyWritingForFreePracticeKeepsOnlyAcceptedStrokes()
        {
            yield return WaitForHome();
            string today = System.DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            PlayerPrefs.SetString(Daily, $"{{\"Version\":2,\"Index\":9,\"Minutes\":15,\"Day\":\"{today}\"}}");
            Tap("오늘의 학습");
            Tap("이어 하기");
            yield return WalkToChallenge();
            See("가 따라 써 봐!");
            TraceInSquare(0, 1, new Vector2(.138f, .335f), new Vector2(.462f, .335f), new Vector2(.462f, .71f));
            See("1/1 칸  ·  2/3 획");
            Tap("잠깐 쉬기");
            Tap("자유 따라쓰기");
            Tap("숫자");
            Tap("0");
            See("0 따라 써 봐!");
            Tap("목록");
            Tap("학습으로");
            yield return WalkToChallenge();
            See("가 따라 써 봐!");
            See("1/1 칸  ·  2/3 획");
        }

        [UnityTest]
        public IEnumerator DemonstrationStartsFromTheFirstCellWithoutCompletingPractice()
        {
            yield return WaitForHome();
            Tap("자유 따라쓰기");
            Tap("숫자");
            Tap("10부터 20까지");
            Tap("11");
            TraceInSquare(0, 2, new Vector2(.5f, .2f), new Vector2(.5f, .8f));
            See("2/2 칸  ·  일의 자리  ·  1/1 획");
            Tap("시범 보기");
            See("1/2 칸  ·  1획 시범");
            yield return WaitForLabel("2/2 칸  ·  1획 시범");
            yield return WaitForLabel("2/2 칸  ·  일의 자리  ·  1/1 획");
        }

        [UnityTest]
        public IEnumerator FreeWritingAdvancesAfterThePraise()
        {
            yield return WaitForHome();
            Tap("자유 따라쓰기");
            Tap("숫자");
            Tap("1");
            See("1 따라 써 봐!");
            Canvas.ForceUpdateCanvases();
            var board = (RectTransform)GameObject.Find("Writing board").transform;
            float side = Mathf.Min(board.rect.height - 12, board.rect.width - 16);
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, pointerId = -1 };
            pointer.position = board.TransformPoint(board.rect.center + Vector2.up * (side * .3f));
            ExecuteEvents.Execute(board.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            for (int step = 1; step <= 8; step++)
            {
                float y = Mathf.Lerp(.3f, -.3f, step / 8f) * side;
                pointer.position = board.TransformPoint(board.rect.center + Vector2.up * y);
                ExecuteEvents.Execute(board.gameObject, pointer, ExecuteEvents.dragHandler);
            }
            ExecuteEvents.Execute(board.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            Assert.That(FindButton("다음").transform.Find("Continue glow"), Is.Not.Null);
            See("1 따라 써 봐!");
            yield return WaitForLabel("2 따라 써 봐!");
        }

        [UnityTest]
        public IEnumerator ThirtyOneAcceptsOneSquareAtATime()
        {
            yield return WaitForHome();
            Tap("자유 따라쓰기");
            Tap("숫자");
            Tap("31~40");
            Tap("31");
            See("31 따라 써 봐!");
            See("1/2 칸  ·  십의 자리  ·  1/1 획");
            TraceInSquare(1, 2, new Vector2(.5f, .2f), new Vector2(.5f, .8f));
            See("1/2 칸  ·  십의 자리  ·  1/1 획");

            TraceInSquare(0, 2,
                new Vector2(.30f,.29f), new Vector2(.42f,.202f), new Vector2(.56f,.192f), new Vector2(.665f,.249f),
                new Vector2(.70f,.35f), new Vector2(.63f,.458f), new Vector2(.48f,.50f), new Vector2(.628f,.533f),
                new Vector2(.698f,.607f), new Vector2(.72f,.68f), new Vector2(.647f,.773f), new Vector2(.51f,.813f),
                new Vector2(.38f,.795f), new Vector2(.28f,.73f));
            See("2/2 칸  ·  일의 자리  ·  1/1 획");

            TraceInSquare(1, 2, new Vector2(.5f, .2f), new Vector2(.5f, .49f), new Vector2(.5f, .8f));
            See("열 묶음 3개 · 낱개 1개");
            Assert.That(FindButton("다음").transform.Find("Continue glow"), Is.Not.Null);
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
            var liveStage = GameObject.Find("Live toys");
            if (liveStage != null)
            {
                Assert.That(liveStage.GetComponent<RawImage>().texture, Is.TypeOf<RenderTexture>());
                var fox = GameObject.Find("Mori").transform;
                var panda = GameObject.Find("Panda").transform;
                Assert.That(fox.GetComponentsInChildren<MeshRenderer>().Length, Is.GreaterThan(20));
                Assert.That(panda.GetComponentsInChildren<MeshRenderer>().Length, Is.GreaterThan(20));
                foreach (var companion in new[] { fox, panda })
                {
                    var surfaces = companion.GetComponentsInChildren<MeshRenderer>();
                    int drawn = surfaces.Count(surface => surface.enabled);
                    int original = surfaces.Count(surface => surface.name != "Batched toy surfaces");
                    Assert.That(drawn, Is.LessThanOrEqualTo(original / 2), companion.name);
                }
                var arm = fox.Find("Shoulder pivot");
                var pose = arm.localRotation;
                yield return new WaitForSecondsRealtime(.26f);
                Assert.That(Quaternion.Angle(pose, arm.localRotation), Is.GreaterThan(.1f));
            }
            else
                foreach (string card in new[] { "모리 그림", "판다 그림" })
                    Assert.That(GameObject.Find(card).GetComponentInChildren<RawImage>().texture, Is.Not.Null, card);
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
            yield return WalkToChallenge();
            Tap("나");
            Tap("가");
            Tap("홈");
            Tap("오늘의 학습");
            Tap("소리 방울 복습");
            yield return WalkToChallenge();
            See("1번째 · 전체 3");
            Tap("가");
            yield return WaitForLabel("2번째 · 전체 3");
            Tap("홈");
            Tap("오늘의 학습");
            See("복습 이어 하기");
            Tap("이어 하기");
            yield return WalkToChallenge();
            See("2번째 · 추천 15분");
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
            yield return WalkToChallenge();
            See("나비를 완성해 봐!");
            var train = GameObject.Find("Wooden locomotive");
            if (train != null)
            {
                Assert.That(train.transform.Find("Blender Locomotive"), Is.Not.Null);
                Assert.That(train.transform.Find("Blender Wagon"), Is.Not.Null);
                var wheels = train.transform.Cast<Transform>().Where(child => child.name == "Rolling wheel").ToArray();
                Assert.That(wheels.Length, Is.EqualTo(5));
                Assert.That(wheels.All(wheel => wheel.Find("Blender Wheel") != null), Is.True);
            }
            Tap("다");
            Assert.That(GameObject.Find("Word socket"), Is.Not.Null);
            string[] syllables = { "비", "과", "차" };
            string[] words = { "나비", "사과", "기차" };
            string[] pictures = { "Butterfly", "Apple", "Train" };
            for (int i = 0; i < syllables.Length; i++)
            {
                var picture = GameObject.Find("Picture").GetComponent<RawImage>();
                Assert.That(picture.texture.name, Is.EqualTo(pictures[i]));
                var tile = FindButton(syllables[i]).transform;
                var slot = GameObject.Find("Word socket").transform;
                float origin = tile.position.y;
                Tap(syllables[i]);
                Assert.That(tile.GetComponent<Button>().interactable, Is.False);
                yield return WaitForLabel("낱말 완성! " + words[i]);
                Assert.That(tile.position.y, Is.GreaterThan(origin));
                Assert.That(tile.position.y, Is.EqualTo(slot.position.y).Within(1));
                Assert.That(slot.gameObject.activeSelf, Is.False);
                if (i < 2) yield return WaitForLabel($"{i + 2}번째 · 전체 3");
            }
            yield return WaitForLabel("장난감 기차 마을 완료!");
            See("기차가 화물을 배달했어!");
            Assert.That(GameObject.Find("Chapter end popup"), Is.Not.Null);
            Assert.That(FindButton("다음 탐험").transform.Find("Continue glow"), Is.Not.Null);
            yield return new WaitForSecondsRealtime(1.3f);
            See("장난감 기차 마을 완료!");
            Tap("다음 탐험");
            yield return WalkToChallenge();
            yield return null;
            See("ㄱ 따라 써 봐!");
        }

        [UnityTest]
        public IEnumerator ChapterStopReturnsHomeAndKeepsTheCompletedCheckpoint()
        {
            yield return WaitForHome();
            PlayerPrefs.SetString(Counting, "{\"Version\":1,\"Index\":5,\"Minutes\":15}");
            Tap("수학 탐험");
            Tap("과일 세기");
            yield return WalkToChallenge();
            See("6번째 · 전체 6");
            Tap("0");
            yield return WaitForLabel("과일 숲 완료!");
            Tap("그만");
            See("오늘의 학습");
            Assert.That(PlayerPrefs.GetString(Counting), Does.Contain("\"Index\":6"));
        }

        [UnityTest]
        public IEnumerator RewardsAndBackdropsImportFromResources()
        {
            var korean = Resources.Load<Font>("Taltalk/NotoSansKR");
            Assert.That(korean, Is.Not.Null);
            foreach (char glyph in "·‘’ㅂ비읍".Distinct()) Assert.That(korean.HasCharacter(glyph), Is.True, glyph.ToString());
            var countingCues = Enumerable.Range(1, 20).Select(value => "Count" + value.ToString("00", CultureInfo.InvariantCulture));
            var totalCues = Enumerable.Range(0, 21).Select(value => "CountTotal" + value.ToString("00", CultureInfo.InvariantCulture));
            var hangul = "ㄱㄴㄷㄹㅁㅂㅅㅇㅈㅊㅋㅌㅍㅎㅏㅑㅓㅕㅗㅛㅜㅠㅡㅣ가나다고비".Select(c => c.ToString()).Append("나비");
            string Key(string glyph) => string.Concat(glyph.Select(c => ((int)c).ToString("X4", CultureInfo.InvariantCulture)));
            var names = hangul.Select(glyph => "Name" + Key(glyph));
            var writingCues = hangul.Concat(Enumerable.Range(0, 100).Select(n => n.ToString(CultureInfo.InvariantCulture)))
                .Select(glyph => "Write" + Key(glyph));
            var comparison = new[] { "Left", "Right" }.SelectMany(side => new[] { "More", "Fewer", "Larger", "Smaller" }
                .Select(relation => "Compare" + side + relation));
            string[] sharedCues = { "Good", "Nice", "Excellent", "Chime", "Ga", "CountAgain", "CountEmpty", "Rest", "HangulMapGuide",
                "ListenInstruction", "WordInstruction", "CountApple", "CountPear", "CountStrawberry", "ChapterContinue",
                "ChapterDone", "ChapterStop", "DailyDone", "ReviewDone", "WritingSecondNumber", "WritingSecondLetter", "WritingDone",
                "GuideHomePaths", "GuideDailyPlan", "GuideDailyMore", "GuideHangulNext", "GuidePictureMap", "GuideMathNext",
                "GuideWritingList", "GuideWriteRound", "WritingPraise", "PictureListen" };
            foreach (string cue in sharedCues.Concat(countingCues).Concat(totalCues).Concat(writingCues).Concat(names).Concat(comparison))
            {
                var clip = Resources.Load<AudioClip>("Taltalk/Audio/" + cue);
                Assert.That(clip, Is.Not.Null, cue);
                Assert.That(clip.channels, Is.EqualTo(1), cue);
            }
            foreach (string art in new[] { "Launch", "Meadow", "OrchardClean", "FruitForest", "RailwayMeadow", "TrainClean", "SpaceClean", "CreekClean",
                "Apple", "MoriPortrait", "PandaPortrait", "Rest", "StickerLantern", "StickerTrain",
                "StickerBridge", "StickerFruit", "StickerRocket", "StickerSeesaw" })
                Assert.That(Resources.Load<Texture2D>("Taltalk/" + art), Is.Not.Null, art);
            foreach (string art in new[] { "Butterfly", "Train" })
                Assert.That(Resources.Load<Texture2D>("Taltalk/Pictures/" + art), Is.Not.Null, art);
            yield return null;
        }

        private static bool VoiceCueIsPlaying(string cue) => GameObject.Find("Taltalk").GetComponents<AudioSource>()
            .Any(source => source.clip != null && source.clip.name == cue);

        private static IEnumerator WaitForHome()
        {
            float timeout = Time.realtimeSinceStartup + 4f;
            while (GameObject.Find("Launch presentation") != null && Time.realtimeSinceStartup < timeout)
                yield return null;
            Assert.That(GameObject.Find("Launch presentation"), Is.Null);
        }

        private static void SeeGuideNear(float x, float y)
        {
            Canvas.ForceUpdateCanvases();
            var board = (RectTransform)GameObject.Find("Writing board").transform;
            float side = Mathf.Min(board.rect.height - 12, board.rect.width - 16);
            var point = board.rect.center + new Vector2(x - .5f, .5f - y) * side;
            var mesh = board.GetComponent<CanvasRenderer>().GetMesh();
            Assert.That(mesh, Is.Not.Null);
            var vertices = mesh.vertices;
            var colors = mesh.colors32;
            var outline = new Color32(116, 155, 142, 255);
            Assert.That(vertices.Where((vertex, index) => colors[index].Equals(outline))
                .Any(vertex => Vector2.Distance(vertex, point) < side * .072f), Is.True);
        }

        private static void TraceInSquare(int cell, int cells, params Vector2[] points)
        {
            Canvas.ForceUpdateCanvases();
            var board = (RectTransform)GameObject.Find("Writing board").transform;
            float side = Mathf.Min(board.rect.height - 12, (board.rect.width - cells * 16) / cells);
            float x = board.rect.center.x - (cells * side + (cells - 1) * 16) / 2 + cell * (side + 16);
            float y = board.rect.center.y + side / 2;
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, pointerId = -1 };
            for (int i = 0; i < points.Length; i++)
            {
                pointer.position = board.TransformPoint(new Vector2(x + points[i].x * side, y - points[i].y * side));
                if (i == 0) ExecuteEvents.Execute(board.gameObject, pointer, ExecuteEvents.pointerDownHandler);
                else ExecuteEvents.Execute(board.gameObject, pointer, ExecuteEvents.dragHandler);
            }
            ExecuteEvents.Execute(board.gameObject, pointer, ExecuteEvents.pointerUpHandler);
        }

        private static IEnumerator WalkToChallenge()
        {
            if (FindButton("앞으로") == null && FindButton("도전하기") == null) yield break;
            float deadline = Time.realtimeSinceStartup + 6;
            while (FindButton("도전하기") == null && Time.realtimeSinceStartup < deadline)
            {
                FindButton("앞으로")?.onClick.Invoke();
                yield return null;
            }
            Tap("도전하기");
        }

        private static IEnumerator WaitForLabel(string caption, bool enterEncounter = true)
        {
            float timeout = Time.realtimeSinceStartup + 9;
            while (!FindTextLabels().Any(label => label.text == caption) && Time.realtimeSinceStartup < timeout)
            {
                if (enterEncounter && FindButton("앞으로") != null) yield return WalkToChallenge();
                else yield return null;
            }
            See(caption);
        }

        private static void TapFruitEdge(Button button, float vertical)
        {
            Canvas.ForceUpdateCanvases();
            var corners = new Vector3[4];
            ((RectTransform)button.transform).GetWorldCorners(corners);
            var point = new Vector2((corners[0].x + corners[2].x) / 2, Mathf.Lerp(corners[0].y, corners[2].y, vertical));
            var pointer = new PointerEventData(EventSystem.current) { position = point };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Assert.That(hits[0].gameObject, Is.SameAs(button.gameObject));
            ExecuteEvents.Execute(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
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
