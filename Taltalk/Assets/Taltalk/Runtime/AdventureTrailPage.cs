using Taltalk.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Taltalk
{
    public sealed partial class PracticeApp
    {
        private AdventureTrail adventureTrail;
        private Button adventureMove, adventureLeft, adventureRight;
        private TrailWalkButton adventureWalkInput;
        private Text adventureHint;
        private Text adventureMoveCaption;

        private int ChallengerVariant => (lesson.Index % 3 + checkpoint.DailyRound % 3) % 3;

        private void ShowAdventureTrail(bool clearedEncounter)
        {
            NewPage();
            guideInLesson = false;
            bool meadow = lesson.Current.Activity is Activity.Listen or Activity.Trace;
            string theme = meadow ? "Meadow" : "OrchardClean";
            SetBackdrop(theme);
            stage = ToyStage.Attach(page, sound, renderQuality);
            if (stage != null)
            {
                stage.BuildLandscape(theme, landscapeMeshes, animate: false, illustrated: false);
                if (!stage.SetUpAdventure(WithPanda, !ReduceMotion, ChallengerVariant))
                    ShowStoryPortrait(.08f, .14f, .31f, .57f);
            }
            else
                ShowStoryPortrait(.08f, .14f, .31f, .57f);

            adventureTrail = new AdventureTrail(lesson.Index, checkpoint.DailyRound);
            stage?.TrackAdventure(adventureTrail);
            LessonNavigation();
            Plaque(lessonMode == LessonMode.Today ? "오늘의 모험" : WorldTitle(lessonMode),
                28, .32f, .865f, .69f, .975f);
            adventureHint = Plaque(clearedEncounter ? "길이 열렸어! 다음 모험을 계속하자." : "앞으로 가서 몬스터를 만나 봐!",
                27, .29f, .191f, .71f, .277f);
            adventureMove = WritingButton(page, "앞으로", .385f, .039f, .615f, .168f,
                WritingTone.Leaf, MoveOrChallenge, 32, WritingIcon.Kind.Next, true);
            adventureMoveCaption = adventureMove.GetComponentInChildren<Text>();
            adventureLeft = WritingButton(page, "왼쪽", .246f, .039f, .375f, .168f,
                WritingTone.Ivory, () => adventureTrail?.ChangeLane(-1), 25, WritingIcon.Kind.Back);
            adventureRight = WritingButton(page, "오른쪽", .625f, .039f, .754f, .168f,
                WritingTone.Ivory, () => adventureTrail?.ChangeLane(1), 25, WritingIcon.Kind.Next, true);
            adventureWalkInput = adventureMove.gameObject.AddComponent<TrailWalkButton>();
            HighlightContinue(adventureMove);
            SetActivityInstruction("GuideDailyRepeat");
            GuideToward((RectTransform)adventureMove.transform);
            ReplayButton(.82f, .875f, .975f, .977f, ReplayActivityInstruction, 23);
        }

        private void MoveOrChallenge()
        {
            if (adventureTrail == null || pauseOverlay != null) return;
            if (adventureTrail.Arrived)
            {
                checkpoint.EncounterReached = true;
                PersistLesson();
                ShowCurrentLesson();
                return;
            }
            childGuide?.Clock.ObserveInput();
            adventureTrail.WalkForward();
        }

        private void TickAdventureTrail()
        {
            var trail = adventureTrail;
            if (trail == null || pauseOverlay != null || guideAppPaused ||
                (!Application.isBatchMode && !appHasFocus)) return;

            if (adventureWalkInput.Held || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) trail.WalkForward();
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) trail.ChangeLane(-1);
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) trail.ChangeLane(1);
            bool wasAtEncounter = trail.Arrived;
            trail.Advance(Time.unscaledDeltaTime);
            if (!wasAtEncounter && trail.Arrived)
            {
                adventureHint.text = "몬스터가 길을 막았어. 문제를 풀어 길을 열자!";
                adventureMoveCaption.text = "도전하기";
                adventureLeft.interactable = adventureRight.interactable = false;
                AccessibilityName(adventureMove, adventureMoveCaption.text);
                ChangeChildGuide("GuideDailyRepeat", speakWhenQuiet: true);
            }
        }
    }

    internal sealed class TrailWalkButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        internal bool Held { get; private set; }
        internal void Release() => Held = false;
        public void OnPointerDown(PointerEventData data) => Held = data.button == PointerEventData.InputButton.Left;
        public void OnPointerUp(PointerEventData data) => Release();
        public void OnPointerExit(PointerEventData data) => Release();
        private void OnDisable() => Release();
    }

    internal sealed partial class ToyStage
    {
        private AdventureTrail trackedTrail;
        private CompanionActor adventureActor;
        private Toy adventureMonster;
        private Transform monsterRing;
        private float adventureAge, adventureStride;
        private bool adventureMotion;
        private float monsterClearElapsed = -1;

        internal bool SetUpAdventure(bool panda, bool animate, int variant)
        {
            if (skyShape == null) return false;
            adventureMotion = animate;
            Companion(panda, animate, size: 1.48f);
            adventureActor = companions[companions.Count - 1];
            adventureActor.Pedestal.Root.gameObject.SetActive(false);
            adventureMonster = BuildTrailMonster(.5f, .5f, 1, variant);
            var ring = Root("Encounter trail marker", .5f, .5f, 1);
            monsterRing = ring.Root;
            Piece(ring, PrimitiveType.Cylinder, 0, 0, 0, 1.87f, .028f, 1.50f, new Color32(234, 202, 105, 255));
            stageCamera.ResetProjectionMatrix();
            stageCamera.fieldOfView = 43;
            return true;
        }

        internal void TrackAdventure(AdventureTrail trail)
        {
            trackedTrail = trail;
            FrameAdventure(0);
        }

        internal void ShowChallenger(int variant) => adventureMonster = BuildTrailMonster(.28f, .25f, .66f, variant);

        internal void ClearChallenger(bool animate)
        {
            if (adventureMonster == null) return;
            if (animate) monsterClearElapsed = 0;
            else adventureMonster.Root.gameObject.SetActive(false);
        }

        private Toy BuildTrailMonster(float x, float y, float size, int variant)
        {
            var monster = Root("Trail monster", x, y, size);
            var fur = variant switch
            {
                0 => new Color32(110, 160, 125, 255),
                1 => new Color32(165, 126, 209, 255),
                _ => new Color32(213, 140, 68, 255)
            };
            var belly = new Color32(255, 231, 173, 255);
            var dark = new Color32(63, 36, 51, 255);
            Piece(monster, PrimitiveType.Sphere, 0, .68f, 0, 1.49f, 1.31f, 1.13f, fur);
            Piece(monster, PrimitiveType.Sphere, 0, .48f, -.39f, .98f, .65f, .34f, belly);
            for (int side = -1; side <= 1; side += 2)
            {
                Piece(monster, PrimitiveType.Sphere, side * .42f, .15f, -.13f, .49f, .29f, .64f, fur);
                Piece(monster, PrimitiveType.Sphere, side * .70f, .51f, .02f, .35f, .48f, .33f, fur, side * 24);
                Piece(monster, PrimitiveType.Sphere, side * .39f, 1.24f, .015f, .25f, .52f, .30f, belly, -side * 22);
                Piece(monster, PrimitiveType.Sphere, side * .26f, .87f, -.46f, .34f, .35f, .20f, Color.white);
                Piece(monster, PrimitiveType.Sphere, side * .25f, .85f, -.553f, .145f, .19f, .063f, dark);
                Piece(monster, PrimitiveType.Sphere, side * .44f, .65f, -.48f, .18f, .082f, .056f,
                    new Color32(247, 159, 142, 255));
            }
            Piece(monster, PrimitiveType.Sphere, 0, .66f, -.563f, .21f, .09f, .061f, dark);
            BakeRigidPieces(monster.Root);
            return monster;
        }

        private void TickAdventureModels(float delta)
        {
            if (adventureActor != null && trackedTrail != null)
                FrameAdventure(delta);
            if (monsterClearElapsed < 0 || adventureMonster == null) return;
            monsterClearElapsed += Mathf.Min(delta, .05f);
            float progress = Mathf.Clamp01(monsterClearElapsed / .42f);
            adventureMonster.Root.localScale = Vector3.one * (.66f * (1 - Mathf.SmoothStep(0, 1, progress)));
            if (progress >= 1)
            {
                adventureMonster.Root.gameObject.SetActive(false);
                monsterClearElapsed = -1;
            }
        }

        private void FrameAdventure(float delta)
        {
            if (adventureActor == null) return;
            var trail = trackedTrail;

            adventureAge += Mathf.Min(delta, .05f);
            float x = StageLandscape.TrailCenter(trail.Position) + trail.LaneOffset;
            float floor = StageLandscape.Ground(x, trail.Position);
            float monsterX = StageLandscape.TrailCenter(trail.MonsterZ);
            Vector3 foot = new Vector3(x, floor, trail.Position);
            Vector3 marker = new Vector3(monsterX, StageLandscape.Ground(monsterX, trail.MonsterZ) + .045f, trail.MonsterZ);
            monsterRing.localPosition = marker;
            float bounce = adventureMotion ? .07f * (1 + Mathf.Sin(adventureAge * 3.2f)) : 0;
            adventureMonster.Root.localPosition = marker + Vector3.up * bounce;
            adventureMonster.Root.localRotation = Quaternion.Euler(0, (x - monsterX) * -10, 0);

            if (trail.IsWalking && adventureMotion) adventureStride += delta * 14;
            float stride = trail.IsWalking && adventureMotion ? Mathf.Sin(adventureStride) : 0;
            var actor = adventureActor;
            Vector3 forward = new Vector3(StageLandscape.TrailCenter(trail.Position + .8f) + trail.LaneOffset - x, 0, .8f);
            var avatar = actor.Body.Root;
            avatar.localScale = Vector3.one * actor.DesignSize;
            avatar.localPosition = foot + Vector3.up * (actor.DesignSize * .80f + .045f * Mathf.Abs(stride));
            avatar.localRotation = Quaternion.LookRotation(-forward, Vector3.up);
            actor.Feet[0].localRotation = Quaternion.Euler(24 * stride, 0, 0);
            actor.Feet[1].localRotation = Quaternion.Euler(-24 * stride, 0, 0);
            actor.Arms[0].localRotation = Quaternion.Euler(-19 * stride, 0, -10);
            actor.Arms[1].localRotation = Quaternion.Euler(19 * stride, 0, 10);
            stageCamera.transform.localPosition = foot + new Vector3(-1.75f, 3.6f, -6.2f);
            stageCamera.transform.localRotation = Quaternion.LookRotation(foot + new Vector3(.16f, .86f, 2.9f) -
                stageCamera.transform.localPosition, Vector3.up);
        }
    }
}
