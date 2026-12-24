using UnityEngine;

namespace ProjectInk
{
    // THE ROLL: one quick stroke, down and then sideways without lifting (GestureInput.Corner; V on a keyboard, the way A / D is held):
    // low out of a crowd, past the men beside him, and up facing them, whatever is in his hands, out of a punch or a swing too.
    // Blows go over him from when he's down till he's up again, not as he starts. (The body's ahead of where he stands till the
    // clip ends: a late one hit him back at the spot he'd left.) One that would have landed: time drops for a moment. Two one after the other, then he needs his breath. (Something falling on him: HeroFallDodge, where a plain sideways
    // swipe is enough.)
    public partial class HeroController
    {
        const float RollLength = 2.2f, RollMost = 3.6f, RollLeast = 0.7f;
        /// <summary>Of the clip (0.6 s): from here on nothing touches him.</summary>
        const float RollSafeFrom = 0.08f;
        const float RollKeep = 0.35f, RollString = 0.7f, RollRest = 0.75f;

        int rollWant, rollCount;
        float rollWantUntil = -1f, rollEndedAt = -9f, rollRestUntil = -9f, rollSide, rollZ;
        bool rolling, rollSafe, rollBeat;
        static int rollHints;
        static float rollHintAt = -99f;
        static bool rollLearned;

        /// <summary>In the roll he asked for.</summary>
        public bool Rolling => rolling && state == State.Traverse && traverse == FallRoll;

        /// <summary>Every frame, before his state's own update sees the command. True: he's just gone into it.</summary>
        bool TryRoll()
        {
            if (traverse != FallRoll) RollLift(0f);
            if (rolling && traverse != FallRoll) RollOver();                      // cut short (hit, held, a scene)
            if (!rolling && rollZ != 0f) RollLane(Mathf.MoveTowards(rollZ, 0f, 3f * Time.deltaTime));
            var gi = GestureInput.Instance;
            if (gi == null || !Contact) return false;
            var c = gi.Peek();
            if (c == Command.RollLeft || c == Command.RollRight)
            {
                gi.Next();
                rollWant = c == Command.RollLeft ? -1 : 1;
                rollWantUntil = Time.time + RollKeep;                              // (made a moment early: it waits for him)
            }
            if (rollWant == 0) { RollHint(); return false; }
            if (Time.time > rollWantUntil) { rollWant = 0; return false; }
            if (!CanFallRoll() || Time.time < rollRestUntil) return false;
            int dir = rollWant;
            rollWant = 0;

            float most = RoomToRoll(dir, RollMost);
            if (most < RollLeast) { Sound.Play(Sfx.Cloth, 0.6f, transform.position); return false; }   // a wall or an edge: no way there
            float room = RollLanding(dir, most);
            bool past = false;                                                     // men on the way
            foreach (var e in Enemy.All)
                if (InRollWay(e, dir, out float d) && d > 0.1f && d < room + 0.3f) past = true;

            heldTap = Command.None;
            ForgetThing();
            kBuffer = pipeBuffer = Command.None;
            ReleaseFarFoe();
            if (state == State.Attack) ResetString();
            if (swordFx != null) swordFx.Emitting = false;
            running = false;
            crouching = false;
            crouchHeldAt = -9f;
            SetFacing(dir);
            BeginTraverse(FallRoll, 0f);
            rollExtra = room - (body.Current != null ? body.Current.endShift : 0f);
            rollDone = 0f;
            rollSide = past ? 0.42f : 0f;                                         // round the men on our side of them, not through them
            rolling = true;
            rollSafe = rollBeat = false;
            if (Time.time - rollEndedAt > RollString) rollCount = 0;
            rollCount++;
            Sound.Play(Sfx.Whoosh, 0.8f, transform.position, 0.95f);
            Sound.Play(Sfx.Cloth, 1f, transform.position);
            Haptics.Vibrate();
            Tell("roll");
            rollLearned = true;
            return true;
        }

        bool InRollWay(Enemy e, int dir, out float d)
        {
            d = 0f;
            if (e == null || !e.Alive || e.IsDown || FloorDy(e) > 0.6f) return false;
            d = (e.transform.position.x - transform.position.x) * dir;
            return true;
        }

