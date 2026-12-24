using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
#endif

namespace ProjectInk
{
    public enum Command
    {
        None, StrikeLeft, StrikeRight, JumpKick, DodgeLeft, DodgeRight, Restart, CycleStyle,
        StyleFists, StyleSword, StyleGun, ThrowWeapon, Rampage, StrikeForward, DodgeForward,
        KickLeft, KickRight, KickForward, LockNext,
        DropDown,             // two swipes down: drop through the floor (a one-way platform)
        Interact,             // a tap on a thing (a weapon on the floor, a drum): go and use it
        HoldOn,               // a press held on a man (with the chain in hand): drag him in
        Cut,                  // katana: a swipe is a cut along its line (CutVector)
        IaiHold,              // katana: a press held on the hero himself: sheathe, settle
        IaiDraw,              // katana: the held press dragged out and let go: the draw cut along the drag
        IaiCancel,            // katana: the held press let go without a drag
        JumpLeft, JumpRight,  // a swipe up and to the side: a jump that way
        Crossfire,            // two thumbs at once, one each side of him: CROSSFIRE (PairLeftLow / PairRightLow say which)
        RunUp, RunAcross, RunDown,  // the running finger slid, still held: up / across / down (the running attacks)
        RollLeft, RollRight         // one quick stroke, down and then to the side: the roll
    }

    public enum ControlScheme { Classic, TwoThumb }

    /// <summary>Two control schemes (C toggles; the choice is saved).
    /// CLASSIC (default): tap the left or right half of the screen = strike that way (the hero
    /// dashes in); swipe up = jump kick; swipe left/right = dodge that way; swipe down = throw;
    /// two-finger tap = Rampage; press and HOLD a half = run that way (ropes, bars, walls).
    /// Keys: A/D or arrows strike (hold to run) · W/Up jump · Q/E dodge · S/Down/F throw ·
    /// Space rampage · R restart.
    /// TWO-THUMB: LEFT side (left 40% of the screen): a floating stick. Touch anywhere, drag left or right
    /// to run; flick up to jump.
    /// RIGHT side: tap = strike (towards the side of the hero you tapped, or the way you run);
    /// swipe up = jump / leap / climb; swipe left or right = dodge that way (vault, slide, wall
    /// flip by context); swipe down = duck, or throw the weapon in hand; two-finger tap = Rampage.
    /// Keys: A/D or arrows run · J strike · Space/W/Up jump · L or Shift dodge · S/Down duck or
    /// throw · F throw · E rampage · R restart · Tab or 1/2/3 give a weapon (testing).
    /// Commands queue briefly so fast taps are never lost.</summary>
    public class GestureInput : MonoBehaviour
    {
        public static GestureInput Instance { get; private set; }

        public Transform hero;
        public ControlScheme scheme = ControlScheme.Classic;
        [Tooltip("Taps above this fraction of the screen height punch; below it, kick.")]
        public float kickLine = 0.45f;
        [Tooltip("Classic: how long a still press must be held before it becomes a run, real seconds.")]
        public float holdToRun = 0.22f;
        public bool Classic => scheme == ControlScheme.Classic;
        [Tooltip("Width of the movement zone, as a fraction of the screen width.")]
        public float stickZone = 0.4f;
        [Tooltip("Stick travel for full speed, as a fraction of screen height.")]
        public float stickRange = 0.09f;
        [Tooltip("Swipe length as a fraction of screen height.")]
        public float swipeFraction = 0.08f;
        [Tooltip("How long a queued command stays valid (input buffer), real seconds.")]
        public float bufferSeconds = 0.25f;

        struct Pending { public Command cmd; public float time, keep; }
        /// <summary>A swipe down with a weapon in hand (the throw) waits this long, not bufferSeconds: made while he
        /// staggers from a blow, lands, or finishes a move, it still throws the moment he can.</summary>
        const float ArmedThrowKeep = 0.6f;
        /// <summary>With a weapon in hand (the pipe, the katana, the knife), a swipe within this many degrees of
        /// straight down is the throw (every other line is a strike along it).</summary>
        const float ArmedThrowCone = 35f;
        readonly Queue<Pending> queue = new Queue<Pending>();

        // touches
        readonly Dictionary<int, Vector2> touchStart = new Dictionary<int, Vector2>();
        readonly Dictionary<int, float> touchTime = new Dictionary<int, float>();
        readonly HashSet<int> consumed = new HashSet<int>();
        readonly Dictionary<int, int> holding = new Dictionary<int, int>();   // classic: touch id -> run direction
        float keyDownAt = -1f;
        // RUN: a tap, then straight away a hold on the same side (a plain hold walks)
        const float RunGap = 0.32f;           // seconds from the tap's lift to the press that makes it a run
        float lastTapAt = -9f; int lastTapHalf;
        int runId = int.MinValue;
        bool keyRun; int keySide; float keyUpAt = -9f; int keyUpSide;
        readonly HashSet<int> runMaybe = new HashSet<int>();     // presses that follow a tap: a run if held
        // where each press last came to rest (armed, a swipe down that rests there is the crouch)
        readonly Dictionary<int, Vector2> restPos = new Dictionary<int, Vector2>();
        readonly Dictionary<int, float> restAt = new Dictionary<int, float>();
        const float RunHold = 0.14f;                             // held this long after a tap, it's a run

        /// <summary>The held press is a RUN (tap, then hold the same side): the hero runs, not walks.</summary>
        /// <summary>A press that follows a tap is down: a run if it's held a moment longer, a second tap if it isn't.</summary>
        public bool RunComing => runMaybe.Count > 0;
        public bool RunHeld => (runId != int.MinValue && holding.ContainsKey(runId)) || keyRun;
        int stickId = int.MinValue;
        Vector2 stickOrigin, stickNow;
        bool stickFlicked;
        float keyAxis;

