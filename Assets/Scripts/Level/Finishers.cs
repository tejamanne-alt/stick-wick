using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>THE FINISHERS: each boss's own, after END IT (EndIt.cs). A matched pair of clips made for the two of them
    /// (tools/blender/v4_finishers.py): the hero's `fin_<boss>` and the boss's `fin_<boss>_v`, the boss's at his own
    /// scale. Played the same way everywhere (PlayFinisher):
    ///   anything in the hero's hands goes down at his feet (the finishers are bare-handed); both put on their marks
    ///   (the cut to the first shot hides it); both clips at once; each blow on its frame (the sound, the frozen
    ///   frames, the shake, a flash on the big ones); three shots (over his shoulder, in on the two of them, wide side
    ///   on); then the scene's own ending carries on from where the clips leave them.</summary>
    public partial class StoryIntro
    {
        /// <summary>A blow of a finisher: its frame in the hero's clip (30 fps) and how it lands.</summary>
        struct FinHit
        {
            public int f, stop;
            public Sfx sfx;
            public Sfx? sfx2;
            public float shake, slow, slowFor;
            public bool flash;
            public FinHit(int f, Sfx sfx, int stop, float shake = 0.1f, Sfx? sfx2 = null, float slow = 0f, float slowFor = 0f, bool flash = false)
            { this.f = f; this.sfx = sfx; this.stop = stop; this.shake = shake; this.sfx2 = sfx2; this.slow = slow; this.slowFor = slowFor; this.flash = flash; }
        }

        /// <summary>A boss's finisher: its clips, where he stands at its first frame (root to root, metres, world), its
        /// blows, the frames its shots change on (shoulder, then in close, then wide), and the frame it hands over at.</summary>
        class FinSpec
        {
            public string name, clip, vclip;
            public float dist;
            public FinHit[] hits;
            public int closeAt, wideAt, handOver;
            public bool launches;                  // its last blow sends him off his feet (the fall follows); else he ends down
            /// <summary>Not launched: the clips each boss and hero go on into once theirs end (both moved on by their clips'
            /// end shifts first: ShiftInto).</summary>
            public string vnext = "lie", hnext = "idle";
            /// <summary>Which side of the hero the boss must be on (+1 / -1; 0: as they stand). Voss: towards the broken
            /// edge, where the story drives him next. With a side forced, the boss stays put and the hero is placed.</summary>
            public int bossSide;
            /// <summary>Its shots in order: (from frame, 0 over his shoulder / 1 in close / 2 wide side on). Null: shoulder,
            /// then close at closeAt, then wide at wideAt.</summary>
            public int[] shots;
            /// <summary>Both clips end exactly on their next clips' first frames (a cut, not a blend), and `flips`: with each
            /// body turned round from its root (set at once, never eased).</summary>
            public bool cutAtEnd, flips;
            /// <summary>Its next clips (holds) were made in the pair's own root frame: cut into them with the roots where they
            /// are (no end shift, no turn); FinRelease later puts each root under his body and plays vrelease / hrelease.</summary>
            public bool keepRoots;
            public string vrelease = "lie_up", hrelease = "idle_loose";
        }

        static readonly Dictionary<string, FinSpec> Fins = new Dictionary<string, FinSpec>
        {
            // TIMBER: the wrist caught under his haymaker, a stomp through the knee (down on the other), two knees in the
            // plum, a spinning back kick into his chest as he rises: off his feet (fin_foreman_v ends tipping back)
            { "foreman", new FinSpec { name = "TIMBER", clip = "fin_foreman", vclip = "fin_foreman_v", dist = 1.35f, closeAt = 20, wideAt = 52, handOver = 66, launches = true,
                hits = new[] { new FinHit(16, Sfx.Cloth, 4, 0.05f, Sfx.Bone),
                               new FinHit(24, Sfx.Bone, 7, 0.14f, Sfx.BodyFall),
                               new FinHit(38, Sfx.PunchHeavy, 6, 0.12f, Sfx.Bone),
                               new FinHit(47, Sfx.Kick, 10, 0.18f, Sfx.Bone, 0.35f, 0.5f),
                               new FinHit(63, Sfx.CineHit, 14, 0.3f, Sfx.Kick, 0f, 0f, true) } } },
            // THE BELL: under the haymaker, the spinning back elbow; the teep doubles him; the leap and the elbow down on
            // the crown (held); he topples onto his back (fin_warden_v ends on lie's first frame), the hero at his soles
            { "warden", new FinSpec { name = "THE BELL", clip = "fin_warden", vclip = "fin_warden_v", dist = 1.45f, closeAt = 30, wideAt = 54, handOver = 112,
                hits = new[] { new FinHit(18, Sfx.PunchHeavy, 7, 0.14f, Sfx.Bone),
                               new FinHit(40, Sfx.Kick, 6, 0.12f, Sfx.EnemyHurt),
                               new FinHit(66, Sfx.CineHit, 16, 0.32f, Sfx.Bone, 0.25f, 1.1f, true) } } },
            // THE STUDENT: his own three, met hand against hand; the trap; one open palm to the centre of the chest; he
            // reels back on his feet (the story drives him to the broken edge)
            { "voss", new FinSpec { name = "THE STUDENT", clip = "fin_voss", vclip = "fin_voss_v", dist = 1.15f, closeAt = 14, wideAt = 44, handOver = 84,
                vnext = "stumble_back", bossSide = 1,
                hits = new[] { new FinHit(19, Sfx.PunchLight, 4, 0.05f, Sfx.Cloth),
                               new FinHit(27, Sfx.PunchLight, 4, 0.05f, Sfx.Cloth),
                               new FinHit(35, Sfx.PunchLight, 5, 0.06f, Sfx.Cloth),
                               new FinHit(46, Sfx.CineHit, 16, 0.3f, Sfx.PunchHeavy, 0.22f, 1.2f, true) } } },
            // SLEEPER: he dives for his knife; taken from behind as he rises, the rear naked choke, down onto the floor
            // together; he claws and reaches for it; limp; laid face down (prone's first frame), the hero up on a knee
            { "silas", new FinSpec { name = "SLEEPER", clip = "fin_silas", vclip = "fin_silas_v", dist = 1.3f, handOver = 156,
                shots = new[] { 0, 0, 24, 1, 112, 2 }, vnext = "prone",
                hits = new[] { new FinHit(30, Sfx.Cloth, 6, 0.08f, Sfx.Struggle),
                               new FinHit(48, Sfx.Struggle, 4, 0.05f, Sfx.HeroEffort),
                               new FinHit(100, Sfx.BodyFall, 8, 0.04f, Sfx.Heartbeat, 0.35f, 1.0f) } } },
            // BROKEN GRIP: his bear hug, the headbutt, both palms on his ears, the hip throw flat onto the concrete, the knee
            // as he comes up; on his knees, held up by the collar, the other fist cocked (the holds: the interrogation)
            { "handler", new FinSpec { name = "BROKEN GRIP", clip = "fin_handler", vclip = "fin_handler_v", dist = 1.3f, handOver = 128,
                shots = new[] { 0, 1, 40, 2, 84, 1 }, vnext = "fin_handler_hold_v", hnext = "fin_handler_hold", cutAtEnd = true, keepRoots = true,
                hits = new[] { new FinHit(10, Sfx.Cloth, 2, 0.06f, Sfx.EnemyEffort),
                               new FinHit(24, Sfx.Bone, 3, 0.12f, Sfx.PunchHeavy),
                               new FinHit(30, Sfx.PunchHeavy, 3, 0.12f, Sfx.EnemyHurt),
                               new FinHit(54, Sfx.BodyFall, 10, 0.34f, Sfx.CineHit, 0.3f, 0.9f, true),
                               new FinHit(90, Sfx.Kick, 8, 0.2f, Sfx.Bone, 0.3f, 0.6f),
                               new FinHit(114, Sfx.Cloth, 3, 0.04f, Sfx.Breath) } } },
            // THE LAST FARE: under his overhand (it spins him round), the rear waist lock, the release German suplex onto
            // the asphalt, the roll through and up onto a knee on his thigh, a fist in his collar: the interrogation's
            // own hold (fin_driver_hold), the two of them turned round from where they stood
            { "driver", new FinSpec { name = "THE LAST FARE", clip = "fin_driver", vclip = "fin_driver_v", dist = 1.2f, handOver = 76,
                shots = new[] { 0, 0, 16, 2, 50, 1 }, vnext = "lie_up", hnext = "fin_driver_hold", cutAtEnd = true, flips = true,
                hits = new[] { new FinHit(12, Sfx.WhooshBig, 0, 0f),
                               new FinHit(22, Sfx.Cloth, 3, 0.04f),
                               new FinHit(39, Sfx.BodyFall, 16, 0.36f, Sfx.CineHit, 0.25f, 1.2f, true),
                               new FinHit(62, Sfx.Cloth, 4, 0.05f, Sfx.Breath) } } },
        };

        bool finOn;

        /// <summary>The boss's finisher, if its clips are on both bodies.</summary>
        FinSpec FinFor(string boss, Enemy b)
        {
            if (!Fins.TryGetValue(boss, out var s) || hero == null || b == null) return null;
            return hero.body.Has(s.clip) && b.body.Has(s.vclip) ? s : null;
        }

        /// <summary>Play a finisher up to its hand-over frame (the caller's ending takes it from there). Both men are left
        /// puppeted, where their clips have them.</summary>
        IEnumerator PlayFinisher(Enemy b, FinSpec s)
        {
            finOn = true;
            var tc = TimeController.Instance;
            var fx = InkFx.Instance;
            hero.CinePuppet();
            bool guard = hero.CineGuard;
            hero.CineGuard = true;
            b.Puppet();
            // bare hands: whatever he holds goes down at his feet
            if (hero.Style != FightStyle.Fists)
            {
                var st = hero.Style;
                int uses = st == FightStyle.Sword ? hero.SwordUses : st == FightStyle.Pipe ? hero.PipeUses : st == FightStyle.Knife ? hero.Knives : 0;
                if (st != FightStyle.Gun) WeaponPickup.Spawn(st, Mathf.Max(1, uses), hero.transform.position + Vector3.right * -hero.Facing * 0.5f, hero.weaponMaterial);
                hero.CineArm(FightStyle.Fists);
            }
            // the marks: he stays where he is; the boss at the clip's distance, the pair kept inside the walls
            int side = s.bossSide != 0 ? s.bossSide : b.transform.position.x >= hero.transform.position.x ? 1 : -1;
            float y = hero.transform.position.y;
            float lo = hero.arenaMinX + 0.6f, hi = hero.arenaMaxX - 0.6f;
            float hx = hero.transform.position.x;
            float bx = hx + side * s.dist;
            if (s.bossSide != 0) { bx = Mathf.Clamp(b.transform.position.x, lo, hi); hx = bx - side * s.dist; }    // he stays; the hero placed
            if (bx < lo) { hx += lo - bx; bx = lo; }
            if (bx > hi) { hx -= bx - hi; bx = hi; }
            if (hx < lo) { bx += lo - hx; hx = lo; }
            if (hx > hi) { bx -= hx - hi; hx = hi; }
            hero.CinePose(new Vector3(hx, y, 0f));
            hero.SetFacing(side);
            b.PuppetPose(new Vector3(bx, y, 0f));
            b.SetFacing(-side);
            hero.body.Play(s.clip, 0.08f, true, 1f);
            b.PuppetPlay(s.vclip, 0.08f);
            int next = 0;
            float safety = hero.body.Current != null ? hero.body.Current.Length + 3f : 6f;
            for (float t = 0f; t < safety; t += Time.unscaledDeltaTime)
            {
                if (b == null) break;
                float frame = hero.body.Time * 30f;
                while (next < s.hits.Length && frame >= s.hits[next].f)
                {
                    var h = s.hits[next++];
                    var at = b.Chest;
                    Sound.Play(h.sfx, 1.1f, at);
                    if (h.sfx2.HasValue) Sound.Play(h.sfx2.Value, 0.8f, at, 0.9f);
                    if (h.stop > 0) b.PuppetFlash();                                   // (a miss, a duck: no flash)
                    if (tc != null) { if (h.stop > 0) tc.HitStop(h.stop); if (h.slow > 0f) tc.SlowMo(h.slow, h.slowFor); }
                    if (cam != null && h.shake > 0f) cam.Shake(h.shake, 0.2f);
                    if (h.flash && fx != null) fx.ImpactFlash(0.08f);
                    if (h.flash) StreakFx.Sparks(at, new Vector3(side, 0.3f, 0f), 14, 7f);
                    Haptics.Vibrate();
                }
                FinShot(b, side, frame, s);
                if (frame >= s.handOver) break;
                yield return null;
            }
            hero.CineGuard = guard;
            finOn = false;
        }

        /// <summary>The finisher played out, not launched: each of them moved on by his clip's end shift (the boss's at his
        /// scale) and on into his next clip (the spec's), his body held where it was through the blend.</summary>
        IEnumerator FinSettle(Enemy b, FinSpec s)
        {
            if (b == null) yield break;
            var he = hero.body.Current;
            var be = b.body.Current;
            float hs = he != null ? he.endShift : 0f, bs = be != null ? be.endShift * b.transform.localScale.x : 0f;
            if (s.cutAtEnd && s.keepRoots)
            {
                // the holds were made where the pair is: straight on into them; where each body really is kept for later
                finKept = true;
                finHeroShift = hero.Facing * hs;
                finBossShift = b.Facing * bs;
                if (b.body.Has(s.vnext)) b.body.Play(s.vnext, 0f, true, 1f, true);
                if (hero.body.Has(s.hnext)) hero.body.Play(s.hnext, 0f, true, 1f, true);
                yield break;
            }
            if (s.cutAtEnd)
            {
                // both land exactly on their next clips: moved on, turned round at once if the clip turned them, a cut
                hero.CinePose(hero.transform.position + Vector3.right * hero.Facing * hs);
                b.PuppetPose(b.transform.position + Vector3.right * b.Facing * bs);
                if (s.flips) { hero.SetFacingNow(-hero.Facing); b.SetFacingNow(-b.Facing); }
                if (b.body.Has(s.vnext)) b.body.Play(s.vnext, 0f, true, 1f, true);
                if (hero.body.Has(s.hnext)) hero.body.Play(s.hnext, 0f, true, 1f, true);
                yield break;
            }
            var a = StartCoroutine(ShiftInto(b, b.Facing * bs, s.vnext, 0.15f));
            yield return ShiftInto(hero, hero.Facing * hs, hero.body.Has(s.hnext) ? s.hnext : "idle", 0.3f);
            yield return a;
        }

        /// <summary>His clip left him `worldShift` metres along x from his root: the root moved there, and `next` blended in
        /// with the rig offset back by what the blend still owes the old clip, so the body neither jumps nor slides.</summary>
        IEnumerator ShiftInto(Fighter f, float worldShift, string next, float fade)
        {
            if (f == null || f.body == null) yield break;
            var rig = f.body.transform;
            var p = f.transform.position + Vector3.right * worldShift;
            if (f is HeroController hc) hc.CinePose(p); else if (f is Enemy en) en.PuppetPose(p); else f.transform.position = p;
            if (f.body.Has(next)) f.body.Play(next, fade, true, 1f);
            if (Mathf.Abs(worldShift) < 0.001f) yield break;
            var baseLocal = rig.localPosition;
            float ft = Mathf.Max(0.04f, fade * 1.25f);           // (ClipPlayer's own blend time for `fade`)
            for (float t = 0f; t < ft && f != null; t += Time.deltaTime)
            {
                float u = Mathf.Clamp01(t / ft), e = u * u * (3f - 2f * u);
                rig.localPosition = baseLocal + rig.parent.InverseTransformVector(new Vector3(-worldShift * (1f - e), 0f, 0f));
                yield return null;
            }
            if (f != null) rig.localPosition = baseLocal;
        }

        /// <summary>Chapter 6: END IT, THE BELL, then the story (he lies on his back where it left him, and talks).</summary>
        IEnumerator WardenFinish(Enemy b)
        {
            var s = FinFor("warden", b);
            if (s != null)
            {
                foreach (var e in Enemy.All.ToArray()) if (e != null && e != b && e.Alive) e.PuppetDie();
                yield return PlayFinisher(b, s);
                yield return FinSettle(b, s);
                wardenFinished = true;
            }
            if (wardenStage < 5) wardenStage = 5;
        }

        /// <summary>The finale: END IT, THE STUDENT, then the story (he reels to the broken edge and hangs).</summary>
        IEnumerator VossFinish(Enemy b)
        {
            var s = FinFor("voss", b);
            if (s != null)
            {
                yield return PlayFinisher(b, s);
                yield return FinSettle(b, s);
                vossFinished = true;
            }
            if (vossStage < 5) vossStage = 5;
        }

        bool wardenFinished, vossFinished, driverFinished, handlerFinished;
        bool finKept;
        float finHeroShift, finBossShift;

        /// <summary>After a keepRoots finisher's holds: each root put under his body, turned the way his body faces (the
        /// pair turned them round), and a cut into vrelease / hrelease. A cut: play it on a change of shot.</summary>
        void FinRelease(Enemy b, FinSpec s)
        {
            if (!finKept) return;
            finKept = false;
            hero.CinePose(hero.transform.position + Vector3.right * finHeroShift);
            hero.SetFacingNow(-hero.Facing);
            if (hero.body.Has(s.hrelease)) hero.body.Play(s.hrelease, 0f, true, 1f, true);
            if (b == null) return;
            b.PuppetPose(b.transform.position + Vector3.right * finBossShift);
            b.SetFacingNow(-b.Facing);
            if (b.body.Has(s.vrelease)) b.body.Play(s.vrelease, 0f, true, 1f, true);
        }

        /// <summary>Chapter 4: END IT, BROKEN GRIP, then the address (TheAddress), held by the collar.</summary>
        IEnumerator HandlerFinish(Enemy b)
        {
            var s = FinFor("handler", b);
            if (s != null)
            {
                foreach (var e in Enemy.All.ToArray()) if (e != null && e != b && e.Alive) e.PuppetDie();
                yield return PlayFinisher(b, s);
                yield return FinSettle(b, s);
                handlerFinished = true;
            }
            if (handlerStage < 5) handlerStage = 5;
        }

        /// <summary>Chapter 3: END IT, SLEEPER, then the story (the fade to black, and he wakes tied to the chair).</summary>
        IEnumerator SilasFinish(Enemy b)
        {
            var s = FinFor("silas", b);
            if (s != null)
            {
                foreach (var e in Enemy.All.ToArray()) if (e != null && e != b && e.Alive) e.PuppetDie();
                yield return PlayFinisher(b, s);
                yield return FinSettle(b, s);
            }
            if (cleanerStage < 5) cleanerStage = 5;
        }

        /// <summary>Chapter 2: END IT, THE LAST FARE, then the interrogation from the hold it ends in (DriverFinale).</summary>
        IEnumerator DriverFinish(Enemy b)
        {
            var s = FinFor("driver", b);
            if (s != null)
            {
                foreach (var e in Enemy.All.ToArray()) if (e != null && e != b && e.Alive) e.PuppetDie();
                yield return PlayFinisher(b, s);
                yield return FinSettle(b, s);
                driverFinished = true;
            }
            if (driverStage < 5) { driverStage = 5; StartCoroutine(DriverFinale(b)); }
        }

        /// <summary>The finisher's three shots: over the hero's shoulder at the boss, in close on the two of them, wide side on.</summary>
        void FinShot(Enemy b, int side, float frame, FinSpec s)
        {
            if (cam == null || b == null) return;
            var hp = hero.transform.position;
            var bp = b.transform.position;
            var mid = (hp + bp) * 0.5f;
            float sc = b.transform.localScale.y;
            Vector3 pos, look; float fov;
            int kind = frame < s.closeAt ? 0 : frame < s.wideAt ? 1 : 2;
            if (s.shots != null) for (int i = 0; i + 1 < s.shots.Length; i += 2) if (frame >= s.shots[i]) kind = s.shots[i + 1];
            if (kind == 0) { pos = hp + new Vector3(-side * 1.2f, 1.35f, -1.7f); look = bp + Vector3.up * 1.15f * sc; fov = 36f; }
            else if (kind == 1) { pos = mid + new Vector3(-side * 0.25f, 0.85f, -2.5f); look = mid + new Vector3(side * 0.2f, 0.95f * sc, 0f); fov = 38f; }
            else { pos = mid + new Vector3(0f, 1.15f, -4.4f); look = mid + new Vector3(0f, 1.0f, 0f); fov = 40f; }
            cam.Scripted(pos, look, 1f, fov);
        }

        /// <summary>Chapter 1: END IT, TIMBER, then the ending (he flies under the skylight from the spinning back kick).
        /// Without the clips: straight to the ending as before.</summary>
        IEnumerator ForemanFinish(Enemy b)
        {
            var s = FinFor("foreman", b);
            if (s == null) { BeginEnding(b); yield break; }
            foreach (var e in Enemy.All.ToArray()) if (e != null && e != b && e.Alive) e.PuppetDie();      // his crane men
            yield return PlayFinisher(b, s);
            BeginEnding(b, true);                                                                 // (launched: no settle)
        }
    }
}
