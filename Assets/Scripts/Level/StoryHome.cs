using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectInk
{
    /// <summary>CHAPTER 3: HOME (docs/story/chapter3_home.md). 14 Alder Lane at dusk: the photo gives
    /// him his daughter, Maya; the kitchen gives him Elena, dead. Rage, the house fight room by room,
    /// Maya's searched room, THE CLEANER, the kitchen chair and the lamp flex, and the small bare
    /// footprints running out to the garden.
    ///
    /// The camera picks its move for each beat (CineCam, docs/story/camera_language.md): an aerial orbit
    /// to arrive, a pan to the car, an overhead on the chalk, a dolly in on the door and the desk, a
    /// lateral reveal past the kitchen doorway, a crane down to him kneeling, a dolly zoom when the voice
    /// upstairs comes, a pedestal up as he stands, a truck up the stairs, an arc in her room, a low arc
    /// for the Cleaner, still frames and a creeping dolly in the kitchen, a roll as the world tips, an
    /// overhead on the footprints, and a drone pulling away from him at the back door.</summary>
    public partial class StoryIntro
    {
        /// <summary>Where to resume after a defeat: a room 0-3, 4 the Cleaner (-1: from the top).</summary>
        public static int HomeCheckpoint = -1;
        /// <summary>TEST: 0 the arrival, 1 the study (photo, memory), 2 the kitchen (Elena), 3 the house fight,
        /// 4 the Cleaner, 5 the interrogation, 6 the footprints.</summary>
        public static int HomeFrom;

        // the rooms' men, in order: the kitchen (in from the garden), the living room, the hall (down
        // the stairs), the landing (out of the rooms)
        static readonly Spawn[][] HomeWaves =
        {
            new[] { S(Br, Rt), S(Br, Rt), S(Ru, Bg) },
            new[] { S(Br, Lt), S(Gr, Rt), S(Br, Bg), S(Ru, Lt) },
            new[] { S(Br, Up), S(Dm, Lt), S(Br, Up) },
            new[] { S(Br, Rt), S(Ru, Bg), S(Pi, Rt), S(Gr, Rt) },          // the landing: one with a pipe (drops it)
        };
        static readonly int[] HomeCaps = { 3, 3, 3, 3 };
        static readonly float[] MayaDur = { 2.8f, 2.6f, 2.6f, 2.6f, 2.6f, 3.4f };
        const float MayaSeconds = 16.6f;
        /// <summary>When Elena's words come up on the photo: after he has seen there's a girl in it.</summary>
        const float PhotoWordsAt = 6.0f;

        int hRoom = -1, hQueued;
        bool hReady, hClear, hRoomsDone, hClimbing;
        float hNextSpawn, hDone = -1f, hGoUntil, hRage, homeTitleAt = -1f, photoAt = -1f, mayaAt = -1f, flashAt = -1f, dripAt;
        readonly List<Enemy> homeMen = new List<Enemy>();
        Enemy elenaBody, cleaner;
        int cleanerStage;            // 0 not here, 1-3 his phases, 5 the finale
        Transform swingPivot, bulb, chair, prints;
        Renderer bulbR;
        float bulbFlicker = -1f, swingFrom = -1f;
        Texture2D[] mayaStills, flashStills;
        Texture2D photoTex;
        Font markerFont;
        Transform homePhone;
        LineRenderer flexLine;
        bool flexHeld, flexLoose;
        const float PorchTop = 0.16f;            // the porch's top step (build_home_set.build_outside: x -1.6 to 0)

        // ================================================================ the camera

        void Cine(CineCam.Shot s)
        {
            if (cam == null) return;
            cam.ScriptRoll = s.roll;
            cam.ScriptUp = s.up;
            cam.Scripted(s.pos, s.look, 1f, s.fov);
        }

        void CineOff()
        {
            if (cam == null) return;
            cam.ScriptRoll = 0f;
            cam.ScriptUp = Vector3.zero;
            cam.Scripted(Vector3.zero, Vector3.zero, 0f);
        }

        /// <summary>Hold a move for `secs` real seconds (u runs 0..1), with something to do each frame.</summary>
        IEnumerator Move(float secs, System.Func<float, CineCam.Shot> shot, System.Action<float> each = null)
        {
            float t0 = 0f;
            while (t0 < secs)
            {
                t0 += StoryDt;
                if (SkipNow) t0 = secs;
                float u = Mathf.Clamp01(t0 / secs);
                Cine(shot(u));
                each?.Invoke(u);
                yield return null;
            }
        }

        /// <summary>Where she lies, and where he kneels: on her far side, facing us over her (tools/blender/v4_ep_wife.py's frame: he looks
        /// across her, her head to his left).</summary>
        static readonly Vector3 ElenaAt = new Vector3(HomePlan.ElenaX - 0.5f, 0f, 0.70f), WifeSpot = new Vector3(HomePlan.ElenaX - 0.15f, 0f, 1.20f);
        static readonly Vector3 HerFace = new Vector3(HomePlan.ElenaX + 0.0f, 0.24f, 0.70f);

        /// <summary>His clip and hers at frame f, on one clock.</summary>
        void WifePose(float f)
        {
            if (hero.body.CurrentName != null && hero.body.CurrentName.StartsWith("wife_")) hero.body.Seek(f / 30f);
            if (elenaBody != null && elenaBody.body.CurrentName != "elena_lie") elenaBody.body.Seek(f / 30f);
        }

        /// <summary>The pair from frame f0 to f1 in `secs`, a shot on them.</summary>
        IEnumerator WifeRun(float f0, float f1, float secs, System.Func<float, CineCam.Shot> shot, System.Action<float> each = null) =>
            Move(secs, shot, u => { WifePose(Mathf.Lerp(f0, f1, u)); each?.Invoke(u); });

        void WifePlay(string his, string hers, float fade = 0.12f)
        {
            hero.body.Play(his, fade, true, 0f);
            if (elenaBody != null) elenaBody.PuppetPlay(hers, fade, 0f);
        }

        Vector3 HeroHead() => head != null ? HeadMid(hero.body).position : hero.transform.position + Vector3.up * 1.2f;

        // ================================================================ setting up

        void BeginHome()
        {
            phase = Phase.Home;
            HeadWound.Chapter = 3;
            Sound.Ambience(0f, 0.6f, 22000f);
            HeroController.RageScale = 1f;
            Enemy.RageFear = false;
            HomeProps();
            int from = HomeFrom;
            HomeFrom = 0;
            if (from == 0 && HomeCheckpoint >= 0) from = HomeCheckpoint >= 4 ? 4 : 3;
            if (from >= 4 && shelfWalkie != null) shelfWalkie.gameObject.SetActive(false);     // past H13: it's in his coat
            StartCoroutine(Home(from));
        }

        /// <summary>Where the walkie-talkie left on Maya's shelf stands (its base centre) and its turn: build_home_set.py's
        /// SHELF_WALKIE (Blender (16.22, WALL - 0.12, F + 1.263), yaw -8 about z), on its outline in the dust
        /// (ShelfWalkieDust, baked into the set), its screen to the room.</summary>
        public static readonly Vector3 ShelfWalkieSpot = new Vector3(16.22f, HomePlan.Floor2 + 1.263f, 4.06f);
        static readonly Quaternion ShelfWalkieTurn = Quaternion.Euler(0f, 8f, 0f);
        Transform shelfWalkie;

        /// <summary>The walkie-talkie on Maya's shelf: the game's own model (MakeWalkie), standing on its outline in the
        /// dust, its twin's outline beside it. The story's ch3 (H13: he takes it) and fight mode's THE HOUSE both have
        /// it. A set from before the rebake still has its baked box walkie under the same name: that one goes.</summary>
        void PlaceShelfWalkie()
        {
            if (shelfWalkie == null)
            {
                var baked = GameObject.Find("ShelfWalkie");
                if (baked != null && baked.GetComponent<Renderer>() != null) baked.SetActive(false);
                shelfWalkie = MakeWalkie("ShelfWalkie");
            }
            var hold = shelfWalkie.GetComponent<HandProp>();
            if (hold != null) Destroy(hold);
            shelfWalkie.gameObject.SetActive(true);
            shelfWalkie.SetPositionAndRotation(ShelfWalkieSpot, ShelfWalkieTurn);
        }

        void HomeProps()
        {
            // Elena, where they left her: a pale figure on her back on the kitchen floor, one arm out towards the back door, her eyes open
            if (director != null)
            {
                elenaBody = director.SpawnScripted(EnemyType.Brawler, SpawnKind.Background);
                if (elenaBody != null)
                {
                    elenaBody.Puppet();
                    elenaBody.SetBaseColor(new Color(0.84f, 0.84f, 0.83f));
                    elenaBody.PuppetPose(ElenaAt);
                    elenaBody.SetFacing(-1);                              // (on her back, her head goes the way her back is: to the door)
                    elenaBody.PuppetPlay("elena_lie", 0f, 0f);
                    elenaBody.Lids = 1f;                                  // dark on her pale face, still, till he closes them
                    elenaBody.transform.localScale = Vector3.one * 0.94f;
                }
            }
            var ink = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.05f, 0.05f, 0.055f) };
            var white = new Material(Shader.Find("Unlit/Color")) { color = Color.white };
            PlaceShelfWalkie();
            // the kitchen chair (for later) and the bulb over the table
            var bakedChair = GameObject.Find("KitchenChair");          // the set has one too: the story's is the one that matters
            if (bakedChair != null) bakedChair.SetActive(false);
            chair = new GameObject("KitchenChair").transform;
            chair.position = new Vector3(29.2f, 0f, 0.9f);
            void Part(Transform p, Vector3 at, Vector3 size, Material m)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(c.GetComponent<Collider>());
                c.transform.SetParent(p, false);
                c.transform.localPosition = at;
                c.transform.localScale = size;
                c.GetComponent<Renderer>().sharedMaterial = m;
            }
            // (a chair for the size these people are: his feet flat on the floor with his hips on it; its back open, two
            // posts and two rails as high as his shoulder blades, narrow enough for his arms to go round it)
            Part(chair, new Vector3(0f, ChairSeat - 0.02f, 0f), new Vector3(0.46f, 0.04f, 0.44f), ink);
            foreach (var dz in new[] { -0.14f, 0.14f })
                Part(chair, new Vector3(0.22f, (ChairSeat + 0.76f) * 0.5f, dz), new Vector3(0.035f, 0.76f - ChairSeat, 0.035f), ink);
            Part(chair, new Vector3(0.22f, 0.71f, 0f), new Vector3(0.03f, 0.1f, 0.28f), ink);
            Part(chair, new Vector3(0.22f, 0.54f, 0f), new Vector3(0.03f, 0.06f, 0.28f), ink);
            foreach (var dx in new[] { -0.2f, 0.2f })
                foreach (var dz in new[] { -0.19f, 0.19f })
                    Part(chair, new Vector3(dx, (ChairSeat - 0.04f) * 0.5f, dz), new Vector3(0.04f, ChairSeat - 0.04f, 0.04f), ink);
            chair.gameObject.SetActive(false);
            bulb = new GameObject("KitchenBulb").transform;
            bulb.position = new Vector3(29.0f, 2.45f, 0.9f);
            var b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(b.GetComponent<Collider>());
            b.transform.SetParent(bulb, false);
            b.transform.localScale = Vector3.one * 0.16f;
            bulbR = b.GetComponent<Renderer>();
            bulbR.sharedMaterial = white;
            Part(bulb, new Vector3(0f, 0.28f, 0f), new Vector3(0.012f, 0.5f, 0.012f), ink);
            // the footprints in the blood: boots, and between them small bare feet, out to the back door
            prints = new GameObject("Footprints").transform;
            var blood = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.09f, 0.02f, 0.02f) };
            for (int i = 0; i < 9; i++)
            {
                float x = 30.0f + i * 0.45f;
                Part(prints, new Vector3(x, 0.006f, 0.25f + (i % 2) * 0.22f), new Vector3(0.28f, 0.004f, 0.11f), blood);           // boots
                if (i % 2 == 0) Part(prints, new Vector3(x + 0.2f, 0.007f, 0.95f + (i % 4 == 0 ? 0.08f : -0.06f)), new Vector3(0.13f, 0.004f, 0.06f), blood);   // her feet
            }
            Part(prints, new Vector3(32.4f, 0.005f, 0.6f), new Vector3(0.9f, 0.003f, 0.6f), blood);                                // where Elena lies
            prints.gameObject.SetActive(false);
            // the porch's two steps (x -1.9 to 0, 8 and 16 cm up): something to stand on, so he walks up them and in
            // rather than wading through them (the set's own colliders are stripped)
            var porch = new GameObject("PorchSteps");
            foreach (var (c, s) in new[] { (new Vector3(-0.8f, PorchTop * 0.5f, 0f), new Vector3(1.6f, PorchTop, 1.8f)),
                                           (new Vector3(-1.75f, 0.04f, 0f), new Vector3(0.3f, 0.08f, 1.6f)) })
            {
                var bc = porch.AddComponent<BoxCollider>();
                bc.center = c;
                bc.size = s;
            }
            // the Cleaner's phone (story v2, 3.8-3.9c): it rings on the kitchen island, is answered at his ear, ends on
            // the floor. Its body is x wide, y long, z thin, the screen on its -z face
            homePhone = new GameObject("CleanerPhone").transform;
            Part(homePhone, Vector3.zero, new Vector3(0.072f, 0.145f, 0.011f), ink);
            Part(homePhone, new Vector3(0f, 0.004f, -0.0062f), new Vector3(0.062f, 0.118f, 0.002f),
                 new Material(Shader.Find("Unlit/Color")) { color = new Color(0.78f, 0.8f, 0.84f) });
            homePhone.gameObject.SetActive(false);
            // the lamp flex he holds: from the socket over the worktop, down, across the floor to his hand
            var flexGo = new GameObject("LampFlex");
            flexLine = flexGo.AddComponent<LineRenderer>();
            flexLine.sharedMaterial = ink;
            flexLine.widthMultiplier = 0.012f;
            flexLine.positionCount = 5;
            flexLine.useWorldSpace = true;
            flexLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            flexLine.receiveShadows = false;
            flexGo.SetActive(false);
            // the swing seat, on a pivot at the frame's top bar
            var sw = Find("Swing");
            if (sw != null)
            {
                swingPivot = new GameObject("SwingPivot").transform;
                swingPivot.position = new Vector3(HomePlan.SwingX, 2.4f, HomePlan.SwingZ);
                sw.SetParent(swingPivot, true);
            }
        }

        // ================================================================ the chapter

        IEnumerator Home(int from)
        {
            hero.CinePuppet();
            hero.SetFacing(1);
            barsPx = 92f;
            if (from <= 0)
            {
                // ------------------------------------------------ H1 black: the title, running footsteps
                blackout = 1f;
                homeTitleAt = Time.unscaledTime;
                for (int i = 0; i < 9; i++) Sound.PlayLater(Sfx.Footstep, 0.3f + i * 0.28f, 0.7f);
                Sound.PlayLater(Sfx.Breath, 0.6f, 0.8f);
                yield return RealWait(3.4f);

                // ------------------------------------------------ H2 Alder Lane at dusk: an aerial orbit as he arrives, running
                CutawayWall.ShowAll = true;
                hero.CinePose(new Vector3(HomePlan.StreetX0 + 1f, 0f, 0f));
                // 12.5 m in 4.5 s: the run played at that pace (0.7 of its own 4 m/s), and he stops when he gets
                // there (not running on the spot for the rest of the shot)
                hero.body.Play("run", 0.1f, true, 0.7f);
                Sound.Play(Sfx.Wind, 0.4f);
                StartCoroutine(FadeIn(1.2f));
                float runFrom = hero.transform.position.x;
                bool arrived = false;
                yield return Move(5.2f, u => CineCam.AerialOrbit(new Vector3(-7f, 1.2f, 1.5f), u, 16f, 7.5f, -62f, -28f, 42f),
                    u =>
                    {
                        float k = Mathf.Min(1f, u * 1.15f);
                        hero.CinePose(new Vector3(Mathf.Lerp(runFrom, -10.5f, k), 0f, 0f));
                        if (k >= 1f && !arrived)
                        {
                            arrived = true;
                            hero.body.Play(hero.body.Has("idle_loose") ? "idle_loose" : "idle", 0.25f);
                            Sound.Play(Sfx.Breath, 0.8f, hero.Chest);
                        }
                        if (!arrived && Time.unscaledTime > footAt) { footAt = Time.unscaledTime + 0.3f; Sound.Play(Sfx.Footstep, 0.6f, hero.transform.position); }
                    });
                if (!arrived)
                {
                    hero.body.Play(hero.body.Has("idle_loose") ? "idle_loose" : "idle", 0.2f);
                    Sound.Play(Sfx.Breath, 0.8f, hero.Chest);
                }

                // ------------------------------------------------ H2b the black car: he turns to it (a pan off him onto it)
                // (it's behind him on the road, at x -18, z -5.2: he turns round to look at it, not on at the house)
                var carAt = new Vector3(-18f, 0.8f, -5.2f);
                var faceFrom = hero.transform.rotation * Vector3.right;
                var faceTo = new Vector3(carAt.x - hero.transform.position.x, 0f, carAt.z - hero.transform.position.z).normalized;
                yield return Move(2.4f, u => CineCam.Pan(new Vector3(-8.2f, 1.55f, -2.2f), HeroHead(), carAt, u, 40f),
                    u => hero.LookAtXZ(hero.transform.position + Vector3.Slerp(faceFrom, faceTo, Mathf.SmoothStep(0f, 1f, u * 2.5f))));
                Say("YOU", "...Another black car.", 2.0f);
                yield return Hold(2.0f, () => Cine(CineCam.Pan(new Vector3(-8.2f, 1.55f, -2.2f), HeroHead(), carAt, 1f, 40f)));

                // ------------------------------------------------ H3 play: up to the gate; the chalk on the path, from straight above
                CineOff();
                yield return PlayerWalk(HomePlan.GateX + 0.3f, HomePlan.StreetX0 + 0.5f, 2.2f,
                    Application.isMobilePlatform ? "HOLD THE RIGHT SIDE TO WALK" : "HOLD  D  OR  RIGHT ARROW  TO WALK", frame: SideDolly(1));
                hero.CinePuppet();
                if (hero.body.Has("idle_loose")) hero.body.Play("idle_loose", 0.3f);
                yield return Move(4.2f, u => CineCam.OverheadRotation(new Vector3(-2.2f, 0f, 0.15f), u, 3.4f, -8f, 26f, 48f),
                    u => { if (u > 0.3f && u - StoryDt / 4.2f <= 0.3f) Say("YOU", "One, two, three... A child's game.", 2.6f); });

                // ------------------------------------------------ H4 the door, ajar: a slow dolly in on it
                hero.CinePose(new Vector3(-1.4f, PorchTop, 0f));             // on the porch's top step, not sunk into it
                Sound.Play(Sfx.Door, 0.6f, new Vector3(0f, 1f, 0f), 0.65f);
                yield return Move(3.0f, u => CineCam.DollyIn(new Vector3(0f, 1.1f, 0f), new Vector3(1f, -0.05f, 0.2f), u, 4.4f, 2.0f, 40f));
                CutawayWall.ShowAll = false;
                CineOff();
                yield return PlayerWalk(5.6f, -1.6f, 1.6f, Application.isMobilePlatform ? "HOLD TO WALK IN" : "HOLD  D  TO WALK IN", frame: SideDolly(1));
                hero.CinePuppet();
                // the hall: a small yellow raincoat on the rack (a pan from him to it)
                var coat = new Vector3(5.1f, 1.35f, 3.6f);
                Sound.Play(Sfx.Heartbeat, 0.3f);
                yield return Move(2.6f, u => CineCam.Pan(new Vector3(7.4f, 1.45f, -1.6f), HeroHead(), coat, u, 40f));
                yield return Hold(0.8f, () => Cine(CineCam.Pan(new Vector3(7.4f, 1.45f, -1.6f), HeroHead(), coat, 1f, 40f)));
                // the hall table: a detective's card, and a note in her hand
                yield return HallCard();
                CineOff();
            }
            if (from <= 1)
            {
                // ------------------------------------------------ H5 the study: the desk (a dolly in), TAP: the photo
                if (from == 1) { hero.CinePose(new Vector3(9.6f, 0f, 0f)); yield return FadeIn(0.5f); }
                yield return PlayerWalk(11.2f, 3.4f, 1.6f, Application.isMobilePlatform ? "HOLD TO WALK" : "HOLD  D  TO WALK", frame: SideDolly(1));
                hero.CinePuppet();
                var desk = new Vector3(HomePlan.StudyDeskX, 0.95f, HomePlan.DeskZ);
                yield return Move(2.4f, u => CineCam.DollyIn(desk, new Vector3(0.2f, -0.35f, 1f), u, 3.6f, 1.9f, 38f));
                yield return WaitTap("THE DESK", Application.isMobilePlatform ? "TAP" : "TAP  /  CLICK", () => Cine(CineCam.DollyIn(desk, new Vector3(0.2f, -0.35f, 1f), 1f, 3.6f, 1.9f, 38f)));
                photoAt = Time.unscaledTime;
                Sound.Play(Sfx.MusicNote, 0.8f);
                yield return RealWait(1.8f);
                Say("YOU", "Elena.", 1.8f);
                yield return RealWait(2.2f);
                Say("YOU", "...And a little girl.", 2.4f);
                yield return RealWait(PhotoWordsAt - 4.0f + 0.8f);                         // Elena's words on it come up
                Sound.Play(Sfx.Heartbeat, 0.6f);
                Say("YOU", "\"Maya. Six today.\"", 2.4f);
                yield return RealWait(2.6f);
                // ------------------------------------------------ H6 the memory: Maya (he learns here that he has a daughter)
                mayaAt = Time.unscaledTime;
                Sound.Play(Sfx.MemoryMaya, 0.9f);
                float mt = 0f;
                bool l1 = false, l2 = false;
                while (mt < MayaSeconds)
                {
                    mt += StoryDt;
                    if (mt > 1.2f) photoAt = -1f;                                         // (the memory covers it by now)
                    if (!l1 && mt > 0.6f) { l1 = true; Say("HER", "She has your frown.", 2.0f); }
                    if (!l2 && mt > MayaSeconds - 2.8f) { l2 = true; Say("MAYA", "Papa! Look!", 2.2f); }
                    yield return null;
                }
                mayaAt = -1f;
                photoAt = -1f;
                System.Action onHim = () => Cine(new CineCam.Shot(HeroHead() + new Vector3(0.6f, 0.05f, -1.1f), HeroHead(), 30f));
                yield return Hold(0.8f, onHim);
                Say("YOU", "...Maya.", 2.0f);
                yield return Hold(2.2f, onHim);
                Say("YOU", "I have a daughter.", 2.4f);
                Sound.Play(Sfx.Heartbeat, 0.7f);
                yield return Hold(2.8f, onHim);
                Say("YOU", "\"Get them out.\" ...Them.", 2.8f);                            // his letter, in the bank
                yield return Hold(3.0f, onHim);
                // the photo again, and what is behind it
                System.Action onDesk = () => Cine(CineCam.DollyIn(desk, new Vector3(0.2f, -0.35f, 1f), 1f, 3.6f, 1.9f, 38f));
                photoAt = Time.unscaledTime - PhotoWordsAt - 1f;
                yield return Hold(1.0f, onDesk);
                yield return PhotoOfV();
                yield return RealWait(0.6f);
            }
            if (from <= 2)
            {
                // ------------------------------------------------ H7 play: towards the kitchen, a tap dripping
                if (from == 2) { hero.CinePose(new Vector3(23f, 0f, 0f)); yield return FadeIn(0.5f); }
                dripAt = Time.unscaledTime;
                yield return PlayerWalk(25.6f, hero.transform.position.x - 0.5f, 1.6f, Application.isMobilePlatform ? "HOLD TO WALK" : "HOLD  D  TO WALK", frame: SideDolly(1));
                hero.CinePuppet();
                // ------------------------------------------------ H8 the kitchen, past the doorway: there she is
                Sound.Play(Sfx.Tinnitus, 0.7f);
                Say("YOU", "...Bleach. Plastic on the floor. Someone's been cleaning.", 3.2f);
                var her = new Vector3(HomePlan.ElenaX - 0.3f, 0.25f, 0.7f);
                yield return Move(4.0f, u => CineCam.LateralReveal(new Vector3(25.9f, 1.2f, -0.5f), new Vector3(27.0f, 1.25f, -1.0f), her, u, 40f));
                // ------------------------------------------------ H9 he goes to her, round to her far side: seen over her, coming
                {
                    var way = new[] { hero.transform.position, new Vector3(29.8f, 0f, 0f), new Vector3(30.95f, 0f, 0.42f), new Vector3(31.4f, 0f, 1.12f), WifeSpot };
                    float len = PathLength(way);
                    hero.body.Play("walk", 0.2f, true, 1.55f);
                    yield return Move(len / 1.7f, u => new CineCam.Shot(new Vector3(33.35f - 0.1f * u, 0.80f, -1.45f + 0.25f * u), Vector3.Lerp(new Vector3(30.6f, 0.75f, 0.35f), new Vector3(32.2f, 0.62f, 0.95f), Mathf.SmoothStep(0f, 1f, u)), 44f),
                        u =>
                        {
                            var p = AlongPath(way, WalkPace(u), out var ahead);
                            hero.CinePose(p);
                            if (u < 0.94f) hero.LookAtXZ(p + ahead);
                            if (Time.unscaledTime > footAt) { footAt = Time.unscaledTime + 0.38f; Sound.Play(Sfx.Footstep, 0.45f, p, 1f); }
                        });
                }
                hero.body.Play("wife_find", 0.45f, true, 0f);
                {
                    // he turns to her as he stops
                    var from0 = hero.transform.rotation * Vector3.right;
                    System.Action<float> turn = u => { hero.CinePose(WifeSpot); hero.LookAtXZ(WifeSpot + Vector3.Slerp(from0, Vector3.back, Mathf.SmoothStep(0f, 1f, u * 5f))); };
                    // his knees go; he sinks back on his heels (from the front, over her)
                    bool k1 = false, k2 = false;
                    yield return WifeRun(0f, 100f, 3.7f, u => new CineCam.Shot(new Vector3(32.35f, 1.0f - 0.18f * u, -1.95f + 0.4f * u), new Vector3(32.38f, 0.62f - 0.14f * u, 0.95f), 40f), u =>
                    {
                        turn(u);
                        if (!k1 && u > 0.41f) { k1 = true; Sound.Play(Sfx.BodyFall, 0.5f, WifeSpot, 1.2f); Sound.Play(Sfx.Cloth, 0.6f, hero.Chest); }
                        if (!k2 && u > 0.51f) { k2 = true; Sound.Play(Sfx.BodyFall, 0.4f, WifeSpot, 1.35f); }
                    });
                }
                // his hands over her, shaking, not touching; then her cheek, her hand (from beyond her head)
                Sound.Play(Sfx.Breath, 0.7f, hero.Chest, 0.9f);
                yield return WifeRun(100f, 205f, 3.7f, u => new CineCam.Shot(new Vector3(33.55f - 0.12f * u, 0.95f, -0.62f + 0.1f * u), new Vector3(32.46f, 0.50f, 0.92f), 41f));
                Say("YOU", "No...  no, no, no.", 3.0f);
                Sound.Play(Sfx.Heartbeat, 0.8f);
                yield return WifeRun(205f, 300f, 3.3f, u => new CineCam.Shot(new Vector3(32.25f, 0.56f, -0.75f + 0.2f * u), HeroHead() + Vector3.down * 0.07f, 36f));
                hero.body.Play("wife_stay", 0.1f);
                // he closes her eyes: the music goes, the house goes quiet
                Sound.MusicStop(1.5f);
                Sound.Tension(false);
                {
                    System.Func<CineCam.Shot> over = () => new CineCam.Shot(new Vector3(33.12f, 1.02f, 0.02f), HerFace + new Vector3(-0.06f, 0.05f, 0.10f), 36f);
                    StartCoroutine(HoldWhile(() => scAsk != ScAsk.None, () => Cine(over())));
                    bool on = false;
                    float shut = 1f;
                    System.Action<float> palm = f =>
                    {
                        WifePose(f);
                        shut = Mathf.Min(shut, 1f - Mathf.SmoothStep(0f, 1f, (f - 24f) / 16f));       // under his hand (v4_ep_wife.LIDS); they don't open again
                        if (elenaBody != null) elenaBody.Lids = shut;
                    };
                    yield return HoldTo("CLOSE HER EYES", 2.8f, p =>
                    {
                        if (!on && p > 0.01f) { on = true; hero.body.Play("wife_eyes", 0.2f, true, 0f); }
                        if (on) palm(p * 45f);
                    }, HerFace);
                    if (!on) hero.body.Play("wife_eyes", 0.2f, true, 0f);
                    yield return Move(0.8f, u => over(), u => palm(Mathf.Lerp(45f, 60f, u)));
                }
                // her hand in both his, up to his forehead
                WifePlay("wife_home", "elena_home");
                yield return WifeRun(0f, 96f, 3.6f, u => new CineCam.Shot(new Vector3(32.42f, 0.86f - 0.1f * u, -1.35f + 0.2f * u), new Vector3(32.38f, 0.44f, 0.95f), 37f));
                Say("YOU", "...I'm home.", 2.6f);
                yield return WifeRun(96f, 210f, 3.8f, u => new CineCam.Shot(new Vector3(32.42f, 0.76f, -1.15f + 0.15f * u), new Vector3(32.38f, 0.44f, 0.95f), 37f));
                // ------------------------------------------------ H10 how it happened: read off the room, not remembered
                // (he can't remember a night he wasn't there for; Maya tells it in chapter 4). From her, his eyes go
                // to the back door, a few steps away, still open on the dark garden.
                var backDoor = new Vector3(HomePlan.BackDoorX, 1.1f, 0f);
                Sound.Play(Sfx.Wind, 0.5f, backDoor);
                Sound.Play(Sfx.Creak, 0.5f, backDoor);
                yield return Hold(2.4f, () => Cine(new CineCam.Shot(new Vector3(HomePlan.ElenaX - 0.8f, 0.6f, -1.6f), backDoor, 34f)));
                Say("YOU", "The back door's open.", 2.0f);
                yield return Hold(2.2f, () => Cine(new CineCam.Shot(new Vector3(HomePlan.ElenaX - 0.8f, 0.6f, -1.6f), backDoor, 30f)));
                Say("YOU", "She got her out of the door first.", 2.6f);
                yield return Hold(2.8f, () => Cine(new CineCam.Shot(new Vector3(HomePlan.ElenaX - 0.3f, 0.5f, -1.2f), backDoor + Vector3.down * 0.4f, 28f)));
                // ------------------------------------------------ H11 back, on him: the voice upstairs, the floor drops away (a dolly zoom)
                Sound.Play(Sfx.Creak, 0.8f, new Vector3(20f, 4f, 2f));
                Say("VOICE, UPSTAIRS", "Bag the rest. Silas wants this place spotless before the police come back.", 3.6f);
                // his head comes up to it, her hand still in his
                WifePlay("wife_rise", "elena_rise", 0.05f);
                var heard = HeroHead() + new Vector3(0f, 0.08f, -0.05f);
                yield return WifeRun(0f, 84f, 3.6f, u => CineCam.DollyZoom(heard, u, 1.3f, 2.7f, 1.0f));
                yield return Hold(0.02f, () => Cine(CineCam.DollyZoom(heard, 1f, 1.3f, 2.7f, 1.0f)));      // (till the voice upstairs is done)
                Say("YOU", "...Spotless.", 2.0f);
                // he lays it back on her
                yield return WifeRun(84f, 128f, 2.4f, u => CineCam.DollyZoom(heard, 1f, 1.3f, 2.7f, 1.0f));
                // and stands: the camera rises with him
                Sound.Play(Sfx.Riser, 0.7f);
                var standAt = hero.transform.position + Vector3.up * 0.9f;
                yield return WifeRun(128f, 210f, 3.2f, u => CineCam.PedestalUp(standAt + Vector3.up * 0.12f, u, 2.7f, 0.4f, 1.35f, 38f), u => hRage = u);
                if (elenaBody != null) elenaBody.PuppetPlay("elena_lie", 0.05f, 0f);
                Say("YOU", "All of you.", 2.0f);
                yield return Hold(1.6f, () => Cine(CineCam.PedestalUp(standAt + Vector3.up * 0.12f, 1f, 2.7f, 0.4f, 1.35f, 38f)));
                dripAt = -1f;
            }
            // ---------------------------------------------------- H12 the house fight (rage)
            if (elenaBody != null) elenaBody.Lids = 0f;                    // he has closed them
            if (from <= 3)
            {
                if (from <= 2) { hero.body.Play("idle", 0f); hero.CinePose(new Vector3(31.6f, 0f, 0f)); hero.SetFacing(-1); }      // (on the cut: this side of her, to the house)
                hRage = 1f;
                HeroController.RageScale = 1.25f;
                Enemy.RageFear = true;
                int startRoom = from == 3 && HomeCheckpoint >= 0 && HomeCheckpoint < 4 ? HomeCheckpoint : 0;
                if (from == 3) yield return FadeIn(0.4f);
                StartHomeRoom(startRoom, from == 3);
                CineOff();
                barsPx = 0f;
                while (!hRoomsDone) yield return null;

                // ------------------------------------------------ H13 her room: the toys on the floor, her drawing; an arc round him
                yield return PlayerWalk(18.2f, HomePlan.Rooms[3].x0, 1.5f, Application.isMobilePlatform ? "HOLD TO WALK" : "HOLD  D  TO WALK", frame: SideDolly(1, 0.9f));
                hero.CinePuppet();
                if (hero.body.Has("idle_loose")) hero.body.Play("idle_loose", 0.3f);
                Sound.Play(Sfx.MusicNote, 0.7f);
                var inRoom = hero.transform.position + Vector3.up * 1.0f;
                yield return Move(3.0f, u => CineCam.ArcShot(inRoom, u, 2.8f, -46f, 0f, 0.3f, 36f));
                yield return ShelfWalkie();
                yield return Move(3.0f, u => CineCam.ArcShot(inRoom, u, 2.8f, 0f, 22f, 0.3f, 36f),
                    u => { if (u > 0.4f && u - StoryDt / 3f <= 0.4f) Say("YOU", "...Where are you, sweetheart?", 2.6f); });
                CineOff();
                yield return PlayerWalk(24.2f, 17.5f, 1.6f, Application.isMobilePlatform ? "HOLD TO WALK" : "HOLD  D  TO WALK", frame: SideDolly(1));
            }
            // ---------------------------------------------------- H14 the bedroom: THE CLEANER (a low arc round him)
            if (from <= 4)
            {
                if (from == 4)
                {
                    hRage = 1f;
                    HeroController.RageScale = 1.25f;
                    Enemy.RageFear = true;
                    hero.CinePose(new Vector3(24.2f, HomePlan.Floor2, 0f));
                    yield return FadeIn(0.5f);
                }
                yield return CleanerArrives();
                while (cleanerStage < 5) yield return null;
            }
            // ---------------------------------------------------- H16-H19 the kitchen chair
            if (from == 5)
            {
                yield return FadeIn(0.3f);
                SpawnCleaner(new Vector3(29.2f, 0f, 0.9f));
            }
            if (from <= 5) yield return Interrogation();
            else
            {
                // TEST: straight to the footprints
                hero.CinePuppet();
                hero.CinePose(new Vector3(28.6f, 0f, 0.4f));
                hero.SetFacing(1);
                hero.body.Play(hero.body.Has("idle_loose") ? "idle_loose" : "idle", 0f);
                barsPx = 92f;
                yield return FadeIn(0.5f);
            }
            // ---------------------------------------------------- H20-H22 the footprints, the garden, the card
            yield return Footprints();
        }

        // ================================================================ the rooms

        void StartHomeRoom(int r, bool cut)
        {
            HomeCheckpoint = r;
            hRoom = r;
            hQueued = 0;
            hClear = false;
            hReady = true;
            hDone = -1f;
            hNextSpawn = Time.time + (cut ? 1.2f : 0.5f);
            homeMen.Clear();
            phase = Phase.Home;
            var R = HomePlan.Rooms[r];
            SetArena(R.x0 + 0.3f, R.x1 - 0.3f);
            SetHomeDoors(r);
            if (director != null) director.ShowBanner($"{r + 1}  ·  {R.name}", 2.0f);
            // the living room: one turning it over, his back to the kitchen door (StoryLookouts)
            if (r == 1) PostLookout(R.x0 + 3.6f, R.y, -1, homeMen, "ONE SEARCHING THE LIVING ROOM");
            else lookout = null;
            // the kitchen, torn apart in the search: a length of pipe pulled from under the sink
            if (r == 0) PlaceWeapon(FightStyle.Pipe, 12, new Vector3(R.x0 + 2.2f, R.y, 0f));
            if (cut || hero.CinematicLock)
            {
                if (cut) hero.CinePose(new Vector3(R.x1 - 1.4f, R.y, 0f));
                hero.SetFacing(-1);
                hero.CineRelease();
                hero.runSpeed = runSpeed;
                barsPx = 0f;
                CineOff();
            }
            Sound.Tension(true);
        }

        void SetHomeDoors(int r)
        {
            if (director == null) return;
            var R = HomePlan.Rooms[r];
            var pts = director.spawnPoints;
            void At(SpawnKind k, Vector3 p) { var t = pts[(int)k]; if (t != null) t.position = p; }
            At(SpawnKind.RightDoor, new Vector3(R.x1 - 0.5f, R.y, 0f));
            At(SpawnKind.LeftDoor, new Vector3(R.x0 + 0.5f, R.y, 0f));
            // the back of each room, on clear floor (they step out from there to the lane, drifting towards him):
            // the kitchen in front of the gap between the little table (x 25.85-26.85) and the island's stool (28.45,
            // 1.52), well left of Elena on the floor (x 31.1-33, z 0.5-0.9: from behind the island they'd walk over her);
            // the living room right of the glass coffee table (x 19.3-20.7, z 0.85-1.55); the study right of his desk
            // chair and clear of the plant by the door (9.45, 1.55); the landing right of the stairwell's newel posts
            // and balustrade (x 9.5-9.6, z 2.36-2.66) and on the slab (z < 2.4)
            float bx = r == 0 ? 27.6f : r == 1 ? 22.4f : r == 2 ? 13.4f : 11.4f;
            var back = new Vector3(bx, R.y, r == 0 ? 1.25f : r == 1 ? 2.4f : 2.2f);
            At(SpawnKind.Background, back);
            // the hall's men come down the stairs: they appear at the top, on the landing, and are walked down
            // the flight (DownTheStairs), not spawned inside the staircase and the study wall
            At(SpawnKind.UpperDoor, r == 2 ? StairTop + new Vector3(0.8f, 0f, 0f) : back);
            At(SpawnKind.Ceiling, back);
        }

        // ================================================================ the stairs (x 4.2-9.4 along the back wall, z 2.6-4.0)

        /// <summary>The middle of the flight, at the top and just off the foot (sixteen treads, each 0.2 up and 0.325
        /// along); off the foot is left of the newel post (x 4.15, z 2.66), clear of the hall table (x 2.1-3.1).</summary>
        static Vector3 StairTop => new Vector3(HomePlan.StairX1, HomePlan.Floor2, HomePlan.StairZ - 0.1f);
        static Vector3 StairFoot => new Vector3(HomePlan.StairX0 - 0.45f, 0f, HomePlan.StairZ - 0.1f);

        /// <summary>The height of the treads under someone on the flight: the line through the treads' middles,
        /// so the feet stand on each tread (not 10-20 cm sunk into them, as a straight line from the floor to the
        /// landing would put them); the floor below it, the landing above it.</summary>
        static float StairY(Vector3 p)
        {
            if (p.z < 2.5f) return p.y > 1.6f ? HomePlan.Floor2 : 0f;
            float y = 0.615f * (p.x - HomePlan.StairX0) + 0.1f;
            return Mathf.Clamp(y, 0f, HomePlan.Floor2);
        }

        /// <summary>Going out of the back door: the kitchen floor, then its concrete step (x 34.1-34.6, 6 cm up), the patio.</summary>
        static float BackStepY(Vector3 p) => Mathf.Abs(p.z) < 0.75f ? 0.06f * Mathf.Clamp01(Mathf.Min(p.x - 34.0f, 34.7f - p.x) / 0.1f) : 0f;

        /// <summary>One of the hall's men coming down the stairs at him: from the top of the flight, down it
        /// between the balusters and the wall, off the bottom (left of the newel post at x 4.15), out to the lane.</summary>
        IEnumerator DownTheStairs(Enemy e)
        {
            if (e == null) yield break;
            e.Puppet();
            e.PuppetPose(StairTop + new Vector3(0.8f, 0f, 0f));
            e.PuppetPlay("run", 0.1f, 0.7f);
            var lane = new Vector3(StairFoot.x, 0f, 0f);
            yield return StrollPath(e, e.PuppetPose, new[] { StairTop, StairFoot, lane }, 2.8f, StairY, false, null,
                                    hero.transform.position.x >= lane.x ? 1 : -1);
            if (e == null || !e.Alive) yield break;
            e.PuppetRelease();
        }

        /// <summary>The lamp flex: out of the socket over the worktop, over its edge and down the cupboard doors, across
        /// the floor round the little table's chair (x 26.2-26.6, z 2.5-2.9), to his hand, or to the floor once he lets it go.</summary>
        void PoseFlex()
        {
            var h = hero.transform.position;
            var hand = flexHeld && hero.body != null ? hero.body.Bone("hand.R") : null;
            var feet = new Vector3(h.x - 0.25f, 0.012f, h.z + 0.3f);
            flexLine.positionCount = 6;
            flexLine.SetPosition(0, new Vector3(26.2f, 1.15f, 4.13f));
            flexLine.SetPosition(1, new Vector3(26.25f, 0.955f, 3.5f));
            flexLine.SetPosition(2, new Vector3(26.35f, 0.012f, 3.3f));
            flexLine.SetPosition(3, new Vector3(26.9f, 0.012f, 2.9f));
            flexLine.SetPosition(4, feet);
            flexLine.SetPosition(5, hand != null ? hand.position : feet + new Vector3(0.4f, 0f, -0.15f));
        }

        /// <summary>He lets the flex go: its end drops to the floor by his feet and stays there (it doesn't follow him).</summary>
        void DropFlex()
        {
            if (flexLine == null || !flexLine.gameObject.activeSelf) { flexHeld = false; return; }
            PoseFlex();
            flexHeld = false;
            var feet = flexLine.GetPosition(4);
            flexLine.SetPosition(5, new Vector3(feet.x + 0.4f, 0.012f, feet.z - 0.15f));
            flexLoose = true;
        }

        void UpdateHome()
        {
            UpdateSwing();
            if (flexLine != null && flexLine.gameObject.activeSelf && !flexLoose) PoseFlex();
            if (bulbFlicker >= 0f && bulbR != null) bulbR.enabled = Mathf.Sin(Time.unscaledTime * 53f) * Mathf.Sin(Time.unscaledTime * 17f) > -0.2f;
            if (dripAt > 0f && Time.unscaledTime > dripAt) { dripAt = Time.unscaledTime + 1.3f; Sound.Play(Sfx.Drip, 0.35f, new Vector3(27.4f, 1f, 3.8f)); }
            if (cleanerStage > 0 && cleanerStage < 5) { UpdateCleaner(); return; }
            if (!hReady || hRoom < 0 || hero.IsDead || hClimbing || hRoomsDone) return;
            homeMen.RemoveAll(e => e == null || !e.Alive);
            if (!hClear)
            {
                var list = HomeWaves[hRoom];
                if (LookoutHolds) hNextSpawn = Mathf.Max(hNextSpawn, Time.time + 0.6f);      // the rest wait on the lookout
                if (hQueued < list.Length && homeMen.Count < HomeCaps[hRoom] + (lookout != null && lookout.Alive ? 1 : 0) && Time.time >= hNextSpawn && director != null)
                {
                    var sp = list[hQueued];
                    var e = director.SpawnScripted(sp.type, sp.kind);
                    if (e != null) homeMen.Add(e);
                    if (e != null && hRoom == 2 && sp.kind == SpawnKind.UpperDoor) StartCoroutine(DownTheStairs(e));
                    hQueued++;
                    hNextSpawn = Time.time + Random.Range(0.7f, 1.4f);
                }
                if (hQueued >= list.Length && homeMen.Count == 0)
                {
                    if (hDone < 0f) hDone = Time.time;
                    if (Time.time - hDone > 1.0f) HomeRoomCleared();
                }
            }
            else if (hRoom < 2)
            {
                // on, leftwards, into the next room
                if (hero.transform.position.x < HomePlan.Rooms[hRoom + 1].x1 - 1.4f) StartHomeRoom(hRoom + 1, false);
            }
        }

        void HomeRoomCleared()
        {
            hClear = true;
            Sound.Play(Sfx.WaveClear, 0.6f);
            if (hRoom == 2) { StartCoroutine(UpTheStairs()); return; }
            if (hRoom == 3) { hRoomsDone = true; Sound.Tension(false); return; }
            var R = HomePlan.Rooms[hRoom];
            var N = HomePlan.Rooms[hRoom + 1];
            SetArena(N.x0 + 0.3f, R.x1 - 0.3f);
            if (director != null) director.ShowBanner("CLEAR", 1.2f);
            hGoUntil = Time.unscaledTime + 30f;
        }

        /// <summary>Up the stairs: the camera trucks alongside him as he climbs.</summary>
        IEnumerator UpTheStairs()
        {
            hClimbing = true;
            hero.CinePuppet();
            // along the hall to the foot of the flight (through the study's doorway if he's past it: the wall at
            // x 9 runs from z 0.65 to the back), round the newel post onto the bottom tread, up the treads with his
            // feet on each (StairY), off the top onto the landing and out past its newel posts (x 9.5-9.6) to the
            // lane: never through the wall, the balusters, the stringer or the posts
            var lane0 = new Vector3(StairFoot.x, 0f, 0f);
            var landing = new Vector3(HomePlan.StairX1 + 0.85f, HomePlan.Floor2, StairTop.z);
            var land = new Vector3(landing.x, HomePlan.Floor2, 0f);
            System.Action truck = () =>
            {
                var h = hero.transform.position;
                if (h.y > 0.05f && h.y < HomePlan.Floor2 - 0.05f && Time.unscaledTime > footAt) { footAt = Time.unscaledTime + 0.32f; Sound.Play(Sfx.Creak, 0.25f, h); }
                var cp = new Vector3(h.x + 0.9f, h.y + 1.6f, -5.2f);                   // alongside him, outside the cut-away front
                Cine(new CineCam.Shot(cp, cp + new Vector3(0f, -0.25f, 5.2f), 42f));
            };
            barsPx = 56f;
            hero.body.Play("run", 0.15f, true, 0.75f);                                   // 3 m/s, the run's own pace
            yield return StrollPath(hero, hero.CinePose, new[] { lane0, StairFoot }, 3.0f, StairY, true, truck);
            hero.body.Play("walk", 0.2f, true, 1.25f);                                   // 1.55 m/s along
            yield return StrollPath(hero, hero.CinePose, new[] { StairTop, landing, land }, 1.55f, StairY, true, truck, 1);
            hClimbing = false;
            StartHomeRoom(3, false);
            hero.SetFacing(1);
        }

        void UpdateSwing()
        {
            if (swingPivot == null) return;
            float t0 = swingFrom < 0f ? 0f : Time.unscaledTime - swingFrom;
            float amp = swingFrom < 0f ? 0f : 26f * Mathf.Exp(-t0 * 0.08f);
            swingPivot.rotation = Quaternion.Euler(amp * Mathf.Sin(t0 * 2.1f), 0f, 0f);
        }

        // ================================================================ THE CLEANER

        void SpawnCleaner(Vector3 at)
        {
            WaveDirector.BossWeapon = FightStyle.Fists;
            WaveDirector.StoryBoss = true;
            cleaner = director != null ? director.SpawnScripted(EnemyType.Brute, SpawnKind.RightDoor) : null;
            if (cleaner == null) return;
            cleaner.MakeCleaner(cleaner.maxHealth * 0.75f);
            Dress(cleaner.body, Look.Cleaner);
            cleaner.Puppet();
            cleaner.PuppetPose(at);
            cleaner.SetFacing(-1);
            Enemy.StoryFinale = EndIt((e, hit) => StartCoroutine(SilasFinish(e)));          // END IT, SLEEPER (Finishers.cs), then the chair
        }

        IEnumerator CleanerArrives()
        {
            HomeCheckpoint = 4;
            hero.CinePuppet();
            barsPx = 92f;
            SetArena(HomePlan.BedroomX0 + 0.3f, HomePlan.BedroomX1 - 0.3f);
            SpawnCleaner(new Vector3(31.4f, HomePlan.Floor2, 1.6f));
            if (cleaner == null) { cleanerStage = 5; yield break; }
            cleaner.PuppetPlay("idle", 0f);
            Sound.Play(Sfx.Creak, 0.9f, cleaner.transform.position);
            // he steps out of the dark by the wardrobe, wiping the knife: a low arc round him
            var c0 = cleaner.transform.position;
            cleaner.PuppetPlay("walk", 0.2f, 0.7f);
            yield return Move(3.4f, u => CineCam.LowAngleArc(cleaner.transform.position + Vector3.up * 1.0f, u, 3.2f, -58f, 4f, 36f),
                u => cleaner.PuppetPose(Vector3.Lerp(c0, new Vector3(29.6f, HomePlan.Floor2, 0f), u)));
            cleaner.PuppetPlay("idle_loose", 0.2f);              // he talks standing easy, the knife down; the guard comes up after
            Say("THE CLEANER", "You're early. I wasn't finished.", 2.4f, HeadOf(cleaner));
            yield return Hold(2.4f, () => Cine(CineCam.LowAngleArc(cleaner.transform.position + Vector3.up * 1.0f, 1f, 3.2f, -58f, 4f, 36f)));
            Say("THE CLEANER", "They always come home.", 2.4f, HeadOf(cleaner));
            yield return Hold(2.8f, () => Cine(CineCam.LowAngleArc(cleaner.transform.position + Vector3.up * 1.0f, 1f, 3.2f, -58f, 4f, 36f)));
            cleaner.PuppetPlay("idle", 0.25f);
            if (director != null) director.ShowBanner("THE CLEANER", 2.6f);
            Sound.Play(Sfx.CineMassive, 0.7f);
            yield return Hold(1.2f, () => Cine(CineCam.DollyIn(HeroHead(), new Vector3(1f, -0.1f, 0.8f), 1f, 2.6f, 1.6f, 34f)));
            CineOff();
            barsPx = 0f;
            cleaner.PuppetRelease();
            cleaner.Passive = false;
            hero.CineRelease();
            hero.runSpeed = runSpeed;
            cleanerStage = 1;
            ShowStreetBanner("I  ·  THE KNIFE");
            Sound.Tension(true);
        }

        void UpdateCleaner()
        {
            if (cleaner == null || !cleaner.Alive) return;
            float hp = cleaner.HealthFraction;
            if (cleanerStage == 1 && hp <= 0.6f)
            {
                cleanerStage = 2;
                cleaner.Disarm(cleaner.Facing);
                cleaner.CleanerPhase = 2;
                ShowStreetBanner("II  ·  THE CHOKE");
                Say("THE CLEANER", "You taught me this. Remember?", 2.2f, HeadOf(cleaner));
            }
            else if (cleanerStage == 2 && hp <= 0.3f)
            {
                cleanerStage = 3;
                cleaner.CleanerPhase = 3;
                cleaner.QueueEnrage();
                ShowStreetBanner("III  ·  ANYTHING");
                Say("THE CLEANER", "You taught all of us! Then you just LEFT!", 2.6f, HeadOf(cleaner));
            }
        }

        // ================================================================ the kitchen chair

        IEnumerator Interrogation()
        {
            Sound.Tension(false);
            hRage = 0.5f;
            foreach (var e in Enemy.All.ToArray()) if (e != null && e != cleaner && e != elenaBody && e.Alive) e.PuppetDie();
            // later: black, then the kitchen
            float t0 = 0f;
            while (t0 < 0.8f) { t0 += StoryDt; blackout = t0 / 0.8f; yield return null; }
            blackout = 1f;
            hero.CinePuppet();
            barsPx = 92f;
            var seat = new Vector3(29.2f, 0f, 0.9f);
            if (chair != null) chair.gameObject.SetActive(true);
            if (cleaner != null)
            {
                cleaner.Puppet();
                cleaner.Hide(false);
                cleaner.PuppetPose(seat + new Vector3(0.05f, 0f, 0f));
                cleaner.SetFacing(-1);
                cleaner.PuppetPlay("sit_bound", 0f);
                SitCleaner();
            }
            hero.CinePose(new Vector3(27.7f, 0f, 0.55f));
            hero.SetFacing(1);
            hero.LookAtXZ(seat);                          // he faces the man in the chair (it's 0.35 m further back than him)
            // the stripped flex in his hand (hold_cord holds it out: with nothing in it, it was a hand held out at air)
            bool cord = hero.body.Has("hold_cord");
            hero.body.Play(cord ? "hold_cord" : "idle_loose", 0f);
            flexHeld = cord;
            if (flexLine != null) { flexLine.gameObject.SetActive(cord); if (cord) PoseFlex(); }
            Sound.Play(Sfx.FridgeHum, 0.6f);
            var ch = cleaner != null ? HeadOf(cleaner) : null;
            System.Func<Vector3> cHead = () => ch != null ? ch.position : seat + Vector3.up * 1.0f;
            yield return FadeIn(1.0f);
            // H16 wide, still: the two of them, the bulb over them (the frame barely creeping in)
            var two = new Vector3(28.45f, 1.0f, 0.75f);
            yield return Move(3.2f, u => CineCam.DollyIn(two, new Vector3(0f, -0.12f, 1f), u * 0.25f, 4.4f, 3.4f, 36f));
            yield return ChairTalk(ch, cHead, two);
        }

        /// <summary>The current: the bulb flickers, a buzz, his silhouette jerks in the chair.</summary>
        IEnumerator Shock(float secs, System.Action frame, bool roll = false)
        {
            Sound.Play(Sfx.Buzz, 1f, bulb != null ? bulb.position : hero.Chest);
            if (cleaner != null) cleaner.PuppetPlay("sit_shock", 0.03f);
            bulbFlicker = 0f;
            Buzz();
            float t0 = 0f;
            while (t0 < secs)
            {
                t0 += StoryDt;
                if (roll) Cine(CineCam.Roll(new Vector3(28.4f, 1.3f, -3.4f), new Vector3(28.45f, 1.0f, 0.75f), t0 / secs, 0f, -9f, 36f));
                else frame?.Invoke();
                yield return null;
            }
            bulbFlicker = -1f;
            if (bulbR != null) bulbR.enabled = true;
            if (cleaner != null && !roll) cleaner.PuppetPlay("sit_bound", 0.1f);
        }

        // ================================================================ the footprints

        IEnumerator Footprints()
        {
            if (prints != null) prints.gameObject.SetActive(true);
            // H20 he turns: on the floor, from straight above, turning
            var floorAt = new Vector3(31.8f, 0f, 0.6f);
            // 2.5 m in 2.3 s (past the slumped man's feet, z 0.7 on): the walk at that pace, then a loose stand
            // looking down at the prints (not a fighter's guard)
            hero.body.Play("walk", 0.2f, true, 1.0f);
            var p0 = hero.transform.position;
            var atPrints = new Vector3(30.2f, 0f, 0.2f);
            hero.LookAtXZ(atPrints);
            // (under the ceiling, 3.2 up: from 4.4 it was above it, and the shot was eight seconds of the floor upstairs)
            yield return Move(4.6f, u => CineCam.OverheadRotation(floorAt, u, 2.75f, -20f, 24f, 76f),
                u =>
                {
                    hero.CinePose(Vector3.Lerp(p0, atPrints, WalkPace(u * 2f)));
                    if (u > 0.5f && u - StoryDt / 4.6f <= 0.5f) hero.body.Play(hero.body.Has("idle_loose") ? "idle_loose" : "idle", 0.3f);
                });
            Say("YOU", "...Small feet. She ran.", 2.6f);
            yield return Hold(2.4f, () => Cine(CineCam.OverheadRotation(floorAt, 1f, 2.75f, -20f, 24f, 76f)));
            // H21 out through the back door: the garden, the swing still moving; the camera pulls away from him.
            // Past Elena (her body along z 0.5-0.9) and through the middle of the doorway (|z| < 0.62; the open door's
            // leaf lies outside along z 0.62-0.87), over its step, at a walk's own pace (6.3 m in 2.6 s was a 2.4 m/s
            // skate at 0.8)
            swingFrom = Time.unscaledTime;
            Sound.Play(Sfx.SwingCreak, 0.7f, new Vector3(HomePlan.SwingX, 1f, HomePlan.SwingZ));
            Sound.Play(Sfx.Door, 0.5f, new Vector3(HomePlan.BackDoorX, 1f, 0f), 0.7f);
            hero.body.Play("walk", 0.2f, true, 1.3f);
            var w0 = hero.transform.position;
            var outside = new Vector3(36.4f, 0f, 0.4f);
            var swing = new Vector3(HomePlan.SwingX, 1.2f, HomePlan.SwingZ);
            yield return StrollPath(hero, hero.CinePose, new[] { new Vector3(HomePlan.BackDoorX - 0.4f, 0f, -0.1f), outside }, 1.6f, BackStepY, true,
                () => Cine(new CineCam.Shot(new Vector3(31.0f, 1.35f, -1.6f),
                                            Vector3.Lerp(HeroHead(), swing, Mathf.InverseLerp(w0.x, outside.x, hero.transform.position.x)), 40f)), 1);
            hero.body.Play(hero.body.Has("idle_loose") ? "idle_loose" : "idle", 0.3f);
            Sound.Play(Sfx.SwingCreak, 0.6f, new Vector3(HomePlan.SwingX, 1f, HomePlan.SwingZ));
            yield return Move(6.0f, u => CineCam.DronePullAway(hero.transform.position + Vector3.up * 1.0f, u, 2.2f, 13f, 0.6f, 7.5f, 42f));
            cardAt = Time.unscaledTime;
            cardLine = "They always come home.";
            cardTitle = "THE DAUGHTER";
            yield return RealWait(6.0f);
            CineOff();
            phase = Phase.End;
        }

        // ================================================================ on screen

        void HomeGUI(float w, float h)
        {
            // the rage: the edges of the frame go red
            if (hRage > 0.01f && phase == Phase.Home)
            {
                float a = hRage * (0.55f + 0.1f * Mathf.Sin(Time.unscaledTime * 3f));
                for (int i = 0; i < 6; i++)
                {
                    float k = (6 - i) / 6f, th = 10f + i * 9f;
                    var c = new Color(0.55f, 0.02f, 0.03f, a * 0.16f * k);
                    Fill(new Rect(0, 0, w, th), c); Fill(new Rect(0, h - th, w, th), c);
                    Fill(new Rect(0, 0, th, h), c); Fill(new Rect(w - th, 0, th, h), c);
                }
            }
            // the choke: the world narrowing
            if (hero != null && hero.IsGrabbed && cleanerStage >= 2 && cleanerStage < 5)
            {
                float k = Mathf.Clamp01(Mathf.Sin(Time.unscaledTime * 2f) * 0.2f + 0.6f);
                for (int i = 0; i < 8; i++)
                {
                    float th = w * 0.03f * (i + 1) * k;
                    var c = new Color(0f, 0f, 0f, 0.13f);
                    Fill(new Rect(0, 0, th, h), c); Fill(new Rect(w - th, 0, th, h), c);
                    Fill(new Rect(0, 0, w, th * 0.6f), c); Fill(new Rect(0, h - th * 0.6f, w, th * 0.6f), c);
                }
            }
            if (bulbFlicker >= 0f) Fill(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, bulbR != null && !bulbR.enabled ? 0.55f : 0f));
            // GO, leftwards (the rooms run right to left downstairs)
            if (phase == Phase.Home && hClear && hRoom < 2 && !hClimbing && Time.unscaledTime < hGoUntil)
            {
                float a = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 5f);
                prompt.normal.textColor = new Color(1f, 1f, 1f, a);
                GUI.Label(new Rect(70, h * 0.42f, 240, 40), "<  <   " + Spaced("GO"), prompt);
            }
            // the title over black
            if (homeTitleAt > 0f)
            {
                float t0 = Time.unscaledTime - homeTitleAt;
                float a = Mathf.Clamp01(t0 / 0.8f) * Mathf.Clamp01((3.6f - t0) / 0.8f);
                if (a > 0f)
                {
                    cap.alignment = TextAnchor.MiddleCenter;
                    cap.fontSize = 22;
                    cap.normal.textColor = new Color(1f, 1f, 1f, 0.8f * a);
                    GUI.Label(new Rect(0, h * 0.38f, w, 30), Spaced("CHAPTER 3"), cap);
                    int bs = big.fontSize;
                    big.fontSize = 84;
                    big.normal.textColor = new Color(1f, 1f, 1f, a);
                    GUI.Label(new Rect(0, h * 0.38f + 30, w, 96), Spaced("HOME"), big);
                    big.fontSize = bs;
                    Fill(new Rect(w * 0.5f - 90 * a, h * 0.38f + 128, 180 * a, 3), new Color(0.8f, 0.06f, 0.07f, a));
                    cap.alignment = TextAnchor.MiddleLeft;
                    cap.fontSize = 20;
                }
            }
            if (photoAt > 0f) PhotoGUI(w, h, Time.unscaledTime - photoAt);
            HomeV2GUI(w, h);
            if (mayaAt > 0f) MayaGUI(w, h, Time.unscaledTime - mayaAt);
            if (flashAt > 0f) ElenaFlashGUI(w, h, Time.unscaledTime - flashAt);
            // the Cleaner's health and his phase
            if (!LessonCard && cleaner != null && cleanerStage >= 1 && cleanerStage < 5 && cleaner.Alive)
            {
                float bw = Mathf.Min(520f, w - 80f), x = (w - bw) * 0.5f, y = 96f;           // below the pause and ? buttons (top centre)
                Fill(new Rect(x - 2, y - 2, bw + 4, 14), new Color(0f, 0f, 0f, 0.6f));
                Fill(new Rect(x, y, bw * cleaner.HealthFraction, 10), new Color(0.85f, 0.85f, 0.85f));
                foreach (float mk in new[] { 0.6f, 0.3f }) Fill(new Rect(x + bw * mk - 1, y - 3, 2, 16), new Color(0.8f, 0.06f, 0.07f));
                cap.alignment = TextAnchor.MiddleCenter;
                cap.normal.textColor = new Color(1f, 1f, 1f, 0.9f);
                string ph = cleanerStage >= 3 ? "III  ·  ANYTHING" : cleanerStage == 2 ? "II  ·  THE CHOKE" : "I  ·  THE KNIFE";
                GUI.Label(new Rect(x, y - 30, bw, 26), Spaced("THE CLEANER") + "     " + ph, cap);
                cap.alignment = TextAnchor.MiddleLeft;
            }
            PromptsGUI(w, h);
        }

        /// <summary>H5: the family photo, held up to the light; then its back, in her hand.</summary>
        void PhotoGUI(float w, float h, float t)
        {
            if (photoTex == null) photoTex = Resources.Load<Texture2D>("Story/Memories/maya_3");
            if (markerFont == null) markerFont = Resources.Load<Font>("Fonts/PermanentMarker-Regular");
            float a = Mathf.Clamp01(t / 0.5f);
            Fill(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.55f * a));
            float ph = Mathf.Min(h * 0.56f, 360f), pw = ph * 1.5f;
            var m0 = GUI.matrix;
            GUIUtility.RotateAroundPivot(-3f + 2f * Mathf.Clamp01(t / 4f), (Vector2)GUI.matrix.MultiplyPoint3x4(new Vector2(w * 0.5f, h * 0.46f)));
            var r = new Rect((w - pw) * 0.5f, h * 0.46f - ph * 0.5f, pw, ph);
            Fill(new Rect(r.x - 14, r.y - 14, r.width + 28, r.height + 46), new Color(0.92f, 0.91f, 0.88f, a));    // the white border
            if (photoTex != null)
            {
                var o = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.DrawTexture(r, photoTex, ScaleMode.ScaleAndCrop);
                GUI.color = o;
            }
            var style = new GUIStyle(sub) { font = markerFont != null ? markerFont : sub.font, fontSize = Mathf.RoundToInt(ph * 0.075f), alignment = TextAnchor.MiddleCenter };
            style.normal.textColor = new Color(0.12f, 0.12f, 0.14f, a * Mathf.Clamp01((t - PhotoWordsAt) / 0.8f));
            GUI.Label(new Rect(r.x, r.yMax + 2, r.width, 30), "Maya, 6 today.  Our whole world.  — E.", style);
            GUI.matrix = m0;
        }

        /// <summary>H6: Maya's memories, soft, pushing in, one dissolving into the next.</summary>
        void MayaGUI(float w, float h, float t)
        {
            int count = MayaDur.Length;
            if (mayaStills == null)
            {
                mayaStills = new Texture2D[count];
                for (int i = 0; i < count; i++) mayaStills[i] = Resources.Load<Texture2D>($"Story/Memories/maya_{i + 1}");
            }
            float a = Mathf.Clamp01(t / 0.8f) * Mathf.Clamp01((MayaSeconds - t) / 0.8f);
            Fill(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, a));
            float start = 0f;
            for (int i = 0; i < count; i++)
            {
                float per = MayaDur[i], lt = t - start;
                start += per;
                float ka = Mathf.Clamp01((lt + 0.6f) / 0.9f) * Mathf.Clamp01((per + 0.6f - lt) / 0.9f);
                if (ka <= 0f || mayaStills[i] == null) continue;
                float zoom = 1.04f + 0.08f * Mathf.Clamp01(lt / per);
                float iw = w * zoom, ih = iw * 9f / 16f;
                if (ih < h * zoom) { ih = h * zoom; iw = ih * 16f / 9f; }
                var o = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, ka * a);
                GUI.DrawTexture(new Rect((w - iw) * 0.5f, (h - ih) * 0.5f, iw, ih), mayaStills[i]);
                GUI.color = o;
            }
        }

        /// <summary>H10: how it happened. Hard cuts, shaking, the last one burning out to white.</summary>
        void ElenaFlashGUI(float w, float h, float t)
        {
            if (flashStills == null)
            {
                flashStills = new Texture2D[3];
                for (int i = 0; i < 3; i++) flashStills[i] = Resources.Load<Texture2D>($"Story/Flash/elena_{i + 1}");
            }
            float[] at = { 0f, 1.5f, 4.8f, 7.6f };
            Fill(new Rect(0, 0, w, h), Color.black);
            int idx = t < at[1] ? 0 : t < at[2] ? 1 : t < at[3] ? 2 : -1;
            if (idx >= 0 && flashStills[idx] != null)
            {
                bool cut = Mathf.Repeat(t * 7f, 1f) < 0.07f;                // the odd dropped frame
                if (!cut)
                {
                    float jx = (Mathf.PerlinNoise(t * 9f, 0.2f) - 0.5f) * 14f, jy = (Mathf.PerlinNoise(0.6f, t * 9f) - 0.5f) * 10f;
                    float iw = w * 1.06f, ih = iw * 9f / 16f;
                    if (ih < h * 1.06f) { ih = h * 1.06f; iw = ih * 16f / 9f; }
                    GUI.DrawTexture(new Rect((w - iw) * 0.5f + jx, (h - ih) * 0.5f + jy, iw, ih), flashStills[idx]);
                }
            }
            if (t > at[3]) Fill(new Rect(0, 0, w, h), new Color(1f, 1f, 1f, Mathf.Clamp01(1f - (t - at[3]) / 0.45f)));
        }
    }
}