        public bool AnyPressThisFrame { get; private set; }
        /// <summary>The last swipe started in the upper part of the screen (the clinch: high throws).</summary>
        public bool LastSwipeHigh { get; set; }
        /// <summary>A press being held still: 0 none, 1 high (upper part of the screen, or A/D held),
        /// 2 low (lower part, or Z/X held). The clinch reads it: hold high = the choke, low = the lift.</summary>
        public int HoldHeight { get; private set; }
        float lowKeyAt = -1f;
        float lastDownSwipeAt = -9f;
        /// <summary>The thing a tap landed on (Command.Interact): a WeaponPickup or an OilDrum.</summary>
        public static Component InteractTarget;
        /// <summary>The man a press is being held on (Command.HoldOn), when HoldOnArmed (the chain in hand).</summary>
        public static Enemy HeldEnemy;
        /// <summary>What swipes mean (docs/design/backlog.md step 2): the hero's weapon sets it every frame.
        /// Fists: dodge / jump / throw / drop. Katana: every swipe is a cut along its own line.</summary>
        public enum WeaponGrammar { Fists, Katana }
        public static WeaponGrammar Grammar;
        /// <summary>The last cut's line on screen (pixels), its unit direction and its speed (px / s).</summary>
        public static Vector2 CutStart, CutEnd, CutVector;
        public static float CutSpeed;
        /// <summary>How far the last swipe wandered off its own straight line (its widest bulge over its
        /// length): 0 a ruler-straight stroke, 0.3+ a wobbly curve. The katana's edge follows it (hasuji).</summary>
        public static float CutWobble;
        public static bool IaiHolding;
        int iaiId = int.MinValue;
        Vector2 iaiFrom;
        public static bool HoldOnArmed;
        // the run's momentum: a tap just after letting go of a run still goes the way he was running
        int runDir;
        float runLetGoAt = -10f;
        const float Momentum = 0.35f;
        /// <summary>The man a tap landed on (his body), and when: a knife in hand is thrown at him.</summary>
        public static Enemy TappedEnemy;
        public static float TappedAt = -9f;
        // the crouch: a swipe down that stays held; sliding that finger sideways creeps
        int crouchId = int.MinValue;
        Vector2 crouchAnchor, crouchNow;
        bool keyCrouch;
        float keyCrouchAxis;
        /// <summary>Crouching (a swipe down held, or C on a keyboard).</summary>
        public bool CrouchHeld => crouchId != int.MinValue || keyCrouch;
        /// <summary>The creep while crouched, -1 .. +1 (the held finger slid sideways, or A/D with C).</summary>
        public float CrouchAxis { get; private set; }
        /// <summary>Run input, -1 (left) .. +1 (right).</summary>
        public float MoveAxis { get; private set; }
        public bool StickActive => stickId != int.MinValue;
        public Vector2 StickOrigin => stickOrigin;
        public Vector2 StickNow => stickNow;

        void Awake()
        {
            Instance = this;
            // classic controls, always. (A C-key toggle used to switch and save this; a stray press
            // next to the Z/X kick keys could leave a player on the stick, so it is gone, and any
            // saved choice from it is cleared.)
            scheme = ControlScheme.Classic;
            if (PlayerPrefs.HasKey("controls")) { PlayerPrefs.DeleteKey("controls"); PlayerPrefs.Save(); }
#if !ENABLE_INPUT_SYSTEM
            Input.simulateMouseWithTouches = false; // touches are read directly; avoid double taps
#endif
        }

#if ENABLE_INPUT_SYSTEM
        void OnEnable() { EnhancedTouchSupport.Enable(); }
        void OnDisable() { EnhancedTouchSupport.Disable(); }
#endif

        /// <summary>Next buffered command, or None. Expired commands are dropped.</summary>
        public Command Next()
        {
            float now = UnityEngine.Time.unscaledTime;
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                if (now - p.time <= p.keep) return p.cmd;
            }
            return Command.None;
        }

        /// <summary>Forget every buffered command (taps made during a cutscene).</summary>
        public void Flush() { queue.Clear(); }

        public Command Peek()
        {
            float now = UnityEngine.Time.unscaledTime;
            while (queue.Count > 0 && now - queue.Peek().time > queue.Peek().keep) queue.Dequeue();
            return queue.Count > 0 ? queue.Peek().cmd : Command.None;
        }

        // ---------------------------------------------------------------- the training ground's freeze frame
        /// <summary>Held: a gesture made while the world is frozen is kept here instead of reaching the hero;
        /// the training ground checks it, then lets it through with Inject as time resumes.</summary>
        public static bool Capture;
        public static Command Captured;
        /// <summary>Every command as it is read (the training ground follows the steps of a move).</summary>
        public static event System.Action<Command> Pushed;
        /// <summary>A command handed to the hero now, as if just made.</summary>
        public void Inject(Command c)
        {
            if (c == Command.None) return;
            Enqueue(c);
        }
        /// <summary>The player's own finger path (pixels), for drawing it: the latest real touch.</summary>
        public static readonly System.Collections.Generic.List<Vector2> LivePath = new System.Collections.Generic.List<Vector2>();
        public static float LiveEndAt = -9f;
        public static float RealPressAt = -9f;
        /// <summary>The hero has a man held (no crouch from a slow swipe down: it's the arm bar, the DDT).</summary>
        public static bool HeroHolding;
        static int liveId = int.MinValue;

        // ---------------------------------------------------------------- CROSSFIRE: two thumbs at once
        /// <summary>The last two-thumb tap: was the thumb on his left low (legs / body) or high (head)? The right?</summary>
        public static bool PairLeftLow, PairRightLow;
        const float PairWindow = 0.15f;         // the two thumbs land within this of each other
        struct PairTap { public bool on; public Command cmd; public int side; public bool low; public float start, endedAt; public int other; }
        PairTap pend;
        Command lastKeyTap = Command.None;
        float lastKeyTapAt = -9f;

        static bool IsTap(Command c) => c == Command.StrikeLeft || c == Command.StrikeRight || c == Command.KickLeft || c == Command.KickRight;
        static int TapSide(Command c) => c == Command.StrikeLeft || c == Command.KickLeft ? -1 : 1;
        static bool TapLow(Command c) => c == Command.KickLeft || c == Command.KickRight;

        void PushPair(Command a, Command b)
        {
            bool aLeft = TapSide(a) < 0;
            PairLeftLow = TapLow(aLeft ? a : b);
            PairRightLow = TapLow(aLeft ? b : a);
            Push(Command.Crossfire);
        }

        /// <summary>A tap just ended. If another thumb landed with it on his other side, they're one CROSSFIRE:
        /// held here until that one lifts (a tap counts on the lift, so a lone tap is never delayed: a pair is
        /// only waited for when the second thumb is already down). True if taken.</summary>
        /// <summary>Where the last tap was made (pixels), and when: whatever it was taken for (a man, a thing on the floor).</summary>
        public static Vector2 LastTap;
        public static float LastTapAt = -9f;
        /// <summary>The way the running finger last slid across.</summary>
        public static int AcrossDir = 1;

        bool TryPair(int id, Command c)
        {
            if (!IsTap(c) || !touchTime.TryGetValue(id, out var st)) return false;
            int side = TapSide(c);
            float now = UnityEngine.Time.unscaledTime;
            if (pend.on && pend.side == -side && Mathf.Abs(pend.start - st) < PairWindow)
            {
                pend.on = false;
                PushPair(pend.cmd, c);
                return true;
            }
            foreach (var kv in touchStart)
            {
                int o = kv.Key;
                if (o == id || o == stickId || o == crouchId || o == iaiId || consumed.Contains(o)) continue;
                if (holding.ContainsKey(o) && !(Capture && touchTime.TryGetValue(o, out var began) && began > StoryIntro.LessonStopAt)) continue;      // (a slow pair, in a lesson: still a pair)
                if (!touchTime.TryGetValue(o, out var ot) || Mathf.Abs(ot - st) > PairWindow) continue;
                int oside = Classic ? (kv.Value.x < Screen.width * 0.5f ? -1 : 1) : SideOf(kv.Value);     // (the same rule as the tap's own side)
                if (oside != -side) continue;
                pend = new PairTap { on = true, cmd = c, side = side, low = TapLow(c), start = st, endedAt = now, other = o };
                return true;
            }
            return false;
        }

        /// <summary>The other thumb didn't make a tap of it (or never lifted): the held tap goes on its own.</summary>
        void FlushPair()
        {
            if (!pend.on) return;
            if (UnityEngine.Time.unscaledTime - pend.endedAt > 0.3f || !touchStart.ContainsKey(pend.other)) { pend.on = false; Push(pend.cmd); }
        }

