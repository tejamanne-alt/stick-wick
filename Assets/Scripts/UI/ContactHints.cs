using UnityEngine;

namespace ProjectInk
{
    /// <summary>Story mode: teaches the CONTACT moves in the fight itself, at the moment each one is
    /// possible, until the player has used it a couple of times (remembered between runs).
    ///   PARRY    a bare-handed man winding up close: "TAP HIM NOW"
    ///   GRAB     a man in arm's reach: "SWIPE AT HIM"
    ///   CLINCH   holding a man: the list of what each gesture does
    ///   STRINGS  once, when the first fight starts: the named combos
    /// Same look as the subtitles: a dark panel, white words, the game's red bar.</summary>
    public class ContactHints : MonoBehaviour
    {
        HeroController hero;
        GUIStyle head, line, keys;
        int parries, grabs, throws;
        float stringsUntil = -1f, firstSeen = -1f;
        bool stringsShown;

        static readonly Color Panel = new Color(0f, 0f, 0f, 0.72f);
        static readonly Color Red = new Color(0.8f, 0.06f, 0.07f);
        static Texture2D white;

        const string KeyP = "contact_parries", KeyG = "contact_grabs", KeyT = "contact_throws", KeyS = "contact_strings";

        void Awake()
        {
            hero = GetComponent<HeroController>();
            parries = PlayerPrefs.GetInt(KeyP, 0);
            grabs = PlayerPrefs.GetInt(KeyG, 0);
            throws = PlayerPrefs.GetInt(KeyT, 0);
            stringsShown = PlayerPrefs.GetInt(KeyS, 0) > 0;
        }

        void OnEnable() { HeroController.Did += OnDid; }
        void OnDisable() { HeroController.Did -= OnDid; }

        void OnDid(string what)
        {
            if (what == "parry") { parries++; PlayerPrefs.SetInt(KeyP, parries); }
            else if (what == "clinch") { grabs++; PlayerPrefs.SetInt(KeyG, grabs); }
            else if (what == "throw") { throws++; PlayerPrefs.SetInt(KeyT, throws); }
        }

        bool Showing
        {
            get
            {
                var s = StoryIntro.Instance;
                // (never in the training ground: its lessons teach these very moves, and the card sat on its buttons)
                // (nor while a lesson has stopped the fight: StoryLessons)
                return s != null && !s.HideHud && !s.InTraining && !StoryIntro.LessonOn && hero != null && hero.Contact && hero.Alive && !hero.CinematicLock && !TimeController.Paused;
            }
        }

        void OnGUI()
        {
            if (!Showing) return;
            if (white == null) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }
            float k = Screen.height / 720f;
            if (head == null)
            {
                var display = HudGUI.Display != null ? HudGUI.Display : Resources.Load<Font>("Fonts/BebasNeue-Regular");
                var body = HudGUI.Body != null ? HudGUI.Body : Resources.Load<Font>("Fonts/BarlowCondensed-SemiBold");
                head = new GUIStyle { font = display, alignment = TextAnchor.MiddleCenter };
                line = new GUIStyle { font = body, alignment = TextAnchor.MiddleLeft };
                keys = new GUIStyle { font = body, alignment = TextAnchor.MiddleCenter };
                head.normal.textColor = Color.white;
                line.normal.textColor = Color.white;
                keys.normal.textColor = new Color(1f, 1f, 1f, 0.55f);
            }
            head.fontSize = Mathf.RoundToInt(30 * k);
            line.fontSize = Mathf.RoundToInt(19 * k);
            keys.fontSize = Mathf.RoundToInt(14 * k);

            // the clinch: what each gesture does
            if (hero.InClinch && throws < 3 && StoryIntro.Taught("clinch") && hero.body != null && hero.body.Has("plum_knee"))
            {
                string[] rows =
                {
                    "TAP HIGH  ·  knee   (x3: THE PLUM)",
                    "TAP LOW  ·  knee to the thigh   (x2: sweep · then high: headbutt)",
                    "HOLD HIGH  ·  guillotine (keep holding)",
                    "HOLD LOW  ·  lift him · then swipe where he lands",
                    "SWIPE AT HIM  ·  reap him down in front",
                    "SWIPE AWAY  ·  over you: high = shoulder, low = hip",
                    "SWIPE UP  ·  suplex      SWIPE DOWN  ·  DDT",
                    "TAP BEHIND YOU  ·  shove (then tap low: push kick)",
                };
                Card("THE CLINCH", rows, "keys:  A / D punch (hold: high)   Z / X kick (hold: low)   Q / E swipe   W up   S down", k);
                return;
            }
            if (hero.InClinch && throws < 3 && StoryIntro.Taught("clinch"))
            {
                string[] rows =
                {
                    "TAP HIGH  ·  knee  (third: headbutt)",
                    "TAP LOW  ·  leg sweep",
                    "SWIPE AT HIM  ·  hip throw",
                    "SWIPE AWAY  ·  shoulder throw, over you",
                    "SWIPE UP  ·  suplex   (worn down: body slam)",
                    "SWIPE DOWN  ·  DDT",
                    "TAP BEHIND YOU  ·  shove him off",
                };
                Card("THE CLINCH", rows, "keys:  A / D punch   Z / X kick   Q / E swipe   W up   S down", k);
                return;
            }

