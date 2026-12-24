using System.Collections;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>THE ESCAPE (chapter 1, between the breach and the fight). The shutter is up and
    /// three men walk in. He does not know them, does not know he can fight: he backs off, turns
    /// and runs. The heavy chain lying across the floor takes his foot and he goes down full
    /// length into the puddle, in slow motion. On the ground, ears ringing, he hears them coming,
    /// laughing. Lightning: in the flash, a glint on the floor ahead: a katana, lying in the water. He
    /// drags himself to it and his fingers close on the hilt, and the past breaks in: four and a half
    /// seconds of fights he does not remember, in black and white, the world and the men as the fight
    /// mode draws them, cut in a frame at a time (rooftops, corridors, rain, glass, a white moon) over a
    /// racing heart. Thunder, then silence. He gets up with the blade into a swordsman's guard, turns to
    /// face them, and they stop. "My hands remember."
    /// THE DISARM (EscapeDisarm): the nearest of them doesn't step back. A laugh; he walks in on him,
    /// sure, and explodes into a spinning kick that sweeps through his hands: the frame freezes on it,
    /// the katana spins away end over end in slow motion (the camera with it), clangs down and slides
    /// off into the dark, out of reach. He shakes the sting out of his hand. "No toys." The three close
    /// in: the fight, bare-handed, and the training ground (StoryTraining).
    ///
    /// Runs once; a retry after a defeat starts at the door, bare-handed.</summary>
    public partial class StoryIntro
    {
        public static bool EscapeSeen;

        float e, prevE;                       // the escape clock (real seconds)
        float tripAt = -1f, impactAt = -1f;   // escape-clock times of the trip and of hitting the floor
        float runX, tripX, landX, crawlFrom, crawlTo;
        Transform chain, floorKnife, knifeGlint;
        // the katana in the water (where the set's knife lay: floorKnife is its mark), the one in the air, who kicks it
        Transform floorKatana, flyingKatana;
        Vector3 katanaHilt;                   // where it lies: its mount (the hilt, where his hand closes)
        Quaternion katanaRest;
        Enemy disarmer;
        bool disarmOn, disarmDone, disarmCam;
        /// <summary>His root to the sword's mount (his right wrist) at the grip, reach_grab's frame 14, metres; and how
        /// far to his right it is (+z, facing -x): where the hilt lies, and where the crawl stops.</summary>
        const float GripReach = 0.795f, GripDepth = 0.2f;
        /// <summary>reach_grab's grip frame (30 fps), and the frames before it in which his hand closes on the hilt and
        /// it comes up off the floor into his fist.</summary>
        const float GripAt = 14f / 30f, GripClose = 4f / 30f;
        /// <summary>The crawl clip's pull (two to its loop at 0.95), and how far each one carries him (the clip's own
        /// planted forearms): the crawl's length, landing to grip.</summary>
        const float PullT = 0.56f, CrawlLen = 0.25f * (D_Reach - D_Crawl) / PullT;
        /// <summary>The trip: his toe hooks the chain this far ahead of his root, on the run's frame 7 (the right foot
        /// reaching forward: trip's first frame), as a part of the run's cycle.</summary>
        const float TripToe = 0.44f, TripRunPhase = 7f / 16f, RunRate = 1.35f;
        Transform[] links;
        Vector3[] linkBase;
        Vector3[] menFrom = new Vector3[3];
        float[] menStop = new float[3];
        Texture2D[] flashTex;
        int[] flashOrder;
        string heroAnim = "";

        // after the fall, on the ground (D = seconds since he hit the floor)
        const float D_Glint = 1.9f, D_Crawl = 3.4f, D_Reach = 5.6f, D_Grip = D_Reach + GripAt, D_Flash = 7.0f, D_FlashLen = 4.95f,
                    D_Rise = D_Flash + D_FlashLen, D_Turn = D_Rise + 1.55f,
                    D_Disarm = D_Turn + 2.1f;          // the nearest of them walks in on him (EscapeDisarm); then the fight
        const float TripSlow = 0.45f, TripFall = 0.89f, TripSlide = 1.25f;

        // the montage: (seconds, what): 0 white, -1 black, -2 a cut back to him (the real world), 1..8 a memory
        static readonly float[] CutLen = { 0.08f, 0.5f, 0.05f, 0.22f, 0.42f, 0.06f, 0.38f, 0.3f, 0.05f, 0.18f, 0.3f, 0.26f, 0.06f, 0.24f, 0.5f, 0.12f, 0.13f, 0.11f, 0.1f, 0.1f, 0.09f, 0.3f, 0.4f };
        static readonly int[] CutKind = { 0, 1, -1, -2, 2, 0, 3, 4, -1, -2, 5, 6, 0, 7, 8, -2, 2, 1, 6, 3, 7, 0, -1 };
        static readonly float[] Beats = { 0f, 0.55f, 1.05f, 1.5f, 1.9f, 2.25f, 2.55f, 2.82f, 3.07f, 3.3f, 3.5f, 3.68f, 3.85f, 4.0f, 4.14f, 4.27f };

        void FindEscapeProps()
        {
            chain = Find("Chain");
            floorKnife = Find("FloorKnife");
            knifeGlint = Find("KnifeGlint");
            if (chain != null)
            {
                links = new Transform[chain.childCount];
                linkBase = new Vector3[chain.childCount];
                for (int i = 0; i < links.Length; i++) { links[i] = chain.GetChild(i); linkBase[i] = links[i].localPosition; }
            }
            flashTex = new Texture2D[9];
            for (int i = 1; i <= 8; i++) flashTex[i] = Resources.Load<Texture2D>("Story/Flash/flash_" + i);
            // the story's blade is a katana, lying in the water from the start (where the set's knife lay)
            if (chapter == 1 && !FightMode.Active && !EscapeSeen && floorKnife != null && hero != null) BuildFloorKatana();
            else if (chapter == 1 && !FightMode.Active && EscapeSeen && floorKnife != null) floorKnife.gameObject.SetActive(false);
        }

        bool CanEscape => !EscapeSeen && chain != null && floorKnife != null;
        bool AtE(float time) { nextE = NextBeat(e, time, nextE); return prevE < time && e >= time; }
        bool AtD(float d) { if (impactAt >= 0f) nextE = NextBeat(e, impactAt + d, nextE); return impactAt >= 0f && prevE - impactAt < d && e - impactAt >= d; }
        float D => impactAt >= 0f ? e - impactAt : -1f;

        void HeroAnim(string clip, float fade, float speed = 1f, bool restart = true)
        {
            if (heroAnim == clip && !restart) return;
            heroAnim = clip;
            if (hero.body.Has(clip)) hero.body.Play(clip, fade, true, speed);
        }

        void BeginEscape()
        {
            phase = Phase.Escape;
            e = prevE = 0f;
            tripAt = impactAt = -1f;
            disarmOn = disarmDone = disarmCam = false;
            disarmer = null;
            BuildFloorKatana();
            hero.CinePuppet();
            runX = hero.transform.position.x;
            tripX = chain.position.x + TripToe;
            // a new order of memories every time (the quiet one stays where it is)
            var r = new System.Random(System.Environment.TickCount);
            flashOrder = new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8 };
            for (int i = 7; i > 1; i--) { int j = r.Next(1, i + 1); (flashOrder[i], flashOrder[j]) = (flashOrder[j], flashOrder[i]); }
            for (int i = 0; i < men.Length; i++)
                if (men[i] != null)
                {
                    men[i].Puppet();
                    men[i].SetFacing(-1);
                    menFrom[i] = men[i].transform.position;
                    men[i].PuppetPlay("walk", 0.2f, 0.9f);
                }
            HeroAnim("idle_loose", 0.2f);
        }

        void UpdateEscape()
        {
            float dt = StoryDt;
            var hp = hero.transform.position;
            float y = home.y;

            // ---------------------------------------------------------------- he runs
            if (tripAt < 0f)
            {
                if (e < 0.8f)
                {
                    // frozen where he stands: he does not want this (he used to drift back 0.5 m here with
                    // his feet planted in a standing clip: a slide, not a step)
                    hero.SetFacing(1);
                    if (AtE(0.4f)) { Say("YOU", "...No.", 0.9f); Sound.Play(Sfx.Breath, 0.8f); }
                }
                else
                {
                    if (AtE(0.8f))
                    {
                        hero.SetFacing(-1);
                        HeroAnim("run", 0.1f, RunRate);
                        Sound.Play(Sfx.Cloth, 0.8f);
                        Sound.Play(Sfx.HeroEffort, 0.6f, null, 1.1f);
                        // their stride at their pace (the run clip covers 4 m/s; they come at 1.9-2.5): no skating
                        foreach (var m0 in men) if (m0 != null) m0.PuppetPlay("run", 0.15f, 0.6f);
                    }
                    if (AtE(1.35f)) Say("THUG", "Get him!", 1.1f);
                    float v = Mathf.Lerp(1.5f, 5.2f, Ease(0.8f, 1.2f, e));
                    runX -= v * dt;
                    if (Time.unscaledTime > footAt) { footAt = Time.unscaledTime + 0.27f; Sound.Play(Sfx.Footstep, 0.9f, hp, 1.05f); }
                    if (AtE(1.3f)) Sound.Play(Sfx.Breath, 0.9f, null, 1.15f);
                    // his stride timed so the right foot is reaching forward as the toe meets the chain (trip's first
                    // frame is the run's frame 7): the cycle eased a little quicker or slower, never by more than a quarter
                    var run = hero.body.Current;
                    if (run != null && run.name == "run" && v > 1f)
                    {
                        float cyc = RunRate / run.Length;                                   // strides a second
                        float left = Mathf.Max(0f, runX - tripX) / v;                       // seconds to the chain
                        float err = Mathf.Repeat(TripRunPhase - (hero.body.Time / run.Length + left * cyc) + 0.5f, 1f) - 0.5f;
                        hero.body.SetSpeed(RunRate * (1f + (left > 0.04f ? Mathf.Clamp(err / (left * cyc), -0.25f, 0.25f) : 0f)));
                    }
                    if (runX <= tripX) { runX = tripX; tripAt = e; Trip(); }              // (on the mark: the crawl's length hangs on it)
                }
                hero.CinePose(new Vector3(runX, y, 0f));
                MoveMen(dt, e < 0.8f ? 0.9f : 2.5f, hp.x + 2.2f);
                if (cam != null)
                {
                    if (e < 0.8f) cam.Scripted(hp + new Vector3(-1.6f, 1.0f, -2.6f) + Sway(0.03f, 0.6f, 11f), hp + new Vector3(1.4f, 1.0f, 0.6f), 1f, 40f);
                    else cam.Scripted(new Vector3(hp.x - 1.4f, 0.95f, -3.3f) + Sway(0.06f, 1.4f, 12f), new Vector3(hp.x - 0.4f, 0.9f, 0f), 1f, 44f);
                }
                return;
            }

            // ---------------------------------------------------------------- he goes down
            if (impactAt < 0f)
            {
                float k = Mathf.Clamp01((e - tripAt) / TripFall);
                float slide = 1f - (1f - k) * (1f - k);
                hero.CinePose(new Vector3(tripX - TripSlide * slide, y, 0f));
                ShakeChain(e - tripAt);
                MoveMen(dt, 2.2f, hp.x + 2.6f);
                if (cam != null) cam.Scripted(new Vector3(tripX - 2.7f, 0.24f, -1.3f), new Vector3(tripX - 0.9f, 0.35f, 0.05f), 1f, 40f);
                if (k >= 1f) { impactAt = e; Impact(); }
                return;
            }

            float d = D;
            ShakeChain(e - tripAt);
            var head = HeadC();
            landX = tripX - TripSlide;

            if (AtD(0.8f)) HeroAnim("prone", 0.4f);
            if (AtD(0.1f)) Sound.Play(Sfx.Tinnitus, 0.55f);
            if (AtD(0.5f)) Lightning(0.25f, 0.45f, 0.7f);
            if (AtD(0.6f)) Sound.Play(Sfx.Heartbeat, 0.7f);
            if (AtD(1.2f)) Sound.Play(Sfx.BruteLaugh, 0.55f, men[0] != null ? men[0].transform.position : hp, 0.92f);
            if (AtD(1.4f)) Sound.Play(Sfx.Heartbeat, 0.8f);
            if (d < D_Glint) StoryCameraFX.Set(Mathf.Lerp(0.6f, 0f, d / D_Glint), 0f);

            // the flash: his knife, there on the floor
            if (AtD(D_Glint))
            {
                Lightning(1f, 0.9f, 0.25f);
                Sound.Play(Sfx.Glint, 1f);
                Sound.Play(Sfx.Heartbeat, 1f);
            }
            if (knifeGlint != null)
            {
                float g = d >= D_Glint && d < D_Grip ? Mathf.Exp(-(d - D_Glint) * 2.2f) + 0.15f * Mathf.Max(0f, Mathf.Sin(d * 3f)) : 0f;
                var gr = knifeGlint.GetComponent<Renderer>();
                if (gr != null) gr.enabled = g > 0.02f;
                knifeGlint.localScale = Vector3.one * (0.12f + 0.5f * g);
                if (cam != null) knifeGlint.rotation = Quaternion.LookRotation(knifeGlint.position - cam.transform.position);
            }

            // the crawl: on his forearms through the water, pull by pull
            if (AtD(D_Crawl))
            {
                HeroAnim("crawl", 0.25f, 0.95f);
                crawlFrom = hero.transform.position.x;
                crawlTo = katanaHilt.x + GripReach;             // his hand on the hilt at the grip
            }
            if (d >= D_Crawl && d < D_Reach)
            {
                float u = Mathf.InverseLerp(D_Crawl, D_Reach, d);
                float pulls = (D_Reach - D_Crawl) / PullT, w = 2f * Mathf.PI * pulls;
                float p = (u - Mathf.Sin(w * u) / w) / (1f - Mathf.Sin(w) / w);              // surging pull by pull; on the mark at the end
                hero.CinePose(new Vector3(Mathf.Lerp(crawlFrom, crawlTo, p), y, 0f));
                float ph = Mathf.Repeat((d - D_Crawl) / PullT, 1f), pph = Mathf.Repeat((prevE - impactAt - D_Crawl) / PullT, 1f);
                if (ph < pph) { Sound.Play(Sfx.Crawl, 0.9f, hp); if (Random.value < 0.5f) Sound.Play(Sfx.HeroEffort, 0.35f, null, 0.8f); }
            }
            if (AtD(D_Crawl + 0.4f)) Say("THUG", "Look at him. Crawling.", 1.6f);
            if (AtD(D_Crawl + 1.2f)) Sound.Play(Sfx.Breath, 0.8f, null, 0.95f);

            // the hand closes on it: in the last frames before the grip the hilt comes up off the floor into the fist
            // (to where the sword sits in his hand, so the swap at the grip doesn't show)
            if (AtD(D_Reach)) HeroAnim("reach_grab", 0.12f);
            if (floorKatana != null && floorKatana.gameObject.activeSelf && hero.sword != null && d >= D_Grip - GripClose && d < D_Grip)
            {
                float w = Ease(D_Grip - GripClose, D_Grip, d);
                var mount = hero.sword.transform;                                   // (hidden, but riding his hand)
                floorKatana.SetPositionAndRotation(Vector3.Lerp(katanaHilt, mount.position, w), Quaternion.Slerp(katanaRest, mount.rotation, w));
                floorKatana.localScale = Vector3.Lerp(Vector3.one * 0.8f, mount.lossyScale, w);
            }
            if (AtD(D_Grip))
            {
                Sound.Play(Sfx.KnifeGrab, 1f);
                Sound.Play(Sfx.SwordSwing, 0.35f, hp, 1.5f);                      // the steel lifting off the floor
                if (floorKatana != null) floorKatana.gameObject.SetActive(false);
                hero.CineArm(FightStyle.Sword, 999);                               // in his hand (the grip plays on)
                Buzz();
            }
            // the grip played out (its last frame is the prone hold's first): down with it, held
            if (d >= D_Grip && d < D_Rise && heroAnim == "reach_grab" && (hero.body.Finished || hero.body.CurrentName != "reach_grab"))
                HeroAnim(hero.body.Has("prone_katana") ? "prone_katana" : "prone_knife", 0.05f);
            if (AtD(D_Grip + 0.6f)) { Sound.Play(Sfx.Heartbeat, 1f); Sound.Play(Sfx.Whispers, 0.7f); }

            // the past, cut in (drawn in OnGUI); the sound of it here
            if (d >= D_Flash && d < D_Flash + D_FlashLen) FlashSounds(d - D_Flash, prevE - impactAt - D_Flash);

            // up, with the blade, into a swordsman's guard; he turns to face them
            if (AtD(D_Rise))
            {
                HeroAnim(hero.body.Has("rise_katana") ? "rise_katana" : "rise_knife", 0.1f, 0.85f);
                Sound.Play(Sfx.Cloth, 0.9f);
                Sound.Play(Sfx.HeroEffort, 0.7f, null, 0.75f);
                Sound.Play(Sfx.Drone, 0.9f);
                foreach (var m0 in men) if (m0 != null) m0.PuppetPlay("idle", 0.3f);
            }
            if (AtD(D_Rise + 0.5f)) { Lightning(1f, 1f, 0.05f); Sound.Play(Sfx.CineHit, 0.7f); if (cam != null) cam.Shake(0.12f, 0.3f); }
            if (d >= D_Rise && heroAnim != "katana_guard" && !disarmOn && hero.body.Finished && hero.body.Has("katana_guard"))
                HeroAnim("katana_guard", 0.2f);                                  // the rise ends in the guard: held there
            if (AtD(D_Turn)) { hero.SetFacing(1); Sound.Play(Sfx.Cloth, 0.7f, null, 1.2f); }
            if (AtD(D_Turn + 0.35f)) Say("YOU", "...My hands remember.", 2.2f);
            if (AtD(D_Turn + 0.9f)) Sound.Play(Sfx.Riser, 0.5f);

            // the men: walk up, stop short of him, and step back when he stands
            if (d < D_Rise) MoveMen(dt, 1.0f, landX + 1.4f);
            else
            {
                float back = Ease(D_Rise + 0.5f, D_Rise + 1.4f, d) * 0.35f;
                // the step back is a real one (backing off behind the guard), not a slide in the guard
                if (AtD(D_Rise + 0.5f)) foreach (var m0 in men) if (m0 != null) m0.PuppetPlay("retreat", 0.2f, 0.8f);
                if (AtD(D_Rise + 1.4f)) foreach (var m0 in men) if (m0 != null) m0.PuppetPlay("idle", 0.3f);
                for (int i = 0; i < men.Length; i++)
                    if (men[i] != null && !(disarmOn && men[i] == disarmer))       // (the one walking in is the disarm's)
                    {
                        var p = men[i].transform.position;
                        if (AtD(D_Rise + 0.5f)) menStop[i] = p.x;
                        if (d >= D_Rise + 0.5f) men[i].PuppetPose(new Vector3(menStop[i] + back - escCloseIn, p.y, Mathf.MoveTowards(p.z, 0f, dt * 0.5f)));
                    }
            }

            // the nearest of them doesn't step back: the disarm (its own clock: the kick and the katana's flight
            // run in game time, slowed); when it's done, the fight
            if (disarmDone)
            {
                EscapeSeen = true;
                StoryCameraFX.Set(0f, 0f);
                BeginTraining();                              // INSTINCT: the training ground (StoryTraining)
                return;
            }
            EscapeCamera(d, head, hp);
            if (AtD(D_Disarm) && !disarmOn) StartCoroutine(EscapeDisarm());
            barsPx = Mathf.MoveTowards(barsPx, 70f, dt * 120f);
        }

        // ---------------------------------------------------------------- the katana in the water

        /// <summary>The katana, lying in the water by the set's knife (its mark): flat on the floor, the hilt towards
        /// him, the blade pointing away, the size it is in his hand; the glint on its blade by the guard. Its hilt lies
        /// where his right hand closes at the grip: from where the trip puts him down (his toe at the chain, TripToe
        /// ahead of his root, then TripSlide on), the crawl's length on, then GripReach ahead of his root and GripDepth
        /// to his right, so his forearms stay planted through every pull and the hand lands on it.</summary>
        void BuildFloorKatana()
        {
            if (floorKatana != null || floorKnife == null) return;
            var at = floorKnife.TransformPoint(new Vector3(0f, 0f, -0.07f));          // the knife's handle (no chain: the hilt here)
            at = chain != null ? new Vector3(chain.position.x + TripToe - TripSlide - CrawlLen - GripReach, at.y, GripDepth) : new Vector3(at.x, at.y, 0f);
            float fy = Fighter.GroundY(new Vector3(at.x, at.y + 0.4f, 0f), 0.6f);
            var go = new GameObject("FloorKatana");
            go.transform.position = new Vector3(at.x, fy + 0.02f, at.z);
            // the blade along the floor, pointing away from him (he comes from +x), its broad side down
            go.transform.rotation = Quaternion.LookRotation(Vector3.left, Vector3.forward);
            go.transform.localScale = Vector3.one * 0.8f;
            FighterFactory.Model(go.transform, FightStyle.Sword, hero.weaponMaterial);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            floorKatana = go.transform;
            katanaHilt = go.transform.position;
            katanaRest = go.transform.rotation;
            floorKnife.gameObject.SetActive(false);
            if (knifeGlint != null) knifeGlint.position = go.transform.TransformPoint(new Vector3(0f, 0f, 0.3f)) + Vector3.up * 0.03f;
        }

        /// <summary>A katana on its own (the one knocked out of his hands): pivoted at its middle, so it spins end
        /// over end about it.</summary>
        Transform FlyingKatana(Vector3 at)
        {
            var go = new GameObject("FlyingKatana");
            go.transform.position = at;
            go.transform.localScale = Vector3.one * 0.8f;
            var holder = new GameObject("Holder").transform;
            holder.SetParent(go.transform, false);
            holder.localPosition = new Vector3(0f, 0f, -0.44f);                      // the model's middle on the pivot
            FighterFactory.Model(holder, FightStyle.Sword, hero.weaponMaterial);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        /// <summary>In the side plane, turned `spin` degrees: at 0 (and 180) it lies flat along the floor.</summary>
        static void PoseKatana(Transform k, Vector3 at, float spin)
        {
            if (k == null) return;
            k.position = at;
            k.rotation = Quaternion.AngleAxis(spin, Vector3.forward) * Quaternion.LookRotation(Vector3.left, Vector3.forward);
        }

        // ---------------------------------------------------------------- the disarm

        Vector3 disPos, disLook;
        float disFov = 40f, escCloseIn;

        void DisarmShot(Vector3 pos, Vector3 look, float fov)
        {
            disPos = pos; disLook = look; disFov = fov;
            if (cam == null) return;
            cam.ScriptRoll = 0f;
            cam.Scripted(pos, look, 1f, fov);
        }

        void DisarmEnd()
        {
            if (TimeController.Instance != null) TimeController.Instance.Clear();
            disarmCam = false;
            disarmDone = true;
        }

        /// <summary>He stands with the blade up and they stop; the nearest of them doesn't. A laugh, a sure walk in on
        /// him, then an explosive spinning kick through his hands: the frame freezes on it, the katana tears away and
        /// spins end over end in slow motion (the camera with it), clangs down on the wet floor and slides off into
        /// the dark, out of reach. He shakes the sting out of his hand. "No toys." The three close in: the fight.</summary>
        IEnumerator EscapeDisarm()
        {
            disarmOn = true;
            escCloseIn = 0f;
            var tc = TimeController.Instance;
            var fx = InkFx.Instance;
            var hp = hero.transform.position;
            Enemy a = null;
            float best = float.MaxValue;
            foreach (var m in men)
                if (m != null && m.Alive) { float dd = Mathf.Abs(m.transform.position.x - hp.x); if (dd < best) { best = dd; a = m; } }
            if (a == null) { DisarmEnd(); yield break; }
            disarmer = a;
            int side = a.transform.position.x >= hp.x ? 1 : -1;                     // where he stands, from the hero
            hero.SetFacing(side);
            a.SetFacing(-side);
            // his own kick (disarm_kick: a spinning hook kick that carries him in, made to land on the sword hand of a
            // man in katana_guard) from where he stands; else a roundhouse, slid in to land
            bool own = a.body.Has("disarm_kick");
            string kick = own ? "disarm_kick" : "mawashi_geri";
            var ke = a.body.moves != null ? a.body.moves.Get(kick) : null;
            float reach = ke != null && ke.reach > 0.05f ? ke.reach : 0.95f;
            // root to root at the hit, his heel on the hand: the hand's own distance in front of the hero, then the
            // rest of it his leg's (a bigger man's leg reaches further)
            var hand = hero.body.Bone("hand.R");
            float fist = hand != null ? Mathf.Clamp((hand.position.x - hp.x) * side, 0f, reach) : 0.35f;
            float kickX = hp.x + side * (fist + a.transform.localScale.x * (reach - fist));
            float ay = a.transform.position.y;
            disarmCam = true;

            // 1. a laugh; he walks in on him, slow and sure, to kicking distance (the stand-in: a stride short of it)
            Sound.Play(Sfx.BruteLaugh, 0.75f, a.Chest, 0.95f);
            float x0 = a.transform.position.x, stopX = kickX + side * (own ? 0f : 0.45f);
            const float pace = 0.85f;                                                   // m/s
            bool walks = (x0 - stopX) * side > 0.05f;
            float tw = walks ? Mathf.Abs(stopX - x0) / pace : 0f;
            if (walks) a.PuppetPlay("walk", 0.2f, pace / Fighter.SceneWalkPace);        // ("walk" covers SceneWalkPace m/s at 1)
            for (float t = 0f; t < Mathf.Max(0.8f, tw + 0.25f);)
            {
                t += Time.deltaTime;
                if (a == null) { DisarmEnd(); yield break; }
                if (walks)
                {
                    a.PuppetPose(new Vector3(Mathf.MoveTowards(x0, stopX, pace * t), ay, Mathf.MoveTowards(a.transform.position.z, 0f, Time.deltaTime)));
                    if (t >= tw && a.body.CurrentName != "idle") a.PuppetPlay("idle", 0.2f);
                }
                // low over his shoulder: the man coming, the other two beyond him
                var hp1 = hero.transform.position;
                DisarmShot(hp1 + new Vector3(-side * 1.3f, 1.1f, -1.5f), a.Chest + Vector3.up * 0.15f, 38f);
                yield return null;
            }

            // 2. the kick, in slow motion: he explodes in, spinning, the heel sweeping through the hands. The hero's side
            //    of it (disarmed) starts a frame before the heel lands: its own hit is on its frame 1
            if (tc != null) tc.SlowMo(0.45f, 1.2f, 0.06f, 0.2f);
            Sound.Play(Sfx.WhooshBig, 1f, a.Chest, 0.9f);
            Sound.Play(Sfx.EnemyEffort, 1f, a.Chest);
            a.PuppetPlay(kick, own ? 0.08f : 0.04f);                                     // (idle's first frame is the kick's)
            var ent = a.body.Current;
            float hitT = ent != null && ent.hitTime > 0f ? ent.hitTime : 0.3f;
            float ax0 = a.transform.position.x;
            string reel = hero.body.Has("disarmed") ? "disarmed" : "stumble_back";
            bool reeling = false;
            while (a != null && a.body.Time < hitT)
            {
                if (!own)
                {
                    float k = Mathf.Clamp01(a.body.Time / hitT);
                    a.PuppetPose(new Vector3(Mathf.Lerp(ax0, kickX, k * k * (3f - 2f * k)), ay, 0f));
                }
                if (!reeling && reel == "disarmed" && a.body.Time >= hitT - 1f / 30f) { reeling = true; HeroAnim(reel, 0.05f); }
                float mid = (hero.transform.position.x + a.transform.position.x) * 0.5f;
                DisarmShot(new Vector3(mid, 0.95f, -3.0f), new Vector3(mid, 1.0f, 0f), 36f);
                yield return null;
            }
            if (a == null) { DisarmEnd(); yield break; }
            if (!reeling) HeroAnim(reel, 0.03f);
            var reelEntry = hero.body.Current;

            // 3. it lands: the frame freezes on it, the katana torn out of his hands (from right where it was in them)
            var from = hand != null ? hand.position : hero.Chest;
            var held = hero.sword != null ? hero.sword.transform : null;
            var pos = held != null ? held.TransformPoint(new Vector3(0f, 0f, 0.44f)) : from;           // its middle
            var bd = held != null ? held.forward : new Vector3(side, 0.6f, 0f);
            float spin = Mathf.Atan2(-bd.y, -bd.x) * Mathf.Rad2Deg;                    // its line in the side plane
            float kScale = held != null ? held.lossyScale.x : 0.8f;
            if (tc != null) { tc.Clear(); tc.HitStop(14); }
            if (fx != null) fx.ImpactFlash(0.08f);
            StreakFx.Sparks(from, new Vector3(-side, 0.7f, 0f), 20, 9f);
            StreakFx.Slash(from, new Vector3(-side, 0.25f, 0f), 2.6f, 0.06f, 0.3f);
            Sound.Play(Sfx.Kick, 1f, from, 0.9f);
            Sound.Play(Sfx.SwordClash, 1.1f, from, 0.85f);
            Sound.Play(Sfx.HeroHurt, 0.7f, from);
            Sound.Play(Sfx.CineMassive, 0.8f);
            if (cam != null) cam.Shake(0.22f, 0.25f);
            Haptics.Vibrate();
            hero.CineArm(FightStyle.Fists);                                           // out of his hands (his reel plays on)
            flyingKatana = FlyingKatana(pos);
            flyingKatana.localScale = Vector3.one * kScale;
            PoseKatana(flyingKatana, pos, spin);
            float freezeEnd = Time.unscaledTime + 14f / 60f;
            var fp0 = disPos;
            while (Time.unscaledTime < freezeEnd)
            {
                float u = 1f - (freezeEnd - Time.unscaledTime) / (14f / 60f);
                DisarmShot(Vector3.Lerp(fp0, disLook, 0.14f * u), disLook, disFov);   // a push in on the frozen frame
                yield return null;
            }

            // 4. the katana: end over end through the air in slow motion, the camera with it; it clangs down on the
            //    wet floor, sparks, and slides on into the dark at the back, out of reach. Meanwhile each man's clip
            //    plays out and he's put where it left him (its end shift), straight on into idle (its first frame)
            if (tc != null) tc.SlowMo(0.32f, 1.6f, 0.02f, 0.5f);
            var v = new Vector3(-side * 3.4f, 3.6f, 0.9f);
            float spinV = -side * 1100f, slideV = 0f;
            bool landed = false, reelDone = false, kickDone = false;
            float lo = hero.arenaMinX + 0.25f, hi = hero.arenaMaxX - 0.25f;
            for (float t = 0f; t < 4f;)
            {
                float dt = Time.deltaTime;
                t += dt;
                if (!landed)
                {
                    v.y -= 14f * dt;
                    pos += v * dt;
                    spin += spinV * dt;
                    if (pos.x < lo || pos.x > hi) { pos.x = Mathf.Clamp(pos.x, lo, hi); v.x = -v.x * 0.25f; Sound.Play(Sfx.MetalClang, 0.5f, pos, 1.2f); }
                    float gy = Fighter.GroundY(new Vector3(pos.x, hp.y + 0.6f, 0f), 0.6f);
                    if (pos.y <= gy + 0.03f && v.y < 0f)
                    {
                        landed = true;
                        pos.y = gy + 0.02f;
                        slideV = Mathf.Abs(v.x) * 0.45f;
                        Sound.Play(Sfx.MetalClang, 1f, pos, 1.05f);
                        Sound.Play(Sfx.SwordClash, 0.5f, pos, 1.35f);
                        StreakFx.Sparks(pos, new Vector3(-side, 0.4f, 0f), 12, 6f);
                        if (fx != null) fx.Splash(pos, Vector3.up, 10, new Color(0.55f, 0.62f, 0.76f));
                        if (cam != null) cam.Shake(0.06f, 0.15f);
                    }
                }
                else
                {
                    // sliding on the wet floor, settling flat, to rest
                    slideV = Mathf.MoveTowards(slideV, 0f, 5.5f * dt);
                    pos += new Vector3(-side * slideV * dt, 0f, slideV * 0.3f * dt);
                    pos.x = Mathf.Clamp(pos.x, lo, hi);
                    spin = Mathf.MoveTowardsAngle(spin, Mathf.Round(spin / 180f) * 180f, 900f * dt);
                }
                PoseKatana(flyingKatana, pos, spin);
                DisarmSettle(a, ent, reelEntry, ref kickDone, ref reelDone);
                if (!landed) DisarmShot(pos + new Vector3(side * 0.9f, -0.25f, -2.1f), pos, 40f);
                else DisarmShot(pos + new Vector3(side * 0.9f, 0.62f, -1.35f), pos + new Vector3(-side * 0.1f, 0.05f, 0f), 40f);
                if (landed && slideV <= 0.001f && Mathf.Abs(Mathf.DeltaAngle(spin, Mathf.Round(spin / 180f) * 180f)) < 0.5f)
                {
                    Sound.Play(Sfx.MetalClang, 0.4f, pos, 1.3f);
                    break;
                }
                yield return null;
            }
            // (the katana at rest before either of them is done: the shot held on it until they are)
            for (float t = 0f; (!reelDone || !kickDone) && t < 2.5f;)
            {
                t += Time.unscaledDeltaTime;
                DisarmSettle(a, ent, reelEntry, ref kickDone, ref reelDone);
                DisarmShot(disPos, disLook, disFov);
                yield return null;
            }
            if (a == null) { DisarmEnd(); yield break; }
            if (!kickDone) { kickDone = true; a.PuppetPlay("idle", 0.25f); }
            if (!reelDone) { reelDone = true; HeroAnim("idle", 0.25f); }

            // 5. him, empty-handed, the sting in his hand; then the three, closing in
            Say("THUG", "No toys.", 1.4f, HeadOf(a));
            for (float t = 0f; t < 1.2f;)
            {
                t += StoryDt;
                var h = hero.transform.position;
                DisarmShot(h + new Vector3(side * 1.3f, 0.8f, -1.6f), h + new Vector3(0f, 1.0f, 0f), 36f);
                yield return null;
            }
            if (cam != null) cam.Shake(0.05f, 0.4f);
            Sound.Play(Sfx.Riser, 0.6f);
            foreach (var m0 in men) if (m0 != null && m0 != a) m0.PuppetPlay("walk", 0.2f, 0.5f / Fighter.SceneWalkPace);
            for (float t = 0f; t < 1.4f;)
            {
                t += StoryDt;
                escCloseIn = Mathf.Lerp(0f, 0.5f, Mathf.Clamp01(t / 1.0f));            // the other two step in
                if (t > 1.0f) foreach (var m0 in men) if (m0 != null && m0 != a && m0.body.CurrentName == "walk") m0.PuppetPlay("idle", 0.2f);
                var h = hero.transform.position;
                DisarmShot(new Vector3(h.x - side * 2.4f, 0.55f, -3.6f), new Vector3(h.x + side * 1.6f, 1.0f, 0f), 44f);
                yield return null;
            }
            DisarmEnd();
        }

        /// <summary>Each man's clip played out: put him where it left him (its end shift, along his own forward) and on
        /// into idle. The two clips made for this end on idle's first frame, there, so that change is a cut (a blend
        /// would show the old last frame at the new root: a jump of the shift and a slide back); the stand-ins blend.</summary>
        void DisarmSettle(Enemy a, MoveSet.Entry kickE, MoveSet.Entry reelE, ref bool kickDone, ref bool reelDone)
        {
            if (!kickDone && a != null && kickE != null && a.body.Current == kickE && a.body.Finished)
            {
                kickDone = true;
                bool shifts = Mathf.Abs(kickE.endShift) > 0.001f;
                if (shifts) { var p = a.transform.position; a.PuppetPose(new Vector3(p.x + a.Facing * kickE.endShift, p.y, p.z)); }
                if (shifts && a.body.Has("idle")) a.body.Play("idle", 0f, true, 1f, true);
                else a.PuppetPlay("idle", 0.25f);
            }
            if (!reelDone && reelE != null && hero.body.Current == reelE && hero.body.Finished)
            {
                reelDone = true;
                bool shifts = Mathf.Abs(reelE.endShift) > 0.001f;
                if (shifts) { var h = hero.transform.position; hero.CinePose(new Vector3(h.x + hero.Facing * reelE.endShift, h.y, 0f)); }
                heroAnim = "idle";
                hero.body.Play("idle", shifts ? 0f : 0.25f, true, 1f, shifts);
            }
        }

        void Trip()
        {
            HeroAnim("trip", 0.04f, TripSlow);
            Sound.Play(Sfx.Chain, 1f, chain.position);
            Sound.Play(Sfx.HeroHurt, 0.7f, null, 0.95f);
            Sound.Play(Sfx.SlowmoIn, 0.6f);
            Buzz();
        }

        void Impact()
        {
            var head = HeadC();
            Sound.Play(Sfx.BodySplash, 1f, head);
            Sound.Play(Sfx.SlowmoOut, 0.5f);
            Sound.Play(Sfx.HeroHurt, 0.6f, null, 0.8f);
            if (cam != null) cam.Shake(0.25f, 0.3f);
            if (InkFx.Instance != null) InkFx.Instance.Splash(head + new Vector3(-0.2f, -0.1f, 0f), Vector3.up, 14, new Color(0.55f, 0.62f, 0.76f));
            Buzz();
            foreach (var m0 in men) if (m0 != null) m0.PuppetPlay("walk", 0.3f, 0.75f);
        }

        /// <summary>Walk (or run) the men up behind him, each stopping at its own distance.</summary>
        void MoveMen(float dt, float speed, float stopX)
        {
            for (int i = 0; i < men.Length; i++)
            {
                if (men[i] == null) continue;
                var p = men[i].transform.position;
                float target = stopX + i * 0.75f;
                float nx = p.x > target ? Mathf.MoveTowards(p.x, target, speed * dt * (1f - 0.12f * i)) : p.x;
                float nz = Mathf.MoveTowards(p.z, (i - 1) * 0.35f, dt * 1.2f);
                men[i].PuppetPose(new Vector3(nx, p.y, nz));
                bool moving = nx < p.x - 0.0001f;
                if (!moving && D >= 0f && D < D_Rise && Mathf.Abs(p.x - target) < 0.05f && men[i].body.CurrentName != "idle") men[i].PuppetPlay("idle", 0.3f);
            }
        }

        /// <summary>The chain jumps where his foot caught it and drags a little way after him.</summary>
        void ShakeChain(float since)
        {
            if (links == null) return;
            float decay = Mathf.Exp(-since * 3.5f);
            float drag = Ease(0f, 0.35f, since) * 0.22f;
            for (int i = 0; i < links.Length; i++)
            {
                var b0 = linkBase[i];
                float near = Mathf.Exp(-(b0.z * b0.z) / 0.25f);
                var o = new Vector3(Mathf.Sin(i * 1.7f + since * 38f) * 0.03f, Mathf.Abs(Mathf.Sin(i * 2.3f + since * 31f)) * 0.06f, 0f) * (decay * near);
                links[i].localPosition = b0 + o + new Vector3(-drag * near, 0f, 0f);
            }
        }

        void EscapeCamera(float d, Vector3 head, Vector3 hp)
        {
            if (cam == null || disarmCam) return;                              // (the disarm films itself)
            Vector3 pos, look; float fov;
            var knife = floorKatana != null ? katanaHilt + new Vector3(-0.3f, 0f, 0f) : floorKnife != null ? floorKnife.position : head + Vector3.left;
            if (d < D_Glint)
            {
                // on the floor with him, creeping in on his head in the water (all of it outside the front wall's face, z -1.15,
                // so the wall doesn't come back in the middle of the move: the lens closes in the rest of the way)
                float k = Ease(0f, D_Glint, d);
                pos = Vector3.Lerp(new Vector3(tripX - 2.7f, 0.24f, -1.3f), new Vector3(head.x - 1.5f, head.y + 0.02f, -1.22f), k) + Sway(0.01f, 0.5f, 13f);
                look = Vector3.Lerp(new Vector3(tripX - 0.9f, 0.35f, 0.05f), head + new Vector3(0f, -0.05f, 0f), k);
                fov = Mathf.Lerp(40f, 26f, k);
                cam.ScriptRoll = 6f;
            }
            else if (d < D_Crawl)
            {
                // the knife in the foreground, his face beyond it
                float k = Ease(D_Glint, D_Crawl, d);
                pos = knife + new Vector3(-0.5f, 0.12f, -0.4f) + Sway(0.005f, 0.4f, 14f);
                look = Vector3.Lerp(knife + new Vector3(0.1f, 0.02f, 0f), head, 0.25f + 0.55f * k);
                fov = 36f;
                cam.ScriptRoll = 0f;
            }
            else if (d < D_Reach)
            {
                // low beside him as he drags himself on, the men's legs coming in behind
                pos = new Vector3(head.x - 0.6f, 0.38f, -1.6f) + Sway(0.02f, 0.8f, 15f);
                look = new Vector3(head.x + 0.1f, 0.25f, 0f);
                fov = 42f;
                cam.ScriptRoll = -4f;
            }
            else if (d < D_Grip + 0.6f)
            {
                // the hand on the handle
                var handle = floorKatana != null && floorKatana.gameObject.activeSelf ? katanaHilt : head + new Vector3(-0.55f, -0.1f, 0f);
                pos = handle + new Vector3(0.12f, 0.26f, -0.42f);
                look = handle;
                fov = 30f;
                cam.ScriptRoll = 0f;
            }
            else if (d < D_Rise)
            {
                // his face, very close; the memories cut over it
                pos = head + new Vector3(-0.8f, 0.03f, -0.32f) + Sway(0.008f, 0.9f, 16f);
                look = head;
                fov = 30f;
                cam.ScriptRoll = 3f;
            }
            else
            {
                // up: low and wide from in front, the men beyond him, pushing in
                float k = Ease(D_Rise, D_Disarm, d);
                pos = new Vector3(hp.x - 2.7f + 0.6f * k, 0.32f + 0.1f * k, -2.5f + 0.5f * k) + Sway(0.02f, 0.4f, 17f);
                look = new Vector3(hp.x + 0.5f, 1.0f, 0.1f);
                fov = 42f;
                cam.ScriptRoll = Mathf.Lerp(-3f, 0f, k);
            }
            const float w = 1f;
            cam.Scripted(pos, look, w, fov);
        }

        // ---------------------------------------------------------------- the montage

        int CutAt(float f, out float start)
        {
            start = 0f;
            for (int i = 0; i < CutLen.Length; i++)
            {
                if (f < start + CutLen[i]) return i;
                start += CutLen[i];
            }
            return -1;
        }

        int MemoryAt(int cut) { int k = CutKind[cut]; return k >= 1 ? flashOrder[k] : k; }

        void FlashSounds(float f, float pf)
        {
            foreach (var bt in Beats) if (pf < bt && f >= bt) Sound.Play(Sfx.Heartbeat, 1f, null, 1f + bt * 0.06f);
            if (pf < 0.1f && f >= 0.1f) Sound.Play(Sfx.Whispers, 0.8f, null, 0.85f);
            int c = CutAt(f, out float s0), pc = CutAt(Mathf.Max(0f, pf), out _);
            if (c < 0 || (c == pc && pf >= 0f)) return;
            int kind = MemoryAt(c);
            if (kind == -2) { Sound.Play(Sfx.Static, 0.6f, null, 1.1f); Glitch(0.9f, CutLen[c]); return; }
            if (kind == 0 && c == CutLen.Length - 2) { Lightning(1f, 1f, 0f); Sound.Play(Sfx.CineMassive, 0.8f); return; }
            if (kind < 1) return;
            Sound.Play(Sfx.FlashCut, 0.8f);
            switch (kind)
            {
                case 1: Sound.Play(Sfx.PunchHeavy, 0.8f); Sound.Play(Sfx.Thunder, 0.35f, null, 1.1f); break;
                case 2: Sound.Play(Sfx.GunBody, 0.9f); Sound.Play(Sfx.GunTail, 0.7f); break;
                case 3: Sound.Play(Sfx.Knife, 0.9f); Sound.Play(Sfx.Splat, 0.5f, null, 1.2f); break;
                case 4: Sound.Play(Sfx.Kick, 0.9f); Sound.Play(Sfx.BodyFall, 0.6f); break;
                case 5: Sound.Play(Sfx.GunBody, 0.7f, null, 0.8f); break;
                case 6: Sound.Play(Sfx.Glass, 0.9f); Sound.Play(Sfx.BodyFall, 0.5f); break;
                case 7: Sound.Play(Sfx.SwordSwing, 0.9f); Sound.Play(Sfx.SwordHit, 0.8f); break;
                case 8: if (f < 3.7f) Sound.Play(Sfx.Piano, 0.45f); break;
            }
        }

        /// <summary>The memories over the screen: each one a frame held for a beat, pushed in,
        /// shaken, split at the edges, torn, grained; white and black frames between.</summary>
        void EscapeGUI(float w, float h)
        {
            float d = D;
            if (d < D_Flash || d >= D_Flash + D_FlashLen) return;
            float f = d - D_Flash;
            int c = CutAt(f, out float s0);
            if (c < 0) return;
            int kind = MemoryAt(c);
            float k = (f - s0) / CutLen[c];
            var full = new Rect(0, 0, w, h);
            if (kind == 0) { Fill(full, Color.white); return; }
            if (kind == -1) { Fill(full, Color.black); return; }
            if (kind == -2)
            {
                // back on him for a breath: bled red, crushed
                Fill(full, new Color(0.5f, 0.02f, 0.02f, 0.28f));
                GUI.color = new Color(0f, 0f, 0f, 0.7f);
                GUI.DrawTexture(new Rect(-w * 0.1f, -h * 0.1f, w * 1.2f, h * 1.2f), vig);
                GUI.color = Color.white;
                return;
            }
            var tex = flashTex != null ? flashTex[kind] : null;
            if (tex == null) { Fill(full, Color.black); return; }
            var old = GUI.color;
            Fill(full, Color.black);
            // cover the screen; push in (or out) over the cut, a little shake on hard cuts
            float asp = tex.width / (float)tex.height;
            float rw = Mathf.Max(w, h * asp), rh = rw / asp;
            float sc = (c % 2 == 0) ? Mathf.Lerp(1.02f, 1.1f, k) : Mathf.Lerp(1.1f, 1.02f, k);
            float jx = CutLen[c] < 0.2f ? Random.Range(-7f, 7f) : Random.Range(-2f, 2f);
            float jy = CutLen[c] < 0.2f ? Random.Range(-5f, 5f) : Random.Range(-1.5f, 1.5f);
            var r = new Rect(w * 0.5f - rw * sc * 0.5f + jx, h * 0.5f - rh * sc * 0.5f + jy, rw * sc, rh * sc);
            // a double image at the edges, as memory blurs (black and white: no colour comes back)
            float split = 3f + 6f * (1f - k);
            GUI.color = new Color(0.55f, 0.55f, 0.55f, 0.5f);
            GUI.DrawTexture(new Rect(r.x + split, r.y, r.width, r.height), tex);
            GUI.color = new Color(1f, 1f, 1f, 0.45f);
            GUI.DrawTexture(new Rect(r.x - split, r.y, r.width, r.height), tex);
            GUI.color = new Color(1f, 1f, 1f, 0.8f);
            GUI.DrawTexture(r, tex);
            // torn: a couple of strips slipping sideways
            if (Random.value < 0.45f)
                for (int i = 0; i < 2; i++)
                {
                    float sy = Random.Range(0f, h), sh = Random.Range(8f, 40f), sx = Random.Range(-40f, 40f);
                    GUI.BeginGroup(new Rect(0, sy, w, sh));
                    GUI.color = Color.white;
                    GUI.DrawTexture(new Rect(r.x + sx, r.y - sy, r.width, r.height), tex);
                    GUI.EndGroup();
                }
            // grain, the vignette, and a white kick on the first frames of the cut
            GUI.color = new Color(1f, 1f, 1f, 0.16f);
            float ox = Random.value, oy = Random.value;
            GUI.DrawTextureWithTexCoords(full, noise, new Rect(ox, oy, w / 160f, h / 160f));
            GUI.color = new Color(0f, 0f, 0f, 0.85f);
            GUI.DrawTexture(new Rect(-w * 0.08f, -h * 0.08f, w * 1.16f, h * 1.16f), vig);
            if (f - s0 < 0.035f) Fill(full, new Color(1f, 1f, 1f, 0.45f));
            GUI.color = old;
        }
    }
}