        /// <summary>A tap from the keys: a key each side pressed together is the two-thumb tap.</summary>
        void KeyTap(Command c)
        {
            float now = UnityEngine.Time.unscaledTime;
            if (IsTap(lastKeyTap) && now - lastKeyTapAt < 0.12f && TapSide(lastKeyTap) == -TapSide(c))
            {
                PushPair(lastKeyTap, c);
                lastKeyTap = Command.None;
                return;
            }
            lastKeyTap = c; lastKeyTapAt = now;
            Push(c);
        }

        void Enqueue(Command c)
        {
            if (queue.Count >= 3) queue.Dequeue();
            float keep = c == Command.ThrowWeapon && HeroArmed() ? ArmedThrowKeep : bufferSeconds;
            queue.Enqueue(new Pending { cmd = c, time = UnityEngine.Time.unscaledTime, keep = keep });
        }

        HeroController HeroCtl => hero != null ? hero.GetComponent<HeroController>() : null;

        /// <summary>Something in his hands to throw: a weapon, a bottle, a brick.</summary>
        bool HeroArmed()
        {
            var hc = HeroCtl;
            return hc != null && (hc.Style != FightStyle.Fists || hc.Carried != null);
        }

        void Push(Command c)
        {
            if (c == Command.None || TimeController.Paused) return;
            if (Capture) { Captured = c; return; }
            Pushed?.Invoke(c);
            Enqueue(c);
        }

        /// <summary>Which side of the hero a screen point is on.</summary>
        int SideOf(Vector2 screen)
        {
            if (Mathf.Abs(MoveAxis) > 0.3f) return MoveAxis > 0 ? 1 : -1;     // running: any tap strikes forward (its height: high or low)
            if (UnityEngine.Time.unscaledTime - runLetGoAt < Momentum) return runDir;   // just let go: still forward
            var cam = Camera.main;
            if (hero == null || cam == null) return screen.x < Screen.width * 0.5f ? -1 : 1;
            float hx = cam.WorldToScreenPoint(hero.position + Vector3.up * 0.8f).x;
            return screen.x < hx ? -1 : 1;
        }

        /// <summary>Switch scheme (for a future settings menu; no key is bound to it).</summary>
        public void ToggleScheme()
        {
            scheme = Classic ? ControlScheme.TwoThumb : ControlScheme.Classic;
            stickId = int.MinValue;
            holding.Clear();
        }

        Command Classify(Vector2 start, Vector2 end)
        {
            Vector2 d = end - start;
            float min = Screen.height * swipeFraction;
            if (d.magnitude < min)
            {
                LastTap = start; LastTapAt = UnityEngine.Time.unscaledTime;
                var thing = ThingAt(start);
                if (thing != null && EnemyAt(start) == null && !(Capture && StoryIntro.LessonOn)) {      // (a lesson's tap is never the thing under it)
                    InteractTarget = thing; return Command.Interact; }
                // tap high = punch, tap low = kick
                bool kick = start.y < Screen.height * kickLine;
                int side = Classic ? (start.x < Screen.width * 0.5f ? -1 : 1) : SideOf(start);
                // a tap on an enemy picks him: he is the target from now on, and this strike goes his way
                var picked = EnemyAt(start);
                if (picked != null) { TappedEnemy = picked; TappedAt = UnityEngine.Time.unscaledTime; }
                if (picked != null && hero != null)
                {
                    var hc = hero.GetComponent<HeroController>();
                    if (hc != null)
                    {
                        hc.LockOn(picked);
                        side = picked.transform.position.x >= hero.position.x ? 1 : -1;
                        // high or low is the same line as every other tap (one rule); only with a bottle or a
                        // knife in hand is a tap on him always the throw (the high tap)
                        bool bare = hc.Style == FightStyle.Fists && hc.Carried == null;
                        if (!bare) kick = false;
                    }
                }
                Tapped?.Invoke(start, kick, side);
                if (kick) return side < 0 ? Command.KickLeft : Command.KickRight;
                return side < 0 ? Command.StrikeLeft : Command.StrikeRight;
            }
            LastSwipeHigh = start.y >= Screen.height * kickLine;
            // a weapon in hand (the pipe, the katana, the knife): a swipe straight down throws it, as with anything in
            // his hands; every other line is a strike along it. Meeting a sword coming at him (the mirror parry, its
            // line within 45 degrees) comes first.
            if (Grammar == WeaponGrammar.Katana && Vector2.Angle(d, Vector2.down) <= ArmedThrowCone)
            {
                var hc = HeroCtl;
                if (hc != null && hc.Style != FightStyle.Fists && !hc.WouldParry(d.normalized)) return DownSwipe();
            }
            if (Grammar == WeaponGrammar.Katana)
            {
                // the katana: every swipe is a cut along its own line (its angle, wherever it is drawn)
                CutStart = start; CutEnd = end; CutVector = d.normalized;
                float dur = 0.15f;
                foreach (var kv in touchTime) if (touchStart.TryGetValue(kv.Key, out var s0) && s0 == start) dur = Mathf.Max(0.04f, UnityEngine.Time.unscaledTime - kv.Value);
                CutSpeed = d.magnitude / dur;
                CutWobble = 0f;
                if (LivePath.Count >= 3 && (LivePath[0] - start).sqrMagnitude < 4f)
                {
                    var n = new Vector2(-d.y, d.x) / d.magnitude;
                    float dev = 0f;
                    foreach (var q in LivePath) dev = Mathf.Max(dev, Mathf.Abs(Vector2.Dot(q - start, n)));
                    CutWobble = dev / d.magnitude;
                }
                return Command.Cut;
            }
            // up and to the side (between about 28 and 62 degrees): a jump that way
            float ang = Mathf.Atan2(d.y, Mathf.Abs(d.x)) * Mathf.Rad2Deg;
            if (d.y > 0f && ang > 28f && ang < 62f) return d.x < 0f ? Command.JumpLeft : Command.JumpRight;
            if (Mathf.Abs(d.y) > Mathf.Abs(d.x))
            {
                if (d.y > 0) return Command.JumpKick;
                return DownSwipe();
            }
            return d.x < 0 ? Command.DodgeLeft : Command.DodgeRight;
        }

        /// <summary>A tap read as a strike: where, low or high, which side (the training ground's pads light up).</summary>
        public static event System.Action<Vector2, bool, int> Tapped;

        /// <summary>The enemy under a screen point (pixels), if any: his body, with a generous
        /// margin for thumbs.</summary>
        public static Enemy EnemyAt(Vector2 screen)
        {
            var cam = Camera.main;
            if (cam == null) return null;
            float pad = Screen.height * 0.035f;
            Enemy best = null;
            float bestD = float.MaxValue;
            foreach (var e in Enemy.All)
            {
                if (!e.Alive || e.Fleeing || !e.Targetable) continue;
                var feet = cam.WorldToScreenPoint(e.transform.position);
                var head = cam.WorldToScreenPoint(e.transform.position + Vector3.up * 1.4f * e.transform.localScale.y);
                if (feet.z <= 0f) continue;
                float hgt = head.y - feet.y;
                float half = Mathf.Max(hgt * 0.32f, Screen.height * 0.03f) + pad;
                if (screen.x < feet.x - half || screen.x > feet.x + half || screen.y < feet.y - pad || screen.y > head.y + pad) continue;
                float d = Mathf.Abs(screen.x - feet.x) + Mathf.Abs(screen.y - (feet.y + head.y) * 0.5f) * 0.5f;
                if (d < bestD) { bestD = d; best = e; }
            }
            return best;
        }

