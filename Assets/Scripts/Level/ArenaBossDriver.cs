using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>FIGHT MODE: THE DRIVER's set piece on his own ground, the crossroads (StoryArena, the campaign's last round): the
    /// story's S4 (StoryStreet) without the story around it.
    ///   · GROUND: zone 3 as the story sets it up after a defeat (its walls, the stalled bus at the far end, its ways in,
    ///     him at the near end, released), none of the story's men; the black car parked out of sight, ready.
    ///   · ARRIVAL (about three seconds): the bars; the black car screeches in along the kerb (in game time, so the
    ///     arena's slow-motion entrance has it), stops hard, he gets out on the pavement side and strides into the lane
    ///     with one short line; his name in the bar meanwhile. The hero is held for this only: on his feet where he was
    ///     (set back from the car if he's up by it, as the story does, so the Driver walks up to him and never into him;
    ///     the cut to the car hides the change), and gets his controls back as the bars go.
    ///   · I THE BOXER, II THE TIRE IRON (at 60%: from the boot), III THE CAR (at 30%: he drives it at him, DIVE CLEAR, the
    ///     crash into the railway's last pier), IV BARE HANDS: the story's own beats (TireIron, TheCar, DiveClear,
    ///     ThrownAside, KeepClearOfWreck). Each starts only with him on his feet (never pulled out of a fall into a run),
    ///     never while another is playing, never once the arena's finale holds him, and runs inside one coroutine so
    ///     DriverClear can stop all of it. On the way to his car he gets past the hero on the road side (never through
    ///     him), and to the boot by a line clear of the lights' post; in the car his (hidden) body rides with it, so the
    ///     fight camera frames the car and its crash; bodies lying in its path are thrown aside; the dive is caught
    ///     whichever script reads the swipe first.
    ///   · his last blow is the arena's (Enemy.StoryFinale stays ArenaBossFinale): no story finale, no question.
    ///   · CLEAR: the car parked away again (straight, uncrumpled), the wreck's limits given back, every flag reset, his
    ///     body gone, so the next time round (rounds 3, 6, 9 ...) starts clean and nothing of his is left elsewhere.
    /// StoryIntro.OnGUI hands fight mode's screen to the arena before the street's own drawing (StreetGUI), so his name
    /// card, the car's prompt and his phase bar are drawn from here (ArenaDriverHud); his lines are the arena's (ArenaGUI
    /// draws every subtitle).</summary>
    public partial class StoryIntro
    {
        /// <summary>His door from the car's middle when it's parked: the pavement side, by the front, clear of the lights' post.</summary>
        static readonly Vector3 DvDoor = new Vector3(-0.3f, 0f, 1.5f);
        /// <summary>Where he steps into the lane off the pavement (the lights' post at 121 a metre to his right).</summary>
        const float DvLaneX = 120.4f;
        static readonly string[] DvLines = { "Let's see what's left of you.", "You again? Get out of my road.", "Still standing. Not for long." };

        bool dvOn, dvBusy, dvHeld, dvShot, dvLimits, dvPromptSeen, dvPromptGrounded;
        int dvRun, dvVisits;
        Coroutine dvBeat;
        float dvCardAt = -1f, dvCardOut = -1f;
        Renderer dvSkin;
        GameObject dvBody;
        ArenaDriverHud dvHud;
        readonly HashSet<GameObject> dvTossed = new HashSet<GameObject>();

        bool DvHidden => dvSkin != null && !dvSkin.enabled;

        // ================================================================ the four hooks

        /// <summary>The crossroads ready for the round: the story's zone 3 (walls, ways in, him placed and released), no
        /// story men, the car away and ready.</summary>
        bool DriverGround()
        {
            DriverClear();
            int keep = StreetCheckpoint;                     // (fight mode leaves the story's checkpoint as it was)
            StartStreetZone(3, true);
            StreetCheckpoint = keep;
            return true;
        }

        /// <summary>His men are down: he comes in his car. His Enemy (the arena adds him, his name, the slow motion).</summary>
        Enemy DriverSetPiece(float strength)
        {
            if (director == null || hero == null) return null;
            DriverClear();                                   // (nothing of a last time left: flags, the car, a body)
            var park = new Vector3(StreetPlan.DriverCarX, 0f, StreetPlan.DriverCarZ);
            SpawnDriver(park + DvDoor);
            Enemy.StoryFinale = EndIt(ArenaBossFinale);             // SpawnDriver gives his last blow to the story's finale: it's the arena's
            if (driver == null) return null;
            driver.SetMaxHealth(driver.maxHealth * Mathf.Max(0.2f, strength));      // the story's (0.85 of a brute's), as the round makes him
            dvBody = driver.gameObject;
            dvSkin = driver.GetComponentInChildren<SkinnedMeshRenderer>();          // his body: Hide turns it off in the car
            if (dvSkin == null)
                foreach (var r in driver.GetComponentsInChildren<Renderer>())
                    if (!(r is TrailRenderer) && !(r is LineRenderer)) { dvSkin = r; break; }
            driver.Hide(true);                               // at the wheel
            driverStage = 0;
            dvOn = true;
            HeroController.Did -= DvHeroDid;
            HeroController.Did += DvHeroDid;
            if (dvHud == null)
            {
                dvHud = GetComponent<ArenaDriverHud>();
                if (dvHud == null) dvHud = gameObject.AddComponent<ArenaDriverHud>();
            }
            dvHud.story = this;
            string line = DvLines[dvVisits % DvLines.Length];
            dvVisits++;
            DvStart(DvArrival(line));
            return driver;
        }

        /// <summary>Every frame while he's in: his phases (the story's UpdateDriver, guarded), the car's run.</summary>
        void DriverTick()
        {
            if (!dvOn || driver == null) return;
            if (carWrecked) KeepClearOfWreck();
            if (driverStage == 3)
            {
                DvRideInCar();
                DvClearPath();
                DvDiveInput();
            }
            if (dvBusy || !driver.Alive || driver.Health <= 1.01f) return;       // a beat playing; or the arena's finale holds him (FinalBlow: 1)
            if (driverStage < 1 || driverStage > 4) return;
            if (driver.Puppeted || DvHidden) { DvUnstick(); return; }            // (no beat has him: never left standing in a pose)
            if (driverStage > 2) return;
            if (!driver.Grounded || driver.IsDown || driver.Stunned) return;     // on his feet first
            float hp = driver.HealthFraction;
            if (driverStage == 1 && hp <= 0.6f) { driverStage = 2; DvStart(DvToTheBoot()); }
            else if (driverStage == 2 && hp <= 0.3f && driver.DriverPhase == 2) { driverStage = 3; dvLimits = true; DvStart(DvToTheCar()); }
        }

        /// <summary>Everything of his put back (safe at any time, set up or not): his beats stopped, the hero and the camera
        /// let go, the car parked away straight and whole, the wreck's limits, the flags, his body.</summary>
        void DriverClear()
        {
            dvRun++;
            if (dvBeat != null) { StopCoroutine(dvBeat); dvBeat = null; }
            dvBusy = false;
            HeroController.Did -= DvHeroDid;
            DvLetGo();
            if (dvLimits && hero != null) SetArena(SZ0(3) + 0.6f, StreetPlan.LaneX1);
            dvLimits = false;
            carPrompt = carDodged = carWrecked = false;
            dvPromptSeen = false;
            carSwerveEnd = 113.5f;
            driverStage = 0;                                 // (also lets the railway's train run again)
            if (carPivot != null)
            {
                carPivot.position = new Vector3(400f, 0f, StreetPlan.DriverCarZ);     // out of sight, as FindStreetProps leaves it
                carPivot.rotation = Quaternion.identity;
                carPivot.localScale = Vector3.one;
            }
            if (dvBody != null) Destroy(dvBody);
            dvBody = null;
            dvSkin = null;
            driver = null;
            dvTossed.Clear();
            dvOn = false;
            dvCardAt = dvCardOut = -1f;
        }

        // ================================================================ the arrival

        IEnumerator DvArrival(string line)
        {
            var park = new Vector3(StreetPlan.DriverCarX, 0f, StreetPlan.DriverCarZ);
            var from = park + Vector3.right * 26f;
            // the hero, held for the arrival only: on his feet where he was, set back if he's up by the car (its shot
            // can't see x < 113), facing it. The bars and the cut to the car hide the change (a fall, a jump, a swing).
            if (TimeController.Instance != null) TimeController.Instance.Clear();   // (his men's slow motion: the arena's entrance comes now)
            hero.EndRampage();
            hero.CinePuppet();
            dvHeld = true;
            var hp = hero.transform.position;
            hero.CinePose(new Vector3(Mathf.Clamp(hp.x, SZ0(3) + 1.2f, 113f), 0f, 0f));
            hero.SetFacing(1);
            if (hero.body != null && hero.body.Has("idle")) hero.body.Play("idle", 0.1f);
            if (cam != null) cam.CancelOrbit();
            dvShot = true;
            barsPx = 92f;
            dvCardAt = Time.unscaledTime;
            dvCardOut = -1f;
            if (carPivot != null) { carPivot.position = from; carPivot.rotation = Quaternion.Euler(0f, 180f, 0f); carPivot.localScale = Vector3.one; }
            Sound.Play(Sfx.CarRev, 1f, park + Vector3.right * 20f);
            // in along the kerb and hard on the brakes: in game time, so the arena's slow motion has it (and never more
            // than 2.4 real seconds, whatever holds time)
            const float driveIn = 0.8f;
            float g = 0f, real = 0f;
            while (true)
            {
                float u = Mathf.Clamp01(Mathf.Max(g / driveIn, real / 2.4f));
                float k = 1f - Mathf.Pow(1f - u, 2.2f);
                var cp = Vector3.Lerp(from, park, k);
                if (carPivot != null) carPivot.position = cp;
                driver.PuppetPose(cp + DvDoor);                                    // in it: the camera after the shot knows where he is
                EndShot(new Vector3(112f, 1.3f, -9.5f), new Vector3(Mathf.Lerp(130f, StreetPlan.DriverCarX, k), 1.0f, -2f), 40f);
                if (u >= 1f) break;
                yield return null;
                g += Time.deltaTime;
                real += StoryDt;
            }
            if (cam != null) cam.Shake(0.06f, 0.3f);
            Sound.Play(Sfx.CarDoor, 0.9f, park);
            // out on the pavement side, over the car's roof in the shot, and into the lane at a stride, saying his piece
            driver.PuppetPose(park + DvDoor);
            driver.SetFacing(-1);
            driver.Hide(false);
            dvCardOut = Time.unscaledTime;
            driver.PuppetPlay("walk", 0.12f, 1.5f);                              // (the story's walk: 1.15 for 1.45 m/s)
            Sound.Play(Sfx.Cloth, 0.8f, driver.Chest);
            Say("THE DRIVER", line, 2.2f, HeadOf(driver));
            yield return StrollPath(driver, driver.PuppetPose, new[] { new Vector3(DvLaneX, 0f, 0f) }, 1.9f, StreetGround, false,
                                    () => EndShot(new Vector3(StreetPlan.DriverCarX - 9f, 1.4f, -5.5f), driver.transform.position + Vector3.up * 1.4f, 36f), -1);
            driver.PuppetPlay("idle", 0.2f);                                      // the guard comes up
            DvLetGo();
            driver.PuppetRelease();
            driver.Passive = false;
            driverStage = 1;
            ShowStreetBanner("I  ·  THE BOXER");
        }

        /// <summary>The arrival's hold on the hero and the camera let go.</summary>
        void DvLetGo()
        {
            if (dvShot)
            {
                dvShot = false;
                barsPx = 0f;
                if (cam != null) cam.Scripted(Vector3.zero, Vector3.zero, 0f);
            }
            if (dvHeld)
            {
                dvHeld = false;
                if (hero != null) { hero.CineRelease(); hero.runSpeed = runSpeed; }
            }
        }

        // ================================================================ his phases

        IEnumerator DvToTheBoot() { yield return DvToHisCar(true); yield return TireIron(); }
        IEnumerator DvToTheCar() { yield return DvToHisCar(false); yield return TheCar(); }

        /// <summary>Before a beat takes him to his car (the boot, his door: both at the far end): past the hero on the road
        /// side if he's in the way, and for the boot up the lane to 117.5 first, so his line to the kerb behind the car
        /// clears the lights' post at 121 by more than a body's width.</summary>
        IEnumerator DvToHisCar(bool boot)
        {
            var d = driver.transform.position;
            var h = hero.transform.position;
            var pts = new List<Vector3>();
            float x = d.x;
            if (d.x < h.x + 0.4f && Mathf.Abs(h.z) < 0.9f)
            {
                x = Mathf.Min(h.x + 1.0f, StreetPlan.LaneX1 - 0.2f);
                pts.Add(new Vector3(d.x + 0.25f, 0f, -1.1f));
                pts.Add(new Vector3(x, 0f, -1.1f));
            }
            if (boot && x < 117f) pts.Add(new Vector3(117.5f, 0f, -0.6f));
            if (pts.Count == 0) yield break;
            driver.Puppet();
            driver.PuppetPlay("run", 0.15f, 0.95f);                              // (the story's run: 0.8 for 3.2 m/s)
            yield return StrollPath(driver, driver.PuppetPose, pts.ToArray(), 3.8f, StreetGround, false);
        }

        /// <summary>At the wheel (hidden) his body rides with the car, so the fight camera frames it and its crash.</summary>
        void DvRideInCar()
        {
            if (carPivot == null || !DvHidden || !driver.Puppeted) return;
            var p = carPivot.position;
            driver.PuppetPose(new Vector3(p.x, 0f, p.z));
        }

        /// <summary>Bodies lying in the car's way are thrown aside onto the pavement as it reaches them (never driven through).</summary>
        void DvClearPath()
        {
            if (carWrecked || carPivot == null || carPivot.position.x > StreetPlan.DriverCarX - 0.3f) return;
            foreach (var c in Enemy.Corpses)
            {
                if (c == null || c == dvBody || dvTossed.Contains(c)) continue;
                var p = c.transform.position;
                if (!CarTouches(p) && !CarTouches(p + Vector3.right * 0.8f)) continue;   // (where it lies, or where the car is a moment from)
                dvTossed.Add(c);
                StartCoroutine(DvToss(c.transform, dvRun));
            }
        }

        IEnumerator DvToss(Transform t, int run)
        {
            var p0 = t.position;
            var p1 = new Vector3(p0.x - 1.3f, p0.y, Mathf.Max(p0.z, 0f) + 1.7f);    // ahead of it and over, clear of its flank (z 0.85 at most)
            Sound.Play(Sfx.PunchHeavy, 0.8f, p0, 0.7f);
            float u = 0f;
            while (true)
            {
                u = Mathf.Min(1f, u + Time.deltaTime / 0.42f);
                var q = Vector3.Lerp(p0, p1, 1f - (1f - u) * (1f - u));
                q.y = p0.y + Mathf.Sin(u * Mathf.PI) * 0.5f;
                t.position = q;
                if (u >= 1f) break;
                yield return null;
                if (t == null || run != dvRun) yield break;
            }
            Sound.Play(Sfx.BodyFall, 0.7f, p1);
        }

        /// <summary>DIVE CLEAR, whichever script reads his swipe first: here (before his Update takes it), his own dodge as
        /// it starts (DvHeroDid), a jump at it; the story's TheCar reads it too.</summary>
        void DvDiveInput()
        {
            if (!carPrompt || carDodged) { dvPromptSeen = false; return; }
            if (hero == null || hero.IsDead || hero.CinematicLock) return;
            if (!dvPromptSeen) { dvPromptSeen = true; dvPromptGrounded = hero.Grounded; }
            var gi = GestureInput.Instance;
            var c = gi != null ? gi.Peek() : Command.None;
            bool asked = c == Command.DodgeLeft || c == Command.DodgeRight || c == Command.DodgeForward || c == Command.JumpKick || c == Command.ThrowWeapon || c == Command.RollLeft || c == Command.RollRight;
            if (asked) gi.Next();
            else if (!(dvPromptGrounded && !hero.Grounded)) return;             // (or he jumped at it: his own Update took the swipe)
            carDodged = true;
            StartCoroutine(DiveClear());
        }

        void DvHeroDid(string what)
        {
            if (this == null) { HeroController.Did -= DvHeroDid; return; }      // (a scene gone)
            if ((!dvOn && !sqRaidOn) || !carPrompt || carDodged) return;
            if (what != "dodge" && what != "sidestep" && what != "evade" && what != "armed_slip" && what != "dive" && what != "throw" && what != "roll") return;
            carDodged = true;                                                    // the car misses him from now
            StartCoroutine(DvDiveSoon());
        }

        IEnumerator DvDiveSoon()
        {
            yield return null;                                                   // his own move has begun (his Update told us): the dive takes over
            if ((dvOn || sqRaidOn) && carDodged) yield return DiveClear();
        }

        /// <summary>Unhooked when the scene goes (ArenaDriverHud.OnDestroy).</summary>
        internal void DriverUnhook() => HeroController.Did -= DvHeroDid;

        // ================================================================ the beats' runner

        void DvStart(IEnumerator beat)
        {
            dvBusy = true;
            dvBeat = StartCoroutine(DvRunBeat(beat, dvRun));
        }

        /// <summary>A beat and every coroutine it yields, run in this one coroutine: DriverClear stops all of it at once,
        /// and a beat that breaks (it shouldn't) leaves nothing half-done.</summary>
        IEnumerator DvRunBeat(IEnumerator beat, int run)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(beat);
            bool broke = false;
            while (stack.Count > 0)
            {
                if (run != dvRun) yield break;
                if (driver == null || hero == null) { broke = true; break; }
                var top = stack.Peek();
                bool more;
                try { more = top.MoveNext(); }
                catch (System.Exception ex) { Debug.LogException(ex); broke = true; break; }
                if (!more) { stack.Pop(); continue; }
                if (top.Current is IEnumerator inner) { stack.Push(inner); continue; }
                yield return top.Current;
            }
            if (run != dvRun) yield break;
            dvBusy = false;
            dvBeat = null;
            if (broke) DvRecover();
        }

        void DvRecover()
        {
            DvLetGo();
            carPrompt = false;
            if (driver == null || hero == null) return;
            if (driverStage == 0) { driverStage = 1; ShowStreetBanner("I  ·  THE BOXER"); }
            else if (driverStage == 2 && driver.DriverPhase != 2) { driver.ShowIron(true); driver.DriverPhase = 2; }
            else if (driverStage == 3)
            {
                driver.ShowIron(false);
                driver.DriverPhase = 3;
                driverStage = 4;
                SetArena(hero.arenaMinX, StreetPlan.LaneX1);
            }
            DvUnstick();
        }

        /// <summary>No beat has him but he's still posed or hidden: back on the lane, in the fight.</summary>
        void DvUnstick()
        {
            if (driver == null || hero == null) return;
            driver.Hide(false);
            if (!driver.Puppeted) return;
            var p = driver.transform.position;
            driver.PuppetPose(new Vector3(Mathf.Clamp(p.x, hero.arenaMinX + 0.5f, hero.arenaMaxX - 0.5f), 0f, 0f));
            driver.PuppetRelease();
        }

        // ================================================================ on screen

        /// <summary>DIVE CLEAR: the car is coming (his set piece, and the street's squads: SquadsStreet).</summary>
        void CarPromptGUI(float w, float h)
        {
            float now = Time.unscaledTime;
            if (carPrompt && !carDodged)
            {
                // the car is coming: SWIPE
                float a = 0.7f + 0.3f * Mathf.Sin(now * 14f);
                var r = new Rect(w * 0.5f - 230, h * 0.22f, 460, 96);
                Fill(r, new Color(0f, 0f, 0f, 0.75f));
                Fill(new Rect(r.x, r.y, 6, r.height), new Color(0.8f, 0.06f, 0.07f));
                big.fontSize = 52;
                big.normal.textColor = new Color(1f, 1f, 1f, a);
                GUI.Label(new Rect(r.x, r.y + 6, r.width, 56), Spaced("DIVE CLEAR"), big);
                big.fontSize = 72;
                cap.alignment = TextAnchor.MiddleCenter;
                cap.normal.textColor = new Color(1f, 1f, 1f, 0.85f);
                GUI.Label(new Rect(r.x, r.y + 62, r.width, 26), Application.isMobilePlatform ? "SWIPE  ANY WAY" : "Q  /  E  /  W  /  S", cap);
                cap.alignment = TextAnchor.MiddleLeft;
            }
        }

        /// <summary>Fight mode's screen for his set piece (ArenaDriverHud): his name in the bar while the car comes in, the
        /// car's prompt and his phase bar (the story's StreetGUI).</summary>
        internal void DriverArenaGUI()
        {
            if (!dvOn || phase != Phase.Arena || hero == null || arOver || TimeController.Paused) return;
            Styles();
            float boost = Application.isMobilePlatform ? 1.35f : 1.2f;
            float sc = Screen.height / 720f * boost;
            GUI.matrix = Matrix4x4.Scale(new Vector3(sc, sc, 1f));
            float w = Screen.width / sc, h = Screen.height / sc, bh = barsPx * (h / 720f);
            float now = Time.unscaledTime;
            // his name in the bottom bar as the car comes in (the way the story captions a place), gone as he gets out
            if (dvCardAt >= 0f && bh > 1f)
            {
                float a = Mathf.Clamp01((now - dvCardAt - 0.15f) / 0.35f);
                if (dvCardOut >= 0f) a *= 1f - Mathf.Clamp01((now - dvCardOut) / 0.3f);
                if (a > 0.01f)
                {
                    cap.normal.textColor = new Color(1f, 1f, 1f, 0.85f * a);
                    GUI.Label(new Rect(70, h - bh + (bh - 30) * 0.5f, w, 30), Spaced("THE DRIVER") + "     " + arArenaName, cap);
                    Fill(new Rect(70, h - bh + bh * 0.5f + 16, 40, 2), new Color(0.8f, 0.06f, 0.07f, a));
                }
            }
            CarPromptGUI(w, h);
            // his health and his phase, along the top under the pause and ? buttons (narrower than the story's: the arena's
            // score and round line take the top right, from w - 330)
            if (driver != null && driverStage >= 1 && driverStage <= 4 && driver.Alive && bh < 1f)
            {
                float bw = Mathf.Min(520f, w * 0.4f, Mathf.Max(220f, w - 680f)), x = (w - bw) * 0.5f, y = 96f;
                Fill(new Rect(x - 2, y - 2, bw + 4, 14), new Color(0f, 0f, 0f, 0.6f));
                Fill(new Rect(x, y, bw * driver.HealthFraction, 10), new Color(0.85f, 0.85f, 0.85f));
                Fill(new Rect(x + bw * 0.6f - 1, y - 3, 2, 16), new Color(0.8f, 0.06f, 0.07f));
                Fill(new Rect(x + bw * 0.3f - 1, y - 3, 2, 16), new Color(0.8f, 0.06f, 0.07f));
                cap.alignment = TextAnchor.MiddleCenter;
                cap.normal.textColor = new Color(1f, 1f, 1f, 0.9f);
                string ph = driverStage >= 4 ? "IV  ·  BARE HANDS" : driverStage == 3 ? "III  ·  THE CAR" : driverStage == 2 ? "II  ·  THE TIRE IRON" : "I  ·  THE BOXER";
                GUI.Label(new Rect(x, y - 30, bw, 26), Spaced("THE DRIVER") + "     " + ph, cap);
                cap.alignment = TextAnchor.MiddleLeft;
            }
            GUI.matrix = Matrix4x4.identity;
        }
    }

    /// <summary>Draws the Driver's set piece over fight mode's screen (StoryIntro.DriverArenaGUI), above the story's
    /// picture and the HUD, under the pause card (HudTop, -100).</summary>
    public class ArenaDriverHud : MonoBehaviour
    {
        public StoryIntro story;

        void OnGUI()
        {
            GUI.depth = -1;
            if (story != null) story.DriverArenaGUI();
        }

        void OnDestroy()
        {
            if (story != null) story.DriverUnhook();
        }
    }
}
