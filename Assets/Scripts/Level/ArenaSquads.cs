using System.Collections.Generic;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>The squads of fight mode: a round is WAVES, and a wave is squads, each with a job, so what to do about them
    /// is the player's to work out (docs/design/fight_mode.md):
    ///   rush      weak men in together from one end          (one good blow each, keep moving)
    ///   runners   quick ones, darting in and out
    ///   pincer    two groups, both ends at once              (CROSSFIRE; or break one side fast)
    ///   wall      a doorman in front, a knife thrower behind (go round him, or kick low)
    ///   hold      a grappler to hold him, a pipe to use it   (the grappler first)
    ///   pipes     men with pipes
    ///   blades    men with swords
    ///   drop      men from above, round him
    ///   crew      the CREW BOSS (a red hard hat) and his men (him first: the rest lose their nerve)
    /// Written as "pincer3 hold" (3 a side, and a hold pair); a wave starts when the one before is nearly down.</summary>
    public static partial class ArenaSquads
    {
        public enum Door { Front, Behind, Left, Right, Above, Back, Car }

        public struct Man
        {
            public EnemyType type;
            public Door door;
            public bool leader;
        }

        public class Wave
        {
            public string call;
            public List<Man> men = new List<Man>();
            /// <summary>What happens as it begins, besides the men ("!raid" in the plan: "raid"), or null.</summary>
            public string happens;
        }

        /// <summary>A level's own way of fighting: its rounds, its endless mix, and its leader.</summary>
        public class Style
        {
            public (int cap, int attackers, float tough, bool boss, string[] waves)[] rounds;
            public string[] pool;
            /// <summary>The wave an endless round ends on.</summary>
            public string last;
            /// <summary>What the leader fights as.</summary>
            public EnemyType leaderType = Br;
            public string leader, teach, down, downBanner;
        }

        static Style Of(string id) => id switch
        {
            "warehouse" => WarehouseStyle,
            "street" => StreetStyle,
            "house" => HouseStyle,
            "park" => ParkStyle,
            "fortress" => FortressStyle,
            _ => null,
        };
        /// <summary>The style of the level being fought (null: man by man).</summary>
        public static Style Now => FightMode.Current != null ? Of(FightMode.Current.id) : null;

        const EnemyType Br = EnemyType.Brawler, Ru = EnemyType.Runner, Gr = EnemyType.Grabber, Dm = EnemyType.DoorMan,
                        Pi = EnemyType.Piper, Th = EnemyType.Thrower, Sw = EnemyType.Swordsman;

        /// <summary>THE WAREHOUSE, the night crew: rushes and pipes, men down from the beams. (cap: at once; attackers: at
        /// once swinging, one more while a crew boss stands; tough: their health and blows.)</summary>
        static readonly (int cap, int attackers, float tough, bool boss, string[] waves)[] Warehouse =
        {
            (4, 2, 0.80f, false, new[] { "rush3", "pincer2", "rush4", "rush3" }),
            (5, 2, 0.85f, false, new[] { "rush4", "runners3", "pincer3", "crew5" }),
            (5, 2, 0.88f, false, new[] { "runners3", "pincer2", "crew7" }),
            (6, 2, 0.90f, false, new[] { "rush5", "hold", "pincer4", "hold rush5" }),
            (7, 2, 0.95f, false, new[] { "pincer3", "pipes1 rush4", "drop3", "crew6 pipes2 runners2" }),
            (8, 2, 0.98f, false, new[] { "hold rush3", "pincer4", "crew6 rearcrew6" }),
            (8, 3, 1.00f, false, new[] { "pincer4", "wall", "drop4 runners2", "hold crew6", "wall rush4" }),
            (10, 3, 1.05f, false, new[] { "rush6", "blades1 pipes2", "pincer5", "hold drop4", "crew6 wall" }),
            (8, 3, 1.05f, true,  new[] { "pincer4", "crew6 blades1 pipes1" }),
        };

        static readonly Style WarehouseStyle = new Style
        {
            rounds = Warehouse,
            pool = new[] { "rush6", "pincer4", "hold rush4", "wall runners2", "drop4", "pipes3 rush2", "blades2 rush3", "crew6", "hold wall" },
            last = "crew6 pipes1 blades1",
            leader = "THE CREW BOSS  ·  RED HAT",
            teach = "THE CREW BOSS  ·  RED HAT: DROP HIM AND THE REST LOSE THEIR NERVE",
            down = "CREW BOSS DOWN", downBanner = "THE CREW BOSS IS DOWN  ·  THEY'VE LOST THEIR NERVE",
        };

        /// <summary>Does this level fight in squads?</summary>
        public static bool Has(string id) => Of(id) != null;

        /// <summary>Round r as squads, or null.</summary>
        public static ArenaPlan.Round For(string id, int r)
        {
            var st = Of(id);
            if (st == null) return null;
            int cap, att; float tough; bool boss; string[] waves;
            if (r <= st.rounds.Length) (cap, att, tough, boss, waves) = st.rounds[r - 1];
            else
            {
                // endless: any of them, more waves and tougher every round
                int e = r - st.rounds.Length;
                boss = false; cap = id == "house" ? 6 : 10; att = 3; tough = 1.05f + 0.05f * e;
                waves = new string[Mathf.Min(5 + e / 2, 8)];
                int last = -1;
                for (int i = 0; i < waves.Length; i++)
                {
                    int k = Random.Range(0, st.pool.Length);
                    if (k == last) k = (k + 1) % st.pool.Length;
                    waves[i] = st.pool[last = k];
                }
                waves[waves.Length - 1] = st.last;
            }
            var round = new ArenaPlan.Round { cap = cap, attackers = att, tough = tough, boss = boss, ways = ArenaPlan.Ways.AllRound, waves = new List<Wave>() };
            foreach (var w in waves) round.waves.Add(Parse(w, st));
            if (!boss && round.waves.Count > 1) round.waves[round.waves.Count - 1].call = "THE LAST OF THEM  ·  " + round.waves[round.waves.Count - 1].call;
            return round;
        }

        static Wave Parse(string text, Style st)
        {
            var w = new Wave();
            foreach (var part in text.Split(' '))
            {
                if (part[0] == '!') { w.happens = part.Substring(1); continue; }
                int d = part.Length;
                while (d > 0 && char.IsDigit(part[d - 1])) d--;
                string kind = part.Substring(0, d);
                int n = d < part.Length ? int.Parse(part.Substring(d)) : 1;
                void Add(EnemyType t, Door door, bool leader = false) => w.men.Add(new Man { type = t, door = door, leader = leader });
                string call = null;
                switch (kind)
                {
                    case "rush":
                        call = "THE RUSH";
                        for (int i = 0; i < n; i++) Add(i % 4 == 3 ? Ru : Br, Door.Front);
                        break;
                    case "runners":
                        call = "RUNNERS";
                        for (int i = 0; i < n; i++) Add(Ru, i % 2 == 0 ? Door.Front : Door.Behind);
                        break;
                    case "pincer":
                        call = "THE PINCER  ·  BOTH ENDS";
                        for (int i = 0; i < n; i++) { Add(Br, Door.Left); Add(i % 3 == 2 ? Ru : Br, Door.Right); }
                        break;
                    case "wall":
                        call = "THE WALL";
                        Add(Dm, Door.Front); Add(Th, Door.Front);
                        break;
                    case "hold":
                        call = "THE HOLD  ·  THE BIG ONE FIRST";
                        Add(Gr, Door.Front); Add(Pi, Door.Front);
                        break;
                    case "pipes":
                        call = "PIPES";
                        for (int i = 0; i < n; i++) Add(Pi, i % 2 == 0 ? Door.Front : Door.Behind);
                        break;
                    case "blades":
                        call = "BLADES";
                        for (int i = 0; i < n; i++) Add(Sw, Door.Front);
                        break;
                    case "car":
                        call = "A CARLOAD";
                        for (int i = 0; i < n; i++) Add(i % 4 == 3 ? Ru : Br, Door.Car);
                        break;
                    case "knives":                                     // at the back of both ends, out of reach
                        call = "KNIVES AT THE BACK";
                        for (int i = 0; i < n; i++) Add(Th, i % 2 == 0 ? Door.Front : Door.Behind);
                        break;
                    case "doors":                                      // one through each, all at the same moment
                        call = "EVERY DOOR";
                        for (int i = 0; i < n; i++) Add(i % 4 == 3 ? Ru : Br, (i % 4) switch { 0 => Door.Left, 1 => Door.Right, 2 => Door.Back, _ => Door.Above });
                        break;
                    case "hands":                                      // the big ones, one from each side
                        call = "THE BIG ONES  ·  DON'T GET HELD";
                        for (int i = 0; i < n; i++) Add(Gr, i % 2 == 0 ? Door.Front : Door.Behind);
                        break;
                    case "pack":                                       // circling, from both ends and the dark behind
                        call = "THE PACK";
                        for (int i = 0; i < n; i++) Add(Ru, (i % 3) switch { 0 => Door.Left, 1 => Door.Right, _ => Door.Back });
                        break;
                    case "dark":
                        call = "OUT OF THE DARK";
                        for (int i = 0; i < n; i++) Add(i % 4 == 3 ? Gr : Br, Door.Back);
                        break;
                    case "shields":                                    // shields in front, a blade behind them
                        call = "SHIELDS  ·  GO LOW";
                        for (int i = 0; i < n; i++) Add(Dm, i % 2 == 0 ? Door.Front : Door.Behind);
                        Add(Sw, Door.Front);
                        break;
                    case "drop":
                        call = "FROM ABOVE";
                        for (int i = 0; i < n; i++) Add(Br, Door.Above);
                        break;
                    case "crew":
                        call = st.leader;
                        Add(st.leaderType, Door.Front, true);
                        for (int i = 1; i < n; i++) Add(Br, i % 3 == 0 ? Door.Back : Door.Front);
                        break;
                    case "rearcrew":                                   // a second boss and his men, from the other end
                        w.call = "TWO LEADERS  ·  BOTH ENDS";
                        Add(st.leaderType, Door.Behind, true);
                        for (int i = 1; i < n; i++) Add(i % 4 == 3 ? Pi : Br, Door.Behind);
                        break;
                    default:
                        Debug.LogWarning("[Stick Wick] ArenaSquads: no squad called " + kind);
                        break;
                }
                if (w.call == null) w.call = call;
            }
            return w;
        }


        /// <summary>The round's men with today's twist on them.</summary>
        public static void Twist(ArenaPlan.Round r)
        {
            foreach (var w in r.waves)
            {
                if (FightMode.TwistOn(FightMode.Twist.DoubleTrouble))
                {
                    int extra = Mathf.RoundToInt(w.men.Count * 0.4f);
                    for (int i = 0; i < extra; i++) w.men.Add(new Man { type = i % 2 == 0 ? Br : Ru, door = i % 2 == 0 ? Door.Left : Door.Right });
                }
                for (int i = 0; i < w.men.Count; i++)
                {
                    var m = w.men[i];
                    if (FightMode.TwistOn(FightMode.Twist.ArmedToTheTeeth) && m.type == Br && !m.leader && i % 2 == 1) m.type = Pi;
                    if (FightMode.TwistOn(FightMode.Twist.BareKnuckle) && ArenaPlan.IsArmed(m.type)) m.type = Br;
                    w.men[i] = m;
                }
            }
            if (FightMode.TwistOn(FightMode.Twist.DoubleTrouble)) r.cap = Mathf.Min(r.cap + 1, 10);
        }
    }

    public partial class StoryIntro
    {
        List<ArenaSquads.Wave> sqWaves;
        int sqWave, sqMan, sqSide;
        float sqNextAt;
        bool sqLeaderTaught;
        Vector3 sqBackHome;
        bool sqBackMoved;
        readonly List<ArenaSquads.Man> sqExtra = new List<ArenaSquads.Man>();
        ArenaSquads.Style sqStyle;

        bool SquadsOn => arPlan != null && arPlan.waves != null;

        void SquadsStart()
        {
            Enemy.CrowdReset();
            Enemy.MaxCorpses = SquadsOn ? 8 : 40;                     // (ten men up: the floor can't keep forty bodies too)
            sqWaves = arPlan.waves;
            sqExtra.Clear();
            sqStyle = ArenaSquads.Now;
            if (!SquadsOn) return;
            Enemy.Crowd = true;
            var back = director != null ? director.spawnPoints[(int)SpawnKind.Background] : null;
            if (back != null) sqBackHome = back.position;
            sqBackMoved = false;
            Enemy.LeaderDown += OnLeaderDown;
            sqWave = sqMan = 0;
            sqNextAt = Time.time + 1.8f;
            WaveSide();
            SquadsLevelStart();
            WaveBegins();
        }

        // ---------------------------------------------------------------- the level's own (SquadsStreet...)
        void SquadsLevelStart()
        {
            switch (chapter) { case 3: StreetSquadsStart(); break; case 4: HouseSquadsStart(); break; case 5: ParkSquadsStart(); break; case 6: FortressSquadsStart(); break; }
        }
        void SquadsLevelTick(int active)
        {
            switch (chapter) { case 3: StreetSquadsTick(active); break; case 4: HouseSquadsTick(active); break; case 5: ParkSquadsTick(active); break; case 6: FortressSquadsTick(active); break; }
        }
        /// <summary>Leaving the arena, or the run over: everything of the level's put away (safe at any time).</summary>
        void SquadsLevelClear()
        {
            switch (chapter) { case 3: StreetSquadsClear(); break; case 4: HouseSquadsClear(); break; case 5: ParkSquadsClear(); break; case 6: FortressSquadsClear(); break; }
        }
        void WaveHappens(string what)
        {
            switch (chapter) { case 3: StreetHappens(what); break; case 6: FortressHappens(what); break; }
        }
        void WaveBegins()
        {
            if (sqWave < sqWaves.Count && !string.IsNullOrEmpty(sqWaves[sqWave].happens)) WaveHappens(sqWaves[sqWave].happens);
        }

        Look SquadLeaderLook() => chapter switch { 3 => Look.CrewCaller, 4 => Look.CrewSmoker, 5 => Look.CrewTracker, 6 => Look.CrewCaptain, _ => Look.CrewBoss };

        /// <summary>One more man than the round planned (a leader's call): in as soon as there's room.</summary>
        void SquadMore(EnemyType type, ArenaSquads.Door door)
        {
            sqExtra.Add(new ArenaSquads.Man { type = type, door = door });
            arQuota++;
        }

        /// <summary>The leader standing, or null.</summary>
        Enemy SquadLeader()
        {
            foreach (var e in arMen) if (e != null && e.Leader && e.Alive) return e;
            return null;
        }

        /// <summary>The end this wave's squads come in at (in front of him; each wave the other end if he stands by it).</summary>
        void WaveSide() { sqSide = ArenaFront() == SpawnKind.RightDoor ? 1 : -1; }

        void OnLeaderDown(Enemy e)
        {
            if (director == null) return;
            director.AddArenaScore(500, sqStyle != null ? sqStyle.down : null);
            if (sqStyle != null) director.ShowBanner(sqStyle.downBanner, 2.0f);
        }

        /// <summary>The wave's men in, one every third of a second while there's room; the next wave when this one is
        /// nearly down.</summary>
        void SquadsTick(int active)
        {
            Enemy.CrowdTick(hero);
            AttackTokens.Max = arBossIn ? 2 : Mathf.Min(3, arPlan.attackers + (Enemy.AnyLeader ? 1 : 0) - (Enemy.Smoke ? 1 : 0));
            SquadsLevelTick(active);
            if (sqExtra.Count > 0 && active < arCap + 1 && Time.time >= sqNextAt)
            {
                var x = sqExtra[0];
                sqExtra.RemoveAt(0);
                ArenaSpawn(x.type, SquadDoor(x.door));
                arSpawned++;
                sqNextAt = Time.time + 0.35f;
                return;
            }
            if (sqWave >= sqWaves.Count || Time.time < sqNextAt) return;
            var w = sqWaves[sqWave];
            if (sqMan >= w.men.Count)
            {
                if (active > Mathf.Max(1, arCap / 4)) return;
                sqWave++;
                sqMan = 0;
                sqNextAt = Time.time + 1.1f;
                if (sqWave < sqWaves.Count)
                {
                    WaveSide();
                    WaveBegins();
                    // a breath between waves
                    if (!FightMode.TwistOn(FightMode.Twist.NoMercy)) hero.HealBy(hero.maxHealth * 0.08f);
                }
                return;
            }
            if (active >= arCap) return;
            var m = w.men[sqMan];
            if (m.door == ArenaSquads.Door.Car && !SquadCarHere(w)) return;        // (it's on its way)
            var e = ArenaSpawn(m.type, SquadDoor(m.door));
            bool first = sqMan == 0;
            sqMan++;
            arSpawned++;
            sqNextAt = Time.time + Random.Range(0.28f, 0.45f);
            if (e == null) return;
            if (m.leader)
            {
                e.Leader = true;
                e.SetMaxHealth(e.maxHealth * 2.4f);
                e.transform.localScale *= 1.1f;
                Dress(e.body, SquadLeaderLook());
            }
            if (chapter == 5) ParkManIn(e);
            // a new kind: a look at him and how to beat him (once a run); else the wave's name
            string teach = m.leader ? (sqLeaderTaught ? null : sqStyle.teach) : arTaught.Contains(m.type) ? null : ArenaPlan.Teach(m.type);
            if (teach != null)
            {
                if (m.leader) sqLeaderTaught = true; else arTaught.Add(m.type);
                if (director != null) director.ShowBanner(teach, 3.0f);
                ArenaCine.Moment(ArenaCine.Kind.Introduce, e.Chest, e.transform);
                sqNextAt = Time.time + 1.6f;
            }
            else if (first && sqWave > 0 && director != null) director.ShowBanner(w.call, 1.6f);
        }

        /// <summary>The way in for him. The two ends: the arena's own, or in a long one (the street, the park, the hill) just
        /// out of the shot on that side of the hero, so nobody spends ten seconds running up.</summary>
        SpawnKind SquadDoor(ArenaSquads.Door d)
        {
            var pts = director != null ? director.spawnPoints : null;
            if (pts == null) return SpawnKind.RightDoor;
            float hx = hero.transform.position.x;
            var back = pts[(int)SpawnKind.Background];
            if (back != null && sqBackMoved) { back.position = sqBackHome; sqBackMoved = false; }
            SpawnKind End(int side)
            {
                for (int turn = 0; turn < 2; turn++, side = -side)
                {
                    var k = side > 0 ? SpawnKind.RightDoor : SpawnKind.LeftDoor;
                    var t = pts[(int)k];
                    if (t == null) continue;
                    if (hero.arenaMaxX - hero.arenaMinX > 26f)
                    {
                        float x = side > 0 ? Mathf.Min(hero.arenaMaxX - 0.8f, hx + SquadOutOfShot) : Mathf.Max(hero.arenaMinX + 0.8f, hx - SquadOutOfShot);
                        t.position = new Vector3(x, chapter == 6 ? FloorAt(x, hero.transform.position.y) + 0.1f : t.position.y, 0f);
                    }
                    if (Mathf.Abs(t.position.x - hx) >= 2.2f) return k;           // (not the way in he's standing on)
                }
                return chapter == 6 ? SpawnKind.RightDoor : SpawnKind.Background;          // (Kessel Hill has no back way in)
            }
            if (chapter == 6 && (d == ArenaSquads.Door.Back || d == ArenaSquads.Door.Above)) return End(-sqSide);
            switch (d)
            {
                case ArenaSquads.Door.Left: return End(-1);
                case ArenaSquads.Door.Right: return End(1);
                case ArenaSquads.Door.Behind: return End(-sqSide);
                case ArenaSquads.Door.Back: return SpawnKind.Background;
                case ArenaSquads.Door.Above: return chapter != 1 || arZone == 2 ? SpawnKind.UpperDoor : SpawnKind.Ceiling;    // (off the mezzanine, or down from the beams)
                case ArenaSquads.Door.Car: if (back != null) { back.position = SquadCarDoor(); sqBackMoved = true; } return SpawnKind.Background;
            }
            return End(sqSide);
        }

        const float SquadOutOfShot = 12.5f;
    }
}
