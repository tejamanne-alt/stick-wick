using System.Collections.Generic;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>Each fight-mode level is a game of its own: a CAMPAIGN of nine designed rounds (the chapter's boss
    /// ends rounds 3, 6 and 9), then endless. Every level starts gently and climbs slowly:
    ///   · round 1: two men on him at most, one attacking at a time, softer than usual, all from in front of him;
    ///   · a new kind of man every round or two, never two at once; the first of each comes ALONE, from in front, when
    ///     the floor is nearly clear, with a line on how to beat him (TEACH);
    ///   · weapons come late (the first armed man in round 4 or 5), blades last;
    ///   · the arrivals widen: in front of him, then both ends, then out of the back too;
    ///   · how many at once (cap), how many may attack together (AttackTokens.Max) and how tough they are rise round by round.
    /// Each level teaches its own crowd: the warehouse the basics; the street knife throwers in the open; the house
    /// grapplers in tight rooms; the park runners on open ground, flanking; the fortress blades.
    /// Round 9 cleared: the level is MASTERED; then endless, everything of the level's mixed, tougher every round.</summary>
    public static class ArenaPlan
    {
        public const int Campaign = 9;

        /// <summary>Where they come from: in front of him, from both ends, from everywhere (the back too).</summary>
        public enum Ways { Front, BothEnds, AllRound }

        public class Round
        {
            public int cap, attackers;
            public float tough;
            public Ways ways;
            public List<EnemyType> roster = new List<EnemyType>();
            /// <summary>The kind this round introduces (comes alone, with TEACH), or Brawler for none.</summary>
            public EnemyType featured = EnemyType.Brawler;
            public bool hasFeatured;
            public string teach;
            public bool boss;
        }

        static EnemyType Kind(char c) => c switch
        {
            'R' => EnemyType.Runner, 'G' => EnemyType.Grabber, 'D' => EnemyType.DoorMan, 'P' => EnemyType.Piper,
            'T' => EnemyType.Thrower, 'S' => EnemyType.Swordsman, _ => EnemyType.Brawler,
        };

        public static string Teach(EnemyType t) => t switch
        {
            EnemyType.Runner => "A RUNNER  ·  HE DARTS IN AND OUT: MEET HIM AS HE COMES",
            EnemyType.Grabber => "A GRAPPLER  ·  HE GRABS: HIT HIM FIRST, OR BREAK HIS HOLD",
            EnemyType.DoorMan => "THE DOORMAN  ·  HIS SHEET OF IRON STOPS FISTS: KICK LOW, GO ROUND HIM",
            EnemyType.Piper => "A PIPE  ·  DODGE THE SWING, PUNISH HIM, TAKE IT OFF HIM",
            EnemyType.Thrower => "A KNIFE THROWER  ·  SWAT THE KNIFE ASIDE, THEN CLOSE THE GAP",
            EnemyType.Swordsman => "A BLADE  ·  NEVER STAND IN FRONT OF IT: DODGE, THEN STRIKE",
            _ => null,
        };

        /// <summary>A round: cap, attackers, toughness, ways in, roster ("B5 R2 P1"), the kind it introduces.</summary>
        static Round R(int cap, int att, float tough, Ways ways, string roster, char featured = ' ', bool boss = false)
        {
            var r = new Round { cap = cap, attackers = att, tough = tough, ways = ways, boss = boss };
            foreach (var part in roster.Split(' '))
            {
                if (part.Length < 2) continue;
                int n = int.Parse(part.Substring(1));
                for (int i = 0; i < n; i++) r.roster.Add(Kind(part[0]));
            }
            if (featured != ' ') { r.featured = Kind(featured); r.hasFeatured = true; r.teach = Teach(r.featured); }
            return r;
        }

        static Round Boss(int cap, int att, float tough, Ways ways, string escorts) => R(cap, att, tough, ways, escorts, ' ', true);

        static readonly Dictionary<string, Round[]> Plans = new Dictionary<string, Round[]>
        {
            // THE WAREHOUSE: the night crew. The basics, one thing at a time.
            ["warehouse"] = new[]
            {
                R(2, 1, 0.80f, Ways.Front,    "B5"),
                R(2, 1, 0.85f, Ways.BothEnds, "B4 R2", 'R'),
                Boss(2, 1, 0.85f, Ways.BothEnds, "B3"),
                R(3, 2, 0.90f, Ways.BothEnds, "B5 R1 G2", 'G'),
                R(3, 2, 0.95f, Ways.AllRound, "B4 R2 G1 P1", 'P'),
                Boss(3, 2, 0.95f, Ways.AllRound, "B2 G1 P1"),
                R(4, 2, 1.00f, Ways.AllRound, "B4 R2 G1 P2 D1", 'D'),
                R(4, 2, 1.05f, Ways.AllRound, "B4 R2 G1 P2 S1", 'S'),
                Boss(4, 2, 1.05f, Ways.AllRound, "B2 P2 S1"),
            },
            // THE STREET: the Driver's men, out in the open from both ends of the road; knives thrown.
            ["street"] = new[]
            {
                R(2, 1, 0.80f, Ways.Front,    "B5"),
                R(3, 1, 0.85f, Ways.BothEnds, "B4 R3", 'R'),
                Boss(2, 1, 0.85f, Ways.BothEnds, "B3"),
                R(3, 2, 0.90f, Ways.BothEnds, "B4 R2 T1", 'T'),
                R(3, 2, 0.95f, Ways.AllRound, "B4 R1 G2 T1", 'G'),
                Boss(3, 2, 0.95f, Ways.AllRound, "B2 R1 T1"),
                R(4, 2, 1.00f, Ways.AllRound, "B3 R3 G1 T2 P1", 'P'),
                R(4, 2, 1.05f, Ways.AllRound, "B3 R2 G2 T2 P2 D1", 'D'),
                Boss(4, 2, 1.05f, Ways.AllRound, "B2 T2 P1"),
            },
            // THE HOUSE: the cleaners, in tight rooms. Grapplers early; never more than four at once.
            ["house"] = new[]
            {
                R(2, 1, 0.80f, Ways.Front,    "B4"),
                R(2, 1, 0.85f, Ways.BothEnds, "B3 G2", 'G'),
                Boss(2, 1, 0.85f, Ways.BothEnds, "B2"),
                R(3, 2, 0.90f, Ways.BothEnds, "B4 G1 R2", 'R'),
                R(3, 2, 0.95f, Ways.AllRound, "B3 G2 R1 P1", 'P'),
                Boss(3, 2, 0.95f, Ways.AllRound, "B2 G1 P1"),
                R(3, 2, 1.00f, Ways.AllRound, "B4 G2 R1 P1 T1", 'T'),
                R(4, 2, 1.05f, Ways.AllRound, "B3 G2 R2 P2 T1"),
                Boss(4, 2, 1.05f, Ways.AllRound, "B2 G1 P2"),
            },
            // THE PARK: the Handler's crew on open ground: runners, men round the back, knives thrown across the grass.
            ["park"] = new[]
            {
                R(2, 1, 0.80f, Ways.Front,    "B5"),
                R(3, 1, 0.85f, Ways.BothEnds, "B3 R3", 'R'),
                Boss(2, 1, 0.85f, Ways.BothEnds, "B3"),
                R(3, 2, 0.90f, Ways.AllRound, "B3 R3 T1", 'T'),
                R(4, 2, 0.95f, Ways.AllRound, "B4 R2 G1 T1", 'G'),
                Boss(3, 2, 0.95f, Ways.AllRound, "B2 R2"),
                R(4, 2, 1.00f, Ways.AllRound, "B3 R3 G1 T2 P1", 'P'),
                R(5, 2, 1.05f, Ways.AllRound, "B4 R3 G1 T2 P2"),
                Boss(4, 2, 1.05f, Ways.AllRound, "B2 R1 T1 P1"),
            },
            // THE FORTRESS: Voss's guard. Blades, and the hardest climb; it still starts with fists.
            ["fortress"] = new[]
            {
                R(2, 1, 0.85f, Ways.Front,    "B5"),
                R(3, 1, 0.90f, Ways.BothEnds, "B4 R2", 'R'),
                Boss(2, 1, 0.90f, Ways.BothEnds, "B3"),
                R(3, 2, 0.95f, Ways.BothEnds, "B4 G1 P1", 'P'),
                R(3, 2, 1.00f, Ways.AllRound, "B3 G1 P1 R1 S1", 'S'),
                Boss(3, 2, 1.00f, Ways.AllRound, "B2 P1 S1"),
                R(4, 2, 1.05f, Ways.AllRound, "B3 P2 S2 G1 D1", 'D'),
                R(5, 2, 1.10f, Ways.AllRound, "B3 P2 S2 T1 R2", 'T'),
                Boss(4, 2, 1.10f, Ways.AllRound, "B2 S2"),
            },
        };

        /// <summary>The level's armed men (endless rounds).</summary>
        static EnemyType[] Armed(string id) => id switch
        {
            "warehouse" => new[] { EnemyType.Piper, EnemyType.Piper, EnemyType.Swordsman },
            "street" => new[] { EnemyType.Thrower, EnemyType.Piper, EnemyType.Thrower },
            "house" => new[] { EnemyType.Piper, EnemyType.Piper, EnemyType.Thrower },
            "park" => new[] { EnemyType.Thrower, EnemyType.Piper, EnemyType.Thrower },
            _ => new[] { EnemyType.Swordsman, EnemyType.Piper, EnemyType.Swordsman },
        };

        /// <summary>Round r of level id (1-based): the campaign's, or an endless one.</summary>
        public static Round For(string id, int r)
        {
            if (Plans.TryGetValue(id, out var plan) && r <= plan.Length) return Copy(plan[r - 1]);
            // endless: everything of the level's mixed, a little more and a little tougher every round
            int e = r - Campaign;
            bool boss = r % 3 == 0;
            var round = new Round { cap = id == "house" ? 4 : 5, attackers = 2, tough = 1.1f + 0.05f * e, ways = Ways.AllRound, boss = boss };
            int n = boss ? Mathf.Min(3 + e / 2, 7) : Mathf.Min(10 + e, 18);
            float armed = Mathf.Min(0.35f + 0.02f * e, 0.55f);
            var arms = Armed(id);
            for (int i = 0; i < n; i++)
            {
                float u = Random.value;
                if (u < armed) round.roster.Add(arms[Random.Range(0, arms.Length)]);
                else if (u < armed + 0.15f) round.roster.Add(EnemyType.Runner);
                else if (u < armed + 0.25f) round.roster.Add(EnemyType.Grabber);
                else if (u < armed + 0.29f && id != "house") round.roster.Add(EnemyType.DoorMan);
                else round.roster.Add(EnemyType.Brawler);
            }
            return round;
        }

        static Round Copy(Round r)
        {
            var c = new Round { cap = r.cap, attackers = r.attackers, tough = r.tough, ways = r.ways, featured = r.featured, hasFeatured = r.hasFeatured, teach = r.teach, boss = r.boss };
            c.roster.AddRange(r.roster);
            return c;
        }

        /// <summary>The boss's strength in round r: gentle the first time, then a step up each time round.</summary>
        public static float BossStrength(int r) => r <= 3 ? 0.85f : r <= 6 ? 1.0f : r <= 9 ? 1.15f : 1.15f + 0.15f * ((r - 9) / 3);

        /// <summary>The roster in arrival order: shuffled, the round's new kind held back to come alone two-fifths of
        /// the way through (TEACH), and the armed ones never first.</summary>
        public static List<EnemyType> Order(Round r)
        {
            var list = new List<EnemyType>();
            var rest = new List<EnemyType>(r.roster);
            if (r.hasFeatured) rest.Remove(r.featured);
            for (int i = rest.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (rest[i], rest[j]) = (rest[j], rest[i]); }
            // an unarmed man opens every round
            int first = rest.FindIndex(t => t == EnemyType.Brawler || t == EnemyType.Runner);
            if (first > 0) (rest[0], rest[first]) = (rest[first], rest[0]);
            list.AddRange(rest);
            if (r.hasFeatured) list.Insert(Mathf.Clamp(Mathf.RoundToInt(list.Count * 0.4f), 1, list.Count), r.featured);
            return list;
        }

        public static bool IsArmed(EnemyType t) => t == EnemyType.Piper || t == EnemyType.Thrower || t == EnemyType.Swordsman;
    }
}
