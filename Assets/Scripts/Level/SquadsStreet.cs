using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectInk
{
    public static partial class ArenaSquads
    {
        /// <summary>THE STREET, the Driver's men: everything comes by car. Its four places each fight their own way:
        ///   · OUTSIDE THE BANK (1, 5): the black car at the kerb is full of them;
        ///   · THE MARKET (2, 6): the car pulls up beside the fight, and they pile out of it;
        ///   · UNDER THE RAILWAY (3, 7): the train. When it's overhead they flinch, all of them: that's the time to hit;
        ///   · THE CROSSROADS (4, 8): "!raid": he drives it straight through the fight. Dive clear, and leave them in its way.
        /// Their leader is THE CALLER, a red cap and a phone: every few seconds he stands still and calls for more.</summary>
        static readonly (int cap, int attackers, float tough, bool boss, string[] waves)[] Street =
        {
            (4, 2, 0.80f, false, new[] { "car3", "pincer2", "rush4", "car4" }),
            (5, 2, 0.85f, false, new[] { "rush4", "car4", "runners3", "pincer2", "car5" }),
            (6, 2, 0.88f, false, new[] { "pincer3", "rush5", "runners4", "crew6" }),
            (6, 2, 0.92f, false, new[] { "rush4", "!raid pincer3", "knives1 rush4", "!raid car6" }),
            (7, 2, 0.95f, false, new[] { "hold rush3", "car5", "pincer4", "knives2 runners3", "crew6" }),
            (8, 2, 0.98f, false, new[] { "pipes2 rush4", "car6", "pincer4", "knives2 hold", "crew5 car4" }),
            (8, 3, 1.00f, false, new[] { "pincer5", "hold knives2", "wall rush5", "crew6 pipes2" }),
            (10, 3, 1.05f, false, new[] { "!raid rush6", "car6 knives2", "!raid pincer5", "hold wall", "!raid crew6 pipes2" }),
            (8, 3, 1.05f, true,  new[] { "pincer4", "crew6 knives2" }),
        };

        static readonly Style StreetStyle = new Style
        {
            rounds = Street,
            pool = new[] { "rush6", "car6", "pincer4", "knives2 rush4", "hold runners3", "wall car4", "pipes3 rush2", "!raid pincer4", "crew5" },
            last = "!raid crew6 car4",
            leader = "THE CALLER  ·  RED CAP",
            teach = "THE CALLER  ·  RED CAP: HIT HIM BEFORE HE PHONES FOR MORE",
            down = "CALLER DOWN", downBanner = "THE CALLER IS DOWN  ·  NOBODY ELSE IS COMING",
        };
    }

    /// <summary>The street's squads (ArenaSquads.Street): the black car that brings them and runs through them, and the
    /// caller's phone. The car is the Driver's own (carPivot), parked out of sight between times; his set piece in the last
    /// round finds it as it always has (DriverClear).</summary>
    public partial class StoryIntro
    {
        bool sqRaidOn, sqCarBusy, sqCarIn;
        int sqCarRun, sqCalls;
        float sqCarX, sqCallAt;
        int sqCarSeat;
        Enemy sqCaller;

        void StreetSquadsStart()
        {
            StreetSquadsClear();
            Enemy.CrowdDepth = 0.7f;                                   // (the pavement is clear to 0.8)
        }

        void StreetSquadsClear()
        {
            sqCarRun++;
            HeroController.Did -= DvHeroDid;
            if (sqRaidOn || sqCarBusy)
            {
                carPrompt = carDodged = false;
                carSwerveEnd = 113.5f;
                CarAway();
            }
            sqRaidOn = sqCarBusy = sqCarIn = false;
            sqCaller = null;
        }

        void CarAway()
        {
            if (carPivot == null) return;
            carPivot.position = new Vector3(400f, 0f, StreetPlan.DriverCarZ);
            carPivot.rotation = Quaternion.identity;
            carPivot.localScale = Vector3.one;
        }

        void StreetSquadsTick(int active)
        {
            // THE CALLER: every so often he stops and phones. Hit him in it and nobody comes
            var c = SquadLeader();
            if (c == null) { sqCaller = null; return; }
            if (c != sqCaller) { sqCaller = c; sqCalls = 0; sqCallAt = Time.time + 6f; return; }
            if (sqCalls >= 3 || Time.time < sqCallAt || arBossIn) return;
            if (!c.Order("taunt", 1.5f)) return;
            sqCalls++;
            sqCallAt = Time.time + 11f;
            StartCoroutine(CallerPhones(c, sqCarRun));
        }

        IEnumerator CallerPhones(Enemy c, int run)
        {
            Sound.Play(Sfx.PhoneBuzz, 0.9f, c.Chest);
            if (director != null) director.ShowBanner("HE'S CALLING FOR MORE  ·  STOP HIM", 1.5f);
            float t = 0f;
            while (t < 1.4f)
            {
                yield return null;
                t += Time.deltaTime;
                if (run != sqCarRun) yield break;
                if (c == null || !c.Ordering)
                {
                    if (director != null) director.AddStyle(150, "CUT OFF");              // he never got through
                    yield break;
                }
            }
            Sound.Play(Sfx.PhoneClick, 1f, c.Chest);
            for (int i = 0; i < 2; i++) SquadMore(i == 0 ? EnemyType.Brawler : EnemyType.Runner, i == 0 ? ArenaSquads.Door.Behind : ArenaSquads.Door.Front);
        }

        void StreetHappens(string what)
        {
            if (what == "raid" && arZone == 3) StartCoroutine(CarRaid(sqCarRun));
        }

        // ---------------------------------------------------------------- the carload

        /// <summary>The car with this wave's men: is it here, its doors open? (Sends for it the first time it's asked.)</summary>
        bool SquadCarHere(ArenaSquads.Wave w)
        {
            if (chapter != 3 || arZone == 2 || carPivot == null) { sqCarIn = false; sqCarX = float.NaN; return true; }     // no car under the railway: on foot
            if (sqCarIn) return true;
            if (!sqCarBusy)
            {
                int n = 0;
                foreach (var m in w.men) if (m.door == ArenaSquads.Door.Car) n++;
                StartCoroutine(CarDelivers(n, sqCarRun));
            }
            return false;
        }

        /// <summary>Where the next man out of it steps down: the pavement side, along its length.</summary>
        Vector3 SquadCarDoor()
        {
            if (!sqCarIn || float.IsNaN(sqCarX)) return sqBackHome;
            float x = Mathf.Clamp(sqCarX + (sqCarSeat++ % 4 - 1.5f) * 0.9f, hero.arenaMinX + 0.5f, hero.arenaMaxX - 0.5f);
            foreach (var k in KerbThings) if (Mathf.Abs(x - k) < 0.5f) x = x < k ? k - 0.5f : k + 0.5f;       // round it, not through it
            return new Vector3(x, 0f, -2.1f);
        }

        /// <summary>What stands along the kerb (build_street_set.py): lamp posts, bollards, the bicycle, the hydrant.</summary>
        static readonly float[] KerbThings = { -1f, 4f, 6f, 8f, 11.6f, 12.4f, 24f, 33f, 38f, 50f, 96f };

        IEnumerator CarDelivers(int men, int run)
        {
            sqCarBusy = true;
            sqCarSeat = 0;
            int first = arSpawned;
            bool kerb = arZone == 0 && kerbCar != null;                // outside the bank it's already at the kerb
            int side = sqSide;
            float from = 0f, stop;
            if (kerb) stop = StreetPlan.KerbCarX;
            else
            {
                stop = Mathf.Clamp(hero.transform.position.x + side * 6.5f, hero.arenaMinX + 4f, Mathf.Min(hero.arenaMaxX - 4f, 116f));
                from = stop + side * 32f;
                carPivot.rotation = Quaternion.Euler(0f, side > 0 ? 180f : 0f, 0f);
                carPivot.localScale = Vector3.one;
                Sound.Play(Sfx.CarRev, 1f, new Vector3(stop + side * 8f, 0.6f, -3f));
                float t = 0f;
                while (t < 1.05f)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / 1.05f);
                    carPivot.position = new Vector3(Mathf.Lerp(from, stop, 1f - Mathf.Pow(1f - u, 2.2f)), 0f, StreetPlan.DriverCarZ);
                    yield return null;
                    if (run != sqCarRun) yield break;
                }
                if (cam != null) cam.Shake(0.05f, 0.25f);
            }
            var at = new Vector3(stop, 0.7f, StreetPlan.DriverCarZ);
            Sound.Play(Sfx.CarDoor, 1f, at);
            Sound.PlayLater(Sfx.CarDoor, 0.18f, 0.8f, at);
            sqCarX = stop;
            sqCarIn = true;
            // out they get; and off it goes
            float wait = 0f;
            while (arSpawned - first < men && wait < 20f)
            {
                wait += Time.deltaTime;
                yield return null;
                if (run != sqCarRun) yield break;
            }
            yield return new WaitForSeconds(0.7f);
            if (run != sqCarRun) yield break;
            sqCarIn = false;
            if (!kerb)
            {
                Sound.Play(Sfx.CarRev, 0.7f, at);
                float v = 0f, x = stop;
                while (Mathf.Abs(x - stop) < 34f)
                {
                    v = Mathf.Min(17f, v + 12f * Time.deltaTime);
                    x -= side * v * Time.deltaTime;
                    carPivot.position = new Vector3(x, 0f, StreetPlan.DriverCarZ);
                    yield return null;
                    if (run != sqCarRun) yield break;
                }
                CarAway();
            }
            sqCarBusy = false;
        }

        // ---------------------------------------------------------------- the raid

        const float RaidIn = 113.5f, RaidOut = 103.5f;                 // on the pavement between these; the road either side

        static float RaidZ(float x)
        {
            const float road = StreetPlan.DriverCarZ, walk = -0.1f;
            if (x >= RaidIn + 5.5f || x <= RaidOut - 6f) return road;
            if (x > RaidIn) return Mathf.Lerp(road, walk, Mathf.SmoothStep(0f, 1f, (RaidIn + 5.5f - x) / 5.5f));
            if (x < RaidOut) return Mathf.Lerp(road, walk, Mathf.SmoothStep(0f, 1f, (x - (RaidOut - 6f)) / 6f));
            return walk;
        }

        /// <summary>He drives it through the fight: up onto the pavement, along it, and off again. The hero dives clear (a
        /// swipe). His men: some see it coming, some don't.</summary>
        IEnumerator CarRaid(int run)
        {
            // once the wave is in, with him on his feet and free
            float wait = 0f;
            while (wait < 14f)
            {
                wait += Time.deltaTime;
                yield return null;
                if (run != sqCarRun || arClearing || arOver) yield break;
                if (wait > 3.5f && !sqCarBusy && hero.Grounded && !hero.CinematicLock && !hero.IsGrabbed && !hero.IsDead) break;
            }
            if (sqCarBusy || carPivot == null || hero.CinematicLock) yield break;
            sqCarBusy = sqRaidOn = true;
            carPrompt = carDodged = false;
            HeroController.Did -= DvHeroDid;
            HeroController.Did += DvHeroDid;
            if (director != null) director.ShowBanner("THE CAR!  ·  GET THEM IN ITS WAY", 1.8f);
            Sound.Play(Sfx.CarRev, 1f, new Vector3(118f, 0.6f, -2f));
            var decided = new HashSet<Enemy>();
            var struck = new HashSet<Enemy>();
            var tossed = new HashSet<GameObject>();
            float x = 148f, v = 13f;
            bool hit = false;
            var gi = GestureInput.Instance;
            while (x > 74f)
            {
                v = Mathf.Min(16f, v + 6f * Time.deltaTime);
                x -= v * Time.deltaTime;
                float z = RaidZ(x), slope = (RaidZ(x - 0.1f) - RaidZ(x + 0.1f)) / 0.2f;
                carPivot.position = new Vector3(x, -StreetPlan.RoadY * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-3.2f, -1.5f, z)), z);
                carPivot.rotation = Quaternion.Euler(0f, 180f + Mathf.Atan(slope) * Mathf.Rad2Deg, 0f);
                float front = x - 2.4f;
                RaidThroughThings(front, z, tossed);
                foreach (var e in Enemy.All.ToArray())
                {
                    if (e == null || !e.Alive || e.Boss) continue;
                    var p = e.transform.position;
                    // half of them look up in time
                    if (front - p.x < 9f && front > p.x && decided.Add(e) && Random.value < 0.5f) e.StepAside(1.45f, 1.7f);
                    if (e.IsDown || e.Held || struck.Contains(e) || !CarTouches(p)) continue;
                    struck.Add(e);
                    e.TakeHit(new HitInfo { damage = 40f, direction = -1, knockback = 8f, lift = 6f, knockdown = true, heavy = true, hitsDowned = true });
                    Sound.Play(Sfx.PunchHeavy, 1f, e.Chest, 0.7f);
                    if (InkFx.Instance != null) InkFx.Instance.Splash(e.Chest, new Vector3(-1f, 0.6f, 0f), 24, e.InkColor);
                    if (director != null) director.OnEnvironmentKill(e, "HIT AND RUN", 200);
                    if (cam != null) cam.Shake(0.15f, 0.2f);
                }
                // coming at him
                var h = hero.transform.position;
                bool coming = Mathf.Abs(RaidZ(h.x) - h.z) < 1.4f && !hero.IsDead;
                if (!carPrompt && !carDodged && !hit && coming && front - h.x < 7.5f && front > h.x)
                {
                    carPrompt = true;
                    carPromptAt = Time.unscaledTime;
                    if (TimeController.Instance != null) TimeController.Instance.SlowMo(0.22f, 1.1f, 0.02f, 0.15f);
                    if (gi != null) gi.Flush();
                }
                DvDiveInput();
                if (carPrompt && front < h.x - 1f) carPrompt = false;
                if (!carDodged && !hit && !hero.CinematicLock && CarTouches(h))
                {
                    hit = true;
                    carPrompt = false;
                    hero.TakeHit(new HitInfo { damage = 18f, direction = -1, knockback = 9f, knockdown = true, heavy = true });
                    Sound.Play(Sfx.PunchHeavy, 1f, hero.Chest, 0.7f);
                    if (cam != null) cam.Shake(0.3f, 0.3f);
                    if (!hero.IsDead) StartCoroutine(ThrownAside());
                }
                yield return null;
                if (run != sqCarRun) yield break;
            }
            HeroController.Did -= DvHeroDid;
            carPrompt = carDodged = false;
            CarAway();
            sqCarBusy = sqRaidOn = false;
        }

        /// <summary>What's lying about in its way: bins sent rolling, a table through the windscreen, bodies thrown aside.</summary>
        void RaidThroughThings(float front, float z, HashSet<GameObject> tossed)
        {
            foreach (var dr in OilDrum.All)
                if (dr != null && dr.Available && Mathf.Abs(dr.transform.position.x - front) < 0.5f && Mathf.Abs(dr.transform.position.z - z) < 1.25f)
                    dr.Kick(-1, null, 19f);
            foreach (var t in BreakTable.All.ToArray())
            {
                if (t == null || Mathf.Abs(t.transform.position.x - front) > 0.7f || Mathf.Abs(t.transform.position.z - z) > 1.3f) continue;
                if (InkFx.Instance != null) InkFx.Instance.Splash(t.transform.position + Vector3.up * 0.6f, new Vector3(-1f, 0.7f, 0f), 30, new Color(0.22f, 0.19f, 0.16f));
                Sound.Play(Sfx.Crate, 1f, t.transform.position);
                Destroy(t.gameObject);
            }
            foreach (var c in Enemy.Corpses)
                if (c != null && !tossed.Contains(c) && CarTouches(c.transform.position)) { tossed.Add(c); StartCoroutine(DvToss(c.transform, dvRun)); }
        }
    }
}
