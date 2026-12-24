using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>FIGHT MODE in the story's own places (FightMode.Active): the chapter's set, its props and its hazards,
    /// and the story's combat exactly as in the story (the V4 body and every move, the contact controls, CROSSFIRE,
    /// the weapons, the men's story brain), but no story: rounds of men, endless, for the score.
    ///
    /// THE RUN (the Tower's pattern, docs/design/fight_mode.md):
    ///   · a ROUND is fought in one of the level's arenas (the chapter's own fight zones, in turn, round after round);
    ///     it brings 6 + 2 x round men (22 at most), never more than 3 on him at once at first, 4 from round 2, 5 from
    ///     round 4 (the house's rooms: 4), each arriving when there is room, at a random moment, through a random one of
    ///     the zone's own ways in (the far end, the near end, out of the back), never the one he's standing at;
    ///   · THE WAREHOUSE is fought in squads instead (ArenaSquads, EnemySquad): waves of them, up to ten men on him;
    ///   · who comes is the chapter's own crowd: brawlers, runners, grapplers, the doorman's sheet of iron, and more of
    ///     them armed as the rounds go on (the warehouse's pipes and, later, a sword; the street's and the park's knife
    ///     throwers; the fortress's swordsmen); each round they're a little tougher;
    ///   · the campaign's last round, and only that one, ends with the chapter's boss (the Foreman, the Driver, Silas, the
    ///     Handler, the Warden), with a slow-motion entrance and a slow-motion end;
    ///   · a round cleared: the last man in slow motion, the round's bonus (time, damage taken), a breath (a third of
    ///     his health back), and the cut to the next arena; the K.O. ends the run: score, round, records.
    /// The chapter's hazards keep running (the train under the railway, Kessel Hill's barrels, gusts and bell), the men
    /// box him in for CROSSFIRE (StoryCrossfire), a lookout may be posted to take quietly, and every arena is dressed
    /// with more to fight with (ArenaKit: ropes and bars to swing on, tables to go through, crates and drums).</summary>
    public partial class StoryIntro
    {
        /// <summary>Kessel Hill's levels fought in: the switchback road, the great stair (its barrels), the wall walk
        /// (its gusts), the courtyard (the bell).</summary>
        static readonly int[] KesselArenas = { 0, 1, 4, 6 };

        readonly List<Enemy> arMen = new List<Enemy>();
        int arRound, arArena, arQuota, arSpawned, arCap;
        bool arBossRound, arBossIn, arBossDown, arClearing, arOver, arNewBest;
        float arNextSpawn, arFade, arHealthAtStart, arRoundStart;
        int arScoreAtStart;
        Enemy arBoss;
        string arArenaName = "";
        GUIStyle arBig, arSmall;

        /// <summary>The level starts: the scene as the story left it, the first arena, round 1.</summary>
        void BeginArena()
        {
            NewRun();                                              // no test flags, no checkpoint carried in
            HeroController.RageScale = 1f;
            Enemy.RageFear = false;
            WaveDirector.ArenaMode = true;
            WaveDirector.StoryBoss = true;                         // the bosses' entrances and ends are the arena's
            Enemy.StoryFinale = EndIt(ArenaBossFinale);                       // END IT first (EndIt.cs)
            ArenaCine.Reset();
            if (cam != null) cam.FightFraming(true);              // every man in the fight in the shot, big enough to read
            ArenaCine.Hero = hero;
            ArenaCine.IsRoundsLast = ArenaIsLast;
            if (chapter == 3) FindStreetProps();
            if (chapter == 4) PlaceShelfWalkie();                 // THE HOUSE: the walkie on Maya's shelf, as in the story
            if (chapter == 6) ArenaKesselGates();
            hero.PutAwayKnife();
            arRound = 1;
            sqLeaderTaught = false;
            arOver = false;
            ArenaEnter(ArenaFor(1));
            Sound.Tension(true);
            if (FightMode.ContractRun && director != null)
                director.ShowBanner($"CONTRACT  ·  {FightMode.TwistTitle(FightMode.ContractTwist)}  ·  REACH ROUND {FightMode.ContractRound}", 3.4f);
        }

        void ArenaKesselGates()
        {
            // the portcullises raised (as the climb finds them)
            kPortA = Find("KPortcullisA");
            kPortB = Find("KPortcullisB");
            if (kPortA != null) { kPortAUp = kPortA.position + Vector3.up * 4.2f; kPortA.position = kPortAUp; }
            if (kPortB != null) { kPortBUp = kPortB.position + Vector3.up * 4.2f; kPortB.position = kPortBUp; }
        }

        /// <summary>Into arena a: the chapter's own zone (its walls, its ways in, its props, his place), cleared of
        /// everyone, dressed, and the round begins.</summary>
        /// <summary>The boss's own ground (the campaign's last round), in place of an arena index.</summary>
        const int BossGround = -1;
        /// <summary>The chapter's zone the boss's ground falls back to when it has no set piece of its own.</summary>
        int BossFallbackZone => chapter == 4 ? 3 : 3;
        int arZone, arKesselLevel;

        /// <summary>Where round r is fought: the boss's ground for the campaign's last, else the arenas in turn.</summary>
        int ArenaFor(int r)
        {
            if (r == ArenaPlan.Campaign) return BossGround;
            int n = r - 1 - (r > ArenaPlan.Campaign ? 1 : 0);
            return n % FightMode.Current.arenas.Length;
        }

        void ArenaEnter(int a)
        {
            var L = FightMode.Current;
            SquadsLevelClear();
            ArenaBossClear();                                      // a set piece's things put back (the crane, the car, the van)
            arArena = a;
            bool boss = a == BossGround;
            arArenaName = boss ? L.bossArena : L.arenas[a % L.arenas.Length];
            foreach (var e in Enemy.All.ToArray()) if (e != null) Destroy(e.gameObject);     // the last arena's men and bodies
            // the settled bodies too (a body that has settled is out of Enemy.All: it's only in the queue), and the ink
            // (a long run comes back round to the same arenas)
            foreach (var c in Enemy.Corpses) if (c != null) Destroy(c);
            Enemy.Corpses.Clear();
            ShieldFall.ClearAll();
            if (InkFx.Instance != null) InkFx.Instance.ClearStains();
            arMen.Clear();
            kMen.Clear();
            // the boss's ground: the chapter's own set-up of it (ArenaBoss*.cs), or else its last zone
            bool ground = boss && ArenaBossGround();
            arZone = boss ? BossFallbackZone : a;
            if (!ground)
                switch (chapter)
                {
                    case 1: BeginHall(arZone, true); break;
                    case 3: StartStreetZone(arZone, true); break;
                    case 4: StartHomeRoom(arZone, true); break;
                    case 5: StartParkZone(arZone, true); break;
                    case 6: arKesselLevel = KesselArenas[arZone]; StartCoroutine(BeginLevel(arKesselLevel, true)); ArenaKesselDoors(); break;
                }
            phase = Phase.Arena;
            barsPx = 0f;
            // the story's own men brought in by the zone go (a lookout at his post stays: one to take quietly)
            foreach (var e in Enemy.All.ToArray())
            {
                if (e == null) continue;
                if (e.Unaware) arMen.Add(e);
                else Destroy(e.gameObject);
            }
            ArenaKit.Dress(chapter, boss ? -1 : a, hero.arenaMinX, hero.arenaMaxX, hero.transform.position.y, director != null ? director.weaponMaterial : null);
            StartRound();
        }

        /// <summary>Kessel Hill's levels bring their men in their own way; here they come in at the level's two ends.</summary>
        void ArenaKesselDoors()
        {
            if (director == null) return;
            var L = KesselPlan.Levels[arKesselLevel];
            var pts = director.spawnPoints;
            void At(SpawnKind k, Vector3 p) { var t = pts[(int)k]; if (t != null) t.position = p; }
            At(SpawnKind.RightDoor, new Vector3(kx1 - 0.8f, FloorAt(kx1 - 0.8f, L.y), 0f));
            At(SpawnKind.LeftDoor, new Vector3(kx0 + 0.8f, FloorAt(kx0 + 0.8f, L.y), 0f));
        }

        ArenaPlan.Round arPlan;
        List<EnemyType> arQueue = new List<EnemyType>();
        readonly HashSet<EnemyType> arTaught = new HashSet<EnemyType>();
        int arSide = 1;

        /// <summary>The round's plan (ArenaPlan: the level's campaign, then endless), its men in order, the twist applied.</summary>
        void StartRound()
        {
            var L = FightMode.Current;
            arPlan = ArenaPlan.For(L.id, arRound);
            // the contract's twist
            if (FightMode.TwistOn(FightMode.Twist.DoubleTrouble))
            {
                int extra = Mathf.RoundToInt(arPlan.roster.Count * 0.4f);
                for (int i = 0; i < extra; i++) arPlan.roster.Add(i % 2 == 0 ? EnemyType.Brawler : EnemyType.Runner);
                arPlan.cap = Mathf.Min(arPlan.cap + 1, chapter == 4 ? 4 : 5);
            }
            if (FightMode.TwistOn(FightMode.Twist.ArmedToTheTeeth))
                for (int i = 0; i < arPlan.roster.Count; i++)
                    if (arPlan.roster[i] == EnemyType.Brawler && i % 2 == 1) arPlan.roster[i] = ArenaArmedKind();
            if (FightMode.TwistOn(FightMode.Twist.BareKnuckle))
            {
                for (int i = 0; i < arPlan.roster.Count; i++) if (ArenaPlan.IsArmed(arPlan.roster[i])) arPlan.roster[i] = EnemyType.Brawler;
                if (ArenaPlan.IsArmed(arPlan.featured)) arPlan.hasFeatured = false;
            }
            SquadsStart();
            if (SquadsOn)
            {
                ArenaSquads.Twist(arPlan);
                arQueue.Clear();
                arQuota = 0;
                foreach (var w in arPlan.waves) arQuota += w.men.Count;
            }
            else
            {
                arQueue = ArenaPlan.Order(arPlan);
                arQuota = arQueue.Count;
            }
            arSpawned = 0;
            arBossRound = arPlan.boss;
            arBossIn = arBossDown = false;
            arBoss = null;
            arClearing = false;
            arCap = SquadsOn ? arPlan.cap : Mathf.Min(arPlan.cap, chapter == 4 ? 4 : 5);   // the house's rooms are small
            AttackTokens.Max = arPlan.attackers;                     // how many may swing at him together
            arNextSpawn = Time.time + 1.8f;
            arScoreAtStart = director != null ? director.Score : 0;
            arHealthAtStart = hero.Health;
            arRoundStart = Time.time;
            if (director != null)
            {
                string of = arRound <= ArenaPlan.Campaign ? $"ROUND {arRound} OF {ArenaPlan.Campaign}" : $"ROUND {arRound}  ·  ENDLESS";
                string first = arRound == 1 ? $"{L.name}  ·  {L.crew}  ·  " : "";
                director.ShowBanner(first + of + $"  ·  {arArenaName}" + (arBossRound ? $"  ·  {L.boss} IS COMING" : ""), arRound == 1 ? 3.6f : 2.8f);
            }
            Sound.Play(Sfx.CineHit, 0.5f);
        }

        EnemyType ArenaArmedKind()
        {
            switch (FightMode.Current.id)
            {
                case "street": case "park": return Random.value < 0.5f ? EnemyType.Thrower : EnemyType.Piper;
                case "fortress": return Random.value < 0.5f ? EnemyType.Swordsman : EnemyType.Piper;
            }
            return EnemyType.Piper;
        }

        void UpdateArena()
        {
            if (arOver) return;
            if (hero.IsDead) { ArenaOver(); return; }
            arMen.RemoveAll(e => e == null || !e.Alive);
            // the chapter's hazards keep running
            if (chapter == 3 && arArena == 2) UpdateTrain();
            if (chapter == 6) { kMen.Clear(); kMen.AddRange(arMen); UpdateKessel(); }
            if (arBossIn && !arBossDown) ArenaBossTick();                 // the boss's set piece (ArenaBoss*.cs)
            if (FightMode.TwistOn(FightMode.Twist.BareKnuckle))
                foreach (var p in WeaponPickup.All.ToArray()) if (p != null) Destroy(p.gameObject);
            if (arClearing) return;

            int active = 0;
            foreach (var e in arMen) if (e != null && e.Alive && !e.Unaware && !e.Fleeing) active++;
            if (SquadsOn) SquadsTick(active);
            if (SquadsOn && arSpawned < arQuota) return;
            if (arSpawned < arQuota)
            {
                var next = arQueue[arSpawned];
                // the round's new kind comes ALONE, the first time: when the floor is nearly clear, in front of him,
                // with a line on how to beat him
                bool teach = arPlan.hasFeatured && next == arPlan.featured && !arTaught.Contains(next);
                int room = teach ? Mathf.Min(arCap, 1 + active) : arCap;
                bool due = Time.time >= arNextSpawn || (active == 0 && Time.time >= arNextSpawn - 1.2f);
                if (teach) due = active <= 1 && Time.time >= arNextSpawn - 0.6f;
                if (active < room && due)
                {
                    var e = ArenaSpawn(next, teach ? ArenaFront() : ArenaDoor());
                    arSpawned++;
                    if (teach)
                    {
                        arTaught.Add(next);
                        if (director != null && arPlan.teach != null) director.ShowBanner(arPlan.teach, 3.6f);
                        if (e != null) ArenaCine.Moment(ArenaCine.Kind.Introduce, e.Chest, e.transform);
                        arNextSpawn = Time.time + 3.2f;                          // a moment with him alone
                    }
                    else arNextSpawn = Time.time + Random.Range(0.9f, 2.4f) * (active >= 2 ? 1f : 0.5f) * (arRound <= 2 ? 1.4f : 1f);
                }
            }

            else if (arBossRound && !arBossIn) { if (active == 0) ArenaBossIn(); }
            else if (active == 0 && (!arBossRound || arBossDown)) StartCoroutine(RoundClear());
        }

        /// <summary>Who comes: the chapter's own crowd, armed more often as the rounds go on.</summary>
        EnemyType ArenaPick()
        {
            string id = FightMode.Current.id;
            float armed = Mathf.Clamp(0.12f + 0.06f * arRound, 0f, 0.55f);
            if (FightMode.TwistOn(FightMode.Twist.ArmedToTheTeeth)) armed = 1f;
            if (FightMode.TwistOn(FightMode.Twist.BareKnuckle)) armed = 0f;
            if (Random.value < armed)
            {
                float r = Random.value;
                switch (id)
                {
                    case "warehouse": return arRound >= 4 && r < 0.25f ? EnemyType.Swordsman : EnemyType.Piper;
                    case "street": return r < 0.35f ? EnemyType.Thrower : EnemyType.Piper;
                    case "house": return r < 0.2f ? EnemyType.Thrower : EnemyType.Piper;
                    case "park": return r < 0.35f ? EnemyType.Thrower : EnemyType.Piper;
                    case "fortress": return r < 0.55f ? EnemyType.Swordsman : EnemyType.Piper;
                }
                return EnemyType.Piper;
            }
            float u = Random.value;
            if (u < 0.55f) return EnemyType.Brawler;
            if (u < 0.78f) return EnemyType.Runner;
            if (u < 0.94f) return EnemyType.Grabber;
            return id == "house" ? EnemyType.Brawler : EnemyType.DoorMan;
        }

        /// <summary>Which way in, by the round's plan: in front of him (where he faces), from both ends in turn, or from
        /// everywhere (out of the back too); never the way in he's standing by.</summary>
        SpawnKind ArenaDoor()
        {
            var ways = arPlan != null ? arPlan.ways : ArenaPlan.Ways.AllRound;
            if (ways == ArenaPlan.Ways.Front) return ArenaFront();
            float hx = hero.transform.position.x;
            var pts = director != null ? director.spawnPoints : null;
            bool Near(SpawnKind k) => pts != null && pts[(int)k] != null && Mathf.Abs(pts[(int)k].position.x - hx) < 2.6f;
            if (ways == ArenaPlan.Ways.AllRound)
            {
                if (chapter != 6 && Random.value < 0.28f && !Near(SpawnKind.Background)) return SpawnKind.Background;
                if (chapter == 1 && Random.value < 0.12f && !Near(SpawnKind.UpperDoor)) return SpawnKind.UpperDoor;
            }
            arSide = -arSide;                                            // both ends in turn
            var side = arSide > 0 ? SpawnKind.RightDoor : SpawnKind.LeftDoor;
            if (Near(side)) side = side == SpawnKind.RightDoor ? SpawnKind.LeftDoor : SpawnKind.RightDoor;
            return side;
        }

        /// <summary>The way in in front of him (the end he faces), unless he's standing at it.</summary>
        SpawnKind ArenaFront()
        {
            var side = hero.Facing > 0 ? SpawnKind.RightDoor : SpawnKind.LeftDoor;
            var pts = director != null ? director.spawnPoints : null;
            if (pts != null && pts[(int)side] != null && Mathf.Abs(pts[(int)side].position.x - hero.transform.position.x) < 2.6f)
                side = side == SpawnKind.RightDoor ? SpawnKind.LeftDoor : SpawnKind.RightDoor;
            return side;
        }

        Enemy ArenaSpawn(EnemyType type, SpawnKind kind)
        {
            if (director == null) return null;
            var e = director.SpawnScripted(type, kind);
            if (e == null) return null;
            // the round's toughness: softer at first (less health, lighter blows), harder later
            float k = arPlan != null ? arPlan.tough : 1f;
            // (a crowd's men go down quicker: two good blows for an ordinary one)
            float hpK = !SquadsOn ? k : k * (type == EnemyType.Brawler || type == EnemyType.Runner ? 0.6f : 0.75f);
            if (Mathf.Abs(hpK - 1f) > 0.001f) e.SetMaxHealth(e.maxHealth * hpK);
            e.DamageScale *= k < 1f ? Mathf.Lerp(0.6f, 1f, Mathf.InverseLerp(0.8f, 1f, k)) : k;
            if (FightMode.TwistOn(FightMode.Twist.GlassJaw)) e.DamageScale *= 2f;
            arMen.Add(e);
            if (chapter == 4 && arZone == 2 && arArena != BossGround && SquadsOn && kind == SpawnKind.UpperDoor) StartCoroutine(DownTheStairs(e));     // the hall's, down the stairs
            return e;
        }

        // ------------------------------------------------------------------ the bosses' set pieces (one file each)
        bool ArenaBossGround()
        {
            switch (chapter) { case 1: return ForemanGround(); case 3: return DriverGround(); case 4: return CleanerGround(); case 5: return HandlerGround(); case 6: return WardenGround(); }
            return false;
        }
        Enemy ArenaBossSetPiece(float strength)
        {
            switch (chapter) { case 1: return ForemanSetPiece(strength); case 3: return DriverSetPiece(strength); case 4: return CleanerSetPiece(strength); case 5: return HandlerSetPiece(strength); case 6: return WardenSetPiece(strength); }
            return null;
        }
        void ArenaBossTick()
        {
            switch (chapter) { case 1: ForemanTick(); break; case 3: DriverTick(); break; case 4: CleanerTick(); break; case 5: HandlerTick(); break; case 6: WardenTick(); break; }
        }
        void ArenaBossClear()
        {
            switch (chapter) { case 1: ForemanClear(); break; case 3: DriverClear(); break; case 4: CleanerClear(); break; case 5: HandlerClear(); break; case 6: WardenClear(); break; }
        }

        /// <summary>Is this man (just down) the round's last: nobody else to come and nobody else standing?</summary>
        bool ArenaIsLast(Enemy down)
        {
            if (arClearing || arSpawned < arQuota || (arBossRound && !arBossIn)) return false;
            foreach (var e in arMen) if (e != null && e != down && e.Alive && !e.Unaware) return false;
            return !(arBossRound && arBoss != null && arBoss != down && arBoss.Alive);
        }

        // ------------------------------------------------------------------ the boss
        void ArenaBossIn()
        {
            arBossIn = true;
            if (director == null) { arBossDown = true; return; }
            string id = FightMode.Current.id;
            float k = ArenaPlan.BossStrength;
            // the chapter's own boss with his set piece (ArenaBoss*.cs: the crane, the car, the van...), or else as a fighter
            Enemy b = ArenaBossSetPiece(k);
            if (b != null) id = "";
            switch (id)
            {
                case "warehouse":
                    WaveDirector.BossWeapon = FightStyle.Pipe;                     // his crowbar
                    b = director.SpawnScripted(EnemyType.Brute, SpawnKind.RightDoor);
                    WaveDirector.BossWeapon = FightStyle.Fists;
                    if (b != null) { b.Foreman = true; b.Guard = true; b.SetMaxHealth(b.maxHealth * 1.4f * k); Dress(b.body, Look.Foreman); }
                    break;
                case "street":
                    WaveDirector.BossWeapon = FightStyle.Pipe;                     // the tire iron
                    b = director.SpawnScripted(EnemyType.Brute, SpawnKind.RightDoor);
                    WaveDirector.BossWeapon = FightStyle.Fists;
                    if (b != null)
                    {
                        b.MakeDriver(b.maxHealth * 0.85f * k);
                        Dress(b.body, Look.Driver);
                        if (arRound >= 6) { b.ShowIron(true); b.DriverPhase = 2; }    // the second time: the iron from the start
                    }
                    break;
                case "house":
                    b = director.SpawnScripted(EnemyType.Brute, SpawnKind.RightDoor);
                    if (b != null) { b.MakeCleaner(b.maxHealth * 0.75f * k); Dress(b.body, Look.Cleaner); }
                    break;
                case "park":
                    b = director.SpawnScripted(EnemyType.Brute, SpawnKind.RightDoor);
                    if (b != null) { b.MakeHandler(b.maxHealth * 0.8f * k); Dress(b.body, Look.Handler); }
                    break;
                case "":
                    break;
                default:
                    WaveDirector.BossWeapon = FightStyle.Pipe;
                    b = director.SpawnScripted(EnemyType.Brute, SpawnKind.RightDoor);
                    WaveDirector.BossWeapon = FightStyle.Fists;
                    if (b != null)
                    {
                        b.MakeDriver(b.maxHealth * 1.15f * k);
                        b.transform.localScale = Vector3.one * 1.22f;
                        b.ShowIron(true);
                        b.DriverPhase = 2;
                        Dress(b.body, Look.Warden);
                    }
                    break;
            }
            if (b == null) { arBossDown = true; return; }
            arBoss = b;
            arMen.Add(b);
            b.arenaMinX = hero.arenaMinX; b.arenaMaxX = hero.arenaMaxX;
            // his entrance: slow motion, the camera on him, his name
            director.ShowBanner(FightMode.Current.boss, 2.6f);
            Sound.Play(Sfx.CineMassive, 0.9f);
            Sound.Tension(true);
            ArenaCine.Moment(ArenaCine.Kind.BossIn, b.Chest, b.transform);
        }

        // (the boss's last blow and his finish: ArenaFinish.cs)

        // ------------------------------------------------------------------ between rounds
        IEnumerator RoundClear()
        {
            arClearing = true;
            float secs = Time.time - arRoundStart;
            float lost = Mathf.Max(0f, arHealthAtStart - hero.Health);
            int bonus = 400 * arRound + Mathf.Max(0, 900 - Mathf.RoundToInt(secs * 6f)) + (lost < 0.5f ? 1000 : 0);
            if (FightMode.TwistOn(FightMode.Twist.GlassJaw)) bonus *= 2;
            if (director != null)
            {
                director.AddArenaScore(bonus, lost < 0.5f ? "UNTOUCHED" : null);
                director.ShowBanner($"ROUND {arRound} CLEAR  ·  +{bonus:N0}", 2.4f);
            }
            Sound.Tension(false);
            Sound.Play(Sfx.WaveClear, 0.8f);
            if (arRound == ArenaPlan.Campaign && FightMode.MarkMastered(FightMode.Current) && director != null)
                director.ShowBanner($"{FightMode.Current.name}  ·  MASTERED  ·  ENDLESS FROM HERE", 3.4f);
            if (FightMode.ContractRun && arRound >= FightMode.ContractRound && FightMode.FulfilContract() && director != null)
                director.ShowBanner($"CONTRACT FULFILLED  ·  STREAK {FightMode.Streak}", 3f);
            // a breath: a third of his health back (none, under the contract's NO MERCY)
            if (!FightMode.TwistOn(FightMode.Twist.NoMercy)) hero.HealBy(hero.maxHealth * 0.33f);
            float t = 0f;
            while (t < 2.6f) { t += Time.unscaledDeltaTime; if (hero.IsDead) yield break; yield return null; }
            // the cut to the next arena
            while (arFade < 1f) { arFade = Mathf.MoveTowards(arFade, 1f, Time.unscaledDeltaTime / 0.4f); yield return null; }
            arRound++;
            ArenaEnter(ArenaFor(arRound));
            Sound.Tension(true);
            while (arFade > 0f) { arFade = Mathf.MoveTowards(arFade, 0f, Time.unscaledDeltaTime / 0.5f); yield return null; }
        }

        /// <summary>K.O.: the run is over; its records kept (the director's card shows them; a tap fights again).</summary>
        void ArenaOver()
        {
            arOver = true;
            int score = director != null ? director.Score : 0;
            arNewBest = FightMode.Record(FightMode.Current, score, arRound);
            WaveDirector.ArenaResults = $"ROUND {arRound}  ·  {arArenaName}   ·   BEST {FightMode.BestScore(FightMode.Current):N0} (ROUND {FightMode.BestRound(FightMode.Current)})" +
                                        (arNewBest ? "   ·   NEW BEST" : "");
        }

        // ------------------------------------------------------------------ on screen
        void ArenaGUI(float w, float h)
        {
            if (arBig == null)
            {
                var font = Resources.Load<Font>("Fonts/BebasNeue-Regular");
                var body = Resources.Load<Font>("Fonts/BarlowCondensed-SemiBold");
                arBig = new GUIStyle { font = font, fontSize = 30, alignment = TextAnchor.UpperRight };
                arSmall = new GUIStyle { font = body, fontSize = 16, alignment = TextAnchor.UpperRight };
            }
            if (!arOver && director != null && !fnOn)
            {
                var r = new Rect(w - 330, 62, 310, 34);
                arBig.normal.textColor = new Color(0f, 0f, 0f, 0.6f);
                GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), director.Score.ToString("N0"), arBig);
                arBig.normal.textColor = Color.white;
                GUI.Label(r, director.Score.ToString("N0"), arBig);
                arSmall.normal.textColor = new Color(1f, 1f, 1f, 0.8f);
                string left = arBossRound && !arBossDown ? (arBossIn ? FightMode.Current.boss : $"{Mathf.Max(0, arQuota - arSpawned)} MORE, THEN {FightMode.Current.boss}")
                                                         : $"{Mathf.Max(0, arQuota - arSpawned) + arMen.Count} LEFT";
                string rn = arRound <= ArenaPlan.Campaign ? $"ROUND {arRound}/{ArenaPlan.Campaign}" : $"ROUND {arRound}";
                GUI.Label(new Rect(r.x, r.yMax, r.width, 22), $"{rn}  ·  {arArenaName}  ·  {left}", arSmall);
            }
            if (!arOver && !fnOn) ArenaBossBar(w);
            if (!arOver && sqRaidOn) CarPromptGUI(w, h);
            FinishGUI(w, h);                                   // the boss's finish: his name in the bar, DOWN
            if (arFade > 0.001f)
            {
                var old = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, arFade);
                GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
                GUI.color = old;
            }
        }

        /// <summary>The boss's health and his phase across the top, as the story draws it in the chapter's own screen
        /// (ParkGUI, FortressGUI), which fight mode doesn't draw: for the Handler, the Warden and a stand-in boss. The
        /// Foreman, the Driver and Silas draw their own (ArenaBossForeman, ArenaBossDriver, ArenaBossCleaner). Not
        /// during his entrance (his phases start as it ends), and kept clear of the score and round in the corner.</summary>
        void ArenaBossBar(float w)
        {
            var b = arBoss;
            if (b == null || !b.Alive || arBossDown || barsPx > 1f) return;
            if (b == foreman || b == driver || b == cleaner) return;
            string ph = "";
            if (b == handler)
            {
                if (handlerStage < 1 || handlerStage >= 5) return;
                ph = handlerStage >= 3 ? "III  ·  CORNERED" : handlerStage == 2 ? "II  ·  THE KNUCKLES" : "I  ·  THE GRIP";
            }
            else if (b == warden)
            {
                if (wardenStage < 1 || wardenStage >= 5) return;
                ph = wardenStage >= 3 ? "III  ·  BARE HANDS" : wardenStage == 2 ? "II  ·  THE CHANDELIERS" : "I  ·  THE CHAIN";
            }
            float bw = Mathf.Min(460f, w * 0.4f), y = 96f;
            float x = Mathf.Max(24f, Mathf.Min((w - bw) * 0.5f, w - 350f - bw));
            Fill(new Rect(x - 2, y - 2, bw + 4, 14), new Color(0f, 0f, 0f, 0.6f));
            Fill(new Rect(x, y, bw * b.HealthFraction, 10), new Color(0.85f, 0.85f, 0.85f));
            if (ph.Length > 0)
                foreach (float mk in new[] { 0.6f, 0.3f }) Fill(new Rect(x + bw * mk - 1, y - 3, 2, 16), new Color(0.8f, 0.06f, 0.07f));
            var align = cap.alignment;
            cap.alignment = TextAnchor.MiddleCenter;
            cap.normal.textColor = new Color(1f, 1f, 1f, 0.9f);
            string name = Spaced(FightMode.Current != null ? FightMode.Current.boss : "THE BOSS");
            GUI.Label(new Rect(x - 120f, y - 30, bw + 240f, 26), ph.Length > 0 ? name + "     " + ph : name, cap);
            cap.alignment = align;
        }
    }
}
