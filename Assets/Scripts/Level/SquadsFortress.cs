using System.Collections;
using UnityEngine;

namespace ProjectInk
{
    public static partial class ArenaSquads
    {
        /// <summary>THE FORTRESS, Voss's guard: soldiers. Shields with a blade behind them, swords, and THE CAPTAIN, a red
        /// crest, who gives the orders: SHIELDS UP (they step back together and everything high is blocked: go low), then
        /// CHARGE (the whole line at once), and after it they're spent, and open. The barrels on the great stair and the wind
        /// on the wall go on as in the story; in the courtyard the bell brings the bailey out.</summary>
        static readonly (int cap, int attackers, float tough, bool boss, string[] waves)[] Fortress =
        {
            (4, 2, 0.85f, false, new[] { "rush4", "pincer2", "shields1 rush2", "rush5" }),
            (5, 2, 0.88f, false, new[] { "rush4", "blades2 rush2", "pincer3", "crew5" }),
            (6, 2, 0.90f, false, new[] { "shields2 rush2", "pincer3", "crew6", "runners4" }),
            (6, 2, 0.94f, false, new[] { "blades2 rush3", "!bell pincer4", "crew6", "shields2 pipes1" }),
            (7, 2, 0.97f, false, new[] { "shields2 rush4", "crew6 blades1", "pincer4", "hands1 pipes2 rush2" }),
            (8, 2, 1.00f, false, new[] { "blades3 rush3", "crew7", "shields3 rush3", "pincer4 pipes1" }),
            (8, 3, 1.03f, false, new[] { "pincer4", "crew6 blades2", "shields3 knives1", "hands2 rush4", "crew6" }),
            (10, 3, 1.07f, false, new[] { "!bell pincer5 blades1", "crew7 shields2", "blades3 pipes2 rush2", "!bell pincer5", "crew7 blades2" }),
            (8, 3, 1.07f, true,  new[] { "shields2 rush4", "crew6 blades2" }),
        };

        static readonly Style FortressStyle = new Style
        {
            rounds = Fortress,
            pool = new[] { "shields3 rush3", "blades3 rush3", "pincer5", "crew7", "hands2 blades1 rush2", "pipes3 rush3", "!bell pincer4 blades1" },
            last = "crew7 blades2 shields1",
            leaderType = Sw,
            leader = "THE CAPTAIN  ·  RED CREST",
            teach = "THE CAPTAIN  ·  RED CREST: SHIELDS UP, GO LOW  ·  THEN HOLD FOR THE CHARGE",
            down = "CAPTAIN DOWN", downBanner = "THE CAPTAIN IS DOWN  ·  NO MORE ORDERS",
        };
    }

    /// <summary>The fortress's squads (ArenaSquads.Fortress): the captain's orders, the bell.</summary>
    public partial class StoryIntro
    {
        Enemy ftCaptain;
        float ftAt, ftChargeUntil;
        int ftRun;

        void FortressSquadsStart()
        {
            FortressSquadsClear();
            Enemy.CrowdDepth = 0.7f;                                   // (every wall stands 2.2 m behind the lane)
        }

        void FortressSquadsClear()
        {
            ftRun++;
            ftCaptain = null;
            ftChargeUntil = -1f;
        }

        void FortressSquadsTick(int active)
        {
            // the floor he's on is the one with the crowd on it: a flight, a landing, the walk. Not under the two flights whose
            // treads stand right behind the lane (the road's bend, the hay loft's stair)
            float hx = hero.transform.position.x;
            bool tight = (hx > 342f && hx < 354f) || (hx > 556f && hx < 569f);
            if (hero.Grounded) Enemy.CrowdFloor = tight ? -99f : hero.transform.position.y;
            if (Time.time < ftChargeUntil) AttackTokens.Max = 3;

            var c = SquadLeader();
            if (c == null || arBossIn) { ftCaptain = null; return; }
            if (c != ftCaptain) { ftCaptain = c; ftAt = Time.time + 5f; return; }
            if (Time.time < ftAt || active < 3 || hero.CinematicLock) return;
            if (!c.Order("taunt", 1.0f)) return;
            ftAt = Time.time + 13f;
            StartCoroutine(CaptainOrders(c, ftRun));
        }

        IEnumerator CaptainOrders(Enemy c, int run)
        {
            Sound.Play(Sfx.EnemyEffort, 1.2f, c.Chest, 0.7f);
            float t = 0f;
            while (t < 0.85f)
            {
                yield return null;
                t += Time.deltaTime;
                if (run != ftRun) yield break;
                if (c == null || !c.Ordering)
                {
                    if (director != null) director.AddStyle(150, "CUT OFF");
                    yield break;
                }
            }
            Enemy.HoldLine(2.4f);
            Sound.Play(Sfx.MetalClang, 0.8f, c.Chest, 0.8f);
            if (director != null) director.ShowBanner("SHIELDS UP  ·  GO LOW", 1.8f);
            t = 0f;
            while (t < 2.3f)
            {
                yield return null;
                t += Time.deltaTime;
                if (run != ftRun) yield break;
                if (c == null || !c.Alive) { Enemy.HoldLine(0f); yield break; }                     // nobody to give the next one
            }
            if (director != null) director.ShowBanner("CHARGE!", 1.0f);
            Sound.Play(Sfx.EnemyEffort, 1.3f, c.Chest, 0.6f);
            ftChargeUntil = Time.time + 2.6f;
            Enemy.Charge();
            yield return new WaitForSeconds(2.6f);
            if (run != ftRun || c == null || !c.Alive) yield break;
            Enemy.NerveUntil = Mathf.Max(Enemy.NerveUntil, Time.time + 2.2f);
            if (director != null) director.ShowBanner("THEY'RE SPENT  ·  NOW", 1.4f);
        }

        void FortressHappens(string what)
        {
            if (what == "bell" && arZone == 3) StartCoroutine(RingBell());
        }
    }
}
