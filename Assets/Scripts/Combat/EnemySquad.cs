using System.Collections.Generic;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>FIGHT MODE's crowds (ArenaPlan's squads): eight to ten men on him who read as a crowd and still fight fair.
    ///   · THE LINE: on each side of him the two nearest stand in the fight lane and do the fighting;
    ///   · THE CROWD: everyone else waits a step back in the set (CrowdZ), staggered behind them, and steps up as a place
    ///     in the line falls free. So ten men take the width five took in single file, and only the line may swing;
    ///   · nobody piles up on one side: when it's lopsided, one man at a time goes round him;
    ///   · THE CREW BOSS (Leader): while he stands one more of them may swing at once; when he drops, the rest lose their
    ///     nerve: they back off, and nobody starts anything for a few seconds;
    ///   · a man knocked flying by a heavy blow takes those behind him down with him (DOMINO).
    /// StoryArena runs CrowdTick every frame while Crowd is on.</summary>
    public partial class Enemy
    {
        /// <summary>Squads are on (fight mode, a level with squads). Off everywhere else: nothing here runs.</summary>
        public static bool Crowd;
        /// <summary>A squad's boss: tougher, and the others lean on him.</summary>
        public bool Leader;
        /// <summary>Until then they've lost their nerve (their leader is down).</summary>
        public static float NerveUntil = -1f;
        /// <summary>A leader has just gone down.</summary>
        public static event System.Action<Enemy> LeaderDown;

        const int LineMen = 2;
        const float CrowdZ = 0.7f, NerveSeconds = 4f;

        int crowdRank = 1;                                   // 0 in the line, 1 in the crowd behind it
        bool leaderCounted, domino;
        static Enemy crosser;
        static float ranksAt, crosserSince;
        static bool bowling;
        static readonly List<Enemy> sideL = new List<Enemy>(), sideR = new List<Enemy>();

        bool Shaken => Crowd && !Leader && !Boss && Time.time < NerveUntil;
        /// <summary>His depth in the set: the lane, or a step behind it. Only on the ground: up on a rack, a stair or the
        /// mezzanine there isn't the room (the office wall stands right behind the lane), so there they queue in file.</summary>
        float LaneZ => Crowd && !Boss && !Ranged && crowdRank != 0 && transform.position.y < 0.3f ? CrowdZ : 0f;
        /// <summary>Standing where he may swing from: the line, and out of the crowd's depth.</summary>
        bool InLine => !Crowd || Boss || Ranged || (crowdRank == 0 && Mathf.Abs(transform.position.z) < 0.25f);
        /// <summary>The crowd stands further off than the line.</summary>
        float CrowdRing => Crowd && !Boss && !Ranged && crowdRank != 0 ? 0.7f : 0f;

        public static void CrowdReset()
        {
            Crowd = false;
            NerveUntil = -1f;
            crosser = null;
            bowling = false;
            LeaderDown = null;
        }

        bool Standing(HeroController h) =>
            Alive && !Boss && !Ranged && !IsDown && !Held && Grounded && state != State.Scripted && state != State.Enter &&
            state != State.Flee && state != State.Unaware && state != State.Carried && state != State.Dead &&
            Mathf.Abs(transform.position.y - h.transform.position.y) < 1f;

        public static bool AnyLeader
        {
            get { foreach (var e in All) if (e != null && e.Leader && e.Alive) return true; return false; }
        }

        /// <summary>Every frame: the leader's fall, men in a hold brought into the lane; five times a second: who is in the
        /// line on each side, and who goes round.</summary>
        public static void CrowdTick(HeroController h)
        {
            if (!Crowd || h == null) return;
            float now = Time.time, dt = Time.deltaTime;
            foreach (var e in All)
            {
                if (e == null) continue;
                if (e.Leader && !e.Alive && !e.leaderCounted)
                {
                    e.leaderCounted = true;
                    NerveUntil = now + NerveSeconds;
                    LeaderDown?.Invoke(e);
                    break;                                    // (whoever listens may change the list)
                }
                // in his hands: into the lane with him, or the hold's pair wouldn't meet
                if (e.Held && Mathf.Abs(e.transform.position.z - h.transform.position.z) > 0.2f)
                {
                    var p = e.transform.position;
                    p.z = Mathf.MoveTowards(p.z, h.transform.position.z, 4f * dt);
                    e.transform.position = p;
                }
            }
            if (now < ranksAt && ranksAt - now < 1f) return;
            ranksAt = now + 0.2f;

            sideL.Clear(); sideR.Clear();
            float hx = h.transform.position.x;
            foreach (var e in All)
                if (e != null && e.Standing(h) && e != crosser) (e.transform.position.x < hx ? sideL : sideR).Add(e);
            Rank(sideL, hx);
            Rank(sideR, hx);

            // lopsided: the nearest of the crowd on the full side goes round (one at a time)
            if (crosser != null && (!crosser.Alive || crosser.flankSide == 0 || crosser.IsDown || crosser.Held || now - crosserSince > 5f))
            {
                crosser.flankSide = 0;
                crosser = null;
            }
            int d = sideR.Count - sideL.Count;
            if (crosser == null && Mathf.Abs(d) >= 3 && now >= NerveUntil)
            {
                foreach (var e in d > 0 ? sideR : sideL)      // (sorted: nearest first)
                {
                    if (e.crowdRank == 0 || !e.StoryBrain || (e.state != State.Wait && e.state != State.Approach)) continue;
                    crosser = e;
                    crosserSince = now;
                    e.flankSide = d > 0 ? -1 : 1;
                    e.state = State.Approach;
                    break;
                }
            }

            // a grappler has hold of him: the men in the line come in on it at once
            if (h.IsGrabbed)
                foreach (var e in All)
                    if (e != null && e.state == State.Wait && e.InLine && !e.Boss) e.waitUntil = Mathf.Min(e.waitUntil, now + 0.1f);
        }

        /// <summary>One side's men, nearest first (a man in the line keeps his place unless another is clearly nearer; the
        /// doorman's sheet goes in front): the first LineMen are the line.</summary>
        static void Rank(List<Enemy> side, float hx)
        {
            float Score(Enemy e) => Mathf.Abs(e.transform.position.x - hx) - (e.HasToken || e.Engaged || e.HoldingHero ? 20f : 0f)
                                    - (e.crowdRank == 0 ? 0.7f : 0f) - (e.Type == EnemyType.DoorMan ? 0.8f : 0f);
            side.Sort((a, b) => Score(a).CompareTo(Score(b)));
            for (int i = 0; i < side.Count; i++)
                if (!side[i].Engaged && !side[i].HoldingHero) side[i].crowdRank = i < LineMen ? 0 : 1;
        }

        /// <summary>Stepping up into the line, or back out of it, once he's at his distance: on his feet, never slid. True
        /// while he's still on his way.</summary>
        bool CrowdStep()
        {
            if (!Crowd || Boss || Mathf.Abs(transform.position.z - LaneZ) < 0.06f) return false;
            velocity.x = 0f;
            bool weapon = Armed || Type == EnemyType.Piper;
            string step = weapon ? "run" : "guard_stalk";                       // (the guard's step has empty hands)
            if (body.CurrentName != step) body.Play(step, 0.15f, false, weapon ? 0.5f : 1.25f);
            return true;
        }

        /// <summary>On his way to another floor: into the lane (the stairs are only as wide as it is).</summary>
        void CrowdToLane(float dt)
        {
            if (Boss || kind == SpawnKind.Background && state == State.Enter) return;
            var p = transform.position;
            p.z = Mathf.MoveTowards(p.z, 0f, 2f * dt);
            transform.position = p;
        }

        /// <summary>Knocked flying by a heavy blow of the hero's: he takes the men behind him with him.</summary>
        void CrowdDomino(HitInfo hit)
        {
            if (!Crowd || bowling || projectile || Boss || !hit.heavy || hit.attacker != hero) return;
            projectile = domino = true;
            launchedBy = hero;
        }

        /// <summary>A flying body meets another, in a crowd: how deep in the set each stands doesn't save him.</summary>
        bool BowlReach(Enemy other)
        {
            var a = other.Chest;
            var b = transform.position + Vector3.up * 0.35f;
            if (Crowd) { a.z *= 0.35f; b.z *= 0.35f; }
            return Vector3.Distance(a, b) < 0.85f;
        }

        /// <summary>The domino's own blow: a knock and the floor, lighter than a thrown man's. True when it was one.</summary>
        bool DominoHit(Enemy other)
        {
            if (!domino) return false;
            bowling = true;
            other.TakeHit(new HitInfo { damage = 8f, direction = velocity.x >= 0 ? 1 : -1, knockback = 5f, knockdown = true, heavy = true, attacker = launchedBy });
            bowling = false;
            if (WaveDirector.Instance != null)
            {
                if (!other.Alive) WaveDirector.Instance.OnEnvironmentKill(other, "DOMINO", 120);
                else WaveDirector.Instance.AddStyle(40, "DOMINO");
            }
            if (CameraDirector.Instance != null) CameraDirector.Instance.Shake(0.1f, 0.12f);
            Sound.Play(Sfx.BodyFall, 0.8f, other.Chest);
            return true;
        }
    }

    /// <summary>A body the crowd has moved on from: it sinks out of the floor's way, and is gone (never popped off it).</summary>
    public class BodySink : MonoBehaviour
    {
        float t;
        void Update()
        {
            t += Time.deltaTime;
            transform.position += Vector3.down * (0.45f * Time.deltaTime);
            if (t > 1.6f) Destroy(gameObject);
        }
    }
}
