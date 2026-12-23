using UnityEngine;

namespace ProjectInk
{
    /// <summary>FIGHT MODE: the Tower (the fight game as it was: endless floors, its own controls), and one level for
    /// each place the story fights in, fought in the story's own sets with the story's combat (the V4 body, its
    /// moves, the contact controls, CROSSFIRE, the weapons, the story's men): StoryArena runs it.
    ///
    /// A level unlocks when its chapter's story is done (MarkStoryDone); for testing every level is open
    /// (UnlockAllForTesting). Each keeps its best score and best round. One CONTRACT a day: a level, a twist and a
    /// round to reach; fulfilled on consecutive days it builds a streak (the reason to come back tomorrow).</summary>
    public static class FightMode
    {
        public class Level
        {
            public string id, name, place, scene, boss;
            /// <summary>Where the boss is fought (the campaign's last round): his own ground in the story.</summary>
            public string bossArena;
            /// <summary>Who he fights there (the level's crowd), named on its first round.</summary>
            public string crew;
            public string[] arenas;
            /// <summary>The story scene's chapter (StoryIntro.chapter), 0 for the Tower.</summary>
            public int chapter;
        }

        public static readonly Level[] Levels =
        {
            new Level { id = "tower", crew = "THE TOWER'S CREW", bossArena = "THE LOBBY", name = "THE TOWER", place = "ENDLESS FLOORS", scene = "Prototype", boss = "THE BRUTE", chapter = 0,
                        arenas = new[] { "THE LOBBY" } },
            new Level { id = "warehouse", crew = "THE NIGHT CREW", bossArena = "THE CRANE BAY", name = "THE WAREHOUSE", place = "CHAPTER 1", scene = "Story_Warehouse", boss = "THE FOREMAN", chapter = 1,
                        arenas = new[] { "THE LOADING BAY", "THE RACKING AISLE", "THE MEZZANINE", "THE CRANE BAY" } },
            new Level { id = "street", crew = "THE DRIVER'S MEN", bossArena = "THE CROSSROADS", name = "THE STREET", place = "CHAPTER 2", scene = "Story_Street", boss = "THE DRIVER", chapter = 3,
                        arenas = new[] { "OUTSIDE THE BANK", "THE MARKET STREET", "UNDER THE RAILWAY", "THE CROSSROADS" } },
            new Level { id = "house", crew = "THE CLEANERS", bossArena = "UPSTAIRS", name = "THE HOUSE", place = "CHAPTER 3", scene = "Story_Home", boss = "SILAS, THE CLEANER", chapter = 4,
                        arenas = new[] { "THE KITCHEN", "THE LIVING ROOM", "THE HALL", "THE LANDING" } },
            new Level { id = "park", crew = "THE HANDLER'S CREW", bossArena = "THE CAR PARK", name = "THE PARK", place = "CHAPTER 4", scene = "Story_Backyard", boss = "THE HANDLER", chapter = 5,
                        arenas = new[] { "THE GARDEN", "THE PLAYGROUND", "THE POND", "THE CAR PARK" } },
            new Level { id = "fortress", crew = "VOSS'S GUARD", bossArena = "THE GREAT HALL", name = "THE FORTRESS", place = "CHAPTER 6", scene = "Story_Fortress", boss = "THE WARDEN", chapter = 6,
                        arenas = new[] { "THE SWITCHBACK ROAD", "THE GREAT STAIR", "THE WALL WALK", "THE COURTYARD" } },
        };

        /// <summary>TESTING: every level open. Set false to unlock each with its chapter's story.</summary>
        public const bool UnlockAllForTesting = true;

        /// <summary>The level being fought (null: the story is running, or the menu).</summary>
        public static Level Current;
        /// <summary>A story level in fight mode (not the Tower, not the story).</summary>
        public static bool Active => Current != null && Current.chapter > 0;
        /// <summary>The contract's twist applies to this run (the level of the day, started from its card).</summary>
        public static bool ContractRun;

        public static Level ById(string id) { foreach (var l in Levels) if (l.id == id) return l; return null; }

        public static bool Unlocked(Level l) => UnlockAllForTesting || l.chapter == 0 || PlayerPrefs.GetInt("fm_done_" + l.id, 0) == 1;

        /// <summary>The story of this level's chapter is done: its fight level opens.</summary>
        public static void MarkStoryDone(string id)
        {
            if (PlayerPrefs.GetInt("fm_done_" + id, 0) == 1) return;
            PlayerPrefs.SetInt("fm_done_" + id, 1);
            PlayerPrefs.SetInt("fm_new_" + id, 1);              // the card says NEW until it's played
            PlayerPrefs.Save();
        }

