using UnityEngine;

namespace ProjectInk
{
    /// <summary>FIGHT MODE's slow motion (the story's levels in fight mode only: WaveDirector.ArenaMode). The moments
    /// that earn it, and only those, so it stays an event:
    ///   · the boss's entrance and his end, and the round's last man: always (the kill cam round him);
    ///   · two or three men down inside a second (DOUBLE, TRIPLE, MASSACRE): the kill cam on the last;
    ///   · a man finished by the room (a wall, the drum, the train, a fall, a table): the kill cam on him;
    ///   · a special finisher (a throw, CROSSFIRE, a thrown weapon): a beat of slow motion, now and then;
    ///   · LAST STAND: a man down while he's nearly done himself, once a round.
    /// The smaller ones keep three seconds apart (four for the specials), so it never becomes the fight's speed.</summary>
    public static class ArenaCine
    {
        public enum Kind { MultiKill, Environment, Special, RoundEnd, BossIn, BossDown, LastStand, Introduce }

        /// <summary>Set by the arena: is this man the round's last (nobody else to come, nobody else standing)?</summary>
        public static System.Func<Enemy, bool> IsRoundsLast;
        public static HeroController Hero;

        static float lastMinorAt = -10f, lastKillAt = -10f, lastStandAt = -100f;
        static int chain;

        public static void Reset() { lastMinorAt = lastKillAt = -10f; lastStandAt = -100f; chain = 0; }

        /// <summary>Every man the hero puts down (WaveDirector.RegisterKill in fight mode).</summary>
        public static void OnKill(Enemy e)
        {
            if (e == null) return;
            float now = Time.unscaledTime;
            chain = now - lastKillAt < 1.0f ? chain + 1 : 1;
            lastKillAt = now;
            if (IsRoundsLast != null && IsRoundsLast(e)) { Moment(Kind.RoundEnd, e.Chest, e.transform); return; }
            if (chain >= 2)
            {
                var wd = WaveDirector.Instance;
                if (wd != null) wd.AddStyle(chain >= 4 ? 400 : chain == 3 ? 260 : 150, chain >= 4 ? "MASSACRE!" : chain == 3 ? "TRIPLE!" : "DOUBLE!");
                Moment(Kind.MultiKill, e.Chest, e.transform);
                return;
            }
            if (Hero != null && Hero.Alive && Hero.Health < Hero.maxHealth * 0.25f && now - lastStandAt > 20f)
            {
                lastStandAt = now;
                if (WaveDirector.Instance != null) WaveDirector.Instance.AddStyle(200, "LAST STAND");
                Moment(Kind.LastStand, e.Chest, e.transform);
            }
        }

        public static void Moment(Kind k, Vector3 pivot, Transform who)
        {
            var tc = TimeController.Instance;
            var cam = CameraDirector.Instance;
            float now = Time.unscaledTime;
            bool minor = k == Kind.MultiKill || k == Kind.Environment || k == Kind.Special || k == Kind.LastStand;
            if (minor)
            {
                if (now - lastMinorAt < ((k == Kind.Special ? 4f : 3f) * (Enemy.Crowd ? 2.2f : 1f))) return;
                if (k == Kind.Special && Random.value > 0.45f) return;       // now and then, not every throw
                lastMinorAt = now;
            }
            switch (k)
            {
                case Kind.RoundEnd:
                    if (tc != null) tc.SlowMo(0.15f, 1.5f, 0.03f, 0.35f);
                    if (cam != null) cam.KillCam(pivot, 1.5f, 150f);
                    Sound.Play(Sfx.CineHit, 0.8f);
                    Haptics.Vibrate();
                    break;
                case Kind.BossIn:
                    if (tc != null) tc.SlowMo(0.35f, 1.6f, 0.1f, 0.4f);
                    if (cam != null && who != null) cam.Focus(who, 1.8f);
                    if (InkFx.Instance != null) InkFx.Instance.ImpactFlash(0.05f);
                    break;
                case Kind.BossDown:
                    if (tc != null) tc.SlowMo(0.12f, 1.8f, 0.02f, 0.5f);
                    if (cam != null) cam.KillCam(pivot, 1.8f, 170f);
                    if (InkFx.Instance != null) InkFx.Instance.ImpactFlash(0.07f);
                    Haptics.Vibrate();
                    break;
                case Kind.MultiKill:
                    if (tc != null) tc.SlowMo(0.28f, 0.9f, 0.03f, 0.3f);
                    if (cam != null) cam.KillCam(pivot, 0.9f, 90f);
                    Sound.Play(Sfx.CineHit, 0.5f);
                    break;
                case Kind.Environment:
                    if (tc != null) tc.SlowMo(0.3f, 1.0f, 0.03f, 0.3f);
                    if (cam != null) cam.KillCam(pivot, 1.0f, 100f);
                    break;
                case Kind.Special:
                    if (tc != null) tc.SlowMo(0.4f, 0.6f, 0.03f, 0.25f);
                    break;
                case Kind.Introduce:                                         // a new kind of man walks in: a look at him
                    if (tc != null) tc.SlowMo(0.55f, 0.9f, 0.08f, 0.3f);
                    if (cam != null && who != null) cam.Focus(who, 1.1f);
                    break;
                case Kind.LastStand:
                    if (tc != null) tc.SlowMo(0.45f, 0.8f, 0.05f, 0.3f);
                    Sound.Play(Sfx.CineHit, 0.45f);
                    break;
            }
        }
    }
}