        bool InStickZone(Vector2 p) => !Classic && p.x < Screen.width * stickZone;

        /// <summary>One swipe down throws the weapon in hand (or ducks); a second within half a second
        /// drops through the floor.</summary>
        Command DownSwipe()
        {
            float now = UnityEngine.Time.unscaledTime;
            if (now - lastDownSwipeAt < 0.45f) { lastDownSwipeAt = -9f; return Command.DropDown; }
            lastDownSwipeAt = now;
            return Command.ThrowWeapon;
        }

        static float ToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var d = b - a;
            float u = d.sqrMagnitude > 0.01f ? Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude) : 0f;
            return Vector2.Distance(p, a + d * u);
        }

        /// <summary>The nearest thing he can take (a keyboard's G).</summary>
        Component NearestThing()
        {
            var h = HeroCtl;
            if (h == null) return null;
            Component best = null;
            float bd = 4f;
            void Try(Component t)
            {
                if (t == null || !h.CanCollect(t) || Mathf.Abs(t.transform.position.y - h.transform.position.y) > 0.8f) return;
                float d = Mathf.Abs(t.transform.position.x - h.transform.position.x);
                if (d < bd) { bd = d; best = t; }
            }
            foreach (var w in WeaponPickup.All) Try(w);
            foreach (var t in Throwable.All) Try(t);
            return best;
        }

        /// <summary>A weapon lying on the floor, or a standing drum, under a screen point.</summary>
        public static Component ThingAt(Vector2 screen)
        {
            var cam = Camera.main;
            if (cam == null) return null;
            float pad = Screen.height * 0.05f;
            Component best = null;
            float bestD = float.MaxValue;
            // what he can take: anywhere along it, or on the arrow over it (with a man close by, only on the thing itself:
            // a tap there is a blow)
            var taker = AttackTokens.Hero;
            bool foe = false;
            if (taker != null)
                foreach (var e in Enemy.All)
                    if (e != null && e.Alive && !e.IsDown && Mathf.Abs(e.transform.position.x - taker.transform.position.x) < 2.5f) { foe = true; break; }
            void Offer(Component t, Vector3 mid, float half)
            {
                if (taker != null && !taker.CanCollect(t)) return;                  // (it can't be taken: the tap is a blow)
                Vector3 l = cam.WorldToScreenPoint(mid - Vector3.right * half), r = cam.WorldToScreenPoint(mid + Vector3.right * half);
                if (l.z <= 0f || r.z <= 0f) return;
                float dd = ToSegment(screen, l, r);
                if (!foe) dd = Mathf.Min(dd, ToSegment(screen, (l + r) * 0.5f, cam.WorldToScreenPoint(mid + Vector3.up * CollectMark.ArrowY)));
                if (dd < pad * (foe ? 1.2f : 1.7f) && dd < bestD) { bestD = dd; best = t; }
            }
            foreach (var w in WeaponPickup.All)
                if (w != null) Offer(w, w.transform.position, w.kind == FightStyle.Sword || w.kind == FightStyle.Pipe ? 0.36f : 0.08f);
            foreach (var sp in SetPiece.All)
            {
                if (sp == null || !sp.usable) continue;
                var c = cam.WorldToScreenPoint(sp.transform.position + Vector3.up * 0.8f);
                if (c.z <= 0f) continue;
                float dd = Vector2.Distance(screen, c);
                if (dd < pad * 2.0f && dd < bestD) { bestD = dd; best = sp; }
            }
            foreach (var tp in Throwable.All)
                if (tp != null && tp.Lying) Offer(tp, tp.transform.position + Vector3.up * 0.1f, 0.08f);
            foreach (var dr in OilDrum.All)
            {
                if (dr == null || !dr.Available || dr.Rolling) continue;
                var lo = cam.WorldToScreenPoint(new Vector3(dr.transform.position.x, dr.FloorY, dr.transform.position.z));
                var hi = cam.WorldToScreenPoint(new Vector3(dr.transform.position.x, dr.FloorY + OilDrum.Height, dr.transform.position.z));
                if (lo.z <= 0f) continue;
                float half = Mathf.Abs(hi.y - lo.y) * 0.4f + pad * 0.5f;
                if (screen.x < lo.x - half || screen.x > lo.x + half || screen.y < lo.y - pad * 0.5f || screen.y > hi.y + pad * 0.5f) continue;
                float dd = Mathf.Abs(screen.x - lo.x);
                if (dd < bestD) { bestD = dd; best = dr; }
            }
            return best;
        }

        /// <summary>Screen rects (pixels, origin bottom-left) owned by on-screen buttons: touches
        /// starting there are not fight input. Set each frame by the HUD.</summary>
        public static readonly System.Collections.Generic.List<Rect> Blocked = new System.Collections.Generic.List<Rect>();
        /// <summary>The last press on an on-screen button (pixels), for the HUD to act on.</summary>
        public static Vector2? LastButtonTap;
        /// <summary>The story's on-screen buttons (cleared by the story itself each repaint, so the HUD's own
        /// clearing can't race it).</summary>
        public static readonly System.Collections.Generic.List<Rect> BlockedStory = new System.Collections.Generic.List<Rect>();
        /// <summary>Block a GUI rect (GUI space: y down, divided by `scale`) for touches: flipped into screen pixels.</summary>
        public static void BlockGui(Rect r, float scale)
        {
            BlockedStory.Add(new Rect(r.x * scale, Screen.height - (r.y + r.height) * scale, r.width * scale, r.height * scale));
        }
        public static bool IsBlocked(Vector2 pos)
        {
            foreach (var r in Blocked) if (r.Contains(pos)) return true;
            foreach (var r in BlockedStory) if (r.Contains(pos)) return true;
            return false;
        }

        void TouchBegan(int id, Vector2 pos)
        {
            if (IsBlocked(pos)) { consumed.Add(id); LastButtonTap = pos; return; }
            if (id > SimId + 8 || id < SimId - 8) { liveId = id; LivePath.Clear(); LivePath.Add(pos); LiveEndAt = -1f; }
            if (TimeController.Paused) { consumed.Add(id); return; }
            AnyPressThisFrame = true;
            if (Capture && StoryIntro.LookOn) { RealPressAt = UnityEngine.Time.unscaledTime; consumed.Add(id); return; }      // (a touch to go on: its lift mustn't be a blow)
            if (InStickZone(pos) && stickId == int.MinValue)
            {
                stickId = id;
                stickOrigin = stickNow = pos;
                stickFlicked = false;
                return;
            }
            float now = UnityEngine.Time.unscaledTime;
            // the arcade's two-finger RAMPAGE (two fingers down together). Never in the story: there, two thumbs
            // at once are CROSSFIRE, read when they lift (TryPair). (This used to swallow both thumbs here, on
            // the way down, so CROSSFIRE never arrived, not even from the training ground's demo fingers.)
            if (StoryIntro.Instance == null)
                foreach (var kv in touchTime)
                {
                    if (kv.Key != id && kv.Key != stickId && now - kv.Value < 0.15f && !consumed.Contains(kv.Key))
                    {
                        consumed.Add(kv.Key);
                        consumed.Add(id);
                        Push(Command.Rampage);
                        break;
                    }
                }
            touchStart[id] = pos;
            touchTime[id] = now;
            stroke[id] = new List<Vector2> { pos };
            // a tap, and straight away a press on the same half: if it's held (a moment, not a quick tap: quick
            // taps are a punch string), it's a RUN that way
            int half = pos.x < Screen.width * 0.5f ? -1 : 1;
            if (Classic && !consumed.Contains(id) && now - lastTapAt < RunGap && half == lastTapHalf) { runMaybe.Add(id); lastTapAt = -9f; }
            // (a press that follows a tap on its half is the run's: tap, then hold runs even with the thumb over him)
            if (Grammar == WeaponGrammar.Katana && iaiId == int.MinValue && !runMaybe.Contains(id) && OnHero(pos)) { iaiId = id; iaiFrom = pos; }
        }

