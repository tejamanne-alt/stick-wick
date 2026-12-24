using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectInk
{
    using Gest = TrainingLayout.Gest;
    using Pad = TrainingLayout.Pad;

    /// <summary>THE STORY TEACHES AS IT GOES. Each move is taught once, in the fight itself, the first time the situation it
    /// answers really arises: the world stops at the one moment the move is sure to work, the gesture is shown on the scene
    /// (drawn and judged as the training ground does it), and the player's own gesture starts time again and is the move.
    ///
    ///   WHEN     a lesson waits for its situation (`find`: the man it's about, or none), never the other way round.
    ///   PACE     one at a time, with a stretch of plain fighting between them; what he must answer now (a swing, a grab, a
    ///            thing in the air) may come sooner. Each place of the story brings its own few (`from`), the basics first
    ///            (`needs`), so no fight is a classroom.
    ///   WAITS    for as long as he takes. A wrong gesture shakes the words. SKIP, after a moment, for one he can't make.
    ///   MISSED   if the move didn't come off, the situation will come again: it's shown again (three times at the most).
    ///   KNOWN    a move he has already landed three times by himself isn't taught.
    /// The training ground (StoryTraining) is apart from this, with its own memory; so is fight mode, which has neither.
    /// The first thing to fall on him is FallLesson; the first of each thing to pick up, HintDirector.Pick.</summary>
    public partial class StoryIntro
    {
        /// <summary>A step of a live lesson: the training ground's step (its gesture, its words), and when it's asked.</summary>
        sealed class LiveStep : Step
        {
            public Func<Enemy> find;               // the man it's about, now (null: not yet)
            public Func<bool> ready;               // no man in it: now?
            public bool poll;                      // done with the world running, seen from him (the run, the crouch): `cond`
            public bool look;                      // nothing to make: read it, touch the screen, hands off
            public int taps;                       // this many taps, each let through at once
            public bool twice;                     // two swipes (the drop)
            public bool mark;                      // only the choice of the man: no blow follows
            public float patience = 2.5f;          // game seconds this step may take to come round
            public LiveStep(Gest g, string say) : base(g, say) { }
        }

        sealed class Live
        {
            public string id, title, why, ok;      // `ok`: how it's known to have come off (LiveHeard)
            public string own;                     // how he shows he knows it already, if that's not the same
            public int from;                       // the place in the story it's first taught (LiveStage)
            public string[] needs = new string[0];
            public LiveStep[] steps;
            public bool urgent;                    // it's happening to him: it doesn't wait its turn
            public bool follows;                   // straight on from the one before (the hold, once he has him)
            public bool basic;                     // the first punch, the first kick: hardly a wait between them
            public bool keep;                      // the gestures between its steps are held back (a press wound up, not yet let go)
            public bool bare = true;               // nothing between him and harm while it's up (false: the blow has to land: the block)
            public Func<bool> okWhen;
            public bool learned;
            public int tries, used;
            public float again = -1f;
        }

        /// <summary>A lesson has the screen (the world stopped, or a control shown live): the fight's own hints and banners stand aside.</summary>
        public static bool LessonOn => Instance != null && (Instance.live != null || FallLesson.On != null);
        /// <summary>The world is stopped for one: the story's own clocks (StoryDt, the words) wait too.</summary>
        public static bool LessonHold => FallLesson.On != null || (Instance != null && Instance.liveFrozen);
        /// <summary>Was this one taught (or learned by himself)? What reminds him of it may show from then on.</summary>
        public static bool Taught(string id) => FightMode.Active || PlayerPrefs.GetInt("live_" + id, 0) == 1;      // (fight mode has no lessons: its reminders show as they always did)
        /// <summary>A lesson, or the stamp just after it, has the top of the screen: banners and boss bars wait.</summary>
        public static bool LessonCard => LessonOn || (Instance != null && Instance.liveDoneTitle != null && Time.unscaledTime - Instance.liveDoneAt < 1.3f);
        /// <summary>When the world was stopped for the lesson that's up (never, if it isn't stopped for one).</summary>
        public static float LessonStopAt => Instance != null && Instance.liveFrozen ? Instance.liveFrozenAt : float.MaxValue;
        /// <summary>A lesson with nothing to make is up: any touch goes on, and is nothing else.</summary>
        public static bool LookOn => Instance != null && Instance.liveFrozen && Instance.live != null && Instance.live.steps[Instance.liveStep].look;

        Live[] lives;
        Live live;
        Enemy liveMan;
        int liveDir = 1, liveStep, liveTaps, liveDowns;
        bool liveCrouched;
        bool liveFrozen, liveVerify, liveHit, liveHooked, liveLetGo;
        float livePlay, liveLastAt = -99f, liveStepAt, liveFrozenAt, liveWrongAt = -9f, liveDoneAt = -9f, liveBuffer = 0.25f, liveSince;
        string liveDoneTitle;
        Rect liveSkip;

        // ================================================================ what he's in

        /// <summary>How far the story has come, as places that each bring their own lessons.</summary>
        int LiveStage()
        {
            switch (phase)
            {
                case Phase.Fight: return 0;                                       // the three at the shutter, for real
                case Phase.Hall: return bossT >= 0f ? 4 : 1 + Mathf.Clamp(zone, 0, 2) + (zone >= 3 ? 1 : 0);
                case Phase.Street: return 5;
                case Phase.Home: return 6;
                case Phase.Park: return 7;
                case Phase.Fortress: return 8;
            }
            return -1;
        }

        /// <summary>A live fight, the player's hands on it, and nothing of the story's own asking anything.</summary>
        bool LiveOpen()
        {
            if (phase != Phase.Fight && phase != Phase.Hall && phase != Phase.Street && phase != Phase.Home && phase != Phase.Park && phase != Phase.Fortress) return false;
            if (FightMode.Current != null || FightMode.Active || hero.IsDead || hero.CinematicLock || HideHud || Skipping || SkipNow) return false;
            if (scAsk != ScAsk.None || !string.IsNullOrEmpty(tapTitle) || EndItOn || finOn || fnOn || carPrompt || kGapAwait || recapOn || rrScaling) return false;
            if (vossStage > 0) return false;                                      // the last roof: his rounds are their own teaching
            if (barsPx > 1f || blackout > 0.05f || hero.ScriptedPace > 0f || hero.InRampage) return false;
            if (FallLesson.On != null || FallingThings.Over(hero.transform.position, out _)) return false;
            var tc = TimeController.Instance;
            return tc != null && tc.CineScale > 0.99f && GestureInput.Instance != null;
        }

        // ---- the men, as the lessons ask for them
        float LDx(Enemy e) => e.transform.position.x - hero.transform.position.x;
        float LGap(Enemy e) => Mathf.Abs(LDx(e));
        bool Bare => hero.Style == FightStyle.Fists && hero.Carried == null;
        bool Pipe => hero.Style == FightStyle.Pipe;
        bool Blade => hero.Style == FightStyle.Sword && hero.body.CurrentName != "iai_hold";
        /// <summary>He'd take a command now: standing, or his blow has landed (so one who never stops hitting is taught too).</summary>
        bool Ready => hero.IdleNow || (hero.CanChain && Bare);
        /// <summary>Standing, doing nothing: for what only starts from there (the crouch, the climb, the run, the wind-up).</summary>
        bool Idle => hero.IdleNow;
        bool Still => Mathf.Abs(hero.Velocity.x) < 0.6f && !hero.RunningFast;
        bool Facing(Enemy e) => LDx(e) * hero.Facing > 0f;

        /// <summary>The nearest man on his feet, level with him, lo to hi metres off, who fits.</summary>
        Enemy Near(float lo, float hi, Func<Enemy, bool> fits = null)
        {
            Enemy best = null;
            float bd = hi;
            foreach (var e in Enemy.All)
            {
                if (e == null || !e.Alive || !e.Targetable || e.Passive || e.Puppeted || e.Fleeing) continue;
                float g = LGap(e);
                if (g < lo || g > bd || hero.FloorDy(e) > 0.5f || (fits != null && !fits(e))) continue;
                bd = g; best = e;
            }
            return best;
        }

        static bool Calm(Enemy e) => !e.Telegraphing && !e.Engaged && !e.Dazed && !e.Unaware;
        /// <summary>A man on this side of him, on his feet, nearer than r (not this one).</summary>
        bool ManOn(int side, float r, Enemy not = null) => Enemy.All.Exists(o => o != null && o != not && o.Alive && o.Targetable && LDx(o) * side > -0.1f && LDx(o) * side < r && hero.FloorDy(o) < 0.7f);
        bool AnySwinging(float r, Enemy not = null) => Enemy.All.Exists(o => o != null && o != not && o.Alive && (o.Charging || ((o.Telegraphing || o.MidSwing) && LGap(o) < r)));
        float RoomOn(int side) => side > 0 ? hero.arenaMaxX - hero.transform.position.x : hero.transform.position.x - hero.arenaMinX;
        int SideOf(Enemy e) => LDx(e) >= 0f ? 1 : -1;
        Enemy HeldMan => Enemy.All.Find(e => e != null && e.Held);
        bool Holding(string a, string b = null) { var n = hero.body.CurrentName; return hero.InClinch && (n == a || n == b); }
        bool InWind(Enemy e, float lo, float hi) => e.Telegraphing && e.WindupProgress >= lo && e.WindupProgress <= hi;

        /// <summary>One in front and one behind, close enough for both at once: the one in front.</summary>
        Enemy Pincer() => Ready && hero.CrossfireReady && hero.HasCrossfire ? Near(0f, 1.9f, e => Facing(e)) : null;

        // ================================================================ the lessons, in the order they matter

        static LiveStep Teach(Gest g, string say, Func<Enemy> find) => new LiveStep(g, say) { find = find };
        static LiveStep Both(Pad front, Pad back, string say, Func<Enemy> find) => new LiveStep(Gest.TapHigh, say) { near = front, far = back, find = find };
        static Live L(int from, string id, string title, string why, string ok, params LiveStep[] steps) => new Live { from = from, id = id, title = title, why = why, ok = ok, steps = steps };
        static Live Now(Live l) { l.urgent = true; return l; }
        static Live After(Live l, params string[] needs) { l.needs = needs; return l; }

        void BuildLives()
        {
            Enemy Held(string a, string b = null) => Holding(a, b) ? HeldMan : null;
            // a chain of taps, each asked as the one before has landed
            Enemy Next() => hero.CanChain || Ready ? Near(0.2f, 1.6f, e => Facing(e)) : null;

            lives = new[]
            {
                // ------------------------------------------------ 0: the first real fight
                new Live { from = 0, id = "punch", title = "PUNCH", why = "THE TOP OF THE SCREEN IS HIS HEAD", ok = "l:high", basic = true, steps = new[] {
                    Teach(Gest.TapHigh, "TAP HIGH, ON HIS SIDE", () => Ready && Bare && Still ? Near(0.8f, 1.4f, e => Calm(e) && Facing(e) && e.Read == Opening.None) : null) } },
                new Live { from = 0, id = "kick", title = "KICK", why = "THE BOTTOM OF THE SCREEN IS HIS LEGS", ok = "l:low", basic = true, needs = new[] { "punch" }, steps = new[] {
                    Teach(Gest.TapLow, "TAP LOW, ON HIS SIDE", () => Ready && Bare && Still ? Near(0.8f, 1.4f, e => !e.Dazed && !e.Unaware && Facing(e) && e.Read == Opening.None) : null) } },
                Now(After(L(0, "struggle", "BREAK FREE", "HE HAS HOLD OF YOU", "s:REVERSAL",
                    new LiveStep(Gest.TapHigh, "TAP HIGH, FAST") { taps = 4, find = () => hero.IsGrabbed ? Enemy.All.Find(e => e != null && e.HoldingHero) : null }))),
                Now(After(L(0, "parry", "PARRY", "RED: HE'S ABOUT TO HIT. ANSWER HIM FIRST", "d:parry",
                    Teach(Gest.TapHigh, "HE SWINGS: TAP HIGH NOW", () => Ready && Bare && Still ? Near(0.2f, 1.6f, e => e.Parryable && InWind(e, 0.25f, 0.9f)) : null)), "punch")),
                After(L(0, "grab", "GRAB HIM", "UP CLOSE, TAKE HOLD OF HIM", "d:clinch",
                    Teach(Gest.SwipeAt, "SWIPE AT HIM", () => Ready && Bare && !AnySwinging(2.5f) ? Near(0.3f, 1.3f, e => e.CanBeHeld && !e.TooHeavy && Calm(e)) : null)), "kick"),
                new Live { from = 0, id = "clinch", title = "IN YOUR HANDS", why = "HE CAN'T HIT YOU WHILE YOU HOLD HIM", ok = "d:throw", follows = true, urgent = true, needs = new[] { "grab" }, steps = new[] {
                    Teach(Gest.TapHigh, "TAP HIGH: YOUR KNEE", () => { var e = Held("clinch", "clinch_enter"); return e != null && !e.TooHeavy ? e : null; }),
                    Teach(Gest.SwipeAt, "SWIPE AT HIM: THROW HIM DOWN", () => { var e = Held("clinch"); return e != null && !e.TooHeavy ? e : null; }) } },
                After(L(0, "roll", "ROLL OUT", "THEY'RE ALL ROUND YOU: GET OUT FROM BETWEEN THEM", "d:roll",
                    Teach(Gest.Roll, "ONE STROKE: DOWN, THEN SIDEWAYS", () => {
                        if (!Ready || !ManOn(1, 2.4f) || !ManOn(-1, 2.4f) || AnySwinging(1.2f)) return null;
                        int side = RoomOn(1) >= RoomOn(-1) ? 1 : -1;
                        return RoomOn(side) > 2.6f ? Near(0f, 2.4f, e => SideOf(e) == side) : null; })), "kick"),

                // ------------------------------------------------ 1: the loading bay
                new Live { from = 1, id = "run", title = "RUN", why = "THE WAY AHEAD IS CLEAR", ok = "x", okWhen = () => hero.RunningFast, steps = new[] {
                    new LiveStep(Gest.Hold, "TAP, THEN HOLD") { poll = true, patience = 9f, cond = () => hero.RunningFast,
                        ready = () => Idle && Still && !Enemy.All.Exists(e => e != null && e.Alive && !e.Passive && LGap(e) < 9f) && Mathf.Max(RoomOn(1), RoomOn(-1)) > 7f } } },
                After(L(1, "lock", "PICK YOUR MAN", "YOUR BLOWS GO TO HIM; THE OTHERS HANG BACK", "x",
                    new LiveStep(Gest.TapMan, "TAP HIM") { mark = true, find = () => {
                        if (!Ready || AnySwinging(2f) || Enemy.All.FindAll(o => o != null && o.Alive && o.Targetable && LGap(o) < 6f).Count < 2) return null;
                        var first = Near(0f, 6f);
                        return Near(1.2f, 5.5f, e => e != first && hero.Locked != e && OnScreen(e)); } }), "kick"),
                Now(L(1, "swat", "SWAT IT", "SOMETHING'S COMING AT YOUR HEAD", "d:swat",
                    new LiveStep(Gest.TapHigh, "TAP: KNOCK IT AWAY") { ready = () => {
                        if (!Ready || hero.KatanaMode) return false;
                        var p = ThrownProp.All.Find(o => o != null && o.AtHero && !o.swatted);
                        if (p == null) return false;
                        float d = Vector3.Distance(p.transform.position, hero.Chest);
                        if (d > 2.7f || d < 0.9f) return false;
                        liveDir = p.transform.position.x >= hero.transform.position.x ? 1 : -1;
                        return true; } })),
                After(L(1, "throw", "THROW IT", "WHATEVER'S IN YOUR HAND FLIES", "d:far_throw",
                    Teach(Gest.TapMan, "TAP A MAN: IT GOES AT HIM", () => Ready && hero.Carried != null && hero.Carried.kind != PropKind.Chain ? Near(1.9f, 7f, e => !e.Unaware && OnScreen(e) && Mathf.Abs(e.Velocity.x) < 1.8f) : null))),
                After(L(1, "slip", "STEP BACK", "LET IT MISS, AND HE'S WIDE OPEN", "s:SLIPPED IT",
                    Teach(Gest.SwipeAway, "HE SWINGS: SWIPE AWAY FROM HIM", () => Ready && Bare ? Near(0.3f, 1.9f, e => !e.Boss && !e.Ranged && InWind(e, 0.5f, 0.92f) && RoomOn(-SideOf(e)) > 1.4f && !ManOn(-SideOf(e), 8.2f, e)) : null)), "parry"),
                After(L(1, "four", "FOUR IN A ROW", "KEEP THE RHYTHM: THE LAST ONE HITS HARDEST", "l:high|d:combo",
                    Teach(Gest.TapHigh, "HIGH", () => Ready && Bare && Still ? Near(0.7f, 1.3f, e => Calm(e) && Facing(e) && e.HealthFraction > 0.9f && e.Read == Opening.None) : null),
                    Teach(Gest.TapHigh, "HIGH", Next), Teach(Gest.TapHigh, "HIGH", Next), Teach(Gest.TapHigh, "AND HIGH", Next)), "parry"),
                After(L(1, "crate", "KICK THE CRATE", "ANYTHING IN THE WAY CAN BE A WEAPON", "s:CRATE STRIKE|s:KICK!",
                    Teach(Gest.TapLow, "TAP LOW, TOWARDS THE CRATE", () => Ready && Bare && Still ? Near(1.9f, 4.4f, e => {
                        int s = SideOf(e);
                        return !ManOn(s, 1.6f) && Crate.All.Exists(c => c != null && c.Available && (c.transform.position.x - hero.transform.position.x) * s > 0.1f &&
                               (c.transform.position.x - hero.transform.position.x) * s < 1.2f && Mathf.Abs(c.transform.position.y - 0.4f - hero.transform.position.y) < 0.6f); }) : null)), "kick"),

                // ------------------------------------------------ 2: the racking aisle
                After(L(2, "pipe", "THE PIPE", "IT LANDS WHERE YOU SWIPE", "d:pipe_rod_swing",
                    Teach(Gest.CutAt, "SWIPE ACROSS HIM", () => Ready && Pipe ? Near(0.5f, 2.3f, e => Facing(e) && !e.Boss) : null))),
                After(L(2, "guard", "UNDER HIS GUARD", "HANDS UP BY HIS FACE: HIS BODY'S OPEN", "l:UNDER THE GUARD|s:UNDER THE GUARD",
                    Teach(Gest.TapLow, "TAP LOW", () => Ready && Bare && Still ? Near(0.4f, 1.3f, e => e.Read == Opening.GuardHigh && Facing(e) && !e.Dazed) : null)), "kick"),
                After(L(2, "cf0", "CROSSFIRE", "ONE IN FRONT, ONE BEHIND: TAKE BOTH", "d:cf:crossfire",
                    Both(Pad.High, Pad.High, "BOTH THUMBS AT ONCE, BOTH HIGH", () => Bare ? Pincer() : null)), "kick"),
                After(L(2, "stomp", "HE'S DOWN", "DON'T LET HIM GET UP", "s:STOMP",
                    Teach(Gest.TapLow, "TAP LOW, ON HIS SIDE", () => {
                        if (!Ready || !Bare || !Still) return null;
                        return Enemy.All.Find(e => e != null && e.Alive && e.IsDown && e.Grounded && !e.Carried && LGap(e) < 1.4f && hero.FloorDy(e) < 0.4f && !e.Boss
                            && !ManOn(SideOf(e), 2f, e) && OilDrum.Near(hero.transform.position, SideOf(e)) == null); })), "kick"),
                After(L(2, "climb", "CLIMB", "THERE'S A WAY UP", "d:climb",
                    new LiveStep(Gest.SwipeUp, "SWIPE UP") { ready = () => Idle && Bare && LevelNav.Active && !ManOn(1, 2.8f) && !ManOn(-1, 2.8f) &&
                        LevelNav.LedgeFor(hero.transform.position, LevelNav.PlatformAt(hero.transform.position), 1.3f) >= 0 })),

                // ------------------------------------------------ 3: the mezzanine
                After(L(3, "silent", "THE SILENT WAY", "HE HASN'T SEEN YOU", "d:takedown",
                    new LiveStep(Gest.CrouchHold, "SWIPE DOWN, KEEP HOLDING") { poll = true, patience = 14f, cond = () => hero.Crouching, find = () => Idle && Bare ? Watcher(1.8f, 7f) : null },
                    new LiveStep(Gest.Creep, "STILL HOLDING, SLIDE TOWARDS HIM") { poll = true, patience = 25f, cond = () => liveMan != null && LGap(liveMan) < 0.95f, find = () => liveMan },
                    new LiveStep(Gest.TapMan, "YOUR OTHER THUMB: TAP HIM") { patience = 6f, find = () => hero.Crouching && liveMan != null && liveMan.Unaware && LGap(liveMan) < 1.05f ? liveMan : null })),
                After(L(3, "shield", "THE SHIELD", "IT DOESN'T REACH HIS LEGS", "l:low",
                    Teach(Gest.TapLow, "TAP LOW", () => Ready && Bare && Still ? Near(0.4f, 1.3f, e => e.Shielded && Facing(e)) : null)), "kick"),
                After(L(3, "pipeblock", "THE PIPE TAKES IT", "STAND STILL, HANDS OFF: HE'LL HIT THE PIPE", "d:block",
                    new LiveStep(Gest.HoldSelf, "TOUCH TO GO ON, THEN HANDS OFF") { look = true, find = () => Ready && Pipe && Still ? Near(0.2f, 1.3f, e => Facing(e) && e.Type == EnemyType.Piper && InWind(e, 0.05f, 0.5f)) : null }), "pipe"),
                After(L(3, "drop", "DROP ON THEM", "THEY'RE RIGHT UNDER YOU", "d:drop",
                    new LiveStep(Gest.SwipeDown, "TWO QUICK SWIPES DOWN") { twice = true, ready = () => {
                        if (!Idle || !Bare || !LevelNav.Active) return false;
                        int p = LevelNav.PlatformAt(hero.transform.position);
                        return p >= 0 && LevelNav.Platforms[p].oneWay && !ManOn(1, 3f) && !ManOn(-1, 3f) &&
                               Enemy.All.Exists(e => e != null && e.Targetable && !e.Unaware && e.transform.position.y < hero.transform.position.y - 1.8f && LGap(e) < 3.5f); } })),

                // ------------------------------------------------ 4: the crane bay, the Foreman
                Now(L(4, "charge", "LET HIM RUN PAST", "HE CAN'T STOP HIMSELF", "d:sidestep",
                    Teach(Gest.SwipeAway, "HE CHARGES: SWIPE", () => Ready && Bare ? Enemy.All.Find(e => e != null && e.Alive && e.Charging && !e.Telegraphing && LGap(e) > 2f && LGap(e) < 4.2f && e.Facing == -SideOf(e)) : null))),
                After(L(4, "pipelow", "TAKE HIS LEGS", "START THE SWIPE LOW ON THE SCREEN", "d:pipe_rod_shin",
                    Teach(Gest.CutLow, "SWIPE LOW, ACROSS HIS LEGS", () => Ready && Pipe ? Near(0.5f, 1.7f, e => Facing(e)) : null)), "pipe"),
                After(L(4, "pipethrow", "THROW THE PIPE", "IT'S NEARLY SPENT: MAKE THE LAST ONE COUNT", "s:PIPE THROW",
                    Teach(Gest.SwipeDown, "SWIPE STRAIGHT DOWN", () => Ready && Pipe && hero.PipeUses <= 5 ? Near(1.6f, 8f, e => Facing(e) && !e.Boss) : null)), "pipe"),

                // ------------------------------------------------ 5: the street
                After(L(5, "rush", "RUSH HIM", "HE THINKS HE'S FAR ENOUGH AWAY", "d:far_rush",
                    Teach(Gest.SwipeAt, "SWIPE AT HIM", () => Ready && Bare && !AnySwinging(4.5f) ? Near(3.4f, 6.5f, e => !e.Boss && !e.Unaware && !ManOn(SideOf(e), 3.3f, e)) : null)), "grab"),
                After(L(5, "back", "TAKE HIS BACK", "UNDER HIS ARM AND ROUND BEHIND HIM", "s:GERMAN SUPLEX",
                    Teach(Gest.SwipeAt, "HE SWINGS: SWIPE AT HIM", () => Ready && Bare ? Near(0.3f, 2f, e => InWind(e, 0.1f, 0.75f) && e.Parryable && e.CanBeHeld && !e.TooHeavy && !e.Boss && RoomOn(SideOf(e)) > LGap(e) + 1.2f && !AnySwinging(4.5f, e)) : null),
                    Teach(Gest.SwipeUp, "SWIPE UP: OVER YOU HE GOES", () => Held("back_hold"))), "parry", "clinch"),
                After(L(5, "knee", "FLYING KNEE", "RUNNING AT HIM, SLIDE THE SAME THUMB", "d:far_knee",
                    Teach(Gest.SlideUp, "SLIDE UP, DON'T LIFT", () => RunningAt(1.4f, 2.4f))), "run"),
                After(L(5, "kicks", "THREE KICKS", "HIS LEG, HIS RIBS, AND THE LAST ONE HURTS", "l:low|d:combo",
                    Teach(Gest.TapLow, "LOW", () => Ready && Bare && Still ? Near(0.8f, 1.35f, e => Calm(e) && Facing(e) && e.HealthFraction > 0.9f && e.Read == Opening.None) : null),
                    Teach(Gest.TapLow, "LOW", Next), Teach(Gest.TapLow, "AND LOW", Next)), "four"),
                After(L(5, "cf1", "CROSSFIRE: THE LEGS", "BOTH OF THEM AGAIN: THIS TIME, THEIR KNEES", "d:cf:cf_knees",
                    Both(Pad.Low, Pad.Low, "BOTH THUMBS AT ONCE, BOTH LOW", () => Bare ? Pincer() : null)), "cf0"),
                After(L(5, "drum", "ROLL IT AT THEM", "A DRUM GOES A LONG WAY", "s:DRUM ROLL|s:KICK!",
                    Teach(Gest.TapLow, "TAP LOW, TOWARDS THE DRUM", () => Ready && Bare && Still ? Near(2.4f, 7f, e => !ManOn(SideOf(e), 1.7f) && OilDrum.Near(hero.transform.position, SideOf(e)) != null) : null)), "crate"),
                After(L(5, "pipedown", "BRING IT DOWN", "OVER HIS HEAD: HE WON'T GET UP SOON", "d:pipe_rod_overhead",
                    Teach(Gest.CutAtDown, "SWIPE DOWN AND ACROSS HIM", () => Ready && Pipe ? Near(0.5f, 2.2f, e => Facing(e)) : null)), "pipe"),

                // ------------------------------------------------ 6: home
                After(L(6, "arm", "CATCH HIS ARM", "HE'LL GIVE YOU HIS ARM. TAKE IT", "s:ARM BAR|s:ARM THROW|s:ARM BREAK",
                    Teach(Gest.HoldMan, "HE SWINGS: PRESS ON HIM, HOLD", () => Ready && Bare ? Near(0.2f, 1.7f, e => InWind(e, 0.1f, 0.8f) && e.Parryable && e.CanBeHeld && !e.TooHeavy && !e.Boss) : null),
                    Teach(Gest.SwipeDown, "FLICK DOWN: BREAK IT", () => Held("arm_hold"))), "parry", "back"),
                After(L(6, "spear", "SPEAR", "TWO STEPS OFF: DRIVE THROUGH HIM", "s:SPEAR",
                    Teach(Gest.SwipeAt, "SWIPE FLAT, AT HIM", () => Ready && Bare && !AnySwinging(4.5f) ? Near(1.75f, 2.7f, e => e.CanBeHeld && !e.TooHeavy && Calm(e) && !ManOn(SideOf(e), LGap(e) - 0.05f, e)) : null)), "rush"),
                After(L(6, "superman", "SUPERMAN PUNCH", "RUNNING AT HIM, SLIDE THE SAME THUMB", "d:far_superman",
                    Teach(Gest.SlideAcross, "SLIDE ACROSS, DON'T LIFT", () => RunningAt(2.1f, 3f))), "knee"),
                After(L(6, "eight", "FIGURE EIGHT", "DON'T STOP IT: SEND IT BACK", "s:FIGURE EIGHT|s:WINDMILL",
                    Teach(Gest.CutAt, "SWIPE ACROSS HIM", () => Ready && Pipe && hero.PipeUses > 3 ? Near(0.5f, 1.8f, e => Facing(e) && e.Health > 36f) : null),
                    Teach(Gest.CutAway, "AND STRAIGHT BACK", () => hero.body.CurrentName == "rod_swing" && hero.body.Time >= 0.37f && liveMan != null && liveMan.Targetable ? liveMan : null)), "pipedown"),
                After(L(6, "pipefirst", "HIT HIM FIRST", "HE'S WINDING UP: YOU'RE FASTER", "d:intercept",
                    Teach(Gest.TapHigh, "TAP HIGH, ON HIS SIDE", () => Ready && Pipe ? Near(0.3f, 1.6f, e => Facing(e) && e.CanBeHeld && InWind(e, 0f, 0.4f)) : null)), "pipeblock"),
                After(L(6, "scissors", "HEAD SCISSORS", "HE'S BIGGER ON HIS FEET THAN ON HIS BACK", "s:HEAD SCISSORS",
                    Teach(Gest.SwipeUpAt, "SWIPE UP AND ACROSS, AT HIM", () => Ready && Bare ? Near(0.8f, 2f, e => e.CanBeHeld && !e.TooHeavy && !e.Boss && !e.Unaware && hero.CanScissors(SideOf(e))) : null)), "clinch"),

                // ------------------------------------------------ 7: the park
                After(L(7, "slide", "SLIDE TACKLE", "RUNNING AT HIM, SLIDE THE SAME THUMB", "d:far_slide",
                    Teach(Gest.SlideDown, "SLIDE DOWN, DON'T LIFT", () => RunningAt(1.5f, 3f))), "superman"),
                After(L(7, "cf2", "CROSSFIRE: ONE OF EACH", "HIGH FOR HIM, LOW FOR THE ONE BEHIND", "d:cf:cf_split",
                    Both(Pad.High, Pad.Low, "AT ONCE: HIGH IN FRONT, LOW BEHIND", () => Bare ? Pincer() : null)), "cf1"),
                new Live { from = 7, id = "pipeturn", title = "THE FULL TURN", why = "A CIRCLE THEY CAN'T COME INTO", ok = "d:pipe_spin", keep = true, needs = new[] { "eight" }, steps = new[] {
                    Teach(Gest.HoldSelf, "PRESS ON YOURSELF, HOLD", () => Ready && Pipe && Still ? Near(0.4f, 1.5f, e => !e.Boss && Calm(e)) : null),
                    Teach(Gest.DrawOut, "DRAG OUT AND LET GO", () => hero.body.CurrentName == "rod_coil" && hero.body.Time > 0.9f ? Near(0f, 1.8f) : null) } },
                After(L(7, "pcf0", "BOTH ENDS OF IT", "A PIPE HAS TWO ENDS. SO DO THEY", "d:cf:rod_cf_ends",
                    Both(Pad.High, Pad.High, "BOTH THUMBS AT ONCE, BOTH HIGH", () => Pipe ? Pincer() : null)), "pipe"),
                After(L(7, "pcf1", "THE SCYTHE", "ALL THE WAY ROUND, AT THEIR SHINS", "d:cf:rod_cf_scythe",
                    Both(Pad.Low, Pad.Low, "BOTH THUMBS AT ONCE, BOTH LOW", () => Pipe ? Pincer() : null)), "pcf0"),

                // ------------------------------------------------ 8: the fortress
                Now(L(8, "barrel", "JUMP IT", "IT WON'T STOP FOR YOU", "x",
                    new LiveStep(Gest.SwipeUp, "SWIPE UP") { ready = () => {
                        if (!Idle || !Bare || barrelNow == null) return false;
                        float d = barrelNow.position.x - hero.transform.position.x;
                        return d > 0.95f && d < 1.7f && Mathf.Abs(hero.transform.position.y - (barrelNow.position.y - 0.4f)) < 0.9f; } })),
                After(L(8, "cf3", "STEPPING STONE", "HIS KNEE'S A STEP: THE OTHER GETS YOUR BOOT", "d:cf:cf_stepup",
                    Both(Pad.Low, Pad.High, "AT ONCE: LOW IN FRONT, HIGH BEHIND", () => Bare ? Pincer() : null)), "cf2"),
                After(L(8, "lash", "THE CHAIN", "LONGER THAN ANY ARM IN HERE", "d:far_lash",
                    Teach(Gest.TapHigh, "TAP HIGH, ON HIS SIDE", () => Ready && hero.Carried != null && hero.Carried.kind == PropKind.Chain ? Near(1.5f, 2.9f) : null))),
                After(L(8, "drag", "HAUL HIM IN", "ROUND HIM, AND PULL", "d:far_drag",
                    Teach(Gest.HoldMan, "PRESS ON HIM, HOLD", () => Ready && hero.Carried != null && hero.Carried.kind == PropKind.Chain ? Near(1.3f, 3.1f, e => e.CanBeHeld && !e.Parryable) : null)), "lash"),
                After(L(8, "cut", "THE KATANA", "ONE STRAIGHT, FAST LINE", "d:cut_clean",
                    Teach(Gest.CutAt, "SWIPE THROUGH HIM", () => Ready && Blade ? Near(0.5f, 2.3f, e => Facing(e) && !e.Boss && !e.KatanaThreat(out _, out _)) : null))),
                Now(After(L(8, "redline", "HIS RED LINE", "THAT'S WHERE HIS BLADE IS COMING", "s:PARRIED|s:PERFECT PARRY",
                    Teach(Gest.CutLine, "SWIPE ALONG IT", () => Ready && Blade ? Near(0.3f, 2.5f, e => e.KatanaThreat(out var l, out bool th) && !th && InWind(e, 0.1f, 0.75f) && hero.WouldParry(l)) : null)), "cut")),
                After(L(8, "swallow", "THE SWALLOW", "DOWN, AND BACK UP BEFORE HE KNOWS", "s:TSUBAME",
                    Teach(Gest.CutAtDown, "SWIPE DOWN AND ACROSS", () => Ready && Blade ? Near(0.5f, 2.1f, e => Facing(e) && e.Health > 40f && !e.KatanaThreat(out _, out _)) : null),
                    Teach(Gest.CutUp, "STRAIGHT BACK UP", () => hero.body.CurrentName == "oroshi" && hero.body.Time >= 0.34f && liveMan != null && liveMan.Targetable ? liveMan : null)), "redline"),
                After(L(8, "debana", "BEFORE HE STARTS", "HE HAS DECIDED. THAT'S THE MOMENT", "s:DEBANA|s:TWO IN ONE BREATH|d:cut_clean",
                    Teach(Gest.CutAt, "HE STARTS: CUT", () => Ready && Blade ? Near(0.3f, 1.8f, e => Facing(e) && e.Type != EnemyType.Swordsman && !e.Boss && e.CanBeHeld && InWind(e, 0f, 0.22f)) : null)), "cut"),
                new Live { from = 8, id = "draw", title = "FROM THE SHEATH", why = "LET HIM COME TO YOU", ok = "s:SAYA NO UCHI|s:NUKITSUKE|d:pass", keep = true, needs = new[] { "redline" }, steps = new[] {
                    Teach(Gest.HoldSelf, "PRESS ON YOURSELF, HOLD", () => Ready && Blade && Still ? Near(1.2f, 3f, e => e.CanBeHeld && !e.Boss && Calm(e)) : null),
                    new LiveStep(Gest.DrawOut, "DRAG THROUGH HIM") { patience = 7f, find = () => hero.body.CurrentName == "iai_hold" ? Near(0.4f, 2.5f, e => e.Telegraphing || e.MidSwing) : null } } },
                After(L(8, "kcf0", "ONE LINE, TWO MEN", "ONE IN FRONT, ONE BEHIND, ONE CUT", "d:cf:katana_cf_line",
                    Both(Pad.High, Pad.High, "BOTH THUMBS AT ONCE, BOTH HIGH", () => Blade ? Pincer() : null)), "cut"),
                After(L(8, "kcf1", "THE KNEELING CIRCLE", "DOWN ON ONE KNEE, ALL THE WAY ROUND", "d:cf:katana_cf_kneel",
                    Both(Pad.Low, Pad.Low, "BOTH THUMBS AT ONCE, BOTH LOW", () => Blade ? Pincer() : null)), "kcf0"),
            };
            foreach (var l in lives) if (l.id == "pipeblock") l.bare = false;
            foreach (var l in lives) if (l.id == "barrel") l.okWhen = () => !hero.Grounded;
            foreach (var l in lives) if (l.id == "four" || l.id == "kicks") l.own = "d:combo";
            foreach (var l in lives) if (l.id == "shield") l.own = "x";                 // (any kick at all isn't knowing it)
            foreach (var l in lives) l.learned = Taught(l.id);
        }

        bool OnScreen(Enemy e)
        {
            var p = ScreenPx(e.Chest);
            return p.x > Screen.width * 0.12f && p.x < Screen.width * 0.88f && p.y > Screen.height * 0.12f && p.y < Screen.height * 0.8f;
        }

        Enemy RunningAt(float lo, float hi)
        {
            if (!hero.RunningFast || !hero.Grounded || !Bare || !hero.IdleNow) return null;
            int dir = hero.Velocity.x > 0f ? 1 : -1;
            return Near(lo, hi, e => SideOf(e) == dir && !e.Boss && !e.Unaware && Mathf.Abs(e.Velocity.x) < 2f && (hero.Locked == null || hero.Locked == e) && !ManOn(dir, lo, e));
        }

        /// <summary>A man on watch with his back to him, and nobody facing this way behind him.</summary>
        Enemy Watcher(float lo, float hi)
        {
            foreach (var e in Enemy.All)
            {
                if (e == null || !e.Alive || !e.Unaware || LGap(e) < lo || LGap(e) > hi || Mathf.Abs(e.transform.position.y - hero.transform.position.y) > 0.4f) continue;
                int dir = SideOf(e);
                if (e.Facing != dir || Enemy.All.Exists(o => o != null && o != e && o.Alive && !o.Unaware && !o.Passive && LGap(o) < 9f)) continue;
                return e;
            }
            return null;
        }

        // ================================================================ hearing how it went

        void LiveHook(bool on)
        {
            if (on == liveHooked) return;
            liveHooked = on;
            if (on) { HeroController.Did += LiveDid; HeroController.Landed += LiveLanded; WaveDirector.Styled += LiveStyled; }
            else { HeroController.Did -= LiveDid; HeroController.Landed -= LiveLanded; WaveDirector.Styled -= LiveStyled; }
        }

        void LiveDid(string what) => LiveHeard("d:" + what);
        void LiveStyled(string label) { if (label != null) LiveHeard("s:" + label); }
        void LiveLanded(string clip, string label, bool low)
        {
            if (label != null) LiveHeard("l:" + label);
            LiveHeard(low ? "l:low" : "l:high");
        }

        static bool LiveHears(string ok, string heard)
        {
            foreach (var o in ok.Split('|')) if (o.Length > 1 && heard.StartsWith(o, StringComparison.Ordinal)) return true;
            return false;
        }

        void LiveHeard(string heard)
        {
            if (lives == null || this == null || InTraining || FightMode.Active) return;
            if (live != null) { if ((liveVerify || liveTaps > 0) && LiveHears(live.ok, heard)) liveHit = true; return; }
            // by himself, in a fight: a few times, and there's nothing to teach
            foreach (var l in lives)
                if (!l.learned && LiveHears(l.own ?? l.ok, heard) && ++l.used >= 3) LiveKnow(l);
        }

        void LiveKnow(Live l)
        {
            if (l.learned) return;
            l.learned = true;
            PlayerPrefs.SetInt("live_" + l.id, 1);
            PlayerPrefs.Save();
        }

        /// <summary>Everything to be taught again (REPLAY TRAINING, the test checkpoint).</summary>
        public static void ForgetLessons()
        {
            foreach (var id in LiveIds) PlayerPrefs.DeleteKey("live_" + id);
            FallLesson.Forget();
            PlayerPrefs.Save();
        }
        static readonly string[] LiveIds =
        {
            "punch", "kick", "struggle", "parry", "grab", "clinch", "roll", "run", "lock", "swat", "throw", "slip", "four", "crate", "pipe", "guard", "cf0", "stomp",
            "climb", "silent", "shield", "pipeblock", "drop", "charge", "pipelow", "pipethrow", "rush", "back", "knee", "kicks", "cf1", "drum", "pipedown",
            "arm", "spear", "superman", "eight", "pipefirst", "scissors", "slide", "cf2", "pipeturn", "pcf0", "pcf1", "barrel", "cf3", "lash", "drag", "cut", "redline",
            "swallow", "debana", "draw", "kcf0", "kcf1",
        };

        // ================================================================ the flow

        /// <summary>Plain fighting between two lessons (game seconds): for one that can wait its turn, and for one that can't.</summary>
        const float LiveRest = 16f, LiveRestUrgent = 4f;
        /// <summary>The most a place teaches of what can wait (by LiveStage): the first fight its basics, each zone of the hall two or
        /// three things, a chapter of several streets or floors a few more. The rest comes later: it isn't lost.</summary>
        static readonly int[] LiveMost = { 9, 3, 3, 3, 3, 6, 6, 6, 12 };
        int liveCountStage = -1, liveCount;

        void UpdateLive()
        {
            if (FightMode.Active || InTraining) { if (live != null) LiveEnd(); return; }
            if (lives == null) { BuildLives(); LiveHook(true); }
            if (live != null) { RunLive(); return; }
            if (!LiveOpen()) return;
            livePlay += Time.deltaTime;
            if (GestureInput.Capture) return;
            int stage = LiveStage();
            if (stage < 0) return;
            if (stage != liveCountStage) { liveCountStage = stage; liveCount = 0; }
            float rest = livePlay - liveLastAt;
            foreach (var l in lives)
            {
                if (l.learned || l.from > stage || livePlay < l.again) continue;
                if (rest < (l.follows ? 0f : l.basic || l.urgent ? LiveRestUrgent : LiveRest)) continue;
                if (!l.urgent && !l.basic && l.tries == 0 && liveCount >= LiveMost[stage]) continue;
                if (!Array.TrueForAll(l.needs, Known)) continue;
                liveMan = null;
                if (!Comes(l.steps[0])) { liveMan = null; continue; }
                LiveBegin(l);
                return;
            }
        }

        bool Known(string id) { foreach (var l in lives) if (l.id == id) return l.learned; return true; }

        /// <summary>Is it the moment for this step? (Sets who it's about, and which side that is.)</summary>
        bool Comes(LiveStep st)
        {
            if (st.find != null)
            {
                var e = st.find();
                if (e == null) return false;
                liveMan = e;
                liveDir = SideOf(e);
                return true;
            }
            if (st.g == Gest.Hold) liveDir = RoomOn(1) >= RoomOn(-1) ? 1 : -1;
            else if (st.g == Gest.SwipeUp || st.g == Gest.SwipeDown) liveDir = hero.Facing;
            return st.ready == null || st.ready();
        }

        void LiveBegin(Live l)
        {
            live = l;
            if (!l.urgent && !l.basic && l.tries == 0) liveCount++;
            liveStep = 0;
            liveTaps = 0;
            liveHit = liveVerify = liveLetGo = false;
            liveStepAt = 0f;
            liveWrongAt = -9f;
            liveSince = Time.unscaledTime;
            var gi = GestureInput.Instance;
            liveBuffer = gi.bufferSeconds;
            gi.bufferSeconds = Mathf.Max(liveBuffer, 0.5f);                       // (a gesture let through as time resumes waits for him)
            if (!l.steps[0].poll) LiveFreeze();
        }

        void LiveFreeze()
        {
            liveFrozen = true;
            liveFrozenAt = Time.unscaledTime;
            GestureInput.Instance.Flush();
            liveDowns = 0;
            liveCrouched = GestureInput.Instance.CrouchHeld;
            GestureInput.Captured = Command.None;
            GestureInput.Capture = true;
            TimeController.Instance.CineScale = 0.005f;
            ThrownProp.Held = true;
            Sound.Play(Sfx.SlowmoIn, 0.7f);
            Haptics.Vibrate();
        }

        /// <summary>Time again. (`keep`: the finger's still down between two steps: what it sends is held back.)</summary>
        void LiveThaw(bool keep = false)
        {
            if (liveFrozen && TimeController.Instance != null) TimeController.Instance.CineScale = 1f;
            liveFrozen = false;
            ThrownProp.Held = false;
            GestureInput.Capture = keep;
            GestureInput.Captured = Command.None;
        }

        void LiveEnd()
        {
            // he let go between two steps and it was held back: he comes out of the stance now (not left wound up with no finger down)
            bool loose = live != null && live.keep && liveLetGo && !liveVerify && !GestureInput.IaiHolding;
            LiveThaw();
            if (GestureInput.Instance != null)
            {
                GestureInput.Instance.bufferSeconds = liveBuffer;
                if (loose) GestureInput.Instance.Inject(Command.IaiCancel);
            }
            live = null;
            liveMan = null;
            liveVerify = false;
            liveLastAt = livePlay;
        }

        void LiveLearned()
        {
            LiveKnow(live);
            liveDoneTitle = live.title;
            liveDoneAt = Time.unscaledTime;
            Sound.Play(Sfx.Glint, 0.8f);
            LiveEnd();
        }

        /// <summary>It didn't come off: the next time it arises, again. Three times, and he's left to it.</summary>
        void LiveMissed(bool counts = true)
        {
            var l = live;
            if (counts && ++l.tries >= 3) LiveKnow(l);
            l.again = livePlay + (counts ? 7f : 3f);
            LiveEnd();
        }

        void RunLive()
        {
            // a scene has him, or he's gone: it wasn't the moment after all
            if (hero.IsDead || hero.CinematicLock || FightMode.Active || scAsk != ScAsk.None || EndItOn || LiveStage() < 0) { LiveMissed(false); return; }
            if (TimeController.Paused) return;
            if (!liveFrozen) livePlay += Time.deltaTime;
            if (liveVerify)
            {
                liveStepAt += Time.deltaTime;
                if (liveHit || (live.okWhen != null && live.okWhen()) || live.ok == "x" && live.okWhen == null) LiveLearned();
                else if (liveStepAt > 2.6f) LiveMissed();
                return;
            }
            var st = live.steps[liveStep];
            if (liveFrozen) { LiveAnswer(st); return; }

            // between two steps, or one made with the world running
            if (live.keep)
            {
                hero.KeepSafe(0.15f);
                var held = GestureInput.Captured;
                if (held == Command.IaiDraw || held == Command.IaiCancel) liveLetGo = true;      // he let go early: any touch will do for the next
                GestureInput.Captured = Command.None;
            }
            liveStepAt += Time.deltaTime;
            if (st.poll)
            {
                if (st.cond()) { LiveNext(); return; }
                bool lost = liveMan != null ? !liveMan.Alive || !liveMan.Unaware : Enemy.All.Exists(e => e != null && e.Alive && !e.Passive && LGap(e) < 4.5f);
                if (lost || liveStepAt > st.patience) LiveMissed(!lost || liveStep > 0);
                return;
            }
            if (Comes(st)) { LiveFreeze(); return; }
            if (liveStepAt > st.patience) LiveMissed();
        }

        void LiveNext()
        {
            Sound.Play(Sfx.Glint, 0.6f);
            liveStep++;
            liveStepAt = 0f;
            if (liveStep >= live.steps.Length) { liveVerify = true; liveStep = live.steps.Length - 1; }
        }

        /// <summary>Stopped, waiting for his gesture.</summary>
        void LiveAnswer(LiveStep st)
        {
            if (live.bare && !hero.IsGrabbed) hero.KeepSafe(0.15f);              // (time creeps on: a fist already on its way)
            else if (!live.bare) hero.KeepSafe(0.02f);
            float t = Time.unscaledTime - liveFrozenAt;
            var c = GestureInput.Captured;
            if (st.g == Gest.SlideDown && c == Command.None && GestureInput.Instance.CrouchHeld) c = Command.RunDown;     // (lifted and swiped again, slowly)
            if (st.look && t > 0.5f && GestureInput.RealPressAt > liveFrozenAt + 0.4f) { LiveThaw(); LiveNext(); return; }
            if (st.twice)                                                         // (an unhurried swipe down is the crouch: it counts as one)
            {
                bool held = GestureInput.Instance.CrouchHeld;
                if (held && !liveCrouched && c == Command.None) c = Command.ThrowWeapon;
                liveCrouched = held;
            }
            if (c == Command.None) return;
            GestureInput.Captured = Command.None;
            if (t < (live.urgent ? 0.2f : 0.3f)) return;                          // (a tap already on its way as it stopped)
            if (st.look) { LiveThaw(); LiveNext(); return; }
            c = Unslid(st, c);
            if (liveLetGo && st.g == Gest.DrawOut) c = Command.IaiDraw;
            if (st.twice && c == Command.ThrowWeapon && ++liveDowns >= 2) c = Command.DropDown;      // (two of them, however far apart)
            var go = LiveTake(st, c);
            if (go == Command.None)
            {
                if (c == Command.IaiHold || (st.twice && c == Command.ThrowWeapon)) return;       // half of it: the rest is coming
                liveWrongAt = Time.unscaledTime;
                Sound.Play(Sfx.PhoneClick, 0.6f);
                return;
            }
            if (st.taps > 0 && ++liveTaps < st.taps)
            {
                GestureInput.Instance.Inject(go);                                 // each one counts, the world still stopped
                Sound.Play(Sfx.Whoosh, 0.6f);
                Haptics.Vibrate();
                return;
            }
            bool last = liveStep == live.steps.Length - 1;
            LiveThaw(live.keep && !last);
            hero.TapNow();
            if (!st.mark) GestureInput.Instance.Inject(go);
            Sound.Play(Sfx.SlowmoOut, 0.5f);
            LiveNext();
        }

        /// <summary>The finger he walks with, slid: in a lesson that isn't about the running thumb, it's the swipe it looks like.</summary>
        Command Unslid(LiveStep st, Command c)
        {
            if (TrainingLayout.IsSlide(st.g) || (c != Command.RunUp && c != Command.RunAcross && c != Command.RunDown)) return c;
            if (st.g == Gest.Roll && c == Command.RunDown) return liveDir > 0 ? Command.RollRight : Command.RollLeft;
            if (GestureInput.Grammar == GestureInput.WeaponGrammar.Katana)
                return c == Command.RunDown && Vector2.Angle(GestureInput.CutVector, Vector2.down) <= 35f ? Command.ThrowWeapon : Command.Cut;
            if (c == Command.RunUp) return Command.JumpKick;
            if (c == Command.RunDown) return Command.ThrowWeapon;
            return GestureInput.AcrossDir > 0 ? Command.DodgeRight : Command.DodgeLeft;
        }

        /// <summary>His gesture, if it's the one asked for, as the command that does it (aimed at the man it's about); else none.</summary>
        Command LiveTake(LiveStep st, Command c)
        {
            int s = liveDir;
            bool strike = c == Command.StrikeLeft || c == Command.StrikeRight || c == Command.StrikeForward;
            bool kick = c == Command.KickLeft || c == Command.KickRight || c == Command.KickForward;
            // a tap is judged by where it was made, not by what lay under it (a bottle on the floor behind the pad took it, another man)
            bool tap = strike || kick || c == Command.Interact, atHalf = Time.unscaledTime - GestureInput.LastTapAt < 0.5f;
            bool half = atHalf && (GestureInput.LastTap.x >= Screen.width * 0.5f) == (s > 0);
            bool tapLow = atHalf && GestureInput.LastTap.y < Screen.height * GestureInput.Instance.kickLine;
            bool his = c == (s > 0 ? Command.StrikeRight : Command.StrikeLeft) || c == Command.StrikeForward || c == (s > 0 ? Command.KickRight : Command.KickLeft) || c == Command.KickForward;
            bool onHim = liveMan != null && GestureInput.TappedEnemy == liveMan && Time.unscaledTime - GestureInput.TappedAt < 0.5f;
            Command Strike() { if (liveMan != null && liveMan.Targetable && !hero.InClinch) hero.LockOn(liveMan); return s > 0 ? Command.StrikeRight : Command.StrikeLeft; }
            Command Kick() { if (liveMan != null && liveMan.Targetable && !hero.InClinch) hero.LockOn(liveMan); return s > 0 ? Command.KickRight : Command.KickLeft; }
            Command Cut(Vector2 v, bool high = true)
            {
                GestureInput.CutVector = v.normalized;
                GestureInput.CutWobble = 0f;
                GestureInput.CutSpeed = Screen.height * 3f;
                GestureInput.Instance.LastSwipeHigh = high;
                if (liveMan != null && liveMan.Targetable) hero.LockOn(liveMan);
                return Command.Cut;
            }
            var cv = GestureInput.CutVector;
            if (st.near != Pad.None && st.far != Pad.None)
            {
                if (c != Command.Crossfire) return Command.None;
                bool leftLow = (s < 0 ? st.near : st.far) == Pad.Low, rightLow = (s > 0 ? st.near : st.far) == Pad.Low;
                return GestureInput.PairLeftLow == leftLow && GestureInput.PairRightLow == rightLow ? c : Command.None;
            }
            switch (st.g)
            {
                case Gest.TapHigh:
                    if (st.taps > 0) return tap && !(atHalf ? tapLow : kick) ? Strike() : Command.None;
                    return (strike && his) || (tap && half && !tapLow) || (tap && onHim) || (c == Command.HoldOn && liveMan != null) ? Strike() : Command.None;     // (a slow press on a man winding up)
                case Gest.TapLow: return (kick && his) || (tap && half && tapLow) || (c == Command.HoldOn && tapLow && liveMan != null && GestureInput.HeldEnemy == liveMan) ? Kick() : Command.None;
                case Gest.TapMan: return ((strike || kick) && onHim) || (c == Command.HoldOn && liveMan != null && GestureInput.HeldEnemy == liveMan) ? Strike() : Command.None;      // (a slow press on him is still a tap on him)
                case Gest.SwipeAt: return c == (s > 0 ? Command.DodgeRight : Command.DodgeLeft) || c == Command.DodgeForward ? (s > 0 ? Command.DodgeRight : Command.DodgeLeft) : Command.None;
                case Gest.SwipeAway:
                    if (live.id == "charge") return c == Command.DodgeLeft || c == Command.DodgeRight ? c : Command.None;          // (either way out of his road)
                    return c == (s > 0 ? Command.DodgeLeft : Command.DodgeRight) ? c : Command.None;
                case Gest.SwipeUp: return c == Command.JumpKick || c == Command.JumpLeft || c == Command.JumpRight ? Command.JumpKick : Command.None;
                case Gest.SwipeUpAt: return c == (s > 0 ? Command.JumpRight : Command.JumpLeft) || c == Command.JumpKick ? (s > 0 ? Command.JumpRight : Command.JumpLeft) : Command.None;
                case Gest.SwipeDown:
                    if (st.twice) return c == Command.DropDown ? c : Command.None;
                    return c == Command.ThrowWeapon || c == Command.DropDown ? Command.ThrowWeapon : Command.None;
                case Gest.Roll: return c == Command.RollLeft || c == Command.RollRight ? c : Command.None;
                case Gest.HoldMan:
                    if (c != Command.HoldOn) return Command.None;
                    GestureInput.HeldEnemy = liveMan;
                    return c;
                // the running thumb: slid, or lifted in the stop and swiped again
                case Gest.SlideUp: return c == Command.RunUp || c == Command.JumpKick || c == Command.JumpLeft || c == Command.JumpRight ? Command.RunUp : Command.None;
                case Gest.SlideAcross: return c == Command.RunAcross || c == (s > 0 ? Command.DodgeRight : Command.DodgeLeft) ? Command.RunAcross : Command.None;
                case Gest.SlideDown: return c == Command.RunDown || c == Command.ThrowWeapon || c == Command.DropDown ? Command.RunDown : Command.None;
                case Gest.HoldSelf: return c == Command.IaiHold ? c : Command.None;
                case Gest.DrawOut:
                    if (c != Command.IaiDraw && c != Command.IaiCancel && c != Command.Cut) return Command.None;
                    if (Pipe) return Command.IaiCancel;
                    Cut(new Vector2(s, 0f));
                    return Command.IaiDraw;
                case Gest.CutAt: return c == Command.Cut && cv.x * s > 0.6f ? Cut(new Vector2(s, 0f)) : Command.None;
                case Gest.CutAway: return c == Command.Cut && cv.x * s < -0.6f ? Cut(new Vector2(-s, 0f)) : Command.None;
                case Gest.CutLow: return c == Command.Cut && cv.x * s > 0.4f && !GestureInput.Instance.LastSwipeHigh ? Cut(new Vector2(s, 0f), false) : Command.None;
                case Gest.CutAtDown: return (c == Command.Cut && cv.x * s > 0.2f && cv.y < -0.25f) || c == Command.ThrowWeapon ? Cut(new Vector2(s, -1f)) : Command.None;
                case Gest.CutUp: return c == Command.Cut && cv.y > 0.6f ? Cut(Vector2.up) : Command.None;
                case Gest.CutLine:
                    if (c != Command.Cut && c != Command.ThrowWeapon) return Command.None;
                    return hero.WouldParry(cv) ? Cut(cv) : Command.None;
            }
            return Command.None;
        }

        // ================================================================ the picture

        /// <summary>What to press on a keyboard for it.</summary>
        string LiveKeys(LiveStep st)
        {
            string at = liveDir > 0 ? "D" : "A", away = liveDir > 0 ? "A" : "D";
            if (st.look) return "or press any strike";
            if (st.near != Pad.None && st.far != Pad.None) return "or  A + D  together  (Z / X for low)";
            switch (st.g)
            {
                case Gest.TapHigh: return "or press  " + at;
                case Gest.TapLow: return "or press  " + (liveDir > 0 ? "X" : "Z");
                case Gest.TapMan: return "or click on him";
                case Gest.SwipeAt: case Gest.SlideAcross: return "or press  " + (liveDir > 0 ? "E" : "Q");
                case Gest.SwipeAway: return "or press  " + (liveDir > 0 ? "Q" : "E");
                case Gest.SwipeUp: case Gest.SlideUp: return "or press  W";
                case Gest.SwipeDown: return st.twice ? "or press  S  twice" : "or press  F";
                case Gest.SlideDown: return "or press  S";
                case Gest.Roll: return "or press  V";
                case Gest.Hold: return "or tap " + at + ", then hold it";
                case Gest.CrouchHold: return "or hold  C";
                case Gest.Creep: return "or hold  C  and  " + at;
                case Gest.HoldMan: return "press the mouse on him and hold it still";
                case Gest.HoldSelf: return "or hold  SPACE";
                case Gest.DrawOut: return "or let go of  SPACE";
                default: return "drag with the mouse";
            }
        }

        /// <summary>The lesson on the scene: the world dimmed, its name and one line why, the control where it's made, the words
        /// by it. The controls are the training ground's own (Guide, PadSide), so one look means one thing.</summary>
        void LiveGUI(float w, float h)
        {
            float now = Time.unscaledTime;
            if (live == null)
            {
                float dk = now - liveDoneAt;
                if (dk < 1.3f && liveDoneTitle != null) LiveStamp(w, h, dk);
                return;
            }
            if (liveVerify) return;
            TrainingStyles();
            var v = TView;
            var st = live.steps[liveStep];
            bool on = liveFrozen || st.poll;
            var o = GUI.color;
            if (liveFrozen)
            {
                float k = Ease(0f, 0.18f, now - liveFrozenAt);
                Fill(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.46f * k));
                GUI.color = new Color(0f, 0f, 0f, 0.55f * k);
                GUI.DrawTexture(new Rect(-w * 0.05f, -h * 0.05f, w * 1.1f, h * 1.1f), vig);
                GUI.color = o;
            }
            float a = Ease(0f, 0.25f, now - (liveFrozen ? liveFrozenAt : liveSince));
            // its name, under the pause button; one line why
            var box = TrainingLayout.LivePanel(v, measure, live.title, live.why, out int ts0, out int ws0);
            Fill(box, new Color(0f, 0f, 0f, 0.72f * a));
            Fill(new Rect(box.x, box.y, 4f, box.height), new Color(0.8f, 0.06f, 0.07f, 0.95f * a));
            tTitle.fontSize = ts0;
            tTitle.normal.textColor = new Color(1f, 1f, 1f, a);
            GUI.Label(new Rect(box.x + 8f, box.y + 4f, box.width - 16f, 34f), Spaced(live.title), tTitle);
            tTitle.fontSize = 34;
            tKick.fontSize = ws0;
            tKick.normal.textColor = new Color(1f, 1f, 1f, 0.72f * a);
            GUI.Label(new Rect(box.x + 8f, box.y + 38f, box.width - 16f, 20f), live.why, tKick);
            tKick.fontSize = TrainingLayout.KickerSize;
            if (live.steps.Length > 1)
                for (int i = 0; i < live.steps.Length; i++)
                    Fill(new Rect(w * 0.5f - live.steps.Length * 8f + i * 16f + 3f, box.yMax + 5f, 10f, 4f), i <= liveStep ? new Color(0.9f, 0.1f, 0.1f, a) : new Color(1f, 1f, 1f, 0.35f * a));
            if (!on)
            {
                // (waiting, wound up, for the moment of the next step: there's a way out here too)
                if (live.keep && !liveVerify && liveStepAt > 1f && TrainButton(TrainingLayout.LiveSkip(v), "SKIP  ›")) { LiveKnow(live); LiveEnd(); }
                return;
            }

            float shake = now - liveWrongAt < 0.35f ? Mathf.Sin(now * 70f) * 10f * (1f - (now - liveWrongAt) / 0.35f) : 0f;
            var shift = new Vector2(shake, 0f);
            var taken = new List<Rect> { box };
            liveSkip = TrainingLayout.LiveSkip(v);
            bool skippable = now - (liveFrozen ? liveFrozenAt : liveSince) > 3f;
            taken.Add(liveSkip);
            Vector2 ca = default, cb = default;
            if (st.Taps && !st.look)
            {
                if (st.near != Pad.None) { PadSide(v, liveDir, st.near, true, a); TrainingLayout.PadRects(v, liveDir, st.near, taken); }
                if (st.far != Pad.None) { PadSide(v, -liveDir, st.far, true, a); TrainingLayout.PadRects(v, -liveDir, st.far, taken); }
            }
            else if (!st.look)
            {
                Ctl(liveStep, out ca, out cb);
                Guide(liveStep, st, a, shift);
                TrainingLayout.Footprint(v, st.g, ca, cb, taken, null);
            }
            // its words, by it, wherever nothing else is
            string say = st.taps > 0 ? st.say + "   " + liveTaps + " / " + st.taps : st.say;
            int size = liveFrozen ? TrainingLayout.PillFrozen : TrainingLayout.PillSize + 3;
            var size2 = TrainingLayout.PillBox(v, measure, say, size, out bool wrapped);
            var show = new TrainingLayout.Show { step = 0, near = st.near, far = st.far };
            bool above = false;
            var anchor = st.look ? new Rect(v.Cx - 1f, v.h * 0.6f, 2f, 2f) : TrainingLayout.PillAnchor(v, st.Info, show, liveDir, ca, cb, out above);
            var pill = TrainingLayout.Place(v, anchor, size2, above, taken);
            pill.x += shift.x;
            Fill(pill, new Color(0f, 0f, 0f, 0.78f * a));
            tPill.fontSize = size;
            tPill.wordWrap = wrapped;
            tPill.normal.textColor = new Color(1f, 1f, 1f, a);
            GUI.Label(wrapped ? new Rect(pill.x + 12, pill.y + 6, pill.width - 24, pill.height - 12) : pill, say, tPill);
            tPill.wordWrap = false;
            tPill.fontSize = 18;
            taken.Add(pill);
            if (!Application.isMobilePlatform)
            {
                tKick.normal.textColor = new Color(1f, 1f, 1f, 0.7f * a);
                GUI.Label(new Rect(pill.center.x - 160f, pill.yMax + 2f, 320f, 18f), LiveKeys(st), tKick);
            }
            LiveTrail(now);
            if (skippable && TrainButton(liveSkip, "SKIP  ›"))
            {
                LiveKnow(live);
                LiveEnd();
            }
        }

        /// <summary>It came off: his body remembers.</summary>
        void LiveStamp(float w, float h, float t)
        {
            TrainingStyles();
            float k = Mathf.Clamp01(t / 0.15f), a = k * (1f - Ease(0.85f, 1.3f, t));
            var r = new Rect(0f, h * 0.17f, w, 44f);
            var m = GUI.matrix;
            ScaleAbout(Mathf.Lerp(1.35f, 1f, k), r.center);
            tTitle.fontSize = 34;
            tTitle.normal.textColor = new Color(1f, 1f, 1f, a);
            GUI.Label(r, Spaced(liveDoneTitle), tTitle);
            GUI.matrix = m;
            Fill(new Rect(w * 0.5f - 70f * k, r.yMax + 2f, 140f * k, 3f), new Color(0.85f, 0.07f, 0.08f, a));
            tKick.normal.textColor = new Color(1f, 1f, 1f, 0.75f * a);
            GUI.Label(new Rect(0f, r.yMax + 9f, w, 18f), "YOUR BODY REMEMBERS", tKick);
        }
    }
}
