using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>Chapter 6 v3: KESSEL HILL, the ascent (docs/story/chapter6_fortress_v3.md). Eleven levels and the wall
    /// tower's passage, from the switchback road up to the observatory; then the roof and Voss (StoryFinale).
    /// The layout is KesselPlan (generated from tools/blender/kessel_plan.py, the same numbers the set is
    /// modelled on). Checkpoints: FortressCheckpoint 20 + the level.</summary>
    public partial class StoryIntro
    {
        readonly List<Enemy> kMen = new List<Enemy>();
        int kLevel = -1;
        bool kesselDark, bellCut, bellRung;
        Vector3 kSafe;                                        // where he last stood on a floor of this level
        int kSafeLevel = -1;
        float kClimbHintAt;
        float kx0, kx1, nextGust, nextBarrel, nextDrop, kBarkAt;
        readonly List<Enemy> kWatch = new List<Enemy>();
        readonly List<(Transform t, bool torn)> shoji = new List<(Transform, bool)>();
        Transform kPortA, kPortB;
        Vector3 kPortAUp, kPortBUp;

        static readonly string[] KesselBarks =
        {
            "The book! Get the book!", "Silas's place is mine!", "He's one man! ONE MAN!", "Boss is watching!",
            "Take it off his body!", "Whoever gets the book gets the chair!",
        };

        // ================================================================ the climb
        IEnumerator KesselAscent(int start)
        {
            kPortA = Find("KPortcullisA");
            kPortB = Find("KPortcullisB");
            if (kPortA != null) { kPortAUp = kPortA.position + Vector3.up * 4.2f; kPortA.position = kPortAUp; }
            if (kPortB != null) { kPortBUp = kPortB.position + Vector3.up * 4.2f; kPortB.position = kPortBUp; }
            for (int i = start; i < KesselPlan.Levels.Length; i++)
            {
                bool cut = i == start;
                switch (i)
                {
                    case 0: yield return KRoad(cut); break;
                    case 1: yield return KGreatStair(cut); break;
                    case 2: yield return KBarbican(cut); break;
                    case 3: yield return KPassage(cut); break;
                    case 4: yield return KWallWalk(cut); break;
                    case 5: yield return KWallTower(cut); break;
                    case 6: yield return KCourtyard(cut); break;
                    case 7: yield return KGallery(cut); break;
                    case 8: yield return KGreatHall(cut); break;
                    case 9: yield return KTowerStair(cut); break;
                    case 10: yield return KObservatory(cut); break;
                }
            }
            kLevel = -1;
            KesselCamera();
        }

        /// <summary>Into a level: its bounds, its checkpoint, its banner; at a resume the hero is put at its start.</summary>
        IEnumerator BeginLevel(int i, bool cut, float startX = float.NaN)
        {
            kLevel = i;
            FortressCheckpoint = 20 + i;
            var L = KesselPlan.Levels[i];
            kx0 = L.x0; kx1 = L.x1;
            kMen.Clear();
            phase = Phase.Fortress;
            fZone = i == 8 ? 4 : 10 + i;                              // 4: the hall (the Warden's phases run in UpdateFortress)
            SetArena(kx0, kx1);
            if (cut)
            {
                float sx = float.IsNaN(startX) ? kx0 + 1.4f : startX;
                hero.CinePose(new Vector3(sx, FloorAt(sx, L.y), 0f));
                hero.SetFacing(1);
                yield return FadeIn(0.4f);
            }
            if (director != null) director.ShowBanner($"{i + 1}  ·  {L.name}", 2.2f);
            hero.CineRelease();
            hero.runSpeed = runSpeed;
            barsPx = 0f;
            CineOff();
        }

        /// <summary>The floor's top under x, nearest to the height expected.</summary>
        static float FloorAt(float x, float near)
        {
            float best = near, bd = 99f;
            foreach (var p in KesselPlan.Platforms)
                if (p.Contains(x, 0.3f) && Mathf.Abs(p.y - near) < bd) { bd = Mathf.Abs(p.y - near); best = p.y; }
            // on a flight of stairs: the step's height there
            foreach (var s in KesselPlan.Stairs)
            {
                float lo = Mathf.Min(s.x0, s.x1), hi = Mathf.Max(s.x0, s.x1);
                if (x < lo || x > hi) continue;
                float y = Mathf.Lerp(s.y0, s.y1, (x - s.x0) / (s.x1 - s.x0));
                if (Mathf.Abs(y - near) < bd) { bd = Mathf.Abs(y - near); best = y; }
            }
            return best;
        }

        /// <summary>A few steps of his own (in depth too: to a wheel or a crank that stands behind the lane, and back),
        /// facing the way he goes, the walk's pace matched to the ground covered (no sliding).</summary>
        IEnumerator KWalkTo(Vector3 to, float secs)
        {
            var from = hero.transform.position;
            float d = Vector3.Distance(from, to);
            if (d < 0.02f) { hero.CinePose(to); yield break; }
            hero.LookAtXZ(to);
            hero.body.Play("walk", 0.15f, true, Mathf.Clamp(d / secs / 1.25f, 0.4f, 1.6f));    // the walk covers 1.25 m/s
            for (float t = 0f; t < secs; t += StoryDt)
            {
                if (SkipNow) break;
                hero.CinePose(Vector3.Lerp(from, to, t / secs));
                yield return null;
            }
            hero.CinePose(to);
            hero.body.Play(hero.body.Has("idle_loose") ? "idle_loose" : "idle", 0.2f);
        }

        /// <summary>CineCam.LowAngleArc, its lens low over this floor. (LowAngleArc puts the lens 0.25 over y 0, the
        /// street's ground: on Kessel Hill's raised floors that was metres under the stone, the hall's floor or the
        /// roof filling the frame.)</summary>
        static CineCam.Shot KLowArc(float floorY, Vector3 subject, float u, float r, float a0, float a1, float fov)
        {
            var s = CineCam.LowAngleArc(subject, u, r, a0, a1, fov);
            s.pos.y = floorY + 0.25f;
            return s;
        }

        /// <summary>A man of this level: placed on the floor at x, facing the hero.</summary>
        Enemy KMan(EnemyType t, float x, float nearY, bool watch = false, int face = 0)
        {
            if (director == null) return null;
            var e = director.SpawnScripted(t, SpawnKind.RightDoor);
            if (e == null) return null;
            e.arenaMinX = kx0; e.arenaMaxX = kx1;
            var at = new Vector3(x, FloorAt(x, nearY), 0f);
            int f = face != 0 ? face : (hero.transform.position.x < x ? -1 : 1);
            if (watch) { e.PostUnaware(at, f); kWatch.Add(e); }
            else e.PlaceAt(at, f);
            kMen.Add(e);
            return e;
        }

        bool KCleared() { kMen.RemoveAll(e => e == null || !e.Alive); return kMen.Count == 0; }

        IEnumerator KFight(System.Func<bool> extra = null)
        {
            Sound.Tension(true);
            Sound.Music(kesselDark ? "dark" : "fight", 0.55f, true, 1.0f);
            float clearAt = -1f;
            while (true)
            {
                if (KCleared() && (extra == null || extra()))
                {
                    if (clearAt < 0f) clearAt = Time.time;
                    if (Time.time - clearAt > 0.9f) break;
                }
                else clearAt = -1f;
                yield return null;
            }
            Sound.Tension(false);
            Sound.Music("storm", 0.45f, true, 3f);
            Sound.Play(Sfx.WaveClear, 0.6f);
            if (director != null) director.ShowBanner("CLEAR", 1.0f);
        }

        /// <summary>The play camera on Kessel Hill: where a level ends at a flight of stairs (its foot or its head, open
        /// set: more of the hill), the shot may see the lane on past the end. It stopped at the end's back-wall line,
        /// which left the lane's view ending 1.6 m inside the level: the hero, put 0.4 m in at a stair's foot (the tower
        /// stair, the wall walk, the great stair), stood half off the left of the screen with the empty flank of the
        /// stair filling the rest, and the men at the foot were cut off beside him. Off Kessel Hill: no slack.</summary>
        void KesselCamera()
        {
            bool on = kLevel >= 0 && hero != null;
            // and a man knocked down the flight against the level's limit there stops at it: there is no wall to splat on
            Enemy.OpenLimit = on ? (w, x) => StairAtEnd(x) : null;
            if (cam == null) return;
            if (!on) { cam.SetLaneSlack(0f, 0f); cam.LevelFraming(); return; }
            cam.LevelFraming(13f, 14.5f, 8f);
            cam.SetLaneSlack(StairAtEnd(hero.arenaMinX) ? 1.6f : 0f, StairAtEnd(hero.arenaMaxX) ? 1.6f : 0f);
        }

        static bool StairAtEnd(float x)
        {
            foreach (var s in KesselPlan.Stairs)
                if (x >= Mathf.Min(s.x0, s.x1) - 1.5f && x <= Mathf.Max(s.x0, s.x1) + 1.5f) return true;
            return false;
        }

        /// <summary>Every frame, while a level runs (from UpdateFortress).</summary>
        void UpdateKessel()
        {
            if (kLevel < 0 || hero == null || hero.IsDead) return;
            float floorY = KesselPlan.Levels[kLevel].y;
            float lowest = floorY;
            foreach (var p in KesselPlan.Platforms) if (p.x1 > kx0 && p.x0 < kx1 && p.x0 >= 280f) lowest = Mathf.Min(lowest, p.y);
            // and its stairs: the wall walk's level starts at the foot of the stair up from the passage (15.4, 7 m under
            // the walk). Without them, standing there read as a fall: he was put back with 10 damage every frame, and
            // the men coming down the stair to him were killed on the spot
            foreach (var st in KesselPlan.Stairs)
                if (Mathf.Max(st.x0, st.x1) > kx0 && Mathf.Min(st.x0, st.x1) < kx1) lowest = Mathf.Min(lowest, Mathf.Min(st.y0, st.y1));
            // and the stairs in the level (the wall walk is entered at the foot of its stair, 7 m below the walk)
            foreach (var s in KesselPlan.Stairs)
                if (Mathf.Max(s.x0, s.x1) > kx0 && Mathf.Min(s.x0, s.x1) < kx1) lowest = Mathf.Min(lowest, Mathf.Min(s.y0, s.y1));
            foreach (var e in kMen)
                if (e != null && e.Alive && e.transform.position.y < lowest - 4f)
                    e.Kill(new HitInfo { damage = 999f, direction = 1, knockdown = true, attacker = hero });
            // the last floor he stood on, a step in from its ends
            if (hero.Grounded && !hero.CinematicLock)
            {
                int on = LevelNav.PlatformAt(hero.transform.position);
                if (on >= 0)
                {
                    var P = KesselPlan.Platforms[on];
                    kSafe = new Vector3(Mathf.Clamp(hero.transform.position.x, P.x0 + 1f, P.x1 - 1f), P.y, 0f);
                    kSafeLevel = kLevel;
                }
            }
            if (hero.transform.position.y < lowest - 4f && !hero.CinematicLock)
            {
                // fallen out of the level (a missed jump, a shove off an edge): back where he last stood, a little hurt (it was
                // the level's start: a fall at its far end sent him back through a room he'd cleared)
                hero.TakeHit(new HitInfo { damage = 10f, direction = 1, knockback = 0f });
                if (hero.IsDead) return;                    // that was the last of him: the K.O., not a revival
                bool safe = kSafeLevel == kLevel && kSafe.x > hero.arenaMinX - 0.5f && kSafe.x < hero.arenaMaxX + 0.5f;
                hero.CinePose(safe ? kSafe : new Vector3(kx0 + 1.4f, FloorAt(kx0 + 1.4f, floorY), 0f));
                hero.CineRelease();
            }
            if (kMen.Count > 0 && !LessonHold && !Voice.Speaking && Time.unscaledTime > kBarkAt)
            {
                kBarkAt = Time.unscaledTime + Random.Range(7f, 12f);
                Say("THUG", KesselBarks[Random.Range(0, KesselBarks.Length)], 2.0f);
            }
            // by a ladder or a ledge with nobody near: how to go up it
            if (Time.unscaledTime > kClimbHintAt && hero.Grounded && !hero.CinematicLock && director != null && Time.unscaledTime > director.BannerUntil)
            {
                var hp = hero.transform.position;
                bool near = false;
                foreach (var e in Enemy.All) if (e != null && e.Alive && Mathf.Abs(e.transform.position.x - hp.x) < 5f) near = true;
                if (!near && LevelNav.LedgeFor(hp, LevelNav.PlatformAt(hp), 1.4f) >= 0)
                {
                    kClimbHintAt = Time.unscaledTime + 25f;
                    director.ShowBanner(Application.isMobilePlatform ? "SWIPE UP: CLIMB" : "W: CLIMB", 1.5f);
                }
            }
            switch (kLevel)
            {
                case 1: UpdateBarrels(); break;
                case 2: UpdateMurderHoles(); break;
                case 4: UpdateGusts(); break;
                case 6: UpdateBell(); break;
                case 7: UpdateShoji(); break;
            }
        }

        /// <summary>The wall behind the lane that blood lands on: the warehouse's; the house's papered one; none on the street
        /// (its shops stand 6 m back), in the park or on Kessel Hill (NaN).</summary>
        public float SplashWall(float hall) => chapter == 4 ? 4.15f : chapter == 3 || chapter == 5 || chapter == 6 ? float.NaN : hall;

        /// <summary>On to the next place, handed to the player. The fight over far from it, the empty ground between is cut
        /// (a dip to black): he's put a few steps short, so what the prompt names is on the screen. (From the road's end it
        /// said HOLD TO GO UP over 30 m of flat road with nothing up in sight.) A weapon lying on the way: he walks it.</summary>
        IEnumerator KWalkOn(float toX, float minX, float pace, string prompt)
        {
            const float Far = 9f, Short = 5.5f;
            float hx = hero.transform.position.x;
            bool lying = false;
            foreach (var w in WeaponPickup.All)
                if (w != null && w.transform.position.x > hx - 1f && w.transform.position.x < toX - Short + 0.5f) lying = true;
            if (toX - hx > Far && !lying && !hero.IsDead)
            {
                hero.CinePuppet();
                for (float t = 0f; t < 0.3f; t += StoryDt) { blackout = Mathf.Clamp01(t / 0.3f); yield return null; }
                blackout = 1f;
                float x = toX - Short;
                hero.CinePose(new Vector3(x, FloorAt(x, FloorAt(toX, hero.transform.position.y)), 0f));
                hero.SetFacing(1);
                hero.body.Play(hero.body.Has("idle_loose") ? "idle_loose" : "idle", 0f);
                yield return RealWait(0.15f);
                StartCoroutine(FadeIn(0.35f));
            }
            yield return PlayerWalk(toX, minX, pace, prompt);
        }

        // ================================================================ L1 the switchback road
        IEnumerator KRoad(bool cut)
        {
            yield return BeginLevel(0, cut, 302f);
            // two men on watch by the gang's truck (the stealth start), more down the road, two on the upper road
            KMan(EnemyType.Brawler, 327.5f, 0f, true, 1);
            KMan(EnemyType.Brawler, 333.0f, 0f, true, -1);
            var tx = KesselPlan.Truck.x;
            SetPiece.Make("THE HANDBRAKE", new Vector3(tx + 2.4f, 0f, 0f), h => StartCoroutine(TruckRolls()));
            if (director != null) director.ShowBanner("TWO BY THE TRUCK  ·  CROUCH (SWIPE DOWN, HOLD)  ·  OR TAP THE TRUCK'S CAB", 3.2f);
            // the rest come when the watch is gone
            while (kWatch.Exists(w => w != null && w.Alive && w.Unaware)) yield return null;
            KMan(EnemyType.Brawler, 340f, 0f); KMan(EnemyType.Runner, 342f, 0f);
            var a = KMan(EnemyType.Brawler, 330f, 3.4f); if (a != null) { a.ThrowsDown = true; Throwable.Spawn(PropKind.Stone, a.transform.position); }
            var b = KMan(EnemyType.Brawler, 336f, 3.4f); if (b != null) { b.ThrowsDown = true; Throwable.Spawn(PropKind.Stone, b.transform.position); }
            yield return KFight();
            kWatch.Clear();
            // up the switchback to the stair
            SetArena(kx0, KesselPlan.Levels[1].x0 + 2f);
            yield return KWalkOn(KesselPlan.Levels[1].x0 + 1.2f, kx0, 2.0f, Application.isMobilePlatform ? "HOLD TO CLIMB THE STAIR" : "HOLD  D  TO CLIMB THE STAIR");
        }

        IEnumerator TruckRolls()
        {
            var truck = Find("KTruck");
            if (truck == null) yield break;
            Sound.Play(Sfx.CarDoor, 1f, truck.position);
            yield return new WaitForSeconds(0.4f);
            Sound.Play(Sfx.Rumble, 1f, truck.position);
            if (director != null) director.AddStyle(200, "THE HANDBRAKE");
            var from = truck.position;
            float t = 0f;
            var hitAlready = new HashSet<Enemy>();
            // it rolls under the upper road and stops short of its end (x 322): further on it would roll out
            // through the retaining wall's end and into the boulders of the cliff behind the road (x 307..319)
            while (t < 2.4f)
            {
                t += Time.deltaTime;
                float u = t / 2.4f;
                truck.position = from + Vector3.left * (u * u * 4.8f);
                foreach (var e in Enemy.All.ToArray())
                {
                    if (e == null || !e.Targetable || hitAlready.Contains(e)) continue;
                    if (Mathf.Abs(e.transform.position.y - from.y) > 1f) continue;
                    float dx = e.transform.position.x - truck.position.x;
                    if (dx > -3.2f && dx < 3.2f)
                    {
                        hitAlready.Add(e);
                        e.TakeHit(new HitInfo { damage = 60f, direction = -1, knockback = 9f, knockdown = true, heavy = true, hitsDowned = true, attacker = hero });
                        Sound.Play(Sfx.BodyFall, 1f, e.Chest);
                    }
                }
                yield return null;
            }
            Sound.Play(Sfx.Crate, 1f, truck.position);
            if (cam != null) cam.Shake(0.2f, 0.3f);
        }

        // ================================================================ L2 the great stair
        IEnumerator KGreatStair(bool cut)
        {
            yield return BeginLevel(1, cut);
            // the reveal: craning back to show the stair, the tiny figure, the gate and the tower above
            hero.CinePuppet();
            barsPx = 92f;
            Strike(1f, 0.3f);
            var me = hero.transform.position;
            yield return Cut(3.2f, u => CineCam.DronePullAway(me + Vector3.up * 1.0f, u, 3f, 30f, 6f, 20f, 46f), 0.03f);
            barsPx = 0f;
            CineOff();
            hero.CineRelease();
            nextBarrel = Time.time + 2.5f;
            KMan(EnemyType.Brawler, 393f, 7.4f); KMan(EnemyType.Brawler, 408f, 11.4f);
            KMan(EnemyType.Runner, 410f, 11.4f); KMan(EnemyType.Grabber, 419f, 15.4f);    // the top of flight three (424 was past the level's end: he snapped back to 420)
            if (director != null) director.ShowBanner("BARRELS: SWIPE UP TO JUMP  ·  THE LIONS ARE COVER", 2.6f);
            yield return KFight(() => hero.transform.position.x > 412f);
            SetArena(kx0, KesselPlan.Levels[2].x0 + 2f);
            yield return KWalkOn(KesselPlan.Levels[2].x0 + 1.0f, kx0, 2.0f, Application.isMobilePlatform ? "HOLD TO CLIMB" : "HOLD  D  TO CLIMB");
        }

        void UpdateBarrels()
        {
            if (Time.time < nextBarrel || hero.transform.position.x > 418f) return;
            nextBarrel = Time.time + Random.Range(3.2f, 4.6f);
            StartCoroutine(RollBarrel());
        }

        /// <summary>The barrel coming down at him now (its lesson: StoryLessons).</summary>
        Transform barrelNow;

        IEnumerator RollBarrel()
        {
            var path = new[] { new Vector3(420f, 15.4f), new Vector3(412f, 11.4f), new Vector3(406f, 11.4f), new Vector3(396f, 7.4f), new Vector3(390f, 7.4f), new Vector3(380f, 3.4f), new Vector3(372f, 3.4f) };
            var b = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(b.GetComponent<Collider>());
            b.transform.localScale = new Vector3(0.7f, 0.45f, 0.7f);
            barrelNow = b.transform;
            b.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.16f, 0.15f, 0.14f) };
            Sound.Play(Sfx.Rumble, 0.8f, path[0]);
            var hit = new HashSet<Fighter>();
            for (int k = 0; k < path.Length - 1; k++)
            {
                var a = path[k]; var c = path[k + 1];
                float len = Vector3.Distance(a, c), t = 0f;
                while (t < len)
                {
                    t += Time.deltaTime * 5.5f;
                    var p = Vector3.Lerp(a, c, t / len) + Vector3.up * 0.4f;
                    b.transform.position = p;
                    b.transform.rotation = Quaternion.Euler(90f, 0f, -t * 160f);
                    // the hero: jumping clears it, a lion beside him shelters him
                    float hdx = hero.transform.position.x - p.x;
                    if (!hit.Contains(hero) && Mathf.Abs(hdx) < 0.5f && Mathf.Abs(hero.transform.position.y - (p.y - 0.4f)) < 0.7f && hero.Grounded && !NearLion(hero.transform.position.x))
                    {
                        hit.Add(hero);
                        hero.TakeHit(new HitInfo { damage = 12f, direction = -1, knockback = 4f, knockdown = true, heavy = true });
                    }
                    foreach (var e in Enemy.All.ToArray())
                    {
                        if (e == null || !e.Targetable || hit.Contains(e)) continue;
                        if (Mathf.Abs(e.transform.position.x - p.x) < 0.5f && Mathf.Abs(e.transform.position.y - (p.y - 0.4f)) < 0.7f)
                        {
                            hit.Add(e);
                            e.TakeHit(new HitInfo { damage = 25f, direction = -1, knockback = 4f, knockdown = true, heavy = true, attacker = hero });
                            if (director != null) director.AddStyle(80, "BARRELLED");
                        }
                    }
                    yield return null;
                }
            }
            Sound.Play(Sfx.Crate, 0.8f, b.transform.position);
            Object.Destroy(b);
        }

        static bool NearLion(float x)
        {
            foreach (var l in KesselPlan.Lion) if (Mathf.Abs(l.x - x) < 0.7f) return true;
            return false;
        }

        // ================================================================ L3 the barbican, the chain
        IEnumerator KBarbican(bool cut)
        {
            yield return BeginLevel(2, cut);
            nextDrop = Time.time + 3f;
            KMan(EnemyType.Brawler, 432f, 15.4f); KMan(EnemyType.Brawler, 438f, 15.4f);
            KMan(EnemyType.Runner, 441f, 15.4f); KMan(EnemyType.DoorMan, 436f, 15.4f);
            if (director != null) director.ShowBanner("STONES FROM THE HOLES ABOVE  ·  WATCH THE PALE CIRCLES", 2.4f);
            yield return KFight();
            // the drawbridge is up: the chain
            SetArena(kx0, 444f);
            yield return KWalkOn(KesselPlan.DrawbridgeChain.x - 0.2f, kx0, 2.0f, Application.isMobilePlatform ? "HOLD TO GO TO THE CHAIN" : "HOLD  D  TO GO TO THE CHAIN");
            hero.CinePuppet();
            barsPx = 92f;
            var c0 = new Vector3(KesselPlan.DrawbridgeChain.x, KesselPlan.DrawbridgeChain.y, 0f);
            // hand over hand up the chain (it runs from 443.2 on the forecourt to the room's window, 448.0 at 21.6), over
            // the moat and over the raised drawbridge (x 447.25..447.55, its top at 18.9), to hang from the sill: the
            // room's floor edge (448.0, 21.0). The V4 hang puts his root 0.22 short of an edge and 1.6 under its top
            // (tools/blender/v4_hang.py); hang_climb ends with him standing 0.26 past it. (A straight line to under the
            // chain's top went through the drawbridge, and the pull-up ended 0.48 m on, then snapped back.)
            var sill = new Vector3(KesselPlan.Platforms[5].x0, KesselPlan.Platforms[5].y, 0f);
            var climb = new[]
            {
                new Vector3(hero.transform.position.x, KesselPlan.Platforms[4].y, 0f),
                new Vector3(KesselPlan.Platforms[4].x1 - 0.1f, KesselPlan.Platforms[4].y, 0f),      // the forecourt's edge: off his feet
                new Vector3(sill.x - 0.6f, 19.46f, 0f),                                              // hanging under the chain
                new Vector3(sill.x - 0.22f, sill.y - 1.6f, 0f),                                      // hanging from the sill
            };
            hero.SetFacing(1);
            hero.body.Play(hero.body.Has("hang") ? "hang" : "idle", 0.2f);
            Sound.Play(Sfx.Chain, 1f, c0);
            yield return HoldTo("CLIMB THE CHAIN", 2.8f, u =>
            {
                hero.CinePose(AlongPath(climb, u, out _));
                if (Random.value < 0.03f) Sound.Play(Sfx.Chain, 0.6f, hero.transform.position);
            }, c0 + Vector3.up * 2f);
            hero.CinePose(climb[climb.Length - 1]);
            hero.body.Play(hero.body.Has("hang_climb") ? "hang_climb" : "idle", 0.1f);
            yield return RealWait(0.9f);
            hero.CinePose(sill + Vector3.right * 0.26f);
            barsPx = 0f;
        }

        void UpdateMurderHoles()
        {
            if (Time.time < nextDrop || KCleared()) return;
            nextDrop = Time.time + Random.Range(2.4f, 3.4f);
            Vector2 best = KesselPlan.MurderHoles[0];
            foreach (var m in KesselPlan.MurderHoles)
                if (Mathf.Abs(m.x - hero.transform.position.x) < Mathf.Abs(best.x - hero.transform.position.x)) best = m;
            StartCoroutine(DropStone(new Vector3(best.x + Random.Range(-0.4f, 0.4f), best.y, 0f)));
        }

        IEnumerator DropStone(Vector3 at)
        {
            FallingThings.Warn(at.x, at.y, 0.9f, 1.2f + 6.2f / 20f);
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(ring.GetComponent<Collider>());
            ring.transform.position = at + Vector3.up * 0.02f;
            ring.transform.localScale = new Vector3(1.6f, 0.01f, 1.6f);
            var rm = new Material(Shader.Find("Sprites/Default")) { color = new Color(0.9f, 0.9f, 0.92f, 0.35f) };
            ring.GetComponent<Renderer>().sharedMaterial = rm;
            Sound.Play(Sfx.Crawl, 0.6f, at + Vector3.up * 6f);       // grit falling
            float t = 0f;
            while (t < 1.2f) { t += Time.deltaTime; rm.color = new Color(0.9f, 0.9f, 0.92f, 0.2f + 0.3f * Mathf.Sin(t * 18f) * 0.5f + 0.15f); yield return null; }
            Object.Destroy(ring);
            var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(s.GetComponent<Collider>());
            s.transform.localScale = new Vector3(0.6f, 0.45f, 0.5f);
            s.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.32f, 0.31f, 0.3f) };
            float y = at.y + 6.5f;
            while (y > at.y + 0.3f) { y -= FallingThings.Dt * 20f; s.transform.position = new Vector3(at.x, y, 0f); yield return null; }
            Sound.Play(Sfx.PunchHeavy, 1f, at);
            if (cam != null) cam.Shake(0.08f, 0.12f);
            if (Mathf.Abs(hero.transform.position.x - at.x) < 0.9f && Mathf.Abs(hero.transform.position.y - at.y) < 0.8f)
                hero.TakeHit(new HitInfo { damage = 14f, direction = hero.Facing, knockback = 1f, knockdown = true, heavy = true });
            foreach (var e in Enemy.All.ToArray())
                if (e != null && e.Targetable && Mathf.Abs(e.transform.position.x - at.x) < 0.9f && Mathf.Abs(e.transform.position.y - at.y) < 0.8f)
                {
                    e.TakeHit(new HitInfo { damage = 30f, direction = 1, knockback = 1f, knockdown = true, heavy = true, attacker = hero });
                    if (director != null) director.AddStyle(120, "FROM THEIR OWN WALL");
                }
            if (InkFx.Instance != null) InkFx.Instance.Splash(at, Vector3.up, 12, new Color(0.4f, 0.4f, 0.4f));
            Object.Destroy(s, 0.6f);
        }

        // ================================================================ L4 the gate passage
        IEnumerator KPassage(bool cut)
        {
            if (!cut)
            {
                // down through the murder hole into the passage
                hero.CinePuppet();
                var hole = new Vector3(KesselPlan.MurderHoleDrop.x, KesselPlan.MurderHoleDrop.y, 0f);
                hero.CinePose(hole);
                yield return Cut(0.8f, u => Static(new Vector3(hole.x - 2.4f, 16.5f, -2.4f), hero.transform.position + Vector3.up * 0.8f, 50f), 0.02f,
                    u => hero.CinePose(Vector3.Lerp(hole, new Vector3(hole.x, 15.4f, 0f), u * u)));
                hero.body.Play(hero.body.Has("land_heavy") ? "land_heavy" : "idle", 0.05f);
                Sound.Play(Sfx.Land, 1.2f, hero.transform.position);
            }
            yield return BeginLevel(3, cut, cut ? 451f : float.NaN);
            // both gates slam down: the killing ground
            yield return Slam(kPortA, kPortAUp);
            yield return Slam(kPortB, kPortBUp);
            Say("VOICE, FROM ABOVE", "He's in. Close it.", 2.2f);
            KMan(EnemyType.Brawler, 462f, 15.4f); KMan(EnemyType.Grabber, 466f, 15.4f);
            KMan(EnemyType.Runner, 456f, 15.4f); KMan(EnemyType.Brawler, 468f, 15.4f);
            SetArena(449.6f, 470.4f);
            yield return KFight();
            // the windlass
            yield return KWalkOn(KesselPlan.Windlass.x - 0.5f, 449.6f, 1.8f, Application.isMobilePlatform ? "HOLD TO GO TO THE WINDLASS" : "HOLD  D  TO GO TO THE WINDLASS");
            hero.CinePuppet();
            // it stands behind the lane (its spokes turn in the plane z 1.6, the hub 1.0 up): he steps back to it and
            // faces it, his hands on the spokes, not heaving at the air in front of it
            var hub = new Vector3(KesselPlan.Windlass.x, KesselPlan.Windlass.y + 1.0f, 1.6f);
            yield return KWalkTo(new Vector3(hub.x, KesselPlan.Windlass.y, 0.98f), 0.9f);
            hero.LookAtXZ(hub);
            hero.body.Play(hero.body.Has("push") ? "push" : "idle", 0.15f);
            // framed on him at the wheel AND the gate it lifts (the play camera kept him at the screen's edge with the
            // portcullis cut off beyond it)
            var gateShot = new CineCam.Shot(new Vector3(KesselPlan.PortcullisBack.x - 0.2f, 18.2f, -7.5f),
                new Vector3(KesselPlan.PortcullisBack.x - 0.4f, 18.0f, 1.0f), 46f);
            Cine(gateShot);
            yield return MashTo("HEAVE THE WINDLASS", 16, u =>
            {
                Cine(gateShot);
                if (kPortB != null) kPortB.position = Vector3.Lerp(kPortBUp - Vector3.up * 4.2f, kPortBUp, u);
                if (Random.value < 0.1f) Sound.Play(Sfx.Chain, 0.6f, kPortB != null ? kPortB.position : hero.transform.position);
            });
            Sound.Play(Sfx.Latch, 1f, hero.transform.position);
            yield return KWalkTo(new Vector3(hub.x, KesselPlan.Windlass.y, 0f), 0.8f);          // back to the lane
            CineOff();
            hero.SetFacing(1);
            SetArena(449.6f, KesselPlan.Levels[4].x0 + 2f);
            hero.CineRelease();
            yield return KWalkOn(KesselPlan.Levels[4].x0 + 1.2f, 449.6f, 2.0f, Application.isMobilePlatform ? "HOLD TO GO UP TO THE WALL" : "HOLD  D  TO GO UP TO THE WALL");
        }

        IEnumerator Slam(Transform port, Vector3 up)
        {
            if (port == null) yield break;
            float y0 = up.y, y1 = up.y - 4.2f, t = 0f;
            while (t < 0.32f) { t += Time.deltaTime; port.position = new Vector3(up.x, Mathf.Lerp(y0, y1, t / 0.32f), up.z); yield return null; }
            Sound.Play(Sfx.MetalClang, 1.2f, port.position, 0.7f);
            if (cam != null) cam.Shake(0.25f, 0.3f);
            if (InkFx.Instance != null) InkFx.Instance.Splash(port.position, Vector3.up, 16, new Color(0.9f, 0.9f, 0.9f));
        }

        // ================================================================ L5 the wall walk
        IEnumerator KWallWalk(bool cut)
        {
            yield return BeginLevel(4, cut);
            nextGust = Time.time + 6f;
            // men from both towers
            KMan(EnemyType.Brawler, 484f, 22.4f, false, 1); KMan(EnemyType.Brawler, 514f, 22.4f);
            KMan(EnemyType.Runner, 516f, 22.4f);
            yield return KFight();
            // THE FIRST SWORDSMAN: out of the far tower. Beat him, take his blade.
            var s = KMan(EnemyType.Swordsman, 517f, 22.4f);
            if (s != null) s.SetMaxHealth(60f);
            Sound.Play(Sfx.SwordSwing, 0.6f, new Vector3(517f, 23f, 0f), 1.3f);
            if (director != null) director.ShowBanner("A SWORDSMAN  ·  BEAT HIM, TAKE HIS BLADE", 2.6f);
            Sound.Music("duel", 0.5f, true, 1f);                       // the drums arrive with the katana
            yield return KFight();
            yield return new WaitForSeconds(0.4f);
            if (hero.Style != FightStyle.Sword && director != null)
                director.ShowBanner("TAP HIS KATANA TO TAKE IT", 2.0f);
            float wait = 0f;
            while (hero.Style != FightStyle.Sword && wait < 12f) { wait += Time.deltaTime; yield return null; }
            KMan(EnemyType.Swordsman, 515f, 22.4f);
            KMan(EnemyType.Brawler, 486f, 22.4f, false, 1);
            yield return KFight();
            SetArena(kx0, KesselPlan.Levels[5].x0 + 1.2f);
            yield return KWalkOn(KesselPlan.Levels[5].x0 + 0.6f, kx0, 1.8f, Application.isMobilePlatform ? "HOLD TO GO DOWN THE TOWER" : "HOLD  D  TO GO DOWN THE TOWER");
        }

        void UpdateGusts()
        {
            if (Time.time < nextGust) return;
            nextGust = Time.time + Random.Range(6.5f, 9f);
            int dir = Random.value < 0.5f ? -1 : 1;
            Sound.Play(Sfx.Wind, 1.2f, hero.transform.position);
            if (cam != null) cam.Shake(0.06f, 0.4f);
            hero.Push(dir * 2.4f);
            foreach (var e in Enemy.All) if (e != null && e.Alive && e.transform.position.y > 20f) e.Push(dir * 2.4f);
            if (director != null) director.AddStyle(0, dir > 0 ? "THE WIND →" : "← THE WIND");
        }

        // ================================================================ L6 the wall tower (the passage down)
        IEnumerator KWallTower(bool cut)
        {
            yield return BeginLevel(5, cut, cut ? 519f : float.NaN);
            SetArena(KesselPlan.Levels[5].x0 - 1f, KesselPlan.Levels[6].x0 + 3f);
            if (hero.Style == FightStyle.Sword && StoryIntro.Instance != null) Say("VOSS MEMORY", "Take the high step. Always.", 2.8f);
            // one ambush on the turn
            var s = KMan(EnemyType.Swordsman, 526f, 15.4f);
            if (s != null) { s.arenaMinX = KesselPlan.Levels[5].x0 - 1f; s.arenaMaxX = KesselPlan.Levels[6].x0 + 3f; }
            yield return KFight();
            yield return KWalkOn(KesselPlan.Levels[6].x0 + 1.2f, KesselPlan.Levels[5].x0 - 1f, 1.8f, Application.isMobilePlatform ? "HOLD TO GO OUT TO THE YARD" : "HOLD  D  TO GO OUT TO THE YARD");
        }

        // ================================================================ L7 the courtyard
        IEnumerator KCourtyard(bool cut)
        {
            yield return BeginLevel(6, cut);
            bellCut = bellRung = false;
            kWatch.Clear();
            KMan(EnemyType.Swordsman, 535f, 15.4f, true, 1);
            KMan(EnemyType.Brawler, 545f, 15.4f, true, -1);
            SetPiece.Make("THE BELL ROPE", new Vector3(KesselPlan.BellRope.x - 0.4f, 15.4f, 0f), h =>
            {
                bellCut = true;
                Sound.Play(Sfx.SwordHit, 0.8f, h.transform.position + Vector3.up * 1.5f);
                if (director != null) director.AddStyle(150, "NO ALARM");
            });
            SetPiece.Make("THE HAY HOIST", new Vector3(KesselPlan.HayHoist.x, 15.4f, 0f), h => StartCoroutine(DropBale()));
            if (director != null) director.ShowBanner("TWO ON WATCH  ·  THE BELL ROPE (TAP IT) KEEPS IT QUIET", 3.0f);
            while (kWatch.Exists(w => w != null && w.Alive && w.Unaware) && hero.transform.position.x < 562f) yield return null;
            yield return KFight();
            // the blackout
            yield return KBlackout();
            KMan(EnemyType.Swordsman, 572f, 15.4f); KMan(EnemyType.Swordsman, 578f, 15.4f);
            KMan(EnemyType.Brawler, 540f, 15.4f, false, 1); KMan(EnemyType.Runner, 566f, 15.4f);
            if (bellRung) { KMan(EnemyType.Swordsman, 582f, 15.4f); KMan(EnemyType.Brawler, 531f, 15.4f, false, 1); }
            if (director != null) director.ShowBanner("IN THE DARK  ·  THREE IN A LINE: HOLD ON YOURSELF, DRAG THROUGH THEM", 3.0f);
            yield return KFight();
            SetArena(kx0, KesselPlan.Levels[7].x0 + 2f);
            yield return KWalkOn(KesselPlan.Levels[7].x0 + 1.2f, kx0, 1.8f, Application.isMobilePlatform ? "HOLD TO GO INSIDE" : "HOLD  D  TO GO INSIDE");
        }

        void UpdateBell()
        {
            if (bellCut || bellRung || kesselDark) return;
            foreach (var w in kWatch)
                if (w != null && w.Alive && !w.Unaware)
                {
                    bellRung = true;
                    StartCoroutine(RingBell());
                    return;
                }
        }

        IEnumerator RingBell()
        {
            yield return new WaitForSeconds(2.0f);
            if (bellCut) { bellRung = false; yield break; }
            var at = new Vector3(KesselPlan.BellRope.x - 1f, 25f, 3f);
            for (int k = 0; k < 4; k++) { Sound.Play(Sfx.MetalClang, 1.2f, at, 0.45f); yield return new WaitForSeconds(0.7f); }
            if (director != null) director.ShowBanner("THE BELL: THE WHOLE BAILEY IS AWAKE", 2.0f);
        }

        IEnumerator DropBale()
        {
            var x = KesselPlan.HayHoist.x;
            Sound.Play(Sfx.Cloth, 1f, new Vector3(x, 20f, 0f));
            yield return new WaitForSeconds(0.25f);
            Sound.Play(Sfx.BodyFall, 1.2f, new Vector3(x, 15.4f, 0f));
            foreach (var e in Enemy.All.ToArray())
                if (e != null && e.Targetable && Mathf.Abs(e.transform.position.x - x) < 1.3f && Mathf.Abs(e.transform.position.y - 15.4f) < 0.8f)
                {
                    e.TakeHit(new HitInfo { damage = 30f, direction = 1, knockback = 0.5f, knockdown = true, heavy = true, attacker = hero });
                    if (director != null) director.AddStyle(150, "HAY");
                }
            if (InkFx.Instance != null) InkFx.Instance.Splash(new Vector3(x, 15.6f, 0f), Vector3.up, 30, new Color(0.7f, 0.68f, 0.6f));
        }

        IEnumerator KBlackout()
        {
            hero.CinePuppet();
            barsPx = 92f;
            var pole = new Vector3(KesselPlan.FloodCourt[1].x, 21.6f, 2.6f);
            yield return Cut(1.2f, u => Static(pole + new Vector3(-3.2f, -5.8f, -3.0f), pole, 44f), 0.03f);
            Strike(1f, 0.0f);
            Sound.Play(Sfx.Boom, 1f, pole);
            if (cam != null) cam.Shake(0.35f, 0.5f);
            var gen = new Vector3(KesselPlan.Generator.x, 16.7f, 2.6f);
            Sound.Play(Sfx.Glass, 1f, gen);
            Sound.Play(Sfx.Buzz, 1f, gen);
            if (InkFx.Instance != null) { InkFx.Instance.Splash(gen, Vector3.up, 60, new Color(0.95f, 0.95f, 0.95f)); InkFx.Instance.ImpactFlash(0.08f); }
            yield return Cut(1.2f, u => Static(gen + new Vector3(2.1f, -0.7f, -5.4f), gen, 42f), 0.05f);
            fBlackout = true;
            kesselDark = true;
            Sound.Music("dark", 0.55f, true, 0.8f);
            Say("YOU", "...Good. I don't need to see you.", 2.6f);
            yield return Cut(2.4f, u => CineCam.DollyIn(HeroHead(), new Vector3(0.7f, -0.05f, 1f), u, 2.0f, 1.2f, 32f), 0.015f);
            CineOff();
            barsPx = 0f;
            hero.CineRelease();
        }

        // ================================================================ L8 Voss's gallery
        IEnumerator KGallery(bool cut)
        {
            kesselDark = false;
            fBlackout = false;
            indoors = true;
            yield return BeginLevel(7, cut);
            // the paper screens: men behind them are shadows; a cut through the paper tears it
            shoji.Clear();
            foreach (var m in KesselPlan.Shoji)
            {
                shoji.Add((MakeShoji(m), false));
                KMan(EnemyType.Swordsman, m.x + 0.2f, 15.4f);
            }
            HangPhoto();
            if (director != null) director.ShowBanner("VOSS'S COLLECTION  ·  SHADOWS BEHIND THE PAPER", 2.6f);
            yield return KFight();
            // then to the photograph on its easel: he's walked to it, and it's what the room is for. (It waited for a tap on it, or
            // twenty seconds, its one hint gone in two: nothing to say why the way on wouldn't open)
            float px = KesselPlan.Photo.x - 0.7f;
            yield return KWalkOn(px, kx0, 1.8f, Application.isMobilePlatform ? "HOLD TO GO TO THE PHOTOGRAPH" : "HOLD  D  TO GO TO THE PHOTOGRAPH");
            hero.CinePuppet();
            barsPx = 92f;
            float off = Mathf.Abs(hero.transform.position.x - px);
            if (off > 0.6f) yield return KWalkTo(new Vector3(px, 15.4f, 0f), off / 1.6f);
            hero.SetFacing(1);
            yield return PhotoMemory();
            SetArena(kx0, KesselPlan.Levels[8].x0 + 2f);
            yield return KWalkOn(KesselPlan.Levels[8].x0 + 1.2f, kx0, 1.8f, Application.isMobilePlatform ? "HOLD TO GO INTO THE HALL" : "HOLD  D  TO GO INTO THE HALL");
        }

        /// <summary>A paper screen standing in front of the lane: a dark wooden frame on feet, its lattice, and the paper (the
        /// part that tears, and what is returned). Bare rectangles of paper read as cloths hung in the air.</summary>
        Transform MakeShoji(Vector2 at)
        {
            const float w = 1.9f, h = 2.5f, z = -0.9f;
            var root = new GameObject("ShojiFrame").transform;
            root.position = new Vector3(at.x, at.y, z);
            var wood = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.10f, 0.075f, 0.06f) };
            var lath = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.17f, 0.13f, 0.10f) };
            void Bar(float x, float y, float sx, float sy, float sz, Material m)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(b.GetComponent<Collider>());
                b.transform.SetParent(root, false);
                b.transform.localPosition = new Vector3(x, y, -0.02f);
                b.transform.localScale = new Vector3(sx, sy, sz);
                var br = b.GetComponent<Renderer>();
                br.sharedMaterial = m;
                br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (float x in new[] { -w * 0.5f, 0f, w * 0.5f }) Bar(x, h * 0.5f + 0.02f, 0.07f, h, 0.06f, wood);            // two leaves
            foreach (float y in new[] { 0.06f, h }) Bar(0f, y, w + 0.07f, 0.07f, 0.06f, wood);
            foreach (float sx in new[] { -1f, 1f })
            {
                foreach (float k in new[] { 0.333f, 0.667f }) Bar(sx * w * 0.5f * k, h * 0.5f, 0.018f, h - 0.1f, 0.025f, lath);
                Bar(sx * w * 0.42f, 0.02f, 0.10f, 0.05f, 0.5f, wood);                                                       // its feet
            }
            for (int i = 1; i < 7; i++) Bar(0f, 0.06f + i * (h - 0.06f) / 7f, w, 0.018f, 0.025f, lath);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(q.GetComponent<Collider>());
            q.name = "Shoji";
            q.transform.position = new Vector3(at.x, at.y + 0.06f + (h - 0.06f) * 0.5f, z);
            q.transform.localScale = new Vector3(w, h - 0.06f, 1f);
            q.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = PaperTex(), color = new Color(1f, 1f, 1f, 0.62f) };
            return q.transform;
        }

        static Texture2D paperTex;
        /// <summary>Washi: long pale fibres, warmer and brighter towards the top, where the lanterns are.</summary>
        static Texture2D PaperTex()
        {
            if (paperTex != null) return paperTex;
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "Washi", wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float f = Mathf.PerlinNoise(x * 0.31f, y * 0.045f) * 0.6f + Mathf.PerlinNoise(x * 0.07f + 9f, y * 0.24f + 3f) * 0.4f;
                    float k = Mathf.Lerp(0.70f, 0.93f, y / (n - 1f)) + (f - 0.5f) * 0.13f;
                    px[y * n + x] = new Color(k, k * 0.965f, k * 0.88f, 1f);
                }
            t.SetPixels(px);
            t.Apply(true);
            return paperTex = t;
        }

        /// <summary>The print in the easel's frame (tools/art_student_photo.py): the set's own is a blank white board.</summary>
        void HangPhoto()
        {
            var tex = Resources.Load<Texture2D>("Story/Memories/student");
            if (tex == null || GameObject.Find("StudentPhoto") != null) return;
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(q.GetComponent<Collider>());
            q.name = "StudentPhoto";
            q.transform.position = new Vector3(KesselPlan.Photo.x, 17.0f, 2.765f);                    // (the board's face: z 2.775)
            q.transform.localScale = new Vector3(0.71f, 0.51f, 1f);
            var qr = q.GetComponent<Renderer>();
            qr.sharedMaterial = new Material(Shader.Find("Unlit/Texture")) { mainTexture = tex };
            qr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }


        /// <summary>The photograph: Voss, and him at twenty with a wooden sword. The Kata of Three, remembered.</summary>
        IEnumerator PhotoMemory()
        {
            hero.CinePuppet();
            barsPx = 92f;
            var ph = new Vector3(KesselPlan.Photo.x, 17.0f, 2.8f);
            // he stands and looks at it (not in his guard), turned towards it on its easel behind the lane
            int side = hero.Facing;
            hero.body.Play(hero.body.Has("idle_loose") ? "idle_loose" : "idle", 0.3f);
            hero.LookAtXZ(hero.transform.position + new Vector3(side * 1f, 0f, 0.7f));
            Say("YOU", "...Me. Twenty. And him.", 2.4f);
            // in on the frame from the room's side (looking in, +z): from -z it was behind the panelled wall at z 4.2
            yield return Cut(2.6f, u => CineCam.DollyIn(ph, new Vector3(0f, 0f, 1f), u, 2.2f, 1.2f, 28f), 0.01f);
            Sound.Play(Sfx.FlashCut, 0.8f);
            Say("VOSS MEMORY", "Again. Three lines. One breath.", 2.8f);
            // the three lines of the kata, drawn in ink before his eyes (the shot on him: at the photo, they were behind the lens)
            var c = hero.transform.position + Vector3.up * 1.4f;
            System.Func<float, CineCam.Shot> inkShot = u => Static(c + new Vector3(side * 0.4f, 0.05f, -2.8f), c, 36f);
            var ink = new Color(0.95f, 0.95f, 0.97f, 0.95f);
            yield return Cut(0.6f, inkShot, 0.01f);
            InkStroke.DrawWorld(c + new Vector3(-0.6f, 0.6f, 0f), c + new Vector3(0.6f, -0.6f, 0f), 2.4f, ink, 0.14f);
            Sound.Play(Sfx.SwordSwing, 1f);
            yield return Cut(0.5f, inkShot, 0.01f);
            InkStroke.DrawWorld(c + new Vector3(0.6f, -0.6f, 0f), c + new Vector3(-0.4f, 0.8f, 0f), 2.0f, ink, 0.14f);
            Sound.Play(Sfx.SwordSwing, 1f, null, 1.1f);
            yield return Cut(0.5f, inkShot, 0.01f);
            InkStroke.DrawWorld(c + new Vector3(-0.7f, 0.1f, 0f), c + new Vector3(0.8f, 0.1f, 0f), 1.6f, ink, 0.14f);
            Sound.Play(Sfx.SwordSwing, 1f, null, 1.2f);
            yield return Cut(1.4f, inkShot, 0.01f);
            Say("VOSS MEMORY", "You will use this on me one day. That's how I'll know I taught you well.", 4.0f);
            hero.SetFacing(side);                                           // (a cut) side on again, his face to the lens
            yield return Cut(4.0f, u => Static(HeroHead() + new Vector3(side * 0.5f, 0.05f, -0.8f), HeroHead(), 28f), 0.01f);
            if (director != null) director.ShowBanner("THE KATA OF THREE: THREE CUTS WITHOUT A PAUSE", 2.6f);
            CineOff();
            barsPx = 0f;
            hero.CineRelease();
        }

        void UpdateShoji()
        {
            for (int i = 0; i < shoji.Count; i++)
            {
                var (t, torn) = shoji[i];
                if (torn || t == null) continue;
                // him behind it: the paper thins, so he's never lost to sight
                var pm = t.GetComponent<Renderer>().sharedMaterial;
                float dxs = Mathf.Abs(hero.transform.position.x - t.position.x);
                pm.color = new Color(1f, 1f, 1f, Mathf.MoveTowards(pm.color.a, dxs < 1.5f ? 0.05f : 0.62f, Time.deltaTime * 2.5f));
                if (hero.IsCutting && Mathf.Abs(hero.transform.position.x - t.position.x) < 1.6f)
                {
                    shoji[i] = (t, true);
                    StartCoroutine(Tear(t));
                }
            }
        }

        IEnumerator Tear(Transform t)
        {
            Sound.Play(Sfx.Cloth, 1.2f, t.position, 1.3f);
            var r = t.GetComponent<Renderer>();
            var halves = new[] { Object.Instantiate(t.gameObject), Object.Instantiate(t.gameObject) };
            r.enabled = false;
            for (int k = 0; k < 2; k++)
            {
                halves[k].transform.localScale = new Vector3(0.95f, t.localScale.y, 1f);
                halves[k].transform.position = t.position + Vector3.right * (k == 0 ? -0.48f : 0.48f);
            }
            float a = 0f;
            while (a < 1f)
            {
                a += Time.deltaTime * 1.4f;
                for (int k = 0; k < 2; k++)
                {
                    halves[k].transform.position += new Vector3((k == 0 ? -1 : 1) * Time.deltaTime * 0.6f, -Time.deltaTime * 2.4f * a, 0f);
                    halves[k].transform.rotation = Quaternion.Euler(0f, 0f, (k == 0 ? 1 : -1) * a * 40f);
                }
                yield return null;
            }
            foreach (var h in halves) Object.Destroy(h);
        }

        // ================================================================ L9 the great hall: THE WARDEN
        IEnumerator KGreatHall(bool cut)
        {
            indoors = true;
            yield return BeginLevel(8, cut);
            hallFloorY = 15.4f;
            hero.CinePuppet();
            WaveDirector.BossWeapon = FightStyle.Pipe;
            WaveDirector.StoryBoss = true;
            warden = director != null ? director.SpawnScripted(EnemyType.Brute, SpawnKind.RightDoor) : null;
            WaveDirector.BossWeapon = FightStyle.Fists;
            if (warden == null) { hero.CineRelease(); yield break; }
            warden.MakeDriver(warden.maxHealth * 1.15f);
            warden.transform.localScale = Vector3.one * 1.22f;
            warden.ShowIron(true);
            warden.DriverPhase = 2;
            warden.arenaMinX = kx0; warden.arenaMaxX = kx1;
            warden.Puppet();
            warden.PuppetPose(new Vector3(642.1f, 15.4f, 3.0f));            // at the table's head, clear of his chair's back (behind the lane)
            warden.SetFacing(-1);
            warden.PuppetPlay("sentry", 0f);                                // the man who kept the door, on his post (not a fighter's guard yet)
            wardenStage = 0;
            Enemy.StoryFinale = EndIt((e, hit) => StartCoroutine(WardenFinish(e)));                       // END IT, THE BELL (Finishers.cs)
            yield return Cut(3.6f, u => CineCam.LateralReveal(new Vector3(kx0 + 3.0f, 17.3f, 0.9f), new Vector3(kx0 + 8f, 17.5f, 0.2f), new Vector3(640f, 16.8f, 2.4f), u, 40f), 0.02f);
            Dress(warden.body, Look.Warden);
            Say("THE WARDEN", "Twenty years I kept his door. Boss says whoever brings the book gets the chair.", 3.6f, HeadOf(warden));
            yield return Cut(3.6f, u => Static(Vector3.Lerp(new Vector3(638.9f, 17.1f, 1.75f), new Vector3(640.0f, 17.1f, 1.95f), CineCam.Ease(u)), HeadOf(warden).position + Vector3.down * 0.05f, 36f), 0.015f);
            // round the table's head into the lane: past his chair (x 640.4..641.2, z 2.7..3.5), clear of the table
            // (x 626..640, z 2.4..3.8) and of the gallery stair's treads (x 640..644, in front of z 1.6); his own width
            // is 0.3 either side. (He used to walk straight through the chair and the table's end to x 624: 18 m in 2.6 s
            // on a slow walk, his feet sliding.)
            var wPath = new[] { warden.transform.position, new Vector3(641.6f, 15.4f, 2.2f), new Vector3(639.6f, 15.4f, 2.0f), new Vector3(638.0f, 15.4f, 0f) };
            warden.PuppetPlay("walk", 0.2f, PathLength(wPath) / 2.6f / (1.25f * 1.22f));     // the walk covers 1.25 m/s; he's 1.22 tall
            Sound.Play(Sfx.Chain, 0.8f, wPath[0]);
            yield return Cut(2.6f, u => KLowArc(15.4f, warden.transform.position + Vector3.up * 1.3f, u, 3.6f, -60f, -10f, 36f), 0.02f,
                u =>
                {
                    var wAt = AlongPath(wPath, u, out var wAhead);
                    warden.PuppetPose(wAt);
                    if (wAhead.sqrMagnitude > 0.0001f) warden.LookAtXZ(wAt + wAhead);
                });
            warden.PuppetPose(wPath[wPath.Length - 1]);
            warden.SetFacing(-1);
            warden.PuppetPlay("sword_idle", 0.2f);
            Say("THE WARDEN", "No further.", 1.6f, HeadOf(warden));
            if (director != null) director.ShowBanner("THE WARDEN", 2.6f);
            Sound.Play(Sfx.CineMassive, 0.7f);
            Strike(0.8f, 0.3f);
            hero.CinePose(new Vector3(630f, 15.4f, 0f));                   // the fight starts 8 m from him, as it did
            CineOff();
            barsPx = 0f;
            warden.PuppetRelease();
            warden.Passive = false;
            hero.CineRelease();
            hero.runSpeed = runSpeed;
            wardenStage = 1;
            ShowStreetBanner("I  ·  THE CHAIN");
            Sound.Music("boss", 0.65f, true, 1.0f);
            Sound.Tension(true);
            // the chain wraps the blade: let it go
            if (hero.Style == FightStyle.Sword)
            {
                yield return new WaitForSeconds(5f);
                if (warden != null && warden.Alive && hero.Style == FightStyle.Sword)
                {
                    Sound.Play(Sfx.Chain, 1.2f, hero.Chest);
                    Sound.Play(Sfx.SwordClash, 1f, hero.Chest, 0.7f);
                    if (TimeController.Instance != null) TimeController.Instance.SlowMo(0.3f, 0.6f);
                    Say("THE WARDEN", "Mine now.", 1.6f, HeadOf(warden));
                    hero.DiscardKatana();
                    if (director != null)
                    {
                        WeaponPickup.Spawn(FightStyle.Sword, 999, new Vector3(kx1 - 3f, 15.4f, 0f), director.weaponMaterial);
                        director.ShowBanner("THE CHAIN TOOK YOUR BLADE  ·  FISTS: CALF, CALF, THEN THE HEAD", 3.0f);
                    }
                }
            }
            while (wardenStage < 5) yield return null;
            var at = warden != null ? warden.transform.position : hero.transform.position;
            Throwable.Spawn(PropKind.Chain, at + Vector3.right * 1.25f);                    // clear of his head (it lies 0.9 past his hips)
            Sound.Tension(false);
            Sound.Music("storm", 0.45f, true, 3f);
            foreach (var e in Enemy.All.ToArray()) if (e != null && e != warden && e.Alive) e.PuppetDie();
            yield return RealWait(0.6f);
            hero.CinePuppet();
            barsPx = 92f;
            if (warden != null) { warden.Puppet(); warden.PuppetPose(at); if (!wardenFinished) warden.SetFacing(-1); warden.PuppetPlay(warden.body.Has("lie_up") ? "lie_up" : "lie", 0.3f); }
            var wh = warden != null ? HeadOf(warden) : null;
            Sound.Play(Sfx.BruteLaugh, 0.7f, at);
            Say("THE WARDEN", "Go on up. He's waiting. He's been waiting years.", 3.4f, wh);
            yield return Cut(3.6f, u => Static(at + new Vector3(1.6f, 0.5f, -1.8f), wh != null ? wh.position : at + Vector3.up * 0.6f, 32f), 0.015f);
            Say("THE WARDEN", "Boss falls... hill burns. Nothing left... for Harrow.", 3.4f, wh);
            yield return Cut(3.4f, u => Static(at + new Vector3(0.9f, 0.3f, -1.2f), wh != null ? wh.position : at + Vector3.up * 0.6f, 28f), 0.012f);
            CineOff();
            barsPx = 0f;
            hero.CineRelease();
            // his katana's still by the fire: pick it up on the way, or don't
            if (hero.Style != FightStyle.Sword && director != null) director.ShowBanner("YOUR KATANA IS BY THE FIRE", 2.0f);
            SetArena(kx0, KesselPlan.Levels[9].x0 + 2f);
            yield return KWalkOn(KesselPlan.Levels[9].x0 + 1.0f, kx0, 1.8f, Application.isMobilePlatform ? "HOLD TO GO OUT TO THE TOWER" : "HOLD  D  TO GO OUT TO THE TOWER");
            indoors = false;
        }

        // ================================================================ L10 the tower stair
        IEnumerator KTowerStair(bool cut)
        {
            // first, from below: the man and the child on the gallery, lit by a strike (the old tower's shots)
            if (!cut) { yield return TheTower(); }
            yield return BeginLevel(9, true, 660.4f);                     // the stair's foot (659.4 was outside the arena: snapped to 660)
            SetArena(kx0, 682.2f);                                   // this side of the broken steps until the jump
            KMan(EnemyType.Swordsman, 673.5f, 21.4f); KMan(EnemyType.Swordsman, 668f, 18.4f);
            foreach (var m in kMen) if (m != null) m.arenaMaxX = 682.2f;
            yield return KFight(() => hero.transform.position.x > 679f);
            // the broken stair: only the lightning shows the gap
            SetArena(kx0, 682.2f);
            yield return PlayerWalk(681.9f, kx0, 1.6f, Application.isMobilePlatform ? "HOLD TO GO ON UP" : "HOLD  D  TO GO ON UP");
            hero.CinePuppet();
            barsPx = 60f;
            if (director != null) director.ShowBanner("THE STEPS ARE GONE  ·  TAP WHEN THE LIGHTNING SHOWS THE GAP", 3.2f);
            float nextFlash = Time.unscaledTime + 1.6f, flashAt = -10f;
            var gi = GestureInput.Instance;
            bool made = false;
            kGapAwait = true;                                   // the player's moment: no SKIP over it
            while (!made)
            {
                if (Time.unscaledTime > nextFlash) { Strike(1f, 0.15f); flashAt = Time.unscaledTime; nextFlash = Time.unscaledTime + Random.Range(2.2f, 3.4f); }
                bool tap = gi != null && gi.AnyPressThisFrame;
                if (gi != null) gi.Flush();
                if (tap)
                {
                    bool inFlash = Time.unscaledTime - flashAt < 0.6f;
                    var a = hero.transform.position;
                    var b = new Vector3(685f, 24.4f, 0f);
                    hero.body.Play(hero.body.Has("jump_run") ? "jump_run" : "idle", 0.05f);
                    if (inFlash)
                    {
                        yield return Cut(0.7f, u => Static(Vector3.Lerp(a, b, 0.5f) + new Vector3(0f, 0.5f, -6f), Vector3.Lerp(a, b, u) + Vector3.up, 40f), 0.02f,
                            u => hero.CinePose(Vector3.Lerp(a, b, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 0.8f));
                        Sound.Play(Sfx.Land, 1f, b);
                        made = true;
                    }
                    else
                    {
                        // a miss: the hands catch the far edge (the ledge's end, x 684), a heave up. Hanging, his root is
                        // 0.22 short of the edge and 1.6 under its top (tools/blender/v4_hang.py); hang_climb stands him
                        // 0.26 past it. (He used to hang at x 685, inside the ledge's stone, and snap back after the climb.)
                        var edge = new Vector3(KesselPlan.Platforms[14].x0, KesselPlan.Platforms[14].y, 0f);
                        var hangAt = edge + new Vector3(-0.22f, -1.6f, 0f);
                        hero.SetFacing(1);
                        yield return Cut(0.6f, u => Static(Vector3.Lerp(a, b, 0.5f) + new Vector3(0f, 0.2f, -6f), Vector3.Lerp(a, b, u), 40f), 0.03f,
                            u => hero.CinePose(Vector3.Lerp(a, hangAt, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 0.6f));   // up off the step, then short
                        hero.CinePose(hangAt);
                        hero.body.Play(hero.body.Has("hang") ? "hang" : "idle", 0.05f);
                        Sound.Play(Sfx.HeroEffort, 1f, b);
                        yield return MashTo("PULL YOURSELF UP", 8);
                        hero.body.Play(hero.body.Has("hang_climb") ? "hang_climb" : "idle", 0.05f);
                        yield return RealWait(0.8f);
                        hero.CinePose(edge + Vector3.right * 0.26f);
                        made = true;
                    }
                }
                yield return null;
            }
            kGapAwait = false;
            barsPx = 0f;
            hero.CineRelease();
            SetArena(683.8f, KesselPlan.Levels[10].x0 + 2f);
            HoldWalkie(true);
            Walkie("Papa! You jumped! You're so high!", 2.6f);
            yield return PlayerWalk(KesselPlan.Levels[10].x0 + 1.2f, 683.8f, 1.8f, Application.isMobilePlatform ? "HOLD TO CLIMB" : "HOLD  D  TO CLIMB");
            HoldWalkie(false);
        }

        // ================================================================ L11 the observatory
        IEnumerator KObservatory(bool cut)
        {
            indoors = true;
            yield return BeginLevel(10, cut);
            if (director != null) director.ShowBanner("VOSS'S BEST", 2.2f);
            var m1 = KMan(EnemyType.Swordsman, 709f, 30.4f); var m2 = KMan(EnemyType.Swordsman, 713f, 30.4f);
            foreach (var m in new[] { m1, m2 }) if (m != null) { m.Master = true; m.SetMaxHealth(90f); }
            SetPiece.Make("THE TELESCOPE", new Vector3(KesselPlan.Telescope.x - 0.8f, 30.4f, 0f), h => StartCoroutine(SwingTelescope()), false);
            yield return KFight();
            // the crank turns the dome's slot to the roof's door
            yield return KWalkOn(KesselPlan.DomeCrank.x - 0.6f, kx0, 1.8f, Application.isMobilePlatform ? "HOLD TO GO TO THE CRANK" : "HOLD  D  TO GO TO THE CRANK");
            hero.CinePuppet();
            // the crank stands by the dome's wall, behind the lane: its handle at (714.6, 1.2 up, z 2.5). He goes to it
            // and turns it, his hands on it (not pushing at the air 2.5 m in front of it)
            var handle = new Vector3(KesselPlan.DomeCrank.x + 0.6f, KesselPlan.DomeCrank.y + 1.2f, 2.5f);
            yield return KWalkTo(new Vector3(handle.x, KesselPlan.DomeCrank.y, 1.9f), 1.8f);
            hero.LookAtXZ(handle);
            hero.body.Play(hero.body.Has("push_swing") ? "push_swing" : hero.body.Has("push") ? "push" : "idle", 0.2f);   // hands at its height, round and round
            Sound.Play(Sfx.Rumble, 0.8f, hero.transform.position);
            yield return HoldTo("TURN THE CRANK", 2.6f, u => { if (Random.value < 0.05f) Sound.Play(Sfx.MetalClang, 0.4f, hero.transform.position, 0.6f); });
            Sound.Play(Sfx.Door, 1f, hero.transform.position, 0.6f);
            Sound.Music("storm", 0.3f, true, 1.5f);
            indoors = false;
            kLevel = -1;
            KesselCamera();
        }

        float telescopeAt;

        IEnumerator SwingTelescope()
        {
            if (Time.time < telescopeAt) yield break;
            telescopeAt = Time.time + 6f;
            var t = Find("KTelescope");
            Sound.Play(Sfx.MetalClang, 1f, hero.transform.position, 0.7f);
            float a = 0f;
            var r0 = t != null ? t.rotation : Quaternion.identity;
            while (a < 1f)
            {
                a += Time.deltaTime * 2.2f;
                if (t != null) t.rotation = r0 * Quaternion.Euler(0f, Mathf.Sin(a * Mathf.PI) * 70f, 0f);
                yield return null;
            }
            foreach (var e in Enemy.All.ToArray())
                if (e != null && e.Targetable && Mathf.Abs(e.transform.position.x - KesselPlan.Telescope.x) < 3f && e.transform.position.y > 29f)
                {
                    e.TakeHit(new HitInfo { damage = 22f, direction = e.transform.position.x > KesselPlan.Telescope.x ? 1 : -1, knockback = 6f, knockdown = true, heavy = true, attacker = hero });
                    if (director != null) director.AddStyle(200, "THE TELESCOPE");
                }
        }
    }
}
