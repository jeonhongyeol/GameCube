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
            stage = ToyStage.Attach(page);
            ShowStageCompanion();
            stage?.Decorate(cleanBackground, !ReduceMotion);
        }

        private void AnimateScenery(string theme)
        {
            if (ReduceMotion) return;
            stage = ToyStage.Attach(page, sceneryOnly: true);
            stage?.Decorate(theme, animate: true);
        }

        private void ShowListening(LessonItem exercise)
        {
            BeginActivity("Garden", "들은 글자 방울을 찾아 봐!", "ListenInstruction", exercise.Cue);
            CreateStage("Meadow");
            string target = exercise.Options[exercise.Answer];
            Text hint = Plaque(sound.Muted ? $"‘{target}’ 방울을 찾아 봐!" : "귀를 기울여 봐!",
                25, .035f, .545f, .26f, .660f);
            int retries = 0;
            int lit = 0, lights = 0;
            for (int i = 0; i < lesson.Items.Count; i++)
            {
                if (lesson.Items[i].Activity != Activity.Listen) continue;
                lights++;
                if (i < displayedIndex) lit++;
            }
            stage?.MeadowProgress(lights, lit);
            RectTransform answerBubble = null;
            GuideToward((RectTransform)activityReplay.transform);
            ChangeChildGuide("GuideListenTap", exercise.Cue);
            void RevealSound()
            {
                UseHelp();
                hint.text = $"‘{target}’ 방울을 찾아 봐!";
                GuideToward(answerBubble);
                ChildCueNow("GuideListenHint", exercise.Cue);
                PointChildGuide();
            }
            for (int i = 0; i < exercise.Options.Length; i++)
            {
                int option = i;
                float x = .37f + i * .205f;
                ToyStage.Toy bubble = stage == null ? null : stage.Bubble(x + .08f, .48f, 1.46f, BubbleColors[i]);
                stage?.AnimateBubble(bubble, !ReduceMotion);
                var choice = Label(page, exercise.Options[i], 62, x, .37f, x+.16f, .59f,
                    bubble == null ? BubbleColors[i] : Color.clear);
                var hit = choice.transform.parent.GetComponent<Image>();
                hit.raycastTarget = true;
                hit.canvasRenderer.cullTransparentMesh = false;
                var button = hit.gameObject.AddComponent<Button>();
                button.targetGraphic = hit;
                if (option == exercise.Answer) answerBubble = (RectTransform)hit.transform;
                button.onClick.AddListener(() =>
                {
                    if (!AcceptingAnswer) return;
                    if (option != exercise.Answer)
                    {
                        CountRetry();
                        if (sound.Muted || ++retries >= 2) RevealSound();
                        else
                        {
                            hint.text = "다시 듣고 골라 봐!";
                            ChildCueNow("GuideListenRetry", exercise.Cue);
                            ChangeChildGuide("GuideListenTap", exercise.Cue);
                        }
                        return;
                    }
                    if (bubble != null)
                    {
                        stage.ReleaseBubble(bubble);
                        if (!ReduceMotion) StartCoroutine(PopBubble(bubble.Root));
                        else bubble.Root.gameObject.SetActive(false);
                        stage.SparkleAt(bubble.Position, !ReduceMotion);
                    }
                    stage?.LightNextLantern(lit, !ReduceMotion);
                    CompleteQuestion($"{exercise.Options[option]}! 맞았어!", hint);
                });
            }

            WoodButton("글자 힌트", .24f, .11f, .44f, .235f, Cream,
                () => { if (AcceptingAnswer) RevealSound(); }, 24);
        }

        private static IEnumerator PopBubble(Transform bubble)
        {
            Vector3 original = bubble.localScale;
            for (float t = 0; bubble != null && bubble.gameObject.activeInHierarchy && t < .28f; t += Time.unscaledDeltaTime)
            {
                float scale = t < .105f ? 1 + 2 * t : Mathf.Lerp(1.21f, 0, (t - .105f) / .175f);
                bubble.localScale = original * scale;
                yield return null;
            }

            if (bubble != null) bubble.gameObject.SetActive(false);
        }

        private void ShowWord(LessonItem exercise)
        {
            BeginActivity("Garden", "낱말을 완성해 봐!", "WordInstruction", exercise.Cue);
            CreateStage("TrainStation");
            if (stage == null) SetBackdrop("TrainClean");
            var delivery = stage?.WordTrain();
            Text hint = Plaque("글자 블록을 빈칸에 놓아 봐!", 25, .036f, .535f, .287f, .658f);
            var picture = stage?.WordPicture(exercise.Cue, .482f, .550f, 1.06f);
            if (picture == null) ShowWordPicture(exercise.Cue);
            var prefix = Plaque(exercise.Prefix, 52, .573f, .454f, .698f, .636f);
            int selected = -1;
            RectTransform answerTile = null;
            var tilesCue = Rect(page, "Word tiles cue", .552f, .11f, .552f, .11f);
            GuideToward(tilesCue);
            ChangeChildGuide("GuideWordPick", exercise.Cue);
            Text socket = Plaque("빈칸", 35, .712f, .454f, .825f, .636f);
            var socketRect = (RectTransform)socket.transform.parent;
            var sprite = socketRect.GetComponent<Image>();
            sprite.raycastTarget = true;
            var button = sprite.gameObject.AddComponent<Button>();
            button.targetGraphic = sprite;
            int wrong = 0;
            void Place(int index)
            {
                if (!AcceptingAnswer) return;
                if (index < 0)
                {
                    hint.text = "먼저 글자 블록을 골라 봐.";
                    GuideToward(tilesCue);
                    ChildCueNow("GuideWordPick");
                    PointChildGuide();
                    return;
                }

                if (index != exercise.Answer)
                {
                    CountRetry();
                    selected = -1;
                    if (++wrong >= 2)
                    {
                        UseHelp();
                        hint.text = $"‘{exercise.Options[exercise.Answer]}’ 블록을 찾아 봐!";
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
                socket.text = exercise.Options[index];
                sprite.color = Green;
                if (!ReduceMotion)
                {
                    stage?.SparkleAt(new Vector2(.77f, .549f), animate: true);
                    stage?.DeliverWord(delivery, picture, (RectTransform)prefix.transform.parent, socketRect);
                }
                CompleteQuestion($"낱말 완성! {exercise.Prefix}{exercise.Options[index]}", hint, exercise.Cue);
            }

            button.onClick.AddListener(() => Place(selected));
            for (int i = 0; i < exercise.Options.Length; i++)
            {
                int option = i;
                float x = .411f + i * .145f;
                var tile = Label(page, exercise.Options[i], 48, x, .111f, x + .115f, .257f, Gold);
                var frame = (RectTransform)tile.transform.parent;
                if (option == exercise.Answer) answerTile = frame;
                var hit = frame.GetComponent<Image>();
                ApplyWoodSurface(hit, i == 1 ? Green : i == 2 ? Sky : Gold);
                tile.fontStyle = FontStyle.Bold;
                hit.raycastTarget = true;
                var select = hit.gameObject.AddComponent<Button>();
                select.targetGraphic = hit;
                select.onClick.AddListener(() =>
                {
                    if (!AcceptingAnswer) return;
                    selected = option;
                    hint.text = $"{exercise.Options[option]} 블록을 골랐어. 빈칸을 눌러 봐!";
                    GuideToward(socketRect);
                    ChildCueNow("GuideWordPlace");
                    PointChildGuide();
                });
                var drag = frame.gameObject.AddComponent<WordTileDrag>();
                drag.Setup(socketRect, () => Place(option), () => AcceptingAnswer);
            }
        }

        private void ShowWordPicture(string cue)
        {
            var texture = Resources.Load<Texture2D>("Taltalk/" + cue);
            if (texture == null) return;
            var card = Rect(page, "Word picture", .39f, .376f, .561f, .60f);
            card.gameObject.AddComponent<Image>().color = Cream;
            var inset = Rect(card, "Picture inset", .07f, .08f, .93f, .92f);
            var image = Rect(inset, "Picture", 0, 0, 1, 1).gameObject.AddComponent<FittedArtwork>();
            image.texture = texture;
            image.raycastTarget = false;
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
            Text hint = Plaque(initial, 24, .04f, .523f, .268f, .664f);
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
                    CompleteQuestion(remove ? $"{round.Remaining}개가 남았어!" : $"모두 {round.Remaining}개야!", hint);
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
            Text hint = Plaque(numerals ? "숫자 카드를 골라 봐!" : "블록이 있는 쪽을 눌러 봐!",
                24, .03f, .528f, .266f, .65f);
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
                CompleteQuestion($"{(side == 0 ? "왼쪽이" : "오른쪽이")} {relation}", hint);
            }
        }
    }

    internal sealed class WordTileDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private RectTransform zone, frame, board;
        private System.Action onDrop;
        private System.Func<bool> canDrag;
        private Vector2 origin, pointerOrigin;
        private int sibling;
        private int? pointer;

        public void Setup(RectTransform target, System.Action accepted, System.Func<bool> enabled)
        {
            frame = (RectTransform)transform;
            board = (RectTransform)frame.parent;
            zone = target;
            onDrop = accepted;
            canDrag = enabled;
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
                frame.anchoredPosition = origin + local - pointerOrigin;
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
        }

        private void OnDisable() => CancelDrag();

        private void OnApplicationPause(bool pause)
        {
            if (pause) CancelDrag();
        }
    }
}