#if ENABLE_INPUT_SYSTEM
        /// <summary>The katana on a keyboard (for testing): U kesa ↘, I down ↓, O rising diagonal ↗, J level towards →,
        /// K rising ↑, L retreat ←, hold SPACE for the iai and let go for the draw (towards).</summary>
        void KatanaKeys(Keyboard kb)
        {
            int f = hero != null && hero.localScale.x < 0f ? -1 : 1;
            var hc = hero != null ? hero.GetComponent<HeroController>() : null;
            if (hc != null) f = hc.Facing;
            void K(Vector2 v) { CutVector = new Vector2(v.x * f, v.y).normalized; CutStart = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f); CutEnd = CutStart + CutVector * Screen.height * 0.25f; CutSpeed = 3000f; CutWobble = 0f; Push(Command.Cut); }
            if (kb.uKey.wasPressedThisFrame) K(new Vector2(1f, -1f));
            if (kb.iKey.wasPressedThisFrame) K(new Vector2(0.05f, -1f));
            if (kb.oKey.wasPressedThisFrame) K(new Vector2(1f, 1f));
            if (kb.jKey.wasPressedThisFrame) K(new Vector2(1f, 0f));
            if (kb.kKey.wasPressedThisFrame) K(new Vector2(0.05f, 1f));
            if (kb.lKey.wasPressedThisFrame) K(new Vector2(-1f, 0f));
            if (kb.spaceKey.wasPressedThisFrame) { IaiHolding = true; Push(Command.IaiHold); }
            if (kb.spaceKey.wasReleasedThisFrame && IaiHolding)
            {
                IaiHolding = false;
                CutVector = new Vector2(f, 0f); CutStart = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f); CutEnd = CutStart + CutVector * Screen.height * 0.5f; CutSpeed = 4000f;
                Push(Command.IaiDraw);
            }
        }
