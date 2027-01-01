using Taltalk.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    public sealed partial class PracticeApp
    {
        private AdventureTrail adventureTrail;
        private Button adventureMove;
        private Text adventureMoveCaption;

        private AdventureTrail currentRoute;
        private bool escaping;
        private float escapeTime;

        private void ShowEscape()
        {
            currentRoute.Meet();
            ShowAdventureTrail(escape: true);
        }

        private void ShowAdventureTrail(bool escape = false)
        {
            NewPage();
            guideInLesson = false;
            escaping = escape;
            escapeTime = 0;
            adventureTrail = currentRoute;
            SetBackdrop(currentRoute.Vista);
            stage = ToyStage.Attach(page, sound, renderQuality);
            if (stage != null)
            {
                stage.SetUpAdventure(WithPanda, !ReduceMotion, currentRoute);
            }
            else ShowStoryPortrait(.08f, .14f, .31f, .57f);
            LessonNavigation();
            Plaque(lessonMode == LessonMode.Today ? "오늘의 모험" : WorldTitle(lessonMode),
                28, .32f, .865f, .69f, .975f);
            if (escape)
            {
                page.name = "Trail escape";
                return;
            }
            adventureMove = WritingButton(page, "앞으로", .39f, .024f, .61f, .173f,
                WritingTone.Leaf, MoveOrChallenge, 26);
            adventureMoveCaption = adventureMove.GetComponentInChildren<Text>(true);
            var go = Resources.Load<Sprite>("Taltalk/TrailGo");
            if (go != null)
            {
                var face = adventureMove.image;
                face.type = Image.Type.Simple;
                face.sprite = go;
                face.preserveAspect = true;
                face.color = Color.white;
                adventureMoveCaption.enabled = false;
            }
            else adventureMoveCaption.text = "GO!";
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
            bool wasAtEncounter = trail.Arrived;
            trail.Advance(Time.unscaledDeltaTime);
            if (!wasAtEncounter && trail.Arrived)
            {
                stage?.ShowVisitorPortrait();
                adventureMoveCaption.text = "도전하기";
                adventureMove.image.preserveAspect = false;
                ApplyWritingFrame(adventureMove.image, WritingTone.Leaf);
                adventureMoveCaption.enabled = true;
                AccessibilityName(adventureMove, adventureMoveCaption.text);
                ChangeChildGuide("GuideDailyRepeat", speakWhenQuiet: true);
            }
        }
    }

    internal sealed partial class ToyStage
    {
        private AdventureTrail trackedTrail;
        private CompanionActor adventureActor;
        private Toy adventureMonster;
        private Transform monsterRing;
        private float friendScale, ringScale;
        private float adventureAge, strideWeight;
        private bool adventureMotion;
        private float monsterClearElapsed = -1;

        private float flee;
        private Transform walkerShadow;
        private Material trailGround;
        internal void Flee(float progress)
        {
            if (flee == 0 && progress > 0 && adventureMotion) adventureActor.Cheer = 0;
            flee = progress;
        }

        internal void SetUpAdventure(bool panda, bool animate, AdventureTrail trail)
        {
            trackedTrail = trail;
            UseProbe(trail.Forest);
            adventureMotion = animate;
            Companion(panda, animate, size: 1.14f);
            adventureActor = companions[companions.Count - 1];
            adventureActor.Pedestal.Root.gameObject.SetActive(false);
            walkClip ??= CastPose.Load("GuideWalk", 10, 12);
            var guide = adventureActor;
            walkingJoints = new[] { guide.Body.Root, guide.Head, guide.Arms[0], guide.Arms[1],
                guide.Feet[0], guide.Feet[1], guide.Tail, guide.Pouch, guide.Ears[0], guide.Ears[1] };
            adventureMonster = BuildTrailMonster(trail, false);
            monsterRing = ShadowDisc("Encounter trail marker", new Color32(246, 204, 102, 255));
            monsterRing.localScale = Vector3.one * ringScale;
            walkerShadow = ShadowDisc("Walking shadow", new Color32(144, 112, 69, 255));
            stageCamera.orthographic = false;
            stageCamera.farClipPlane = 65;
            stageCamera.fieldOfView = AdventureTrail.FieldOfView;
            BuildRegion(trail.Forest, trail.LayoutSeed);
            // Use the same tripod for the walk and the gate cutaway, even on resume.
            var seat = trail.CameraSeat;
            var aim = AdventureTrail.ViewDirection;
            var tripod = new Vector3(seat.X, seat.Y, seat.Z);
            stageCamera.transform.localPosition = tripod;
            stageCamera.transform.localRotation = Quaternion.LookRotation(new Vector3(aim.X, aim.Y, aim.Z));
            if (skyDome != null) skyDome.localPosition = tripod;
            FrameAdventure(0);
        }

        private Transform ShadowDisc(string title, Color color)
        {
            var disc = Root(title, .5f, .5f, 1);
            Piece(disc, PrimitiveType.Cylinder, 0, 0, 0, 1.62f, .009f, 1.25f, color);
            return disc.Root;
        }

        private readonly System.Collections.Generic.List<Transform> sails = new();
        private float windStrength;
        private Material trailSky;
        private Transform skyDome;
        private Color horizon, zenith;

        private void BuildRegion(int region, int seed)
        {
            Color32[] skies = { new(117,202,250,255), new(89,197,237,255), new(121,159,240,255), new(85,186,187,255) };
            Color32[] haze = { new(255,245,200,255), new(255,240,182,255), new(255,234,204,255), new(199,245,217,255) };
            Color32[] fields = { new(132,189,81,255), new(230,160,83,255), new(167,206,96,255), new(59,148,103,255) };
            Color32[] paths = { new(239,198,135,255), new(255,220,147,255), new(239,209,150,255), new(206,151,91,255) };
            int next = trackedTrail.NextRegion;
            float border = trackedTrail.GateZ + 1.4f;
            var random = new System.Random(seed);
            float Range(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
            zenith = skies[region];
            horizon = Color.Lerp(haze[region], zenith, Range(.08f,.36f));
            stageCamera.backgroundColor = horizon;
            var grove = Root("Trail • " + trackedTrail.Vista, .5f, .5f, 1);
            windClip ??= CastPose.Load("GroveWind", 3, 120);
            plantPaint = new Material(VertexPaint);
            plantPaint.EnableKeyword("CANOPY");
            windStrength = region == 2 ? 1.35f : region == 1 ? .52f : 1;
            var plantInfo = new MaterialPropertyBlock();
            void Plant(string model, Vector3 position, float scale)
            {
                if (position.z < trackedTrail.StartZ - 4 || position.z > trackedTrail.GateZ + 9) return;
                var plant = AttachRegionModel(grove, model, position, scale);
                if (!plant) return;
                var surface = plant.GetComponent<MeshRenderer>();
                surface.sharedMaterial = plantPaint;
                float height = Mathf.Max(.05f, importedModels[model].bounds.max.y);
                float stiffness = model == "BloomCactus" ? .22f : height > 2 ? .75f : 1.75f;
                plantInfo.SetVector("_Plant", new Vector4(height, stiffness, position.z*.43f+position.x*.24f, model == "Toadstools" ? 1 : 0));
                surface.SetPropertyBlock(plantInfo);
            }
            BuildPassage(grove, trackedTrail);
            var pathShader = Resources.Load<Shader>("Taltalk/TrailGround");
            if (pathShader != null && pathShader.isSupported)
            {
                trailGround = new Material(pathShader);
                trailGround.SetTexture("_Environment", Resources.Load<Texture2D>("Taltalk/NatureSky" + region));
                trailGround.SetTexture("_Vista", Resources.Load<Texture2D>("Taltalk/" + trackedTrail.Vista));
                trailGround.SetFloat("_High", highDetail ? 1 : 0);
                trailGround.SetFloat("_NextRegion", next);
                foreach (string map in new[] { "Soil", "SoilDetail", "Moss", "MossDetail", "Variation", "Sand", "SandDetail" })
                {
                    if (region != 1 && next != 1 && map.StartsWith("Sand")) continue;
                    trailGround.SetTexture("_" + map, Resources.Load<Texture2D>("Taltalk/Trail" + map));
                }
                trailGround.SetColor("_Grass", fields[region]);
                trailGround.SetColor("_Dust", paths[region]);
                trailGround.SetColor("_Mist", horizon);
                trailGround.SetFloat("_Region", region);
                trailGround.SetFloat("_Border", border);
                trailGround.SetColor("_Beyond", fields[next]);
                trailGround.SetColor("_NextPath", paths[next]);
                trailSky = new Material(trailGround);
                trailSky.SetFloat("_Dome", 1);
                trailSky.SetColor("_Zenith", zenith);
                skyDome = Model(grove, "Regional skyline", ToySphere(), Color.white);
                skyDome.localScale = Vector3.one * 112;
                skyDome.GetComponent<MeshRenderer>().sharedMaterial = trailSky;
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
                Piece(grove, PrimitiveType.Cube, 0,-.53f,6, 78,1,78,fields[region]);
                Piece(grove, PrimitiveType.Cube, 0,-.1f,6, 3.7f,.2f,66,paths[region]);
            }
            BuildBotany(region, seed, highDetail);

            for (int side = -1; side <= 1; side += 2)
            {
                // The region ahead comes into view beyond the monster before the next walk.
                for (int j = 0; j < 4; j++)
                {
                    string plant = next switch
                    {
                        1 => "BloomCactus", 2 => "AsterBank", 3 => "Heliconia", _ => "DaisyBank"
                    };
                    float verge = Range(3.6f,5.1f);
                    if (j == 1 || j == 2) verge += .85f;
                    bool cartoonFront = plant is "BloomCactus" or "DaisyBank" or "Agave" or "Toadstools"
                        or "AsterBank" or "Heliconia";
                    if (botanyPaint == null || !cartoonFront)
                        Plant(plant,new Vector3(side*verge,0,border+j*2.4f),Range(.68f,1.04f));
                }
                for (int i = 0; i < 13; i++)
                {
                    float z = -10 + i * 3 + Range(-.6f,.6f);
                    float x = side * Range(9,12);
                    if (z < trackedTrail.StartZ - 4 || z > trackedTrail.GateZ + 9) continue;
                    if (z > border + 1) continue;
                    if (region == 2)
                    {
                        if (i%4 == 1)
                        {
                            float scale = Range(.95f,1.5f);
                            var tower = new Vector3(x,0,z);
                            AttachModel(grove,"WindTower",tower,Vector3.one*scale);
                            var rotor = AttachRegionModel(grove, "WindSails", tower + new Vector3(0,3.15f,-1.16f)*scale, scale);
                            if (rotor != null) sails.Add(rotor);
                        }
                        else if (!botanyPaint) Plant("Pine",new Vector3(x,0,z),Range(.55f,1.04f));
                    }
                    else if (region == 1)
                    {
                        if (botanyPaint == null && i%3 == 1)
                            AttachModel(grove,"RedMesa",new Vector3(x*1.52f,0,z),Vector3.one*Range(1.1f,2));
                    }
                    else if (botanyPaint == null)
                    {
                        Plant(region == 3 ? "RainCanopy" : "Grove",new Vector3(x,0,z),Range(.88f,1.36f));
                        Plant(region == 3 ? "FanPalm" : "Pine",new Vector3(x*1.57f,0,z+1),Range(1.25f,2));
                    }
                    // Low foreground silhouettes frame the path without covering the player.
                    float nearZ = -7 + i*2.58f + Range(-.38f,.38f);
                    string bank = region switch
                    {
                        1 => "Agave", 2 => i%3 == 0 ? "DaisyBank" : "AsterBank",
                        3 => "Heliconia", _ => i%3 == 1 ? "Toadstools" : "DaisyBank"
                    };
                    bool skipBank = botanyPaint != null && (bank is "Agave" or "DaisyBank" or "Toadstools"
                        or "BloomCactus" or "AsterBank" or "Heliconia");
                    if (!skipBank)
                        Plant(bank, new Vector3(side*Range(2.4f,3.15f),0,nearZ), Range(.68f,1.09f));
                    if (botanyPaint == null && region == 1 && i%2 == 0)
                        Plant("BloomCactus",new Vector3(side*Range(4.5f,6.3f),0,z),Range(.48f,.87f));
                    if (region == 2 || region == 0 && i%4 == 1)
                        AttachModel(grove,region == 2 ? "WoodlandFence" : "TrailLight",new Vector3(side*4.7f,0,-10+i*3),Vector3.one);
                    if (botanyPaint == null && region == 3)
                        Plant("Heliconia", new Vector3(side*Range(4.4f,6.9f),0,z), Range(1,1.55f));
                }
            }
            if (lantern != null)
            {
                NatureLight(lantern);
                lantern.EnableKeyword("OUTDOOR");
                lantern.SetFloat("_Lamp", 1);
                lantern.SetFloat("_High", highDetail ? 1 : 0);
            }
            BakeTrailShade(grove);
            BakeRigidPieces(grove.Root);
        }

        internal void ShowChallenger(AdventureTrail route)
        {
            UseProbe(route.Forest);
            adventureMonster = BuildTrailMonster(route, true);
            if (!landscapeMotion || skyShape != null) return;
            // Two small silhouettes in front of the painted vista, outside the play area.
            string model = route.Forest switch
            {
                1 => "Agave", 2 => "AsterBank", 3 => "Heliconia", _ => "DaisyBank"
            };
            if (botanyPaint != null && (model is "Agave" or "DaisyBank" or "Toadstools" or "BloomCactus"
                or "AsterBank" or "Heliconia"))
                return;
            windClip ??= CastPose.Load("GroveWind", 3, 120);
            plantPaint = new Material(VertexPaint);
            plantPaint.EnableKeyword("CANOPY");
            var info = new MaterialPropertyBlock();
            for (int i = 0; i < 2; i++)
            {
                var bank = Root("Foreground leaves", i == 0 ? .012f : .986f, .01f, 1);
                bank.KeepOnRefresh = true;
                bank.StageDepth = -1.8f;
                Position(bank);
                var plant = AttachRegionModel(bank, model, Vector3.zero, 1);
                if (!plant) continue;
                var bounds = importedModels[model].bounds;
                float h = Mathf.Max(.05f, bounds.max.y);
                float size = Mathf.Min(.72f / h, .88f / bounds.size.x);
                plant.localScale = Vector3.one * (i == 0 ? size * .78f : size);
                plant.localRotation = Quaternion.Euler(0, i == 0 ? 18 : 163, 0);
                var renderer = plant.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = plantPaint;
                info.SetVector("_Plant", new Vector4(h, 2.1f, i == 0 ? -1.42f : 1.45f, 0));
                renderer.SetPropertyBlock(info);
            }
        }

        internal void ClearChallenger(bool animate)
        {
            if (adventureMonster == null) return;
            if (animate) monsterClearElapsed = 0;
            else adventureMonster.Root.gameObject.SetActive(false);
        }

        private Toy BuildTrailMonster(AdventureTrail route, bool quiz)
        {
            var monster = Root("Trail monster", quiz ? .278f : .5f, quiz ? .224f : .5f, 1);
            monster.KeepOnRefresh = true;
            bool loaded = TryAttachRig(monster, route.FriendModel, quiz) ||
                          AttachGroomedFriend(monster, route.FriendModel);
            Vector3 extent = loaded ? importedModels[route.FriendModel].bounds.size : new Vector3(1.8f, 1.6f, 1);
            friendScale = quiz ? route.QuizScale(extent.x, extent.y) : route.FriendScale;
            monster.Root.localScale = Vector3.one * friendScale;
            ringScale = Mathf.Clamp(extent.x * friendScale / 1.62f, .72f, 1.29f);
            if (!route.Hovers) GroundCharacterShadow(monster, 0, false);
            else GroundCharacterShadow(monster, 0, true);
            if (loaded)
            {
                foreach (var surface in monster.Root.GetComponentsInChildren<Renderer>())
                    if (surface.sharedMaterial == VertexPaint) surface.sharedMaterial = CoatPaint;
                return monster;
            }

            var fur = new Color32(213, 140, 68, 255);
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
            foreach (var surface in monster.Root.GetComponentsInChildren<MeshRenderer>())
                if (surface.enabled && surface.sharedMaterial == VertexPaint)
                    surface.sharedMaterial = CoatPaint;
            return monster;
        }

        // Rig loading can fail on a model that still has to appear. Groom that fallback
        // so the quiz silhouette is not the raw smooth mesh.
        private bool AttachGroomedFriend(Toy toy, string model)
        {
            if (!importedModels.TryGetValue(model, out Mesh mesh) || mesh == null || !mesh.isReadable)
            {
                mesh = ReadModel(model, keepReadable: true);
                if (mesh == null) return false;
                GroomRigid(mesh, face: false);
                mesh.UploadMeshData(false);
                importedModels[model] = mesh;
                rigidMeshes.Add(mesh);
            }
            var piece = Model(toy, "Blender " + model, mesh, Color.white);
            piece.GetComponent<MeshRenderer>().sharedMaterial = CoatPaint;
            return true;
        }

        private void TickAdventureModels(float delta)
        {
            if (adventureActor != null && trackedTrail != null)
                FrameAdventure(delta);
            if (friendRig != null && (trackedTrail != null ? adventureMotion : landscapeMotion))
                friendRig.Tick(Mathf.Min(delta, .05f), flee > 0);
            if (plantPaint != null && windClip != null && (adventureMotion || landscapeMotion))
            {
                float cycleTime = (trackedTrail != null ? adventureAge : landscapeTime) / 5;
                float strength = trackedTrail != null ? windStrength : 1.12f;
                plantPaint.SetVector("_Wind", windClip.Wind(cycleTime, strength));
                plantPaint.SetVector("_Gust", windClip.Wind(cycleTime + .31f, strength));
            }
            if (monsterClearElapsed < 0 || adventureMonster == null) return;
            monsterClearElapsed += Mathf.Min(delta, .05f);
            float progress = Mathf.Clamp01((monsterClearElapsed - (friendRig == null ? 0 : .55f)) / .42f);
            adventureMonster.Root.localScale = Vector3.one * (friendScale * (1 - Mathf.SmoothStep(0, 1, progress)));
            if (progress >= 1)
            {
                adventureMonster.Root.gameObject.SetActive(false);
                monsterClearElapsed = -1;
            }
        }

        private bool visitorPortrait;

        // The escape sequence builds a fresh trail. Only the challenge prompt uses this cut.
        internal void ShowVisitorPortrait()
        {
            if (visitorPortrait || adventureMonster == null || trackedTrail == null) return;
            visitorPortrait = true;
            foreach (Transform child in world.transform)
                if (child != stageCamera.transform && child != adventureMonster.Root)
                    child.gameObject.SetActive(false);

            // Reveal the route vista behind the animated rig. Reserve the bottom for the button.
            float height = importedModels.TryGetValue(trackedTrail.FriendModel, out var mesh)
                ? mesh.bounds.max.y : 1.8f;
            float span = Mathf.Max(1f, height * friendScale + (trackedTrail.Hovers ? .28f : 0));
            stageCamera.backgroundColor = Color.clear;
            stageCamera.orthographic = true;
            stageCamera.orthographicSize = span * .94f;
            stageCamera.transform.localPosition = new Vector3(0, span * .53f, -12);
            stageCamera.transform.localRotation = Quaternion.identity;
            var shade = Root("Visitor portrait shadow", .5f, .5f, friendScale);
            GroundShadow(shade, 0);
            FrameAdventure(0);
        }

        private void FrameAdventure(float delta)
        {
            if (visitorPortrait)
            {
                adventureAge += Mathf.Min(delta, .05f);
                float bob = adventureMotion ? .055f * Mathf.Sin(adventureAge * 3) : 0;
                adventureMonster.Root.localPosition = Vector3.up * (trackedTrail.Hovers ? .19f + bob : 0);
                adventureMonster.Root.localRotation = Quaternion.identity;
                return;
            }
            if (adventureActor == null) return;
            var trail = trackedTrail;

            adventureAge += Mathf.Min(delta, .05f);
            if (botanyPaint != null) botanyPaint.SetFloat("_Seconds", adventureMotion ? adventureAge : 0);
            if (cactusPaint != null) cactusPaint.SetFloat("_Seconds", adventureMotion ? adventureAge : 0);
            if (canopyShade != null) canopyShade.SetFloat("_Seconds", adventureMotion ? adventureAge : 0);
            if (lantern != null) lantern.SetFloat("_Seconds", adventureMotion ? adventureAge : 0);
            Vector3 foot = new Vector3(trail.GuideX, 0, trail.Position);
            walkerShadow.localPosition = foot + Vector3.up * .014f;
            float run = adventureMotion ? flee : (flee > .6f ? 1 : 0);
            TurnLatches(run);
            var path = AdventureTrail.EscapePose(run);
            Vector3 marker = new Vector3(path.X, .018f, trail.MonsterZ + path.Z);
            monsterRing.localPosition = marker;
            float beat = adventureAge * 3.2f / friendScale;
            float tilt = 0;
            float lift = trail.Hovers ? .19f : 0;
            if (adventureMotion)
            {
                if (friendRig == null) tilt = 3.2f * Mathf.Sin(beat) * (1 - run);
                if (trail.Hovers) lift += .085f * Mathf.Sin(beat);
                else lift += path.Hop;
            }
            adventureMonster.Root.localPosition = marker + Vector3.up * lift;
            adventureMonster.Root.localRotation = Quaternion.Euler(0, Mathf.SmoothStep(0, path.Heading, run*5), tilt);
            float victory = adventureMotion ? Gesture(adventureActor.Cheer - .17f, .65f) : 0;
            float jump = .39f * victory;
            if (trailGround != null)
            {
                trailGround.SetVector("_Walker", new Vector4(foot.x, foot.z, lift, jump));
                trailGround.SetVector("_Visitor", new Vector4(marker.x, marker.z, 1 - Mathf.SmoothStep(0, 1, run*4), ringScale));
            }
            else monsterRing.gameObject.SetActive(run < .97f);

            // Distance drives the feet, so dropped frames do not change the length of a step.
            float cycle = trail.DistanceWalked / 2.25f;
            strideWeight = Mathf.MoveTowards(strideWeight, trail.IsWalking && adventureMotion ? 1 : 0, delta * 7);
            float stride = Mathf.Sin(cycle * Mathf.PI * 2) * strideWeight;
            var actor = adventureActor;
            var avatar = actor.Body.Root;
            float rest = adventureMotion ? (1 - strideWeight) * Mathf.Sin(adventureAge * 1.87f) : 0;
            avatar.localScale = new Vector3(1, 1 + .017f * rest, 1) * actor.DesignSize;
            avatar.localPosition = foot + Vector3.up * (avatar.localScale.y * .80f + .084f * stride * stride + jump);
            avatar.localRotation = Quaternion.Euler(0, 180, 2 * rest - 6 * victory);
            // AnimateCompanion supplies facial expressions and the resting ear angles.
            actor.Arms[0].localRotation = Quaternion.Euler(0, 0, -10 - 63 * victory);
            actor.Arms[1].localRotation = Quaternion.Euler(0, 0, 10 + 68 * victory);
            actor.Feet[0].localRotation = actor.Feet[1].localRotation = Quaternion.identity;
            if (actor.Tail == null) actor.Ears[0].localRotation = actor.Ears[1].localRotation = Quaternion.identity;
            if (walkClip != null && strideWeight > 0)
                walkClip.Apply(walkingJoints, cycle, strideWeight, additive: true);
            else if (walkClip == null)
            {
                actor.Feet[0].localRotation = Quaternion.Euler(24 * stride, 0, 0);
                actor.Feet[1].localRotation = Quaternion.Euler(-24 * stride, 0, 0);
            }
            if (skyDome != null)
            {
                float time = adventureMotion ? adventureAge : 0;
                trailSky.SetFloat("_Breeze", time);
                trailGround.SetFloat("_Breeze", time);
            }
            if (adventureMotion)
            {
                foreach (var rotor in sails) rotor.localRotation = Quaternion.Euler(0,0,-adventureAge*29);
            }
        }
    }
}
