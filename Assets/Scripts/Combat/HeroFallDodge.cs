using System.Collections.Generic;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>Things on their way down onto the floor (a stone from the murder holes, a chandelier, the crane's load): each
    /// says where it lands, how wide, and when, as its warning begins.</summary>
    public static class FallingThings
    {
        public struct Thing { public float x, y, radius, landsAt; }
        static readonly List<Thing> all = new List<Thing>();

        public static void Warn(float x, float floorY, float radius, float inSeconds)
        {
            all.RemoveAll(t => Time.time > t.landsAt || t.landsAt > Time.time + 10f);
            all.Add(new Thing { x = x, y = floorY, radius = radius, landsAt = Time.time + inSeconds });
        }

        public static void Clear() => all.Clear();

        /// <summary>The next thing to land on whoever stands here.</summary>
        public static bool Over(Vector3 p, out Thing thing)
        {
            thing = default;
            bool any = false;
            foreach (var t in all)
            {
                if (Time.time > t.landsAt + 0.05f || t.landsAt > Time.time + 10f) continue;
                if (Mathf.Abs(p.x - t.x) > t.radius + 0.25f || Mathf.Abs(p.y - t.y) > 1.2f) continue;
                if (!any || t.landsAt < thing.landsAt) { thing = t; any = true; }
            }
            return any;
        }
    }

    // THE FALLING DODGE: with something about to land on him, any swipe sideways is a roll out from under it, whatever is in his
    // hands and whoever stands there. (The swipe was a grab or a rush at a man, a cut with the blade: he stayed under it.)
    public partial class HeroController
    {
        const string FallRoll = "race_dodge";
        float rollExtra, rollDone;
        static int fallHints;
        static float fallHintAt = -99f;
        static bool fallLearned;

        /// <summary>Which way a sideways swipe goes; 0 for anything else.</summary>
        int SwipeSide(Command c)
        {
            switch (c)
            {
                case Command.DodgeLeft: case Command.RollLeft: return -1;
                case Command.DodgeRight: case Command.RollRight: return 1;
                case Command.DodgeForward:
                case Command.RunAcross: return AxisDir != 0 ? AxisDir : Facing;
                case Command.Cut: return Mathf.Abs(GestureInput.CutVector.x) > 0.7f ? (GestureInput.CutVector.x > 0f ? 1 : -1) : 0;
            }
            return 0;
        }

        /// <summary>Free to throw himself aside: standing or moving, or in a blow or a swing that holds nobody.</summary>
        bool CanFallRoll()
        {
            if (!Contact || !Grounded || CinematicLock || IsDead || OnLedge || InRampage || !body.Has(FallRoll)) return false;
            if (state == State.Idle) return true;
            if (state == State.Attack)
                return pendingExecution == null && pendingCrate == null && pendingDrum == null && !throwPending && !knifeThrowPending && !catchPending && !currentAttack.iai;
            if (state != State.Traverse || pickingUp != null || pickingProp != null) return false;
            if (farMove == "katana" || farMove == "rod") return farFoe == null || !farFoe.Held;
            return farMove == null && (traverse == "run_stop" || traverse == "run_turn" || traverse == "katana_retreat" || traverse == "rod_evade" || (traverse != null && traverse.Contains("_block_")));
        }

        /// <summary>How far he can go that way, up to `want`: to the zone's end or the floor's edge.</summary>
        float RoomToRoll(int dir, float want)
        {
            var p = transform.position;
            float room = Mathf.Clamp(dir > 0 ? arenaMaxX - p.x : p.x - arenaMinX, 0f, want);
            if (!LevelNav.Active || LevelNav.PlatformAt(p) < 0) return room;
            for (float d = 0.15f; d < room; d += 0.15f)
                if (LevelNav.PlatformAt(new Vector3(p.x + dir * d, p.y, p.z)) < 0) return Mathf.Max(0f, d - 0.3f);
            return room;
        }

        /// <summary>Every frame, before his state's own update takes the swipe. True: he's rolling.</summary>
        bool TryFallRoll()
        {
            var gi = GestureInput.Instance;
            if (gi == null || !Contact || !FallingThings.Over(transform.position, out var thing)) return false;
            FallHint();
            int dir = SwipeSide(gi.Peek());
            if (dir == 0 || !CanFallRoll()) return false;
            gi.Next();

            float x = transform.position.x;
            float Need(int d) => Mathf.Max(1.7f, (thing.x - x) * d + thing.radius + 0.4f);       // clear of it, from where he stands
            float room = RoomToRoll(dir, Need(dir));
            // a wall or an edge that way, no way clear: out by the other side
            if (room < Need(dir) - 0.3f && RoomToRoll(-dir, Need(-dir)) >= Need(-dir) - 0.05f) { dir = -dir; room = RoomToRoll(dir, Need(dir)); }
            // not into a man's arms: a little past him, if there's floor
            foreach (var e in Enemy.All)
                if (e != null && e.Alive && FloorDy(e) < 0.6f && Mathf.Abs(e.transform.position.x - (x + dir * room)) < 0.45f)
                { room = RoomToRoll(dir, room + 0.7f); break; }

            heldTap = Command.None;
            kBuffer = pipeBuffer = Command.None;
            ReleaseFarFoe();
            if (state == State.Attack) ResetString();
            if (carried != null) DropCarried();
            if (swordFx != null) swordFx.Emitting = false;
            running = false;
            SetFacing(dir);
            rolling = false;
            BeginTraverse(FallRoll, 0f);
            rollExtra = room - (body.Current != null ? body.Current.endShift : 0f);              // the clip's own travel, longer or shorter
            rollDone = 0f;
            // (nothing lands on him while he's rolling; nor if there was no way out at all)
            invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + 0.7f);
            if (room < Need(dir) - 0.35f) invulnerableUntil = Mathf.Max(invulnerableUntil, thing.landsAt + 0.15f);
            Sound.Play(Sfx.Whoosh, 0.8f, transform.position, 0.9f);
            Sound.Play(Sfx.Cloth, 1f, transform.position);
            Tell("dodge");
            fallLearned = true;
            return true;
        }

        /// <summary>The roll's extra travel, spread over it (the clip carries the rest, and hands it over as it ends).</summary>
        void UpdateFallRoll()
        {
            var e = body.Current;
            if (traverse != FallRoll || e == null) return;
            float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(body.Time / Mathf.Max(0.1f, e.Length * 0.8f)));
            var p = transform.position;
            p.x += Facing * rollExtra * (u - rollDone);
            transform.position = p;
            rollDone = u;
        }

        void FallHint()
        {
            var wd = WaveDirector.Instance;
            if (fallLearned || fallHints >= 3 || wd == null || CinematicLock || Time.unscaledTime < fallHintAt + 6f) return;
            fallHints++;
            fallHintAt = Time.unscaledTime;
            wd.ShowBanner(Application.isMobilePlatform ? "SWIPE SIDEWAYS: DODGE" : "Q / E: DODGE", 1.3f);
        }
    }
}
