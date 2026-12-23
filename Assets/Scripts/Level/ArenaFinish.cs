using System.Collections;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>FIGHT MODE: the boss's end, for every level's boss (the Foreman, the Driver, Silas, the Handler, the
    /// Warden, or a stand-in). Enemy.FinalBlow catches the blow that would kill him: he staggers at the last of his
    /// health, out of reach of any more blows, and it hands him here (Enemy.StoryFinale = ArenaBossFinale). He gets a
    /// finish in the story's own moves, chosen by what the hero has in his hands; then he's down for good and the
    /// round is clear.
    ///   A  THE CATCH  the blow lands: a frozen frame, the flash; time all but stops; his men see it and run. He reels on
    ///                 his feet in slow motion, the camera easing round him, while the hero finishes his move.
    ///   B  THE MARKS  both on their marks, with room for all of it on flat, open floor (a cut hides any shift).
    ///   C  THE STRING a short string at full speed. Each blow lands on its clip's own contact frame and his body
    ///                 answers it (the chin, the body, folding over, the head snapping up). The camera cuts with it:
    ///                 over the hero's shoulder, then the reverse onto his face, then side on for the last.
    ///   D  THE BLOW   the last one: the frame freezes on it (ink, the streak, the iron knocked out of his hand);
    ///                 then deep slow motion.
    ///   E  THE FALL   fists or the pipe: he's lifted off his feet and thrown down, the floor shaking. The knife, or no
    ///                 room: he drops where he stands. The katana: the pass, through him, the blade home with a click,
    ///                 and only then does he fall.
    ///   F  THE HOLD   time comes back; low beside the body, the hero standing over it; his name in the bar: DOWN.
    ///   G  OUT        he's a body like the others; the score; the bars go, the camera eases back; the round clears.
    /// No words: fight mode has none.</summary>
    public partial class StoryIntro
    {
        /// <summary>One blow of the finish: the hero's clip at its rate, his answer to it, how far it drives him back,
        /// how it sounds, the frozen frames on it.</summary>
        struct FnBlow
        {
            public string clip, react;
            public float rate, push;
            public Sfx sfx;
            public int stop;
            public FnBlow(string clip, string react, float rate, float push, Sfx sfx, int stop)
            { this.clip = clip; this.react = react; this.rate = rate; this.push = push; this.sfx = sfx; this.stop = stop; }
        }

        enum FnEnd { Launch, Drop, Pass, Down }          // Down: his own finisher left him on the floor already

        // the hands: a different string each time he's met (rounds 3, 6, 9 ...)
        static readonly FnBlow[][] FnFists =
        {
            new[] { new FnBlow("jab", "hit_chin", 1.25f, 0.12f, Sfx.PunchLight, 3), new FnBlow("cross", "hit_front", 1.2f, 0.18f, Sfx.PunchHeavy, 4),
                    new FnBlow("liver_hook", "fold", 1.1f, 0.06f, Sfx.PunchHeavy, 5), new FnBlow("rising_knee", "hit_up", 1.05f, 0.28f, Sfx.Kick, 6),
                    new FnBlow("head_kick", "knockdown", 1f, 0f, Sfx.Kick, 16) },
            new[] { new FnBlow("lead_hook", "hit_chin", 1.2f, 0.12f, Sfx.PunchLight, 3), new FnBlow("body_cross", "hit_body", 1.15f, 0.1f, Sfx.PunchHeavy, 4),
                    new FnBlow("uppercut", "hit_up", 1.1f, 0.24f, Sfx.PunchHeavy, 6), new FnBlow("overhand", "knockdown", 1f, 0f, Sfx.PunchHeavy, 16) },
            new[] { new FnBlow("elbow", "hit_chin", 1.2f, 0.1f, Sfx.PunchHeavy, 3), new FnBlow("hook", "hit_front", 1.15f, 0.16f, Sfx.PunchHeavy, 4),
                    new FnBlow("knee", "fold", 1.1f, 0.06f, Sfx.Kick, 5), new FnBlow("side_kick", "knockdown", 1f, 0f, Sfx.Kick, 16) },
        };
        // the pipe (the rod's swings)
        static readonly FnBlow[] FnRod =
        {
            new FnBlow("rod_jab", "hit_front", 1.2f, 0.14f, Sfx.PipeHit, 3), new FnBlow("rod_backhand", "hit_chin", 1.15f, 0.16f, Sfx.PipeHit, 4),
            new FnBlow("rod_rising", "hit_up", 1.1f, 0.26f, Sfx.PipeHit, 6), new FnBlow("rod_spin", "knockdown", 1f, 0f, Sfx.PipeHit, 16),
        };
        // the katana: two cuts and the pass
        static readonly FnBlow[] FnBlade =
        {
            new FnBlow("kesa", "hit_front", 1.15f, 0.1f, Sfx.SwordHit, 4), new FnBlow("kiriage", "head_back", 1.1f, 0.14f, Sfx.SwordHit, 5),
            new FnBlow("katana_pass", "cut_down", 1f, 0f, Sfx.SwordHit, 8),
        };
        // the knife: two cuts and the thrust he folds over
        static readonly FnBlow[] FnKnife =
        {
            new FnBlow("kesa", "hit_front", 1.2f, 0.1f, Sfx.SwordHit, 3), new FnBlow("kiriage", "hit_chin", 1.15f, 0.12f, Sfx.SwordHit, 4),
            new FnBlow("tsuki", "fold", 1f, 0f, Sfx.SwordHit, 14),
        };

        const float FnBars = 60f;            // the bars, in the story's 720-line units
        const float FnFollow = 0.12f;        // game seconds from a blow's contact to the next one's start
        const float FnLaunch = 2.2f;         // how far the last blow throws him, metres

        bool fnOn;
        float fnTitleAt = -1f;
        string fnTitle;
        Vector3 fnCamPos, fnCamLook;
        float fnCamFov = 34f;

        /// <summary>The boss's last blow (Enemy.FinalBlow holds him at the last of his health): his finish.</summary>
        void ArenaBossFinale(Enemy e, HitInfo hit)
        {
            if (fnOn || e == null || hero == null || hero.IsDead) return;
            StartCoroutine(BossFinish(e));
        }

        IEnumerator BossFinish(Enemy b)
        {
            fnOn = true;
            fnTitleAt = -1f;
            fnTitle = FightMode.Current != null ? FightMode.Current.boss : "THE BOSS";
            var tc = TimeController.Instance;
            var fx = InkFx.Instance;
            int side = hero.transform.position.x <= b.transform.position.x ? 1 : -1;     // the way from the hero to him

            // ------------------------------------------------------------ A: the catch
            if (tc != null) { tc.Clear(); tc.HitStop(10); tc.SlowMo(0.22f, 1.4f, 0.02f, 0.35f); }
            if (fx != null) fx.ImpactFlash(0.08f);
            Sound.Play(Sfx.CineMassive, 1f);
            Sound.Play(Sfx.SlowmoIn, 0.8f);
            Sound.Tension(false);
            Haptics.Vibrate();
            hero.EndRampage();
            hero.CineLock();                                     // (physics on: he finishes landing his blow)
            hero.CineGuard = true;                               // (a swinging hook, a barrel: nothing breaks into it)
            if (cam != null) cam.CancelOrbit();
            FnScatter(b);
            bool dazed = false, heroSet = false;
            for (float sa = 0f; ;)
            {
                if (b == null) { FnAbort(); yield break; }
                float dt = StoryDt;
                sa += dt;
                barsPx = Mathf.MoveTowards(barsPx, FnBars, dt * FnBars * 4f);
                if (!dazed && sa > 0.3f && b.Grounded) { dazed = true; b.PuppetPlay(b.body.Has("dazed") ? "dazed" : "idle", 0.25f, 0.8f); }
                if (!heroSet && hero.Grounded && sa > 0.25f)
                {
                    heroSet = true;
                    hero.FaceTowards(b.transform.position.x);
                    hero.body.Play(FnGuard(), 0.25f);
                }
                var piv = b.Chest;
                var rot = Quaternion.Euler(0f, Mathf.Lerp(-14f, 10f, CineCam.Ease(sa / 1.4f)) * side, 0f);
                FnShot(piv + rot * new Vector3(0f, -0.35f, -3.8f), piv, 34f, CineCam.Ease(sa / 0.3f));
                if ((b.Grounded && hero.Grounded && sa > 0.75f) || sa > 1.7f) break;
                yield return null;
            }

            // ------------------------------------------------------------ B: the marks
            if (tc != null) tc.Clear();
            // a boss with a finisher of his own (Finishers.cs): that, then the same fall, hold and out
            var sig = FinFor(FnBossKey(), b);
            if (sig != null) { yield return FinFight(b, sig, side); yield break; }
            var combo = FnCombo(out FnEnd end);
            float y0 = b.Grounded ? b.transform.position.y : Fighter.GroundY(b.transform.position);
            float scale = Mathf.Max(0.8f, b.transform.localScale.x);
            float gap = 0.05f + 0.15f * (scale - 1f);
            float travel = 0f;
            foreach (var bl in combo) travel += bl.push;
            var firstEntry = hero.body.moves != null ? hero.body.moves.Get(combo[0].clip) : null;
            float firstReach = firstEntry != null && firstEntry.reach > 0.05f ? firstEntry.reach : 0.95f;
            float before = firstReach + gap + 0.6f;
            float after = end == FnEnd.Pass ? 2.6f : end == FnEnd.Launch ? travel + FnLaunch + 0.9f : travel + 1.2f;
            if (!FnPlace(b.transform.position.x, y0, before, after, ref side, out float bx) && end == FnEnd.Launch)
            {
                end = FnEnd.Drop;                                // no room to throw him: he drops where he stands
                after = travel + 1.2f;
                FnPlace(b.transform.position.x, y0, before, after, ref side, out bx);
            }
            float headroom = FnHeadroom(bx, y0);
            float arc = Mathf.Clamp(headroom - 1.35f * scale - 0.4f, 0.15f, 0.75f);
            b.Puppet();
            hero.CinePuppet();
            hero.CineTrails(true);
            b.PuppetPose(new Vector3(bx, y0, 0f));
            b.SetFacing(-side);
            float hx = bx - side * (firstReach + gap);
            hero.CinePose(new Vector3(hx, y0, 0f));
            hero.SetFacing(side);
            b.PuppetPlay(b.body.Has("dazed") ? "dazed" : "idle", 0.2f, 0.6f);         // out on his feet
            hero.body.Play(FnGuard(), 0.1f);
            Sound.Play(Sfx.WhooshBig, 0.8f);
            bool blade = hero.Style == FightStyle.Sword || hero.Style == FightStyle.Knife;

            // ------------------------------------------------------------ C, D: the string and the last blow
            float bossX = bx, pushFrom = bx, pushTo = bx, pushAt = -1f, g = 0f, landX = bx;
            MoveSet.Entry lastEntry = null;
            for (int i = 0; i < combo.Length; i++)
            {
                var bl = combo[i];
                bool last = i == combo.Length - 1;
                var entry = hero.body.Play(bl.clip, 0.05f, true, bl.rate);
                if (entry == null) break;
                lastEntry = entry;
                float hitT = entry.hitTime > 0f ? entry.hitTime : entry.Length * 0.35f;
                float reach = entry.reach > 0.05f ? entry.reach : firstReach;
                bool pass = last && end == FnEnd.Pass;
                float hx0 = hx;
                Sound.Play(blade || hero.Style == FightStyle.Pipe ? Sfx.SwordSwing : Sfx.Whoosh, 0.9f, hero.Chest);
                if (last) Sound.Play(Sfx.HeroEffort, 1f, hero.transform.position);
                if (pass)
                {
                    // he's held where he stands for it (the story's pass): through him, the blade home, then he falls
                    b.PuppetPlay(b.body.Has("k_parried") ? "k_parried" : "hit_front", 0.05f);
                    if (tc != null) tc.SlowMo(0.35f, 1.0f, 0.02f, 0.25f);
                    Sound.Play(Sfx.FlashCut, 1.2f, hero.transform.position);
                    break;
                }
                bool struck = false;
                while (true)
                {
                    if (b == null) { FnAbort(); yield break; }
                    float gdt = Time.deltaTime;
                    g += gdt;
                    float t = hero.body.Time;
                    // stepping in to where this blow lands, over its wind-up
                    if (!struck)
                    {
                        float want = bossX - side * (reach + gap) - side * entry.endShift * (hitT / Mathf.Max(0.01f, entry.Length));
                        hx = Mathf.Lerp(hx0, want, CineCam.Ease(t / Mathf.Max(0.01f, hitT)));
                        hero.CinePose(new Vector3(hx, y0, 0f));
                    }
                    // the last blow driving him back
                    if (pushAt >= 0f)
                    {
                        float k = Mathf.Clamp01((g - pushAt) / 0.18f);
                        bossX = Mathf.Lerp(pushFrom, pushTo, 1f - (1f - k) * (1f - k));
                        b.PuppetPose(new Vector3(bossX, y0, 0f));
                    }
                    FnStringShot(i, combo.Length, bossX, hx, y0, side, g);
                    if (!struck && t >= hitT)
                    {
                        struck = true;
                        if (last) break;
                        FnImpact(b, bl, i, side, blade);
                        pushFrom = bossX; pushTo = bossX + side * bl.push; pushAt = g;
                    }
                    if (struck && t >= hitT + FnFollow * bl.rate) break;
                    yield return null;
                }
                if (b == null) { FnAbort(); yield break; }
                // the next one starts from where this one's step left him
                if (!last && Mathf.Abs(entry.endShift) > 0.001f)
                {
                    hx += side * entry.endShift * Mathf.Clamp01(hero.body.Time / Mathf.Max(0.01f, entry.Length));
                    hero.CinePose(new Vector3(hx, y0, 0f));
                }
                if (last)
                {
                    // D: the frame freezes on it
                    if (pushAt >= 0f) { bossX = pushTo; b.PuppetPose(new Vector3(bossX, y0, 0f)); }
                    FnLastBlow(b, bl, side, blade);
                    float freezeEnd = Time.unscaledTime + bl.stop / 60f + 0.02f;
                    var p0 = fnCamPos;
                    while (Time.unscaledTime < freezeEnd)
                    {
                        if (b == null) { FnAbort(); yield break; }
                        float k = 1f - (freezeEnd - Time.unscaledTime) / (bl.stop / 60f + 0.02f);
                        FnShot(Vector3.Lerp(p0, fnCamLook, 0.16f * CineCam.Ease(k)), fnCamLook, fnCamFov);
                        yield return null;
                    }
                }
            }
            if (b == null) { FnAbort(); yield break; }

            // ------------------------------------------------------------ E: the fall
            if (end == FnEnd.Pass)
            {
                yield return FnPass(b, bossX, y0, side);
                landX = b != null ? b.transform.position.x : bossX;
            }
            else
            {
                yield return FnFall(b, end, bossX, y0, side, arc, lastEntry, false);
                if (b == null) { FnAbort(); yield break; }
                landX = fnLandX;
            }

            yield return FnHoldOut(b, end, landX, y0, side, scale);
        }

        float fnLandX;

        /// <summary>E, the fall (not the pass): thrown off his feet (Launch) or dropped where he stands (Drop), the camera
        /// with him; then a little way on along the floor. `launched`: his own finisher already has him tipping back (its
        /// last frame is knockdown's sixth): the fall picks up from there. Where he ends: fnLandX.</summary>
        IEnumerator FnFall(Enemy b, FnEnd end, float bossX, float y0, int side, float arc, MoveSet.Entry lastEntry, bool launched)
        {
            var tc = TimeController.Instance;
            float hx = hero.transform.position.x;
            float landX = bossX;

                // (about 1.8 real seconds in the air: slow enough to see, never a wait)
                float L = end == FnEnd.Launch ? FnLaunch : 0.7f, H = end == FnEnd.Launch ? arc : 0.15f, T = end == FnEnd.Launch ? 0.55f : 0.42f;
                if (tc != null) tc.SlowMo(end == FnEnd.Launch ? 0.3f : 0.35f, end == FnEnd.Launch ? 1.6f : 1.2f, 0.02f, 0.5f);
                b.PuppetPlay("knockdown", launched ? 0.08f : 0.03f, end == FnEnd.Launch ? 0.9f : 1f);
                if (launched) b.body.Seek(0.2f);
                float x0 = bossX, u = 0f, airT = 0f;
                bool heroDone = false;
                landX = x0 + side * L;
                while (u < 1f)
                {
                    if (b == null) { FnAbort(); yield break; }
                    airT += Time.deltaTime;
                    u = Mathf.Clamp01(airT / T);
                    float ease = 1f - (1f - u) * (1f - u);
                    b.PuppetPose(new Vector3(x0 + side * L * ease, y0 + H * 4f * u * (1f - u), 0f));
                    if (!heroDone && hero.body.Finished) { heroDone = true; FnToRest(lastEntry, ref hx, y0, side); }
                    // in the air with him, slowly round him
                    var bc = b.Chest;
                    var hc = hero.transform.position + Vector3.up * 0.92f;
                    var piv = Vector3.Lerp((bc + hc) * 0.5f, bc, 0.5f);
                    float ang = Mathf.Lerp(-22f, 14f, CineCam.Ease(u)) * side;
                    FnShot(piv + Quaternion.Euler(0f, ang, 0f) * new Vector3(0f, -0.3f, -3.7f), piv, 36f);
                    yield return null;
                }
                // into the floor
                FnLanding(b, new Vector3(landX, y0, 0f), side, end == FnEnd.Launch);
                // a little way on along it
                for (float s = 0f; s < 0.28f;)
                {
                    if (b == null) { FnAbort(); yield break; }
                    s += Time.deltaTime;
                    float k = Mathf.Clamp01(s / 0.28f);
                    b.PuppetPose(new Vector3(landX + side * 0.3f * (1f - (1f - k) * (1f - k)), y0, 0f));
                    if (!heroDone && hero.body.Finished) { heroDone = true; FnToRest(lastEntry, ref hx, y0, side); }
                    FnShot(new Vector3(landX - side * 4.2f, y0 + 0.35f, -4.6f), new Vector3(landX - side * 0.6f, y0 + 0.7f, 0f), 40f);
                    yield return null;
                }
                landX += side * 0.3f;
                if (!heroDone) FnToRest(lastEntry, ref hx, y0, side);
            
            fnLandX = landX;
        }

        /// <summary>F, the hold, and G, out: the hero stands over him, his name with DOWN; he's a body; the score.</summary>
        IEnumerator FnHoldOut(Enemy b, FnEnd end, float landX, float y0, int side, float scale)
        {
            float hx = hero.transform.position.x;
            // ------------------------------------------------------------ F: the hold
            if (b != null) b.EyesShut = true;                    // (he's a body from here, though he only counts as dead at G)
            fnTitleAt = Time.unscaledTime;
            Sound.Play(Sfx.CineHit, 0.9f);
            hero.CineTrails(false);
            // with his hands empty he walks up to him (at the walk's own pace, so his feet stay planted) and stands over
            // him; with a weapon, or after the pass, he stays where it left him
            float stopX = landX - side * (0.95f + 0.25f * scale);
            bool walking = end != FnEnd.Pass && hero.Style == FightStyle.Fists && hero.body.Has("walk_alone")
                           && (stopX - hero.transform.position.x) * side > 0.6f;
            bool walked = walking;
            const float walkRate = 1.1f, walkPace = 0.991f * walkRate;        // (walk_alone covers 0.991 m/s at 1)
            if (walking) hero.body.Play("walk_alone", 0.3f, true, walkRate);
            float stood = 0f;
            for (float hold = 0f; hold < 4f;)
            {
                if (b == null) break;
                float dt = StoryDt;
                hold += dt;
                if (walking)
                {
                    hx = Mathf.MoveTowards(hero.transform.position.x, stopX, walkPace * Time.deltaTime);
                    hero.CinePose(new Vector3(hx, y0, 0f));
                    if (Mathf.Abs(hx - stopX) < 0.005f) { walking = false; hero.body.Play(FnRest(), 0.3f); }
                }
                else stood += dt;
                var hp = hero.transform.position;
                if (end != FnEnd.Pass) hero.FaceTowards(landX);          // (after the pass his back stays to him)
                float u = CineCam.Ease(hold / (walked ? 2.6f : 1.5f));
                if (end == FnEnd.Pass)
                    FnShot(new Vector3(hp.x + side * Mathf.Lerp(1.7f, 1.35f, u), y0 + 0.55f, Mathf.Lerp(-2.4f, -2.1f, u)),
                           new Vector3(hp.x - side * 0.5f, y0 + 1.05f, 0f), Mathf.Lerp(36f, 32f, u));
                else
                    // low beside the body, looking up at him (coming up to it, then standing over it)
                    FnShot(new Vector3(landX + side * Mathf.Lerp(0.9f, 0.55f, u), y0 + 0.3f, Mathf.Lerp(-2.9f, -2.4f, u)),
                           new Vector3(hp.x, y0 + 1.15f, 0f), Mathf.Lerp(34f, 30f, u));
                if (!walking && stood >= (walked ? 0.8f : 1.5f)) break;
                yield return null;
            }

            // ------------------------------------------------------------ G: out
            if (b != null)
            {
                b.PuppetDie();                                   // (he settles as a body where he lies)
                if (director != null)
                {
                    director.OnBossFinished(b, fnTitle + "  DOWN");
                    director.AddArenaScore(1500 * arRound, null);
                }
            }
            yield return FnLetGo();
            arBossDown = true;
        }

        /// <summary>A boss with his own finisher (Finishers.cs), in fight mode: the iron out of his hand, the pair; then the
        /// same fall (TIMBER launches him) or none (it left him down), the hold and out.</summary>
        IEnumerator FinFight(Enemy b, FinSpec s, int side)
        {
            float y0 = b.Grounded ? b.transform.position.y : Fighter.GroundY(b.transform.position);
            float scale = Mathf.Max(0.8f, b.transform.localScale.x);
            FnDisarm(b, side);
            yield return PlayFinisher(b, s);
            if (b == null) { FnAbort(); yield break; }
            if (!s.launches) yield return FinSettle(b, s);          // down already: moved on to where his clip left him
            if (s.keepRoots)
            {
                // held in its own hold a moment (the grip), then let go, on the cut to the hold's shot
                for (float t = 0f; t < 1.2f && b != null; t += Time.unscaledDeltaTime) yield return null;
                FinRelease(b, s);
            }
            if (b == null) { FnAbort(); yield break; }
            side = hero.Facing;
            float bossX = b.transform.position.x, landX = bossX;
            var end = s.launches ? FnEnd.Launch : FnEnd.Down;
            if (end == FnEnd.Launch)
            {
                float arc = Mathf.Clamp(FnHeadroom(bossX, y0) - 1.35f * scale - 0.4f, 0.15f, 0.75f);
                yield return FnFall(b, end, bossX, y0, side, arc, hero.body.Current, true);
                if (b == null) { FnAbort(); yield break; }
                landX = fnLandX;
            }
            yield return FnHoldOut(b, end, landX, y0, side, scale);
        }

        /// <summary>Which boss this round's is (the chapters' set pieces: StoryArena.ArenaBossSetPiece).</summary>
        string FnBossKey() => chapter == 1 ? "foreman" : chapter == 3 ? "driver" : chapter == 4 ? "silas" : chapter == 5 ? "handler" : chapter == 6 ? "warden" : "";

        // ================================================================ the pass (the katana)

        IEnumerator FnPass(Enemy b, float bossX, float y0, int side)
        {
            var tc = TimeController.Instance;
            var fx = InkFx.Instance;
            var entry = hero.body.Current;
            float len = entry != null ? entry.Length : 1.33f, click = entry != null && entry.hitTime > 0f ? entry.hitTime : len * 0.95f;
            float shift = entry != null && Mathf.Abs(entry.endShift) > 0.5f ? entry.endShift : 3.2f;
            float hx = hero.transform.position.x, endX = hx + side * shift;
            bool streak = false, clicked = false, moved = false, fell = false;
            float clickAt = -1f, fellAt = -1f;
            while (true)
            {
                if (b == null) yield break;
                float t = moved ? len : hero.body.Time;
                if (!streak && t >= len * 0.22f)
                {
                    // through him: the cut, a line of light along the way he went
                    streak = true;
                    var c = new Vector3(bossX, y0 + 1.0f * b.transform.localScale.y, 0f);
                    StreakFx.Slash(c, new Vector3(side, 0.05f, 0f), 3.6f, 0.06f, 0.5f);
                    Sound.Play(Sfx.SwordHit, 0.8f, c, 1.2f);
                    b.PuppetFlash();
                }
                if (!clicked && t >= click)
                {
                    // the blade home: the click; only now does he know
                    clicked = true;
                    clickAt = Time.unscaledTime;
                    Sound.Play(Sfx.Latch, 1f, hero.transform.position);
                    if (tc != null) { tc.Clear(); tc.HitStop(6); tc.SlowMo(0.3f, 1.4f, 0.02f, 0.6f); }
                }
                if (!moved && (hero.body.Finished || t >= len))
                {
                    // where the pass took him: past him, his back to him
                    moved = true;
                    hero.CinePose(new Vector3(endX, y0, 0f));
                    hero.SetFacing(side);
                    hero.body.Play(FnRest(), 0.12f);
                }
                if (clicked && !fell && Time.unscaledTime - clickAt > 0.22f)
                {
                    fell = true;
                    fellAt = Time.unscaledTime;
                    b.PuppetPlay(b.body.Has("cut_down") ? "cut_down" : "knockdown", 0.04f);
                    var c = b.Chest;
                    if (fx != null) { fx.Splash(c, Vector3.up, 40, b.InkColor); fx.Splash(c, new Vector3(-side, 0.4f, 0f), 30, b.InkColor); }
                    Sound.Play(Sfx.SwordHit, 1.1f, c);
                    Sound.Play(Sfx.FlashCut, 0.8f, c);
                    Sound.Play(Sfx.BruteHurt, 1f, c, 0.7f);
                    if (tc != null) tc.HitStop(8);
                    if (cam != null) cam.Shake(0.15f, 0.2f);
                    Haptics.Vibrate();
                }
                // the shots: side on and wide for the pass; then low in front of him, the man behind him
                if (!moved) FnShot(new Vector3((hx + endX) * 0.5f, y0 + 0.95f, -5.2f), new Vector3((hx + endX) * 0.5f, y0 + 0.9f, 0f), 38f);
                else FnShot(new Vector3(endX + side * 1.7f, y0 + 0.55f, -2.4f), new Vector3(endX - side * 0.5f, y0 + 1.05f, 0f), 36f);
                if (fell && b.body.Finished) break;
                if (fell && Time.unscaledTime - fellAt > 3f) break;
                yield return null;
            }
            if (b == null) yield break;
            // down on his face where the cut put him (the story's pass: LandThrown)
            var e = b.body.Current;
            float sh = e != null ? e.endShift : 0f;
            var p = b.transform.position;
            p.x += b.Facing * sh;
            b.PuppetPose(new Vector3(p.x, y0, 0f));
            // cut_down ends exactly on prone's first frame where its shift has just put him: played out, a cut
            if (e != null && e.name == "cut_down" && b.body.Finished && b.body.Has("prone")) b.body.Play("prone", 0f, true, 1f, true);
            else b.PuppetPlay(b.body.Has("prone") ? "prone" : "knockdown", 0.12f);
            var at = new Vector3(p.x, y0, 0f);
            if (fx != null) { fx.Burst(at + Vector3.up * 0.05f, 1.6f); fx.Stain(at, b.InkColor, 2.2f, false); }
            Sound.Play(Sfx.BodyFall, 1f, at, 0.75f);
            Sound.Play(Sfx.BruteDeath, 0.9f, at);
            if (cam != null) cam.Shake(0.25f, 0.3f);
        }

        // ================================================================ the beats

        /// <summary>The string for what he has in his hands (and, with them empty, a different one each time).</summary>
        FnBlow[] FnCombo(out FnEnd end)
        {
            end = FnEnd.Launch;
            FnBlow[] c;
            if (hero.Style == FightStyle.Sword && FnHas(FnBlade)) { c = FnBlade; end = FnEnd.Pass; }
            else if (hero.Style == FightStyle.Pipe && FnHas(FnRod)) c = FnRod;
            else if (hero.Style == FightStyle.Knife && FnHas(FnKnife)) { c = FnKnife; end = FnEnd.Drop; }
            else
            {
                int visit = Mathf.Max(0, arRound / 3 - 1);
                c = FnFists[visit % FnFists.Length];
                if (!FnHas(c)) c = FnFists[0];
            }
            return c;
        }

        bool FnHas(FnBlow[] c)
        {
            foreach (var bl in c) if (!hero.body.Has(bl.clip)) return false;
            return true;
        }

        string FnGuard() => hero.Style == FightStyle.Sword && hero.body.Has("katana_guard") ? "katana_guard"
                          : hero.Style == FightStyle.Pipe && hero.body.Has("rod_guard") ? "rod_guard" : "idle";

        /// <summary>Off the last blow and into his rest, from where its step left him (its end shift).</summary>
        void FnToRest(MoveSet.Entry e, ref float hx, float y0, int side)
        {
            if (e != null && hero.body.Current == e && Mathf.Abs(e.endShift) > 0.001f)
            {
                hx += side * e.endShift * Mathf.Clamp01(hero.body.Time / Mathf.Max(0.01f, e.Length));
                hero.CinePose(new Vector3(hx, y0, 0f));
            }
            hero.body.Play(FnRest(), 0.35f);
        }

        /// <summary>How he stands once it's over: the blade home, or the hands down.</summary>
        string FnRest() => hero.Style == FightStyle.Sword && hero.body.Has("iai_hold") ? "iai_hold"
                         : hero.body.Has("idle_loose") ? "idle_loose" : "idle";

        /// <summary>A blow of the string landing: his body answers it.</summary>
        void FnImpact(Enemy b, FnBlow bl, int i, int side, bool blade)
        {
            b.PuppetPlay(b.body.Has(bl.react) ? bl.react : "hit_front", 0.03f);
            b.PuppetFlash();
            bool head = bl.react == "hit_chin" || bl.react == "hit_up" || bl.react == "head_back";
            var hd = b.body.Bone("head");
            var at = head && hd != null ? hd.position : b.Chest;
            var d = bl.react == "hit_up" ? new Vector3(side * 0.4f, 1f, 0f) : bl.react == "fold" || bl.react == "hit_body" ? new Vector3(side, -0.2f, 0f) : new Vector3(side, 0.35f, 0f);
            var fx = InkFx.Instance;
            if (fx != null) fx.Splash(at, d, 18 + i * 8, b.InkColor);
            StreakFx.Slash(at, d, 2.0f + i * 0.35f, 0.05f + i * 0.01f, 0.22f);
            if (blade) StreakFx.Sparks(at, d, 8, 6f);
            Sound.Play(bl.sfx, 1f, at, 0.98f - i * 0.04f);
            if (i >= 2) Sound.Play(Sfx.BruteHurt, 0.8f, at, 0.85f);
            if (TimeController.Instance != null) TimeController.Instance.HitStop(bl.stop);
            if (cam != null) cam.Shake(0.07f + i * 0.04f, 0.14f);
        }

        /// <summary>The last blow: the frozen frame, the ink, the iron out of his hand.</summary>
        void FnLastBlow(Enemy b, FnBlow bl, int side, bool blade)
        {
            var tc = TimeController.Instance;
            var fx = InkFx.Instance;
            var hd = b.body.Bone("head");
            var at = bl.clip == "liver_hook" || bl.clip == "tsuki" || bl.clip == "side_kick" || hd == null ? b.Chest : hd.position;
            if (tc != null) { tc.Clear(); tc.HitStop(bl.stop); }
            b.PuppetFlash();
            if (fx != null) { fx.ImpactFlash(0.1f); fx.Splash(at, new Vector3(side, 0.25f, 0f), 60, b.InkColor); fx.Burst(at, 1.2f); }
            StreakFx.Slash(at, new Vector3(side, -0.25f, 0f), 3.4f, 0.08f, 0.4f);
            StreakFx.Sparks(at, new Vector3(side, 0.1f, 0f), 18, 9f);
            Sound.Play(Sfx.CineMassive, 1f);
            Sound.Play(bl.sfx, 1f, at, 0.8f);
            Sound.Play(Sfx.Bone, 1f, at);
            Sound.Play(Sfx.BruteHurt, 1f, at, 0.7f);
            if (cam != null) cam.Shake(0.35f, 0.3f);
            Haptics.Vibrate();
            FnDisarm(b, side);
        }

        /// <summary>He hits the floor: it shakes, the ink, the lamps swing.</summary>
        void FnLanding(Enemy b, Vector3 p, int side, bool big)
        {
            var tc = TimeController.Instance;
            var fx = InkFx.Instance;
            if (fx != null)
            {
                fx.Burst(p + Vector3.up * 0.05f, big ? 2.4f : 1.4f);
                fx.Splash(p + Vector3.up * 0.2f, Vector3.up, big ? 70 : 35, b.InkColor);
                fx.Stain(p, b.InkColor, big ? 2.6f : 1.8f, false);
                fx.StainWall(p.x + side * Random.Range(0.4f, 1.2f), p.y + Random.Range(0.6f, 1.6f), b.InkColor, 1.6f);
                fx.ImpactFlash(0.05f);
            }
            StreakFx.Ring(p, big ? 4.2f : 2.6f, 0.4f, 0.1f);
            StreakFx.Sparks(p, Vector3.up, big ? 22 : 12, 8f);
            if (tc != null) { tc.Clear(); tc.HitStop(6); tc.SlowMo(0.4f, 1.1f, 0.02f, 0.6f); }
            if (cam != null) cam.Shake(big ? 0.45f : 0.25f, 0.5f);
            foreach (var lamp in FindObjectsByType<LampFlicker>()) lamp.Shake(big ? 1.4f : 0.8f);
            Sound.Play(Sfx.Boom, big ? 1f : 0.7f, p);
            Sound.Play(Sfx.BodyFall, 1f, p, 0.7f);
            Sound.Play(Sfx.BruteDeath, 1f, p);
            Haptics.Vibrate();
        }

        /// <summary>The iron, the crowbar, the knife: out of his hand and onto the floor (there to be taken).</summary>
        void FnDisarm(Enemy b, int side)
        {
            foreach (var t in b.GetComponentsInChildren<Transform>())
            {
                if (t == null || !t.gameObject.activeInHierarchy) continue;
                FightStyle kind;
                if (t.name == "Pipe") kind = FightStyle.Pipe;
                else if (t.name == "Knife") kind = FightStyle.Knife;
                else continue;
                var at = t.position;
                t.gameObject.SetActive(false);
                if (director != null && director.weaponMaterial != null && !FightMode.TwistOn(FightMode.Twist.BareKnuckle))
                    WeaponPickup.Spawn(kind, kind == FightStyle.Knife ? 3 : 14, new Vector3(at.x, b.transform.position.y, 0f), director.weaponMaterial, true, side * 3.2f);
                Sound.Play(Sfx.MetalClang, 0.8f, at, 1.1f);
                break;
            }
        }

        /// <summary>His men: they see him go, and run.</summary>
        void FnScatter(Enemy boss)
        {
            if (director != null) director.CancelIncoming();
            var from = (boss.transform.position + hero.transform.position) * 0.5f;
            foreach (var o in Enemy.All.ToArray())
            {
                if (o == null || o == boss || !o.Alive) continue;
                o.Flee(from);
                if (!o.Fleeing) o.Vanish();                      // (one who can't run: gone)
            }
        }

        // ================================================================ the camera

        /// <summary>The string's shots: over the hero's shoulder onto him; the reverse, low from behind him onto the
        /// hero's face; side on, wide enough, for the last.</summary>
        void FnStringShot(int i, int n, float bx, float hx, float y0, int side, float g)
        {
            if (i == n - 1)
            {
                float mid = (bx + hx) * 0.5f;
                FnShot(new Vector3(mid, y0 + 1.0f, -4.6f + 0.4f * Mathf.Clamp01(g * 0.5f)), new Vector3(mid, y0 + 0.95f, 0f), 38f);
            }
            else if (n <= 3 ? i == 0 : i < 2)
                FnShot(new Vector3(hx - side * 0.9f + side * 0.1f * Mathf.Clamp01(g), y0 + 1.25f, -2.9f + 0.15f * Mathf.Clamp01(g)),
                       new Vector3(bx - side * 0.2f, y0 + 1.15f, 0f), 34f);
            else
                FnShot(new Vector3(bx + side * 1.0f, y0 + 0.55f, -2.5f), new Vector3(hx + side * 0.3f, y0 + 1.0f, 0f), 32f);
        }

        void FnShot(Vector3 pos, Vector3 look, float fov, float weight = 1f)
        {
            pos = FnSafe(pos, look);
            fnCamPos = pos;
            fnCamLook = look;
            fnCamFov = fov;
            if (cam == null) return;
            cam.ScriptRoll = 0f;
            cam.ScriptUp = Vector3.zero;
            cam.Scripted(pos, look, weight, fov);
        }

        /// <summary>A lens never behind something solid between it and them (a crate, a car, a wall): in front of it.</summary>
        static Vector3 FnSafe(Vector3 pos, Vector3 look)
        {
            var d = pos - look;
            float len = d.magnitude;
            if (len < 0.8f) return pos;
            var dir = d / len;
            if (Physics.SphereCast(look, 0.12f, dir, out var hit, len, ~0, QueryTriggerInteraction.Ignore) && hit.distance > 0.7f)
                return look + dir * Mathf.Max(0.7f, hit.distance - 0.15f);
            return pos;
        }

        /// <summary>The hero's hands, the camera and the bars given back.</summary>
        IEnumerator FnLetGo()
        {
            var p = fnCamPos; var l = fnCamLook; float f = fnCamFov;
            for (float t = 0f; t < 0.6f;)
            {
                t += StoryDt;
                float k = CineCam.Ease(t / 0.6f);
                barsPx = Mathf.MoveTowards(barsPx, 0f, StoryDt * FnBars * 2.5f);
                if (cam != null) cam.Scripted(p, l, 1f - k, f);
                yield return null;
            }
            barsPx = 0f;
            CineOff();
            FnRelease();
        }

        void FnRelease()
        {
            fnTitleAt = -1f;
            if (hero != null)
            {
                hero.CineGuard = false;
                hero.CineTrails(false);
                if (hero.CinematicLock) { hero.CineRelease(); hero.runSpeed = runSpeed; }
            }
            if (TimeController.Instance != null) TimeController.Instance.Clear();
            fnOn = false;
        }

        /// <summary>He's gone from under the finish (something else took him): let everything go, the round is his.</summary>
        void FnAbort()
        {
            barsPx = 0f;
            CineOff();
            FnRelease();
            arBossDown = true;
        }

        // ================================================================ the room

        /// <summary>Where he stands for it, and which side the hero comes at him from: where he is, if all of it fits
        /// there on flat, open floor (`before` metres on the hero's side of him, `after` on the far side); otherwise
        /// the nearest place that does, from either side. False if there's none.</summary>
        bool FnPlace(float bx, float y0, float before, float after, ref int side, out float at)
        {
            float lo = hero.arenaMinX + 0.35f, hi = hero.arenaMaxX - 0.35f;
            float best = float.NaN, bestCost = float.PositiveInfinity;
            int bestSide = side;
            foreach (int sd in new[] { side, -side })
            {
                float minX = sd > 0 ? lo + before : lo + after;
                float maxX = sd > 0 ? hi - after : hi - before;
                if (minX > maxX) continue;
                float x = Mathf.Clamp(bx, minX, maxX);
                for (int k = 0; k < 13; k++)
                {
                    float off = (k + 1) / 2 * 0.5f * (k % 2 == 0 ? 1f : -1f);
                    float cx = Mathf.Clamp(x + off, minX, maxX);
                    if (!FnFlat(cx - sd * before, cx + sd * after, y0)) continue;
                    float cost = Mathf.Abs(cx - bx) + (sd != side ? 0.8f : 0f);
                    if (cost < bestCost) { bestCost = cost; best = cx; bestSide = sd; }
                    break;
                }
            }
            at = float.IsNaN(best) ? Mathf.Clamp(bx, lo + 1f, hi - 1f) : best;
            if (float.IsNaN(best)) return false;
            side = bestSide;
            return true;
        }

        /// <summary>Flat floor at his level all the way, nothing standing on it (a crate, a table, a drum).</summary>
        static bool FnFlat(float xa, float xb, float y0)
        {
            float lo = Mathf.Min(xa, xb), hi = Mathf.Max(xa, xb);
            for (float x = lo; x <= hi + 0.01f; x += 0.35f)
                if (Mathf.Abs(Fighter.GroundY(new Vector3(x, y0 + 0.5f, 0f), 0.7f) - y0) > 0.08f) return false;
            return true;
        }

        /// <summary>How high it is over him (a ceiling, a slab, a beam), for how far up the blow may lift him.</summary>
        static float FnHeadroom(float x, float y0)
        {
            float roof = Fighter.RoofY;
            if (Physics.Raycast(new Vector3(x, y0 + 0.4f, 0f), Vector3.up, out var hit, 8f, ~0, QueryTriggerInteraction.Ignore)) roof = Mathf.Min(roof, hit.point.y);
            return roof - y0;
        }

        /// <summary>His name in the bar as it ends: DOWN (StoryArena.ArenaGUI).</summary>
        void FinishGUI(float w, float h)
        {
            if (fnTitleAt < 0f || barsPx <= 1f) return;
            float bh = barsPx * h / 720f;
            float a = Mathf.Clamp01((Time.unscaledTime - fnTitleAt - 0.1f) / 0.35f) * Mathf.Clamp01(barsPx / FnBars);
            if (a <= 0.01f) return;
            var align = cap.alignment;
            cap.alignment = TextAnchor.MiddleLeft;
            cap.normal.textColor = new Color(1f, 1f, 1f, 0.9f * a);
            GUI.Label(new Rect(70, h - bh + (bh - 30) * 0.5f, w, 30), Spaced(fnTitle) + "     DOWN", cap);
            Fill(new Rect(70, h - bh + bh * 0.5f + 16, 40, 2), new Color(0.8f, 0.06f, 0.07f, a));
            cap.alignment = align;
        }
    }
}
