using System.Collections;
using Taltalk.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Taltalk
{
    public sealed partial class PracticeApp
    {
        private static readonly Color[] BubbleColors =
        {
            new Color32(255, 151, 187, 255), new Color32(255, 213, 104, 255), new Color32(105, 220, 253, 255)
        };

        private static void VibrateWrong()
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

        private void CreateStage(string cleanBackground, bool aboveHint = false, bool finale = false)
        {
            // Keep the landmark from the walk while preserving the activity's camera and props.
            bool encounter = !finale && checkpoint?.EncounterReached == true && currentRoute != null;
            string artwork = encounter ? currentRoute.Vista : cleanBackground;
            bool painted = SceneArt(artwork) != null;
            if (painted) SetBackdrop(artwork);
            stage = ToyStage.Attach(page, sound, renderQuality);
            if (stage == null)
            {
                ShowStageCompanion(aboveHint);
                return;
            }
            stage.BuildLandscape(cleanBackground, landscapeMeshes, !ReduceMotion, painted && !finale);
            stage.FramePainting(backdrop);
            stage.Companion(WithPanda, !ReduceMotion, x: .154f, y: aboveHint ? .377f : .35f,
                size: aboveHint ? 1.58f : 1.70f, cheerHeight: aboveHint ? .43f : .49f);
            if (encounter) stage.ShowChallenger(ChallengerVariant);
            stage.Decorate(cleanBackground, !ReduceMotion);
            if (!finale)
            {
                var friend = Rect(page, "Ask companion", .069f, .219f, .245f, .608f);
                var area = friend.gameObject.AddComponent<Image>();
                area.color = Color.clear;
                area.canvasRenderer.cullTransparentMesh = false;
                var ask = friend.gameObject.AddComponent<Button>();
                ask.targetGraphic = area;
                ask.transition = Selectable.Transition.None;
                AccessibilityName(ask, WithPanda ? "판다에게 다시 묻기" : "모리에게 다시 묻기");
                ask.onClick.AddListener(() =>
                {
                    if (!AcceptingAnswer) return;
                    stage?.ReactToProgress();
                    ReplayActivityInstruction();
                });
            }
        }

        private void AnimateScenery(string theme)
        {
            if (ReduceMotion) return;
            stage = ToyStage.Attach(page, sound, renderQuality, sceneryOnly: true);
            stage?.Decorate(theme, animate: true);
        }

        private void ShowListening(LessonItem exercise)
        {
            bool english = LessonPlan.IsEnglish(lessonMode);
            bool englishPictures = lessonMode == LessonMode.EnglishPictures;
            bool pictures = englishPictures || lessonMode == LessonMode.HangulPictures || exercise.Activity == Activity.PictureWord;
            bool letters = exercise.CardText != null;
            string title = lessonMode switch
            {
                LessonMode.EnglishLowercase or LessonMode.EnglishUppercase => "들은 알파벳을 찾아 봐!",
                LessonMode.EnglishPictures => "그림의 영어 단어를 찾아 봐!",
                LessonMode.HangulPictures => "그림과 같은 낱말을 찾아 봐!",
                _ => pictures ? "그림과 같은 낱말을 찾아 봐!" : "들은 글자 방울을 찾아 봐!"
            };
            string instruction = lessonMode switch
            {
                LessonMode.EnglishLowercase or LessonMode.EnglishUppercase => "EnglishPair",
                LessonMode.EnglishPictures => "EnglishPictureGuide",
                LessonMode.HangulPictures => "PictureListen",
                _ => pictures ? "PictureListen" : "ListenInstruction"
            };
            string repeat = english || pictures ? instruction : "GuideListenTap";
            string target = exercise.Options[exercise.Answer];
            // Move between sets every three cards without changing scenery on resume.
            int scene = checkpoint.DeckSeed == 0 ? 0 :
                (checkpoint.DeckSeed % 3 + displayedIndex / 3 + checkpoint.DailyRound % 3) % 3;
            string backdropKey = scene == 1 ? "Garden" : scene == 2 ? "CreekClean" : "Meadow";
            if (english)
                backdropKey = scene == 1 ? "SunMeadow" : scene == 2 ? "AdventureGrove" : "AlphabetGarden";
            bool compact = pictures || letters;
            BeginActivity(backdropKey, compact ? null : title, instruction, exercise.Cue, woodenSign: !compact);
            CreateStage(backdropKey, aboveHint: true);
            Text hint = compact ? Plaque("", 25, .286f, .056f, .794f, .159f)
                : StoryPrompt(sound.Muted ? $"‘{target}’ 방울을 찾아 봐!" : "어떤 소리가 들리니?");
            var feedbackPanel = hint.transform.parent.gameObject;
            Coroutine timeout = null;
            void ShowFeedback(string message, bool temporary)
            {
                hint.text = message;
                if (!compact) return;
                if (timeout != null) StopCoroutine(timeout);
                feedbackPanel.SetActive(true);
                timeout = temporary ? StartCoroutine(HideFeedback()) : null;
            }

            IEnumerator HideFeedback()
            {
                float elapsed = 0;
                while (feedbackPanel != null && elapsed < 3f)
                {
                    yield return null;
                    if (pauseOverlay == null && !guideAppPaused) elapsed += Time.unscaledDeltaTime;
                }
                if (feedbackPanel != null) feedbackPanel.SetActive(false);
                timeout = null;
            }

            if (compact) feedbackPanel.SetActive(false);
            if (pictures)
            {
                stage?.AddLantern(.341f, .568f, 1.68f, animate: false);
                string art = exercise.Artwork ?? exercise.Cue;
                var card = englishPictures ? PictureCard(art, .286f, .452f, .425f, .690f, exercise.Meaning)
                    : PictureCard(art, .287f, .476f, .395f, .650f, target);
                if (englishPictures) EnglishReplayCard(card, "그림 단어 듣기와 뜻 보기", exercise.Cue, () => ShowFeedback($"{target} · {exercise.Meaning}", true));
                if (!ReduceMotion && art == "Butterfly")
                    stage?.Butterfly(.423f, .657f, .42f, new Color32(219, 145, 209, 255));
            }
            else if (letters)
                EnglishLetterCard(exercise.CardText, exercise.Cue, () => ShowFeedback(PairName(exercise.CardText), true));
            else stage?.AddLantern(.088f, .605f, .89f, !ReduceMotion);
            int retries = 0;
            int lit = 0, lights = 0;
            for (int i = 0; i < lesson.Items.Count; i++)
            {
                if (lesson.Items[i].Activity != Activity.Listen && lesson.Items[i].Activity != Activity.PictureWord) continue;
                lights++;
                if (i < displayedIndex) lit++;
            }
            if (lessonMode == LessonMode.Today)
            {
                lights = 5;
                lit %= lights;
            }
            else if (english || lights > 5)
            {
                int groupStart = (lit / 5) * 5;
                lights = Mathf.Min(5, lights - groupStart);
                lit -= groupStart;
            }
            stage?.MeadowProgress(lights, lit);

            RectTransform answerBubble = null;
            GuideToward((RectTransform)activityReplay.transform);
            ChangeChildGuide(repeat, exercise.Cue);
            void RevealSound()
            {
                UseHelp();
                ShowFeedback(letters ? PairName(target) + " 방울을 찾아 봐!" : $"‘{target}’ 방울을 찾아 봐!", true);
                GuideToward(answerBubble);
                ChildCueNow(english || pictures ? instruction : "GuideListenHint", exercise.Cue);
                PointChildGuide();
            }

            Vector2[] formation = pictures || letters
                ? new[] { new Vector2(.536f, .451f), new Vector2(.699f, .588f), new Vector2(.865f, .451f) }
                : new[] { new Vector2(.448f, .555f), new Vector2(.651f, .448f), new Vector2(.854f, .555f) };
            for (int i = 0; i < exercise.Options.Length; i++)
            {
                int option = i;
                var center = formation[i];
                float radius = Mathf.Min(.14f, .086f * (float)Screen.width / Mathf.Max(1, Screen.height));
                var bubble = stage?.Bubble(center.x, center.y, radius * 14.4f, BubbleColors[i]);
                var choice = Label(page, letters ? "" : exercise.Options[i], englishPictures ? 46 : pictures ? 62 : 94,
                    center.x - .088f, center.y - radius, center.x + .088f, center.y + radius, Color.clear);
                choice.fontStyle = FontStyle.Bold;
                choice.alignByGeometry = true;
                choice.horizontalOverflow = HorizontalWrapMode.Wrap;
                if (englishPictures)
                {
                    choice.resizeTextMinSize = 10;
                    choice.rectTransform.anchorMin = new Vector2(.155f, .37f);
                    choice.rectTransform.anchorMax = new Vector2(.845f, .63f);
                }
                choice.color = Color.white;
                var glyphGrad = choice.gameObject.AddComponent<BubbleGlyphGradient>();
                if (i == 0)
                {
                    glyphGrad.TopColor = new Color32(255, 174, 194, 255);
                    glyphGrad.BottomColor = new Color32(242, 74, 114, 255);
                }
                else if (i == 1)
                {
                    glyphGrad.TopColor = new Color32(255, 224, 120, 255);
                    glyphGrad.BottomColor = new Color32(245, 134, 42, 255);
                }
                else
                {
                    glyphGrad.TopColor = new Color32(154, 232, 255, 255);
                    glyphGrad.BottomColor = new Color32(68, 152, 245, 255);
                }
                var outline = choice.gameObject.AddComponent<Outline>();
                outline.effectColor = i == 2 ? new Color32(28, 68, 109, 255) :
                    i == 1 ? new Color32(129, 62, 18, 255) : new Color32(122, 42, 69, 255);
                outline.effectDistance = new Vector2(2.3f, -2.3f);
                var drop = choice.gameObject.AddComponent<Shadow>();
                drop.effectColor = new Color32(62, 32, 24, 145);
                drop.effectDistance = new Vector2(0, -4.0f);
                var hit = choice.transform.parent.GetComponent<Image>();
                hit.raycastTarget = true;
                hit.canvasRenderer.cullTransparentMesh = false;
                var frame = (RectTransform)hit.transform;
                if (letters)
                    LetterTiles(Rect(frame, "Letter choice", .057f, .157f, .943f, .846f), exercise.Options[i]);
                if (bubble == null)
                {
                    var illustration = Rect(frame, "Glass bubble illustration", 0, 0, 1, 1).gameObject.AddComponent<BubbleIllustration>();
                    illustration.transform.SetAsFirstSibling();
                    illustration.color = Color.Lerp(BubbleColors[i], Color.white, .18f);
                    illustration.raycastTarget = false;
                }
                BubbleChoiceMotion motion = null;
                if (!ReduceMotion)
                {
                    motion = frame.gameObject.AddComponent<BubbleChoiceMotion>();
                    motion.Setup(stage, bubble, center, i, () => pauseOverlay == null && !guideAppPaused);
                }
                var button = hit.gameObject.AddComponent<Button>();
                button.targetGraphic = hit;
                button.transition = Selectable.Transition.None;
                AccessibilityName(button, letters ? PairName(exercise.Options[i]) : exercise.Options[i]);
                if (option == exercise.Answer) answerBubble = frame;
                button.onClick.AddListener(() =>
                {
                    if (!AcceptingAnswer) return;
                    if (option != exercise.Answer)
                    {
                        string tapped = exercise.Options[option];
                        string particle = LessonSound.HasKoreanBatchim(target) ? "을" : "를";
                        motion?.Flutter();
                        VibrateWrong();
                        CountRetry();
                        ShowFeedback(letters ? PairName(target) + " 짝을 찾아 봐!" :
                            $"방금 누른 건 ‘{tapped}’! ‘{target}’{particle} 다시 찾아 봐!", true);
                        sound.SpeakWrong(tapped, target, exercise.Cue, isWord: pictures, englishPictures: englishPictures);
                        ChangeChildGuide(repeat, exercise.Cue);
                        if (sound.Muted || ++retries >= 2)
                        {
                            UseHelp(false);
                            GuideToward(answerBubble);
                            PointChildGuide();
                        }
                        return;
                    }
                    motion?.Pop();
                    stage?.LightNextLantern(lit, !ReduceMotion);
                    stage?.SparkleAt(motion == null ? center : motion.Center, !ReduceMotion);
                    string answer = letters ? $"{PairName(target)}! 맞았어!" : englishPictures ? $"{target} · {exercise.Meaning}" :
                        $"{target}! 맞았어!";
                    ShowFeedback(answer, false);
                    CompleteQuestion(answer, hint, exercise.Cue, feedbackTime: 1.25f);
                    storyEffects?.Burst(motion == null ? center : motion.Center);
                });
            }

            WritingButton(page, pictures ? "낱말 힌트" : "글자 힌트", .058f, .064f, .234f, .177f, WritingTone.Honey,
                () => { if (AcceptingAnswer) RevealSound(); }, 23);
            if (compact)
            {
                var help = WritingButton(page, "?", .875f, .055f, .964f, .18f, WritingTone.Aqua, () =>
                {
                    if (!AcceptingAnswer) return;
                    ShowFeedback(title, true);
                    ReplayActivityInstruction();
                }, 38);
                AccessibilityName(help, "놀이 방법 보기와 다시 듣기");
                return;
            }
            var bottomPill = Rect(page, "Bottom prompt pill", .315f, .054f, .765f, .154f);
            ApplyWritingFrame(bottomPill.gameObject.AddComponent<Image>(), WritingTone.Ivory);
            bottomPill.GetComponent<Image>().raycastTarget = false;
            string promptLine = sound.Muted ? $"‘{target}’ 소리가 나는 방울을 터뜨려 봐!"
                : "소리를 잘 듣고 알맞은 방울을 터뜨려 봐!";
            var bottomText = Label(bottomPill, promptLine, 26, .04f, .12f, .96f, .92f, Color.clear);
            bottomText.fontStyle = FontStyle.Bold;
            bottomText.color = new Color32(115, 62, 26, 255);
        }

        private void ShowWord(LessonItem exercise)
        {
            string word = !string.IsNullOrEmpty(exercise.WordText)
                ? exercise.WordText
                : exercise.Prefix + exercise.Options[exercise.Answer];
            int blankIndex = Mathf.Clamp(exercise.BlankIndex, 0, word.Length - 1);
            bool three = word.Length >= 3;
            string suffix = LessonSound.HasKoreanBatchim(word) ? "을" : "를";
            BeginActivity("RailwayMeadow", $"{word}{suffix} 완성해 봐!", "WordInstruction", exercise.Cue, word.Length);
            CreateStage("RailwayMeadow");
            if (stage == null) SetBackdrop("TrainClean");
            var train = stage?.WordTrain(!ReduceMotion, word.Length);
            stage?.LetterTray();
            Text hint = StoryPrompt("알맞은 글자 블록을 톡 눌러 봐!");
            string art = exercise.Artwork ?? exercise.Cue;
            var picture = three
                ? PictureCard(art, .330f, .492f, .446f, .716f, word)
                : PictureCard(art, .372f, .484f, .512f, .732f, word);

            float[] slotX = three ? new[] { .502f, .598f, .694f } : new[] { .576f, .694f };
            float halfW = three ? .044f : .053f;
            float halfH = three ? .084f : .092f;
            var fixedBlocks = new System.Collections.Generic.List<ToyStage.Toy>();
            var cargoFrames = new System.Collections.Generic.List<RectTransform> { picture };
            RectTransform socket = null;

            for (int s = 0; s < word.Length; s++)
            {
                float cx = slotX[s];
                if (s == blankIndex)
                {
                    socket = Rect(page, "Word socket", cx - halfW, .550f - halfH, cx + halfW, .550f + halfH);
                    var socketGraphic = socket.gameObject.AddComponent<WordSocket>();
                    socketGraphic.raycastTarget = false;
                    socketGraphic.Motion = !ReduceMotion;
                    var blank = Label(socket, "?", three ? 42 : 48, 0, 0, 1, 1, Color.clear);
                    blank.color = new Color32(255, 248, 218, 255);
                    blank.fontStyle = FontStyle.Bold;
                    var blankOutline = blank.gameObject.AddComponent<Outline>();
                    blankOutline.effectColor = new Color32(115, 67, 30, 220);
                    blankOutline.effectDistance = new Vector2(2f, -2f);
                }
                else
                {
                    var fixedLetter = WordLetter(word[s].ToString(), new Vector2(cx, .550f), -1, out var fixedBlock,
                        halfWidth: halfW, halfHeight: halfH, fontSize: three ? 54 : 66);
                    if (fixedBlock != null) fixedBlocks.Add(fixedBlock);
                    cargoFrames.Add((RectTransform)fixedLetter.transform.parent);
                }
            }
            if (!three)
            {
                var plus = Label(page, "+", 40, .618f, .498f, .654f, .602f, Color.clear);
                plus.fontStyle = FontStyle.Bold;
                plus.color = new Color32(255, 250, 224, 255);
                var plusOutline = plus.gameObject.AddComponent<Outline>();
                plusOutline.effectColor = new Color32(115, 62, 26, 235);
                plusOutline.effectDistance = new Vector2(2.2f, -2.2f);
                cargoFrames.Add((RectTransform)plus.transform.parent);
            }

            RectTransform answerTile = null;
            var tilesCue = Rect(page, "Word tiles cue", .568f, .238f, .568f, .238f);
            GuideToward(tilesCue);
            ChangeChildGuide("GuideWordPick", exercise.Cue);
            int retries = 0;
            bool placing = false;
            var tiles = new RectTransform[exercise.Options.Length];
            var blocks = new ToyStage.Toy[tiles.Length];
            bool Ready() => AcceptingAnswer && !placing;

            void Pick(int index)
            {
                if (!Ready()) return;
                if (index != exercise.Answer)
                {
                    string tapped = exercise.Options[index];
                    string expectedChar = exercise.Options[exercise.Answer];
                    string particle = LessonSound.HasKoreanBatchim(expectedChar) ? "을" : "를";
                    CountRetry();
                    VibrateWrong();
                    if (!ReduceMotion)
                    {
                        stage?.Tap(blocks[index]);
                        WrongShakeEffect.Trigger(tiles[index], () => stage?.FollowTile(blocks[index], tiles[index]));
                    }
                    hint.text = $"방금 누른 건 ‘{tapped}’! ‘{expectedChar}’{particle} 다시 찾아 봐!";
                    sound.SpeakWrong(tapped, expectedChar, LessonSound.OptionSpeechCue(expectedChar), isWord: false);
                    ChangeChildGuide("GuideWordPick", exercise.Cue);
                    if (++retries >= 2)
                    {
                        UseHelp(false);
                        GuideToward(answerTile);
                        PointChildGuide();
                    }
                    else
                    {
                        GuideToward(tilesCue);
                    }
                    return;
                }

                placing = true;
                RemoveGuidePointer();
                var moving = tiles[index];
                foreach (var tile in tiles)
                {
                    tile.GetComponent<WordTileDrag>().CancelDrag();
                    tile.GetComponent<Button>().interactable = false;
                }
                moving.SetAsLastSibling();
                StartCoroutine(SeatWordTile(page, moving, socket, blocks[index], three, () =>
                {
                    socket.gameObject.SetActive(false);
                    stage?.SparkleAt(new Vector2(slotX[blankIndex], .550f), !ReduceMotion);
                    CompleteQuestion($"낱말 완성! {word}", hint, exercise.Cue,
                        feedbackTime: ReduceMotion ? 1.15f : 1.43f);
                    if (ReduceMotion || stage == null) return;
                    fixedBlocks.Add(blocks[index]);
                    cargoFrames.Add(moving);
                    stage.DeliverWord(train, fixedBlocks.ToArray(), cargoFrames.ToArray());
                }));
            }

            for (int i = 0; i < tiles.Length; i++)
            {
                int option = i;
                var letter = WordLetter(exercise.Options[i], new Vector2(.420f + i * .148f, .134f), i, out blocks[i]);
                var frame = tiles[i] = (RectTransform)letter.transform.parent;
                if (option == exercise.Answer) answerTile = frame;
                var hit = frame.GetComponent<Image>();
                hit.raycastTarget = true;
                hit.canvasRenderer.cullTransparentMesh = false;
                var button = frame.gameObject.AddComponent<Button>();
                button.targetGraphic = hit;
                if (blocks[i] != null) button.transition = Selectable.Transition.None;
                AccessibilityName(button, exercise.Options[i] + " 글자 블록");
                button.onClick.AddListener(() => Pick(option));
                frame.gameObject.AddComponent<WordTileDrag>().Setup(socket, () => Pick(option), Ready,
                    () => stage?.FollowTile(blocks[option], frame));
            }
        }

        private Text WordLetter(string glyph, Vector2 center, int palette, out ToyStage.Toy block,
            float halfWidth = .053f, float halfHeight = .091f, int fontSize = 66)
        {
            block = stage?.LetterBlock(center, palette, halfWidth < .050f);
            var text = Label(page, glyph, fontSize, center.x - halfWidth, center.y - halfHeight,
                center.x + halfWidth, center.y + halfHeight, Color.clear);
            if (block == null)
                ApplyWoodSurface(text.transform.parent.GetComponent<Image>(), palette == 1 ? Green : palette == 2 ? Sky : Gold);
            var varnish = Rect(text.transform.parent, "Polished grain", .045f, .045f, .955f, .955f)
                .gameObject.AddComponent<RawImage>();
            varnish.texture = Resources.Load<Texture2D>("Taltalk/LetterVarnish");
            varnish.raycastTarget = false;
            varnish.transform.SetAsFirstSibling();
            text.rectTransform.anchorMin = new Vector2(.12f, .065f);
            text.rectTransform.anchorMax = new Vector2(.88f, .935f);
            text.resizeTextMaxSize = text.fontSize = fontSize + 14;
            text.alignByGeometry = true;
            text.fontStyle = FontStyle.Bold;
            text.color = Color.white;
            var cut = text.gameObject.AddComponent<BubbleGlyphGradient>();
            cut.TopColor = palette switch
            {
                1 => new Color32(23, 65, 35, 255),
                2 => new Color32(17, 50, 97, 255),
                _ => new Color32(86, 37, 15, 255)
            };
            cut.BottomColor = Color.Lerp(cut.TopColor, Color.white, .19f);
            var innerEdge = text.gameObject.AddComponent<Shadow>();
            innerEdge.effectColor = new Color32(255, 252, 223, 225);
            innerEdge.effectDistance = new Vector2(0, -2.4f);
            return text;
        }

        private IEnumerator SeatWordTile(RectTransform board, RectTransform tile, RectTransform socket, ToyStage.Toy block,
            bool compact, System.Action landed)
        {
            Vector2 start = tile.anchoredPosition;
            float seatedScale = compact ? ToyStage.CompactLetterSize / ToyStage.LetterSize : 1;
            if (!ReduceMotion)
            {
                const float duration = .45f;
                for (float elapsed = 0; elapsed < duration;)
                {
                    if (page != board || !board.gameObject.activeInHierarchy) yield break;
                    if (pauseOverlay == null && !guideAppPaused && (!Application.isMobilePlatform || Application.isFocused))
                    {
                        elapsed += Mathf.Min(.10f, Time.unscaledDeltaTime);
                        float t = Mathf.Clamp01(elapsed / duration);
                        Vector2 offset = (Vector2)(socket.localPosition - tile.localPosition) + tile.anchoredPosition;
                        float arc = Mathf.Sin(t * Mathf.PI);
                        tile.anchoredPosition = Vector2.LerpUnclamped(start, offset, Mathf.SmoothStep(0, 1, t))
                            + Vector2.up * (board.rect.height * .105f * arc);
                        float tip = -19f * arc;
                        float size = Mathf.SmoothStep(1, seatedScale, t);
                        tile.localScale = Vector3.one * (size * (1 + .16f * arc));
                        if (block != null) block.FitWidth = ToyStage.LetterSize * size;
                        tile.localRotation = Quaternion.Euler(0, 0, tip);
                        stage?.FollowTile(block, tile, tip, arc);
                    }
                    yield return null;
                }
            }
            if (page != board || !board.gameObject.activeInHierarchy) yield break;
            tile.anchoredPosition += (Vector2)(socket.localPosition - tile.localPosition);
            tile.localRotation = Quaternion.identity;
            tile.localScale = Vector3.one * seatedScale;
            if (block != null) block.FitWidth = ToyStage.LetterSize * seatedScale;
            stage?.FollowTile(block, tile);
            landed();
        }

        private RectTransform PictureCard(string cue, float l, float b, float r, float t, string caption)
        {
            var card = Rect(page, "Word picture", l, b, r, t);
            ApplyWritingFrame(card.gameObject.AddComponent<Image>(), WritingTone.Ivory);
            card.GetComponent<Image>().raycastTarget = false;
            var slot = Rect(card, "Picture", .10f, .13f, .90f, .91f);
            var texture = PictureArt.Load(cue);
            if (texture == null)
            {
                var drawn = slot.gameObject.AddComponent<DrawnWord>();
                drawn.Word = string.IsNullOrEmpty(cue) ? caption : cue;
                drawn.raycastTarget = false;
            }
            else
            {
                var image = slot.gameObject.AddComponent<FittedArtwork>();
                image.texture = texture;
                image.color = Color.white;
                image.raycastTarget = false;
            }
            return card;
        }

        private void ShowTransfer(LessonItem exercise)
        {
            bool remove = exercise.Activity == Activity.Remove;
            string goalCue = (remove ? "GuideRemove" : "GuideAdd") + exercise.Right;
            string answerCue = remove ? "GuideRemoved" : "GuideAdded";
            BeginActivity("Orchard", remove ? "몇 개가 남을까?" : "모두 몇 개가 될까?", goalCue);
            CreateStage("SpaceClean");
            stage?.SetOutBlockTrays();
            if (stage == null)
                foreach (float x in new[] { .46f, .76f })
                {
                    var tray = Rect(page, "Block sorting tray", x - .11f, .33f, x + .11f, .37f);
                    ApplyWoodSurface(tray.gameObject.AddComponent<Image>(), Cream);
                }
            var round = new TransferRound(exercise);
            string initial = remove ? $"블록 {exercise.Right}개를 덜어 봐!" : $"블록 {exercise.Right}개를 더 담아 봐!";
            Text hint = StoryPrompt(initial);
            Plaque(remove ? "남은 자리" : "모으는 자리", 25, .367f, .592f, .563f, .674f);
            Plaque(remove ? "덜어 낸 자리" : "옮길 블록", 25, .660f, .592f, .859f, .674f);
            RectTransform tokens = null;
            bool moving = false;
            var choiceCue = Rect(page, "Block answer cue", .594f, .275f, .594f, .275f);
            var transferGuide = childGuide;
            transferGuide.Busy = () => moving;

            void Draw()
            {
                if (tokens != null)
                {
                    tokens.gameObject.SetActive(false);
                    Destroy(tokens.gameObject);
                }
                tokens = Rect(page, "Blocks", 0, 0, 1, 1);
                RectTransform firstMovable = null;
                stage?.ClearPieces();
                if (!remove)
                {
                    for (int i = 0; i < round.Remaining; i++) DrawBlock(tokens, i, .46f, false);
                }
                for (int i = 0; i < round.Sources; i++)
                {
                    int index = i;
                    if (!round.Ready && round.HasSource(i))
                    {
                        ToyStage.Toy source = null;
                        source = DrawBlock(tokens, i - UnavailableBefore(round, i), remove ? .46f : .76f, !remove, () =>
                        {
                            if (!AcceptingAnswer || moving || !round.TryMove(index)) return;
                            if (source == null || ReduceMotion) FinishMove();
                            else
                            {
                                moving = true;
                                RemoveGuidePointer(transferGuide);
                                // The hit areas stay at the source until the flight finishes.
                                foreach (var glow in tokens.GetComponentsInChildren<GuideButtonGlow>())
                                    glow.gameObject.SetActive(false);
                                Vector2 destination = remove ? BlockPosition(round.Moved - 1, .76f) :
                                    BlockPosition(round.Remaining - 1, .46f);
                                stage.MoveBlock(source, destination, FinishMove);
                            }
                        }, area => { if (firstMovable == null) firstMovable = area; });
                    }
                }
                if (remove)
                {
                    if (round.Ready)
                        for (int i = 0; i < round.Remaining; i++) DrawBlock(tokens, i, .46f, false);
                    for (int i = 0; i < round.Moved; i++) DrawBlock(tokens, i, .76f, true);
                }
                GuideToward(firstMovable != null ? firstMovable : choiceCue, transferGuide);
            }

            void FinishMove()
            {
                moving = false;
                hint.text = round.Ready ? (remove ? "남은 블록만 세어 봐." : "모두 몇 개일까?") : "한 개씩 더 옮겨 봐.";
                Draw();
                if (!ReduceMotion)
                {
                    stage?.ReactToProgress();
                    stage?.SparkleAt(remove ? BlockPosition(round.Moved - 1, .76f) :
                        BlockPosition(round.Remaining - 1, .46f), true);
                }
                ChangeChildGuide(round.Ready ? answerCue : "GuideMoveOne", speakWhenQuiet: round.Ready, plan: transferGuide);
            }

            Draw();
            PointChildGuide();
            for (int i = 0; i < exercise.Options.Length; i++)
            {
                int answer = i;
                NumberBlock(int.Parse(exercise.Options[i]), .428f + i * .14f, () =>
                {
                    if (!AcceptingAnswer || moving) return;
                    if (!round.Ready)
                    {
                        hint.text = initial;
                        ChildCueNow(round.Moved > 0 ? "GuideMoveOne" : goalCue);
                        PointChildGuide();
                        return;
                    }
                    if (answer != exercise.Answer)
                    {
                        CountRetry();
                        hint.text = remove ? "남은 블록만 다시 세어 봐." : "블록을 하나씩 다시 세어 봐.";
                        ChildCueNow("GuideBlocksRetry");
                        ChangeChildGuide(answerCue);
                        return;
                    }
                    stage?.SparkleAt(new Vector2(.4865f + answer * .14f, .181f), !ReduceMotion);
                    CompleteQuestion(remove ? $"{round.Remaining}개가 남았어!" : $"모두 {round.Remaining}개야!",
                        hint, LessonSound.TotalCue(round.Remaining));
                });
            }
        }

        private static int UnavailableBefore(TransferRound round, int index)
        {
            int count = 0;
            for (int i = 0; i < index; i++)
                if (!round.HasSource(i)) count++;
            return count;
        }

        // Seat the first three blocks on the tray; stack the next two above them.
        private static Vector2 BlockPosition(int i, float center) =>
            new Vector2(center + (i % 3 - 1) * .066f, .409f + i / 3 * .099f);

        private ToyStage.Toy DrawBlock(Transform panel, int i, float center, bool blue, UnityEngine.Events.UnityAction touch = null,
            System.Action<RectTransform> onCreated = null)
        {
            Vector2 position = BlockPosition(i, center);
            float x = position.x, y = position.y;
            ToyStage.Toy block = stage?.Block(x, y, .60f, blue);
            var area = Rect(panel, "Block", x - .031f, y - .046f, x + .031f, y + .046f);
            var image = area.gameObject.AddComponent<Image>();
            image.color = stage == null ? (blue ? Sky : Gold) : Color.clear;
            image.raycastTarget = touch != null;
            image.canvasRenderer.cullTransparentMesh = false;
            if (touch == null) return block;
            var button = area.gameObject.AddComponent<Button>();
            HighlightContinue(button);
            button.transition = Selectable.Transition.None;
            button.targetGraphic = image;
            button.onClick.AddListener(touch);
            AccessibilityName(button, $"옮길 블록 {i + 1}");
            onCreated?.Invoke(area);
            return block;
        }

        private void ShowCompare(LessonItem exercise)
        {
            string title = exercise.Activity == Activity.More ? "어느 쪽에 더 많을까?" :
                exercise.Activity == Activity.Fewer ? "어느 쪽에 더 적을까?" :
                exercise.Activity == Activity.Larger ? "어느 숫자가 더 클까?" : "어느 숫자가 더 작을까?";
            bool numerals = exercise.Activity == Activity.Larger || exercise.Activity == Activity.Smaller;
            string compareCue = numerals ? exercise.Activity.ToString() :
                exercise.Activity == Activity.More ? "GuideCompareMore" : "GuideCompareFewer";
            BeginActivity("Orchard", title, compareCue);
            CreateStage("CreekClean");
            GuideToward(Rect(page, "Compare choices cue", .609f, .265f, .609f, .265f));
            Text hint = StoryPrompt(numerals ? "숫자 카드를 골라 봐!" : "블록이 있는 쪽을 눌러 봐!");
            if (numerals)
            {
                WoodButton(exercise.Left.ToString(), .382f, .385f, .555f, .60f, Gold, () => Choose(0), 67);
                WoodButton(exercise.Right.ToString(), .677f, .385f, .850f, .60f, Sky, () => Choose(1), 67);
                return;
            }
            stage?.Seesaw(.62f, .303f, 1.8f);
            for (int i = 0; i < exercise.Left; i++)
            {
                var block = DrawBlock(page, i, .465f, false);
                stage?.PutOnSeesaw(block);
            }
            for (int i = 0; i < exercise.Right; i++)
            {
                var block = DrawBlock(page, i, .761f, true);
                stage?.PutOnSeesaw(block);
            }
            var left = WoodButton("왼쪽", .368f, .105f, .555f, .246f, Gold, () => Choose(0));
            var right = WoodButton("오른쪽", .626f, .105f, .813f, .246f, Sky, () => Choose(1));
            var leftBlocks = Rect(left.transform, "Tap left pile", -.10f, 1.08f, 1.13f, 3.78f).gameObject.AddComponent<Image>();
            leftBlocks.color = Color.clear;
            leftBlocks.canvasRenderer.cullTransparentMesh = false;
            var rightBlocks = Rect(right.transform, "Tap right pile", -.04f, 1.08f, 1.23f, 3.78f).gameObject.AddComponent<Image>();
            rightBlocks.color = Color.clear;
            rightBlocks.canvasRenderer.cullTransparentMesh = false;
            AccessibilityName(left, $"왼쪽, 블록 {exercise.Left}개");
            AccessibilityName(right, $"오른쪽, 블록 {exercise.Right}개");

            void Choose(int side)
            {
                if (!AcceptingAnswer) return;
                if (side != exercise.Answer)
                {
                    CountRetry();
                    hint.text = numerals ? "두 숫자를 다시 살펴봐." : "양쪽을 하나씩 다시 세어 봐.";
                    ChildCueNow(numerals ? "GuideCompareDigitsRetry" : "GuideCompareRetry");
                    ChangeChildGuide(compareCue);
                    return;
                }

                if (!numerals && stage != null)
                {
                    bool leftHasMore = exercise.Left > exercise.Right;
                    stage.TipSeesaw(leftHasMore, !ReduceMotion);
                    int paired = Mathf.Min(exercise.Left, exercise.Right);
                    int maximum = Mathf.Max(exercise.Left, exercise.Right);
                    for (int index = paired; index < maximum; index++)
                        stage.SparkleAt(BlockPosition(index, leftHasMore ? .465f : .761f), !ReduceMotion);
                }
                stage?.SparkleAt(new Vector2(side == 0 ? .465f : .761f, numerals ? .492f : .36f), !ReduceMotion);
                bool greater = exercise.Activity == Activity.More || exercise.Activity == Activity.Larger;
                string relation = numerals ? (greater ? "더 커!" : "더 작아!") : (greater ? "더 많아!" : "더 적어!");
                string solvedCue = (side == 0 ? "CompareLeft" : "CompareRight") + exercise.Activity;
                CompleteQuestion($"{(side == 0 ? "왼쪽이" : "오른쪽이")} {relation}", hint, solvedCue);
            }
        }
    }

    internal sealed class WordTileDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private RectTransform zone, frame, board;
        private System.Action onDrop, onMoved;
        private System.Func<bool> canDrag;
        private Vector2 origin, pointerOrigin;
        private int sibling;
        private int? pointer;

        public void Setup(RectTransform target, System.Action accepted, System.Func<bool> enabled, System.Action moved)
        {
            frame = (RectTransform)transform;
            board = (RectTransform)frame.parent;
            zone = target;
            onDrop = accepted;
            canDrag = enabled;
            onMoved = moved;
        }

        public void OnBeginDrag(PointerEventData data)
        {
            if (pointer.HasValue || !canDrag()) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(board, data.position, data.pressEventCamera, out pointerOrigin))
                return;
            pointer = data.pointerId;
            origin = frame.anchoredPosition;
            sibling = frame.GetSiblingIndex();
            frame.SetAsLastSibling();
        }

        public void OnDrag(PointerEventData data)
        {
            if (pointer != data.pointerId) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(board, data.position, data.pressEventCamera, out Vector2 local))
            {
                frame.anchoredPosition = origin + local - pointerOrigin;
                onMoved();
            }
        }

        public void OnEndDrag(PointerEventData data)
        {
            if (pointer != data.pointerId) return;
            CancelDrag();
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.fingerId == data.pointerId && touch.phase == TouchPhase.Canceled) return;
            }
            if (canDrag() && RectTransformUtility.RectangleContainsScreenPoint(zone, data.position, data.pressEventCamera))
                onDrop();
        }

        internal void CancelDrag()
        {
            if (!pointer.HasValue) return;
            frame.anchoredPosition = origin;
            frame.SetSiblingIndex(sibling);
            pointer = null;
            onMoved();
        }

        private void OnDisable() => CancelDrag();

        private void OnApplicationPause(bool pause)
        {
            if (pause) CancelDrag();
        }
    }

    internal sealed class WordSocket : MaskableGraphic
    {
        internal bool Motion;
        private float pulse;

        private void LateUpdate()
        {
            if (!Motion) return;
            pulse += Time.unscaledDeltaTime;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect box = rectTransform.rect;
            float radius = box.height * .16f;
            float glow = Motion ? .5f + .5f * Mathf.Sin(pulse * 3.4f) : .6f;
            // Warm recessed wooden glow slot that clearly invites the letter block without looking muddy.
            StrokePad.Box(mesh, new Rect(box.x - 4, box.y - 6, box.width + 8, box.height + 10),
                radius + 4, new Color32(255, 224, 125, (byte)(52 + 44 * glow)));
            StrokePad.Box(mesh, new Rect(box.x, box.y - 3, box.width, box.height + 2),
                radius, new Color32(72, 42, 20, 145));
            StrokePad.Box(mesh, box, radius, new Color32(138, 86, 40, 210), new Color32(114, 67, 29, 215));
            var inset = new Rect(box.x + 5, box.y + 5, box.width - 10, box.height - 10);
            StrokePad.Box(mesh, inset, Mathf.Max(6, radius - 4),
                new Color32(189, 134, 67, (byte)(108 + 26 * glow)), new Color32(142, 90, 42, 165));
            var cream = new Color32(255, 245, 190, (byte)(220 + 35 * glow));
            for (int i = 0; i < 4; i++)
            {
                float x = Mathf.Lerp(box.xMin + box.width * .20f, box.xMax - box.width * .20f, i / 3f);
                float y = Mathf.Lerp(box.yMin + box.height * .20f, box.yMax - box.height * .20f, i / 3f);
                StrokePad.Box(mesh, new Rect(x - 7, box.yMin + 4, 14, 4.5f), 2.2f, cream);
                StrokePad.Box(mesh, new Rect(x - 7, box.yMax - 8.5f, 14, 4.5f), 2.2f, cream);
                StrokePad.Box(mesh, new Rect(box.xMin + 4, y - 7, 4.5f, 14), 2.2f, cream);
                StrokePad.Box(mesh, new Rect(box.xMax - 8.5f, y - 7, 4.5f, 14), 2.2f, cream);
            }
            // Subtle golden sparkle dots at top-right & bottom-left corners
            var starGold = new Color32(255, 242, 165, (byte)(185 + 70 * glow));
            StrokePad.Box(mesh, new Rect(box.xMax - 5, box.yMax - 5, 9, 9), 4.5f, starGold);
            StrokePad.Box(mesh, new Rect(box.xMin - 4, box.yMin - 4, 7, 7), 3.5f, starGold);
        }
    }
}