#endif

        /// <summary>A screen point on the hero himself (his body, a generous circle round the chest).</summary>
        bool OnHero(Vector2 screen)
        {
            var cam = Camera.main;
            if (hero == null || cam == null) return false;
            var c = cam.WorldToScreenPoint(hero.position + Vector3.up * 0.8f);
            return c.z > 0f && Vector2.Distance(screen, c) < Screen.height * 0.09f;
        }

        // ---------------------------------------------------------------- the roll's stroke
        /// <summary>Each finger's own path since it went down (pixels).</summary>
        readonly Dictionary<int, List<Vector2>> stroke = new Dictionary<int, List<Vector2>>();
        const float CornerSeconds = 0.6f, CornerLeg = 0.05f, CornerBulge = 0.2f;

        /// <summary>The stroke that ends here was one quick corner, down and then to the side: -1 left, 1 right (0: it wasn't).
        /// Rounded by a thumb it still counts; a slow one is the crouch and its creep, a slant is a cut, a straight one a swipe.</summary>
        int Corner(int id, Vector2 end)
        {
            if (HeroHolding || !stroke.TryGetValue(id, out var p) || p.Count < 2 || !touchTime.TryGetValue(id, out var t0)) return 0;
            if (UnityEngine.Time.unscaledTime - t0 > CornerSeconds) return 0;
            var a = p[0];
            var d = end - a;
            float L = d.magnitude, leg = Screen.height * CornerLeg;
            if (L < leg) return 0;
            // the corner: the point furthest off the straight line from start to end
            var n = new Vector2(-d.y, d.x) / L;
            float far = 0f;
            var k = a;
            foreach (var q in p) { float off = Mathf.Abs(Vector2.Dot(q - a, n)); if (off > far) { far = off; k = q; } }
            if (far < L * CornerBulge) return 0;
            Vector2 down = k - a, side = end - k;
            if (down.magnitude < leg || side.magnitude < leg) return 0;
            if (Vector2.Angle(down, Vector2.down) > 38f) return 0;
            float rise = Mathf.Atan2(side.y, Mathf.Abs(side.x)) * Mathf.Rad2Deg;             // (a thumb's sweep to the side often climbs)
            if (rise < -36f || rise > 48f) return 0;
            return side.x < 0f ? -1 : 1;
        }

        void TouchMoved(int id, Vector2 pos)
        {
            if (stroke.TryGetValue(id, out var sp) && sp.Count < 160 && (pos - sp[sp.Count - 1]).sqrMagnitude > 9f) sp.Add(pos);
            if (id == liveId && LivePath.Count < 80 && (LivePath.Count == 0 || (pos - LivePath[LivePath.Count - 1]).sqrMagnitude > 9f)) LivePath.Add(pos);
            if (id == crouchId) { crouchNow = pos; return; }
            if (id == iaiId)
            {
                // a still press on the hero becomes the iai hold; one that moves off fast is just a cut
                if (!IaiHolding && touchTime.TryGetValue(id, out var t0))
                {
                    if ((pos - iaiFrom).magnitude > Screen.height * swipeFraction) { iaiId = int.MinValue; return; }
                    if (UnityEngine.Time.unscaledTime - t0 > 0.22f) { IaiHolding = true; Push(Command.IaiHold); }
                }
                return;
            }
            if (Classic)
            {
                // the running finger: a quick slide, still held, is a running attack
                if (holding.ContainsKey(id) && !consumed.Contains(id)) { RunSlide(id, pos); return; }
                // (a lesson's next step, made with the thumb still down from the last: the press that caught his arm, then the flick)
                if (Capture && StoryIntro.LessonOn && consumed.Contains(id) && touchStart.ContainsKey(id)) { RunSlide(id, pos); return; }
                // a still press held a moment becomes a run towards that half of the screen
                if (holding.ContainsKey(id) || consumed.Contains(id)) return;
                if (!touchStart.TryGetValue(id, out var s0) || !touchTime.TryGetValue(id, out var t0)) return;
                // a swipe down that stays held: the crouch (no swipe fires when it is let go)
                var dd0 = pos - s0;
                // a press held on a man who is swinging: catch his punch (the hero decides if he can)
                if (Grammar == WeaponGrammar.Fists && !HeroHolding && UnityEngine.Time.unscaledTime - t0 > 0.12f && dd0.magnitude < Screen.height * swipeFraction)
                {
                    var swinger = EnemyAt(s0);
                    if (swinger != null && (swinger.Telegraphing || swinger.Engaged)) { HeldEnemy = swinger; LastTap = s0; LastTapAt = UnityEngine.Time.unscaledTime; consumed.Add(id); Push(Command.HoldOn); return; }
                }
                // (armed, every swipe is a strike, so the crouch is a swipe down whose finger then comes to rest
                // for a moment: a swipe down that lifts stays the overhead)
                if (!restPos.TryGetValue(id, out var rp) || (pos - rp).sqrMagnitude > 100f) { restPos[id] = pos; restAt[id] = UnityEngine.Time.unscaledTime; }
                bool rested = UnityEngine.Time.unscaledTime - restAt[id] > 0.2f;
                if ((Grammar == WeaponGrammar.Fists || (Grammar == WeaponGrammar.Katana && rested)) && !HeroHolding && crouchId == int.MinValue
                    && -dd0.y > Screen.height * swipeFraction && -dd0.y > Mathf.Abs(dd0.x) * 1.2f && UnityEngine.Time.unscaledTime - t0 > 0.16f)
                {
                    crouchId = id;
                    crouchAnchor = crouchNow = pos;
                    consumed.Add(id);
                    return;
                }
                if (UnityEngine.Time.unscaledTime - t0 > (runMaybe.Contains(id) ? RunHold : holdToRun) && (pos - s0).magnitude < Screen.height * swipeFraction)
                {
                    // the chain in hand and the press is on a man: drag him in instead of running
                    var on = HoldOnArmed ? EnemyAt(s0) : null;
                    if (on != null) { HeldEnemy = on; consumed.Add(id); Push(Command.HoldOn); return; }
                    holding[id] = s0.x < Screen.width * 0.5f ? -1 : 1;
                    if (runMaybe.Remove(id)) runId = id;                    // tap, then hold: a run
                }
                return;
            }
            if (id != stickId) return;
            stickNow = pos;
            // flick up on the stick = jump (once per flick)
            float up = (stickNow.y - stickOrigin.y) / Screen.height;
            if (!stickFlicked && up > swipeFraction) { stickFlicked = true; Push(Command.JumpKick); }
            if (up < swipeFraction * 0.4f) stickFlicked = false;
        }

        // ---------------------------------------------------------------- the running finger's slide
        /// <summary>How far the running finger must slide (a part of the screen's height), within how long (s), and the
        /// angle off level (degrees) past which it reads as up or down rather than across.</summary>
        const float RunSlideFraction = 0.07f, RunSlideWindow = 0.25f, RunSlideCone = 25f, RunSlideRearm = 0.35f;
        readonly Dictionary<int, List<(Vector2 p, float t)>> slideTrace = new Dictionary<int, List<(Vector2 p, float t)>>();
        float runSlideReadyAt;

        /// <summary>The finger holding the run slid quickly without lifting: up = RunUp (the flying knee), across =
        /// RunAcross (the superman punch), down = RunDown (the slide tackle). Either way across counts. A thumb
        /// drifting while it holds is not a slide: only the last RunSlideWindow seconds of its path count.</summary>
        void RunSlide(int id, Vector2 pos)
        {
            float now = UnityEngine.Time.unscaledTime;
            if (!slideTrace.TryGetValue(id, out var tr)) slideTrace[id] = tr = new List<(Vector2 p, float t)>();
            tr.Add((pos, now));
            // keep one point from before the window: where the finger was when it began (a still finger included)
            while (tr.Count >= 2 && now - tr[1].t > RunSlideWindow) tr.RemoveAt(0);
            if (now < runSlideReadyAt || tr.Count < 2) return;
            var d = pos - tr[0].p;
            if (d.magnitude < Screen.height * RunSlideFraction) return;
            float ang = Mathf.Atan2(d.y, Mathf.Abs(d.x)) * Mathf.Rad2Deg;
            AcrossDir = d.x < 0f ? -1 : 1;
            if (Capture && StoryIntro.LessonOn) { CutVector = d.normalized; LastSwipeHigh = tr[0].p.y >= Screen.height * kickLine; }      // (a lesson may read it as the swipe it is: StoryLessons.Unslid)
            Push(ang > RunSlideCone ? Command.RunUp : ang < -RunSlideCone ? Command.RunDown : Command.RunAcross);
            tr.Clear();
            runSlideReadyAt = now + RunSlideRearm;
        }

        void TouchEnded(int id, Vector2 pos)
        {
            slideTrace.Remove(id);
            int corner = Corner(id, pos);
            stroke.Remove(id);
            if (id == liveId) { LivePath.Add(pos); LiveEndAt = UnityEngine.Time.unscaledTime; liveId = int.MinValue; }
            if (id == crouchId)
            {
                // (bare-handed, the crouch has begun by the corner: he's on his way down already)
                crouchId = int.MinValue; consumed.Remove(id); touchStart.Remove(id); touchTime.Remove(id);
                if (corner != 0) Push(corner < 0 ? Command.RollLeft : Command.RollRight);
                return;
            }
            if (id == stickId) { stickId = int.MinValue; return; }
            if (id == iaiId)
            {
                iaiId = int.MinValue;
                if (IaiHolding)
                {
                    IaiHolding = false;
                    var dd = pos - iaiFrom;
                    if (dd.magnitude > Screen.height * swipeFraction)
                    {
                        CutStart = iaiFrom; CutEnd = pos; CutVector = dd.normalized; CutSpeed = 4000f;
                        Push(Command.IaiDraw);
                    }
                    else Push(Command.IaiCancel);
                    consumed.Remove(id); touchStart.Remove(id); touchTime.Remove(id);
                    return;
                }
            }
            runMaybe.Remove(id); restPos.Remove(id); restAt.Remove(id);
            // a slow tap or a slow swipe, begun with the world stopped for a lesson: there's nowhere to walk, so it's what it looks like
            // (a thumb that was down before the stop is only let go; one already read as a slide, RunSlide, has had its answer)
            if (Capture && holding.ContainsKey(id) && !consumed.Contains(id) && touchStart.TryGetValue(id, out var ls) && touchTime.TryGetValue(id, out var lt)
                && lt > StoryIntro.LessonStopAt && runSlideReadyAt - RunSlideRearm < lt)
            {
                var c = corner < 0 ? Command.RollLeft : corner > 0 ? Command.RollRight : Classify(ls, pos);
                if (!TryPair(id, c)) Push(c);
            }
            if (holding.Remove(id)) { if (id == runId) runId = int.MinValue; consumed.Remove(id); touchStart.Remove(id); touchTime.Remove(id); return; }
            if (!consumed.Remove(id) && touchStart.TryGetValue(id, out var s))
            {
                var c = corner < 0 ? Command.RollLeft : corner > 0 ? Command.RollRight : Classify(s, pos);
                if (!TryPair(id, c)) Push(c);
                // a tap: held again on the same side straight after, it's a run (a tap that landed on a thing too: a
                // lying weapon, a stone, the telescope, a bell rope, swallowed the run's tap and the hold only walked)
                if (c == Command.Interact || c == Command.StrikeLeft || c == Command.StrikeRight || c == Command.KickLeft || c == Command.KickRight || c == Command.StrikeForward || c == Command.KickForward)
                { lastTapAt = UnityEngine.Time.unscaledTime; lastTapHalf = s.x < Screen.width * 0.5f ? -1 : 1; }
            }
            touchStart.Remove(id);
            touchTime.Remove(id);
        }

        /// <summary>Classic keys: a press of A/D strikes that way at once; keep holding to run.</summary>
        void ClassicKeys(bool left, bool right, bool leftDown, bool rightDown)
        {
            float now = UnityEngine.Time.unscaledTime;
            // tap the key, then press it again and hold: RUN (the second press doesn't strike)
            foreach (var (down, side) in new[] { (leftDown, -1), (rightDown, 1) })
            {
                if (!down) continue;
                keySide = side;
                keyRun = now - keyUpAt < RunGap && keyUpSide == side;          // the second press: held, it's a run
                KeyTap(side < 0 ? Command.StrikeLeft : Command.StrikeRight);
                keyDownAt = now;
            }
            if (!left && !right)
            {
                // let go: a short press was a tap (a run may follow it)
                if (keyDownAt >= 0f && now - keyDownAt <= holdToRun) { keyUpAt = now; keyUpSide = keySide; }
                keyDownAt = -1f; keyRun = false;
                return;
            }
            if (keyDownAt >= 0f && now - keyDownAt > holdToRun)
                keyAxis = (right ? 1f : 0f) - (left ? 1f : 0f);
        }

        // ---------------------------------------------------------------- the demo finger
        /// <summary>The training ground's demonstrations: real touches, mouse and keys are ignored and the
        /// two virtual fingers below are read instead, through the very same gesture code, so the finger
        /// the player watches is exactly what moves the hero.</summary>
        public static bool Demo;
        public struct SimFinger { public bool down; public Vector2 pos; }
        public static readonly SimFinger[] Sim = new SimFinger[2];
        readonly bool[] simWas = new bool[2];
        const int SimId = -1000;

        /// <summary>Let go of every real finger (a demonstration takes over the hands).</summary>
        public void ReleaseReal()
        {
            slideTrace.Clear();
            stroke.Clear();
            holding.Clear();
            touchStart.Clear();
            touchTime.Clear();
            consumed.Clear();
            crouchId = int.MinValue;
            stickId = int.MinValue;
            iaiId = int.MinValue;
            queue.Clear();
        }

        /// <summary>Take the demo fingers away without letting go: no tap or swipe is read from them.</summary>
        public void CancelSim()
        {
            for (int i = 0; i < Sim.Length; i++)
            {
                int id = SimId - i;
                if (simWas[i])
                {
                    holding.Remove(id); touchStart.Remove(id); touchTime.Remove(id); consumed.Remove(id); slideTrace.Remove(id);
                    if (crouchId == id) crouchId = int.MinValue;
                }
                simWas[i] = false;
                Sim[i].down = false;
            }
            queue.Clear();
        }