        /// <summary>How far he rolls: his own length of it, or on past the men till there's room to come up; none within reach,
        /// short of them; none at all (a wall behind them), wherever there's most.</summary>
        float RollLanding(int dir, float most)
        {
            float start = Mathf.Min(RollLength, most), best = start, bestClear = -1f;
            for (int i = 0; i < 40; i++)
            {
                // out from his own length first, then back from it
                float ahead = start + i * 0.1f, back = start - (i - 20) * 0.1f;
                float at = i < 20 ? ahead : back;
                if (at > most + 0.001f || at < RollLeast) continue;
                float clear = 9f;
                foreach (var e in Enemy.All)
                    if (InRollWay(e, dir, out float d)) clear = Mathf.Min(clear, Mathf.Abs(d - at));
                if (clear >= 0.8f) return at;
                if (clear > bestClear) { bestClear = clear; best = at; }
            }
            return best;
        }

        /// <summary>While he rolls: the part nothing touches, and his way round the men.</summary>
        void UpdateRoll()
        {
            if (!rolling || traverse != FallRoll || body.Current == null) return;
            float t = body.Time;
            if (!rollSafe && t >= RollSafeFrom)
            {
                rollSafe = true;
                invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + Mathf.Max(0f, body.Current.Length - t) + 0.03f);
                Sound.Play(Sfx.Land, 0.45f, transform.position, 1.15f);
            }
            if (rollSide > 0f) RollLane(-rollSide * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / Mathf.Max(0.1f, body.Current.Length))));
        }

        /// <summary>His own step out of the line (towards us: negative), kept apart from where the line is.</summary>
        void RollLane(float z)
        {
            var p = transform.position;
            p.z += z - rollZ;
            transform.position = p;
            rollZ = z;
        }

        void RollOver()
        {
            rolling = false;
            rollEndedAt = Time.time;
            if (rollCount >= 2) { rollRestUntil = Time.time + RollRest; rollCount = 0; }
        }

        /// <summary>The roll's end: up, facing the nearest of them. A boss beside him comes after him, a slower blow.</summary>
        void RollEnd()
        {
            if (!rolling) return;
            RollOver();
            RollLane(0f);
            var near = NearestThreat(4.5f);
            if (near != null) SetFacing(near.transform.position.x > transform.position.x ? 1 : -1);
            foreach (var e in Enemy.All)
                if (e != null && e.Boss && FloorDy(e) < 0.9f && Mathf.Abs(e.transform.position.x - transform.position.x) < 5f) e.FollowRoll();
        }

        /// <summary>A man's blow is landing now, within reach of where he is or just was: he's rolled out from under it.</summary>
        public void BlowOver(Enemy by)
        {
            if (!Rolling || rollBeat || !Invulnerable) return;
            rollBeat = true;
            if (TimeController.Instance != null) TimeController.Instance.SlowMo(0.35f, 0.65f, 0.03f, 0.2f);
            if (WaveDirector.Instance != null) WaveDirector.Instance.OnPerfectDodge("ROLLED CLEAR");
        }

        /// <summary>Men close on both sides of him and he has never done it: say how (three times at most).</summary>
        void RollHint()
        {
            var wd = WaveDirector.Instance;
            if (rollLearned || (StoryIntro.Instance != null && !StoryIntro.Taught("roll")) || rollHints >= 3 || wd == null || CinematicLock || state != State.Idle || Time.unscaledTime < rollHintAt + 14f || GestureInput.Capture) return;
            int l = 0, r = 0;
            foreach (var e in Enemy.All)
            {
                if (e == null || !e.Alive || e.Passive || e.Fleeing || e.Unaware || e.IsDown || e.Held || e.Puppeted || FloorDy(e) > 0.6f) continue;
                float dx = e.transform.position.x - transform.position.x;
                if (Mathf.Abs(dx) < 2.6f) { if (dx < 0f) l++; else r++; }
            }
            if (l == 0 || r == 0 || l + r < 3) return;
            rollHints++;
            rollHintAt = Time.unscaledTime;
            wd.ShowBanner(Application.isMobilePlatform ? "SURROUNDED  ·  DOWN, THEN SIDEWAYS IN ONE STROKE: ROLL OUT" : "SURROUNDED  ·  V: ROLL OUT", 2.6f);
        }
    }
}
