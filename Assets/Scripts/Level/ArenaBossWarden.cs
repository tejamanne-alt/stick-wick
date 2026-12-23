using System.Collections;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>FIGHT MODE: THE WARDEN on his own ground, Kessel Hill's great hall (StoryArena, the campaign's last round).
    ///
    /// THE GROUND (WardenGround): the hall as the story's level 9 sets it up (BeginLevel 8: its walls, the hero at the
    /// door end), its two ways in at the hall's ends, and its set pieces back as built: the three chandeliers hanging,
    /// anything his last fight brought down swept away.
    ///
    /// THE ENTRANCE (WardenSetPiece), under three seconds, the hero held for it and put on his side of the hall, clear
    /// of where the Warden comes out (a cut hides it, as the story's cut does):
    ///   A  at the table's head, behind his chair, on his post (the man who kept the door): low in front, under the
    ///      gallery stair's treads, pushing in; the arena's slow motion holds on him; he comes off his post;
    ///   B  (cut on the move) low, curving round him as he comes round the table's head (or behind the stair's foot,
    ///      to the hero's side of it) into the lane, the chain dragging; planted, the chain up, a strike through the
    ///      windows: the fight. The camera eases back to the fight's own.
    /// THE PHASES (WardenTick: the story's UpdateWarden, every frame):
    ///   I   THE CHAIN: the tire iron's strings of three; five seconds in, if he can reach, the chain wraps the
    ///       katana and it goes by the fire (or the door, if he's by the fire), for the taking;
    ///   II  THE CHANDELIERS (60%): the chain off, the boxer's hands; he cuts down the chandelier over the hero
    ///       (its shadow first; it waits a moment for him to come under one, and only the three that hang come down);
    ///   III BARE HANDS (30%): furious, the rage.
    /// His last blow is the arena's (Enemy.StoryFinale stays StoryArena.ArenaBossFinale); the round recurs, so
    /// WardenClear puts everything back each time (and is safe to call when nothing was set up).</summary>
    public partial class StoryIntro
    {
        /// <summary>His post: at the table's head, behind his chair (x 640.4..641.2, z 2.7..3.5), behind the lane.</summary>
        static readonly Vector3 WardenPost = new Vector3(641.6f, 15.4f, 3.0f);
        /// <summary>His walk (the everyday walk covers 1.25 m/s at the clip's rate; he's 1.22 tall).</summary>
        const float WardenWalk = 2.0f;

        Coroutine wdEntrance;
        bool wdEntering, wdHeroHeld, wdCam, wdBladeTaken;
        float wdBladeAt, wdLampWait = -1f;
        WeaponPickup wdBlade;
        readonly Transform[] wdLamps = new Transform[3];
        Vector3[] wdPath;
        Vector3 wdDir = Vector3.left;
        int wdFace = -1;

        // ================================================================ the ground
        bool WardenGround()
        {
            if (hero == null) return false;
            WardenSetBack();
            arKesselLevel = 8;
            hallFloorY = KesselPlan.Levels[8].y;
            int checkpoint = FortressCheckpoint;
            StartCoroutine(BeginLevel(8, true));            // the hall's walls, the hero at the door end, released after the fade
            FortressCheckpoint = checkpoint;                // (fight mode leaves no story checkpoint at his door)
            ArenaKesselDoors();                             // his men come in at the hall's two ends
            return true;
        }

        /// <summary>The hall as built: the chandeliers hanging, the fallen ones (and their shadows) gone.</summary>
        void WardenSetBack()
        {
            foreach (var t in chandeliers) if (t != null) Destroy(t.gameObject);
            chandeliers.Clear();
            for (int i = 0; i < wdLamps.Length; i++)
            {
                // (found while they hang: GameObject.Find never finds one taken down)
                if (wdLamps[i] == null) wdLamps[i] = Find("KChandelier" + (i + 1));
                if (wdLamps[i] != null && !wdLamps[i].gameObject.activeSelf) wdLamps[i].gameObject.SetActive(true);
            }
        }

        // ================================================================ his entrance
        Enemy WardenSetPiece(float strength)
        {
            if (director == null || hero == null || kLevel != 8) return null;
            WardenStopEntrance();
            // he's there at his post: the right door's mark moved to it for his spawn, then put back
            var pts = director.spawnPoints;
            int rd = (int)SpawnKind.RightDoor;
            var door = pts != null && rd < pts.Length ? pts[rd] : null;
            var doorAt = door != null ? door.position : Vector3.zero;
            if (door != null) door.position = WardenPost;
            WaveDirector.BossWeapon = FightStyle.Pipe;
            var w = director.SpawnScripted(EnemyType.Brute, SpawnKind.RightDoor);
            WaveDirector.BossWeapon = FightStyle.Fists;
            if (door != null) door.position = doorAt;
            if (w == null) return null;
            // as the story makes him: the Driver's brain, the iron (his chain) from the start
            w.MakeDriver(w.maxHealth * 1.15f * strength);
            w.transform.localScale = Vector3.one * 1.22f;
            w.ShowIron(true);
            w.DriverPhase = 2;
            w.arenaMinX = kx0; w.arenaMaxX = kx1;
            w.Passive = false;
            w.Puppet();
            w.PuppetPose(WardenPost);
            w.LookAtXZ(WardenPost + Vector3.left);           // down the hall, the way the door is (set, not the eased turn
                                                             // SetFacing gives a man spawned facing the other way)
            w.PuppetPlay("sentry", 0f);                      // on his post, not a fighter's guard yet
            Dress(w.body, Look.Warden);
            warden = w;
            wardenStage = 0;
            nextChandelier = 0f;
            wdLampWait = -1f;
            wdBladeTaken = false;
            wdEntering = true;
            wdEntrance = StartCoroutine(WardenEntrance(w));
            return w;
        }

        IEnumerator WardenEntrance(Enemy w)
        {
            float floor = KesselPlan.Levels[8].y;
            var post = WardenPost;
            float hx = hero.transform.position.x, hy = hero.transform.position.y;
            int side = hx < post.x - 0.4f ? -1 : 1;
            // his way into the lane, on the hero's side: round the table's head in front of his chair (clear of the
            // table's corner and the stair's foot), or along behind the gallery stair's treads and out under the gallery
            wdPath = side < 0
                ? new[] { post, new Vector3(641.6f, floor, 2.15f), new Vector3(640.3f, floor, 2.08f), new Vector3(639.5f, floor, 1.95f), new Vector3(638.8f, floor, 0f) }
                : new[] { post, new Vector3(641.9f, floor, 2.2f), new Vector3(644.3f, floor, 2.1f), new Vector3(644.9f, floor, 0f) };
            var lane = wdPath[wdPath.Length - 1];
            var home = WardenHeroMark(hx, hy, side);
            wdFace = home.x >= lane.x ? 1 : -1;

            // the hero: held these few seconds, on his side of the hall, well clear of where he comes out
            if (hero.RampageIntro) hero.EndRampage();
            hero.CinePuppet();
            wdHeroHeld = true;
            hero.CinePose(home);
            hero.SetFacing(lane.x >= home.x ? 1 : -1);
            hero.body.Play("idle", 0.1f);                   // (caught mid-move, in the air, down: standing, for the cut)
            if (cam != null) cam.CancelOrbit();              // a kill cam still turning would pull the shots off him
            wdCam = true;

            float total = PathLength(wdPath), walked = 0f;
            float rate = WardenWalk / (1.25f * 1.22f);
            wdDir = Vector3.left;
            bool moving = false;

            // A · on his post at the table's head: low, in front, under the stair's treads, pushing in
            var look = post + new Vector3(0f, 1.25f, -0.1f);
            var camFrom = new Vector3(post.x + 0.35f, floor + 0.4f, -3.4f);
            var camTo = new Vector3(post.x + 0.15f, floor + 0.65f, -1.2f);
            for (float t = 0f; t < 0.9f;)
            {
                if (WardenLost(w)) yield break;
                t += StoryDt;
                if (!moving && t >= 0.45f)
                {
                    moving = true;                           // off his post (the walk, in the arena's slow motion)
                    w.PuppetPlay("walk", 0.25f, rate);
                    Sound.Play(Sfx.Chain, 0.8f, post);
                }
                if (moving) { walked = Mathf.Min(walked + WardenWalk * Time.deltaTime, total); WardenStep(w, walked, Time.deltaTime); }
                WardenShot(new CineCam.Shot(Vector3.Lerp(camFrom, camTo, CineCam.Ease(t / 0.9f)), look, 34f), 0.012f);
                yield return null;
            }

            // B · cut on the move: he comes round into the lane, low, the lens curving round him
            if (WardenLost(w)) yield break;
            walked = Mathf.Max(walked, total - 2.6f);
            AlongPath(wdPath, walked / total, out var ahead);
            ahead.y = 0f;
            if (ahead.sqrMagnitude > 1e-6f) wdDir = ahead.normalized;
            WardenStep(w, walked, 0f);
            if (!moving) { moving = true; w.PuppetPlay("walk", 0.1f, rate); Sound.Play(Sfx.Chain, 0.8f, w.transform.position); }
            float a0 = side * 60f, a1 = side * 15f, fromB = walked;
            var shot = KLowArc(floor, w.transform.position + Vector3.up * 1.05f, 0f, 3.6f, a0, a1, 36f);
            for (float tb = 0f; walked < total && tb < 3f;)
            {
                if (WardenLost(w)) yield break;
                tb += StoryDt;
                walked = Mathf.Min(walked + WardenWalk * Time.deltaTime, total);
                WardenStep(w, walked, Time.deltaTime);
                shot = KLowArc(floor, w.transform.position + Vector3.up * 1.05f, Mathf.InverseLerp(fromB, total, walked), 3.6f, a0, a1, 36f);
                WardenShot(shot, 0.02f);
                yield return null;
            }
            // planted in the lane, turned to him, the chain up; a strike through the tall windows
            if (WardenLost(w)) yield break;
            w.PuppetPose(lane);
            w.SetFacing(wdFace);
            w.PuppetPlay("sword_idle", 0.2f);
            Strike(0.8f, 0.3f);
            for (float t = 0f; t < 0.25f;)
            {
                if (WardenLost(w)) yield break;
                t += StoryDt;
                shot = KLowArc(floor, lane + Vector3.up * 1.05f, 1f, 3.6f, a0, a1, 36f);
                WardenShot(shot, 0.02f);
                yield return null;
            }

            // the fight
            if (WardenLost(w)) yield break;
            w.PuppetRelease();
            w.Passive = false;
            wdEntering = false;
            wardenStage = 1;
            wdBladeAt = Time.time + 5f;
            wdHeroHeld = false;
            hero.CineRelease(home);
            hero.runSpeed = runSpeed;
            ShowStreetBanner("I  ·  THE CHAIN");
            Say("THE WARDEN", "No further.", 1.6f, HeadOf(w));
            // the camera eases back to the fight's own framing
            for (float t = 0f; t < 0.35f;)
            {
                t += StoryDt;
                if (cam != null) cam.Scripted(shot.pos, shot.look, 1f - CineCam.Ease(t / 0.35f), shot.fov);
                yield return null;
            }
            CineOff();
            wdCam = false;
            wdEntrance = null;
        }

        /// <summary>Where the hero waits out the entrance: where he was, unless that's in the Warden's way (then on
        /// his side of the hall, 5 m or more from where he comes out); on the hall's floor, or up on the minstrels'
        /// gallery if he's up there.</summary>
        Vector3 WardenHeroMark(float hx, float hy, int side)
        {
            float floor = KesselPlan.Levels[8].y;
            var gal = KesselPlan.Platforms[12];             // the minstrels' gallery
            if (hy > gal.y - 0.6f && hx > gal.x0 + 0.4f && hx < gal.x1 - 0.4f)
                return new Vector3(Mathf.Clamp(hx, gal.x0 + 1.0f, gal.x1 - 0.5f), gal.y, 0f);
            float x = side < 0 ? Mathf.Clamp(hx, kx0 + 1.0f, 633.6f) : Mathf.Clamp(hx, 650.5f, kx1 - 1.0f);
            return new Vector3(x, FloorAt(x, floor), 0f);
        }

        /// <summary>He walks his path to `dist`, turning smoothly (and, in the last metre, to face the hero).</summary>
        void WardenStep(Enemy w, float dist, float dt)
        {
            float total = PathLength(wdPath);
            var at = AlongPath(wdPath, total > 0f ? dist / total : 1f, out var ahead);
            w.PuppetPose(at);
            var want = new Vector3(ahead.x, 0f, ahead.z);
            want = want.sqrMagnitude > 1e-6f ? want.normalized : wdDir;
            float left = total - dist;
            if (left < 0.9f) want = Vector3.Slerp(want, new Vector3(wdFace, 0f, 0f), 1f - left / 0.9f);
            wdDir = dt > 0f ? Vector3.RotateTowards(wdDir, want, 6f * dt, 0f) : want;
            wdDir.y = 0f;
            if (wdDir.sqrMagnitude < 1e-6f) wdDir = want;
            w.LookAtXZ(at + wdDir.normalized);
        }

        void WardenShot(CineCam.Shot s, float sway)
        {
            s.pos += Sway(sway, 0.55f, 13f);
            Cine(s);
        }

        /// <summary>He's gone from under the entrance (destroyed by something else): let the hero and the camera go.</summary>
        bool WardenLost(Enemy w)
        {
            if (w != null) return false;
            wdEntrance = null;                               // (this coroutine is ending itself)
            WardenStopEntrance();
            return true;
        }

        void WardenStopEntrance()
        {
            if (wdEntrance != null) { StopCoroutine(wdEntrance); wdEntrance = null; }
            if (wdHeroHeld)
            {
                wdHeroHeld = false;
                if (hero != null && hero.CinematicLock && !hero.IsDead) hero.CineRelease();
            }
            if (wdCam) { wdCam = false; CineOff(); }
            wdEntering = false;
        }

        // ================================================================ his phases
        void WardenTick()
        {
            var w = warden;
            if (w == null || wdEntering || hero == null) return;
            if (!w.Alive || w.Health <= 1.001f) return;     // going down: the arena's finale has him (no phase banners over it)
            // I · THE CHAIN: it wraps the katana
            if (wardenStage == 1 && !wdBladeTaken && Time.time >= wdBladeAt) WardenTakesTheBlade(w);
            // II · THE CHANDELIERS: the one over him comes down
            if (wardenStage == 2 && Time.time >= nextChandelier) WardenChandelierGate();
            if (wardenStage >= 1 && wardenStage < 5) UpdateWarden();
        }

        /// <summary>The chain wraps the blade (once, when he can reach and the hero isn't mid-move): let it go. It
        /// lies by the fire (by the door, if the hero's at the fire), there to be taken back.</summary>
        void WardenTakesTheBlade(Enemy w)
        {
            if (hero.Style != FightStyle.Sword || !hero.Free || hero.IsDead) return;
            if (!w.Targetable) return;
            var d = w.transform.position - hero.transform.position;
            if (Mathf.Abs(d.x) > 4.5f || Mathf.Abs(d.y) > 1.2f) return;
            wdBladeTaken = true;
            Sound.Play(Sfx.Chain, 1.2f, hero.Chest);
            Sound.Play(Sfx.SwordClash, 1f, hero.Chest, 0.7f);
            if (TimeController.Instance != null) TimeController.Instance.SlowMo(0.3f, 0.6f);
            int uses = hero.SwordUses;
            hero.DiscardKatana();
            if (director == null) return;
            if (uses > 0)
            {
                float fire = kx1 - 3f;
                float x = Mathf.Abs(hero.transform.position.x - fire) > 5f ? fire : kx0 + 3f;
                if (wdBlade != null) Destroy(wdBlade.gameObject);
                wdBlade = WeaponPickup.Spawn(FightStyle.Sword, uses, new Vector3(x, KesselPlan.Levels[8].y, 0f), director.weaponMaterial);
            }
            director.ShowBanner("THE CHAIN TOOK YOUR BLADE  ·  FISTS: CALF, CALF, THEN THE HEAD", 3.0f);
        }

        /// <summary>The story drops the hanging chandelier nearest him: here it waits (up to 4 s) for him to come
        /// within reach of one, and once all three are down none falls from nowhere.</summary>
        void WardenChandelierGate()
        {
            bool cached = false;
            float best = float.PositiveInfinity, hx = hero.transform.position.x;
            foreach (var t in wdLamps)
            {
                if (t == null) continue;
                cached = true;
                if (t.gameObject.activeInHierarchy) best = Mathf.Min(best, Mathf.Abs(t.position.x - hx));
            }
            if (!cached) return;                             // (no hall chandeliers found: the story's own fall)
            if (float.IsPositiveInfinity(best)) { nextChandelier = float.PositiveInfinity; return; }
            if (best <= 3.5f) { wdLampWait = -1f; return; }
            if (wdLampWait < 0f) wdLampWait = Time.time;
            if (Time.time - wdLampWait < 4f) nextChandelier = Time.time + 0.1f;
            else wdLampWait = -1f;                           // he's kept clear of them: the nearest comes down anyway
        }

        // ================================================================ putting the hall back
        void WardenClear()
        {
            WardenStopEntrance();
            WardenSetBack();
            if (wdBlade != null) { Destroy(wdBlade.gameObject); wdBlade = null; }
            if (warden != null) { Destroy(warden.gameObject); warden = null; }
            wardenStage = 0;
            nextChandelier = 0f;
            wdLampWait = -1f;
            wdBladeTaken = false;
            wdBladeAt = 0f;
            wdPath = null;
            wdDir = Vector3.left;
        }
    }
}