        /// <summary>Its campaign (ArenaPlan.Campaign rounds) won: the level is MASTERED. True the first time.</summary>
        public static bool MarkMastered(Level l)
        {
            if (PlayerPrefs.GetInt("fm_mastered_" + l.id, 0) == 1) return false;
            PlayerPrefs.SetInt("fm_mastered_" + l.id, 1);
            PlayerPrefs.Save();
            return true;
        }
        public static bool Mastered(Level l) => PlayerPrefs.GetInt("fm_mastered_" + l.id, 0) == 1;

        public static bool IsNew(Level l) => PlayerPrefs.GetInt("fm_new_" + l.id, 0) == 1;
        public static int BestScore(Level l) => l.chapter == 0 ? PlayerPrefs.GetInt("best_score", 0) : PlayerPrefs.GetInt("fm_best_" + l.id, 0);
        public static int BestRound(Level l) => l.chapter == 0 ? PlayerPrefs.GetInt("best_floor", 0) : PlayerPrefs.GetInt("fm_round_" + l.id, 0);

        /// <summary>A run ended: keep its records. True when it was a new best score.</summary>
        public static bool Record(Level l, int score, int round)
        {
            bool best = score > BestScore(l);
            if (best) PlayerPrefs.SetInt("fm_best_" + l.id, score);
            if (round > BestRound(l)) PlayerPrefs.SetInt("fm_round_" + l.id, round);
            PlayerPrefs.SetInt("fm_new_" + l.id, 0);
            PlayerPrefs.Save();
            return best;
        }

        // ------------------------------------------------------------------ the contract of the day
        public enum Twist { DoubleTrouble, ArmedToTheTeeth, BareKnuckle, GlassJaw, NoMercy }
        static readonly string[] TwistName = { "DOUBLE TROUBLE", "ARMED TO THE TEETH", "BARE KNUCKLE", "GLASS JAW", "NO MERCY" };
        static readonly string[] TwistLine =
        {
            "MORE OF THEM, AND FIVE AT ONCE FROM THE START",
            "EVERY MAN CARRIES SOMETHING",
            "NO WEAPONS ON EITHER SIDE: FISTS, FEET AND THE ROOM",
            "YOU TAKE TWICE THE DAMAGE  ·  TWICE THE SCORE",
            "NO HEALING BETWEEN ROUNDS",
        };

        static int Day => (int)(System.DateTime.Now.Date - new System.DateTime(2026, 1, 1)).TotalDays;
        static int Hash(int d) { unchecked { int h = d * 73856093; h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return h & 0x7fffffff; } }

        /// <summary>Today's contract: a story level that's open, a twist, a round to reach.</summary>
        public static Level ContractLevel
        {
            get
            {
                var open = new System.Collections.Generic.List<Level>();
                foreach (var l in Levels) if (l.chapter > 0 && Unlocked(l)) open.Add(l);
                return open.Count == 0 ? null : open[Hash(Day) % open.Count];
            }
        }
        public static Twist ContractTwist => (Twist)(Hash(Day + 991) % 5);
        public static int ContractRound => 4 + Hash(Day + 37) % 3;
        public static string TwistTitle(Twist t) => TwistName[(int)t];
        public static string TwistText(Twist t) => TwistLine[(int)t];
        public static bool ContractDoneToday => PlayerPrefs.GetInt("fm_contract_day", -1) == Day;
        /// <summary>Days in a row with the contract fulfilled (broken by a day missed).</summary>
        public static int Streak
        {
            get
            {
                int last = PlayerPrefs.GetInt("fm_contract_day", -99);
                return Day - last <= 1 ? PlayerPrefs.GetInt("fm_streak", 0) : 0;
            }
        }

        /// <summary>The contract's round was reached today. True the first time (a new day in the streak).</summary>
        public static bool FulfilContract()
        {
            if (ContractDoneToday) return false;
            int last = PlayerPrefs.GetInt("fm_contract_day", -99);
            int streak = Day - last == 1 ? PlayerPrefs.GetInt("fm_streak", 0) + 1 : 1;
            PlayerPrefs.SetInt("fm_contract_day", Day);
            PlayerPrefs.SetInt("fm_streak", streak);
            PlayerPrefs.Save();
            return true;
        }

        public static bool TwistOn(Twist t) => ContractRun && ContractTwist == t;
    }
}