            if (firstSeen < 0f && AnyEnemyNear(6f)) firstSeen = Time.unscaledTime;
            // (the story teaches the strings one at a time, as they come up)
            if (!stringsShown && StoryIntro.Taught("kicks") && firstSeen > 0f && Time.unscaledTime - firstSeen > 1.2f)
            {
                stringsShown = true;
                stringsUntil = Time.unscaledTime + 6.5f;
                PlayerPrefs.SetInt(KeyS, 1);
            }
            if (Time.unscaledTime < stringsUntil)
            {
                string[] rows =
                {
                    "P P P P  ·  jab, cross, hook, ELBOW",
                    "K K K  ·  low kick, roundhouse, SIDE KICK",
                    "P P K  ·  one-two, HIGH KICK",
                    "K P P  ·  low kick, lunge punch, REVERSE PUNCH",
                    "P K P  ·  jab, low kick, PALM HEEL",
                };
                Card("COMBOS   ·   P = TAP HIGH   K = TAP LOW", rows, null, k, true);
                return;
            }

            var e = Nearest(1.9f, out float gap);
            if (e == null) return;
            // a reminder of what he's been shown, the next times it comes up
            if (parries < 2 && StoryIntro.Taught("parry") && e.Parryable && gap < 1.8f) { Banner("TAP HIM NOW", "PARRY", k); return; }
            if (grabs < 2 && StoryIntro.Taught("grab") && hero.Free && e.CanBeHeld && !e.Telegraphing && gap < 1.4f) { Banner("SWIPE AT HIM", "GRAB", k); return; }
        }

        bool AnyEnemyNear(float r) => Nearest(r, out _) != null;

        Enemy Nearest(float range, out float gap)
        {
            gap = float.MaxValue;
            Enemy best = null;
            foreach (var e in Enemy.All)
            {
                if (e == null || !e.Targetable) continue;
                float d = Mathf.Abs(e.transform.position.x - hero.transform.position.x);
                if (Mathf.Abs(e.transform.position.y - hero.transform.position.y) > 0.8f || d > range || d >= gap) continue;
                gap = d; best = e;
            }
            return best;
        }

        /// <summary>A short call to action high in the middle: the move's name over the gesture.</summary>
        void Banner(string gesture, string move, float k)
        {
            float w = 340f * k, h = 74f * k;
            var r = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.16f, w, h);
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 9f);
            Fill(r, Panel);
            Fill(new Rect(r.x, r.y, 5f * k, r.height), Red);
            head.normal.textColor = new Color(1f, 1f, 1f, pulse);
            GUI.Label(new Rect(r.x, r.y + 4f * k, r.width, 36f * k), move, head);
            head.normal.textColor = Color.white;
            keys.normal.textColor = new Color(1f, 1f, 1f, 0.8f);
            GUI.Label(new Rect(r.x, r.y + 40f * k, r.width, 26f * k), gesture, keys);
            keys.normal.textColor = new Color(1f, 1f, 1f, 0.55f);
        }

        /// <summary>A list card at the right edge: a title with the red bar, then one row per move. As wide as its
        /// longest row needs (the rows ran off the screen's edge in a 400-wide card), never wider than the safe area
        /// allows: the rows' type steps down instead.</summary>
        void Card(string title, string[] rows, string footer, float k, bool fade = false)
        {
            float rowH = 26f * k, pad = 42f * k;
            var safe = Screen.safeArea;
            float right = (safe.width > 1f ? safe.xMax : Screen.width) - 24f * k;
            float maxW = Mathf.Max(300f * k, right - (safe.width > 1f ? safe.xMin : 0f) - 24f * k);
            float need = 0f;
            for (int i = 0; i < rows.Length; i++) need = Mathf.Max(need, line.CalcSize(new GUIContent(rows[i])).x);
            if (footer != null) need = Mathf.Max(need, keys.CalcSize(new GUIContent(footer)).x);
            float w = Mathf.Clamp(need + pad, 400f * k, maxW);
            int fs = line.fontSize, ks = keys.fontSize;
            while (line.fontSize > Mathf.RoundToInt(12 * k) && need + pad > w)
            {
                line.fontSize--; keys.fontSize = Mathf.Max(Mathf.RoundToInt(10 * k), keys.fontSize - 1);
                need = 0f;
                for (int i = 0; i < rows.Length; i++) need = Mathf.Max(need, line.CalcSize(new GUIContent(rows[i])).x);
                if (footer != null) need = Mathf.Max(need, keys.CalcSize(new GUIContent(footer)).x);
            }
            float h = 50f * k + rows.Length * rowH + (footer != null ? 26f * k : 8f * k);
            var r = new Rect(right - w, Screen.height * 0.14f, w, h);
            float a = fade ? Mathf.Clamp01((stringsUntil - Time.unscaledTime) / 0.6f) : 1f;
            Fill(r, new Color(0f, 0f, 0f, Panel.a * a));
            Fill(new Rect(r.x, r.y, 5f * k, r.height), new Color(Red.r, Red.g, Red.b, a));
            head.fontSize = Mathf.RoundToInt(24 * k);
            head.alignment = TextAnchor.MiddleLeft;
            head.normal.textColor = new Color(1f, 1f, 1f, a);
            GUI.Label(new Rect(r.x + 18f * k, r.y + 8f * k, r.width - 24f * k, 32f * k), title, head);
            head.alignment = TextAnchor.MiddleCenter;
            head.normal.textColor = Color.white;
            line.normal.textColor = new Color(1f, 1f, 1f, 0.92f * a);
            for (int i = 0; i < rows.Length; i++)
                GUI.Label(new Rect(r.x + 18f * k, r.y + 44f * k + i * rowH, r.width - 24f * k, rowH), rows[i], line);
            if (footer != null)
            {
                keys.alignment = TextAnchor.MiddleLeft;
                GUI.Label(new Rect(r.x + 18f * k, r.y + h - 28f * k, r.width - 24f * k, 22f * k), footer, keys);
                keys.alignment = TextAnchor.MiddleCenter;
            }
            line.fontSize = fs; keys.fontSize = ks;
        }

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, white);
            GUI.color = old;
        }
    }
}
