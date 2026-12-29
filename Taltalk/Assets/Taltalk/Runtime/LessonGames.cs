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
            new Color32(160, 215, 241, 255), new Color32(209, 174, 235, 255), new Color32(249, 205, 134, 255)
        };

        private void CreateStage(string cleanBackground)
        {
            if (Resources.Load<Texture2D>("Taltalk/" + cleanBackground) != null) SetBackdrop(cleanBackground);
            stage = ToyStage.Attach(page, sound, renderQuality);
            stage?.BuildLandscape(cleanBackground, landscapeMeshes, !ReduceMotion);
            ShowStageCompanion();
            if (checkpoint?.EncounterReached == true) stage?.ShowChallenger(ChallengerVariant);
            stage?.Decorate(cleanBackground, !ReduceMotion);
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
            bool pictures = englishPictures || lessonMode == LessonMode.HangulPictures;
            bool letters = exercise.CardText != null;
            string title = lessonMode switch
            {
                LessonMode.EnglishLowercase => "소문자 짝을 찾아 봐!",
                LessonMode.EnglishUppercase => "대문자 짝을 찾아 봐!",
                LessonMode.EnglishPictures => "그림의 영어 단어를 찾아 봐!",
                LessonMode.HangulPictures => "그림과 같은 낱말을 찾아 봐!",
                _ => "들은 글자 방울을 찾아 봐!"
            };
            string instruction = lessonMode switch
            {
                LessonMode.EnglishLowercase => "EnglishFindLower",
                LessonMode.EnglishUppercase => "EnglishFindUpper",
                LessonMode.EnglishPictures => "EnglishPictureGuide",
                LessonMode.HangulPictures => "PictureListen",
                _ => "ListenInstruction"
            };
            string repeat = english || pictures ? instruction : "GuideListenTap";
            string target = exercise.Options[exercise.Answer];
            BeginActivity("Meadow", title, instruction, exercise.Cue, woodenSign: true);
            CreateStage("Meadow");
            if (pictures)
            {
                stage?.AddLantern(.341f, .568f, 1.68f, animate: false);
                string art = exercise.Artwork ?? exercise.Cue;
                var card = englishPictures ? PictureCard(art, .286f, .452f, .425f, .690f, exercise.Meaning)
                    : PictureCard(art, .287f, .476f, .395f, .650f, target);
                if (englishPictures) EnglishReplayCard(card, "그림 단어 듣기와 뜻 보기", exercise.Cue, $"{target} · {exercise.Meaning}");
                if (!ReduceMotion && art == "Butterfly")
                    stage?.Butterfly(.423f, .657f, .42f, new Color32(219, 145, 209, 255));
            }
            else if (letters)
                EnglishLetterCard(exercise.CardText, target, exercise.Cue);
            else stage?.AddLantern(.088f, .605f, .89f, !ReduceMotion);
            Text hint = StoryPrompt(letters ? "카드와 짝이 되는 글자를 골라 봐!" : englishPictures ? "그림을 보고 단어를 골라 봐!" :
                sound.Muted || pictures ? $"‘{target}’ 방울을 찾아 봐!" : "어떤 소리가 들리니?");
            int retries = 0;
            int lit = 0, lights = 0;
            for (int i = 0; i < lesson.Items.Count; i++)
            {
                if (lesson.Items[i].Activity != Activity.Listen) continue;
                lights++;
                if (i < displayedIndex) lit++;
            }
            if (lessonMode == LessonMode.Today)
            {
                lights = 5;
                lit %= lights;
            }
            if (english)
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
                hint.text = $"‘{target}’ 방울을 찾아 봐!";
                GuideToward(answerBubble);
                ChildCueNow(english || pictures ? instruction : "GuideListenHint", exercise.Cue);
                PointChildGuide();
            }

            Vector2[] formation = pictures || letters
                ? new[] { new Vector2(.541f, .438f), new Vector2(.699f, .616f), new Vector2(.865f, .413f) }
                : new[] { new Vector2(.526f, .557f), new Vector2(.728f, .615f), new Vector2(.857f, .398f) };
            for (int i = 0; i < exercise.Options.Length; i++)
            {
                int option = i;
                var center = formation[i];
                float radius = pictures ? .144f : .126f;
                var bubble = stage?.Bubble(center.x, center.y, radius * 14.4f, BubbleColors[i]);
                var choice = Label(page, exercise.Options[i], englishPictures ? 42 : pictures ? 57 : 72,
                    center.x - .083f, center.y - radius, center.x + .083f, center.y + radius, Color.clear);
                choice.fontStyle = FontStyle.Bold;
                choice.color = i == 0 ? new Color32(255, 221, 133, 255)
                    : i == 1 ? new Color32(240, 216, 255, 255) : new Color32(207, 243, 252, 255);
                var outline = choice.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color32(95, 59, 53, 255);
                outline.effectDistance = new Vector2(2.6f, -2.8f);
                var hit = choice.transform.parent.GetComponent<Image>();
                hit.raycastTarget = true;
                hit.canvasRenderer.cullTransparentMesh = false;
                var frame = (RectTransform)hit.transform;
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
                AccessibilityName(button, exercise.Options[i]);
                if (option == exercise.Answer) answerBubble = frame;
                button.onClick.AddListener(() =>
                {
                    if (!AcceptingAnswer) return;
                    if (option != exercise.Answer)
                    {
                        motion?.Flutter();
                        CountRetry();
                        if (sound.Muted || ++retries >= 2) RevealSound();
                        else
                        {
                            hint.text = letters ? "카드와 짝이 되는 글자를 다시 찾아 봐!" :
                                pictures ? "그림을 보고 다시 들어 볼까?" : "다시 듣고 골라 봐!";
                            ChildCueNow(english ? instruction : "GuideListenRetry", exercise.Cue);
                            ChangeChildGuide(repeat, exercise.Cue);
                        }
                        return;
                    }
                    motion?.Pop();
                    stage?.LightNextLantern(lit, !ReduceMotion);
                    stage?.SparkleAt(motion == null ? center : motion.Center, !ReduceMotion);
                    string answer = englishPictures ? $"{target} · {exercise.Meaning}" :
                        letters ? $"{exercise.CardText} · {target}! 맞았어!" : $"{target}! 맞았어!";
                    CompleteQuestion(answer, hint, exercise.Cue, feedbackTime: 1.25f);
                });
            }

            WritingButton(page, pictures ? "낱말 힌트" : "글자 힌트", .058f, .064f, .234f, .177f, WritingTone.Honey,
                () => { if (AcceptingAnswer) RevealSound(); }, 23);
        }

        private void ShowWord(LessonItem exercise)
        {
            string word = exercise.Prefix + exercise.Options[exercise.Answer];
            BeginActivity("RailwayMeadow", $"{word}를 완성해 봐!", "WordInstruction", exercise.Cue, word.Length);
            CreateStage("RailwayMeadow");
            if (stage == null) SetBackdrop("TrainClean");
            var train = stage?.WordTrain(!ReduceMotion);
            stage?.LetterTray();
            Text hint = StoryPrompt("알맞은 글자 블록을 톡 눌러 봐!");
            var picture = PictureCard(exercise.Cue, .365f, .479f, .525f, .73f, word);
            var prefix = WordLetter(exercise.Prefix, new Vector2(.585f, .544f), -1, out var prefixBlock);
            var socket = Rect(page, "Word socket", .675f, .442f, .781f, .646f);
            socket.gameObject.AddComponent<WordSocket>().raycastTarget = false;
            var blank = Label(socket, "?", 43, 0, 0, 1, 1, Color.clear);
            blank.color = Cream;
            blank.fontStyle = FontStyle.Bold;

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
                    CountRetry();
                    if (!ReduceMotion) stage?.Tap(blocks[index]);
                    if (++retries >= 2)
                    {
                        UseHelp();
                        hint.text = $"‘{exercise.Options[exercise.Answer]}’ 블록을 눌러 봐!";
                        GuideToward(answerTile);
                        ChildCueNow("GuideWordHint", exercise.Cue);
                        PointChildGuide();
                    }
                    else
                    {
                        hint.text = "다른 글자도 골라 볼까?";
                        GuideToward(tilesCue);
                        ChildCueNow("GuideWordRetry", exercise.Cue);
                        ChangeChildGuide("GuideWordPick", exercise.Cue);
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
                StartCoroutine(SeatWordTile(page, moving, socket, blocks[index], () =>
                {
                    socket.gameObject.SetActive(false);
                    CompleteQuestion($"낱말 완성! {word}", hint, exercise.Cue,
                        feedbackTime: ReduceMotion ? 1.15f : 1.43f);
                    if (ReduceMotion || stage == null) return;
                    stage.SparkleAt(new Vector2(.728f, .544f), true);
                    stage.DeliverWord(train, prefixBlock, blocks[index], (RectTransform)prefix.transform.parent, picture, moving);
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

        private Text WordLetter(string glyph, Vector2 center, int palette, out ToyStage.Toy block)
        {
            block = stage?.LetterBlock(center, palette);
            var text = Label(page, glyph, 66, center.x - .053f, center.y - .091f,
                center.x + .053f, center.y + .091f, Color.clear);
            if (block == null)
                ApplyWoodSurface(text.transform.parent.GetComponent<Image>(), palette == 1 ? Green : palette == 2 ? Sky : Gold);
            else
            {
                text.rectTransform.anchorMin = new Vector2(.14f, .14f);
                text.rectTransform.anchorMax = new Vector2(.86f, .86f);
            }
            text.fontStyle = FontStyle.Bold;
            text.color = palette switch
            {
                1 => new Color32(49, 95, 50, 255),
                2 => new Color32(36, 87, 121, 255),
                _ => new Color32(125, 70, 26, 255)
            };
            var innerEdge = text.gameObject.AddComponent<Shadow>();
            innerEdge.effectColor = new Color32(255, 248, 214, 170);
            innerEdge.effectDistance = new Vector2(1.7f, -1.9f);
            return text;
        }

        private IEnumerator SeatWordTile(RectTransform board, RectTransform tile, RectTransform socket, ToyStage.Toy block,
            System.Action landed)
        {
            Vector2 start = tile.anchoredPosition;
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
                        tile.localScale = Vector3.one * (1 + .16f * arc);
                        tile.localRotation = Quaternion.Euler(0, 0, tip);
                        stage?.FollowTile(block, tile, tip, arc);
                    }
                    yield return null;
                }
            }
            if (page != board || !board.gameObject.activeInHierarchy) yield break;
            tile.anchoredPosition += (Vector2)(socket.localPosition - tile.localPosition);
            tile.localRotation = Quaternion.identity;
            tile.localScale = Vector3.one;
            stage?.FollowTile(block, tile);
            landed();
        }

        private RectTransform PictureCard(string cue, float l, float b, float r, float t, string caption)
        {
            var card = Rect(page, "Word picture", l, b, r, t);
            ApplyWritingFrame(card.gameObject.AddComponent<Image>(), WritingTone.Ivory);
            card.GetComponent<Image>().raycastTarget = false;
            var texture = Resources.Load<Texture2D>("Taltalk/Pictures/" + cue)
                ?? Resources.Load<Texture2D>("Taltalk/" + cue);
            if (texture == null && cue == "Train") texture = Resources.Load<Texture2D>("Taltalk/StickerTrain");
            if (texture == null)
                Label(card, caption, 37, .10f, .13f, .90f, .91f, Color.clear);
            else
            {
                var image = Rect(card, "Picture", .10f, .13f, .90f, .91f).gameObject.AddComponent<FittedArtwork>();
                image.texture = texture;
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
                    if (round.HasSource(i))
                    {
                        ToyStage.Toy source = null;
                        source = DrawBlock(tokens, remove ? i - UnavailableBefore(round, i) : i, remove ? .46f : .76f, !remove, () =>
                        {
                            if (!AcceptingAnswer || moving || !round.TryMove(index)) return;
                            if (source == null || ReduceMotion) FinishMove();
                            else
                            {
                                moving = true;
                                Vector2 destination = remove ? BlockPosition(round.Moved - 1, .76f) :
                                    BlockPosition(round.Remaining - 1, .46f);
                                stage.MoveBlock(source, destination, FinishMove);
                            }
                        }, area => { if (firstMovable == null) firstMovable = area; });
                    }
                }
                if (remove)
                    for (int i = 0; i < round.Moved; i++) DrawBlock(tokens, i, .76f, true);
                GuideToward(firstMovable != null ? firstMovable : choiceCue, transferGuide);
            }

            void FinishMove()
            {
                moving = false;
                hint.text = round.Ready ? (remove ? "남은 블록만 세어 봐." : "모두 몇 개일까?") : "한 개씩 더 옮겨 봐.";
                Draw();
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

        private static Vector2 BlockPosition(int i, float center) =>
            new Vector2(center + (i % 3 - 1) * .066f, .511f - i / 3 * .126f);

        private ToyStage.Toy DrawBlock(Transform panel, int i, float center, bool blue, UnityEngine.Events.UnityAction touch = null,
            System.Action<RectTransform> onCreated = null)
        {
            Vector2 position = BlockPosition(i, center);
            float x = position.x, y = position.y;
            ToyStage.Toy block = stage?.Block(x, y, .60f, blue);
            var area = Rect(panel, "Block", x - .032f, y - .052f, x + .032f, y + .052f);
            var image = area.gameObject.AddComponent<Image>();
            image.color = stage == null ? (blue ? Sky : Gold) : Color.clear;
            image.raycastTarget = touch != null;
            image.canvasRenderer.cullTransparentMesh = false;
            if (touch == null) return block;
            var button = area.gameObject.AddComponent<Button>();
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
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect box = rectTransform.rect;
            StrokePad.Box(mesh, box, box.height * .14f, new Color32(92, 61, 29, 165));
            var cream = new Color32(255, 230, 145, 255);
            for (int i = 0; i < 5; i++)
            {
                float x = Mathf.Lerp(box.xMin + box.width * .15f, box.xMax - box.width * .15f, i / 4f);
                float y = Mathf.Lerp(box.yMin + box.height * .15f, box.yMax - box.height * .15f, i / 4f);
                StrokePad.Box(mesh, new Rect(x - 5, box.yMin + 3, 10, 3), 1.5f, cream);
                StrokePad.Box(mesh, new Rect(x - 5, box.yMax - 6, 10, 3), 1.5f, cream);
                StrokePad.Box(mesh, new Rect(box.xMin + 3, y - 5, 3, 10), 1.5f, cream);
                StrokePad.Box(mesh, new Rect(box.xMax - 6, y - 5, 3, 10), 1.5f, cream);
            }
        }
    }
}
