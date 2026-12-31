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
        private Text adventureHint;
        private Text adventureMoveCaption;

        private AdventureTrail currentRoute;
        private int ChallengerVariant => currentRoute.Species;
        private bool escaping;
        private float escapeTime;

        private void ShowEscape()
        {
            currentRoute.Meet();
            ShowAdventureTrail(false, true);
        }

        private void ShowAdventureTrail(bool clearedEncounter, bool escape = false)
        {
            NewPage();
            guideInLesson = false;
            escaping = escape;
            escapeTime = 0;
            adventureTrail = currentRoute;
            SetBackdrop(currentRoute.Forest == 2 ? "Meadow" : "OrchardClean");
            stage = ToyStage.Attach(page, sound, renderQuality);
            if (stage != null)
            {
                stage.SetUpAdventure(WithPanda, !ReduceMotion, currentRoute, checkpoint.DeckSeed);
                var area = Rect(page, "Forest orbit", 0, .18f, 1, .85f);
                area.gameObject.AddComponent<Image>().color = Color.clear;
                area.gameObject.AddComponent<ForestOrbit>().Stage = stage;
            }
            else ShowStoryPortrait(.08f, .14f, .31f, .57f);
            LessonNavigation();
            Plaque(lessonMode == LessonMode.Today ? "오늘의 모험" : WorldTitle(lessonMode),
                28, .32f, .865f, .69f, .975f);
            if (escape)
            {
                Plaque("몬스터가 도망갔어!", 29, .33f, .045f, .67f, .16f);
                return;
            }
            adventureHint = Plaque(clearedEncounter ? "길이 열렸어! 다음 모험을 계속하자." : "앞으로 가서 몬스터를 만나 봐!",
                25, .29f, .193f, .71f, .273f);
            adventureMove = Direction("앞으로", .5f, 90, MoveOrChallenge);
            adventureMoveCaption = adventureMove.GetComponentInChildren<Text>(true);
            adventureLeft = Direction("왼쪽", .365f, 180, () => adventureTrail?.ChangeLane(-1));
            adventureRight = Direction("오른쪽", .635f, 0, () => adventureTrail?.ChangeLane(1));
            HighlightContinue(adventureMove);
            SetActivityInstruction("GuideDailyRepeat");
            GuideToward((RectTransform)adventureMove.transform);
            ReplayButton(.82f, .875f, .975f, .977f, ReplayActivityInstruction, 23);
        }

        private Button Direction(string name, float x, int angle, UnityEngine.Events.UnityAction action)
        {
            var button = WritingButton(page, name, x-.061f, .024f, x+.061f, .173f,
                angle == 90 ? WritingTone.Leaf : WritingTone.Ivory, action, 22, WritingIcon.Kind.Next);
            button.GetComponentInChildren<Text>().enabled = false;
            var icon = button.GetComponentInChildren<WritingIcon>().rectTransform;
            icon.anchorMin = new Vector2(.08f, .09f);
            icon.anchorMax = new Vector2(.92f, .94f);
            icon.localRotation = Quaternion.Euler(0, 0, angle);
            return button;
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
            stage?.FaceTrail();
            adventureTrail.WalkForward();
        }

        private void TickAdventureTrail()
        {
            var trail = adventureTrail;
            if (trail == null || pauseOverlay != null || guideAppPaused ||
                (!Application.isBatchMode && !appHasFocus)) return;

            if (escaping)
            {
                escapeTime += Mathf.Min(.08f, Time.unscaledDeltaTime);
                float progress = Mathf.Clamp01(escapeTime / (ReduceMotion ? .55f : 1.65f));
                stage?.Flee(progress);
                if (progress >= 1)
                {
                    escaping = false;
                    adventureTrail = null;
                    NextLesson();
                }
                return;
            }
            if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) trail.WalkForward();
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) trail.ChangeLane(-1);
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) trail.ChangeLane(1);
            bool wasAtEncounter = trail.Arrived;
            trail.Advance(Time.unscaledDeltaTime);
            if (!wasAtEncounter && trail.Arrived)
            {
                adventureHint.text = "몬스터가 길을 막았어. 문제를 풀어 길을 열자!";
                adventureMoveCaption.text = "도전하기";
                adventureMoveCaption.rectTransform.anchorMin = new Vector2(.06f, .16f);
                adventureMoveCaption.enabled = true;
                adventureMove.GetComponentInChildren<WritingIcon>().gameObject.SetActive(false);
                adventureLeft.interactable = adventureRight.interactable = false;
                AccessibilityName(adventureMove, adventureMoveCaption.text);
                ChangeChildGuide("GuideDailyRepeat", speakWhenQuiet: true);
            }
        }
    }

    internal sealed class ForestOrbit : MonoBehaviour, IDragHandler
    {
        internal ToyStage Stage;
        public void OnDrag(PointerEventData data)
        {
            if (Stage != null) Stage.Orbit(data.delta.x * 360f / Mathf.Max(1, Screen.width));
        }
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

        private float orbitAngle, flee;
        private Transform walkerShadow;
        private Material trailGround;
        private bool recenter;
        internal void FaceTrail() => recenter = true;

        internal void Orbit(float degrees)
        {
            recenter = false;
            orbitAngle = Mathf.Repeat(orbitAngle + degrees, 360);
        }
        internal void Flee(float progress) => flee = progress;

        internal void SetUpAdventure(bool panda, bool animate, AdventureTrail trail, int seed)
        {
            trackedTrail = trail;
            adventureMotion = animate;
            Companion(panda, animate, size: 1.22f);
            adventureActor = companions[companions.Count - 1];
            adventureActor.Pedestal.Root.gameObject.SetActive(false);
            adventureMonster = BuildTrailMonster(.5f, .5f, 1, trail.Species);
            monsterRing = ShadowDisc("Encounter trail marker", new Color32(246, 204, 102, 255));
            walkerShadow = ShadowDisc("Walking shadow", new Color32(144, 112, 69, 255));
            stageCamera.orthographic = false;
            stageCamera.farClipPlane = 65;
            stageCamera.fieldOfView = 46;
            BuildForest(trail.Forest, seed ^ (int)(trail.MonsterZ * 100));
            FrameAdventure(0);
        }

        private Transform ShadowDisc(string title, Color color)
        {
            var disc = Root(title, .5f, .5f, 1);
            Piece(disc, PrimitiveType.Cylinder, 0, 0, 0, 1.62f, .009f, 1.25f, color);
            return disc.Root;
        }

        private void BuildForest(int season, int seed)
        {
            string[] trees = { "Grove", "Maple", "Pine", "Blossom" };
            Color32[] skies = { new Color32(140,218,253,255), new Color32(255,206,148,255),
                new Color32(85,105,169,255), new Color32(251,205,227,255) };
            Color32[] fields = { new Color32(166,203,87,255), new Color32(210,178,78,255),
                new Color32(94,155,149,255), new Color32(156,211,136,255) };
            stageCamera.backgroundColor = skies[season];
            var grove = Root("Forest clearing", .5f, .5f, 1);
            var pathShader = Resources.Load<Shader>("Taltalk/TrailGround");
            if (pathShader != null && pathShader.isSupported)
            {
                trailGround = new Material(pathShader);
                trailGround.SetColor("_Grass", fields[season]);
                trailGround.SetColor("_Dust", season == 2 ? new Color32(172, 156, 161, 255) : new Color32(245, 201, 137, 255));
                trailGround.SetColor("_Mist", skies[season]);
                var ground = Model(grove, "Sunlit footpath", ShadowQuad(), Color.white);
                ground.localPosition = Vector3.forward * 6;
                ground.localRotation = Quaternion.Euler(90, 0, 0);
                ground.localScale = new Vector3(78,78,1);
                ground.GetComponent<MeshRenderer>().sharedMaterial = trailGround;
                walkerShadow.gameObject.SetActive(false);
                monsterRing.gameObject.SetActive(false);
            }
            else
            {
                Piece(grove, PrimitiveType.Cube, 0,-.53f,6, 78,1,78,fields[season]);
                Piece(grove, PrimitiveType.Cube, 0,-.1f,6, 3.7f,.2f,66,new Color32(226,185,119,255));
            }
            var random = new System.Random(seed);
            float Range(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
            for (int i = 0; i < 64; i++)
            {
                float angle = i * 2.4f;
                float radius = Range(12, 23);
                float x = Mathf.Sin(angle)*radius;
                float z = 6 + Mathf.Cos(angle)*radius;
                if (i < 24)
                {
                    x = (i%2 == 0 ? 1 : -1)*Range(8.6f, 11);
                    z = -10 + i*1.48f;
                }
                if (Mathf.Abs(x) < 8.5f && z > -10 && z < 24) continue;
                float size = Range(.83f, 1.6f);
                AttachModel(grove, trees[i%5 == 0 ? (season+1)%4 : season],
                    new Vector3(x, -.04f, z), Vector3.one*size);
                if (i%4 == 0)
                {
                    Piece(grove, PrimitiveType.Sphere, x*1.8f,-1,6+(z-6)*1.8f, 14,Range(6,13),14,fields[season]);
                    Piece(grove, PrimitiveType.Sphere, x*1.7f,Range(6,10),6+(z-6)*1.7f, 6,1.8f,3,(Color)skies[season]*.45f+Color.white*.55f);
                }
            }
            // Keep the orbit lane clear. Each bank shares its Blender mesh across the trail.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 12; i++)
                {
                    float z = -6 + i * 2.8f + Range(-.28f, .28f);
                    AttachModel(grove, (i + season) % 3 == 0 ? "AsterBank" : "DaisyBank",
                        new Vector3(side * Range(2.42f, 2.82f), 0, z), new Vector3(side, Range(.83f, 1.2f), 1));
                    if (i % 4 != 2)
                        AttachModel(grove, "WoodlandFence", new Vector3(side * 4.6f, 0, -6 + i * 3), Vector3.one);
                    else
                        AttachModel(grove, "TrailLight", new Vector3(side * 4.6f, 0, -6 + i * 3), Vector3.one);
                }
            }
            BakeRigidPieces(grove.Root);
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
            string[] species = { "Sprout", "Bunny", "Puffin", "Toadstool", "Dragon", "Bee" };
            if (AttachModel(monster, species[variant], Vector3.zero, Vector3.one)) return monster;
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
            Vector3 foot = new Vector3(trail.LaneOffset, 0, trail.Position);
            walkerShadow.localPosition = foot + Vector3.up * .014f;
            float run = adventureMotion ? flee : (flee > .6f ? 1 : 0);
            float distance = Mathf.SmoothStep(0, 1, run);
            Vector3 marker = new Vector3(-.7f + 2.8f*distance, .018f, trail.MonsterZ+8*distance);
            monsterRing.localPosition = marker;
            float bounce = adventureMotion ? .06f*(1+Mathf.Sin(adventureAge*3.2f)) +
                .46f*Mathf.Abs(Mathf.Sin(run*5*Mathf.PI)) : 0;
            adventureMonster.Root.localPosition = marker + Vector3.up*bounce;
            adventureMonster.Root.localRotation = Quaternion.Euler(0, Mathf.SmoothStep(0, 198, run*4), 0);
            if (run >= .97f) adventureMonster.Root.gameObject.SetActive(false);
            if (trailGround != null)
            {
                trailGround.SetVector("_Walker", new Vector4(foot.x, foot.z, 0, 0));
                trailGround.SetVector("_Visitor", new Vector4(marker.x, marker.z, 1 - Mathf.SmoothStep(0, 1, run), 0));
            }
            else monsterRing.gameObject.SetActive(run < .97f);

            if (trail.IsWalking && adventureMotion) adventureStride += delta * 14;
            float stride = trail.IsWalking && adventureMotion ? Mathf.Sin(adventureStride) : 0;
            var actor = adventureActor;
            var avatar = actor.Body.Root;
            avatar.localScale = Vector3.one * actor.DesignSize;
            avatar.localPosition = foot + Vector3.up * (actor.DesignSize * .80f + .045f * Mathf.Abs(stride));
            avatar.localRotation = Quaternion.Euler(0, 180, 0);
            actor.Feet[0].localRotation = Quaternion.Euler(24 * stride, 0, 0);
            actor.Feet[1].localRotation = Quaternion.Euler(-24 * stride, 0, 0);
            actor.Arms[0].localRotation = Quaternion.Euler(-19 * stride, 0, -10);
            actor.Arms[1].localRotation = Quaternion.Euler(19 * stride, 0, 10);
            if (recenter)
                orbitAngle = Mathf.MoveTowardsAngle(orbitAngle, 0, adventureMotion ? 220 * delta : 360);
            Vector3 offset = Quaternion.Euler(0, orbitAngle, 0) * new Vector3(-3.25f, 3.65f, -4.45f);
            Vector3 target = foot + Quaternion.Euler(0, orbitAngle, 0)*new Vector3(.45f, .96f, 1.45f);
            stageCamera.transform.localPosition = foot + offset;
            stageCamera.transform.localRotation = Quaternion.LookRotation(target - stageCamera.transform.localPosition, Vector3.up);
        }
    }
}