#if ENABLE_INPUT_SYSTEM
        void DemoPress(Vector2 pos)
        {
            if (IsBlocked(pos)) LastButtonTap = pos;
            else RealPressAt = UnityEngine.Time.unscaledTime;
        }
#endif

        void UpdateSim()
        {
            for (int i = 0; i < Sim.Length; i++)
            {
                var f = Sim[i];
                int id = SimId - i;
                if (f.down && !simWas[i]) TouchBegan(id, f.pos);
                else if (f.down) TouchMoved(id, f.pos);
                else if (simWas[i]) TouchEnded(id, f.pos);
                simWas[i] = f.down;
            }
        }

        void Update()
        {
            AnyPressThisFrame = false;
            keyAxis = 0f;
            FlushPair();
            UpdateSim();
            // while the demonstration has the hands, a real press is still a press on a button (the HUD's pause and ?
            // read LastButtonTap, which only TouchBegan wrote, so they did nothing during WATCH); anywhere else it
            // only pulses WATCH's bars
#if ENABLE_INPUT_SYSTEM
            if (Demo)
            {
                foreach (var t in ETouch.activeTouches)
                    if (t.phase == UnityEngine.InputSystem.TouchPhase.Began) DemoPress(t.screenPosition);
                var dm = Mouse.current;
                if (dm != null && dm.leftButton.wasPressedThisFrame && ETouch.activeTouches.Count == 0) DemoPress(dm.position.ReadValue());
            }
#endif
            if (!Demo) {
#if ENABLE_INPUT_SYSTEM
            foreach (var t in ETouch.activeTouches)
            {
                int id = t.touchId;
                switch (t.phase)
                {
                    case UnityEngine.InputSystem.TouchPhase.Began: TouchBegan(id, t.screenPosition); break;
                    case UnityEngine.InputSystem.TouchPhase.Moved:
                    case UnityEngine.InputSystem.TouchPhase.Stationary: TouchMoved(id, t.screenPosition); break;
                    case UnityEngine.InputSystem.TouchPhase.Ended:
                    case UnityEngine.InputSystem.TouchPhase.Canceled: TouchEnded(id, t.screenPosition); break;
                }
            }
            var mouse = Mouse.current;
            if (mouse != null && ETouch.activeTouches.Count == 0)
            {
                var mp = mouse.position.ReadValue();
                if (mouse.leftButton.wasPressedThisFrame) TouchBegan(-1, mp);
                else if (mouse.leftButton.isPressed) TouchMoved(-1, mp);
                if (mouse.leftButton.wasReleasedThisFrame) TouchEnded(-1, mp);
            }
            var kb = Keyboard.current;
            if (kb != null)
            {
                bool left = kb.aKey.isPressed || kb.leftArrowKey.isPressed, right = kb.dKey.isPressed || kb.rightArrowKey.isPressed;
                bool leftDown = kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame;
                bool rightDown = kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame;
                keyCrouch = kb.cKey.isPressed;
                keyCrouchAxis = keyCrouch ? (right ? 1f : 0f) - (left ? 1f : 0f) : 0f;
                if (Grammar == WeaponGrammar.Katana) KatanaKeys(kb);
                if (Classic)
                {
                    if (keyCrouch) { left = right = leftDown = rightDown = false; }
                    ClassicKeys(left, right, leftDown, rightDown);
                    if (kb.zKey.wasPressedThisFrame) KeyTap(Command.KickLeft);
                    if (kb.xKey.wasPressedThisFrame) KeyTap(Command.KickRight);
                    bool lowHeld = kb.zKey.isPressed || kb.xKey.isPressed;
                    if (kb.zKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame) lowKeyAt = UnityEngine.Time.unscaledTime;
                    else if (!lowHeld) lowKeyAt = -1f;
                    // running (A / D held): W, S and the dodge key the way he runs are the running finger's slides
                    int runK = Mathf.Abs(MoveAxis) > 0.3f ? (MoveAxis > 0 ? 1 : -1) : 0;
                    if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)
                        Push(runK != 0 ? Command.RunUp : kb.aKey.isPressed || kb.leftArrowKey.isPressed ? Command.JumpLeft : kb.dKey.isPressed || kb.rightArrowKey.isPressed ? Command.JumpRight : Command.JumpKick);
                    if (runK != 0) AcrossDir = runK < 0 ? -1 : 1;
                    if (kb.qKey.wasPressedThisFrame) Push(runK < 0 ? Command.RunAcross : Command.DodgeLeft);
                    if (kb.eKey.wasPressedThisFrame) Push(runK > 0 ? Command.RunAcross : Command.DodgeRight);
                    if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) Push(runK != 0 ? Command.RunDown : DownSwipe());
                    if (kb.fKey.wasPressedThisFrame) Push(Command.ThrowWeapon);
                    if (kb.gKey.wasPressedThisFrame)
                    {
                        var near = NearestThing();
                        if (near != null) { InteractTarget = near; Push(Command.Interact); }
                    }
                    if (kb.vKey.wasPressedThisFrame)
                    {
                        // the roll: the way A / D is held, else the way he faces
                        var hv = HeroCtl;
                        int side = kb.aKey.isPressed || kb.leftArrowKey.isPressed ? -1 : kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1 : hv != null ? hv.Facing : 1;
                        Push(side < 0 ? Command.RollLeft : Command.RollRight);
                    }
                    if (Grammar != WeaponGrammar.Katana && kb.spaceKey.wasPressedThisFrame) Push(Command.Rampage);
                }
                else
                {
                    if (left) keyAxis -= 1f;
                    if (right) keyAxis += 1f;
                    if (kb.jKey.wasPressedThisFrame) Push(Command.StrikeForward);
                    if (kb.kKey.wasPressedThisFrame) Push(Command.KickForward);
                    if (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) Push(Command.JumpKick);
                    if (kb.lKey.wasPressedThisFrame || kb.leftShiftKey.wasPressedThisFrame) Push(Command.DodgeForward);
                    if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame) Push(Command.ThrowWeapon);
                    if (kb.eKey.wasPressedThisFrame) Push(Command.Rampage);
                }
                if (kb.rKey.wasPressedThisFrame) Push(Command.Restart);
                if (kb.tKey.wasPressedThisFrame) Push(Command.LockNext);
                if (kb.tabKey.wasPressedThisFrame) Push(Command.CycleStyle);
                if (kb.digit1Key.wasPressedThisFrame) Push(Command.StyleFists);
                if (kb.digit2Key.wasPressedThisFrame) Push(Command.StyleSword);
                if (kb.digit3Key.wasPressedThisFrame) Push(Command.StyleGun);
                if (kb.anyKey.wasPressedThisFrame) AnyPressThisFrame = true;
            }
