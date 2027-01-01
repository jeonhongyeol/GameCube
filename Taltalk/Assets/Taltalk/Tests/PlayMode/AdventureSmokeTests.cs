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
            "Taltalk.lesson.HangulWordToPicture", "Taltalk.lesson.HangulInitialSound", "Taltalk.lesson.HangulWordBuild",
            "Taltalk.lesson.BigCounting", "Taltalk.lesson.Sequences", "Taltalk.lesson.Equations",
            "Taltalk.lesson.Review", "Taltalk.learning.reviewNeeds", "Taltalk.lesson.HangulPictures",
            "Taltalk.lesson.EnglishLowercase", "Taltalk.lesson.EnglishUppercase", "Taltalk.lesson.EnglishPictures",
            "Taltalk.dolls.owned", "Taltalk.theater.book.key"
        };
        private readonly string[] integerKeys =
        {
            Skill, Minutes, Mute, ReduceMotion, LegacyFifteen, LegacyGa,
            "Taltalk.adventure.awards", Companion, "Taltalk.dolls.spent", "Taltalk.theater.book",
            "Taltalk.theater.parentTips", "Taltalk.theater.findTogether", "Taltalk.theater.star.Morning"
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
            // These geometry tests need the same starter fruit, syllables and bubble art.
            foreach (string key in new[] { Counting, "Taltalk.lesson.HangulSounds", "Taltalk.lesson.HangulPictures" })
                PlayerPrefs.SetString(key, "{\"Version\":2,\"Index\":0,\"Minutes\":15}");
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
        public IEnumerator HubKeepsThreeWorldsAndBothLearningRoutesVisible()
        {
            yield return WaitForHome();
            See("어디로 모험을 떠날까?");
            See("반딧불 초원");
            See("과일 숲");
            See("알파벳 정원");
            var garden = GameObject.Find("알파벳 정원/World");
            Assert.That(garden.GetComponent<Button>(), Is.Not.Null);
            Assert.That(garden.GetComponent<RawImage>().texture.name, Is.EqualTo("AlphabetGarden"));
            if (GameObject.Find("Toy render stage") != null)
                foreach (string key in new[] { "G", "N", "Vowel", "1", "2", "3", "A", "B", "C" })
                    Assert.That(GameObject.Find("Blender Portal" + key), Is.Not.Null);
            foreach (string route in new[] { "한글 모험", "수학 탐험", "영어 모험" })
            {
                var image = FindButton(route).GetComponent<Image>();
                Assert.That(image.sprite.texture.name, Is.EqualTo("Canopy"));
                Assert.That(image.type, Is.EqualTo(Image.Type.Sliced));
                Assert.That(image.sprite.rect.width, Is.EqualTo(512));
            }
            Assert.That(FindButton("오늘의 학습"), Is.Not.Null);
            Assert.That(FindButton("자유 따라쓰기"), Is.Not.Null);
            garden.GetComponent<Button>().onClick.Invoke();
            See("알파벳 정원");
            See("apple");
            foreach (string action in new[] { "알파벳 짝꿍", "영어 듣기 극장", "Sing Along", "그림 영어 단어" })
                Assert.That(FindButton(action), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator HomeRestoresMotionAndTheRenderedFriendChangesEvenWhenMuted()
        {
            yield return WaitForHome();
            Tap("설정");
            Tap("움직임 줄이기");
            See("움직임 꺼짐");
            Tap("홈");
            Tap("움직임 켜기");
            Assert.That(PlayerPrefs.GetInt(ReduceMotion), Is.Zero);
            See("같이 점프!");
            Assert.That(GameObject.Find("Story motion"), Is.Not.Null);
            if (GameObject.Find("Toy render stage") == null) yield break;
            yield return new WaitForSecondsRealtime(1.2f);
            var camera = GameObject.Find("Toy camera").GetComponent<Camera>();
            var view = GameObject.Find("Live toys").GetComponent<RawImage>();
            var before = FriendPixels(camera.targetTexture);
            camera.enabled = false;
            camera.targetTexture = null;
            view.texture = null;
            Tap("같이 점프!");
            yield return new WaitForSecondsRealtime(.55f);
            Assert.That(camera.enabled, Is.True);
            Assert.That(view.texture, Is.Not.Null);
            Assert.That(camera.targetTexture, Is.SameAs(view.texture));
            var after = FriendPixels(camera.targetTexture);
            int changed = before.Zip(after, (a, b) => Mathf.Abs(a.a - b.a) + Mathf.Abs(a.r - b.r)
                + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b)).Count(diff => diff > 25);
            Assert.That(changed, Is.GreaterThan(before.Length / 20), "The displayed texture, not only the rig, must move");
            Tap("설정");
            See("움직임 켜짐");
        }

        private static Color32[] FriendPixels(RenderTexture surface)
        {
            var previous = RenderTexture.active;
            int size = Mathf.Max(8, surface.height / 5);
            var sample = new Texture2D(size, size, TextureFormat.RGBA32, false);
            try
            {
                RenderTexture.active = surface;
                sample.ReadPixels(new Rect(surface.width * .34f - size / 2, surface.height * .43f, size, size), 0, 0);
                return sample.GetPixels32();
            }
            finally
            {
                RenderTexture.active = previous;
                Object.Destroy(sample);
            }
        }

        [UnityTest]
        public IEnumerator MonsterBlocksProgressUntilCorrectAndResumesTheSameChallenge()
        {
            yield return WaitForHome();
            Tap("수학 탐험");
            Tap("과일 세기");
            CheckNoBanner();
            Assert.That(GameObject.Find("사과 1"), Is.Null);
            Assert.That(FindButton("도전하기"), Is.Null);
            var backdrop = GameObject.Find("Taltalk canvas").GetComponent<RawImage>();
            var originalRegion = backdrop.texture.name;
            StringAssert.StartsWith("TrailVista", originalRegion);
            var firstFriend = GameObject.Find("Trail monster");
            string model = firstFriend == null ? null : firstFriend.transform.GetChild(0).name;
            float trailSize = firstFriend == null ? 0 : firstFriend.transform.localScale.x;
            if (model != null)
            {
                StringAssert.StartsWith("Blender ", model);
                var leftDoor = GameObject.Find("Blender LatchLeft");
                Assert.That(leftDoor, Is.Not.Null);
                Assert.That(leftDoor.transform.localRotation, Is.EqualTo(Quaternion.identity));
                Assert.That(GameObject.Find("Trail shade"), Is.Not.Null);
                var skin = firstFriend.GetComponentInChildren<SkinnedMeshRenderer>();
                Assert.That(skin, Is.Not.Null);
                Assert.That(skin.bones.Length, Is.EqualTo(14));
                var head = skin.bones[1];
                Assert.That(head.Find("Locked face").GetComponent<MeshFilter>().sharedMesh.vertexCount, Is.GreaterThan(100));
                foreach (int eye in new[] { 6, 7 })
                {
                    Assert.That(skin.bones[eye].parent, Is.EqualTo(head));
                    Assert.That(skin.bones[eye].Find("Blink eye").GetComponent<MeshRenderer>(), Is.Not.Null);
                }
                Assert.That(skin.bones[3].localRotation, Is.Not.EqualTo(Quaternion.identity));
            }
            var camera = GameObject.Find("Toy camera")?.transform;
            Vector3 start = camera != null ? camera.position : Vector3.zero;
            Assert.That(FindButton("왼쪽"), Is.Null);
            Assert.That(FindButton("오른쪽"), Is.Null);
            Assert.That(FindButton("앞으로").image.sprite.name, Is.EqualTo("TrailGo"));
            Tap("앞으로");
            yield return new WaitForSecondsRealtime(.25f);
            if (camera != null) Assert.That(camera.position, Is.EqualTo(start));
            Assert.That(GameObject.Find("Forest orbit"), Is.Null);

            yield return EnterChallenge();
            Assert.That(backdrop.texture.name, Is.EqualTo(originalRegion));
            Tap("2");
            See("1번째 · 전체 10");
            Assert.That(FindButton("앞으로"), Is.Null);
            Tap("홈");
            Tap("수학 탐험");
            Tap("과일 세기");
            See("1번째 · 전체 10");
            Assert.That(FindButton("앞으로"), Is.Null);
            string[] answers = { "3", "2", "4", "1", "5" };
            for (int i = 0; i < answers.Length; i++)
            {
                if (i > 0)
                {
                    yield return WaitForLabel($"{i + 1}번째 · 전체 10");
                    Assert.That(FindButton("앞으로"), Is.Null);
                    Assert.That(FindButton("도전하기"), Is.Null);
                    Assert.That(backdrop.texture.name, Is.EqualTo(originalRegion));
                }
                if (model != null)
                {
                    var guest = GameObject.Find("Trail monster").transform;
                    Assert.That(guest.GetChild(0).name, Is.EqualTo(model));
                    Assert.That(guest.localScale.x, Is.LessThan(trailSize));
                }
                Tap(answers[i]);
            }

            yield return WaitForEscape();
            if (model != null)
            {
                var visitor = GameObject.Find("Trail monster").transform;
                Assert.That(visitor.GetChild(0).name, Is.EqualTo(model));
                Assert.That(visitor.localScale.x, Is.EqualTo(trailSize).Within(.001f));
                if (PlayerPrefs.GetInt("Taltalk.settings.reduceMotion", 0) == 0)
                {
                    yield return new WaitForSecondsRealtime(.82f);
                    foreach (string panel in new[] {"Blender LatchLeft","Blender LatchRight"})
                        Assert.That(Quaternion.Angle(Quaternion.identity,GameObject.Find(panel).transform.localRotation),
                            Is.GreaterThan(50f));
                }
            }
            Assert.That(backdrop.texture.name, Is.EqualTo(originalRegion));
            yield return WaitForLabel("앞으로");
            CheckNoBanner();
            Assert.That(backdrop.texture.name, Is.Not.EqualTo(originalRegion));
            if (model != null)
                Assert.That(GameObject.Find("Trail monster").transform.GetChild(0).name, Is.Not.EqualTo(model));
            Assert.That(FindButton("앞으로"), Is.Not.Null);
            Assert.That(FindButton("도전하기"), Is.Null);
        }

        [UnityTest]
        public IEnumerator CompanionLooksAtLessonAndCatchesAStarAfterTheAnswer()
        {
            yield return WaitForHome();
            Tap("한글 모험");
            Tap("반딧불 초원");
            yield return EnterChallenge();
            See("어떤 소리가 들리니?");
            CheckCompanionGuide();
            CheckNoBanner();
            var body = GameObject.Find("Mori").transform;
            if (GameObject.Find("Toy render stage") == null)
            {
                var renderer = body.Find("Portrait art").GetComponent<CanvasRenderer>();
                Canvas.ForceUpdateCanvases();
                var before = renderer.GetMesh().vertices;
                Assert.That(before.Length, Is.GreaterThan(4));
                yield return new WaitForSecondsRealtime(.2f);
                Canvas.ForceUpdateCanvases();
                Assert.That(renderer.GetMesh().vertices.SequenceEqual(before), Is.False);
                yield break;
            }
            var head = body.Find("Head pivot");
            var pupil = head.Find("Blink pivot/Gaze pivot");
            Assert.That(body.GetComponentsInChildren<MeshRenderer>().Any(r => r.enabled), Is.True);
            var rotation = head.localRotation;
            yield return new WaitForSecondsRealtime(.34f);
            Assert.That(head.localRotation, Is.Not.EqualTo(rotation));
            Assert.That(pupil.localPosition.sqrMagnitude, Is.GreaterThan(0));
            Tap("나");
            Assert.That(GameObject.Find("Friendship star"), Is.Null);
            float resting = body.localPosition.y;
            Tap("가");
            var reward = GameObject.Find("Friendship star").transform;
            float timeout = Time.realtimeSinceStartup + 2;
            float start = float.NegativeInfinity;
            float peak = resting;
            while (reward.gameObject.activeInHierarchy && Time.realtimeSinceStartup < timeout)
            {
                start = Mathf.Max(start, reward.localPosition.x);
                peak = Mathf.Max(peak, body.localPosition.y);
                if (GameObject.Find("Victory confetti") != null) break;
                yield return null;
            }
            Assert.That(peak, Is.GreaterThan(resting + .12f));
            Assert.That(reward.localPosition.x, Is.LessThan(start - .35f));
            Assert.That(GameObject.Find("Victory confetti"), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator ACorrectBubbleLightsOneLanternWithMotionReduced()
        {
            yield return WaitForHome();
            PlayerPrefs.SetInt(ReduceMotion, 1);
            Tap("한글 모험");
            Tap("반딧불 초원");
            yield return EnterChallenge();
            Assert.That(GameObject.Find("Story motion"), Is.Null);
            var world = GameObject.Find("Toy render stage");
            if (world == null) Assert.Ignore("Realtime toy render targets need a graphics device.");
            var head = GameObject.Find("Mori").transform.Find("Head pivot");
            Quaternion resting = head.localRotation;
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
            Assert.That(head.localRotation, Is.EqualTo(resting));
            Assert.That(GameObject.Find("Friendship star"), Is.Null);
        }

        [UnityTest]
        public IEnumerator OrchardCameraPaintingAndFruitControlsStayInPlace()
        {
            yield return WaitForHome();
            Tap("수학 탐험");
            Tap("과일 세기");
            yield return EnterChallenge();
            if (GameObject.Find("Toy render stage") == null) Assert.Ignore("Realtime toy render targets need a graphics device.");
            var fruitButton = (RectTransform)GameObject.Find("사과 1").transform;
            var control = fruitButton.position;
            Assert.That(GameObject.Find("Mori"), Is.Not.Null);
            var camera = GameObject.Find("Toy camera").GetComponent<Camera>();
            Vector3 cameraStart = camera.transform.position;
            var painting = GameObject.Find("Taltalk canvas").GetComponent<RawImage>();
            var crop = painting.uvRect;
            var projection = camera.projectionMatrix;
            yield return new WaitForSecondsRealtime(.35f);
            Assert.That(camera.transform.position, Is.EqualTo(cameraStart));
            Assert.That(camera.projectionMatrix, Is.EqualTo(projection));
            Assert.That(painting.uvRect, Is.EqualTo(crop));
            Assert.That(fruitButton.position, Is.EqualTo(control));
            Assert.That(GameObject.Find("Apple").transform.Find("Fruit body").GetComponent<MeshRenderer>(), Is.Not.Null);
            Tap("3");
            yield return WaitForLabel("2번째 · 전체 10");
        }

        [UnityTest]
        public IEnumerator PictureWordBubblesFloatAndBurstWithTheirTouchTargets()
        {
            yield return WaitForHome();
            Tap("한글 모험");
            var scroll = GameObject.Find("Hangul adventures").GetComponent<ScrollRect>();
            Assert.That(scroll.content.childCount, Is.EqualTo(7));
            Canvas.ForceUpdateCanvases();
            Tap("다음");
            Assert.That(scroll.horizontalNormalizedPosition, Is.EqualTo(.5f).Within(.01f));
            Tap("그림 방울");
            yield return EnterChallenge();
            CheckCompanionGuide();
            CheckNoBanner();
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
            yield return WaitForLabel("2번째 · 전체 25");
            Assert.That(GameObject.Find("Picture").GetComponent<RawImage>().texture.name, Is.EqualTo("Apple"));
        }

        [UnityTest]
        public IEnumerator EnglishAdventureMatchesBothCasesAndResumesPictureVocabulary()
        {
            yield return WaitForHome();
            Tap("영어 모험");
            Tap("알파벳 짝꿍");
            yield return EnterChallenge();
            var sample = GameObject.Find("English letter card").transform.Find("Letter sample");
            string pair = sample.Find("대문자").GetComponentInChildren<Text>().text +
                sample.Find("소문자").GetComponentInChildren<Text>().text;
            Assert.That(pair.Length, Is.EqualTo(2));
            Assert.That(pair[1], Is.EqualTo(char.ToLowerInvariant(pair[0])));
            Assert.That(FindTextLabels().Any(label => label.text == pair), Is.False);
            TapPair(pair);
            See($"대문자 {pair[0]} · 소문자 {pair[1]}! 맞았어!");
            Tap("홈");
            Tap("영어 모험");
            Tap("그림 영어 단어");
            yield return EnterChallenge();
            var firstPicture = GameObject.Find("Picture").GetComponent<RawImage>().texture.name;
            Assert.That(GameObject.Find("Hanging lesson sign"), Is.Null);
            Assert.That(GameObject.Find("Bottom prompt pill"), Is.Null);
            CheckCompanionGuide();
            CheckNoBanner();
            Tap("낱말 힌트");
            string target = BubbleAnswer();
            Tap(target);
            Assert.That(FindTextLabels().Any(t => t.text.StartsWith(target + " · ")), Is.True);
            yield return WaitForLabel("2번째 · 전체 10");
            var secondPicture = GameObject.Find("Picture").GetComponent<RawImage>().texture.name;
            Assert.That(secondPicture, Is.Not.EqualTo(firstPicture));
            Tap("홈");
            Tap("영어 모험");
            Tap("그림 영어 단어");
            yield return EnterChallenge();
            Assert.That(GameObject.Find("Picture").GetComponent<RawImage>().texture.name, Is.EqualTo(secondPicture));
            Assert.That(PlayerPrefs.HasKey("Taltalk.learning.reviewNeeds"), Is.False);
        }

        [UnityTest]
        public IEnumerator SongsFollowAudioAndStopAfterTwoPasses()
        {
            yield return WaitForHome();
            Tap("영어 모험");
            Tap("Sing Along");
            Tap("More songs");
            See("Sleepy Moon");
            Tap("First songs");
            Tap("Sing on the Farm");
            var track = GameObject.Find("Lyrics").GetComponentInParent<AudioSource>();
            Assert.That(track.clip.length, Is.EqualTo(60).Within(.1f));
            Assert.That(GameObject.Find("Song translation"), Is.Null);
            var lyric = GameObject.Find("Lyrics").GetComponentInChildren<Text>();
            Assert.That(lyric.text, Does.Contain("<b>Rise</b>"));
            Tap("Parent tip");
            See("일어나요, 아침이에요!");
            Tap("Hide tip");
            track.timeSamples = track.clip.frequency * 3;
            yield return null;
            yield return null;
            Assert.That(GameObject.Find("Singing picture").GetComponent<RawImage>().texture.name, Is.EqualTo("Farm1"));
            Tap("Pause");
            yield return null;
            yield return null;
            Assert.That(track.isPlaying, Is.False);
            Tap("Play");
            yield return null;
            yield return null;
            track.timeSamples = track.clip.samples - track.clip.frequency / 4;
            yield return WaitForLabel("2 / 2");
            track.timeSamples = track.clip.samples - track.clip.frequency / 4;
            yield return WaitForLabel("Great job!");
            Assert.That(track.isPlaying, Is.False);
            Tap("Next song");
            See("Splash in the Rain");
            Tap("Songs");
            See("More songs");
        }

        [UnityTest]
        public IEnumerator TheaterReadsEnglishThenKoreanEvenWithTipsHidden()
        {
            yield return WaitForHome();
            PlayerPrefs.SetInt(Mute, 0);
            Tap("영어 모험");
            Tap("영어 듣기 극장");
            Tap("좋은 아침, 보리야");
            var caption = GameObject.Find("Listening caption").GetComponentInChildren<Text>();
            string opening = caption.text;
            Assert.That(VoiceCueIsPlaying("BookMorning00"), Is.True);
            // A word tap during the English line must wait for the Korean translation.
            GameObject.Find("Find the picture").GetComponent<Button>().onClick.Invoke();
            foreach (string cue in new[] { "BookMorning00Ko", "BookMorning00Key", "BookMorning01", "BookMorning01Ko" })
            {
                float deadline = Time.realtimeSinceStartup + 8;
                while (!VoiceCueIsPlaying(cue) && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Assert.That(VoiceCueIsPlaying(cue), Is.True, cue);
                Assert.That(GameObject.Find("Parent translation"), Is.Null);
                if (cue.StartsWith("BookMorning00")) Assert.That(caption.text, Is.EqualTo(opening));
                else Assert.That(caption.text, Is.EqualTo("Good morning, sleepyhead!"));
            }
            Tap("다시 듣기");
            Assert.That(VoiceCueIsPlaying("BookMorning01"), Is.True);
            Tap("다음 쪽");
            Assert.That(VoiceCueIsPlaying("BookMorning10"), Is.True);
        }

        [UnityTest]
        public IEnumerator TheaterOpensAShortFilmWithFourScenes()
        {
            yield return WaitForHome();
            Tap("영어 모험");
            Tap("영어 듣기 극장");
            Tap("자연·계절");
            Tap("짧은 동화");
            See("4장짜리 짧은 동화");
            Tap("빗물에 띄운 배");
            See("동화 감상");
            See("1 / 4쪽");
            Assert.That(GameObject.Find("Story picture").GetComponent<RawImage>().texture.name, Is.EqualTo("Rain4"));
            Tap("다음 쪽");
            See("2 / 4쪽");
            Tap("다음 쪽");
            Tap("다음 쪽");
            See("4 / 4쪽");
            Assert.That(FindButton("다음 쪽"), Is.Null);
        }

        [UnityTest]
        public IEnumerator TheaterPlaysPausesRepeatsAndContinues()
        {
            yield return WaitForHome();
            Tap("영어 모험");
            Tap("영어 듣기 극장");
            See("한 편 약 3~4분");
            Tap("동물 친구");
            See("알에서 나온 공룡");
            Tap("마음·놀이");
            See("깜짝 할로윈");
            Tap("탈것·직업");
            See("기차 타고 산으로");
            See("달나라 대모험");
            Tap("자연·계절");
            See("별빛 캠핑");
            Tap("우리 하루");
            Tap("좋은 아침, 보리야");
            Tap("동화 감상");
            See("함께 찾기");
            See("1 / 8쪽");
            var first = GameObject.Find("Story picture").GetComponent<RawImage>().texture;
            Assert.That(first.name, Is.EqualTo("Morning0"));
            Assert.That(GameObject.Find("Listening caption").GetComponentInChildren<Text>().text, Does.Contain("<color="));
            Assert.That(GameObject.Find("Parent translation"), Is.Null);
            Tap("부모 팁");
            Assert.That(GameObject.Find("Parent translation").GetComponentInChildren<Text>().text, Does.Contain("<b>커튼</b>"));
            yield return null;
            Assert.That(GameObject.Find("Expression marker").GetComponent<Graphic>().canvasRenderer.materialCount,
                Is.GreaterThan(0));
            Tap("다음 쪽");
            See("2 / 8쪽");
            Assert.That(GameObject.Find("Parent translation").GetComponentInChildren<Text>().text, Does.Contain("<b>팔</b>"));
            Tap("팁 숨기기");
            Assert.That(GameObject.Find("Story picture").GetComponent<RawImage>().texture.name, Is.EqualTo("Morning1"));
            Tap("이전 쪽");
            Assert.That(GameObject.Find("Parent translation"), Is.Null);
            var caption = GameObject.Find("Listening caption").GetComponentInChildren<Text>();
            string opening = caption.text;
            Tap("일시정지");
            yield return new WaitForSecondsRealtime(6);
            See(opening);
            Tap("재생");
            Tap("한 편만");
            See("한 편 반복");
            yield return new WaitForSecondsRealtime(6.4f);
            Assert.That(caption.text, Is.Not.EqualTo(opening));
            yield return WaitForLabel("Can you find the curtains?", 5);
            GameObject.Find("Find the picture").GetComponent<Button>().onClick.Invoke();
            Assert.That(caption.text, Does.StartWith("Yes!"));
            yield return WaitForLabel("오늘의 단어", 18);
            Tap("일시정지");
            Tap("curtains");
            See("asleep");
            Assert.That(PlayerPrefs.HasKey("Taltalk.theater.star.Morning"), Is.False);
            Tap("재생");
            Tap("한 편 반복");
            See("연속 재생");
            Tap("다음 편");
            See("Let's Go Shopping");
            See("연속 재생");
            Tap("목록");
            See("한 편 약 3~4분");
        }

        [UnityTest]
        public IEnumerator AlphabetResumesOlderSaveWithoutInterruptingWithAStory()
        {
            yield return WaitForHome();
            PlayerPrefs.SetString("Taltalk.lesson.EnglishUppercase", "{\"Version\":2,\"Index\":12,\"Minutes\":15}");
            Tap("영어 모험");
            Tap("알파벳 짝꿍");
            yield return EnterChallenge();
            See("13번째 · 전체 30");
            TapPair("Mm");
            yield return WaitForLabel("14번째 · 전체 30");
            See("N");
            See("n");
        }

        [UnityTest]
        public IEnumerator OnlyMovableBlocksSparkleAndTheyStackOnTheirTray()
        {
            yield return WaitForHome();
            PlayerPrefs.SetInt(Skill, 1);
            PlayerPrefs.SetInt(ReduceMotion, 1);
            PlayerPrefs.SetString(Operations, "{\"Version\":2,\"Index\":0,\"Minutes\":15}");
            Tap("수학 탐험");
            Tap("더하고 빼기");
            yield return EnterChallenge();
            for (int remaining = 3; remaining >= 0; remaining--)
            {
                var tokens = GameObject.Find("Blocks").transform;
                var sources = tokens.GetComponentsInChildren<Button>();
                Assert.That(tokens.childCount, Is.EqualTo(5));
                Assert.That(sources.Length, Is.EqualTo(remaining));
                Assert.That(sources.All(b => b.transform.Find("Continue glow") != null), Is.True);
                if (remaining > 0) sources[0].onClick.Invoke();
            }
            var seated = GameObject.Find("Blocks").GetComponentsInChildren<RectTransform>()
                .Where(t => t.name == "Block").ToArray();
            Assert.That(seated.Count(t => t.anchorMin.y < .4f), Is.EqualTo(3));
            Assert.That(seated.All(t => t.anchorMax.x < .6f), Is.True);
            Tap("5");
            See("모두 5개야!");
        }

        [UnityTest]
        public IEnumerator ApplesCountOnceAndContinueToNextQuestion()
        {
            yield return WaitForHome();
            Tap("수학 탐험");
            Tap("더하고 빼기");
            CheckNoBanner();
            Tap("과일 세기");
            yield return EnterChallenge();
            CheckNoBanner();
            var first = GameObject.Find("사과 1").GetComponent<Button>();
            TapFruitEdge(first, .96f);
            first.onClick.Invoke();
            Assert.That(GameObject.Find("Fruit count 1").GetComponentInChildren<Text>().text, Is.EqualTo("1"));
            TapFruitEdge(GameObject.Find("사과 2").GetComponent<Button>(), .04f);
            Assert.That(GameObject.Find("Fruit count 2").GetComponentInChildren<Text>().text, Is.EqualTo("2"));
            GameObject.Find("사과 3").GetComponent<Button>().onClick.Invoke();
            Assert.That(GameObject.Find("Fruit count 3").GetComponentInChildren<Text>().text, Is.EqualTo("3"));
            Tap("2");
            CheckNoBanner();
            Tap("3");
            See("사과가 세 개야!");
            Assert.That(FindButton("다음"), Is.Null);
            yield return WaitForLabel("2번째 · 전체 10");
        }

        [UnityTest]
        public IEnumerator QuietFruitScreenPointsAtTheNextUncountedFruitEvenWhenMuted()
        {
            yield return WaitForHome();
            Tap("수학 탐험");
            Tap("과일 세기");
            yield return EnterChallenge();
            GameObject.Find("사과 1").GetComponent<Button>().onClick.Invoke();
            Assert.That(GameObject.Find("Fruit count 1").GetComponentInChildren<Text>().text, Is.EqualTo("1"));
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
            yield return EnterChallenge();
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
            yield return EnterChallenge();
            CheckNoBanner();
            Tap(BubbleAnswer());
            Tap("잠깐 쉬기");
            yield return new WaitForSecondsRealtime(1.3f);
            See("완료 1개 · 건너뛰기 0개");
            Tap("이어 하기");
            yield return EnterChallenge();
            yield return WaitForLabel("2번째 · 추천 15분");
            Tap("잠깐 쉬기");
            var shade = (RectTransform)GameObject.Find("Full screen pause shade").transform;
            Assert.That(shade.anchorMin, Is.EqualTo(Vector2.zero));
            Assert.That(shade.anchorMax, Is.EqualTo(Vector2.one));
            Assert.That(GameObject.Find("Rest glade").GetComponent<RawImage>().texture, Is.Not.Null);
            Assert.That(GameObject.Find("Practice").GetComponent<CanvasGroup>().alpha, Is.Zero);
            See("완료 1개 · 건너뛰기 0개");
            Tap("자유 따라쓰기");
            Tap("숫자");
            Tap("0");
            See("0");
            Tap("목록");
            Tap("학습으로");
            yield return EnterChallenge();
            See("2번째 · 추천 15분");
            Tap("홈");
            Tap("오늘의 학습");
            Tap("이어 하기");
            yield return EnterChallenge();
            yield return null;
            See("2번째 · 추천 15분");
        }

        [UnityTest]
        public IEnumerator SkippedSequenceWithMistakesOffersSequencePractice()
        {
            yield return WaitForHome();
            string today = System.DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            PlayerPrefs.SetString(Daily, $"{{\"Version\":2,\"Index\":20,\"Minutes\":15,\"Day\":\"{today}\"}}");
            Tap("오늘의 학습");
            Tap("이어 하기");
            yield return EnterChallenge();
            Tap("2");
            CheckNoBanner();
            Tap("2");
            Assert.That(FindButton("3").transform.Find("Child guide pointer"), Is.Not.Null);
            Tap("건너뛰기");
            yield return EnterChallenge();
            Tap("홈");
            Tap("오늘의 학습");
            Tap("숫자 순서 복습");
            yield return EnterChallenge();
            Assert.That(GameObject.Find("Sequence blank"), Is.Not.Null);
            var blank = GameObject.Find("Sequence blank").transform;
            var previous = blank.parent.GetChild(blank.GetSiblingIndex() - 2);
            Tap((int.Parse(previous.GetComponentInChildren<Text>().text) + 1).ToString());
            yield return WaitForLabel("2번째 · 전체 5");
            Tap("홈");
            Tap("오늘의 학습");
            Tap("복습 이어 하기");
            yield return EnterChallenge();
            See("2번째 · 전체 5");
            Assert.That(GameObject.Find("Sequence blank"), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator EquationMistakesRevealCountersThenPointAtAnswer()
        {
            yield return WaitForHome();
            string today = System.DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            PlayerPrefs.SetString(Daily, $"{{\"Version\":2,\"Index\":40,\"Skill\":1,\"Minutes\":15,\"Day\":\"{today}\"}}");
            Tap("오늘의 학습");
            Tap("이어 하기");
            yield return EnterChallenge();
            Assert.That(GameObject.Find("Equation counters"), Is.Null);
            Tap("6");
            CheckNoBanner();
            Assert.That(GameObject.Find("Equation counters"), Is.Not.Null);
            Tap("8");
            Assert.That(FindButton("7").transform.Find("Child guide pointer"), Is.Not.Null);
            Tap("7");
            yield return WaitForLabel("42번째 · 추천 15분");
        }

        [UnityTest]
        public IEnumerator DailyTargetTimeDoesNotInterruptTheNextQuestion()
        {
            yield return WaitForHome();
            string today = System.DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            PlayerPrefs.SetString(Daily, $"{{\"Version\":1,\"Index\":0,\"Minutes\":15,\"Seconds\":900,\"Day\":\"{today}\"}}");
            Tap("오늘의 학습");
            Tap("이어 하기");
            yield return EnterChallenge();
            Tap("가");
            yield return WaitForLabel("2번째 · 계속 학습");
            Assert.That(GameObject.Find("Full screen pause shade"), Is.Null);
            Assert.That(GameObject.Find("Rest glade"), Is.Null);

            Tap("건너뛰기");
            yield return EnterChallenge();
            See("3번째 · 계속 학습");
            Tap("잠깐 쉬기");
            See("완료 1개 · 건너뛰기 1개");
        }

        [UnityTest]
        public IEnumerator DailyContinuationResumesAfterLastRecommendedQuestionAndExtraBatch()
        {
            yield return WaitForHome();
            var now = System.DateTime.Now;
            string today = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            string yesterday = now.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            PlayerPrefs.SetString(Daily, $"{{\"Version\":3,\"Index\":59,\"Minutes\":15,\"Attempts\":59,\"Day\":\"{yesterday}\"}}");
            Tap("오늘의 학습");
            Tap("이어 하기");
            yield return EnterChallenge();
            See("60번째 · 추천 15분");
            Assert.That(GameObject.Find("Writing board"), Is.Not.Null);
            Tap("건너뛰기");
            yield return EnterChallenge();
            See("61번째 · 계속 학습");
            Assert.That(PlayerPrefs.GetString(Daily), Does.Contain("\"DailyRound\":1").And.Contain("\"Skipped\":1")
                .And.Contain($"\"Day\":\"{today}\""));
            Tap("홈");
            Tap("오늘의 학습");
            See("오늘의 목표 완료");
            Tap("이어 하기");
            yield return EnterChallenge();
            See("61번째 · 계속 학습");
            for (int i = 0; i < 15; i++)
            {
                Tap("건너뛰기");
                yield return EnterChallenge();
            }
            See("76번째 · 계속 학습");
            Assert.That(PlayerPrefs.GetString(Daily), Does.Contain("\"DailyRound\":2").And.Contain("\"Skipped\":16"));
            Tap("잠깐 쉬기");
            See("완료 59개 · 건너뛰기 16개");
        }

        [UnityTest]
        public IEnumerator ChieutAndHieutTraceTheTopDashBeforeTheHorizontalBar()
        {
            yield return WaitForHome();
            Tap("자유 따라쓰기");
            Tap("자음");
            Tap("ㅊ");
            See("1/1 칸  ·  1/4 획");
            TraceInSquare(0, 1, new Vector2(.65f, .19f), new Vector2(.35f, .19f));
            See("1/1 칸  ·  1/4 획");
            TraceInSquare(0, 1, new Vector2(.35f, .19f), new Vector2(.5f, .19f), new Vector2(.65f, .19f));
            See("1/1 칸  ·  2/4 획");
            TraceInSquare(0, 1, new Vector2(.2f, .355f), new Vector2(.5f, .355f), new Vector2(.8f, .355f));
            See("1/1 칸  ·  3/4 획");
            Tap("목록");
            Tap("ㅎ");
            See("1/1 칸  ·  1/3 획");
            TraceInSquare(0, 1, new Vector2(.2f, .335f), new Vector2(.5f, .335f), new Vector2(.8f, .335f));
            See("1/1 칸  ·  1/3 획");
            TraceInSquare(0, 1, new Vector2(.35f, .175f), new Vector2(.5f, .175f), new Vector2(.65f, .175f));
            See("1/1 칸  ·  2/3 획");
            TraceInSquare(0, 1, new Vector2(.2f, .335f), new Vector2(.5f, .335f), new Vector2(.8f, .335f));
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
            See("13");
            Tap("이전");
            See("12");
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
            See("5");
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
            PlayerPrefs.SetString(Daily, $"{{\"Version\":2,\"Index\":15,\"Minutes\":15,\"Cell\":0,\"Stroke\":2,\"Day\":\"{today}\"}}");
            Tap("오늘의 학습");
            Tap("이어 하기");
            yield return EnterChallenge();
            See("가");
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
            See("ㅂ");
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
            PlayerPrefs.SetString(Daily, $"{{\"Version\":2,\"Index\":15,\"Minutes\":15,\"Day\":\"{today}\"}}");
            Tap("오늘의 학습");
            Tap("이어 하기");
            yield return EnterChallenge();
            See("가");
            TraceInSquare(0, 1, new Vector2(.138f, .335f), new Vector2(.462f, .335f), new Vector2(.462f, .71f));
            See("1/1 칸  ·  2/3 획");
            Tap("잠깐 쉬기");
            Tap("자유 따라쓰기");
            Tap("숫자");
            Tap("0");
            See("0");
            Tap("목록");
            Tap("학습으로");
            yield return EnterChallenge();
            See("가");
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
            See("1");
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
            See("1");
            yield return WaitForLabel("2");
        }

        [UnityTest]
        public IEnumerator ThirtyOneAcceptsOneSquareAtATime()
        {
            yield return WaitForHome();
            Tap("자유 따라쓰기");
            Tap("숫자");
            Tap("31~40");
            Tap("31");
            See("31");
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
            foreach (string card in new[] { "모리 그림", "판다 그림" })
                Assert.That(GameObject.Find(card).GetComponentInChildren<RawImage>().texture, Is.Not.Null, card);
            Tap("판다와 탐험");
            Assert.That(PlayerPrefs.GetInt(Companion), Is.EqualTo(1));
            if (GameObject.Find("Toy render stage") != null)
                Assert.That(GameObject.Find("Panda").transform.Find("Head pivot/Panda ear"), Is.Not.Null);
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
            yield return EnterChallenge();
            var answer = BubbleAnswer();
            Tap(FindTextLabels().First(t => t.text.Length == 1 && "가나다라마바사아자차카타파하".Contains(t.text)
                && t.text != answer && t.GetComponentInParent<Button>() != null).text);
            Tap(answer);
            Tap("홈");
            Tap("오늘의 학습");
            Tap("소리 방울 복습");
            yield return EnterChallenge();
            See("1번째 · 전체 5");
            Tap(BubbleAnswer());
            yield return WaitForLabel("2번째 · 전체 5");
            Tap("홈");
            Tap("오늘의 학습");
            See("복습 이어 하기");
            Tap("이어 하기");
            yield return EnterChallenge();
            See("2번째 · 추천 15분");
        }

        [UnityTest]
        public IEnumerator HangulMapPreservesLegacyUnlocksAndOpensTheNextWorld()
        {
            yield return WaitForHome();
            Tap("한글 모험");
            Tap("장난감 기차 마을");
            CheckNoBanner();
            Tap("홈");
            PlayerPrefs.SetString(Hangul, "{\"Version\":1,\"Index\":14,\"Minutes\":15}");
            Tap("한글 모험");
            Tap("장난감 기차 마을");
            yield return EnterChallenge();
            CheckNoBanner();
            var train = GameObject.Find("Wooden locomotive");
            if (train != null)
            {
                Assert.That(train.transform.Find("Blender Locomotive"), Is.Not.Null);
                Assert.That(train.transform.Find("Blender Wagon"), Is.Not.Null);
                Assert.That(train.transform.Find("Rolling wheel/Blender Wheel"), Is.Not.Null);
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
                yield return WaitForLabel($"{i + 2}번째 · 전체 30");
            }
            CheckNoBanner();
        }

        [UnityTest]
        public IEnumerator AlbumReplaysAnEarnedRocketWithoutChangingProgress()
        {
            yield return WaitForHome();
            const string equations = "Taltalk.lesson.Equations";
            const string completed = "{\"Version\":2,\"Index\":16,\"Minutes\":15}";
            PlayerPrefs.SetString(equations, completed);
            Tap("도감");
            See("스티커 1 / 16");
            Tap("다음 쪽");
            foreach (string world in new[] { "그림 방울", "그림 찾기", "첫소리 퀴즈", "낱말 조립", "큰 수 세기", "빈 숫자 찾기" })
                Assert.That(GameObject.Find(world + " 스티커").GetComponent<RawImage>().texture, Is.Not.Null, world);
            Tap("다음 쪽");
            See("3 / 3");
            foreach (string world in new[] { "알파벳 짝꿍", "알파벳 친구", "그림 영어 단어", "덧셈·뺄셈 식" })
                Assert.That(GameObject.Find(world + " 스티커").GetComponent<RawImage>().texture, Is.Not.Null, world);
            Tap("덧셈·뺄셈 식");
            CheckNoBanner();
            var launch = GameObject.Find("Block rocket");
            if (launch != null)
            {
                float initialY = launch.transform.localPosition.y;
                yield return new WaitForSecondsRealtime(1.3f);
                Assert.That(launch.transform.localPosition.y, Is.GreaterThan(initialY));
                Assert.That(launch.transform.Find("Rocket exhaust"), Is.Not.Null);
            }
            Tap("한 번 더");
            Tap("도감");
            See("3 / 3");
            Assert.That(PlayerPrefs.GetString(equations), Is.EqualTo(completed));
            Assert.That(PlayerPrefs.HasKey("Taltalk.adventure.awards"), Is.False);
        }

        [UnityTest]
        public IEnumerator ChapterStopReturnsHomeAndKeepsTheCompletedCheckpoint()
        {
            yield return WaitForHome();
            PlayerPrefs.SetString(Counting, "{\"Version\":3,\"Index\":9,\"Minutes\":15}");
            Tap("수학 탐험");
            Tap("과일 세기");
            yield return EnterChallenge();
            See("10번째 · 전체 10");
            Tap("1");
            yield return WaitForEscape();
            yield return WaitForLabel("과일 숲 완료!");
            Tap("그만");
            See("오늘의 학습");
            Assert.That(PlayerPrefs.GetString(Counting), Does.Contain("\"Index\":10"));
        }

        private static Button StarEntry() => GameObject.Find("Star emblem").GetComponentInParent<Button>();

        private static void OpenClawFromStars()
        {
            StarEntry().onClick.Invoke();
            See("인형 뽑기 하러 갈까?");
            Tap("이동하기");
        }

        [UnityTest]
        public IEnumerator StarPopupCancelsAndOpensWithoutSpending()
        {
            yield return WaitForHome();
            Assert.That(FindTextLabels().Any(t => t.text == "인형"), Is.False);
            var entry = StarEntry();
            Assert.That(entry.targetGraphic.raycastTarget, Is.True);
            entry.onClick.Invoke();
            Assert.That(FindButton("도감").IsInteractable(), Is.False);
            Assert.That(GameObject.Find("Doll preview/Plush").GetComponent<RawImage>().texture, Is.Not.Null);
            if (entry.name == "별 0") See("별이 없어도 구경할 수 있어!");
            Tap("취소");
            Assert.That(entry.IsInteractable(), Is.True);
            Assert.That(GameObject.Find("Claw confirmation"), Is.Null);
            entry.onClick.Invoke();
            GameObject.Find("Full screen pause shade").GetComponent<Button>().onClick.Invoke();
            Assert.That(GameObject.Find("Claw confirmation"), Is.Null);
            Tap("오늘의 학습");
            StarEntry().onClick.Invoke();
            Tap("취소");
            See("시작하기");
            OpenClawFromStars();
            See("인형 도감");
            Assert.That(PlayerPrefs.GetInt("Taltalk.dolls.spent"), Is.Zero);
        }

        [UnityTest]
        public IEnumerator ShelfPreviewsAnUnownedDollWithoutSpendingStars()
        {
            yield return WaitForHome();
            OpenClawFromStars();
            Tap("인형 도감");
            yield return null;
            if (GameObject.Find("Maple display") == null) Assert.Ignore("Requires a graphics device.");
            int spent = PlayerPrefs.GetInt("Taltalk.dolls.spent");
            for (int i = 0; i < 4; i++)
            {
                Tap("다음 쪽");
                yield return null;
            }
            var stage = GameObject.Find("Toy render stage").transform;
            Assert.That(stage.Cast<Transform>().Count(t => t.name.StartsWith("Doll ")), Is.EqualTo(10));
            GameObject.Find("Doll slot 41").GetComponent<Button>().onClick.Invoke();
            yield return null;
            var doll = GameObject.Find("Doll 민트꽃콩").transform;
            Assert.That(doll.GetComponentsInChildren<Renderer>().Any(r => r.name == "Daisy"), Is.True);
            Assert.That(doll.GetComponentsInChildren<Renderer>().Any(r => r.name == "Ear1"), Is.False);
            Assert.That(PlayerPrefs.GetInt("Taltalk.dolls.spent"), Is.EqualTo(spent));
            Tap("인형 도감");
            yield return null;
            Assert.That(GameObject.Find("Doll slot 41"), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator ClawAwardsOneDollAndShowsTheSameModelWhenTurning()
        {
            yield return WaitForHome();
            PlayerPrefs.SetInt("Taltalk.theater.star.Morning", 1);
            PlayerPrefs.SetInt("Taltalk.theater.star.MiniStretch", 1);
            OpenClawFromStars();
            bool live = GameObject.Find("Claw cabinet") != null;
            if (live)
            {
                Assert.That(GameObject.Find("Blender ClawCabinet"), Is.Not.Null);
                Assert.That(GameObject.Find("Blender ClawLeft"), Is.Not.Null);
                Assert.That(GameObject.Find("Blender ClawRight"), Is.Not.Null);
            }
            else
            {
                Assert.That(GameObject.Find("CabinetView").GetComponent<RawImage>().texture, Is.Not.Null);
                Assert.That(GameObject.Find("GripperView").GetComponent<RawImage>().texture, Is.Not.Null);
            }
            Assert.That(GameObject.Find("Prize window"), Is.Null);
            var pull = FindButton("뽑기 · 1");
            pull.onClick.Invoke();
            pull.onClick.Invoke();
            yield return WaitForLabel("돌려 보기");
            yield return new WaitForSecondsRealtime(1f);
            Assert.That(GameObject.Find("Prize modal"), Is.Not.Null);
            Assert.That(PlayerPrefs.GetInt("Taltalk.dolls.spent"), Is.EqualTo(1));
            if (GameObject.Find("Won doll") != null)
            {
                Assert.That(GameObject.Find("Won doll").GetComponent<RawImage>().texture, Is.Not.Null);
                Tap("닫기");
                See("뽑기 · 1");
                Assert.That(PlayerPrefs.GetInt("Taltalk.dolls.spent"), Is.EqualTo(1));
                yield break;
            }
            var prize = GameObject.Find("Toy render stage").transform.Cast<Transform>()
                .Single(child => child.name.StartsWith("Doll "));
            var body = prize.Find("Base");
            Assert.That(body, Is.Not.Null);
            var skin = body.GetComponent<SkinnedMeshRenderer>();
            if (PlayerPrefs.GetInt("Taltalk.settings.reduceMotion", 0) == 0)
            {
                Assert.That(skin, Is.Not.Null);
                Assert.That(skin.bones.Length, Is.EqualTo(11));
                Assert.That(skin.sharedMesh.vertexCount, Is.GreaterThan(1000));
                var beforePose = skin.bones[1].localRotation;
                yield return new WaitForSecondsRealtime(.24f);
                Assert.That(skin.bones[1].localRotation, Is.Not.EqualTo(beforePose));
            }
            else Assert.That(body.GetComponent<MeshFilter>().sharedMesh.vertexCount, Is.GreaterThan(1000));
            Assert.That(body.GetComponent<Renderer>().sharedMaterial.IsKeywordEnabled("PLUSH_FABRIC"), Is.True);
            var parts = prize.Cast<Transform>().Select(t => t.name).ToArray();
            string name = prize.name;
            float size = prize.localScale.y;
            Tap("돌려 보기");
            var display = GameObject.Find(name).transform;
            Assert.That(display.localScale.y, Is.GreaterThan(size));
            CollectionAssert.AreEqual(parts, display.Cast<Transform>().Select(t => t.name).ToArray());
            Assert.That(FindTextLabels().Count(t => t.text.Contains(name.Substring(5))), Is.EqualTo(1));
            Assert.That(FindTextLabels().Any(t => t.text.Contains("손가락으로 돌려")), Is.False);
            var before = display.localRotation;
            var drag = new PointerEventData(EventSystem.current) { delta = new Vector2(Screen.width / 4f, 0) };
            ExecuteEvents.Execute(GameObject.Find("Doll turn pad"), drag, ExecuteEvents.dragHandler);
            Assert.That(Quaternion.Angle(before, display.localRotation), Is.GreaterThan(90));
        }

        [UnityTest]
        public IEnumerator RewardsAndBackdropsImportFromResources()
        {
            Assert.That(Resources.Load<Texture2D>("Taltalk/LetterVarnish"), Is.Not.Null);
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
                "PraiseFound", "PraiseGreat", "PraiseRetry", "PraiseRetryAgain", "PraiseWord", "PraiseWordAgain",
                "WritingShape", "WritingFinish", "WrongLetterPicked", "WrongWordPicked",
                "ListenInstruction", "WordInstruction", "CountApple", "CountPear", "CountStrawberry", "ChapterContinue",
                "ChapterDone", "ChapterStop", "DailyDone", "ReviewDone", "WritingSecondNumber", "WritingSecondLetter", "WritingDone",
                "GuideHomePaths", "GuideDailyPlan", "GuideDailyMore", "GuideHangulNext", "GuidePictureMap", "GuideMathNext",
                "GuideWritingList", "GuideWriteRound", "WritingPraise", "PictureListen",
                "GuideDailyRepeat", "ClawGuide", "ClawEmpty", "ClawWon", "ClawAgain", "ClawBusy", "DollBookGuide" };
            foreach (string cue in sharedCues.Concat(countingCues).Concat(totalCues).Concat(writingCues).Concat(names).Concat(comparison))
            {
                var clip = Resources.Load<AudioClip>("Taltalk/Audio/" + cue);
                Assert.That(clip, Is.Not.Null, cue);
                Assert.That(clip.channels, Is.EqualTo(1), cue);
            }
            var pathShader = Resources.Load<Shader>("Taltalk/TrailGround");
            Assert.That(pathShader, Is.Not.Null);
            Assert.That(Resources.Load<Font>("Taltalk/ForestTitle"), Is.Not.Null);
            foreach (string art in new[] { "MoonHollow", "SkyTerrace", "HoneyVale", "StarWorkshop",
                "StarHarbor", "SteamHills", "WillowCreek", "VelvetStage", "OrchardBridge",
                "AdventureGrove", "SunMeadow", "AlphabetGarden" })
                Assert.That(Resources.Load<Texture2D>("Taltalk/" + art).width, Is.GreaterThanOrEqualTo(1024), art);
            foreach (string art in new[] { "Launch", "Meadow", "OrchardClean", "FruitForest", "RailwayMeadow", "TrainClean", "SpaceClean", "CreekClean",
                "Apple", "MoriPortrait", "PandaPortrait", "Rest", "StickerLantern", "StickerTrain",
                "StickerBridge", "StickerFruit", "StickerRocket", "StickerSeesaw" })
                Assert.That(Resources.Load<Texture2D>("Taltalk/" + art), Is.Not.Null, art);
            foreach (string art in new[] { "Butterfly", "Train" })
                Assert.That(Resources.Load<Texture2D>("Taltalk/Pictures/" + art), Is.Not.Null, art);
            foreach (string art in new[] { "Apple", "Train", "Butterfly", "Pear", "Strawberry", "MoriPortrait", "PandaPortrait", "StickerRocket" })
            {
                var bytes = Resources.Load<TextAsset>("Taltalk/PictureBytes/" + art);
                Assert.That(bytes, Is.Not.Null, art);
                Assert.That(bytes.bytes.Length, Is.GreaterThan(1000), art);
                var decoded = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                Assert.That(decoded.LoadImage(bytes.bytes), Is.True, art);
                Assert.That(decoded.width, Is.GreaterThan(32), art);
                Assert.That(decoded.height, Is.GreaterThan(32), art);
                UnityEngine.Object.Destroy(decoded);
            }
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

        private static IEnumerator EnterChallenge()
        {
            float deadline = Time.realtimeSinceStartup + 12;
            if (FindButton("앞으로") != null) Tap("앞으로");
            while (FindButton("앞으로") != null && Time.realtimeSinceStartup < deadline)
                yield return null;

            Assert.That(FindButton("앞으로"), Is.Null, "Moving through the trail must reach the monster.");
            if (FindButton("도전하기") != null)
            {
                CheckNoBanner();
                Tap("도전하기");
            }
        }

        private static IEnumerator WaitForLabel(string caption, float seconds = 7)
        {
            float timeout = Time.realtimeSinceStartup + seconds;
            while (!FindTextLabels().Any(label => label.text == caption) && Time.realtimeSinceStartup < timeout)
            {
                if (caption.Contains("번째 ·") && FindButton("앞으로") != null)
                    yield return EnterChallenge();
                else
                    yield return null;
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

        private static string BubbleAnswer() =>
            GameObject.Find("Listening target").GetComponentInChildren<Text>().text;

        private static void CheckCompanionGuide()
        {
            var guide = GameObject.Find("Companion speech");
            Assert.That(guide, Is.Not.Null);
            Assert.That(guide.transform.Find("Speaker"), Is.Not.Null);
            var rect = (RectTransform)guide.transform;
            Assert.That(rect.anchorMin, Is.EqualTo(new Vector2(.023f, .735f)));
            Assert.That(rect.anchorMax, Is.EqualTo(new Vector2(.276f, .835f)));
            var replay = guide.GetComponent<Button>();
            Assert.That(replay.IsInteractable(), Is.True);
            replay.onClick.Invoke();
        }

        private static void CheckNoBanner()
        {
            foreach (string name in new[] { "Hanging lesson sign", "Bottom prompt pill", "Sign rope" })
                Assert.That(GameObject.Find(name), Is.Null, name);
            var guide = GameObject.Find("Companion speech");
            Assert.That(FindTextLabels().Any(t => (guide == null || !t.transform.IsChildOf(guide.transform)) &&
                (t.text.Contains("길이 열렸어") || t.text.Contains("다섯 문제를") || t.text.Contains("찾아 봐!") ||
                 t.text.Contains("세어 봐!") || t.text.Contains("터뜨려 봐!"))), Is.False);
        }

        private static IEnumerator WaitForEscape()
        {
            float deadline = Time.realtimeSinceStartup + 7;
            while (GameObject.Find("Trail escape") == null && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(GameObject.Find("Trail escape"), Is.Not.Null);
            CheckNoBanner();
        }

        private static void TapPair(string pair) => FindTextLabels()
            .Where(t => t.text == pair[0].ToString()).Select(t => t.GetComponentInParent<Button>())
            .Single(b => b != null && b.name != "English letter card").onClick.Invoke();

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
