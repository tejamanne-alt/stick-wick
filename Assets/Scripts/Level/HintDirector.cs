using System.Collections.Generic;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>CHALK MARKS: just-in-time hints drawn in the world, next to the thing they are
    /// about, at the moment it is useful, in a hand-chalked style:
    ///   by a striped ledge you can reach: "CLIMB" (swipe up)
    ///   under a rope, trapeze or bar: "GRAB" (swipe up)
    ///   a crate with an enemy beyond it: "KICK IT" (tap)
    ///   standing above an enemy: "DIVE ON HIM" (swipe down)
    ///   an enemy flashing red beside you: "DODGE" (swipe sideways)
    ///   a thing he can take, the first time of its kind: a finger tapping it (Pick), till he has taken one
    /// Each mark retires for good once the move has been done three times (saved), unless HINTS is
    /// set to ALWAYS in the pause menu.</summary>
    public class HintDirector : MonoBehaviour
    {
        public static HintDirector Instance { get; private set; }

        public struct Hint { public string id, text; public Gesture gesture; public Vector3 world; }
        public readonly List<Hint> Shown = new List<Hint>();

        const int RetireAfter = 3;
        HeroController hero;
        readonly List<Hint> all = new List<Hint>();

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }
        void OnEnable() { HeroController.Did += OnDid; }
        void OnDisable() { HeroController.Did -= OnDid; }

        void Start()
        {
            var wd = GetComponent<WaveDirector>();
            hero = wd != null ? wd.hero : FindAnyObjectByType<HeroController>();
        }

        static string Key(string id) => "hint_" + id;
        static bool Retired(string id) => !AlwaysShow && PlayerPrefs.GetInt(Key(id), 0) >= RetireAfter;

        /// <summary>The pause menu's HINTS option. Off (the default): each mark retires once its
        /// move has been done three times. On: every mark shows whenever it applies, for good.</summary>
        public static bool AlwaysShow
        {
            get => PlayerPrefs.GetInt("hints_always", 0) == 1;
            set { PlayerPrefs.SetInt("hints_always", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        void OnDid(string what)
        {
            string id = what switch
            {
                "climb" => "ledge", "grab" => "grab", "crate" => "crate", "dive" => "dive",
                "dodge" => "dodge", "throw" => "throw", "lock" => "lock", _ => null,
            };
            if (id == null) return;
            PlayerPrefs.SetInt(Key(id), PlayerPrefs.GetInt(Key(id), 0) + 1);
            PlayerPrefs.Save();
        }

        /// <summary>Bring every chalk mark back (the help card's REPLAY TRAINING).</summary>
        public static void ResetAll()
        {
            foreach (var id in new[] { "ledge", "grab", "crate", "dive", "dodge", "throw", "lock" }) PlayerPrefs.DeleteKey(Key(id));
            foreach (var n in Names) PlayerPrefs.DeleteKey("collect_" + n);
            StoryIntro.ForgetLessons();
            PlayerPrefs.Save();
        }

        // ---------------------------------------------------------------- the first of each thing: a finger shows the tap
        static readonly string[] Names = { "KATANA", "PIPE", "KNIFE", "GUN", "BOTTLE", "WRENCH", "BRICK", "BLEACH", "FLOWER POT", "STONE", "TORCH", "CHAIN" };
        public static string NameOf(Component c) =>
            c is WeaponPickup w ? (w.kind == FightStyle.Sword ? "KATANA" : w.kind == FightStyle.Pipe ? "PIPE" : w.kind == FightStyle.Knife ? "KNIFE" : "GUN")
            : c is Throwable t ? (t.kind == PropKind.Pot ? "FLOWER POT" : t.kind.ToString().ToUpperInvariant()) : null;

        /// <summary>The thing the finger taps now, and since when.</summary>
        public Component Pick { get; private set; }
        public float PickSince { get; private set; }

        /// <summary>He has taken one of these: its finger never shows again (REPLAY TRAINING brings it back).</summary>
        public static void Collected(string name)
        {
            if (name == null || PlayerPrefs.GetInt("collect_" + name, 0) == 1) return;
            PlayerPrefs.SetInt("collect_" + name, 1);
            PlayerPrefs.Save();
        }

        void FindPick()
        {
            var was = Pick;
            Pick = null;
            if (hero == null || hero.IsDead || hero.CinematicLock || StoryIntro.LessonOn || (StoryIntro.Instance != null && StoryIntro.Instance.InTrainingLesson)) return;
            float bd = 6f;
            void Try(Component c)
            {
                if (c == null || !hero.CanCollect(c) || Mathf.Abs(c.transform.position.y - hero.transform.position.y) > 1f) return;
                float d = Mathf.Abs(c.transform.position.x - hero.transform.position.x) - (c == was ? 0.6f : 0f);
                if (d < bd && PlayerPrefs.GetInt("collect_" + NameOf(c), 0) == 0) { bd = d; Pick = c; }
            }
            foreach (var w in WeaponPickup.All) Try(w);
            foreach (var t in Throwable.All) Try(t);
            if (Pick != was) PickSince = Time.unscaledTime;
        }

        void Update()
        {
            Shown.Clear();
            FindPick();
            if (hero == null || hero.IsDead || hero.CinematicLock) return;
            var oc = OpeningCinematic.Instance;
            if (oc != null && oc.Active) return;
            var vc = VictoryCinematic.Instance;
            if (vc != null && vc.Active) return;
            var tut = TutorialDirector.Instance;
            bool training = tut != null && (tut.Active || tut.Holding);
            if (training) return;          // the training reel teaches one move at a time: no chalk marks over it
            if (StoryIntro.Instance != null && (StoryIntro.Instance.InTrainingLesson || StoryIntro.LessonOn)) return;   // nor over the story's lessons (DODGE as he swings in ARM BREAKER)

            all.Clear();
            var p = hero.transform.position;
            int myPlat = LevelNav.Active ? LevelNav.PlatformAt(p) : -1;

            // an armed one in the fight and nobody picked: tap him to make him the target
            if (hero.Locked == null && !Retired("lock"))
            {
                Enemy armed = null;
                foreach (var e in Enemy.All)
                    if (e.Alive && !e.Fleeing && !e.Boss && e.Threat >= 2 && Mathf.Abs(e.transform.position.x - p.x) < 9f &&
                        (armed == null || e.Threat > armed.Threat)) armed = e;
                if (armed != null) all.Add(new Hint { id = "lock", text = "TAP HIM: TARGET", gesture = Gesture.None, world = armed.Chest + Vector3.up * 1.35f });
            }

            // a ledge to climb
            if (LevelNav.Active && hero.Grounded && !Retired("ledge"))
            {
                int k = LevelNav.LedgeFor(p, myPlat, 3.0f);
                if (k >= 0)
                {
                    var L = LevelNav.Ledges[k];
                    all.Add(new Hint { id = "ledge", text = "CLIMB", gesture = Gesture.SwipeUp, world = new Vector3(L.x - L.dir * 0.3f, L.y + 0.2f, 0f) });
                }
            }
            // something to swing on
            if (hero.Grounded && !Retired("grab"))
            {
                var sw = Swingable.Reachable(p, 2.95f, 2.4f);
                if (sw != null) all.Add(new Hint { id = "grab", text = "GRAB", gesture = Gesture.SwipeUp, world = sw.Grip + Vector3.up * 0.25f });
            }
            // a crate with someone beyond it
            if (!training && hero.Grounded && !Retired("crate"))
                foreach (var c in Crate.All)
                {
                    if (!c.Available) continue;
                    var cp = c.transform.position;
                    float dx = cp.x - p.x;
                    if (Mathf.Abs(dx) > 2.2f || Mathf.Abs(cp.y - 0.35f - p.y) > 0.5f) continue;
                    int side = dx >= 0f ? 1 : -1;
                    bool someone = false;
                    foreach (var e in Enemy.All)
                        if (e.Targetable && (e.transform.position.x - cp.x) * side > 0.4f && (e.transform.position.x - cp.x) * side < 6f &&
                            Mathf.Abs(e.transform.position.y - p.y) < 0.6f) someone = true;
                    if (someone) { all.Add(new Hint { id = "crate", text = "KICK IT", gesture = Gesture.TapAgain, world = cp + Vector3.up * 0.7f }); break; }
                }
            // an enemy below a floor we can drop through
            if (LevelNav.Active && hero.Grounded && myPlat >= 0 && LevelNav.Platforms[myPlat].oneWay && !Retired("dive"))
                foreach (var e in Enemy.All)
                    if (e.Targetable && e.transform.position.y < p.y - 1.8f && Mathf.Abs(e.transform.position.x - p.x) < 4.5f)
                    { all.Add(new Hint { id = "dive", text = "DIVE ON HIM", gesture = Gesture.SwipeDown, world = p + Vector3.up * 1.9f }); break; }
            // someone about to hit us
            if (!Retired("dodge"))
                foreach (var e in Enemy.All)
                    if (e.Telegraphing && Mathf.Abs(e.transform.position.x - p.x) < 2.6f && Mathf.Abs(e.transform.position.y - p.y) < 1f)
                    { all.Add(new Hint { id = "dodge", text = "DODGE", gesture = Gesture.SwipeSide, world = e.Chest + Vector3.up * 1.0f }); break; }
            // a weapon in hand and someone at range: throw it
            if (!training && hero.Style != FightStyle.Fists && hero.Grounded && !Retired("throw"))
                foreach (var e in Enemy.All)
                {
                    float d = Mathf.Abs(e.transform.position.x - p.x);
                    if (e.Targetable && d > 3f && d < 10f && Mathf.Abs(e.transform.position.y - p.y) < 0.8f)
                    { all.Add(new Hint { id = "throw", text = "THROW IT", gesture = Gesture.SwipeDown, world = p + Vector3.up * 1.9f }); break; }
                }

            // at most two at a time, the most urgent first
            // in the story each is taught as it first comes up (StoryLessons): these only remind him of what he's been shown
            if (StoryIntro.Instance != null && !FightMode.Active && !AlwaysShow)      // (HINTS ALWAYS: every mark, taught or not)
                all.RemoveAll(x => LessonFor(x.id) is string l && !StoryIntro.Taught(l));
            all.Sort((a, b) => Priority(a.id).CompareTo(Priority(b.id)));
            for (int i = 0; i < all.Count && i < 2; i++) Shown.Add(all[i]);
        }

        string LessonFor(string id) => id switch { "ledge" => "climb", "crate" => "crate", "dive" => "drop", "dodge" => "slip", "throw" => hero.Style == FightStyle.Pipe ? "pipethrow" : null, "lock" => "lock", _ => null };      // (no lesson throws the katana or the knife: the mark is all there is)

        static int Priority(string id) => id switch { "dodge" => 0, "dive" => 1, "throw" => 2, "crate" => 3, "ledge" => 4, "grab" => 5, _ => 6 };
    }
}
