using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>FIGHT MODE: THE FOREMAN's set piece on his own ground, the crane bay (StoryArena, every third round).
    /// The story's Foreman (StoryForeman) with the story taken out:
    ///   GROUND   the bay walled off as the story's zone 4 (LockZone / SetDoors), the hero in at its near end with his
    ///            hands free, the crane at rest: no loads, no control box, the hook wound up under the trolley.
    ///   ENTRANCE (2.6 s) his men are down: he rides the hook down out of the dark, hanging from its claw, lets go the
    ///            last of it and lands on a knee and a hand (the floor shakes: a drum at his feet goes rolling); up, a
    ///            laugh, one short line. The hero is held for it only if he's on his feet (taken between moves; anything
    ///            else and he keeps the controls and the arena's own slow motion frames it): the story's low shot from
    ///            behind him up at the hook, cut to the Foreman's face for the laugh, his controls back at 2.3 s.
    ///   I        THE CROWBAR (100-66%): the story's guard, combos, charge, slam, hug, and the reading of repeated moves.
    ///   II       THE CRANE (at 66%): he breaks off (on his feet, not holding or held) and runs for the control box at
    ///            an end of the bay (never through the hero); two of his men come in (the round's: it isn't over until
    ///            they're down), the hook swings far more often, loads come down where the hero stands. Reached, he
    ///            lets go and fights again, guard up.
    ///   III      BARE HANDS (at 33%): the crowbar flung away, the rage, harder blows, the limp and the winded slams.
    /// The hook swings all through it (jump it or duck it). His last blow is the arena's (ArenaBossFinale, never the
    /// story's ending); after it the crane settles as the story's does (the swing dies away, a load in the air never
    /// comes down, the box goes back on its cable) while any of his men are still up. Leaving the bay puts it all back:
    /// the hook out of sight, the box and loads gone, his body, his crowbar and his men's bodies cleared away, every
    /// flag reset for the next time round.</summary>
    public partial class StoryIntro
    {
        const int FmZone = 3;                                      // the hall's fourth zone: the crane bay
        const float FmFloor = 0f;
        /// <summary>How far from where he lands the hero must stand (a big man coming down on a chain).</summary>
        const float FmClear = 1.5f;
        // the entrance, in real seconds (the story's, shortened: 4.9 s there, the hero held throughout)
        const float FmDropFrom = 0.1f, FmDropTo = 1.6f, FmLand = 1.65f, FmRoar = 2.0f, FmHeroFree = 2.3f, FmBossFree = 2.6f, FmCamOut = 2.75f;
        /// <summary>The hero is taken for the entrance as soon as he's free (or, after this, in whatever he's doing on his
        /// feet), up to FmLockBy; later than that he keeps the controls.</summary>
        const float FmLockAny = 0.15f, FmLockBy = 0.6f;
        static readonly Color FmHookGrey = new Color(0.72f, 0.72f, 0.72f);
        static readonly string[] FmLines = { "Boss wants you breathing. For now.", "You again. Good.", "Arms and legs are optional." };

        bool fmGround, fmCame, fmLocked, fmCamOn, fmBars, fmShoved, fmCleared, fmSettling;
        int fmGen, fmTickedFrame = -1, fmFace = -1;
        float fmLandX = HookX, fmCraneDueAt = -1f;
        string fmLine;
        Transform fmCrowbar;
        readonly List<Enemy> fmMen = new List<Enemy>();

        // ================================================================== his ground

        /// <summary>The crane bay for the fight: the story's zone 4 (BeginHall(3, true) without its checkpoint, retry and
        /// banner), the crane at rest.</summary>
        bool ForemanGround()
        {
            if (hero == null) return false;
            ForemanClear();
            fmGround = true;
            zone = FmZone;
            hallMen.Clear();
            watching.Clear();
            postWatchAt = -1f;
            hero.PutAwayKnife();
            LockZone(FmZone);
            SetDoors(FmZone);
            hero.CinePose(new Vector3(ZoneX0(FmZone) + 1.2f, FmFloor, 0f));
            hero.SetFacing(1);
            hero.CineRelease();
            hero.runSpeed = runSpeed;
            var sh = Find("InnerShutter");
            if (sh != null) foreach (var r in sh.GetComponentsInChildren<Renderer>()) r.enabled = false;
            Sound.Ambience(0.6f, 0.4f, 1200f);
            barsPx = 0f;
            // the crane at rest: the hook wound right up under the trolley, out of everyone's way
            BuildHook();
            FmShowHook(true);
            PoseHook(new Vector3(HookX, HookHigh, 0f));
            StartCoroutine(FmLoop(fmGen));
            return true;
        }

        /// <summary>Everything of his put back as it was (safe at any time, set up or not).</summary>
        void ForemanClear()
        {
            fmGen++;                                               // his loop stops
            if (fmLocked && hero != null && hero.CinematicLock) { hero.CineRelease(); hero.runSpeed = runSpeed; }
            if (fmCamOn && cam != null) cam.Scripted(Vector3.zero, Vector3.zero, 0f);
            if (fmBars) barsPx = 0f;
            fmGround = fmCame = fmLocked = fmCamOn = fmBars = fmShoved = fmCleared = fmSettling = false;
            fmLine = null;
            fmTickedFrame = -1;
            fmCraneDueAt = -1f;
            FmResetCrane();
            FmShowHook(false);
            // his crowbar (flung away in the rage), his body, his men's
            if (fmCrowbar != null) Destroy(fmCrowbar.gameObject);
            fmCrowbar = null;
            if (foreman != null) Destroy(foreman.gameObject);
            foreman = null;
            foreach (var m in fmMen) if (m != null) Destroy(m.gameObject);
            fmMen.Clear();
            // the fallen on the bay's floor (the bodies lie disabled, out of Enemy.All)
            float x0 = ZoneX0(FmZone) - 0.5f, x1 = ZoneX1(FmZone) + 0.5f;
            foreach (var c in Enemy.Corpses)
                if (c != null && c.transform.position.x > x0 && c.transform.position.x < x1) Destroy(c);
        }

        /// <summary>The crane's state as the story starts it: no loads, no box, the hook still, every flag down.</summary>
        void FmResetCrane()
        {
            ClearCrane();
            bossT = -1f; prevBossT = 0f;
            bossLive = false;
            bossPhase = 0;
            atCrane = craneDone = craneArrived = craneMen = false;
            craneT = 0f; nextDropAt = 0f; breathAt = 0f;
            hookSwingFrom = -1f; hookSwingAt = 0f; hookHitAt = 0f;
            hookLen = HookLen; hookBump = hookBumpV = 0f; hookX = HookX;
            pendantHeld = 0f;
            foremanHandL = null;
            hookHeads.Clear();
            if (hookR != null) hookR.material.color = FmHookGrey;
        }

        void FmShowHook(bool on)
        {
            if (hook != null) hook.gameObject.SetActive(on);
            if (hookChain != null) hookChain.gameObject.SetActive(on);
        }

        // ================================================================== he comes

        /// <summary>His men are down: he comes down on the hook (the story's entrance, shortened).</summary>
        Enemy ForemanSetPiece(float strength)
        {
            if (director == null || hero == null || !fmGround) return null;
            BuildHook();
            FmShowHook(true);
            FmResetCrane();
            int f = hero.transform.position.x >= HookX ? 1 : -1;            // he faces the hero
            // (in at the door on the hero's side of the hook, so he is already facing him: no turn on the chain)
            WaveDirector.BossWeapon = FightStyle.Pipe;                         // his crowbar
            var e = director.SpawnScripted(EnemyType.Brute, f > 0 ? SpawnKind.LeftDoor : SpawnKind.RightDoor);
            WaveDirector.BossWeapon = FightStyle.Fists;
            if (e == null) return null;
            if (e.Facing < 0 && e.body != null) e.body.EaseTurn(180f);       // his spawn turned him to the hero: no eased spin on the hook
            foreman = e;
            e.Foreman = true;
            Dress(e.body, Look.Foreman);
            e.Guard = true;
            e.DamageScale = 1f;
            e.SetMaxHealth(e.maxHealth * 1.4f * Mathf.Max(0.3f, strength));   // three phases: a longer fight (the story's x1.4)
            e.Puppet();
            if (e.Facing != f) FmFaceNow(e, f);
            e.PuppetPlay("hang", 0.05f);
            fmFace = e.Facing;
            fmLandX = HookX - fmFace * 0.19f * e.transform.localScale.x;      // the hang clip's hands 0.19 m in front of his feet
            PoseHook(new Vector3(HookX, HookHigh, 0f));
            e.PuppetPose(new Vector3(fmLandX, HookHigh - HookClawY - 1.625f * e.transform.localScale.x, 0f));
            fmCrowbar = null;
            foreach (var t in e.GetComponentsInChildren<Transform>(true))
                if (t.name == "Pipe") { fmCrowbar = t; break; }
            fmMen.Clear();
            bossT = prevBossT = 0f;
            bossLive = false;
            bossPhase = 1;
            fmCame = true;
            fmLocked = fmCamOn = fmBars = fmShoved = fmCleared = fmSettling = false;
            fmLine = null;
            fmCraneDueAt = -1f;
            fmTickedFrame = -1;
            Sound.Play(Sfx.Riser, 0.7f);
            Sound.Play(Sfx.Chain, 0.9f, new Vector3(HookX, 6f, 0f));
            Enemy.StoryFinale = ArenaBossFinale;                               // his last blow is the arena's
            FmTryLock(false);
            return e;
        }

        /// <summary>Turned at once (under a cut, or before anyone sees him): no eased turn on the body.</summary>
        static void FmFaceNow(Enemy e, int f)
        {
            if (e.Facing == f) return;
            e.SetFacing(f);
            if (e.body != null) e.body.EaseTurn(180f);                       // cancels the 180 SetFacing eased in
        }

        /// <summary>Take the hero for the entrance: on his feet and free (or, with `anyMove`, in whatever he's doing on
        /// his feet). On the cut: out from under the hook, facing it, the camera low behind him.</summary>
        void FmTryLock(bool anyMove)
        {
            if (fmLocked || hero == null || foreman == null || bossT >= FmLockBy) return;
            if (hero.IsDead || hero.CinematicLock || hero.InRampage || hero.RampageIntro || hero.OnLedge || hero.IsGrabbed || !hero.Grounded) return;
            if (!anyMove && !hero.Free) return;
            hero.CineRelease();                                    // the move he was in ends: he stands, his own guard
            hero.CineLock();
            fmLocked = true;
            fmBars = true;
            float hx = hero.transform.position.x;
            // he comes down facing the hero, wherever the hero went since
            int f = hx >= HookX ? 1 : -1;
            if (f != fmFace && !bossLive && bossT < FmLand)
            {
                FmFaceNow(foreman, f);
                fmFace = f;
                fmLandX = HookX - fmFace * 0.19f * foreman.transform.localScale.x;
            }
            // a hero standing under the hook is put off to his side of it (on the cut, as the story does)
            if (Mathf.Abs(hx - fmLandX) < FmClear)
            {
                int side = hx > fmLandX + 0.01f ? 1 : hx < fmLandX - 0.01f ? -1 : fmFace;
                float tx = FmClearSpot(fmLandX + side * FmClear, side);
                hero.CinePose(new Vector3(tx, FmFloor, 0f));
            }
            hero.FaceTowards(HookX);
            if (cam != null) { cam.CancelOrbit(); fmCamOn = true; }
        }

        /// <summary>A place on the floor clear of a drum or a crate standing in the lane, stepping on that way.</summary>
        float FmClearSpot(float x, int side)
        {
            for (int i = 0; i < 4; i++)
            {
                bool blocked = false;
                foreach (var d in OilDrum.All)
                    if (d != null && d.gameObject.activeInHierarchy && Mathf.Abs(d.transform.position.z) < 0.8f && Mathf.Abs(d.transform.position.x - x) < 0.62f) { blocked = true; break; }
                if (!blocked)
                    foreach (var c in Crate.All)
                        if (c != null && c.Available && Mathf.Abs(c.transform.position.z) < 0.8f && Mathf.Abs(c.transform.position.x - x) < 0.7f) { blocked = true; break; }
                if (!blocked) break;
                x += side * 0.5f;
            }
            return Mathf.Clamp(x, hero.arenaMinX + 0.3f, hero.arenaMaxX - 0.3f);
        }

        // ================================================================== every frame

        /// <summary>While he's in: the entrance, then his phases and the crane (the story's own update code).</summary>
        void ForemanTick()
        {
            if (!fmCame || hero == null || fmTickedFrame == Time.frameCount) return;
            fmTickedFrame = Time.frameCount;
            FmStep();
        }

        void FmStep()
        {
            prevBossT = bossT;
            bossT += StoryDt;
            bool finishing = foreman == null || !foreman.Alive || hero.IsDead || (bossLive && foreman.Health <= 1.001f);
            if (finishing) FmSettle();
            else if (!bossLive) FmEntrance();
            else FmFight();
            FmCine();                                              // (last: a cut taken this frame is on screen this frame)
        }

        /// <summary>The ground's own loop: whenever the arena doesn't tick him (he's down, the run is over), the crane
        /// keeps settling, and the entrance's camera and hold let go on time.</summary>
        IEnumerator FmLoop(int gen)
        {
            while (gen == fmGen)
            {
                yield return null;                                 // (after every Update: the arena's tick came first)
                if (gen != fmGen) yield break;
                if (!fmCame || hero == null || fmTickedFrame == Time.frameCount) continue;
                fmTickedFrame = Time.frameCount;
                FmStep();
            }
        }

        /// <summary>The descent, the landing, the laugh; he's let go at FmBossFree.</summary>
        void FmEntrance()
        {
            var e = foreman;
            float s = e.transform.localScale.x, gripY = 1.625f * s;
            float endY = FmFloor + 0.1f + HookClawY + gripY;
            if (!fmLocked) FmTryLock(bossT >= FmLockAny);
            float hy = Mathf.Lerp(HookHigh, endY, Ease(FmDropFrom, FmDropTo, bossT));
            if (bossT < FmLand)
            {
                // hanging by both hands from the claw, the crane letting him down
                PoseHook(new Vector3(HookX, hy, 0f));
                hookX = HookX;
                float feet = hy - HookClawY - gripY;
                e.PuppetPose(new Vector3(fmLandX, feet, 0f));
                if (!fmCleared && feet < FmFloor + 1.0f) { fmCleared = true; FmClearLanding(); }
                if (!fmLocked && !fmShoved && feet < FmFloor + 1.6f) FmShove(0.9f);       // (a hero he never had: out from under him)
            }
            else
            {
                // he has let go: the hook hangs where he left it, its sway coming back
                hookLen = HookTop - endY;
                HookTick(0.06f * Mathf.Sin(Time.time * 1.3f) * Ease(FmLand + 0.25f, FmLand + 1.5f, bossT), Time.deltaTime);
            }
            if (AtBoss(0.35f)) { Sound.Play(Sfx.Rotor, 0.5f, new Vector3(HookX, 7f, 0f), 0.6f); Lightning(0.4f, 0.5f, 0.3f); }
            if (AtBoss(1.0f)) Sound.Play(Sfx.Chain, 0.8f, new Vector3(HookX, 5f, 0f), 0.9f);
            if (AtBoss(FmLand))
            {
                // the last of it: down onto a knee and a hand, and the floor shakes
                e.PuppetPose(new Vector3(fmLandX, FmFloor, 0f));
                e.PuppetPlay(e.body.Has("land_heavy") ? "land_heavy" : "duck", 0.03f);
                Sound.Play(Sfx.Boom, 0.9f);
                Sound.Play(Sfx.BodyFall, 1f, e.transform.position, 0.7f);
                if (cam != null) cam.Shake(0.35f, 0.4f);
                if (InkFx.Instance != null) InkFx.Instance.Splash(e.transform.position + Vector3.up * 0.1f, Vector3.up, 16, new Color(0.45f, 0.4f, 0.36f));
                Buzz();
                FmClearLanding();
                if (!fmLocked && !fmShoved) FmShove(1.3f);
            }
            if (AtBoss(FmRoar))
            {
                e.FaceTowards(hero.transform.position.x);
                e.PuppetPlay("taunt", 0.15f);
                Sound.Play(Sfx.BruteLaugh, 1f, e.Chest);
                Sound.Play(Sfx.CineMassive, 0.6f);
                if (InkFx.Instance != null) InkFx.Instance.ImpactFlash(0.05f);
                fmLine = FmLines[Mathf.Max(0, arRound / 3 - 1) % FmLines.Length];
                Say("THE FOREMAN", fmLine, 1.9f, HeadOf(e));
            }
            if (bossT >= FmBossFree)
            {
                bossLive = true;
                e.PuppetRelease();
                e.Passive = false;
                hookSwingAt = Time.time + 7f;
            }
        }

        /// <summary>The entrance's camera, bars and hold on the hero, each letting go on its own time.</summary>
        void FmCine()
        {
            if (bossT < 0f) return;
            if (fmLocked && bossT >= FmHeroFree)
            {
                fmLocked = false;
                if (hero.CinematicLock) hero.CineRelease();
                hero.runSpeed = runSpeed;
            }
            if (fmBars)
            {
                barsPx = Mathf.MoveTowards(barsPx, fmLocked ? 56f : 0f, StoryDt * 120f);
                if (!fmLocked && barsPx <= 0f) fmBars = false;
            }
            if (!fmCamOn || cam == null) return;
            float wgt = 1f - Ease(FmHeroFree, FmCamOut, bossT);
            if (wgt <= 0.001f)
            {
                cam.Scripted(Vector3.zero, Vector3.zero, 0f);
                fmCamOn = false;
                return;
            }
            float lo = hero.arenaMinX - 0.3f, hi = hero.arenaMaxX + 0.3f;          // (never out in the bay's end wall)
            if (bossT < FmRoar || foreman == null)
            {
                // low, from behind the hero, up at him coming down
                var hp = hero.transform.position;
                float fy = foreman != null ? foreman.transform.position.y : FmFloor;
                cam.Scripted(new Vector3(Mathf.Clamp(hp.x - hero.Facing * 1.4f, lo, hi), hp.y + 0.5f, -2.4f),
                             new Vector3(HookX, Mathf.Max(1.6f, fy + 1.2f), 0f), wgt, 44f);
            }
            else
            {
                // on his face for the laugh
                var fp = foreman.transform.position;
                cam.Scripted(new Vector3(Mathf.Clamp(fp.x + foreman.Facing * 2.4f, lo, hi), fp.y + 1.0f, -2.2f), fp + Vector3.up * 1.7f, wgt, 34f);
            }
        }

        /// <summary>A drum or a crate standing where he comes down goes rolling (his boots, then the floor shaking).</summary>
        void FmClearLanding()
        {
            foreach (var d in OilDrum.All.ToArray())
            {
                if (d == null || !d.Available || Mathf.Abs(d.transform.position.z) > 0.8f) continue;
                float dx = d.transform.position.x - fmLandX;
                if (Mathf.Abs(dx) < 1.0f) d.Kick(dx >= 0f ? 1 : -1, null, 6f);
            }
            foreach (var c in Crate.All.ToArray())
            {
                if (c == null || !c.Available || Mathf.Abs(c.transform.position.z) > 0.8f) continue;
                float dx = c.transform.position.x - fmLandX;
                if (Mathf.Abs(dx) < 1.0f) c.Kick(dx >= 0f ? 1 : -1, null);
            }
        }

        /// <summary>A hero who wasn't held for it and is standing where he comes down: shoved off (the enrage roar's
        /// push), so the two never stand inside each other.</summary>
        void FmShove(float r)
        {
            var hp = hero.transform.position;
            if (hero.IsDead || Mathf.Abs(hp.x - fmLandX) >= r || Mathf.Abs(hp.y - FmFloor) > 0.6f) return;
            fmShoved = true;
            hero.TakeHit(new HitInfo { damage = 4f, direction = hp.x >= fmLandX ? 1 : -1, knockback = 9f });
        }

        // ---------------------------------------------------------------- the fight

        void FmFight()
        {
            float dt = Time.deltaTime;
            // the crane's two men are the round's (the arena waits for them): brought in here, a moment before
            // UpdateCrane would bring them in itself, with the round's toughness
            if (atCrane && !craneMen && craneT + dt > 1.2f && director != null)
            {
                craneMen = true;
                var a = ArenaSpawn(EnemyType.Brawler, SpawnKind.Background);
                ComesInClear(a, SpawnKind.Background);
                // the piper at the end away from the box (the story's), unless the hero is standing in that doorway
                var door = pendantX > HookX ? SpawnKind.LeftDoor : SpawnKind.RightDoor;
                var dp = director.spawnPoints[(int)door];
                if (dp != null && Mathf.Abs(dp.position.x - hero.transform.position.x) < 2.6f)
                    door = door == SpawnKind.LeftDoor ? SpawnKind.RightDoor : SpawnKind.LeftDoor;
                var b = ArenaSpawn(EnemyType.Piper, door);
                if (a != null) fmMen.Add(a);
                if (b != null) fmMen.Add(b);
            }
            int was = bossPhase;
            float hp = foreman.Health / Mathf.Max(1f, foreman.maxHealth);
            bool craneDue = bossPhase == 1 && hp <= 0.66f;
            if (!craneDue) fmCraneDueAt = -1f;
            else if (fmCraneDueAt < 0f) fmCraneDueAt = Time.time;
            if (!craneDue || FmCanBreakOff()) UpdatePhases();
            if (was == 1 && bossPhase == 2) FmCraneBegun();
            UpdateHookSwing();
            UpdateLoads();
            UpdateCranePendant(dt);
        }

        /// <summary>He breaks off for the crane only from his feet (not down, not holding him or held, on the floor),
        /// and with a way to the box that doesn't go through the hero (or once he's waited long enough for one).</summary>
        bool FmCanBreakOff()
        {
            var e = foreman;
            if (e.IsDown || e.HoldingHero || e.Held || e.Carried || !e.Grounded || hero.IsGrabbed) return false;
            if (Mathf.Abs(e.transform.position.y - FmFloor) > 0.08f) return false;
            float story = hero.transform.position.x < HookX ? 61.0f : 51.0f;
            return FmBoxGood(story) || FmBoxGood(story > HookX ? 51.0f : 61.0f) || Time.time - fmCraneDueAt > 3f;
        }

        /// <summary>A control box at x he can run to without going through the hero, and far enough from him that
        /// there's a run for the hero to make.</summary>
        bool FmBoxGood(float x)
        {
            float stand = x - Mathf.Sign(x - HookX) * 0.35f;                 // where UpdateCrane stands him at the box
            return !FmCrosses(x) && Mathf.Abs(hero.transform.position.x - stand) >= 2.5f;   // (out of the 2.3 m that reaches him)
        }

        /// <summary>Would his run to a box at x go through the hero?</summary>
        bool FmCrosses(float x)
        {
            float fx = foreman.transform.position.x, hx = hero.transform.position.x;
            return Mathf.Abs(hx - fx) > 0.3f && (hx - fx) * (x - hx) > 0f;
        }

        /// <summary>BeginCrane put the box at the far end from the hero; if that run goes through him, the box hangs at
        /// the other end (never through him: cornered, he reaches it and is caught there at once), and if it leaves the
        /// hero no run to make while the other end does, there too.</summary>
        void FmCraneBegun()
        {
            float other = pendantX > HookX ? 51.0f : 61.0f;
            bool swap = FmCrosses(pendantX) ? !FmCrosses(other) : !FmBoxGood(pendantX) && FmBoxGood(other);
            if (!swap) return;
            pendantX = other;
            BuildPendant(other);
        }

        /// <summary>He's down (or the run is): the crane settles as it does at the story's end (CraneSettles), the
        /// swing carried on as a free one, a load in the air never coming down, the box back on its cable.</summary>
        void FmSettle()
        {
            if (!fmSettling)
            {
                fmSettling = true;
                atCrane = false;
                if (hook != null)
                {
                    float now = Time.time, idle0 = 0.06f * Mathf.Sin(now * 1.3f), idle1 = 0.06f * Mathf.Sin((now + 0.02f) * 1.3f);
                    float sw0 = HookSwingAngle(now) - idle0, sw1 = HookSwingAngle(now + 0.02f) - idle1;
                    hookBump += sw0;
                    hookBumpV += (sw1 - sw0) / 0.02f * Mathf.Sqrt(9.8f / Mathf.Max(1f, hookLen)) / 2.4f;
                }
                hookSwingFrom = -1f;
                if (hookR != null) hookR.material.color = FmHookGrey;
                for (int i = loads.Count - 1; i >= 0; i--)
                {
                    var l = loads[i];
                    if (l.tr == null) { loads.RemoveAt(i); continue; }
                    if (l.restAt < 0f) { Destroy(l.tr.gameObject); loads.RemoveAt(i); }
                    else l.restAt = Mathf.Min(l.restAt, Time.time);
                }
            }
            float dt = Time.deltaTime;
            if (hook != null && hook.gameObject.activeSelf && (bossLive || bossT >= FmLand))
            {
                hookLen = Mathf.MoveTowards(hookLen, HookLen, 0.5f * dt);
                HookTick(0.06f * Mathf.Sin(Time.time * 1.3f), dt);
            }
            UpdateLoads();
            UpdateCranePendant(dt);
        }

        // ================================================================== on screen

        /// <summary>Fight mode's Foreman on screen (StoryForeman.ForemanGUI hands over here in fight mode): the line of
        /// his entrance (the arena draws no subtitles of its own) and his health across the top with the story's two
        /// marks, kept clear of the arena's score and round in the corner.</summary>
        void ForemanArenaGUI(float w, float h)
        {
            if (phase != Phase.Arena || !fmCame) return;
            if (fmLine != null && subLine == fmLine && SubActive) DrawSubtitle(w, h, barsPx * h / 720f);
            if (!bossLive || foreman == null || !foreman.Alive || arBossDown) return;
            float bw = Mathf.Min(460f, w * 0.4f), y = 96f, bh = 14f;
            float x = Mathf.Max(24f, Mathf.Min((w - bw) * 0.5f, w - 350f - bw));
            float hp = Mathf.Clamp01(foreman.Health / Mathf.Max(1f, foreman.maxHealth));
            cap.alignment = TextAnchor.LowerLeft;
            cap.normal.textColor = Color.white;
            GUI.Label(new Rect(x, y - 30, bw, 28), Spaced("THE FOREMAN"), cap);
            cap.alignment = TextAnchor.LowerRight;
            string phaseName = bossPhase >= 3 ? "III · BARE HANDS" : bossPhase == 2 ? "II · THE CRANE" : "I · THE CROWBAR";
            cap.normal.textColor = bossPhase >= 3 ? new Color(1f, 0.25f, 0.2f, 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 8f)) : new Color(1f, 1f, 1f, 0.7f);
            GUI.Label(new Rect(x, y - 30, bw, 28), phaseName, cap);
            cap.alignment = TextAnchor.MiddleLeft;
            Fill(new Rect(x - 2, y - 2, bw + 4, bh + 4), new Color(0f, 0f, 0f, 0.6f));
            Fill(new Rect(x, y, bw, bh), new Color(0.2f, 0.02f, 0.03f, 0.75f));
            Fill(new Rect(x, y, bw * hp, bh), foreman.Enraged ? new Color(1f, 0.2f, 0.1f) : new Color(0.75f, 0.06f, 0.07f));
            Fill(new Rect(x + bw * 0.66f - 1.5f, y - 4, 3, bh + 8), new Color(1f, 1f, 1f, 0.9f));      // the crane
            Fill(new Rect(x + bw * 0.33f - 1.5f, y - 4, 3, bh + 8), new Color(1f, 1f, 1f, 0.9f));      // bare hands
        }
    }
}
