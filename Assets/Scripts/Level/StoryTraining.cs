using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ProjectInk
{
    using Gest = TrainingLayout.Gest;
    using Pad = TrainingLayout.Pad;

    /// <summary>THE TRAINING GROUND (chapter 1, the three men at the shutter): INSTINCT, played. Every
    /// bare-handed move is a lesson in two beats, with almost nothing to read:
    ///
    ///   WATCH      the men take their marks and the game plays the move itself. A finger appears on the
    ///              screen and makes the gesture, and that finger IS the input (GestureInput.Demo: two
    ///              virtual fingers fed through the same gesture code as a real thumb), so what the player
    ///              sees the finger do is exactly what moves the hero. Along the bottom, the steps as
    ///              little phone screens showing where to touch (high, low, a swipe, a hold), the one
    ///              being made lit up.
    ///   YOUR TURN  back on the marks; the same finger replays as a faint ghost (when he's just started,
    ///              or when he's stuck), the steps stay along the bottom, dots count the reps. GOT IT, and
    ///              the next move. WATCH AGAIN plays the demonstration again at any time.
    ///
    /// The men are sparring partners (Enemy.Sparring / HoldFire / Keep): they swing only when the lesson
    /// needs it, go down and get up, nobody can lose (HeroController.Sparring). After the last lesson (or
    /// at FREE PLAY) it is a playground: all three come at him, a checklist lights each move he lands, a
    /// row tapped replays that lesson, and CONTINUE STORY makes it real (bare-handed: the katana he found was
    /// kicked out of his hands; the men fight to the finish, then the memory). A retry after a defeat in that
    /// fight skips the ground.
    /// Moves are recognised from HeroController.Did / Landed and WaveDirector.Styled.
    /// The screen is laid out by TrainingLayout (zones that never overlap; checked headless by tools/ui_audit).</summary>
    public partial class StoryIntro
    {
        /// <summary>The training ground has been played (and left) in this run: a retry goes straight to the fight.</summary>
        public static bool TrainedThisRun;
        public bool InTraining => phase == Phase.Training;
        /// <summary>A lesson is up (WATCH or YOUR TURN): the fight's own hints (chalk marks, the read cue, the
        /// clinch card) step aside, the lesson teaches it.</summary>
        public bool InTrainingLesson => InTraining && training && (ts == TS.Demo || ts == TS.Try);
        /// <summary>The band under the lesson's steps (GUI units): where the HUD puts its banners and callouts
        /// while training (free play: under its buttons).</summary>
        public Rect TrainingBand => trainBand;
        /// <summary>The band is taken (YOUR TURN, GOT IT, a line of dialogue): the HUD's banners wait.</summary>
        public bool TrainingQuiet => trainQuiet && InTraining;
        Rect trainBand;
        bool trainQuiet;

        class Step
        {
            public Gest g; public string say;
            public int who = -1;                   // a tap on a man: which (−1 any)
            public Func<float, bool> due;          // guided: when the world freezes for this step (seconds since the last step)
            public bool timing;                    // guided: only the frozen gesture counts (the parry waits for his swing)
            public bool prop;                      // a tap on the thing lying on the floor (its `cond` ends it)
            public Func<bool> cond;                // a held step (run, crouch, creep): done when this is true
            // a tap: the pad each half of the screen lights. `near` on the man's side, `far` behind the hero (the other
            // thumb: CROSSFIRE's two at once, the knee while the run is held)
            public Pad near, far;
            public bool Taps => near != Pad.None || far != Pad.None;
            public Step(Gest g, string say) { this.g = g; this.say = say; near = TrainingLayout.DefaultNear(g); }
            public TrainingLayout.StepInfo Info => new TrainingLayout.StepInfo { g = g, say = say, near = near, far = far };
        }
        static Func<float, bool> After(float s) => t => t >= s;

        class Lesson
        {
            public string title;
            public int reps = 1;
            public int[] cast = { 0 };                // the men in this lesson; the others step back into the dark
            public bool stepPerRep;                   // each rep is its own step (jump straight, then jump that way)
            public int guard;                         // man 0's guard: 0 down (no read counters break a string), 1 high, -1 his own
            public bool restage;                      // back on their marks after every rep
            public Step[] steps;
            public Action stage;                      // the marks: where the men stand, who swings
            public Func<IEnumerator> demo;            // the demonstration, made with the virtual fingers
            public Func<char, string, string, bool, bool> match;   // (kind, what, label, low tap)
            public FightStyle weapon = FightStyle.Fists;            // what's in his hands for it
            public bool fencer;                                     // man 0 fences (a blade, the red line: the parry)
        }

        enum TS { Title, Demo, Try, Free }

        Lesson[] lessons;
        bool[] learned;
        int li = -1, lreps, demoStep = -1, demoTries;
        bool training, practiseOne, demoHit;
        TS ts = TS.Title;
        float lessonAt, tryAt, repAt = -9f, lessonDoneAt = -9f, lastMoveAt, groundAt, flashRowAt = -9f, restageAt = -1f;
        int flashRow = -1;
        float trainCx;
        float dipAt = -9f, dipSince; Action dipThen; bool dipDone = true; int[] dipCast;
        bool wasCharging; float chargeMissAt = -1f;
        float runFor, chargeAt, unawareLostAt = -1f, slipAt = -9f, bottleCheckAt;
        bool wasAir, listOpen = true;
        float lastTapAt;
        Coroutine demoCo;
        GUIStyle tTag, tTitle, tCap, tBtn, tRow, tBig, tPill, tKick, tStep;

        // the demo fingers, as drawn (pixels, Unity screen space: y up)
        readonly Vector2[] fPos = new Vector2[2];
        readonly bool[] fDown = new bool[2];
        readonly float[] fShow = new float[2], fShowNow = new float[2];
        readonly List<Vector2>[] fTrail = { new List<Vector2>(), new List<Vector2>() };
        readonly float[] rippleAt = { -9f, -9f };
        readonly Vector2[] rippleAtPos = new Vector2[2];
        void Ripple(int i, Vector2 at) { rippleAt[i] = Time.unscaledTime; rippleAtPos[i] = at; }
        // the swipe's path, shown before and while it is made: marching chevrons from start to end
        bool hintOn; Vector2 hintA, hintB; float hintAt = -9f, hintOffAt = -9f;
        // YOUR TURN, guided: one control at a time; the world freezes when the next is due
        int tryStep;
        bool guided, frozen;
        float stepAt, frozenAt = -9f, tWrongAt = -9f, stepDoneAt = -9f, seqDoneAt = -1f, turnAt = -9f, watchK;
        Vector2 okFrom, okTo; float tOkAt = -9f; bool okSwipe;

        const string PrefMask = "training_mask_v8", PrefMask2 = "training_mask_v8b", PrefSeen = "training_seen";
        /// <summary>Before ROLL OUT.</summary>
        const string PrefMaskV7 = "training_mask_v7", PrefMaskV7b = "training_mask_v7b";
        /// <summary>The v6 slots (before SUPERMAN PUNCH went in after FLYING KNEE): read once, every later lesson one on.</summary>
        const string PrefMaskV6 = "training_mask_v6", PrefMaskV6b = "training_mask_v6b";

        // ================================================================ start and end

        void BeginTraining()
        {
            phase = Phase.Training;
            training = true;
            practiseOne = false;
            ts = TS.Title;
            groundAt = Time.unscaledTime;
            lastMoveAt = Time.unscaledTime;
            StoryCameraFX.Set(0f, 0f);
            if (cam != null) { cam.ScriptRoll = 0f; cam.Scripted(Vector3.zero, Vector3.zero, 0f); }
            barsPx = 0f;
            if (TimeController.Instance != null) TimeController.Instance.CineScale = 1f;
            hero.SetStyle(FightStyle.Fists);                // bare hands (the katana was kicked out of them)
            hero.CineRelease(hero.transform.position);
            hero.runSpeed = runSpeed;
            HeroController.Sparring = true;
            float x0 = hero.arenaMinX, x1 = hero.arenaMaxX;
            trainCx = x1 - x0 < 20f ? (x0 + x1) * 0.5f - 1.5f : Mathf.Clamp(hero.transform.position.x, x0 + 8f, x1 - 11f);   // room on the right for the men set aside
            foreach (var e in men)
                if (e != null)
                {
                    e.Passive = false;
                    e.Sparring = true;
                    e.HoldFire = true;
                    e.Keep = false;
                    e.PuppetRelease();
                    e.HealFull();
                }
            BuildLessons();
            learned = new bool[lessons.Length];
            int mask = PlayerPrefs.GetInt(PrefMask, 0);
            int mask2 = PlayerPrefs.GetInt(PrefMask2, 0);
            for (int i = 0; i < lessons.Length && i < 62; i++) learned[i] = i < 31 ? (mask & (1 << i)) != 0 : (mask2 & (1 << (i - 31))) != 0;
            if (!PlayerPrefs.HasKey(PrefMask) && (PlayerPrefs.HasKey(PrefMaskV7) || PlayerPrefs.HasKey(PrefMaskV6)))
            {
                // progress saved before a lesson was put in among the others: those after it are one further on now
                bool v7 = PlayerPrefs.HasKey(PrefMaskV7);
                int o1 = PlayerPrefs.GetInt(v7 ? PrefMaskV7 : PrefMaskV6, 0), o2 = PlayerPrefs.GetInt(v7 ? PrefMaskV7b : PrefMaskV6b, 0);
                int punch = v7 ? -1 : Array.FindIndex(lessons, x => x.title == "SUPERMAN PUNCH"), roll = Array.FindIndex(lessons, x => x.title == "ROLL OUT");
                for (int i = 0; i < 62; i++)
                {
                    bool was = i < 31 ? (o1 & (1 << i)) != 0 : (o2 & (1 << (i - 31))) != 0;
                    int ni = punch >= 0 && i >= punch ? i + 1 : i;
                    if (roll >= 0 && ni >= roll) ni++;
                    if (was && ni < learned.Length) MarkLearned(ni);
                }
            }
            lastTapAt = GestureInput.TappedAt;
            GestureInput.Tapped += OnPadTap;
            GestureInput.Pushed += OnPushed;
            if (GestureInput.Instance != null) GestureInput.Instance.bufferSeconds = 0.5f;     // a gesture let through as time resumes waits for him
            HeroController.Did += TrainDid;
            HeroController.Landed += TrainLanded;
            WaveDirector.Styled += TrainStyled;
            Sound.Tension(false);
            Sound.Play(Sfx.Riser, 0.5f);
            Say("THUG", "Go on, then. Show us what you've got left.", 2.2f);
            if (PlayerPrefs.GetInt(PrefSeen, 0) == 1) EnterFreePlay(false);     // seen it: straight to the playground
        }

        void TrainingUnhook()
        {
            GestureInput.Tapped -= OnPadTap;
            GestureInput.Pushed -= OnPushed;
            GestureInput.Capture = false;
            if (GestureInput.Instance != null) GestureInput.Instance.bufferSeconds = 0.25f;
            HeroController.Did -= TrainDid;
            HeroController.Landed -= TrainLanded;
            WaveDirector.Styled -= TrainStyled;
            HeroController.Sparring = false;
            GestureInput.Demo = false;
            for (int i = 0; i < GestureInput.Sim.Length; i++) GestureInput.Sim[i].down = false;
        }

        /// <summary>CONTINUE THE STORY: it is real now.</summary>
        void EndTraining()
        {
            if (!training) return;
            StopDemo();
            ClearFreeze();
            training = false;
            TrainedThisRun = true;
            PlayerPrefs.SetInt(PrefSeen, 1);
            PlayerPrefs.Save();
            TrainingUnhook();
            foreach (var e in men)
                if (e != null)
                {
                    if (!e.gameObject.activeSelf) { e.gameObject.SetActive(true); e.ResetTo(new Vector3(MarkX(3f), home.y, 0f), hero.transform.position.x); }
                    e.Sparring = false; e.HoldFire = false; e.Keep = false; e.HealFull();
                }
            hero.HealFull();
            hero.TrainWith(FightStyle.Fists);
            SetFencer(false);
            if (floorKnife != null) floorKnife.gameObject.SetActive(false);   // (the set's old knife: the story's blade was the katana)
            Sound.Tension(true);
            Sound.Play(Sfx.CineHit, 0.7f);
            Say("THUG", "Enough. Boss said breathing. Nobody said walking.", 1.8f);
            if (WaveDirector.Instance != null) WaveDirector.Instance.ShowBanner("NOW IT'S REAL", 1.6f);
            clearedAt = -1f;
            chipUntil = Time.unscaledTime + 5f;
            phase = Phase.Fight;
        }

        // ================================================================ marks

        Enemy Man(int i) => live != null ? liveMan : men != null && i >= 0 && i < men.Length ? men[i] : null;
        float MarkX(float dx) => Mathf.Clamp(trainCx + dx, hero.arenaMinX + 0.6f, hero.arenaMaxX - 0.6f);

        /// <summary>A man on his mark: on his feet, healed, standing or coming, swinging or not.</summary>
        void Mark(int i, float dx, bool keep, bool swings)
        {
            var e = Man(i);
            if (e == null) return;
            e.ResetTo(new Vector3(MarkX(dx), home.y, 0f), hero.transform.position.x);
            e.Keep = keep;
            e.HoldFire = !swings;
            e.Sparring = true;
        }

        void HeroAt(float dx)
        {
            hero.CinePose(new Vector3(MarkX(dx), home.y, 0f));
            hero.SetFacing(1);
            hero.CineRelease();
        }

        /// <summary>The common mark: him in the middle, the man for the lesson in front, the other two well
        /// out of the way (standing, watching).</summary>
        void Spar(float gap, bool keep, bool swings)
        {
            HeroAt(0f);
            Mark(0, gap, keep, swings);
        }

        /// <summary>Only these men in the scene: the others step back into the dark (switched off: no tap, no
        /// auto-target, no lock can go to them). And nobody is anyone's target any more.</summary>
        void Only(int[] cast)
        {
            for (int i = 0; i < men.Length; i++)
            {
                var e = men[i];
                if (e == null) continue;
                bool on = cast == null || Array.IndexOf(cast, i) >= 0;
                if (!on && e.gameObject.activeSelf) e.gameObject.SetActive(false);
                else if (on && !e.gameObject.activeSelf) e.gameObject.SetActive(true);
            }
            hero.ClearLock();
            GestureInput.TappedEnemy = null;
        }

        static readonly int[] NoMen = new int[0], All3 = { 0, 1, 2 };

        /// <summary>The man the lesson is about (for the pads' side): man 0 if he's in, else the nearest in.</summary>
        Enemy Focus()
        {
            if (live != null) return liveMan;                       // (a lesson in the story's own fight: StoryLessons)
            Enemy best = null;
            float bd = 99f;
            foreach (var m0 in men)
            {
                if (m0 == null || !m0.Alive || !m0.gameObject.activeInHierarchy) continue;
                if (m0 == Man(0)) return m0;
                float d = Gap(m0);
                if (d < bd) { bd = d; best = m0; }
            }
            return best;
        }

        void PostAway(int i, float dx)
        {
            var e = Man(i);
            if (e == null) return;
            e.HealFull();
            e.Sparring = true;
            e.Keep = true;
            e.HoldFire = true;
            e.PostUnaware(new Vector3(MarkX(dx), home.y, 0f), 1);
            unawareLostAt = -1f;
        }

        void Bottle(float dx)
        {
            var at = new Vector3(MarkX(dx), home.y, 0f);
            if (Throwable.Near(at, 1.5f) == null) Throwable.Spawn(PropKind.Bottle, at);
        }

        static bool IsBody(string clip) => clip == "liver_hook" || clip == "body_cross";
        static readonly string[] OwnStrings = { "DUTCH TWO-AND-LOW", "ONE-TWO-LIVER", "UP-DOWN-UP", "LIVER AND LIGHTS", "DIG AND LIFT", "CLOSE QUARTERS", "KARATE", "PALM HEEL", "FOUR-PIECE", "ONE-TWO-KICK" };
        static bool Named(string label, string name) => label != null && label.StartsWith(name);
        static Step S(Gest g, string say) => new Step(g, say);
        static Step Due(Step s, Func<float, bool> due) { s.due = due; return s; }
        static Step Timed(Step s, Func<float, bool> due) { s.due = due; s.timing = true; return s; }
        static Step Held(Step s, Func<bool> cond) { s.cond = cond; return s; }
        static Step Prop(Step s) { s.prop = true; return s; }
        static Step Who(Step s, int who) { s.who = who; return s; }
        /// <summary>A tap made with a thumb on each half, or with the other thumb: the pad lit on the man's side
        /// (`near`) and behind the hero (`far`).</summary>
        static Step Thumbs(Step s, Pad near, Pad far) { s.near = near; s.far = far; return s; }
        bool Swinging() { var a = Man(0); return a != null && a.Alive && a.Telegraphing && Gap(a) < 2.4f; }

        // ================================================================ the lessons

        void BuildLessons()
        {
            lessons = new[]
            {
                new Lesson { title = "RUN",
                    steps = new[] { S(Gest.Hold, "TAP, THEN HOLD") },
                    cast = NoMen, stage = () => HeroAt(-4f),
                    demo = () => DemoRun(),
                    match = (k, a, l, low) => k == 't' && a == "run" },
                new Lesson { title = "JUMP", reps = 2, stepPerRep = true,
                    steps = new[] { S(Gest.SwipeUp, "SWIPE UP"), S(Gest.SwipeUpAt, "UP-RIGHT") },
                    cast = NoMen, stage = () => HeroAt(-2f),
                    demo = () => DemoJump(),
                    match = (k, a, l, low) => k == 't' && a == "jump" },
                new Lesson { title = "PICK YOUR MAN",
                    steps = new[] { Who(S(Gest.TapMan, "TAP A MAN"), 1) },
                    cast = new[] { 0, 1 }, stage = () => { HeroAt(-1f); Mark(1, 1.6f, true, false); Mark(0, -4f, true, false); },
                    demo = () => DemoTapMan(1),
                    match = (k, a, l, low) => k == 't' && a == "lock" },
                new Lesson { title = "PUNCH", reps = 3,
                    steps = new[] { S(Gest.TapHigh, "TAP HIGH") },
                    stage = () => Spar(1.2f, true, false),
                    demo = () => DemoTaps(true, 3, 0.45f),
                    match = (k, a, l, low) => k == 'l' && !low },
                new Lesson { title = "KICK", reps = 3,
                    steps = new[] { S(Gest.TapLow, "TAP LOW") },
                    stage = () => Spar(1.45f, true, false),
                    demo = () => DemoTaps(false, 3, 0.55f),
                    match = (k, a, l, low) => k == 'l' && low },
                new Lesson { title = "TO THE BODY", reps = 2, restage = true,
                    steps = new[] { S(Gest.TapLow, "CLOSE: TAP LOW") },
                    stage = () => Spar(0.75f, true, false),
                    demo = () => DemoTaps(false, 1, 0.5f),
                    match = (k, a, l, low) => k == 'l' && IsBody(a) },
                new Lesson { title = "BOXER'S FOUR",
                    steps = new[] { S(Gest.TapHigh, "HIGH"), Due(S(Gest.TapHigh, "HIGH"), After(0.22f)), Due(S(Gest.TapHigh, "HIGH"), After(0.22f)), Due(S(Gest.TapHigh, "HIGH"), After(0.22f)) },
                    stage = () => Spar(1.05f, true, false),
                    demo = () => DemoString("HHHH"),
                    match = (k, a, l, low) => (k == 'l' || k == 's') && Named(l, "BOXER'S FOUR") },
                new Lesson { title = "KICK STRING",
                    steps = new[] { S(Gest.TapLow, "LOW"), Due(S(Gest.TapLow, "LOW"), After(0.26f)), Due(S(Gest.TapLow, "LOW"), After(0.26f)) },
                    stage = () => Spar(1.45f, true, false),
                    demo = () => DemoString("LLL"),
                    match = (k, a, l, low) => (k == 'l' || k == 's') && Named(l, "KICK STRING") },
                new Lesson { title = "MIX A STRING",
                    steps = new[] { S(Gest.TapHigh, "HIGH"), Due(S(Gest.TapHigh, "HIGH"), After(0.22f)), Due(S(Gest.TapLow, "LOW"), After(0.22f)) },
                    stage = () => Spar(1.05f, true, false),
                    demo = () => DemoString("HHL"),
                    match = (k, a, l, low) => (k == 'l' || k == 's') && l != null && Array.Exists(OwnStrings, n => l.StartsWith(n)) },
                new Lesson { title = "UNDER THE GUARD", reps = 2, guard = 1,
                    steps = new[] { S(Gest.TapLow, "HANDS UP? GO LOW") },
                    stage = () => { Spar(1.2f, true, false); var a = Man(0); if (a != null) a.ForceGuard(1, 6f); },
                    demo = () => DemoGuard(),
                    match = (k, a, l, low) => k == 'd' && a == "read" },
                new Lesson { title = "PARRY", reps = 2, guard = -1,
                    steps = new[] { Timed(S(Gest.TapHigh, "HE SWINGS: TAP"), _ => Swinging()) },
                    stage = () => Spar(1.3f, false, true),
                    demo = () => DemoParry(),
                    match = (k, a, l, low) => k == 'd' && a == "parry" },
                new Lesson { title = "ARM BREAKER", guard = -1, restage = true,
                    steps = new[] { Timed(Who(S(Gest.HoldMan, "HE SWINGS: HOLD ON HIM"), 0), _ => Swinging()),
                                    Due(S(Gest.SwipeDown, "FLICK DOWN: ARM BAR"), After(0.4f)) },
                    stage = () => Spar(1.3f, false, true),
                    demo = () => DemoArmBreaker(),
                    match = (k, a, l, low) => k == 's' && l != null && (l.StartsWith("ARM BAR") || l.StartsWith("ARM THROW") || l.StartsWith("ARM BREAK")) },
                new Lesson { title = "TAKE HIS BACK", guard = -1, restage = true,
                    steps = new[] { Timed(S(Gest.SwipeAt, "HE SWINGS: SWIPE AT HIM"), _ => Swinging()),
                                    Due(S(Gest.SwipeUp, "SWIPE UP: GERMAN SUPLEX"), After(0.45f)) },
                    stage = () => Spar(1.3f, false, true),
                    demo = () => DemoTakeBack(),
                    match = (k, a, l, low) => k == 's' && l != null && l.StartsWith("GERMAN SUPLEX") },
                new Lesson { title = "GRAB HIM",
                    steps = new[] { S(Gest.SwipeAt, "CLOSE: SWIPE AT HIM") },
                    stage = () => Spar(0.9f, true, false), restage = true,
                    demo = () => DemoGrab(false),
                    match = (k, a, l, low) => k == 'd' && a == "clinch" },
                new Lesson { title = "THROW HIM", reps = 2,
                    steps = new[] { S(Gest.SwipeAt, "GRAB"), Due(S(Gest.TapHigh, "KNEE"), After(0.5f)), Due(S(Gest.SwipeAt, "SWIPE AT: THROW"), After(0.5f)) },
                    stage = () => Spar(0.9f, true, false), restage = true,
                    demo = () => DemoGrab(true),
                    match = (k, a, l, low) => k == 'd' && a == "throw" },          // any throw from the hold (reap, hip, shoulder, suplex, DDT, sweep)
                new Lesson { title = "SPEAR",
                    steps = new[] { S(Gest.SwipeAt, "TWO STEPS OFF: SWIPE FLAT AT HIM") },
                    stage = () => Spar(2.2f, true, false), restage = true,
                    demo = () => DemoSwipeAt(false),
                    match = (k, a, l, low) => k == 's' && l != null && l.StartsWith("SPEAR") },
                new Lesson { title = "HEAD SCISSORS",
                    steps = new[] { S(Gest.SwipeUpAt, "CLOSE: SWIPE UP AT HIM") },
                    stage = () => Spar(1.4f, true, false), restage = true,
                    demo = () => DemoSwipeAt(true),
                    match = (k, a, l, low) => k == 's' && l != null && l.StartsWith("HEAD SCISSORS") },
                new Lesson { title = "RUSH IN",
                    steps = new[] { S(Gest.SwipeAt, "FAR OFF: SWIPE AT HIM") },
                    stage = () => { HeroAt(-3f); Mark(0, 2.6f, true, false); }, restage = true,
                    demo = () => DemoRush(),
                    match = (k, a, l, low) => k == 'd' && a == "far_rush" },
                // the running attacks: the finger holding the run slides, never lifted, its angle the height of the shot
                // (GestureInput.RunSlide), at the right distance (HeroFarV4.RunShot: the knee 1.05-2.6 m, the superman
                // punch 1.0-3.2, the slide from 0.9)
                new Lesson { title = "FLYING KNEE", reps = 2,
                    steps = new[] { S(Gest.Hold, "TAP, HOLD: RUN AT HIM"), Timed(S(Gest.SlideUp, "NOW: SLIDE UP, DON'T LIFT"), _ => Gap(Man(0)) < 2.3f) },
                    stage = () => { HeroAt(-3.5f); Mark(0, 3.5f, true, false); }, restage = true,
                    demo = () => DemoRunning(2.3f),
                    match = (k, a, l, low) => k == 'd' && (a == "far_knee" || a == "far_barge") },
                new Lesson { title = "SUPERMAN PUNCH", reps = 2,
                    steps = new[] { S(Gest.Hold, "TAP, HOLD: RUN AT HIM"), Timed(S(Gest.SlideAcross, "NOW: SLIDE ACROSS, DON'T LIFT"), _ => Gap(Man(0)) < 2.8f) },
                    stage = () => { HeroAt(-3.5f); Mark(0, 3.5f, true, false); }, restage = true,
                    demo = () => DemoRunning(2.8f),
                    match = (k, a, l, low) => k == 'd' && a == "far_superman" },
                new Lesson { title = "SLIDE TACKLE",
                    steps = new[] { S(Gest.Hold, "TAP, HOLD: RUN AT HIM"), Timed(S(Gest.SlideDown, "NOW: SLIDE DOWN, DON'T LIFT"), _ => Gap(Man(0)) < 2.2f) },
                    stage = () => { HeroAt(-3.5f); Mark(0, 3.5f, true, false); }, restage = true,
                    demo = () => DemoRunning(2.2f),
                    match = (k, a, l, low) => k == 'd' && a == "far_slide" },
                new Lesson { title = "SIDESTEP THE BULL",
                    steps = new[] { Timed(S(Gest.SwipeAway, "HE CHARGES: SWIPE"), _ => { var b = Man(0); return b != null && b.Charging && Gap(b) < 4.3f; }) },
                    stage = () => { HeroAt(-2f); Mark(0, 3.8f, true, false); chargeAt = Time.time + 1.2f; }, restage = true,
                    demo = () => DemoSidestep(),
                    match = (k, a, l, low) => k == 'd' && a == "sidestep" },
                new Lesson { title = "ROLL OUT", reps = 2,
                    steps = new[] { S(Gest.Roll, "ONE STROKE: DOWN, THEN SIDEWAYS") },
                    cast = new[] { 0, 1 }, stage = () => { HeroAt(0f); Mark(0, 1.0f, true, false); Mark(1, -1.0f, true, false); }, restage = true,
                    demo = () => DemoRoll(),
                    match = (k, a, l, low) => k == 't' && a == "roll" },
                // CROSSFIRE: two men on you, both thumbs at once, one each side; each high (his head) or low
                new Lesson { title = "CROSSFIRE: THE CROSSING",
                    steps = new[] { Thumbs(S(Gest.TapHigh, "BOTH THUMBS AT ONCE, BOTH HIGH"), Pad.High, Pad.High) },
                    cast = new[] { 0, 1 }, stage = () => { HeroAt(0f); Mark(0, 1.0f, true, false); Mark(1, -1.0f, true, false); }, restage = true,
                    demo = () => DemoPair(),
                    match = (k, a, l, low) => k == 'd' && a == "cf:crossfire" },
                new Lesson { title = "CROSSFIRE: BOTH KNEES",
                    steps = new[] { Thumbs(S(Gest.TapLow, "BOTH THUMBS AT ONCE, BOTH LOW"), Pad.Low, Pad.Low) },
                    cast = new[] { 0, 1 }, stage = () => { HeroAt(0f); Mark(0, 1.0f, true, false); Mark(1, -1.0f, true, false); }, restage = true,
                    demo = () => DemoPair(),
                    match = (k, a, l, low) => k == 'd' && a == "cf:cf_knees" },
                new Lesson { title = "CROSSFIRE: BOTH AT ONCE",
                    steps = new[] { Thumbs(S(Gest.TapHigh, "AT ONCE: HIGH ON HIS SIDE, LOW BEHIND YOU"), Pad.High, Pad.Low) },
                    cast = new[] { 0, 1 }, stage = () => { HeroAt(0f); Mark(0, 1.0f, true, false); Mark(1, -1.0f, true, false); }, restage = true,
                    demo = () => DemoPair(),
                    match = (k, a, l, low) => k == 'd' && a == "cf:cf_split" },
                new Lesson { title = "CROSSFIRE: STEPPING STONE",
                    steps = new[] { Thumbs(S(Gest.TapLow, "AT ONCE: LOW ON HIS SIDE, HIGH BEHIND YOU"), Pad.Low, Pad.High) },
                    cast = new[] { 0, 1 }, stage = () => { HeroAt(0f); Mark(0, 1.0f, true, false); Mark(1, -1.0f, true, false); }, restage = true,
                    demo = () => DemoPair(),
                    match = (k, a, l, low) => k == 'd' && a == "cf:cf_stepup" },
                new Lesson { title = "SILENT TAKEDOWN",
                    steps = new[] { Held(S(Gest.CrouchHold, "SWIPE DOWN, KEEP HOLDING"), () => hero.Crouching),
                                    Held(S(Gest.Creep, "SLIDE: CREEP UP"), () => { var e = Man(2); return e != null && e.transform.position.x - hero.transform.position.x < 0.95f; }),
                                    Due(Who(S(Gest.TapMan, "TAP HIS BACK"), 2), After(0f)) },
                    cast = new[] { 2 }, stage = () => { HeroAt(-2f); PostAway(2, 0.2f); }, restage = true,
                    demo = () => DemoTakedown(),
                    match = (k, a, l, low) => k == 'd' && (a == "takedown" || a == "far_takedown") },
                new Lesson { title = "THROW A BOTTLE",
                    steps = new[] { Prop(Held(S(Gest.TapMan, "TAP THE BOTTLE"), () => hero.Carried != null)), Due(Who(S(Gest.TapMan, "TAP HIM: THROW"), 0), After(0.55f)) },
                    stage = () => { HeroAt(-3f); Mark(0, 3.5f, true, false); Bottle(-2f); }, restage = true,
                    demo = () => DemoBottle(),
                    match = (k, a, l, low) => k == 'd' && (a == "far_throw" || a == "far_smash") },
            }.Concat(WeaponLessons()).ToArray();
        }

        // ================================================================ the demonstrations (real input, made by a visible finger)

        float W => Screen.width;
        float H => Screen.height;
        Vector2 Px(float fx, float fy) => new Vector2(W * fx, H * fy);

        Vector2 ScreenPx(Vector3 world)
        {
            var c = Camera.main;
            if (c == null) return Px(0.5f, 0.5f);
            var p = c.WorldToScreenPoint(world);
            return new Vector2(p.x, p.y);
        }

        /// <summary>The story's GUI scale (OnGUI's own), usable outside OnGUI: the demo runs in Update.</summary>
        static float UiScale => Screen.height / 720f * (Application.isMobilePlatform ? 1.35f : 1.2f);
        /// <summary>The training ground's canvas: GUI units, the safe area as insets (TrainingLayout).</summary>
        static TrainingLayout.View TView => TrainingLayout.View.Of(Screen.width, Screen.height, Screen.safeArea, UiScale);
        static Vector2 ToPx(Vector2 g) => new Vector2(g.x * UiScale, Screen.height - g.y * UiScale);

        /// <summary>A tap pad's centre (pixels): on the arc a thumb sweeps from the bottom corner (TrainingLayout.PadAt).</summary>
        Vector2 PadPos(int side, bool high) => ToPx(TrainingLayout.PadAt(TView, side, high));

        /// <summary>The side the lesson's man is on (taps and swipes "at him" go that way).</summary>
        int Side()
        {
            if (live != null) return liveDir;
            var f = Focus();
            return f != null ? (f.transform.position.x >= hero.transform.position.x ? 1 : -1) : hero.Facing;
        }

        Vector3 propAt;
        Step StepOf(int i) => live != null ? (i >= 0 && i < live.steps.Length ? live.steps[i] : null) : li >= 0 && li < lessons.Length && i >= 0 && i < lessons[li].steps.Length ? lessons[li].steps[i] : null;

        /// <summary>A step's control (GUI units), where it starts and ends: a tap on its pad (the man's side, or
        /// the other thumb's), the rest from TrainingLayout, fitted inside the action zone.</summary>
        void Ctl(int i, out Vector2 a, out Vector2 b)
        {
            var st = StepOf(i);
            var v = TView;
            if (st == null) { a = b = new Vector2(v.w * 0.5f, v.h * 0.5f); return; }
            int side = Side();
            if (st.Taps)
            {
                bool far = st.near == Pad.None;
                a = b = TrainingLayout.PadAt(v, far ? -side : side, (far ? st.far : st.near) == Pad.High);
                return;
            }
            var m = st.who >= 0 ? Man(st.who) : Focus();
            var man = m != null ? Gui(ScreenPx(m.Chest)) : new Vector2(v.w * 0.75f, v.h * 0.45f);
            if (st.prop)
            {
                var it = Throwable.Near(hero.transform.position, 30f);
                if (it != null) propAt = it.transform.position + Vector3.up * 0.1f;
                man = Gui(ScreenPx(propAt));
            }
            var next = StepOf(i + 1);
            TrainingLayout.Control(v, st.g, side, Gui(ScreenPx(hero.Chest)), man, FencerLineGui(), out a, out b, next != null ? next.g : Gest.Hold);
        }

        /// <summary>Where a step starts (pixels, y up: where the demo's finger goes down).</summary>
        Vector2 From(int i) { Ctl(i, out var a, out _); return ToPx(a); }

        /// <summary>Where a step ends (pixels): the far end of a swipe, the way he goes for a hold.</summary>
        Vector2 To(int i) { Ctl(i, out _, out var b); return ToPx(b); }

        Vector2 ManPx(Enemy e) => e != null ? ScreenPx(e.Chest) : Px(0.75f, 0.55f);

        /// <summary>Demo time: stands still while the game is paused.</summary>
        static float UDt => TimeController.Paused ? 0f : Time.unscaledDeltaTime;
        static IEnumerator WaitU(float s) { float t = 0f; while (t < s) { t += UDt; yield return null; } }

        void SetF(int i, Vector2 p, bool down)
        {
            fPos[i] = p;
            fDown[i] = down;
            GestureInput.Sim[i].pos = p;
            GestureInput.Sim[i].down = down && GestureInput.Demo;
        }

        /// <summary>The finger glides there (lifted, not touching).</summary>
        IEnumerator Glide(int i, Vector2 to, float t = 0.32f)
        {
            if (fShow[i] < 0.5f) { fPos[i] = to + new Vector2(W * 0.06f, -H * 0.12f); fTrail[i].Clear(); }
            fShow[i] = 1f;
            var from = fPos[i];
            float dist = (to - from).magnitude;
            if (dist < 6f) { SetF(i, to, false); yield break; }
            t = Mathf.Lerp(0.1f, t, Mathf.Clamp01(dist / (W * 0.25f)));          // a short hop is quick
            for (float k = 0f; k < 1f; k += UDt / t) { SetF(i, Vector2.Lerp(from, to, Mathf.SmoothStep(0f, 1f, k)), false); yield return null; }
            SetF(i, to, false);
        }

        IEnumerator Tap(Vector2 at, int step, int i = 0, float settle = 0.14f)
        {
            demoStep = step;
            yield return Glide(i, at);
            yield return WaitU(settle);
            SetF(i, at, true);
            yield return WaitU(0.08f);
            SetF(i, at, false);
            Ripple(i, at);
            yield return WaitU(0.1f);
        }

        void Hint(Vector2 a, Vector2 b) { hintOn = true; hintA = a; hintB = b; hintAt = Time.unscaledTime; }
        void HintOff() { if (hintOn) { hintOn = false; hintOffAt = Time.unscaledTime; } }

        /// <summary>A swipe: its path appears (chevrons marching from start to end), the finger lands on the
        /// start, presses, and sweeps (fast off the mark, easing at the end) leaving a streak behind it.</summary>
        IEnumerator Swipe(Vector2 a, Vector2 b, int step, float dur = 0.3f, int i = 0, bool hinted = false)
        {
            demoStep = step;
            if (!hinted) Hint(a, b);
            yield return Glide(i, a);
            if (!hinted) yield return WaitU(0.35f);
            fTrail[i].Clear();
            SetF(i, a, true);
            fTrail[i].Add(a);
            yield return null;
            for (float k = 0f; k < 1f; k += UDt / dur)
            {
                float e = 1f - (1f - k) * (1f - k);              // ease out: well past the swipe threshold at once
                SetF(i, Vector2.Lerp(a, b, e), true);
                fTrail[i].Add(fPos[i]);
                yield return null;
            }
            SetF(i, b, true);
            fTrail[i].Add(b);
            yield return null;
            SetF(i, b, false);
            Ripple(i, b);
            HintOff();
            yield return WaitU(0.25f);
        }

        /// <summary>Pressed and held there until `until` (at least `min`, at most `max` seconds).</summary>
        IEnumerator HoldAt(Vector2 at, int step, Func<bool> until, float min, float max, int i = 0)
        {
            demoStep = step;
            yield return Glide(i, at);
            yield return WaitU(0.12f);
            float t = 0f;
            while (t < max && (t < min || until == null || !until()))
            {
                SetF(i, at, true);
                t += UDt;
                yield return null;
            }
        }

        void Lift(int i) { SetF(i, fPos[i], false); }

        float Gap(Enemy e) => e != null ? Mathf.Abs(e.transform.position.x - hero.transform.position.x) : 99f;

        /// <summary>The run: a tap, then straight away a press held on the same side (a plain hold only walks).</summary>
        IEnumerator DemoRun()
        {
            yield return Tap(From(0), 0, 0, 0.14f);
            yield return HoldAt(From(0), 0, () => false, 1.6f, 1.6f);
            Lift(0);
        }

        IEnumerator DemoJump()
        {
            yield return Swipe(From(0), To(0), 0);
            yield return WaitU(1.0f);
            yield return Swipe(From(1), To(1), 1);
        }

        IEnumerator DemoTapMan(int who)
        {
            yield return Tap(ManPx(Man(who)), 0);
        }

        /// <summary>CROSSFIRE: both demo fingers at once, one each side of the screen, each on the pad its step
        /// lights (`near` on his side, `far` behind the hero).</summary>
        IEnumerator DemoPair()
        {
            demoStep = 0;
            var st = StepOf(0);
            int side = Side();
            var near = PadPos(side, st == null || st.near != Pad.Low);
            var far = PadPos(-side, st == null || st.far != Pad.Low);
            StartCoroutine(Glide(1, far));
            yield return Glide(0, near);
            yield return WaitU(0.25f);
            SetF(0, near, true); SetF(1, far, true);                 // together
            yield return WaitU(0.08f);
            SetF(0, near, false); SetF(1, far, false);
            Ripple(0, near); Ripple(1, far);
            yield return WaitU(0.8f);
        }

        IEnumerator DemoTaps(bool high, int n, float every)
        {
            for (int k = 0; k < n; k++) { yield return Tap(From(0), 0, 0, k == 0 ? 0.14f : 0.02f); yield return WaitU(every); }
        }

        /// <summary>A string, in rhythm: each tap on its own pad.</summary>
        IEnumerator DemoString(string s)
        {
            for (int k = 0; k < s.Length; k++) { yield return Tap(From(k), k, 0, k == 0 ? 0.14f : 0.02f); yield return WaitU(0.28f); }
        }

        IEnumerator DemoGuard()
        {
            var a = Man(0);
            float t = 0f;
            while (t < 3f && (a == null || a.Read != Opening.GuardHigh)) { if (a != null) a.ForceGuard(1, 2f); t += UDt; yield return null; }
            yield return WaitU(0.3f);
            yield return Tap(From(0), 0);
        }

        IEnumerator DemoParry()
        {
            demoStep = 0;
            yield return Glide(0, From(0));
            float t = 0f;
            while (t < 6f && !Swinging()) { t += UDt; yield return null; }
            yield return Tap(From(0), 0, 0, 0.02f);
            yield return WaitU(0.8f);
        }

        /// <summary>He swings: the finger presses and holds on him (the catch), then flicks down (the arm bar).</summary>
        IEnumerator DemoArmBreaker()
        {
            demoStep = 0;
            yield return Glide(0, From(0) + new Vector2(W * 0.04f, H * 0.04f));
            float t = 0f;
            while (t < 6f && !Swinging()) { t += UDt; yield return null; }
            var at = From(0);
            SetF(0, at, true);
            for (float k = 0f; k < 0.24f; k += UDt) { SetF(0, at, true); yield return null; }
            SetF(0, at, false);
            Ripple(0, at);
            yield return WaitU(0.45f);
            // the flick: fast, so it's a swipe, not a crouch
            yield return Swipe(From(1), To(1), 1, 0.12f);
            yield return WaitU(1.4f);
        }

        /// <summary>He swings: the finger swipes at him (under his arm, out behind him), then swipes up (the suplex).</summary>
        IEnumerator DemoTakeBack()
        {
            demoStep = 0;
            yield return Glide(0, From(0));
            float t = 0f;
            while (t < 6f && !Swinging()) { t += UDt; yield return null; }
            yield return Swipe(From(0), To(0), 0, 0.16f, 0, true);
            yield return WaitU(0.55f);
            yield return Swipe(From(1), To(1), 1, 0.2f);
            yield return WaitU(1.8f);
        }

        IEnumerator DemoGrab(bool throwHim)
        {
            yield return Swipe(From(0), To(0), 0);
            if (!throwHim) { yield return WaitU(0.8f); yield break; }
            yield return WaitU(0.5f);
            yield return Tap(From(1), 1);
            yield return WaitU(0.55f);
            yield return Swipe(From(2), To(2), 2);
            yield return WaitU(1.0f);
        }

        /// <summary>A swipe at the man from beside the hero: flat (the spear) or up and across (the head scissors).</summary>
        IEnumerator DemoSwipeAt(bool up)
        {
            yield return Swipe(From(0), To(0), 0);
            yield return WaitU(1.6f);
        }

        IEnumerator DemoRush()
        {
            yield return Swipe(From(0), To(0), 0);
            yield return WaitU(1.4f);
        }

        /// <summary>The running attacks: a tap, then the press held (he runs at him); at the distance the finger slides
        /// its way, still pressed (fast: 7% of the height well inside a quarter of a second, GestureInput.RunSlide),
        /// then lifts.</summary>
        IEnumerator DemoRunning(float within)
        {
            var a = Man(0);
            var hp = From(0);
            demoStep = 0;
            yield return Tap(hp, 0, 0, 0.14f);
            float t = 0f;
            while (t < 3f && (t < 0.5f || Gap(a) > within))
            {
                SetF(0, hp, true);
                t += UDt;
                yield return null;
            }
            demoStep = 1;
            var from = From(1);
            var to = To(1);
            fTrail[0].Clear();
            fTrail[0].Add(from);
            for (float k = 0f; k < 1f; k += UDt / 0.12f)
            {
                float e = 1f - (1f - k) * (1f - k);
                SetF(0, Vector2.Lerp(from, to, e), true);
                fTrail[0].Add(fPos[0]);
                yield return null;
            }
            SetF(0, to, true);
            fTrail[0].Add(to);
            yield return WaitU(0.2f);
            Lift(0);
            Ripple(0, to);
            yield return WaitU(1.0f);
        }

        /// <summary>The roll: down, round the corner and away, never lifted (well inside GestureInput.CornerSeconds).</summary>
        IEnumerator DemoRoll()
        {
            Vector2 a = From(0), b = To(0), k = new Vector2(a.x, b.y);
            demoStep = 0;
            Hint(a, b);
            yield return Glide(0, a);
            yield return WaitU(0.35f);
            fTrail[0].Clear();
            SetF(0, a, true);
            fTrail[0].Add(a);
            yield return null;
            for (float t = 0f; t < 1f; t += UDt / 0.15f) { SetF(0, Vector2.Lerp(a, k, t), true); fTrail[0].Add(fPos[0]); yield return null; }
            for (float t = 0f; t < 1f; t += UDt / 0.17f) { SetF(0, Vector2.Lerp(k, b, t), true); fTrail[0].Add(fPos[0]); yield return null; }
            SetF(0, b, true);
            yield return null;
            Lift(0);
            HintOff();
            yield return WaitU(1.5f);
        }

        IEnumerator DemoSidestep()
        {
            var b = Man(0);
            demoStep = 0;
            yield return Glide(0, From(0));
            float t = 0f;
            while (t < 6f && (b == null || !b.Charging || Gap(b) > 4.3f)) { t += UDt; yield return null; }
            yield return Swipe(From(0), To(0), 0, 0.16f, 0, true);
            yield return WaitU(1.0f);
        }

        IEnumerator DemoTakedown()
        {
            var e = Man(2);
            // finger one: swipe down and keep holding (the crouch), then slide to creep
            var a = From(0);
            var b = To(0);
            demoStep = 0;
            yield return Glide(0, a);
            yield return WaitU(0.35f);
            fTrail[0].Clear();
            for (float k = 0f; k < 1f; k += UDt / 0.24f) { SetF(0, Vector2.Lerp(a, b, k), true); fTrail[0].Add(fPos[0]); yield return null; }
            for (float k = 0f; k < 0.35f; k += UDt) { SetF(0, b, true); yield return null; }
            demoStep = 1;
            var cr = To(1);
            for (float k = 0f; k < 1f; k += UDt / 0.2f) { SetF(0, Vector2.Lerp(b, cr, k), true); yield return null; }
            float t = 0f;
            while (t < 6f && e != null && (e.transform.position.x - hero.transform.position.x) > 0.85f) { SetF(0, cr, true); t += UDt; yield return null; }
            SetF(0, b, true);
            // finger two: the tap on his back, the crouch still held
            yield return Tap(ManPx(e), 2, 1);
            for (float k = 0f; k < 0.3f; k += UDt) { SetF(0, b, true); yield return null; }
            Lift(0);
            yield return WaitU(1.6f);
        }

        IEnumerator DemoBottle()
        {
            yield return Tap(From(0), 0);
            for (float t = 0f; t < 4f && hero.Carried == null; t += UDt) yield return null;
            yield return WaitU(0.6f);
            yield return Tap(ManPx(Man(0)), 1);
            yield return WaitU(1.0f);
        }

        // ================================================================ the flow

        void StartLesson(int i, bool one = false)
        {
            if (lessons == null || i < 0 || i >= lessons.Length) return;
            li = i;
            lreps = 0;
            practiseOne = one;
            lessonAt = Time.unscaledTime;
            lessonDoneAt = -9f;
            restageAt = -1f;
            demoTries = 0;
            Sound.Play(Sfx.Glint, 0.8f);
            StartDemo();
        }

        void StartDemo()
        {
            StopDemo();
            ts = TS.Demo;
            demoHit = false;
            demoStep = -1;
            ClearFreeze();
            StageDip();
            demoCo = StartCoroutine(RunDemo());
        }

        void StopDemo()
        {
            if (demoCo != null) { StopCoroutine(demoCo); demoCo = null; }
            for (int i = 0; i < 2; i++) { fDown[i] = false; fShow[i] = 0f; }
            if (GestureInput.Instance != null) GestureInput.Instance.CancelSim();
            hintOn = false;
            GestureInput.Demo = false;
        }

        IEnumerator RunDemo()
        {
            yield return new WaitUntil(() => dipDone);
            if (GestureInput.Instance != null) GestureInput.Instance.ReleaseReal();
            GestureInput.Demo = true;
            yield return WaitU(0.55f);
            yield return lessons[li].demo();
            for (int i = 0; i < 2; i++) Lift(i);
            yield return null;
            yield return WaitU(0.5f);
            fShow[0] = fShow[1] = 0f;
            demoStep = -1;
            yield return WaitU(0.5f);
            GestureInput.Demo = false;
            demoCo = null;
            // it didn't come off (a man moved): once more
            if (!demoHit && demoTries < 1) { demoTries++; StartDemo(); yield break; }
            BeginTry();
        }

        void BeginTry()
        {
            ts = TS.Try;
            tryAt = Time.unscaledTime;
            turnAt = Time.unscaledTime;
            lastMoveAt = Time.unscaledTime;
            guided = true;                      // the first rep: one control at a time, frozen when the next is due
            tryStep = 0;
            seqDoneAt = -1f;
            ClearFreeze();
            if (GestureInput.Instance != null) GestureInput.Instance.Flush();
            StageDip();
            // the turn is handed over: a beat you feel (the bars snap away, the stamp, a buzz)
            Sound.Play(Sfx.CineHit, 0.45f);
            Sound.Play(Sfx.Glint, 1f);
            Buzz();
        }

        // ---------------------------------------------------------------- YOUR TURN, step by step

        bool IsHeldStep(Step st) => st.g == Gest.Hold || st.g == Gest.CrouchHold || st.g == Gest.Creep || st.prop;

        bool HeldDone(Step st)
        {
            if (st.cond != null) return st.cond();
            if (st.g == Gest.Hold) return hero.RunningFast;
            if (st.g == Gest.CrouchHold) return hero.Crouching;
            return false;
        }

        /// <summary>Is this command the step's gesture?</summary>
        bool Matches(Step st, Command c)
        {
            int side = Side();
            bool strike = c == Command.StrikeLeft || c == Command.StrikeRight || c == Command.StrikeForward;
            bool kick = c == Command.KickLeft || c == Command.KickRight || c == Command.KickForward;
            switch (st.g)
            {
                case Gest.TapHigh: return strike || c == Command.Crossfire;      // (a CROSSFIRE lesson's step: both thumbs)
                case Gest.TapLow: return kick || c == Command.Crossfire;
                case Gest.TapMan:
                    {
                        var t = GestureInput.TappedEnemy;
                        bool fresh = Time.unscaledTime - GestureInput.TappedAt < 0.5f;
                        return (strike || kick) && fresh && t != null && (st.who < 0 || t == Man(st.who));
                    }
                case Gest.SwipeAt: return c == (side > 0 ? Command.DodgeRight : Command.DodgeLeft) || c == Command.DodgeForward;
                case Gest.SwipeAway: return c == (side > 0 ? Command.DodgeLeft : Command.DodgeRight);
                case Gest.SwipeUp: return c == Command.JumpKick;
                case Gest.SwipeUpAt: return c == (side > 0 ? Command.JumpRight : Command.JumpLeft);
                case Gest.HoldMan: return c == Command.HoldOn;
                case Gest.SlideUp: return c == Command.RunUp;                  // the running finger slid (GestureInput.RunSlide)
                case Gest.SlideAcross: return c == Command.RunAcross;
                case Gest.SlideDown: return c == Command.RunDown;
                case Gest.SwipeDown: return c == Command.ThrowWeapon || c == Command.DropDown;
                case Gest.Roll: return c == Command.RollLeft || c == Command.RollRight;        // (either way out)
                default: return WeaponMatches(st, c, side);
            }
        }

        void OnPushed(Command c)
        {
            if (!training || ts != TS.Try || frozen || !dipDone || lessonDoneAt > 0f) return;
            var st = StepOf(tryStep);
            if (st == null || IsHeldStep(st)) return;
            if (guided && st.timing) return;           // a timed step is taken in its frozen moment
            if (Matches(st, c)) StepDone(st);
        }

        void StepDone(Step st)
        {
            stepDoneAt = Time.unscaledTime;
            okSwipe = st.g == Gest.SwipeAt || st.g == Gest.SwipeAway || st.g == Gest.SwipeUp || st.g == Gest.SwipeUpAt || TrainingLayout.IsSlide(st.g);
            if (okSwipe) { okFrom = From(tryStep); okTo = To(tryStep); tOkAt = Time.unscaledTime; }
            tryStep++;
            stepAt = Time.unscaledTime;
            lastMoveAt = Time.unscaledTime;
            Sound.Play(Sfx.Glint, 0.7f);
        }

        void Freeze()
        {
            frozen = true;
            frozenAt = Time.unscaledTime;
            GestureInput.Captured = Command.None;
            GestureInput.Capture = true;
            if (TimeController.Instance != null) TimeController.Instance.CineScale = 0.005f;
            Sound.Play(Sfx.SlowmoIn, 0.6f);
            Buzz();
        }

        /// <summary>The frozen gesture was right: time resumes and the gesture goes in, as if made now.</summary>
        void Unfreeze(Command c)
        {
            ClearFreeze();
            if (GestureInput.Instance != null) GestureInput.Instance.Inject(c);
            Sound.Play(Sfx.SlowmoOut, 0.5f);
        }

        void ClearFreeze()
        {
            if (frozen && TimeController.Instance != null) TimeController.Instance.CineScale = 1f;
            frozen = false;
            GestureInput.Capture = false;
            GestureInput.Captured = Command.None;
        }

        void UpdateTry(float now)
        {
            if (ts != TS.Try || !dipDone || lessonDoneAt > 0f || restageAt > 0f) { if (frozen) ClearFreeze(); return; }
            var L = lessons[li];
            var st = StepOf(tryStep);
            if (st == null)
            {
                // every control made, and the move didn't come off (he was out of reach, a step mistimed): again
                if (seqDoneAt < 0f) seqDoneAt = now;
                else if (now - seqDoneAt > 3.2f) { seqDoneAt = -1f; Sound.Play(Sfx.Whoosh, 0.5f); StageDip(); }
                return;
            }
            if (IsHeldStep(st)) { if (HeldDone(st)) StepDone(st); return; }
            if (frozen)
            {
                var c = GestureInput.Captured;
                if (c == Command.None) return;
                GestureInput.Captured = Command.None;
                if (Matches(st, c)) { StepDone(st); Unfreeze(c); }
                else { tWrongAt = now; Buzz(); Sound.Play(Sfx.PhoneClick, 0.6f); }
                return;
            }
            if (guided && st.due != null && st.due(now - stepAt)) Freeze();
        }

        void StageDip()
        {
            ClearFreeze();
            if (ts == TS.Try) { tryStep = ResetStep(); seqDoneAt = -1f; }
            var L = lessons[li];
            Dip(() => { ArmFor(L); L.stage(); }, L.cast);
        }

        int ResetStep() => lessons[li].stepPerRep ? Mathf.Min(lreps, lessons[li].steps.Length - 1) : 0;

        void Dip(Action then, int[] cast = null)
        {
            dipCast = cast;
            dipAt = Time.unscaledTime;
            dipSince = 0f;
            dipThen = then;
            dipDone = false;
        }

        void UpdateDip()
        {
            if (dipDone) return;
            dipSince += UDt;
            bool busy = !hero.Free;
            foreach (var e in men) if (e != null && e.Held) busy = true;
            if (dipSince >= 0.22f && (!busy || dipSince > 2.5f))
            {
                hero.CineLock();
                if (dipCast != null) Only(dipCast);
                hero.DropCarried();
                foreach (var tp in Throwable.All.ToArray()) if (tp != null && tp.Lying) Destroy(tp.gameObject);
                foreach (var e in men) if (e != null) { e.HealFull(); e.DropProp(); }
                hero.HealFull();
                dipThen?.Invoke();
                dipDone = true;
                stepAt = Time.unscaledTime;
                dipAt = Time.unscaledTime;
                Sound.Play(Sfx.Whoosh, 0.4f);
            }
        }

        void Rep()
        {
            lreps++;
            repAt = Time.unscaledTime;
            lastMoveAt = Time.unscaledTime;
            chargeMissAt = -1f;
            var L = lessons[li];
            ClearFreeze();
            guided = false;                     // later reps: on your own, no freezes (the real timing)
            tryStep = ResetStep();
            stepAt = Time.unscaledTime;
            seqDoneAt = -1f;
            if (lreps >= L.reps)
            {
                lessonDoneAt = Time.unscaledTime;
                restageAt = -1f;
                MarkLearned(li);
                Sound.Play(Sfx.RankUp, 0.9f);
            }
            else
            {
                Sound.Play(Sfx.Glint, 1f);
                if (L.restage) restageAt = Time.unscaledTime + 1.1f;
            }
        }

        void MarkLearned(int i)
        {
            if (learned[i]) return;
            learned[i] = true;
            int mask = 0, mask2 = 0;
            for (int k = 0; k < learned.Length && k < 62; k++) if (learned[k]) { if (k < 31) mask |= 1 << k; else mask2 |= 1 << (k - 31); }
            PlayerPrefs.SetInt(PrefMask, mask);
            PlayerPrefs.SetInt(PrefMask2, mask2);
            PlayerPrefs.Save();
        }

        void NextLesson()
        {
            if (practiseOne) { EnterFreePlay(false); return; }
            int n = li + 1;
            if (n >= lessons.Length) { EnterFreePlay(true); return; }
            StartLesson(n);
        }

        void EnterFreePlay(bool graduated)
        {
            StopDemo();
            ClearFreeze();
            ts = TS.Free;
            practiseOne = false;
            li = -1;
            lessonAt = Time.unscaledTime;
            PlayerPrefs.SetInt(PrefSeen, 1);
            PlayerPrefs.Save();
            hero.TrainWith(trainWeapon);                    // what free play has in his hands (TrainingWeapons)
            SetFencer(false);
            Dip(() => { HeroAt(0f); Mark(0, 2.6f, false, true); Mark(1, -2.8f, false, true); Mark(2, 4.6f, false, true); Bottle(-4f); }, All3);
            if (graduated)
            {
                Sound.Play(Sfx.WaveClear, 0.9f);
                if (WaveDirector.Instance != null) WaveDirector.Instance.ShowBanner("EVERY MOVE. NOW PLAY", 2f);
                Say("THUG", "He's fighting like... like one of us. Get him!", 2f);
            }
        }

        // ================================================================ what he did

        void TrainDid(string what)
        {
            if (!training) return;
            if (what == "dodge")
                foreach (var e in men)
                    if (e != null && e.Alive && (e.Telegraphing || e.Engaged) && Mathf.Abs(e.transform.position.x - hero.transform.position.x) < 2.6f) slipAt = Time.unscaledTime;
            Fire('d', what, null, false);
        }

        void TrainLanded(string clip, string label, bool low)
        {
            if (!training) return;
            lastMoveAt = Time.unscaledTime;
            if (Time.unscaledTime - slipAt < 1.8f) { slipAt = -9f; Fire('t', "slip", null, false); }
            Fire('l', clip, label, low);
        }

        void TrainStyled(string label)
        {
            if (!training) return;
            if (label != null && (label.Contains("OVERREACH") || label.Contains("SLIPPED"))) slipAt = Time.unscaledTime;
            Fire('s', label, label, false);
        }

        void Fire(char k, string a, string label, bool low)
        {
            if (lessons == null) return;
            if (ts == TS.Free)
            {
                for (int i = 0; i < lessons.Length; i++)
                    if (lessons[i].match(k, a, label, low))
                    {
                        if (!learned[i]) Sound.Play(Sfx.Glint, 0.9f);
                        MarkLearned(i);
                        flashRow = i;
                        flashRowAt = Time.unscaledTime;
                    }
                return;
            }
            if (li < 0 || li >= lessons.Length || !dipDone) return;
            if (!lessons[li].match(k, a, label, low)) return;
            if (ts == TS.Demo) { demoHit = true; return; }
            if (ts == TS.Try && lessonDoneAt < 0f) Rep();
        }

        // ================================================================ every frame

        void UpdateTraining()
        {
            if (!training) return;
            if (TimeController.Paused)
            {
                // paused: every timer of the ground is pushed on by the pause, so nothing moves on under it
                float d = Time.unscaledDeltaTime;
                groundAt += d; lessonAt += d; tryAt += d; lastMoveAt += d;
                if (lessonDoneAt > 0f) lessonDoneAt += d;
                if (restageAt > 0f) restageAt += d;
                if (unawareLostAt > 0f) unawareLostAt += d;
                return;
            }
            float now = Time.unscaledTime;
            UpdateDip();
            if (ts == TS.Title && now - groundAt > 3.2f) StartLesson(0);
            if (ts == TS.Try && lessonDoneAt > 0f && now - lessonDoneAt > 1.5f) { lessonDoneAt = -9f; NextLesson(); }
            if (ts == TS.Try && restageAt > 0f && now > restageAt) { restageAt = -1f; StageDip(); }

            // sparring: nobody stays hurt for long, nobody dies
            foreach (var e in men)
                if (e != null && e.Alive && !e.Held && e.HealthFraction < 0.999f) e.HealFull();
            if (hero.Free && hero.Health < hero.maxHealth) hero.HealFull();

            // moves read off his body
            if (hero.RunningFast) runFor += Time.deltaTime; else runFor = 0f;
            if (runFor > 0.35f) { runFor = -99f; Fire('t', "run", null, false); }
            bool air = !hero.Grounded && !hero.OnLedge;
            if (air && !wasAir) Fire('t', "jump", null, false);
            wasAir = air;
            if (GestureInput.TappedAt > lastTapAt) { lastTapAt = GestureInput.TappedAt; if (GestureInput.TappedEnemy != null) Fire('t', "lock", null, false); }

            // the demo fingers' drawn alpha; the cinema bars of WATCH
            for (int i = 0; i < 2; i++) fShowNow[i] = Mathf.MoveTowards(fShowNow[i], fShow[i], Time.unscaledDeltaTime * 5f);
            watchK = Mathf.MoveTowards(watchK, ts == TS.Demo ? 1f : 0f, Time.unscaledDeltaTime * (ts == TS.Demo ? 3f : 7f));
            UpdateTry(now);

            // the lessons' own staging, kept up
            var L = (ts == TS.Demo || ts == TS.Try) && li >= 0 ? lessons[li] : null;
            if (L != null && dipDone && lessonDoneAt < 0f)
            {
                if (L.guard >= 0) { var a = Man(0); if (a != null && a.Alive) a.ForceGuard(L.guard, 1.5f); }
                if (L.title == "SIDESTEP THE BULL")
                {
                    var b = Man(0);
                    // a charge that ended without the sidestep (he was hit, or jumped it): back on the marks
                    if (b != null && wasCharging && !b.Charging && ts == TS.Try) chargeMissAt = now + 1.0f;
                    wasCharging = b != null && b.Charging;
                    if (chargeMissAt > 0f && now > chargeMissAt) { chargeMissAt = -1f; if (lessonDoneAt < 0f && restageAt < 0f) StageDip(); }
                    if (b != null && b.Alive && !b.Charging && !b.IsDown && Time.time > chargeAt)
                    {
                        float gap = Gap(b);
                        if (gap > 3f && gap < 9f) b.ChargeAt();
                        chargeAt = Time.time + 3.6f;
                    }
                }
                if (L.title == "SILENT TAKEDOWN" && ts == TS.Try)
                {
                    var c = Man(2);
                    if (c != null && !c.Unaware && !c.Held)
                    {
                        if (unawareLostAt < 0f) { unawareLostAt = now; Say("THUG", "Hey! I can hear you!", 1.2f); }
                        else if (now - unawareLostAt > 1.6f) StageDip();
                    }
                }
                if (L.title == "THROW A BOTTLE" && ts == TS.Try && now > bottleCheckAt)
                {
                    bottleCheckAt = now + 1.5f;
                    if (hero.Carried == null && Throwable.Near(hero.transform.position, 30f) == null) Bottle(-2f);
                }
            }
            if (ts == TS.Free && now > bottleCheckAt)
            {
                bottleCheckAt = now + 4f;
                if (hero.Carried == null && Throwable.Near(new Vector3(trainCx, home.y, 0f), 30f) == null) Bottle(UnityEngine.Random.value < 0.5f ? -4f : 4f);
            }
        }

        // ================================================================ the picture

        /// <summary>Text measured with the game's own faces (for TrainingLayout).</summary>
        sealed class GuiMeasure : TrainingLayout.IMeasure
        {
            readonly GUIStyle d, b;
            readonly GUIContent gc = new GUIContent();
            public GuiMeasure(Font display, Font body) { d = new GUIStyle { font = display }; b = new GUIStyle { font = body }; }
            public float Width(string text, bool display, int size)
            {
                var st = display ? d : b; st.fontSize = size; st.wordWrap = false; gc.text = text;
                return st.CalcSize(gc).x;
            }
            public float Height(string text, bool display, int size, float width)
            {
                var st = display ? d : b; st.fontSize = size; st.wordWrap = true; gc.text = text;
                return st.CalcHeight(gc, width);
            }
        }

        GuiMeasure measure;
        TrainingLayout.StepInfo[] infoCache;
        int infoFor = -1;

        TrainingLayout.StepInfo[] Infos()
        {
            if (infoFor != li || infoCache == null)
            {
                infoFor = li;
                var st = lessons[li].steps;
                infoCache = new TrainingLayout.StepInfo[st.Length];
                for (int i = 0; i < st.Length; i++) infoCache[i] = st[i].Info;
            }
            return infoCache;
        }

        void TrainingStyles()
        {
            if (tTitle != null) return;
            tTag = new GUIStyle(cap) { fontSize = 15, alignment = TextAnchor.MiddleLeft };
            tTitle = new GUIStyle(big) { fontSize = 34, alignment = TextAnchor.MiddleCenter };
            tCap = new GUIStyle(cap) { fontSize = 17, alignment = TextAnchor.UpperCenter, wordWrap = true };
            tKick = new GUIStyle(cap) { fontSize = TrainingLayout.KickerSize, alignment = TextAnchor.MiddleCenter };
            tStep = new GUIStyle(cap) { fontSize = TrainingLayout.CapMax, alignment = TextAnchor.UpperCenter, wordWrap = true };
            tPill = new GUIStyle(big) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
            tBtn = new GUIStyle(btn) { fontSize = 16 };
            tRow = new GUIStyle(cap) { fontSize = 15, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip };
            tBig = new GUIStyle(big) { fontSize = 64, alignment = TextAnchor.MiddleCenter };
            measure = new GuiMeasure(big.font, cap.font);
        }

        bool TrainButton(Rect r, string label, bool strong = false, float pulse = 0f)
        {
            float p = pulse > 0f ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f) : 0f;
            Fill(r, strong ? new Color(0.62f, 0.05f, 0.06f, 0.92f) : new Color(0.5f * p, 0.02f * p, 0.02f * p, 0.62f + 0.2f * p));
            Fill(new Rect(r.x, r.y, r.width, 1), new Color(1f, 1f, 1f, strong ? 0.6f : 0.35f + 0.4f * p));
            Fill(new Rect(r.x, r.yMax - 1, r.width, 1), new Color(1f, 1f, 1f, strong ? 0.6f : 0.35f + 0.4f * p));
            tBtn.normal.textColor = Color.white;
            if (Event.current.type == EventType.Repaint) GestureInput.BlockGui(r, scale);
            return GUI.Button(r, label, tBtn);
        }

        Vector2 Gui(Vector2 px) => new Vector2(px.x / UiScale, (Screen.height - px.y) / UiScale);

        /// <summary>A bar from a to b (GUI units). RotateAroundPivot takes its pivot in screen pixels, so the pivot
        /// is put through GUI.matrix first: given in GUI units (as it was), every line but a flat one going right was
        /// drawn rotated about the wrong point, thrown across the screen (the white bars under the lesson's title).</summary>
        void Line(Vector2 a, Vector2 b, float th, Color c)
        {
            var d = b - a;
            float len = d.magnitude;
            if (len < 0.5f) return;
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, (Vector2)m.MultiplyPoint3x4(a));
            Fill(new Rect(a.x, a.y - th * 0.5f, len, th), c);
            GUI.matrix = m;
        }

        /// <summary>Scale about a point given in GUI units (ScaleAroundPivot, like RotateAroundPivot, wants pixels).</summary>
        static void ScaleAbout(float s, Vector2 c) => GUIUtility.ScaleAroundPivot(new Vector2(s, s), (Vector2)GUI.matrix.MultiplyPoint3x4(c));

        void Arrow(Vector2 a, Vector2 b, float th, Color c)
        {
            var d = (b - a).normalized;
            float hs = th * 3.2f;
            // the shaft stops inside the head, short of its inner point, so the two never lie over each other
            Line(a, b - d * hs * 0.55f, th, c);
            Chevron(b, d, hs, hs * 0.8f, th, c);
        }

        readonly Dictionary<int, Texture2D> chevTex = new Dictionary<int, Texture2D>();
        readonly Dictionary<int, Rect> chevBox = new Dictionary<int, Rect>();

        /// <summary>An arrowhead: one shape, its arms mitred at the point (two bars crossing at the tip showed the seam
        /// and the doubled alpha). `tip` is its outer point, `u` the way it points, `len` from the barbs to the tip,
        /// `half` half its width across the barbs, `th` its stroke (GUI units).</summary>
        void Chevron(Vector2 tip, Vector2 u, float len, float half, float th, Color c)
        {
            if (len < 1f || u.sqrMagnitude < 1e-6f) return;
            int kh = Mathf.Clamp(Mathf.RoundToInt(half / len * 20f), 2, 60), kt = Mathf.Clamp(Mathf.RoundToInt(th / len * 40f), 1, 40);
            int key = kh * 100 + kt;
            if (!chevTex.TryGetValue(key, out var tex)) { tex = ChevronTexture(kh / 20f, kt / 40f, out var box); chevTex[key] = tex; chevBox[key] = box; }
            var bx = chevBox[key];
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(u.y, u.x) * Mathf.Rad2Deg, (Vector2)m.MultiplyPoint3x4(tip));
            var o = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(tip.x + (bx.x - 1f) * len, tip.y + bx.y * len, bx.width * len, bx.height * len), tex);
            GUI.color = o;
            GUI.matrix = m;
        }

        /// <summary>A white mitred chevron pointing +x, in units of its length (barbs at x 0, outer point at x 1, half width
        /// `h`, stroke `t`), antialiased by 4x4 supersampling; `box` its extent in those units.</summary>
        static Texture2D ChevronTexture(float h, float t, out Rect box)
        {
            var a = new Vector2(1f, 0f);
            var b1 = new Vector2(0f, h); var b2 = new Vector2(0f, -h);
            Vector2 N(Vector2 p, Vector2 q) { var d = (q - p).normalized; return new Vector2(-d.y, d.x); }
            // the stroke centred on b1-a-b2, offset half its width each way, the offsets meeting in mitres at the point
            var n1 = N(b1, a); var n2 = N(a, b2);
            Vector2 Meet(Vector2 p1, Vector2 d1, Vector2 p2, Vector2 d2)
            {
                float den = d1.x * d2.y - d1.y * d2.x;
                if (Mathf.Abs(den) < 1e-6f) return p1;
                float s0 = ((p2.x - p1.x) * d2.y - (p2.y - p1.y) * d2.x) / den;
                return p1 + d1 * s0;
            }
            var d1v = (a - b1).normalized; var d2v = (b2 - a).normalized;
            var outA = Meet(b1 + n1 * t * 0.5f, d1v, a + n2 * t * 0.5f, d2v);
            var inA = Meet(b1 - n1 * t * 0.5f, d1v, a - n2 * t * 0.5f, d2v);
            if (outA.x < inA.x) { var sw = outA; outA = inA; inA = sw; n1 = -n1; n2 = -n2; }
            var poly = new[] { b1 + n1 * t * 0.5f, outA, b2 + n2 * t * 0.5f, b2 - n2 * t * 0.5f, inA, b1 - n1 * t * 0.5f };
            // its outer point on x = 1 (where the arrow's tip is)
            float shift = 1f - outA.x;
            for (int i = 0; i < poly.Length; i++) poly[i].x += shift;
            float x0 = float.MaxValue, x1 = float.MinValue, y1 = 0f;
            foreach (var p in poly) { x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, Mathf.Abs(p.y)); }
            const float pad = 0.04f, ppu = 128f;
            box = Rect.MinMaxRect(x0 - pad, -y1 - pad, x1 + pad, y1 + pad);
            int W = Mathf.Max(8, Mathf.CeilToInt(box.width * ppu)), Hh = Mathf.Max(8, Mathf.CeilToInt(box.height * ppu));
            var tex = new Texture2D(W, Hh, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[W * Hh];
            for (int y = 0; y < Hh; y++)
                for (int x = 0; x < W; x++)
                {
                    int hit = 0;
                    for (int sy = 0; sy < 4; sy++)
                        for (int sx = 0; sx < 4; sx++)
                        {
                            var q = new Vector2(box.xMin + (x + (sx + 0.5f) / 4f) / ppu, box.yMin + (y + (sy + 0.5f) / 4f) / ppu);
                            bool inside = false;
                            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                                if ((poly[i].y > q.y) != (poly[j].y > q.y) && q.x < (poly[j].x - poly[i].x) * (q.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) inside = !inside;
                            if (inside) hit++;
                        }
                    px[y * W + x] = new Color32(255, 255, 255, (byte)(hit * 255 / 16));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        /// <summary>A step as a little landscape phone screen: where the thumb goes, and how (mirrored when the man
        /// is on the left). A tap shows a dot on each half a thumb taps (CROSSFIRE: both); a tap with the other thumb
        /// while the run is held shows the held thumb too.</summary>
        void StepIcon(Rect r, Step s, Step prev, float a, bool lit)
        {
            var edge = new Color(1f, 1f, 1f, (lit ? 0.95f : 0.45f) * a);
            var ink = lit ? new Color(1f, 1f, 1f, a) : new Color(1f, 1f, 1f, 0.55f * a);
            var red = new Color(0.9f, 0.12f, 0.1f, a);
            Fill(r, new Color(0f, 0f, 0f, 0.55f * a));
            Fill(new Rect(r.x, r.y, r.width, 2), edge); Fill(new Rect(r.x, r.yMax - 2, r.width, 2), edge);
            Fill(new Rect(r.x, r.y, 2, r.height), edge); Fill(new Rect(r.xMax - 2, r.y, 2, r.height), edge);
            float k = r.height / 58f;                                       // (drawn for 96 x 58; smaller on a narrow screen)
            float midY = r.y + r.height * 0.5f;
            var h0 = new Vector2(r.center.x, r.y + r.height * 0.62f);
            // the hero: a tiny figure in the middle
            Fill(new Rect(h0.x - 2, h0.y - 12 * k, 4, 16 * k), new Color(1f, 1f, 1f, 0.35f * a));
            Fill(new Rect(h0.x - 4 * k, h0.y - 19 * k, 8 * k, 8 * k), new Color(1f, 1f, 1f, 0.35f * a));
            int sd = Side();
            float X(float fx) => r.x + r.width * (sd > 0 ? fx : 1f - fx);
            float rx = X(0.78f), lx = X(0.22f), m8 = 8f * k, m10 = 10f * k;
            float hy = r.y + r.height * 0.28f, ly = r.y + r.height * 0.76f;
            if (s.Taps)
            {
                var faint = new Color(1f, 1f, 1f, 0.3f * a);
                if (s.near != Pad.None) { Fill(new Rect(Mathf.Min(X(0.5f), X(1f)) + 2f, midY, r.width * 0.5f - 4f, 1), faint); Dot(new Vector2(rx, s.near == Pad.High ? hy : ly), red); }
                if (s.far != Pad.None) { Fill(new Rect(Mathf.Min(X(0f), X(0.5f)) + 2f, midY, r.width * 0.5f - 4f, 1), faint); Dot(new Vector2(lx, s.far == Pad.High ? hy : ly), red); }
                if (s.near == Pad.None && prev != null && prev.g == Gest.Hold) HoldMark(new Vector2(rx, midY), a * 0.7f, red);   // the run's thumb, still down
                return;
            }
            switch (s.g)
            {
                case Gest.TapMan:
                    Fill(new Rect(rx - 2, r.y + r.height * 0.3f, 4, r.height * 0.45f), new Color(0.9f, 0.3f, 0.3f, 0.7f * a));
                    Dot(new Vector2(rx, r.y + r.height * 0.42f), red); break;
                case Gest.SwipeAt: Arrow(new Vector2(X(0.56f), midY), new Vector2(X(0.9f), midY), 3f, ink); break;
                case Gest.SwipeAway: Arrow(new Vector2(X(0.44f), midY), new Vector2(X(0.1f), midY), 3f, ink); break;
                case Gest.SwipeUp: Arrow(new Vector2(X(0.68f), r.yMax - m8), new Vector2(X(0.68f), r.y + m8), 3f, ink); break;
                case Gest.SwipeUpAt: Arrow(new Vector2(X(0.6f), r.yMax - m8), new Vector2(X(0.9f), r.y + m8), 3f, ink); break;
                case Gest.Hold: HoldMark(new Vector2(rx, midY), a, red); break;
                case Gest.CrouchHold:
                    Arrow(new Vector2(rx, r.y + m8), new Vector2(rx, r.yMax - 14 * k), 3f, ink);
                    Dot(new Vector2(rx, r.yMax - 12 * k), red); break;
                case Gest.Creep:
                    Arrow(new Vector2(rx - 14 * k * sd, r.yMax - 12 * k), new Vector2(rx + 6 * k * sd, r.yMax - 12 * k), 3f, ink);
                    Dot(new Vector2(rx - 14 * k * sd, r.yMax - 12 * k), red); break;
                case Gest.HoldMan:
                    Fill(new Rect(rx - 2, r.y + r.height * 0.3f, 4, r.height * 0.45f), new Color(0.9f, 0.3f, 0.3f, 0.7f * a));
                    HoldMark(new Vector2(rx, r.y + r.height * 0.42f), a, red); break;
                case Gest.SwipeDown: Arrow(new Vector2(rx, r.y + m8), new Vector2(rx, r.yMax - m8), 3f, ink); break;
                case Gest.Roll:
                    Line(new Vector2(X(0.62f), r.y + m8), new Vector2(X(0.62f), r.yMax - m10), 3f, ink);
                    Arrow(new Vector2(X(0.62f), r.yMax - m10), new Vector2(X(0.93f), r.yMax - m10), 3f, ink); break;
                case Gest.SlideUp: case Gest.SlideAcross: case Gest.SlideDown:
                    {
                        // the held thumb, and the way it slides without lifting
                        var p = new Vector2(s.g == Gest.SlideAcross ? X(0.62f) : rx, s.g == Gest.SlideUp ? r.yMax - 12 * k : s.g == Gest.SlideDown ? r.y + 12 * k : midY);
                        var to = s.g == Gest.SlideUp ? new Vector2(p.x, r.y + m8) : s.g == Gest.SlideDown ? new Vector2(p.x, r.yMax - m8) : new Vector2(X(0.93f), midY);
                        Arrow(p, to, 3f, ink);
                        HoldMark(p, a, red);
                        break;
                    }
                case Gest.CutAt: Arrow(new Vector2(X(0.56f), midY - 6 * k), new Vector2(X(0.9f), midY - 6 * k), 3f, ink); break;
                case Gest.CutAway: Arrow(new Vector2(X(0.9f), midY - 6 * k), new Vector2(X(0.44f), midY - 6 * k), 3f, ink); break;
                case Gest.CutDown: Arrow(new Vector2(rx, r.y + m8), new Vector2(rx, r.yMax - m8), 3f, ink); break;
                case Gest.CutUp: Arrow(new Vector2(rx, r.yMax - m8), new Vector2(rx, r.y + m8), 3f, ink); break;
                case Gest.CutAtDown: Arrow(new Vector2(X(0.54f), r.y + m8), new Vector2(X(0.9f), r.yMax - m10), 3f, ink); break;
                case Gest.CutLow:
                    Fill(new Rect(r.x + 2, midY, r.width - 4, 1), new Color(1f, 1f, 1f, 0.3f * a));
                    Arrow(new Vector2(X(0.56f), r.yMax - m10), new Vector2(X(0.9f), r.yMax - m10), 3f, ink); break;
                case Gest.CutLine:
                    Fill(new Rect(Mathf.Min(X(0.54f), X(0.94f)), midY - 1, r.width * 0.4f, 3), new Color(0.9f, 0.12f, 0.1f, 0.8f * a));
                    Arrow(new Vector2(X(0.56f), midY + m8), new Vector2(X(0.9f), midY + m8), 3f, ink); break;
                case Gest.HoldSelf: HoldMark(h0 + new Vector2(0f, -m8), a, red); break;
                case Gest.DrawOut: Arrow(h0 + new Vector2(0f, -m8), new Vector2(X(0.9f), h0.y - m8), 3f, ink); Dot(h0 + new Vector2(0f, -m8), red); break;
            }
        }

        /// <summary>A held press in a step icon: a dot with a ring breathing out of it.</summary>
        void HoldMark(Vector2 p, float a, Color red)
        {
            var o = GUI.color;
            float k = Mathf.Repeat(Time.unscaledTime, 1f);
            GUI.color = new Color(1f, 1f, 1f, 0.6f * a * (1f - k));
            float rr = 8f + 10f * k;
            GUI.DrawTexture(new Rect(p.x - rr, p.y - rr, rr * 2f, rr * 2f), ring);
            GUI.color = o;
            Dot(p, red);
        }

        void Dot(Vector2 p, Color c)
        {
            var o = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(p.x - 7, p.y - 7, 14, 14), circle);
            GUI.color = o;
        }

        /// <summary>The streak behind a swiping finger: thick at the finger, thinning and fading back to where it began.</summary>
        void Streak(List<Vector2> pts, float a)
        {
            int n = pts.Count;
            if (n < 2) return;
            for (int k = 1; k < n; k++)
            {
                float f = (float)k / (n - 1);
                var p0 = Gui(pts[k - 1]);
                var p1 = Gui(pts[k]);
                Line(p0, p1, 4f + 18f * f, new Color(1f, 1f, 1f, 0.12f + 0.4f * f * a));
                Line(p0, p1, 2f + 6f * f, new Color(0.9f, 0.12f, 0.1f, (0.2f + 0.7f * f) * a));
            }
        }

        /// <summary>The finger: lifted (a soft disc), or pressing (solid, with a trail on a swipe).</summary>
        void DrawFinger(Vector2 px, bool down, float a, List<Vector2> trail, float ghost)
        {
            if (a <= 0.01f) return;
            var p = Gui(px);
            var o = GUI.color;
            if (down && trail != null)
                for (int i = 0; i < trail.Count; i++)
                {
                    var q = Gui(trail[i]);
                    float k = (i + 1f) / trail.Count;
                    Fill(new Rect(q.x - 4, q.y - 4, 8, 8), new Color(1f, 1f, 1f, 0.45f * a * k * ghost));
                }
            float s = down ? 1f : 1.18f;
            GUI.color = new Color(0f, 0f, 0f, 0.35f * a * ghost);
            GUI.DrawTexture(new Rect(p.x - 26 * s + 3, p.y - 26 * s + 4, 52 * s, 52 * s), disc);
            GUI.color = new Color(1f, 1f, 1f, (down ? 0.95f : 0.6f) * a * ghost);
            GUI.DrawTexture(new Rect(p.x - 24 * s, p.y - 24 * s, 48 * s, 48 * s), disc);
            GUI.color = new Color(0.85f, 0.08f, 0.08f, (down ? 1f : 0.5f) * a * ghost);
            GUI.DrawTexture(new Rect(p.x - 10, p.y - 10, 20, 20), circle);
            GUI.color = o;
        }

        void TrainingGUI(float w, float h)
        {
            trainQuiet = false;
            if (!training) return;
            TrainingStyles();
            float now = Time.unscaledTime;
            var o = GUI.color;
            var v = TView;
            trainBand = TrainingLayout.Band(v);

            // the dip between marks
            if (!dipDone || now - dipAt < 0.35f)
            {
                float a = !dipDone ? Mathf.Clamp01(dipSince / 0.22f) : 1f - (now - dipAt) / 0.35f;
                Fill(new Rect(0, 0, w, h), new Color(0.01f, 0.01f, 0.015f, 0.92f * a));
            }

            if (ts == TS.Title)
            {
                float ta = now - groundAt;
                float a = Mathf.Min(Ease(0f, 0.4f, ta), 1f - Ease(2.6f, 3.2f, ta));
                tBig.fontSize = 64;
                tBig.normal.textColor = new Color(1f, 1f, 1f, 0.92f * a);
                GUI.Label(new Rect(0, h * 0.22f, w, 90), Spaced("INSTINCT"), tBig);
                Fill(new Rect(w * 0.5f - 110 * a, h * 0.22f + 88, 220 * a, 3), new Color(0.8f, 0.06f, 0.07f, a));
                tCap.normal.textColor = new Color(1f, 1f, 1f, 0.75f * a);
                GUI.Label(new Rect(w * 0.5f - 360, h * 0.22f + 100, 720, 30), "watch the move  ·  then do it", tCap);
                return;
            }
            if (ts == TS.Free) { FreePlayGUI(w, h); return; }
            if (li < 0 || li >= lessons.Length) return;
            var L = lessons[li];
            var info = Infos();
            bool demo = ts == TS.Demo;
            float since = now - lessonAt;
            float slide = Ease(0f, 0.3f, since);
            int lit0 = demo ? demoStep : tryStep;
            var cur = StepOf(lit0);
            bool waiting = !demo && guided && cur != null && cur.timing && !frozen;
            var show = TrainingLayout.Visible(new TrainingLayout.State
            {
                demo = demo, frozen = frozen, guided = guided, done = lessonDoneAt > 0f, turnStamp = !demo && now - turnAt < 1.1f,
                dipDone = dipDone, waiting = waiting, step = lit0,
            }, info);
            trainQuiet |= show.stamp;
            int side = Side();
            var red = new Color(0.8f, 0.06f, 0.07f, 0.95f);

            // ---------------------------------------------------------------- WATCH: it looks like a cutscene
            // (cinema bars, the edges dark: you are watching); a touch while watching pulses the bars
            if (watchK > 0.01f)
            {
                float bk = Mathf.SmoothStep(0f, 1f, watchK);
                GUI.color = new Color(0f, 0f, 0f, 0.55f * bk);
                GUI.DrawTexture(new Rect(-w * 0.05f, -h * 0.05f, w * 1.1f, h * 1.1f), vig);
                GUI.color = o;
                float barH = h * 0.1f * bk;
                Fill(new Rect(0, 0, w, barH), new Color(0f, 0f, 0f, 0.94f));
                Fill(new Rect(0, h - barH, w, barH), new Color(0f, 0f, 0f, 0.94f));
                float touch = Mathf.Clamp01(1f - (now - GestureInput.RealPressAt) / 0.6f);
                if (touch > 0f)
                {
                    Fill(new Rect(0, barH - 3, w, 3), new Color(0.85f, 0.08f, 0.08f, touch));
                    Fill(new Rect(0, h - barH, w, 3), new Color(0.85f, 0.08f, 0.08f, touch));
                    // the words in the band under the steps (in the bottom bar they lay on the man and the pads)
                    tCap.normal.textColor = new Color(1f, 1f, 1f, touch);
                    GUI.Label(new Rect(trainBand.x, trainBand.y + 8f, trainBand.width, trainBand.height - 8f), "watching  ·  your turn is next  (or TRY IT NOW)", tCap);
                    trainQuiet = true;
                }
                // in the bottom bar: the film's mark
                float bl = 0.5f + 0.5f * Mathf.Sin(now * 5f);
                if (bk > 0.6f)
                {
                    GUI.color = new Color(0.85f, 0.08f, 0.08f, bl * bk);
                    GUI.DrawTexture(new Rect(v.l + 24, h - barH * 0.5f - 7, 14, 14), circle);
                    GUI.color = o;
                    tTag.normal.textColor = new Color(1f, 1f, 1f, 0.85f * bk);
                    GUI.Label(new Rect(v.l + 46, h - barH * 0.5f - 12, 300, 24), Spaced("WATCH"), tTag);
                }
            }

            // ---------------------------------------------------------------- top centre: the name (kicker over the spaced
            // title, sized to fit between the pause and ? on the left and the buttons on the right)
            var T = TrainingLayout.LessonTitle(v, measure, L.title, li, lessons.Length);
            float drop = (1f - slide) * 30f;
            var panel = new Rect(T.panel.x, T.panel.y - drop, T.panel.width, T.panel.height);
            Fill(panel, new Color(0f, 0f, 0f, 0.6f * slide));
            Fill(new Rect(panel.x, panel.y, 4, panel.height), new Color(red.r, red.g, red.b, red.a * slide));
            tKick.normal.textColor = new Color(1f, 1f, 1f, 0.55f * slide);
            GUI.Label(new Rect(T.kicker.x, T.kicker.y - drop, T.kicker.width, T.kicker.height), T.kickerText, tKick);
            tTitle.fontSize = T.nameSize;
            tTitle.normal.textColor = new Color(1f, 1f, 1f, slide);
            GUI.Label(new Rect(T.name.x, T.name.y - drop, T.name.width, T.name.height), T.nameText, tTitle);
            tTitle.fontSize = 34;
            if (show.dots)
            {
                var D = TrainingLayout.Dots(v, L.reps);
                for (int i = 0; i < L.reps; i++)
                {
                    bool lit = i < lreps;
                    float pop = lit && i == lreps - 1 ? 1f + 0.6f * Mathf.Clamp01(1f - (now - repAt) / 0.3f) : 1f;
                    float s = 10f * pop;
                    GUI.color = lit ? Color.white : new Color(1f, 1f, 1f, 0.3f);
                    GUI.DrawTexture(new Rect(D.x + i * 18f + 5f - s * 0.5f, D.center.y - s * 0.5f, s, s), circle);
                }
                GUI.color = o;
            }
            if (show.status)
            {
                const string again = "again  ·  on your own";
                var S0 = TrainingLayout.Status(v, measure, again);
                tKick.fontSize = TrainingLayout.StatusSize;
                tKick.normal.textColor = new Color(1f, 1f, 1f, 0.7f);
                GUI.Label(S0, again, tKick);
                tKick.fontSize = TrainingLayout.KickerSize;
            }

            // ---------------------------------------------------------------- WATCH: the viewfinder's red corners (it's being
            // filmed); YOUR TURN: none, only the handover's red flash round the edges
            float tk = now - turnAt;
            if (demo)
            {
                var bracket = new Color(0.85f, 0.08f, 0.08f, 0.75f * Mathf.SmoothStep(0f, 1f, watchK));
                var br = new List<Rect>();
                TrainingLayout.Brackets(v, br);
                foreach (var r in br) Fill(r, bracket);
            }
            if (!demo)
            {
                if (tk < 1.1f)
                {
                    float fa = 1f - Mathf.Clamp01(tk / 0.5f);
                    float e = 14f * fa;
                    var fl = new Color(0.85f, 0.08f, 0.08f, 0.8f * fa);
                    Fill(new Rect(0, 0, w, e), fl); Fill(new Rect(0, h - e, w, e), fl); Fill(new Rect(0, 0, e, h), fl); Fill(new Rect(w - e, 0, e, h), fl);
                }
            }

            // ---------------------------------------------------------------- the buttons, top right (the same place in every state)
            var B = TrainingLayout.LessonButtons(v);
            if (!demo && TrainButton(B.main, "▶  " + Spaced("WATCH AGAIN"), false, now - lastMoveAt > 8f ? 1f : 0f)) { demoTries = 0; restageAt = -1f; StartDemo(); return; }
            if (demo && TrainButton(B.main, Spaced("TRY IT NOW"), true)) { StopDemo(); BeginTry(); return; }
            if (li > 0 && TrainButton(B.prev, "‹ PREV")) { StopDemo(); ClearFreeze(); lessonDoneAt = -9f; StartLesson(li - 1); return; }
            if (TrainButton(B.next, "NEXT ›")) { StopDemo(); ClearFreeze(); lessonDoneAt = -9f; if (li + 1 < lessons.Length) StartLesson(li + 1); else EnterFreePlay(false); return; }
            if (TrainButton(B.free, Spaced("FREE PLAY"))) { EnterFreePlay(false); return; }

            // ---------------------------------------------------------------- the steps, under the name (clear of the man
            // and his ring at the bottom); each step's words in a column of its own
            int n = L.steps.Length;
            var SB = TrainingLayout.Strip(v, measure, info);
            tStep.fontSize = SB.capSize;
            for (int i = 0; i < n; i++)
            {
                var r = SB.icons[i];
                bool lit = lit0 == i || n == 1;
                bool doneI = !demo && i < tryStep;
                StepIcon(r, L.steps[i], i > 0 ? L.steps[i - 1] : null, slide * (doneI ? 0.45f : 1f), lit);
                if (doneI) Fill(new Rect(r.xMax - 15, r.y + 3, 11, 11), new Color(0.85f, 0.1f, 0.1f, 0.95f));
                tStep.normal.textColor = new Color(1f, 1f, 1f, (lit ? 1f : 0.55f) * slide);
                GUI.Label(SB.caps[i], L.steps[i].say, tStep);
                if (i < n - 1 && SB.icons[i + 1].x - r.xMax > 12f)
                    Arrow(new Vector2(r.xMax + 4, r.center.y), new Vector2(SB.icons[i + 1].x - 4, r.center.y), 2f, new Color(1f, 1f, 1f, 0.4f * slide));
            }

            // ---------------------------------------------------------------- the freeze: the world held, the next control
            float fz = frozen ? Ease(0f, 0.15f, now - frozenAt) : 0f;
            if (fz > 0f)
            {
                Fill(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.42f * fz));
                var fr = new Color(1f, 1f, 1f, 0.3f * fz);
                float x0 = v.l + 6, y0 = v.t + 6, x1 = v.Right - 6, y1 = v.Bottom - 6;
                Fill(new Rect(x0, y0, x1 - x0, 2), fr); Fill(new Rect(x0, y1 - 2, x1 - x0, 2), fr);
                Fill(new Rect(x0, y0, 2, y1 - y0), fr); Fill(new Rect(x1 - 2, y0, 2, y1 - y0), fr);
            }

            // ---------------------------------------------------------------- the control to make: big, where it's made
            float shake = now - tWrongAt < 0.35f ? Mathf.Sin(now * 70f) * 10f * (1f - (now - tWrongAt) / 0.35f) : 0f;
            var shift = new Vector2(shake, 0f);
            float ga = waiting ? 0.45f : 1f;
            var occupied = new List<Rect> { TrainingLayout.PauseRect(v), TrainingLayout.HelpRect(v), T.panel, SB.area, trainBand, B.main, B.prev, B.next, B.free };
            if (show.dots) occupied.Add(TrainingLayout.Dots(v, L.reps));
            if (show.status) occupied.Add(TrainingLayout.Status(v, measure, "again  ·  on your own"));
            if (demo) TrainingLayout.Brackets(v, occupied);
            // the pads: the man's side, the other side, or both (two thumbs at once; the other thumb while the run is held)
            bool padsLit = show.step >= 0;
            if (show.near != Pad.None) { PadSide(v, side, show.near, padsLit, slide); TrainingLayout.PadRects(v, side, padsLit ? show.near : Pad.None, occupied); }
            if (show.far != Pad.None) { PadSide(v, -side, show.far, padsLit, slide); TrainingLayout.PadRects(v, -side, padsLit ? show.far : Pad.None, occupied); }
            if (show.keepHolding)
            {
                Ctl(lit0 - 1, out var ha, out var hb);
                HoldGuide(ha, hb, 0.4f * ga, "KEEP HOLDING", 0f);
                occupied.Add(TrainingLayout.Square(ha, TrainingLayout.HoldR(v) * 1.05f));
            }
            if (cur != null && (show.guide || show.pill))
            {
                Ctl(lit0, out var ca, out var cb);
                if (show.guide)
                {
                    Guide(lit0, cur, ga, shift);
                    TrainingLayout.Footprint(v, cur.g, ca, cb, occupied, null);
                }
                // its words, by it (big while frozen), wherever nothing else is
                if (show.pill)
                {
                    string say = waiting ? "WAIT FOR IT..." : cur.say;
                    int size = frozen ? TrainingLayout.PillFrozen : TrainingLayout.PillSize;
                    var size2 = TrainingLayout.PillBox(v, measure, say, size, out bool wrapped);
                    var anchor = TrainingLayout.PillAnchor(v, cur.Info, show, side, ca, cb, out bool above);
                    var box = TrainingLayout.Place(v, anchor, size2, above, occupied);
                    box.x += shift.x;
                    Fill(box, new Color(0f, 0f, 0f, 0.7f * ga));
                    int fs0 = tPill.fontSize;
                    tPill.fontSize = size;
                    tPill.wordWrap = wrapped;
                    tPill.normal.textColor = frozen ? new Color(1f, 0.85f, 0.85f) : new Color(1f, 1f, 1f, ga);
                    GUI.Label(wrapped ? new Rect(box.x + 12, box.y + 6, box.width - 24, box.height - 12) : box, say, tPill);
                    tPill.fontSize = fs0;
                    tPill.wordWrap = false;
                }
            }

            // ---------------------------------------------------------------- feedback: your own swipe, a made swipe flaring along its track
            if (!demo) LiveTrail(now);
            float ok = (now - tOkAt) / 0.45f;
            if (okSwipe && ok >= 0f && ok < 1f) SwipeFlare(okFrom, okTo, ok);

            // ---------------------------------------------------------------- the demo's fingers (only ever when the game is playing)
            if (demo)
            {
                for (int i = 0; i < 2; i++) if (fDown[i]) Streak(fTrail[i], 1f);
                for (int i = 0; i < 2; i++) DrawFinger(fPos[i], fDown[i], fShowNow[i], null, 1f);
                for (int i = 0; i < 2; i++)
                {
                    float rk = (now - rippleAt[i]) / 0.4f;
                    if (rk < 0f || rk >= 1f) continue;
                    var p = Gui(rippleAtPos[i]);
                    float rr = 20f + 50f * rk;
                    GUI.color = new Color(1f, 1f, 1f, 0.8f * (1f - rk));
                    GUI.DrawTexture(new Rect(p.x - rr, p.y - rr, rr * 2f, rr * 2f), ring);
                    GUI.color = o;
                }
            }

            // ---------------------------------------------------------------- the stamps, in the band under the steps
            var band = trainBand;
            if (!demo && tk < 1.1f)
            {
                float sa = Mathf.Clamp01(tk / 0.12f) * (1f - Ease(0.75f, 1.1f, tk));
                float sc = Mathf.Lerp(1.5f, 1f, Mathf.Clamp01(tk / 0.15f));
                string word = Spaced("YOUR TURN");
                var m = GUI.matrix;
                ScaleAbout(sc, band.center);
                tBig.fontSize = TrainingLayout.Fit(measure, word, true, band.width, 64, 30);
                tBig.normal.textColor = new Color(1f, 1f, 1f, sa);
                GUI.Label(band, word, tBig);
                GUI.matrix = m;
            }
            if (lessonDoneAt > 0f)
            {
                float dk = now - lessonDoneAt;
                float k = Mathf.Clamp01(dk / 0.18f);
                string word = Spaced("GOT IT");
                var m = GUI.matrix;
                ScaleAbout(Mathf.Lerp(1.6f, 1f, k), band.center);
                tBig.fontSize = TrainingLayout.Fit(measure, word, true, band.width, 64, 30);
                tBig.normal.textColor = new Color(0.9f, 0.1f, 0.1f, k * (1f - Ease(1.1f, 1.5f, dk)));
                GUI.Label(band, word, tBig);
                GUI.matrix = m;
            }
            tBig.fontSize = 64;
        }

        // ---------------------------------------------------------------- the big guides

        /// <summary>The control a step wants, drawn big where it is made (taps are the pads), from Ctl (fitted to the
        /// action zone, so a swipe up never reaches the steps and a swipe down never runs off the bottom).</summary>
        void Guide(int i, Step st, float a, Vector2 shift)
        {
            Ctl(i, out var p0, out var p1);
            p0 += shift; p1 += shift;
            var v = TView;
            switch (st.g)
            {
                case Gest.SwipeAt: case Gest.SwipeAway: case Gest.SwipeUp: case Gest.SwipeUpAt: case Gest.SwipeDown:
                case Gest.CutAt: case Gest.CutAway: case Gest.CutDown: case Gest.CutUp: case Gest.CutAtDown: case Gest.CutLow: case Gest.CutLine: case Gest.DrawOut:
                    SwipeGuide(p0, p1, a, false);
                    break;
                case Gest.CrouchHold:
                    SwipeGuide(p0, p1, a, true);
                    break;
                case Gest.Roll:
                    SwipeGuide(p0, p1, a, false, TrainingLayout.CornerOf(p0, p1));
                    break;
                case Gest.SlideUp: case Gest.SlideAcross: case Gest.SlideDown:
                    // from under the held finger: a short track its way, the held thumb marked at its start
                    HoldGuide(p0, p0, 0.45f * a, "", 0f);
                    SwipeGuide(p0, p1, a, false);
                    break;
                case Gest.HoldMan:
                    {
                        var m = st.who >= 0 ? Man(st.who) : Focus();
                        if (m == null) break;
                        Reticle(p0, a);
                        HoldGuide(p0, p0, a * 0.9f, "HOLD", 0f);
                        break;
                    }
                case Gest.Creep:
                    HoldGuide(p0, p1, a, "KEEP HOLDING", TrainingLayout.ChevronReach(v, p0, p1));
                    break;
                case Gest.Hold:
                    HoldGuide(p0, p1, a, st.say.StartsWith("TAP") ? "TAP, THEN HOLD" : "HOLD", TrainingLayout.ChevronReach(v, p0, p1));
                    break;
                case Gest.TapMan:
                    {
                        var m = st.who >= 0 ? Man(st.who) : Focus();
                        if (m != null) Reticle(p0, a);
                        break;
                    }
                case Gest.HoldSelf:
                    HoldGuide(p0, p0, a, "HOLD ON YOURSELF", 0f);
                    break;
            }
        }

        /// <summary>A swipe, big: a wide track from where the thumb goes down to where it lifts, a large arrowhead,
        /// a glowing comet sweeping along it again and again with a long tail, chevrons marching inside, and a
        /// ring calling the thumb to the start. (With `holdEnd`: a filling ring at the end: keep holding.)</summary>
        /// <summary>`via`: a corner on the way (the roll's stroke).</summary>
        void SwipeGuide(Vector2 a, Vector2 b, float alpha, bool holdEnd, Vector2? via = null)
        {
            var o = GUI.color;
            float now = Time.unscaledTime;
            // along it: two legs if it has a corner (l0 the first one's length)
            var kc = via ?? a;
            float l0 = (kc - a).magnitude;
            var d = b - kc;
            float len = l0 + d.magnitude;
            if (len < 10f) return;
            var u = d.normalized;
            Vector2 At(float f) { float q = Mathf.Clamp01(f) * len; return q < l0 ? Vector2.Lerp(a, kc, q / l0) : kc + u * (q - l0); }
            Vector2 Way(float f) => Mathf.Clamp01(f) * len < l0 ? (kc - a) / l0 : u;
            var n = new Vector2(-u.y, u.x);
            float T = H * 0.1f / scale;                         // the track's width
            // the track: a soft band, edged
            if (l0 > 1f)
            {
                var w = (kc - a) / l0;
                float inner = Mathf.Sign(w.x * u.y - w.y * u.x);                 // the side the corner turns to: its edges meet there
                var wn = new Vector2(-w.y, w.x);
                Line(a, kc, T, new Color(1f, 1f, 1f, 0.1f * alpha));
                Line(a + wn * inner * T * 0.5f, kc + wn * inner * T * 0.5f - w * T * 0.5f, 2f, new Color(1f, 1f, 1f, 0.35f * alpha));
                Line(a - wn * inner * T * 0.5f, kc - wn * inner * T * 0.5f + w * T * 0.5f, 2f, new Color(1f, 1f, 1f, 0.35f * alpha));
                Line(kc + u * T * 0.5f, b, T, new Color(1f, 1f, 1f, 0.1f * alpha));
                Line(kc + n * -inner * T * 0.5f - u * T * 0.5f, b + n * -inner * T * 0.5f, 2f, new Color(1f, 1f, 1f, 0.35f * alpha));
                Line(kc + n * inner * T * 0.5f + u * T * 0.5f, b + n * inner * T * 0.5f, 2f, new Color(1f, 1f, 1f, 0.35f * alpha));
            }
            else
            {
            Line(a, b, T, new Color(1f, 1f, 1f, 0.1f * alpha));
            Line(a + n * T * 0.5f, b + n * T * 0.5f, 2f, new Color(1f, 1f, 1f, 0.35f * alpha));
            Line(a - n * T * 0.5f, b - n * T * 0.5f, 2f, new Color(1f, 1f, 1f, 0.35f * alpha));
            }
            GUI.color = new Color(1f, 1f, 1f, 0.1f * alpha);
            GUI.DrawTexture(new Rect(a.x - T * 0.5f, a.y - T * 0.5f, T, T), disc);
            GUI.color = o;
            // the arrowhead: big, past the end, one mitred chevron (two bars crossed at the tip showed a seam)
            Chevron(b + u * T * 0.95f, u, T * 0.95f, T * 0.85f, 9f, new Color(0.9f, 0.12f, 0.1f, 0.95f * alpha));
            // chevrons marching inside the track
            float ph = Mathf.Repeat(now * 1.4f, 1f);
            int cn = Mathf.Max(2, Mathf.RoundToInt(len / (T * 0.9f)));
            for (int k = 0; k < cn; k++)
            {
                float f = (k + ph) / cn;
                var c = At(f);
                float bump = Mathf.Sin(f * Mathf.PI);
                float sz = T * 0.28f;
                Chevron(c, Way(f), sz, sz, 4f, new Color(1f, 1f, 1f, alpha * 0.45f * bump));
            }
            // the comet: down at the start, sweeping to the end, a long fading tail
            float cyc = Mathf.Repeat(now, 1.25f) / 1.25f;
            float k0 = Mathf.Clamp01((cyc - 0.12f) / 0.55f);
            float head = 1f - (1f - k0) * (1f - k0);
            float vis = cyc < 0.12f ? cyc / 0.12f : cyc > 0.85f ? 1f - (cyc - 0.85f) / 0.15f : 1f;
            var hp = At(head);
            for (int k = 14; k >= 1; k--)
            {
                float back = k / 14f;
                var q = At(head - back * 0.45f);
                float r = T * (0.42f - 0.3f * back);
                GUI.color = new Color(1f, 1f, 1f, alpha * vis * 0.35f * (1f - back));
                GUI.DrawTexture(new Rect(q.x - r, q.y - r, r * 2f, r * 2f), disc);
            }
            float hr = T * 0.42f;
            GUI.color = new Color(1f, 1f, 1f, alpha * vis);
            GUI.DrawTexture(new Rect(hp.x - hr, hp.y - hr, hr * 2f, hr * 2f), disc);
            GUI.color = new Color(0.9f, 0.1f, 0.1f, alpha * vis);
            GUI.DrawTexture(new Rect(hp.x - hr * 0.45f, hp.y - hr * 0.45f, hr * 0.9f, hr * 0.9f), circle);
            // the call at the start: rings breathing out where the thumb goes down
            for (int k = 0; k < 2; k++)
            {
                float rk = Mathf.Repeat(now / 1.1f + k * 0.5f, 1f);
                float rr = T * (0.5f + 0.6f * rk);
                GUI.color = new Color(1f, 1f, 1f, alpha * 0.7f * (1f - rk));
                GUI.DrawTexture(new Rect(a.x - rr, a.y - rr, rr * 2f, rr * 2f), ring);
            }
            if (holdEnd)
            {
                float hk = Mathf.Repeat(now / 0.9f, 1f);
                GUI.color = new Color(0.9f, 0.12f, 0.1f, alpha * 0.9f);
                float rr = T * (0.3f + 0.45f * hk);
                GUI.DrawTexture(new Rect(b.x - rr, b.y - rr, rr * 2f, rr * 2f), ring);
                GUI.color = new Color(1f, 1f, 1f, alpha * 0.9f);
                GUI.DrawTexture(new Rect(b.x - T * 0.8f, b.y - T * 0.8f, T * 1.6f, T * 1.6f), ring);
            }
            GUI.color = o;
        }

        /// <summary>A hold, big: a disc with its word on it and a ring that keeps filling; for a hold with a way to go
        /// (the run, the creep), chevrons streaming that way out to `reach` disc radii (0: none).</summary>
        void HoldGuide(Vector2 p, Vector2 toward, float alpha, string label, float reach)
        {
            var o = GUI.color;
            float now = Time.unscaledTime;
            float R = H * 0.09f / UiScale;
            var d = toward - p;
            var u = d.sqrMagnitude > 1f ? d.normalized : Vector2.right;
            if (reach > 1.25f)
                for (int k = 0; k < 4; k++)
                {
                    float f = Mathf.Repeat(now * 1.2f + k * 0.25f, 1f);
                    var c = p + u * R * (1.25f + f * (reach - 1.25f));
                    float sz = R * 0.35f;
                    Chevron(c, u, sz, sz, 6f, new Color(1f, 1f, 1f, alpha * 0.7f * Mathf.Sin(f * Mathf.PI)));
                }
            GUI.color = new Color(0f, 0f, 0f, 0.5f * alpha);
            GUI.DrawTexture(new Rect(p.x - R, p.y - R, R * 2f, R * 2f), disc);
            GUI.color = new Color(1f, 1f, 1f, 0.95f * alpha);
            GUI.DrawTexture(new Rect(p.x - R * 1.05f, p.y - R * 1.05f, R * 2.1f, R * 2.1f), ring);
            float hk = Mathf.Repeat(now / 1.0f, 1f);
            float rr = R * (0.25f + 0.75f * hk);
            GUI.color = new Color(0.9f, 0.12f, 0.1f, alpha * (0.4f + 0.6f * hk));
            GUI.DrawTexture(new Rect(p.x - rr, p.y - rr, rr * 2f, rr * 2f), ring);
            GUI.color = o;
            tPill.normal.textColor = new Color(1f, 1f, 1f, alpha);
            int fs = tPill.fontSize;
            tPill.fontSize = 18;
            GUI.Label(new Rect(p.x - R * 1.4f, p.y - 13f, R * 2.8f, 26f), label, tPill);
            tPill.fontSize = fs;
        }

        /// <summary>A man to tap: a pulsing reticle round his chest.</summary>
        void Reticle(Vector2 c, float alpha)
        {
            var o = GUI.color;
            float now = Time.unscaledTime;
            float R = H * 0.11f / scale;
            float k = Mathf.Repeat(now / 1.0f, 1f);
            GUI.color = new Color(1f, 1f, 1f, alpha * 0.7f * (1f - k));
            float rr = R * (0.9f + 0.6f * k);
            GUI.DrawTexture(new Rect(c.x - rr, c.y - rr, rr * 2f, rr * 2f), ring);
            GUI.color = new Color(0.9f, 0.12f, 0.1f, alpha * 0.95f);
            GUI.DrawTexture(new Rect(c.x - R, c.y - R, R * 2f, R * 2f), ring);
            GUI.color = o;
            var red = new Color(0.9f, 0.12f, 0.1f, alpha);
            float t = 16f;
            Fill(new Rect(c.x - R - t, c.y - 2, t, 4), red); Fill(new Rect(c.x + R, c.y - 2, t, 4), red);
            Fill(new Rect(c.x - 2, c.y - R - t, 4, t), red); Fill(new Rect(c.x - 2, c.y + R, 4, t), red);
            GUI.color = new Color(1f, 1f, 1f, alpha * (0.6f + 0.4f * Mathf.Sin(now * 6f)));
            GUI.DrawTexture(new Rect(c.x - 9, c.y - 9, 18, 18), circle);
            GUI.color = o;
        }

        /// <summary>Your own finger: a bright streak where it went (fading after it lifts).</summary>
        void LiveTrail(float now)
        {
            var path = GestureInput.LivePath;
            if (path.Count < 2) return;
            float a = GestureInput.LiveEndAt < 0f ? 1f : 1f - Mathf.Clamp01((now - GestureInput.LiveEndAt) / 0.45f);
            if (a <= 0f) return;
            if ((path[path.Count - 1] - path[0]).magnitude < H * 0.05f) return;      // a tap, not a swipe
            Streak(path, a);
        }

        /// <summary>A swipe made: its track flares white from end to end.</summary>
        void SwipeFlare(Vector2 aPx, Vector2 bPx, float k)
        {
            var a = Gui(aPx);
            var b = Gui(bPx);
            float T = H * 0.1f / scale;
            float e = 1f - (1f - k) * (1f - k);
            Line(a, Vector2.Lerp(a, b, Mathf.Min(1f, e * 1.4f)), T * (1f - 0.6f * k), new Color(1f, 1f, 1f, 0.55f * (1f - k)));
            var o = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.8f * (1f - k));
            float rr = T * (0.6f + 1.2f * k);
            GUI.DrawTexture(new Rect(b.x - rr, b.y - rr, rr * 2f, rr * 2f), ring);
            GUI.color = o;
        }

        // ---------------------------------------------------------------- the tap pads

        readonly float[] padFlashAt = { -9f, -9f, -9f, -9f };     // [left high, left low, right high, right low]

        void OnPadTap(Vector2 at, bool low, int side) { padFlashAt[(side > 0 ? 2 : 0) + (low ? 1 : 0)] = Time.unscaledTime; }

        /// <summary>One half's pads (HIGH and LOW): the one the step wants lit (a pulsing core, rings breathing out, its
        /// quarter of the screen faintly lit: the whole quarter works, the pad is where the thumb sits best), the other
        /// quieter; the high/low line marked by the pads at the edge. A tap on that half makes the pad pop.</summary>
        void PadSide(TrainingLayout.View v, int s, Pad want, bool lit, float a)
        {
            var gi = GestureInput.Instance;
            float w = v.w, h = v.h;
            float lineY = h * (gi != null ? 1f - gi.kickLine : 0.55f);
            float x0 = s > 0 ? w * 0.5f : 0f;
            bool litHigh = lit && want == Pad.High, litLow = lit && want == Pad.Low;
            if (litHigh) Fill(new Rect(x0, 0f, w * 0.5f, lineY), new Color(1f, 1f, 1f, 0.045f * a));
            if (litLow) Fill(new Rect(x0, lineY, w * 0.5f, h - lineY), new Color(1f, 1f, 1f, 0.045f * a));
            float R = TrainingLayout.PadR(v);
            // the line between high and low: dashes along the pads' column at that edge
            float span = h * 0.32f + R * TrainingLayout.PadHard + 24f;
            float dx0 = s > 0 ? v.Right - span : v.l + 6f, dx1 = s > 0 ? v.Right - 6f : v.l + span;
            for (float x = dx0; x < dx1 - 4f; x += 22f) Fill(new Rect(x, lineY, Mathf.Min(12f, dx1 - x), 2f), new Color(1f, 1f, 1f, 0.22f * a));
            int f = s > 0 ? 2 : 0;
            DrawPad(TrainingLayout.PadAt(v, s, true), R, litHigh, padFlashAt[f], "HIGH", a);
            DrawPad(TrainingLayout.PadAt(v, s, false), R, litLow, padFlashAt[f + 1], "LOW", a);
        }

        void DrawPad(Vector2 c, float R, bool lit, float flashAt, string label, float a)
        {
            var o = GUI.color;
            float now = Time.unscaledTime;
            float fk = Mathf.Clamp01(1f - (now - flashAt) / 0.35f);              // a tap: the pop
            float s = 1f + 0.18f * fk;
            if (lit)
            {
                // the call: rings breathing out from it, two at a time
                for (int i = 0; i < 2; i++)
                {
                    float k = Mathf.Repeat(now / 1.2f + i * 0.5f, 1f);
                    float rr = R * (1.1f + 0.35f * k);
                    GUI.color = new Color(1f, 1f, 1f, 0.6f * (1f - k) * a);
                    GUI.DrawTexture(new Rect(c.x - rr, c.y - rr, rr * 2f, rr * 2f), ring);
                }
            }
            float r0 = R * s;
            GUI.color = new Color(0f, 0f, 0f, (lit ? 0.5f : 0.3f) * a);
            GUI.DrawTexture(new Rect(c.x - r0, c.y - r0, r0 * 2f, r0 * 2f), disc);
            GUI.color = new Color(1f, 1f, 1f, (lit ? 0.95f : 0.35f) * a);
            float re = r0 * 1.06f;
            GUI.DrawTexture(new Rect(c.x - re, c.y - re, re * 2f, re * 2f), ring);
            float ri = r0 * (lit ? 0.62f + 0.04f * Mathf.Sin(now * 6f) : 0.5f);
            GUI.color = Color.Lerp(new Color(0.85f, 0.08f, 0.08f, (lit ? 0.9f : 0.3f) * a), new Color(1f, 1f, 1f, a), fk);
            GUI.DrawTexture(new Rect(c.x - ri, c.y - ri, ri * 2f, ri * 2f), circle);
            GUI.color = o;
            tPill.normal.textColor = new Color(1f, 1f, 1f, (lit ? 1f : 0.45f) * a);
            int fs = tPill.fontSize;
            tPill.fontSize = 17;
            GUI.Label(new Rect(c.x - R, c.y - 12f, R * 2f, 24f), label, tPill);
            tPill.fontSize = fs;
        }

        // ---------------------------------------------------------------- free play

        void FreePlayGUI(float w, float h)
        {
            float now = Time.unscaledTime;
            float a = Ease(0f, 0.4f, now - lessonAt);
            float cw = Mathf.Min(560f, w - 400f);
            var head = new Rect(w * 0.5f - cw * 0.5f, 12, cw, 60);
            Fill(head, new Color(0f, 0f, 0f, 0.6f * a));
            Fill(new Rect(head.x, head.y, 4, head.height), new Color(0.8f, 0.06f, 0.07f, 0.95f * a));
            tTitle.normal.textColor = new Color(1f, 1f, 1f, a);
            GUI.Label(new Rect(head.x, head.y + 2, head.width, 36), Spaced("FREE PLAY"), tTitle);
            tCap.normal.textColor = new Color(1f, 1f, 1f, 0.6f * a);
            int got = 0, of = 0;
            for (int i = 0; i < lessons.Length; i++) if (ForWeapon(i)) { of++; if (learned[i]) got++; }
            GUI.Label(new Rect(head.x, head.y + 38, head.width, 22), got + " / " + of + " moves  ·  they keep getting up", tCap);
            float bw = Mathf.Min(260f, cw * 0.5f - 6), by = head.yMax + 8;
            if (TrainButton(new Rect(w * 0.5f + 6, by, bw, 44), Spaced("CONTINUE STORY") + "  ›", true)) { EndTraining(); return; }
            if (TrainButton(new Rect(w * 0.5f - 6 - bw, by, bw, 44), Spaced("LESSONS")))
            {
                // the first one not yet learned, for what's in his hands
                int first = -1, any = -1;
                for (int i = 0; i < lessons.Length; i++) if (ForWeapon(i)) { if (any < 0) any = i; if (!learned[i] && first < 0) first = i; }
                StartLesson(first >= 0 ? first : Mathf.Max(0, any));
                return;
            }
            // what's in his hands: FISTS · PIPE · SWORD (TrainingWeapons)
            WeaponChips(w * 0.5f, by + 52f);
            trainBand = new Rect(head.x, by + 52f + 38f + 10f, head.width, TrainingLayout.BandH);   // the HUD's banners: under the chips

            // the checklist: lit when landed; a row tapped plays its lesson (watch, then your turn)
            int rows = 0;
            for (int i = 0; i < lessons.Length; i++) if (ForWeapon(i)) rows++;
            float rw = Mathf.Min(240f, w * 0.24f), rh = Mathf.Min(24f, (h - 150f) / (rows + 1));
            var tog = new Rect(w - rw - 12, 12, rw, 30);
            if (TrainButton(tog, (listOpen ? "▾  " : "▸  ") + Spaced("MOVES"))) listOpen = !listOpen;
            if (!listOpen) return;
            float y = tog.yMax + 4;
            Fill(new Rect(tog.x, y, rw, rh * rows + 8), new Color(0f, 0f, 0f, 0.5f));
            y += 4;
            for (int i = 0; i < lessons.Length; i++)
            {
                if (!ForWeapon(i)) continue;
                var row = new Rect(tog.x, y, rw, rh);
                float fl = i == flashRow ? Mathf.Clamp01(1f - (now - flashRowAt) / 0.8f) : 0f;
                if (fl > 0f) Fill(row, new Color(0.8f, 0.06f, 0.07f, 0.55f * fl));
                Fill(new Rect(row.x + 8, row.y + rh * 0.5f - 5, 10, 10), learned[i] ? new Color(0.85f, 0.1f, 0.1f, 1f) : new Color(1f, 1f, 1f, 0.25f));
                tRow.normal.textColor = learned[i] ? Color.white : new Color(1f, 1f, 1f, 0.5f);
                GUI.Label(new Rect(row.x + 26, row.y, rw - 54, rh), lessons[i].title, tRow);
                tRow.normal.textColor = new Color(1f, 1f, 1f, 0.45f);
                GUI.Label(new Rect(row.xMax - 24, row.y, 20, rh), "▶", tRow);
                if (Event.current.type == EventType.Repaint) GestureInput.BlockGui(row, scale);
                if (GUI.Button(row, GUIContent.none, GUIStyle.none)) { StartLesson(i, true); return; }
                y += rh;
            }
        }
    }
}