#else
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                switch (t.phase)
                {
                    case UnityEngine.TouchPhase.Began: TouchBegan(t.fingerId, t.position); break;
                    case UnityEngine.TouchPhase.Moved:
                    case UnityEngine.TouchPhase.Stationary: TouchMoved(t.fingerId, t.position); break;
                    case UnityEngine.TouchPhase.Ended:
                    case UnityEngine.TouchPhase.Canceled: TouchEnded(t.fingerId, t.position); break;
                }
            }
            if (Input.touchCount == 0)
            {
                Vector2 mp = Input.mousePosition;
                if (Input.GetMouseButtonDown(0)) TouchBegan(-1, mp);
                else if (Input.GetMouseButton(0)) TouchMoved(-1, mp);
                if (Input.GetMouseButtonUp(0)) TouchEnded(-1, mp);
            }
            bool left = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow), right = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
            bool leftDown = Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow);
            bool rightDown = Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow);
            if (Classic)
            {
                ClassicKeys(left, right, leftDown, rightDown);
                if (Input.GetKeyDown(KeyCode.Z)) KeyTap(Command.KickLeft);
                if (Input.GetKeyDown(KeyCode.X)) KeyTap(Command.KickRight);
                if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) Push(Command.JumpKick);
                if (Input.GetKeyDown(KeyCode.Q)) Push(Command.DodgeLeft);
                if (Input.GetKeyDown(KeyCode.E)) Push(Command.DodgeRight);
                if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.F)) Push(Command.ThrowWeapon);
                if (Input.GetKeyDown(KeyCode.Space)) Push(Command.Rampage);
            }
            else
            {
                if (left) keyAxis -= 1f;
                if (right) keyAxis += 1f;
                if (Input.GetKeyDown(KeyCode.J)) Push(Command.StrikeForward);
                if (Input.GetKeyDown(KeyCode.K)) Push(Command.KickForward);
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) Push(Command.JumpKick);
                if (Input.GetKeyDown(KeyCode.L) || Input.GetKeyDown(KeyCode.LeftShift)) Push(Command.DodgeForward);
                if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.F)) Push(Command.ThrowWeapon);
                if (Input.GetKeyDown(KeyCode.E)) Push(Command.Rampage);
            }
            if (Input.GetKeyDown(KeyCode.R)) Push(Command.Restart);
            if (Input.GetKeyDown(KeyCode.T)) Push(Command.LockNext);
            if (Input.GetKeyDown(KeyCode.Tab)) Push(Command.CycleStyle);
            if (Input.GetKeyDown(KeyCode.Alpha1)) Push(Command.StyleFists);
            if (Input.GetKeyDown(KeyCode.Alpha2)) Push(Command.StyleSword);
            if (Input.GetKeyDown(KeyCode.Alpha3)) Push(Command.StyleGun);
            if (Input.anyKeyDown) AnyPressThisFrame = true;
#endif
            }
            // the stick: horizontal travel → run speed (with a small dead zone)
            float axis = keyAxis;
            foreach (var kv in holding) axis = kv.Value;   // classic: a held press runs
            if (stickId != int.MinValue)
            {
                float dx = (stickNow.x - stickOrigin.x) / (Screen.height * stickRange);
                axis = Mathf.Abs(dx) < 0.15f ? 0f : Mathf.Clamp(dx, -1f, 1f);
            }
            if (Mathf.Abs(MoveAxis) > 0.3f && Mathf.Abs(axis) <= 0.3f) { runDir = MoveAxis > 0 ? 1 : -1; runLetGoAt = UnityEngine.Time.unscaledTime; }
            MoveAxis = axis;
            // the creep while crouched
            float ca = keyCrouchAxis;
            if (crouchId != int.MinValue)
            {
                float cx = (crouchNow.x - crouchAnchor.x) / (Screen.height * 0.08f);
                ca = Mathf.Abs(cx) < 0.2f ? 0f : Mathf.Clamp(cx, -1f, 1f);
            }
            CrouchAxis = ca;
            // which height a held press is at
            int hh = 0;
            foreach (var kv in holding)
                if (touchStart.TryGetValue(kv.Key, out var hs)) hh = hs.y >= Screen.height * kickLine ? 1 : 2;
            if (keyDownAt >= 0f && UnityEngine.Time.unscaledTime - keyDownAt > holdToRun) hh = 1;
            if (lowKeyAt >= 0f && UnityEngine.Time.unscaledTime - lowKeyAt > holdToRun) hh = 2;
            HoldHeight = hh;
        }
    }
}
