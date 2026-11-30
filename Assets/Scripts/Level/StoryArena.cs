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
    ///   · who comes is the chapter's own crowd: brawlers, runners, grapplers, the doorman's sheet of iron, and more of
    ///     them armed as the rounds go on (the warehouse's pipes and, later, a sword; the street's and the park's knife
    ///     throwers; the fortress's swordsmen); each round they're a little tougher;
    ///   · every third round ends with the chapter's boss (the Foreman, the Driver, Silas, the Handler, the Warden),
    ///     stronger each time round, with a slow-motion entrance and a slow-motion end;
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
        float arNextSpawn, arFade, arHealthAtStart, arRoundStart, arBestShownUntil;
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
            Enemy.StoryFinale = ArenaBossFinale;
            ArenaCine.Reset();
            ArenaCine.Hero = hero;
            ArenaCine.IsRoundsLast = ArenaIsLast;
            if (chapter == 3) FindStreetProps();
            if (chapter == 6) ArenaKesselGates();
            hero.PutAwayKnife();
            arRound = 1;
            arOver = false;
            ArenaEnter(0);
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
        void ArenaEnter(int a)
        {
            var L = FightMode.Current;
            arArena = a;
            arArenaName = L.arenas[a % L.arenas.Length];
            foreach (var e in Enemy.All.ToArray()) if (e != null) Destroy(e.gameObject);     // the last arena's men and bodies
            Enemy.Corpses.Clear();
            arMen.Clear();
            kMen.Clear();
            switch (chapter)
            {
                case 1: BeginHall(a, true); break;
                case 3: StartStreetZone(a, true); break;
                case 4: StartHomeRoom(a, true); break;
                case 5: StartParkZone(a, true); break;
                case 6: StartCoroutine(BeginLevel(KesselArenas[a], true)); ArenaKesselDoors(); break;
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
            ArenaKit.Dress(chapter, a, hero.arenaMinX, hero.arenaMaxX, hero.transform.position.y, director != null ? director.weaponMaterial : null);
            StartRound();
        }

        /// <summary>Kessel Hill's levels bring their men in their own way; here they come in at the level's two ends.</summary>
        void ArenaKesselDoors()
        {
            if (director == null) return;
            var L = KesselPlan.Levels[KesselArenas[arArena]];
            var pts = director.spawnPoints;
            void At(SpawnKind k, Vector3 p) { var t = pts[(int)k]; if (t != null) t.position = p; }
            At(SpawnKind.RightDoor, new Vector3(kx1 - 0.8f, FloorAt(kx1 - 0.8f, L.y), 0f));
            At(SpawnKind.LeftDoor, new Vector3(kx0 + 0.8f, FloorAt(kx0 + 0.8f, L.y), 0f));
        }

        void StartRound()
        {
            bool dbl = FightMode.TwistOn(FightMode.Twist.DoubleTrouble);
            arQuota = Mathf.Min(6 + 2 * arRound, 22);
            if (dbl) arQuota = Mathf.RoundToInt(arQuota * 1.4f);
            arSpawned = 0;
            arBossRound = arRound % 3 == 0;
            arBossIn = arBossDown = false;
            arBoss = null;
            arClearing = false;
            int maxCap = chapter == 4 ? 4 : 5;                     // the house's rooms are small
            arCap = dbl ? maxCap : Mathf.Min(maxCap, 3 + (arRound >= 2 ? 1 : 0) + (arRound >= 4 ? 1 : 0));
            arNextSpawn = Time.time + 1.8f;
            arScoreAtStart = director != null ? director.Score : 0;
            arHealthAtStart = hero.Health;
            arRoundStart = Time.time;
            if (director != null)
                director.ShowBanner($"ROUND {arRound}  ·  {arArenaName}" + (arBossRound ? $"  ·  {FightMode.Current.boss} IS COMING" : ""), 2.8f);
            Sound.Play(Sfx.CineHit, 0.5f);
        }

        void UpdateArena()
        {
            if (arOver) return;
            if (hero.IsDead) { ArenaOver(); return; }
            arMen.RemoveAll(e => e == null || !e.Alive);
            // the chapter's hazards keep running
            if (chapter == 3 && arArena == 2) UpdateTrain();
            if (chapter == 6) { kMen.Clear(); kMen.AddRange(arMen); UpdateKessel(); }
            if (FightMode.TwistOn(FightMode.Twist.BareKnuckle))
                foreach (var p in WeaponPickup.All.ToArray()) if (p != null) Destroy(p.gameObject);
            if (arClearing) return;

            int active = 0;
            foreach (var e in arMen) if (e != null && e.Alive && !e.Unaware) active++;
            if (arSpawned < arQuota)
            {
                // room for one, and his moment has come (straight away when nobody is on him)
                bool due = Time.time >= arNextSpawn || (active == 0 && Time.time >= arNextSpawn - 1.2f);
                if (active < arCap && due)
                {
                    ArenaSpawn(ArenaPick(), ArenaDoor());
                    arSpawned++;
                    arNextSpawn = Time.time + Random.Range(0.9f, 2.4f) * (active >= 2 ? 1f : 0.5f);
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

        /// <summary>Which way in: one of the zone's own, never the one beside him.</summary>
        SpawnKind ArenaDoor()
        {
            float hx = hero.transform.position.x;
            var pts = director != null ? director.spawnPoints : null;
            bool Near(SpawnKind k) => pts != null && pts[(int)k] != null && Mathf.Abs(pts[(int)k].position.x - hx) < 2.6f;
            bool back = chapter != 6 && Random.value < 0.28f && !Near(SpawnKind.Background);
            if (back) return SpawnKind.Background;
            if (chapter == 1 && Random.value < 0.12f && !Near(SpawnKind.UpperDoor)) return SpawnKind.UpperDoor;
            var side = Random.value < 0.6f ? SpawnKind.RightDoor : SpawnKind.LeftDoor;
            if (Near(side)) side = side == SpawnKind.RightDoor ? SpawnKind.LeftDoor : SpawnKind.RightDoor;
            return side;
        }

        Enemy ArenaSpawn(EnemyType type, SpawnKind kind)
        {
            if (director == null) return null;
            var e = director.SpawnScripted(type, kind);
            if (e == null) return null;
            float k = 1f + 0.07f * (arRound - 1);                  // a little tougher every round
            if (k > 1.001f) e.SetMaxHealth(e.maxHealth * k);
            if (FightMode.TwistOn(FightMode.Twist.GlassJaw)) e.DamageScale *= 2f;
            arMen.Add(e);
            return e;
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
            float k = 1f + 0.3f * (arRound / 3 - 1);               // stronger each time round
            Enemy b;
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

        /// <summary>The boss's last blow (Enemy.FinalBlow holds him at the last of his health): the end in slow motion,
        /// the camera round him, then he goes down.</summary>
        void ArenaBossFinale(Enemy e, HitInfo hit)
        {
            StartCoroutine(BossDown(e, hit));
        }

        IEnumerator BossDown(Enemy e, HitInfo hit)
        {
            ArenaCine.Moment(ArenaCine.Kind.BossDown, e.Chest, e.transform);
            if (director != null) director.ShowBanner(FightMode.Current.boss + "  ·  DOWN", 2.4f);
            Sound.Play(Sfx.CineMassive, 1f);
            float t = 0f;
            while (t < 0.45f) { t += Time.unscaledDeltaTime; yield return null; }
            if (e != null && e.Alive)
            {
                var hi = hit;
                hi.knockback = 7f;
                hi.attacker = hero;
                e.Kill(hi);
                if (e.Alive) e.Kill(hi);
            }
            if (director != null) { director.OnBossFinished(e); director.AddArenaScore(1500 * arRound, null); }
            arBossDown = true;
        }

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
            if (FightMode.ContractRun && arRound >= FightMode.ContractRound && FightMode.FulfilContract() && director != null)
                director.ShowBanner($"CONTRACT FULFILLED  ·  STREAK {FightMode.Streak}", 3f);
            // a breath: a third of his health back (none, under the contract's NO MERCY)
            if (!FightMode.TwistOn(FightMode.Twist.NoMercy)) hero.HealBy(hero.maxHealth * 0.33f);
            float t = 0f;
            while (t < 2.6f) { t += Time.unscaledDeltaTime; if (hero.IsDead) yield break; yield return null; }
            // the cut to the next arena
            while (arFade < 1f) { arFade = Mathf.MoveTowards(arFade, 1f, Time.unscaledDeltaTime / 0.4f); yield return null; }
            arRound++;
            ArenaEnter(arRound - 1 < 0 ? 0 : (arRound - 1) % FightMode.Current.arenas.Length);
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
            if (!arOver && director != null)
            {
                var r = new Rect(w - 330, 62, 310, 34);
                arBig.normal.textColor = new Color(0f, 0f, 0f, 0.6f);
                GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), director.Score.ToString("N0"), arBig);
                arBig.normal.textColor = Color.white;
                GUI.Label(r, director.Score.ToString("N0"), arBig);
                arSmall.normal.textColor = new Color(1f, 1f, 1f, 0.8f);
                string left = arBossRound && !arBossDown ? (arBossIn ? FightMode.Current.boss : $"{Mathf.Max(0, arQuota - arSpawned)} MORE, THEN {FightMode.Current.boss}")
                                                         : $"{Mathf.Max(0, arQuota - arSpawned) + arMen.Count} LEFT";
                GUI.Label(new Rect(r.x, r.yMax, r.width, 22), $"ROUND {arRound}  ·  {arArenaName}  ·  {left}", arSmall);
            }
            if (arFade > 0.001f)
            {
                var old = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, arFade);
                GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
                GUI.color = old;
            }
        }
    }
}
