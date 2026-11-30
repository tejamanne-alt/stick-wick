using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using SKey = UnityEngine.InputSystem.Key;
#endif

namespace ProjectInk
{
    /// <summary>THE LAST ROOF, the end of the duel (docs/story/story_v2.md 6.7 to 6.8):
    ///   I   THE TEACHER: the sword duel, with one blade-lock (MASH: PUSH), lightning on the clean parries, his
    ///       lines from the years he trained him, and a bigger "Not yours." (StoryFinale: VossKata).
    ///   II  THE GUN GOES DOWN: at about a third of his health he draws; they lock up; the wrist; one blow each throws
    ///       them apart, and the pistol spins across the wet stone and stops dead centre between them.
    ///   THE STANDOFF: both up on one knee, the gun between them, the heartbeat and the rain; Maya counts the thunder
    ///       in the doorway; the thunder is GO (a tap before it: a false start).
    ///   THE RACE: TAP FAST, a stride a tap; Voss runs at his own pace, held close to him.
    ///   THE DIVE: both dive, time almost stopped, a ring closing on the gun: TAP as it closes. Lost: Voss has it,
    ///       fires, SWIPE to roll; the tackle; the gun skids away; a second, shorter race (it can't be lost twice).
    ///   THE SHOT: on one knee, aiming; Voss stops at the broken edge, empty hands. HOLD to aim, RELEASE to fire: his
    ///       shoulder; he spins back onto the cracked stones at the lip, they give, he catches the edge one-handed.
    ///   THE FALL: him hanging by one hand, the shot arm dead; the hero flat on the stones at the lip reaching down;
    ///       REACH FOR HIM / LET GO; either way the stone gives and he falls, seen from straight above the lip.
    /// Every number that comes from the V4 clips is in RoofClips; the staging's own numbers are below it.</summary>
    public partial class StoryIntro
    {
        // ================================================================ the numbers the clips set

        /// <summary>THE ROOF RACE's clip-dependent numbers. The clips (race_*, vs_*, hero_edge_reach, katana_bind*,
        /// katana_discard_big) are built in parallel: until a clip is on the body its scene plays on an existing
        /// clip (named beside each use), and these numbers are what to tune when it lands. Frames at 30 fps;
        /// metres at the body's own scale 1 (Voss's 1.04 is applied where he is placed). A clip's endShift is
        /// read from its MoveSet entry when the import gives one; the guesses below stand in when it doesn't.</summary>
        static class RoofClips
        {
            // ---- I. the blade-lock: katana_bind (hero) + katana_bind_v (Voss), 40f loops, made as a pair
            public const string Bind = "katana_bind", BindV = "katana_bind_v";
            public const float BindGap = 1.05f;            // root to root with the blades crossed
            public const float BindCrossUp = 1.42f;        // the crossed blades' height over the stone (the sparks)
            // ---- "Not yours.": katana_discard_big, 30f, the katana leaves his hand at f18
            public const string DiscardBig = "katana_discard_big";
            public const int DiscardRelease = 18;
            public const int DiscardReleaseOld = 11;       // (the stand-in katana_discard's, 22f)
            // ---- the race
            public const string Kneel = "race_kneel";      // 60f loop: down on one knee, a hand on the stone
            public const string Rise = "race_rise";        // 14f, shift: up and away off the knee
            public const float RiseShiftGuess = 0.55f;
            public const string DiveGrab = "race_dive_grab";   // 36f, shift: the dive, the grab, up on one knee aiming
            public const int GrabFrame = 14;               // the fingers close on the grip...
            public const float GrabReach = 1.25f;          // ...hand.R on the floor this far ahead of the root
            public const int AimUpFrame = 32;              // up on one knee, aiming
            public const float DiveGrabShiftGuess = 1.05f;
            public const string DiveMiss = "race_dive_miss";   // 30f: the dive that's a frame late
            public const int SlapFrame = 15;               // the palm slaps the wet stone...
            public const float SlapReach = 1.2f;           // ...this far ahead of the root
            public const string KneelAim = "race_kneel_aim";   // 60f loop: on one knee, the pistol up in both hands
            public const string Fire = "race_fire";        // 10f: the shot (on its first frames), the recoil
            public const string Dodge = "race_dodge";      // 18f, shift: the roll off the line of the shot
            public const float DodgeShiftGuess = 0.7f;
            // ---- the shot
            public const string ShoulderHit = "vs_shoulder_hit";   // 44f, shift: spun back by the shot, tipping over at the end
            public const float ShoulderShiftGuess = -1.6f;
            // ---- the fall: vs_hang_one + hero_edge_reach (90f loops, a pair), vs_let_go (40f)
            public const string HangOne = "vs_hang_one", EdgeReach = "hero_edge_reach", LetGo = "vs_let_go";
            public const int LetGoRelease = 5;             // vs_let_go: the fingers leave the stone
            /// <summary>The hang frame (tools/blender/v4_hang.py: EDGE_X, H_TOP): his root under the lip by HangDrop and
            /// out from its face by HangOut, facing the wall (x his scale).</summary>
            public const float HangDrop = 1.6f, HangOut = 0.22f;
            /// <summary>His holding hand's wrist (his right: he is shot in the left shoulder) from the lip point straight
            /// above his root: (along the lip to his right, up, out from the face), at scale 1. The fingers curl over
            /// the top: the wrist sits just under and outside the edge.</summary>
            public static readonly Vector3 GripWrist = new Vector3(0.2f, -0.05f, -0.06f);
            /// <summary>The dead arm's wrist from his root, hanging at his side (his left), at scale 1.</summary>
            public static readonly Vector3 DeadWrist = new Vector3(-0.27f, 0.82f, -0.1f);
            /// <summary>Where the fingers meet when he reaches (from the lip point over Voss's root): out over the drop,
            /// a hand's length under the edge, on Voss's left.</summary>
            public static readonly Vector3 Contact = new Vector3(-0.34f, -0.15f, -0.24f);
            /// <summary>hero_edge_reach: flat on his front, his root (the hips) this far back from the lip, his head over
            /// it; along the lip from Voss's root by HeroSide (his reaching right shoulder over the contact).</summary>
            public const float HeroLipBack = 0.66f, HeroSide = -0.16f;
        }

        // ================================================================ the staging

        const float GunX = 160.0f, GunZ = 0f;            // where the gun stops: in the lane, towards the broken end
        const float StandoffHalf = 3.6f, RematchHalf = 2.3f;   // each man from the gun, kneeling
        // the broken lip: the terrace's front edge (z -3.2) past the last battlement (x 162: build_fortress_set.py)
        const float LipX = FortressPlan.EdgeX + 0.1f, LipZ = -3.2f, LipStand = 0.08f;
        const float BindAt = 0.88f, KataAt = 0.75f, GunAt = 0.35f;     // Voss's health: the blade-lock, the kata, the gun
        const float RaceScale = 0.45f, DiveScale = 0.15f;
        const float HeroKick = 1.1f, HeroDrag = 3f, HeroVMax = 6.2f, HeroVMin = 1.3f;   // the race, game m/s
        const float VossPace = 4.3f, Rubber = 0.22f;
        const float RingOpen = 0.62f, RingGrace = 0.14f, RingDeaf = 0.3f;
        const float BindTap = 0.085f, BindPush = 0.2f, BindPushGrow = 0.035f, BindTime = 5.5f;
        const float AimSecs = 1.5f, AimReady = 0.8f;
        const float RaceRunRate = 4.8f;                      // the run clip covers 4.8 m/s at speed 1, scale 1

        // ================================================================ state

        bool bindOn, bindDone, gunIsDown, rrHanging, rrDuck, rrGot, rrFalse;
        float nextTaunt, lastParryFlash = -9f, tauntHeroHp = -1f;
        int teacherIx, handsIx;
        bool guardSaid, pendingGuard;
        Transform floorGun;
        float floorGunSpin;
        Vector3 gunAt;
        Vector3 rrH;                                       // the hero's knee, aiming (THE SHOT)
        readonly List<Transform> lipStones = new List<Transform>();
        // the clock
        float rrScaleFrom = 1f, rrScaleTo = 1f, rrScaleAt, rrScaleDur;
        bool rrScaling;
        float rrHeart, rrNextBeat;
        ParticleSystemRenderer rainR;
        // on screen: 1 the standoff, 2 the race, 3 the ring, 4 the sight
        int rrUi;
        float rrHeroFrac, rrVossFrac, rrRingU = -1f, rrSteady, rrFalseAt = -9f, rrRingDoneAt = -9f;
        bool rrRingHit;

        float VS => voss != null ? voss.transform.localScale.y : 1.04f;
        static float Fr(int f) => f / 30f;
        static Vector3 X => Vector3.right;

        // ================================================================ every frame

        void UpdateRoofRace()
        {
            float dt = Time.deltaTime;
            if (floorGun != null && floorGun.gameObject.activeSelf && floorGunSpin > 0.5f)
            {
                floorGun.Rotate(Vector3.up, floorGunSpin * dt, Space.World);
                floorGunSpin = Mathf.Max(28f, floorGunSpin - 130f * dt);         // it keeps turning, slower and slower
            }
            if (rrScaling && TimeController.Instance != null)
            {
                float u = rrScaleDur <= 0.001f ? 1f : Mathf.Clamp01((Time.unscaledTime - rrScaleAt) / rrScaleDur);
                TimeController.Instance.CineScale = Mathf.Lerp(rrScaleFrom, rrScaleTo, u * u * (3f - 2f * u));
                if (u >= 1f && rrScaleTo >= 0.999f) { TimeController.Instance.CineScale = 1f; rrScaling = false; }
            }
            if (rrHeart > 0f && Time.unscaledTime >= rrNextBeat && !TimeController.Paused)
            {
                Sound.Play(Sfx.Heartbeat, rrHeart);
                rrNextBeat = Time.unscaledTime + 0.86f;
            }
            if (rainPs != null && storm)
            {
                if (rainR == null) rainR = rainPs.GetComponent<ParticleSystemRenderer>();
                // in a slow motion the rain hangs: short drops, nearly still (the particles run on game time already)
                float k = Mathf.InverseLerp(0.6f, 0.15f, Time.timeScale);
                if (rainR != null) { rainR.velocityScale = Mathf.Lerp(0.04f, 0.006f, k); rainR.lengthScale = Mathf.Lerp(3f, 1.15f, k); }
            }
        }

        /// <summary>Time to `s` over `secs` real seconds (eased); 1 hands it back.</summary>
        void SlowTo(float s, float secs)
        {
            rrScaleFrom = TimeController.Instance != null ? TimeController.Instance.CineScale : 1f;
            rrScaleTo = s;
            rrScaleAt = Time.unscaledTime;
            rrScaleDur = secs;
            rrScaling = true;
        }

        void TimeBack()
        {
            rrScaling = false;
            if (TimeController.Instance != null) TimeController.Instance.CineScale = 1f;
        }

        // ================================================================ helpers

        /// <summary>How far back a camera with vertical `fov` stands to hold a box (half sizes, metres, round its look
        /// point) in the picture: at 16:9 (the narrowest; 21:9 only widens it), inside the bars, with a margin.</summary>
        float FitDist(float halfW, float halfH, float fov)
        {
            float tv = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            float vis = Mathf.Max(0.3f, 1f - 2f * barsPx / 720f) * 0.92f;
            return Mathf.Max(halfW / (tv * 16f / 9f * 0.94f), halfH / (tv * vis));
        }

        /// <summary>A clip's end shift (metres along his forward) if it is on the body: its MoveSet entry's, or `guess`.</summary>
        static float ShiftOf(ClipPlayer b, string clip, float guess)
        {
            if (b == null || !b.Has(clip)) return 0f;
            var e = b.moves != null ? b.moves.Get(clip) : null;
            return e != null && Mathf.Abs(e.endShift) > 0.001f ? e.endShift : guess;
        }

        static float LenOf(ClipPlayer b, string clip, float fallback)
        {
            var e = b != null && b.moves != null ? b.moves.Get(clip) : null;
            return e != null && e.Length > 0.01f ? e.Length : fallback;
        }

        void PoseAt(Fighter f, Vector3 p)
        {
            if (f is HeroController h) h.CinePose(p);
            else if (f is Enemy e) e.PuppetPose(p);
            else if (f != null) f.transform.position = p;
        }

        static void PlayOn(Fighter f, string clip, float fade, float speed = 1f, bool cut = false)
        {
            if (f != null && f.body != null && f.body.Has(clip)) f.body.Play(clip, fade, true, speed, cut);
        }

        /// <summary>A shift clip has ended: the root on by `shift` along his forward (any way he faces), the next clip
        /// in, the body held where the clip left it while the blend runs (so nothing jumps).</summary>
        IEnumerator ShiftAlong(Fighter f, float shift, string next, float fade)
        {
            if (f == null || f.body == null) yield break;
            var v = f.transform.right * shift;
            v.y = 0f;
            PoseAt(f, f.transform.position + v);
            PlayOn(f, next, fade);
            if (v.sqrMagnitude < 1e-6f) yield break;
            var rig = f.body.transform;
            var baseLocal = rig.localPosition;
            float ft = Mathf.Max(0.04f, fade * 1.25f);
            for (float t = 0f; t < ft && f != null; t += Time.deltaTime)
            {
                float u = Mathf.Clamp01(t / ft), e = u * u * (3f - 2f * u);
                rig.localPosition = baseLocal + rig.parent.InverseTransformVector(-v * (1f - e));
                yield return null;
            }
            if (f != null) rig.localPosition = baseLocal;
        }

        /// <summary>Hold a shot until a fighter's one-shot clip has played out (game time), at most `maxReal` real seconds:
        /// a shift clip's root is only moved on once its last frame is reached.</summary>
        IEnumerator UntilDone(Fighter f, float maxReal, System.Func<float, CineCam.Shot> shot)
        {
            for (float t = 0f; t < maxReal && f != null && f.body != null && !f.body.Finished; )
            {
                if (SkipNow) break;
                t += StoryDt;
                var s = shot(Mathf.Clamp01(t / maxReal));
                s.pos += Sway(0.008f, 0.55f, 13f);
                Cine(s);
                yield return null;
            }
        }

        /// <summary>Turn on the spot towards a point (degrees a second, game time): the gun kept on him.</summary>
        static void TurnTowards(Fighter f, Vector3 at, float rate)
        {
            if (f == null) return;
            var d = at - f.transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < 1e-4f) return;
            var want = Quaternion.Euler(0f, Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg, 0f);
            f.transform.rotation = rate <= 0f ? want : Quaternion.RotateTowards(f.transform.rotation, want, rate * Time.deltaTime);
        }

        /// <summary>A tap this frame (pointer, touch, any key), and nothing else in the game takes it.</summary>
        bool TapNow()
        {
            bool down = PointerDown();
            var gi = GestureInput.Instance;
            bool tap = (down && !pointerWasDown) || AnyKeyTapped() || (gi != null && gi.AnyPressThisFrame);
            if (gi != null) gi.Flush();
            pointerWasDown = down;
            return tap;
        }

        static Material Flat(Color c) => new Material(Shader.Find("Unlit/Color")) { color = c };

        /// <summary>The pistol, free in the world (FighterFactory's model), lying on its side, its middle at the root.</summary>
        static Transform MakePistol(string name)
        {
            var t = new GameObject(name).transform;
            var m = new GameObject("Model").transform;
            m.SetParent(t, false);
            FighterFactory.Model(m, FightStyle.Gun, Flat(new Color(0.025f, 0.025f, 0.03f)));
            // on its side: its +x up (it is 4.5 cm thick), the grip turned out flat; centred on the root
            m.localRotation = Quaternion.Euler(0f, 0f, 90f);
            m.localPosition = new Vector3(-0.03f, 0.0225f, -0.06f);
            foreach (var c in t.GetComponentsInChildren<Collider>()) Destroy(c);
            return t;
        }

        Vector3 Stone(Vector3 p) => new Vector3(p.x, FortressPlan.RoofY + 0.012f, p.z);      // on the wet roof's skin

        /// <summary>The floor pistol, shown at a point (made the first time).</summary>
        void FloorGunAt(Vector3 p, float yaw)
        {
            if (floorGun == null) floorGun = MakePistol("RoofGun");
            floorGun.gameObject.SetActive(true);
            floorGun.position = p;
            floorGun.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        Vector3 HeroMuzzle
        {
            get
            {
                var m = hero.pistol != null ? hero.pistol.transform.Find("Muzzle") : null;
                return m != null ? m.position : hero.Chest + hero.transform.right * 0.6f + Vector3.up * 0.3f;
            }
        }

        Vector3 VossShoulder
        {
            get
            {
                var b = voss != null && voss.body != null ? voss.body.Bone("upperarm.L") : null;
                return b != null ? b.position : voss != null ? voss.Chest + Vector3.up * 0.3f : gunAt;
            }
        }

        /// <summary>His cane (and its silver knob) out of his left hand: it went down with the gun.</summary>
        void HideCane()
        {
            var h = voss != null && voss.body != null ? voss.body.Bone("hand.L") : null;
            if (h == null) return;
            foreach (Transform c in h)
                if (c.name == "Cane" || (c.name == "Look" && c.localScale.x > 0.04f && c.localScale.x < 0.06f)) c.gameObject.SetActive(false);
        }

        /// <summary>A splash of water off the stone (footfalls, a body landing).</summary>
        static void WaterUp(Vector3 at, int n = 10)
        {
            if (InkFx.Instance != null) InkFx.Instance.Splash(at + Vector3.up * 0.05f, Vector3.up, n, new Color(0.82f, 0.84f, 0.88f));
        }

        // ================================================================ I. THE TEACHER: his lines, the lightning

        static readonly string[] TeacherLines =
        {
            "Nineteen, and you held a blade like a shovel. Look at you.",
            "Feet first. I told you a thousand mornings in that yard.",
            "Out on the cut. Breathe out. You still forget.",
            "I gave Silas your old blade. He never held it like you.",
            "Every name in that book, you helped me write.",
            "You were the best I ever made. Then you went soft.",
        };
        static readonly string[] HandsLines =
        {
            "Hands now? I taught you those too.",
            "Slower. You're angry. Angry men die young.",
        };

        /// <summary>Through the fight: one of his lines every few seconds (none over a prompt or a cutscene); the first
        /// time a blow gets through to the hero, the one about his guard; once the blades are gone, the bare-hand ones.</summary>
        void RoofTaunts()
        {
            if (hero.CinematicLock || scAsk != ScAsk.None || EndItOn || bindOn || voss == null) return;
            float hh = hero.maxHealth > 0f ? hero.Health / hero.maxHealth : 1f;
            bool hit = tauntHeroHp >= 0f && tauntHeroHp - hh > 0.05f;
            tauntHeroHp = hh;
            if (hit && !guardSaid && Time.unscaledTime > nextTaunt - 6f) { guardSaid = true; nextTaunt = 0f; pendingGuard = true; }
            if (Time.unscaledTime < nextTaunt) return;
            string line = null;
            if (pendingGuard) { pendingGuard = false; line = "Your guard drops when you're angry. It always did."; }
            else if (kataDone && handsIx < HandsLines.Length) line = HandsLines[handsIx++];
            else if (!kataDone && teacherIx < TeacherLines.Length) line = TeacherLines[teacherIx++];
            if (line == null) return;
            Say("VOSS", line, 2.8f, HeadOf(voss));
            nextTaunt = Time.unscaledTime + Random.Range(9f, 13f);
        }

        /// <summary>A clean parry on the roof: the white of a strike, the thunder a beat after.</summary>
        void RoofParry()
        {
            if (fZone < 6 || vossStage != 1 || voss == null || Time.unscaledTime - lastParryFlash < 4.5f) return;
            bool perfect = TimeController.Instance != null && TimeController.Instance.InSlowMo;     // a perfect one slows the world
            if (!perfect && Random.value > 0.5f) return;
            lastParryFlash = Time.unscaledTime;
            Strike(0.95f, 0.65f);
        }

        // ================================================================ I. the blade-lock

        /// <summary>Mid-duel, once: the blades meet and stay, crossed. MASH: PUSH. Won: he's thrown off balance and open.
        /// Lost: a shove, and a cut.</summary>
        IEnumerator BladeLock()
        {
            bindOn = true;
            hero.CinePuppet();
            voss.Puppet();
            barsPx = 92f;
            float hx = hero.transform.position.x, vx = voss.transform.position.x;
            int side = hx <= vx ? -1 : 1;                                       // the hero's side of the two
            var mid = Roof(Mathf.Clamp((hx + vx) * 0.5f, FortressPlan.RoofX0 + 9f, FortressPlan.RoofX1 - 1.2f));
            var hp0 = mid + X * side * RoofClips.BindGap * 0.5f;
            var vp0 = mid - X * side * RoofClips.BindGap * 0.5f;
            hero.CinePose(hp0); hero.SetFacingNow(-side);
            voss.PuppetPose(vp0); voss.SetFacingNow(side);
            hero.body.Play(Pick(hero.body, RoofClips.Bind, "katana_block_high", "block_hold"), 0.05f);
            voss.PuppetPlay(Pick(voss.body, RoofClips.BindV, "katana_block_high", "block_hold"), 0.05f);
            var cross = mid + Vector3.up * RoofClips.BindCrossUp;
            Sound.Play(Sfx.SwordClash, 1f, cross);
            Sound.Play(Sfx.MetalClang, 0.8f, cross, 0.8f);
            if (InkFx.Instance != null) { InkFx.Instance.Splash(cross, Vector3.up, 18, Color.white); InkFx.Instance.Burst(cross, 0.9f); }
            if (cam != null) cam.Shake(0.15f, 0.2f);
            if (TimeController.Instance != null) TimeController.Instance.HitStop(6);
            MayaFlinch(1.2f);
            // the shots: side on, both of them head to foot; his face for the line; the blades; the two again, closer
            float wideD = FitDist(RoofClips.BindGap * 0.5f + 0.75f, 1.05f, 34f);
            System.Func<float, CineCam.Shot> wide = k => Static(mid + new Vector3(side * 0.35f, 1.0f, -wideD * Mathf.Lerp(1f, 0.92f, k)), mid + Vector3.up * 0.98f, 34f);
            ScBegin(ScAsk.Mash, "PUSH", M("TAP FAST", "TAP  E  FAST"));
            scProgress = 0.5f;
            yield return null;
            float t = 0f, lean = 0f;
            bool said = false, won = false;
            while (true)
            {
                float rdt = StoryDt;
                t += rdt;
                if (TapNow())
                {
                    scProgress += BindTap;
                    Haptics.Vibrate();
                    Sound.Play(Sfx.MetalClang, 0.22f, cross, Random.Range(1.3f, 1.7f));
                    if (Random.value < 0.4f && InkFx.Instance != null) InkFx.Instance.Splash(cross, Vector3.up, 4, Color.white);
                }
                scProgress -= (BindPush + BindPushGrow * t) * rdt;                 // he leans in harder the longer it goes
                scHow = scProgress < 0.35f ? M("TAP FASTER", "TAP  E  FASTER") : M("TAP FAST", "TAP  E  FAST");
                if (scProgress >= 1f) { won = true; break; }
                if (scProgress <= 0f || t >= BindTime) break;
                // the blades go the way of the push: both men give or take ground
                lean = Mathf.MoveTowards(lean, (scProgress - 0.5f) * 0.32f, rdt * 0.6f);
                hero.CinePose(hp0 - X * side * lean);
                voss.PuppetPose(vp0 - X * side * lean);
                if (!said && t > 1.2f) { said = true; Say("VOSS", "You still lead with your heart. I taught you better.", 2.8f, HeadOf(voss)); }
                var vh = HeadOf(voss);
                CineCam.Shot s;
                if (t < 1.2f) s = wide(t / 1.2f);
                else if (t < 3.6f && vh != null) s = Static(vh.position + new Vector3(side * 0.85f, -0.08f, -1.05f), vh.position + Vector3.down * 0.05f, 30f);
                else if (t < 4.4f) s = Static(cross + new Vector3(side * 0.2f, -0.15f, -0.95f), cross, 32f);
                else s = wide(1f);
                s.pos += Sway(0.012f, 0.55f, 13f);
                Cine(s);
                yield return null;
            }
            ScEnd();
            if (won)
            {
                // his blade is driven up and wide; a shove: off balance, open
                hero.body.Play(Pick(hero.body, "shove", "push", "palm_strike"), 0.04f);
                voss.PuppetPlay(Pick(voss.body, "shoved_v", "k_parried", "stumble_back"), 0.04f);
                Sound.Play(Sfx.SwordClash, 1f, cross, 1.1f);
                Sound.Play(Sfx.WhooshBig, 0.8f, cross);
                Strike(0.95f, 0.55f);
                SlowTo(0.35f, 0.15f);
                if (WaveDirector.Instance != null) WaveDirector.Instance.AddStyle(300, "BLADE-LOCK WON");
                yield return Cut(1.1f, wide, 0.01f);
                SlowTo(1f, 0.4f);
                yield return UntilDone(voss, 1.5f, wide);
                float vsh = ShiftOf(voss.body, "shoved_v", 0f);
                if (Mathf.Abs(vsh) > 0.001f) yield return ShiftAlong(voss, vsh, Pick(voss.body, "katana_guard", "idle"), 0.12f);
                float hsh = ShiftOf(hero.body, "shove", 0f);
                if (Mathf.Abs(hsh) > 0.001f) yield return ShiftAlong(hero, hsh, Pick(hero.body, "katana_guard", "idle"), 0.12f);
            }
            else
            {
                // he wins it: a shove off the blades, and the cut
                voss.PuppetPlay(Pick(voss.body, "shove", "push"), 0.04f);
                hero.body.Play(Pick(hero.body, "shoved_v", "hit_shoved", "hit_front"), 0.04f);
                Sound.Play(Sfx.WhooshBig, 0.8f, cross);
                yield return Cut(0.55f, wide, 0.01f);
                voss.PuppetPlay(Pick(voss.body, "kesa", "k_windup_high"), 0.05f);
                Sound.Play(Sfx.SwordSwing, 1f, voss.Chest);
                yield return Cut(0.45f, wide, 0.01f);
                Say("VOSS", "...Better.", 1.4f, HeadOf(voss));
            }
            CineOff();
            barsPx = 0f;
            hero.CineRelease();
            hero.runSpeed = runSpeed;
            voss.PuppetRelease();
            voss.Passive = false;
            if (won) voss.KatanaParried(true);                                   // open: a beat with his blade knocked wide
            else if (!hero.IsDead)
                hero.TakeHit(new HitInfo { damage = Mathf.Min(12f, Mathf.Max(0f, hero.Health - 1f)), direction = side, knockback = 3f, heavy = true, react = "hit_chin", attacker = voss });
            bindOn = false;
        }

        // ================================================================ "Not yours."

        /// <summary>The katana thrown away, big: slow motion as it leaves his hand, the blade spinning off into the rain
        /// over the broken edge, a strike behind it, and Voss's eyes following it out.</summary>
        IEnumerator NotYours()
        {
            hero.CinePuppet();
            barsPx = 92f;
            voss.PuppetPlay(Pick(voss.body, "katana_guard", "idle"), 0.2f);
            bool big = hero.body.Has(RoofClips.DiscardBig);
            string dc = big ? RoofClips.DiscardBig : "katana_discard";
            float rel = Fr(big ? RoofClips.DiscardRelease : RoofClips.DiscardReleaseOld);
            if (hero.body.Has(dc)) hero.body.Play(dc, 0.08f);
            Sound.Music("duel", 0.25f, true, 0.6f);
            // (a) on him, low, three-quarters: he looks at the blade in his hands... and it goes
            int f = hero.Facing;
            yield return Cut(rel, u => Static(HeroHead() + new Vector3(f * 1.5f, -0.45f, -2.1f), hero.Chest + Vector3.up * 0.25f, 34f), 0.01f);
            Transform blade = null;
            if (hero.sword != null && hero.sword.activeInHierarchy)
            {
                var src = hero.sword.transform;
                blade = Instantiate(hero.sword, src.position, src.rotation).transform;
                blade.localScale = src.lossyScale;
                foreach (var tr in blade.GetComponentsInChildren<TrailRenderer>()) tr.emitting = false;
                // away behind him and out over the front edge: it clears the battlements and drops into the storm
                StartCoroutine(FlyBlade(blade, new Vector3(-f * 1.2f, 3.2f, -5.8f), new Vector3(f, 0f, 0.4f).normalized));
            }
            hero.DiscardKatana();
            Sound.Play(Sfx.SlowmoIn, 0.8f);
            Sound.Play(Sfx.WhooshBig, 0.9f, hero.Chest);
            SlowTo(0.22f, 0.12f);
            // (b) after it: the blade turning over and over, out past the edge into the rain; a strike lights it
            var last = blade != null ? blade.position : hero.Chest;
            bool lit = false;
            yield return Cut(2.3f, u =>
            {
                if (blade != null) last = blade.position;
                return Static(last + new Vector3(f * 0.6f, 0.4f, 1.7f), last, 36f);
            }, 0.008f, u => { if (!lit && u > 0.45f) { lit = true; Strike(0.9f, 0.5f); } });
            // (c) Voss: his eyes go with it, then come back to him
            var vrig = PuppetRig.On(voss.body);
            var vh = HeadOf(voss);
            Say("VOSS", "...What are you doing?", 2.2f, vh);
            SlowTo(1f, 1.6f);
            yield return Cut(2.2f, u =>
            {
                if (vrig != null) { vrig.LookTowards(u < 0.55f ? last : hero.transform.position, 60f); vrig.nod = u < 0.55f ? 12f : 0f; }
                return Static(vh.position + new Vector3(voss.Facing * 0.75f, -0.1f, -1.1f), vh.position, 28f);
            }, 0.008f);
            if (vrig != null) { vrig.turn = 0f; vrig.nod = 0f; }
            TimeBack();
            Sound.Music("duel", 0.7f, true, 1.2f);
            Say("YOU", "Not yours.", 1.8f);
            yield return Cut(1.8f, u => CineCam.DollyIn(HeroHead(), new Vector3(0.4f, 0.1f, 1f), u, 1.6f, 1.0f, 28f), 0.01f);
        }

        IEnumerator FlyBlade(Transform t, Vector3 v, Vector3 axis)
        {
            for (float tt = 0f; tt < 4f && t != null; tt += Time.deltaTime)
            {
                float dt = Time.deltaTime;
                v += Vector3.down * 9.8f * dt;
                t.position += v * dt;
                t.Rotate(axis, 1080f * dt, Space.World);
                yield return null;
            }
            if (t != null) Destroy(t.gameObject);
        }

        // ================================================================ II. THE GUN GOES DOWN

        IEnumerator GunGoesDown()
        {
            if (gunIsDown || voss == null) yield break;
            gunIsDown = true;
            vossStage = 2;
            Enemy.StoryFinale = null;                                              // nothing ends him here but the story
            while (EndItOn || bindOn) yield return null;
            hero.CinePuppet();
            hero.CineGuard = true;
            voss.Puppet();
            voss.Passive = true;
            voss.KatanaBoss = false;
            voss.ShowCaneBlade(false);
            if (hero.Style != FightStyle.Fists) hero.CineArm(FightStyle.Fists);
            if (cam != null) cam.DuelFraming(null);
            Sound.Tension(false);
            HideCane();
            barsPx = 92f;
            rrDuck = true;
            ShowStreetBanner("II  ·  THE GUN");
            gunAt = Stone(Roof(GunX, GunZ));
            float vs = VS;
            // (a) he steps off and draws: over the hero's shoulder, the muzzle coming up at him
            var h0 = gunAt - X * 1.6f;
            var v0 = gunAt + X * 0.31f;
            hero.CinePose(Roof(h0.x, GunZ)); hero.SetFacingNow(1);
            voss.PuppetPose(Roof(v0.x, GunZ)); voss.SetFacingNow(-1);
            hero.body.Play(Pick(hero.body, "guard_up", "idle"), 0.1f);
            voss.PuppetPlay(Pick(voss.body, "gun_aim", "gun_idle", "idle"), 0.12f);
            ShowGun(true);
            Sound.Play(Sfx.GunDraw, 1f, voss.Chest);
            Sound.PlayLater(Sfx.GunCock, 0.5f, 1f, voss.Chest);
            Say("VOSS", "Enough of the old ways.", 1.6f, HeadOf(voss));
            yield return Cut(1.5f, u => Static(hero.transform.position + new Vector3(-1.0f, 1.55f, -1.25f), voss.Chest + Vector3.up * 0.15f, 38f), 0.012f);
            // (b) he goes in under it: both hands on the wrist
            var hc = Roof(gunAt.x - 0.31f, GunZ);
            hero.body.Play(Pick(hero.body, "clinch_enter", "rush_in", "walk"), 0.05f);
            voss.PuppetPlay(Pick(voss.body, "clinch_enter_v", "hit_front"), 0.05f);
            Sound.Play(Sfx.Cloth, 0.9f, voss.Chest);
            Sound.Play(Sfx.Struggle, 0.8f, voss.Chest);
            float dB = FitDist(2.1f, 1.1f, 36f);
            var hStart = hero.transform.position;
            yield return Cut(0.5f, u => Static(gunAt + new Vector3(-0.2f, 1.05f, -dB), gunAt + new Vector3(-0.2f, 0.98f, 0f), 36f), 0.01f,
                u => hero.CinePose(Vector3.Lerp(hStart, hc, 1f - (1f - u) * (1f - u))));
            hero.CinePose(hc);
            // (c) locked up: the gun arm forced up between them; it goes off into the sky
            hero.body.Play(Pick(hero.body, "clinch_strain", "clinch", "idle"), 0.1f);
            voss.PuppetPlay(Pick(voss.body, "clinch_strain_v", "clinch_v", "idle"), 0.1f);
            var vrig = PuppetRig.On(voss.body);
            var hrig = PuppetRig.On(hero.body);
            System.Func<Vector3> wrist = () => gunAt + new Vector3(0.04f, 1.92f * vs, -0.1f);
            if (vrig != null) vrig.R.To(wrist, () => Vector3.back + Vector3.right * 0.5f, 6f);
            if (hrig != null)
            {
                hrig.R.To(() => wrist() + new Vector3(-0.07f, -0.1f, -0.05f), () => Vector3.down + Vector3.back * 0.4f, 6f);
                hrig.L.To(() => wrist() + new Vector3(-0.05f, -0.16f, 0.05f), () => Vector3.down + Vector3.forward * 0.4f, 6f);
            }
            float dC = FitDist(0.9f, 0.85f, 40f);
            bool fired = false;
            yield return Cut(1.5f, u => Static(gunAt + new Vector3(0.25f, 0.6f, -dC), gunAt + Vector3.up * 1.4f, 40f), 0.012f, u =>
            {
                if (fired || u < 0.5f) return;
                fired = true;
                var mz = VossMuzzle;
                if (InkFx.Instance != null) { InkFx.Instance.Shot(mz, mz + Vector3.up * 9f + Vector3.forward * 2f); InkFx.Instance.ImpactFlash(0.05f); }
                Sound.Play(Sfx.GunshotIndoor, 1f, mz);
                MayaFlinch(1.4f);
                if (cam != null) cam.Shake(0.14f, 0.2f);
            });
            // (d) the wrist, smashed: the gun leaves his hand
            hero.body.Play(Pick(hero.body, "hammer_fist", "elbow", "palm_strike"), 0.03f);
            voss.PuppetPlay(Pick(voss.body, "hit_front", "idle"), 0.03f, 0.8f);
            if (hrig != null) { hrig.R.Off(14f); hrig.L.Off(8f); }
            if (vrig != null) vrig.R.Off(5f);
            Sound.Play(Sfx.Bone, 1f, wrist());
            Sound.Play(Sfx.PunchHeavy, 0.9f, wrist());
            if (TimeController.Instance != null) TimeController.Instance.HitStop(5);
            var w0 = vossGun != null ? vossGun.position : wrist();
            ShowGun(false);
            FloorGunAt(w0, 0f);
            yield return Cut(0.45f, u => Static(w0 + new Vector3(0.55f, -0.12f, -0.9f), w0 + Vector3.down * 0.05f, 34f), 0.01f,
                u => { if (floorGun != null) { floorGun.position = w0 + new Vector3(0.1f * u, 0.25f * u, 0f); floorGun.Rotate(Vector3.right, 600f * Time.deltaTime, Space.World); } });
            w0 = floorGun.position;
            // (e) one blow each, at once: both thrown back across the wet stones; the gun spins up out of it and down
            // between them, skids, and stops dead centre
            hero.body.Play(Pick(hero.body, "palm_strike", "push", "jab"), 0.03f);
            voss.PuppetPlay(Pick(voss.body, "elbow", "palm_strike", "jab"), 0.03f);
            SlowTo(0.35f, 0.1f);
            Sound.Play(Sfx.SlowmoIn, 0.7f);
            float dE = FitDist(StandoffHalf + 0.95f, 1.05f, 40f);
            System.Func<float, CineCam.Shot> wideE = u => Static(gunAt + new Vector3(0f, 0.92f, -dE), gunAt + Vector3.up * 0.7f, 40f);
            var hA = hero.transform.position; var vA = voss.transform.position;
            var hB = Roof(gunAt.x - StandoffHalf, GunZ); var vB = Roof(gunAt.x + StandoffHalf, GunZ);
            var land = Stone(gunAt + new Vector3(0.55f, 0f, -0.35f));
            float gt = 0f, gunLand = 0.62f, gunStop = 1.55f, impact = 0.17f, bodyLand = 0.62f;
            bool hitDone = false, landed = false, gunDown = false;
            float gvy = (land.y - w0.y + 4.9f * gunLand * gunLand) / gunLand;           // up and over, onto the stone
            float gspin = 900f;
            while (gt < gunStop + 0.05f)
            {
                if (SkipNow) gt = gunStop + 0.05f;
                float dt = Time.deltaTime;
                gt += dt;
                if (!hitDone && gt >= impact)
                {
                    hitDone = true;
                    hero.body.Play(Pick(hero.body, "knockdown", "hit_launch", "hit_front"), 0.05f);
                    voss.PuppetPlay(Pick(voss.body, "knockdown", "hit_launch", "hit_front"), 0.05f);
                    Sound.Play(Sfx.PunchHeavy, 1f, gunAt + Vector3.up * 1.3f);
                    Sound.Play(Sfx.CineHit, 0.8f);
                    Sound.Play(Sfx.Bone, 0.7f, gunAt + Vector3.up * 1.4f);
                    if (cam != null) cam.Shake(0.22f, 0.3f);
                    if (InkFx.Instance != null) InkFx.Instance.Burst(gunAt + Vector3.up * 1.4f, 1.2f);
                    MayaFlinch(1.6f);
                    SlowTo(0.7f, 1.6f);
                }
                if (hitDone)
                {
                    float k = Mathf.Clamp01((gt - impact) / 0.95f);
                    float e = 1f - Mathf.Pow(1f - k, 2.2f);                              // thrown, then sliding to a stop on the wet stone
                    hero.CinePose(Vector3.Lerp(hA, hB, e));
                    voss.PuppetPose(Vector3.Lerp(vA, vB, e));
                    if (!landed && gt >= impact + bodyLand * 0.55f)
                    {
                        landed = true;
                        Sound.Play(Sfx.BodyFall, 0.9f, hero.transform.position);
                        Sound.Play(Sfx.Splash, 0.7f, voss.transform.position);
                        WaterUp(hero.transform.position, 14); WaterUp(voss.transform.position, 14);
                    }
                }
                if (floorGun != null)
                {
                    if (gt < gunLand)
                    {
                        floorGun.position = new Vector3(Mathf.Lerp(w0.x, land.x, gt / gunLand), w0.y + gvy * gt - 4.9f * gt * gt, Mathf.Lerp(w0.z, land.z, gt / gunLand));
                        floorGun.Rotate(new Vector3(1f, 0.3f, 0f), gspin * dt, Space.World);
                    }
                    else
                    {
                        if (!gunDown)
                        {
                            gunDown = true;
                            floorGun.rotation = Quaternion.Euler(0f, floorGun.eulerAngles.y, 0f);
                            Sound.Play(Sfx.MetalClang, 0.9f, land, 1.2f);
                            Sound.Play(Sfx.Shell, 0.7f, land);
                            WaterUp(land, 8);
                        }
                        float k = Mathf.Clamp01((gt - gunLand) / (gunStop - gunLand));
                        floorGun.position = Vector3.Lerp(land, gunAt, 1f - (1f - k) * (1f - k));     // skidding, slowing, dead centre
                        floorGun.Rotate(Vector3.up, Mathf.Lerp(900f, 420f, k) * dt, Space.World);
                    }
                }
                var s = wideE(0f);
                s.pos += Sway(0.012f, 0.55f, 13f);
                Cine(s);
                yield return null;
            }
            if (floorGun != null) { floorGun.position = gunAt; floorGunSpin = 420f; }
            hero.CinePose(hB); voss.PuppetPose(vB);
            // (f) at the stone: the pistol turning to a stop in the rain (the two of them get up on one knee, out of shot)
            SlowTo(1f, 1.2f);
            Sound.Play(Sfx.SlowmoOut, 0.6f);
            hero.SetFacingNow(1); voss.SetFacingNow(-1);
            hero.body.Play(Pick(hero.body, RoofClips.Kneel, "kneel_hand", "kneel_hold"), 0.6f);
            voss.PuppetPlay(Pick(voss.body, RoofClips.Kneel, "kneel_hand", "kneel_hold"), 0.6f);
            yield return Cut(1.5f, u => Static(gunAt + new Vector3(0.15f, 0.09f, -0.78f), gunAt + new Vector3(0f, 0.03f, 0f), 30f), 0.003f);
            TimeBack();
            rrDuck = false;
            // THE STANDOFF, THE RACE, THE DIVE
            yield return Standoff(false);
            yield return Race(false, rrFalse);
            yield return Dive(rrHeroFirst, false);
            if (!rrGot)
            {
                yield return Rematch();
                yield return Standoff(true);
                yield return Race(true, rrFalse);
                yield return Dive(rrHeroFirst, true);
            }
            yield return TheShot();
            vossStage = 5;
        }

        // ================================================================ THE STANDOFF

        /// <summary>Holds a shot for `secs` real seconds; a tap ends it early as a false start.</summary>
        IEnumerator Watch(float secs, System.Func<float, CineCam.Shot> shot, float sway, System.Action<float> each = null)
        {
            for (float t = 0f; t < secs && !rrFalse; )
            {
                t += StoryDt;
                float u = Mathf.Clamp01(t / secs);
                var s = shot(u);
                s.pos += Sway(sway, 0.55f, 13f);
                Cine(s);
                each?.Invoke(u);
                if (TapNow()) { rrFalse = true; break; }
                yield return null;
            }
        }

        /// <summary>Both on one knee, the gun between them, the heartbeat; the close-ups; Maya counts; the thunder.</summary>
        IEnumerator Standoff(bool rematch)
        {
            rrFalse = false;
            nextStrike = Time.unscaledTime + 60f;                              // no storm's own thunder now: the next one is GO
            Sound.MusicStop(rematch ? 0.6f : 1.6f);
            rrHeart = 0.85f;
            rrNextBeat = Time.unscaledTime + 0.3f;
            float half = Mathf.Abs(voss.transform.position.x - hero.transform.position.x) * 0.5f;
            float dW = FitDist(half + 0.75f, 0.95f, 38f);
            // (high enough that the low battlements at the front edge, x < 161, never cut their knees: 1 m up at 8 m out)
            System.Func<float, CineCam.Shot> wide = u => Static(gunAt + new Vector3(0f, 1.0f, -dW * Mathf.Lerp(1.06f, 1f, u)), gunAt + Vector3.up * 0.55f, 38f);
            ScBegin(ScAsk.Own, null, M("WAIT FOR THE THUNDER  ·  THEN TAP FAST", "WAIT FOR THE THUNDER  ·  THEN TAP  E  FAST"));
            rrUi = 1;
            yield return null;
            if (!rematch)
            {
                // S1 the two of them, symmetrical, the gun dead centre
                Say("VOSS", "Like the yard at Kessel. First hand on it.", 2.4f, HeadOf(voss));
                yield return Watch(2.2f, wide, 0.004f);
                // S2 his eyes
                if (!rrFalse) { Say("YOU", "...I remember.", 1.6f); yield return Watch(1.4f, u => Static(HeroHead() + new Vector3(0.46f, -0.03f, -0.2f), HeroHead() + Vector3.down * 0.02f, 20f), 0.002f); }
                // S3 Voss's fingers, on the stone by his knee
                if (!rrFalse)
                {
                    var hand = voss.body.Bone("hand.R");
                    yield return Watch(0.85f, u => { var p = hand != null ? hand.position : voss.Chest; return Static(p + new Vector3(-0.32f, 0.12f, -0.3f), p, 24f); }, 0.002f);
                }
                // S4 the gun on the wet stone, a raindrop onto it
                if (!rrFalse)
                {
                    var drop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Destroy(drop.GetComponent<Collider>());
                    drop.transform.localScale = new Vector3(0.012f, 0.018f, 0.012f);
                    drop.GetComponent<Renderer>().sharedMaterial = Flat(new Color(0.86f, 0.88f, 0.92f));
                    bool dripped = false;
                    yield return Watch(1.0f, u => Static(gunAt + new Vector3(-0.26f, 0.07f, -0.36f), gunAt + Vector3.up * 0.025f, 26f), 0.002f, u =>
                    {
                        if (drop != null) drop.transform.position = gunAt + new Vector3(0.02f, Mathf.Lerp(0.6f, 0.04f, Mathf.Clamp01(u / 0.55f) * Mathf.Clamp01(u / 0.55f)), 0.01f);
                        if (!dripped && u >= 0.55f) { dripped = true; Sound.Play(Sfx.Drip, 0.9f, gunAt, 1.1f); if (drop != null) drop.SetActive(false); WaterUp(gunAt, 3); }
                    });
                    Destroy(drop);
                }
                // S5 Maya in the doorway: a flash far off; she counts under her breath
                if (!rrFalse)
                {
                    var mh = maya != null ? HeadOf(maya) : null;
                    Lightning(0.45f, 0f, 99f);
                    if (LightningSwap.Instance != null) LightningSwap.Instance.Bolt(new Vector3(GunX - 30f, 46f, 90f), new Vector3(GunX - 26f, 8f, 80f), 0.4f);
                    bool one = false, two = false;
                    yield return Watch(1.8f, u =>
                    {
                        var p = mh != null ? mh.position : MayaPeekSpot + Vector3.up * 0.7f;
                        return Static(p + new Vector3(0.75f, -0.05f, -0.85f), p + Vector3.down * 0.05f, 28f);
                    }, 0.004f, u =>
                    {
                        if (!one && u > 0.18f) { one = true; Say("MAYA", "One...", 0.75f, mh); }
                        if (!two && u > 0.62f) { two = true; Say("MAYA", "two...", 0.75f, mh); }
                    });
                }
            }
            else
            {
                Say("VOSS", "Again.", 1.2f, HeadOf(voss));
                yield return Watch(1.3f, wide, 0.004f);
            }
            // S6 the two again, still; and the thunder
            if (!rrFalse) yield return Watch(Random.Range(0.6f, 1.1f), wide, 0.003f);
            rrHeart = 0f;
            nextStrike = Time.unscaledTime + 6f;
            if (!rrFalse)
            {
                Strike(1f, 0f);
                Sound.Play(Sfx.Thunder, 1f);
                Sound.Play(Sfx.CineHit, 0.6f);
                if (cam != null) cam.Shake(0.18f, 0.4f);
            }
            else
            {
                rrFalseAt = Time.unscaledTime;
                Sound.Play(Sfx.Splash, 0.8f, hero.transform.position);
                Sound.PlayLater(Sfx.Thunder, 0.5f, 0.6f);
            }
            ScEnd();
            rrUi = 0;
        }

        // ================================================================ THE RACE

        bool rrHeroFirst;

        /// <summary>TAP FAST: each tap a stride; he runs at his own pace, held close. Sets rrHeroFirst.</summary>
        IEnumerator Race(bool rematch, bool falseStart)
        {
            ScBegin(ScAsk.Own, "TAP FAST", M("ALTERNATE YOUR THUMBS", "TAP  E  FAST"));
            rrUi = 2;
            Sound.Music("duel", 0.75f, true, 0.2f);
            SlowTo(RaceScale, 0.25f);
            float vs = VS;
            float hx0 = hero.transform.position.x, vx0 = voss.transform.position.x;
            float hTot = Mathf.Max(0.2f, gunAt.x - RoofClips.GrabReach - hx0);
            float vTot = Mathf.Max(0.2f, vx0 - (gunAt.x + RoofClips.GrabReach * vs));
            bool hRiseClip = hero.body.Has(RoofClips.Rise), vRiseClip = voss.body.Has(RoofClips.Rise);
            float hRiseLen = LenOf(hero.body, RoofClips.Rise, 0.47f), vRiseLen = LenOf(voss.body, RoofClips.Rise, 0.47f);
            float hRiseSh = ShiftOf(hero.body, RoofClips.Rise, RoofClips.RiseShiftGuess), vRiseSh = ShiftOf(voss.body, RoofClips.Rise, RoofClips.RiseShiftGuess);
            // phases: 0 waiting, 1 rising (the clip moves him, the root holds), 2 running
            int hPh = 0, vPh = 0;
            float hT = 0f, vT = 0f, hp = 0f, vp = 0f, hv = 2.4f, vv = 2.4f, hStep = 0f, vStep = 0f;
            float hWait = falseStart ? 0.42f : 0.02f, vWait = falseStart ? 0f : 0.1f;
            if (falseStart)
            {
                hero.body.Play(Pick(hero.body, "whiff_stumble", "slip", "stumble_back"), 0.05f);
                Say("VOSS", "Too early. You always were.", 1.8f, HeadOf(voss));
            }
            float camD = -1f;
            float t = 0f;
            rrHeroFirst = false;
            while (true)
            {
                float dt = Time.deltaTime;
                t += dt;
                if (TapNow() && !(falseStart && t < hWait))
                {
                    hv = Mathf.Min(HeroVMax, hv + HeroKick);
                    Haptics.Vibrate();
                }
                hv *= Mathf.Exp(-HeroDrag * dt);
                // the hero
                if (hPh == 0 && t >= hWait)
                {
                    hPh = hRiseClip ? 1 : 2;
                    if (hRiseClip) hero.body.Play(RoofClips.Rise, 0.06f);
                    else hero.body.Play("run", 0.08f, true, 0.6f);
                    hT = 0f;
                }
                if (hPh == 1)
                {
                    hT += dt * (1f + 0.4f * Mathf.Clamp01(hv / HeroVMax));
                    hero.body.SetSpeed(1f + 0.4f * Mathf.Clamp01(hv / HeroVMax));
                    if (hT >= hRiseLen) { hPh = 2; hp = hRiseSh; hero.CinePose(Roof(hx0 + hp, GunZ)); hero.body.Play("run", 0.06f, true, 1f, Mathf.Abs(hRiseSh) > 0.001f); }
                }
                if (hPh == 2)
                {
                    float sp = Mathf.Max(hv, HeroVMin);
                    hp += sp * dt;
                    hero.CinePose(Roof(hx0 + Mathf.Min(hp, hTot), GunZ));
                    hero.body.SetSpeed(sp / RaceRunRate);
                    hStep += sp * dt;
                    if (hStep > 1.15f) { hStep = 0f; Sound.Play(Sfx.Splash, 0.3f, hero.transform.position, Random.Range(0.9f, 1.2f)); WaterUp(hero.transform.position, 4); }
                }
                // Voss: his own pace, held close to the hero's (behind: he gains; ahead: he gives a little)
                rrHeroFrac = Mathf.Clamp01(hp / hTot);
                rrVossFrac = Mathf.Clamp01(vp / vTot);
                float band = Mathf.Clamp((rrHeroFrac - rrVossFrac) * 5f, -1f, 1f);
                float pace = VossPace * (rematch ? 0.78f : 1f) * (1f + Rubber * band);
                vv = Mathf.MoveTowards(vv, pace, 9f * dt);
                if (vPh == 0 && t >= vWait)
                {
                    vPh = vRiseClip ? 1 : 2;
                    if (vRiseClip) voss.PuppetPlay(RoofClips.Rise, 0.06f);
                    else voss.PuppetPlay("run", 0.08f, 0.6f);
                    vT = 0f;
                }
                if (vPh == 1)
                {
                    vT += dt;
                    if (vT >= vRiseLen) { vPh = 2; vp = vRiseSh * vs; voss.PuppetPose(Roof(vx0 - vp, GunZ)); if (voss.body.Has("run")) voss.body.Play("run", 0.06f, true, 1f, Mathf.Abs(vRiseSh) > 0.001f); }
                }
                if (vPh == 2)
                {
                    vp += vv * dt;
                    voss.PuppetPose(Roof(vx0 - Mathf.Min(vp, vTot), GunZ));
                    voss.body.SetSpeed(vv / (RaceRunRate * vs));
                    vStep += vv * dt;
                    if (vStep > 1.2f) { vStep = 0f; Sound.Play(Sfx.Splash, 0.25f, voss.transform.position, Random.Range(0.85f, 1.1f)); WaterUp(voss.transform.position, 4); }
                }
                // the low camera between them, tracking, coming in as they close
                float hx = hero.transform.position.x, vx = voss.transform.position.x;
                float want = Mathf.Clamp(FitDist((vx - hx) * 0.5f + 0.8f, 1.0f, 44f), 3.4f, 8f);
                camD = camD < 0f ? want : Mathf.Lerp(camD, want, 1f - Mathf.Exp(-6f * StoryDt));
                var c = Static(new Vector3((hx + vx) * 0.5f, FortressPlan.RoofY + 0.85f, GunZ - camD), new Vector3((hx + vx) * 0.5f, FortressPlan.RoofY + 0.88f, GunZ), 44f);
                c.pos += Sway(0.02f, 0.9f, 13f);
                Cine(c);
                bool hIn = hPh == 2 && hp >= hTot, vIn = vPh == 2 && vp >= vTot;
                if (hIn || vIn) { rrHeroFirst = hIn && (!vIn || rrHeroFrac >= rrVossFrac); break; }
                yield return null;
            }
            ScEnd();
            rrUi = 0;
        }

        // ================================================================ THE DIVE

        /// <summary>Both dive; time almost stops; the ring closes on the gun: TAP as it closes. Sets rrGot.</summary>
        IEnumerator Dive(bool heroFirst, bool rematch)
        {
            float vs = VS;
            bool hGrabClip = hero.body.Has(RoofClips.DiveGrab), vGrabClip = voss.body.Has(RoofClips.DiveGrab);
            string hDive = heroFirst ? Pick(hero.body, RoofClips.DiveGrab, "reach_grab", "slide_tackle") : Pick(hero.body, RoofClips.DiveMiss, "fall_face", "knockdown");
            string vDive = heroFirst ? Pick(voss.body, RoofClips.DiveMiss, "fall_face", "knockdown") : Pick(voss.body, RoofClips.DiveGrab, "reach_grab", "slide_tackle");
            hero.body.Play(hDive, 0.05f);
            voss.PuppetPlay(vDive, 0.05f);
            Sound.Play(Sfx.WhooshBig, 0.9f, gunAt);
            Sound.Play(Sfx.SlowmoIn, 0.8f);
            SlowTo(DiveScale, 0.3f);
            // the roots slide in to where each hand meets the gun on its frame
            var hFrom = hero.transform.position; var vFrom = voss.transform.position;
            var hTo = Roof(gunAt.x - (heroFirst ? RoofClips.GrabReach : RoofClips.SlapReach), GunZ);
            var vTo = Roof(gunAt.x + (heroFirst ? RoofClips.SlapReach : RoofClips.GrabReach) * vs, GunZ);
            float grabT = Fr(RoofClips.GrabFrame);
            ScBegin(ScAsk.Own, heroFirst ? "TAP" : null, heroFirst ? M("AS THE RING CLOSES", "E  AS THE RING CLOSES") : null);
            rrUi = heroFirst ? 3 : 0;
            rrRingU = heroFirst ? 0f : -1f;
            rrRingHit = false;
            bool decided = false, good = false;
            float gt = 0f, rt = 0f;
            float dD = FitDist(1.85f, 0.75f, 40f);
            yield return null;
            // (a) low, at the stone, side on: the two of them flying at it
            while (gt < grabT + (heroFirst ? RingGrace * grabT : 0f))
            {
                float dt = Time.deltaTime;
                gt += dt; rt += StoryDt;
                float k = Mathf.Clamp01(gt / 0.2f), e = k * k * (3f - 2f * k);
                hero.CinePose(Vector3.Lerp(hFrom, hTo, e));
                voss.PuppetPose(Vector3.Lerp(vFrom, vTo, e));
                if (heroFirst)
                {
                    rrRingU = gt / grabT;
                    bool tap = TapNow();
                    if (!decided && tap && rt > RingDeaf)
                    {
                        decided = true;
                        good = rrRingU >= RingOpen;                                    // too soon: the fingers close on air
                        rrRingHit = good;
                        rrRingDoneAt = Time.unscaledTime;
                        if (good) { Haptics.Vibrate(); Sound.Play(Sfx.Glint, 0.7f, gunAt); }
                        else Sound.Play(Sfx.Whoosh, 0.5f, gunAt, 0.7f);
                    }
                }
                else TapNow();
                var s = Static(gunAt + new Vector3(0f, 0.26f, -dD * Mathf.Lerp(1.04f, 0.98f, rt / 3f)), gunAt + Vector3.up * 0.33f, 40f);
                s.pos += Sway(0.004f, 0.5f, 13f);
                Cine(s);
                yield return null;
            }
            rrGot = rematch || (heroFirst && decided && good);
            if (heroFirst && !decided) rrRingDoneAt = Time.unscaledTime;
            ScEnd();
            rrUi = 0;
            rrRingU = -1f;
            // (b) the hands: his fingers on the grip a frame before Voss's (or Voss's on it, his a frame late)
            float hNow = gt, vNow = gt;
            if (rrGot && !heroFirst)
            {
                // the second race can't be lost: Voss slips on the wet stone, and the hero's hand finds it
                hero.body.Play(Pick(hero.body, RoofClips.DiveGrab, "reach_grab"), 0.08f); if (hero.body.Has(RoofClips.DiveGrab)) hero.body.Seek(hNow);
                voss.PuppetPlay(Pick(voss.body, RoofClips.DiveMiss, "fall_face", "knockdown"), 0.08f); if (voss.body.Has(RoofClips.DiveMiss)) voss.body.Seek(vNow);
            }
            else if (!rrGot && heroFirst)
            {
                // too soon, or too slow: it turns under his fingers into Voss's hand
                hero.body.Play(Pick(hero.body, RoofClips.DiveMiss, "fall_face", "knockdown"), 0.08f); if (hero.body.Has(RoofClips.DiveMiss)) hero.body.Seek(hNow);
                voss.PuppetPlay(Pick(voss.body, RoofClips.DiveGrab, "reach_grab"), 0.08f); if (voss.body.Has(RoofClips.DiveGrab)) voss.body.Seek(vNow);
            }
            if (floorGun != null) floorGun.gameObject.SetActive(false);
            floorGunSpin = 0f;
            if (rrGot) { hero.CineArm(FightStyle.Gun, 1); Sound.Play(Sfx.GunCock, 0.6f, gunAt, 1.1f); }
            else { ShowGun(true); Sound.Play(Sfx.GunCock, 0.6f, gunAt, 0.9f); }
            Sound.PlayLater(Sfx.Splat, 0.25f, 0.7f, gunAt);                          // the other palm on the wet stone
            WaterUp(gunAt, 10);
            SlowTo(0.1f, 0.15f);
            yield return Cut(1.2f, u => Static(gunAt + new Vector3(0.04f, 0.24f, -0.62f), gunAt + Vector3.up * 0.05f, 32f), 0.002f);
            // (c) up out of it: the winner rolls up onto one knee, aiming (the clip's own end), time comes back
            SlowTo(1f, 1.4f);
            Sound.Play(Sfx.SlowmoOut, 0.6f);
            var winner = rrGot ? (Fighter)hero : voss;
            bool wClip = rrGot ? hGrabClip : vGrabClip;
            float dU = FitDist(1.9f, 0.95f, 38f);
            int ws = winner == (Fighter)hero ? -1 : 1;
            yield return UntilDone(winner, 3.5f, u => Static(gunAt + new Vector3(ws * 0.9f, 0.55f, -dU), gunAt + new Vector3(ws * 0.3f, 0.62f, 0f), 38f));
            // its end shift: the winner's root under him, aiming
            float wsh = wClip ? ShiftOf(winner.body, RoofClips.DiveGrab, RoofClips.DiveGrabShiftGuess) : 0f;
            string aim = Pick(winner.body, RoofClips.KneelAim, "gun_aim", "gun_idle");
            yield return ShiftAlong(winner, wsh * (winner == (Fighter)voss ? vs : 1f), aim, 0.15f);
            TimeBack();
        }

        // ================================================================ the dive lost: the shot, the roll, the tackle

        IEnumerator Rematch()
        {
            float vs = VS;
            rrDuck = true;
            // Voss up on one knee, the gun on the hero; the hero on the stone
            voss.LookAtXZ(hero.transform.position);
            var hc = hero.Chest;
            SlowTo(0.3f, 0.3f);
            System.Func<float, CineCam.Shot> ots = u => Static(voss.transform.position + new Vector3(0.7f, 1.25f * vs, -1.05f), hero.transform.position + Vector3.up * 0.35f, 38f);
            yield return Cut(0.9f, ots, 0.006f);
            StartCoroutine(HoldWhile(() => scAsk != ScAsk.None, () => Cine(ots(1f))));
            SlowTo(0.2f, 0.2f);
            yield return SwipeTo("ROLL", 0, 1.8f);
            bool rolled = scOk;
            // the shot: off the stone where he was
            var spark = Stone(new Vector3(hc.x, 0f, hc.z)) + Vector3.up * 0.02f;
            if (rolled) hero.body.Play(Pick(hero.body, RoofClips.Dodge, "dodge", "slip"), 0.04f);
            else hero.body.Play(Pick(hero.body, "hit_front", "slip"), 0.04f);
            var mz = VossMuzzle;
            if (InkFx.Instance != null) { InkFx.Instance.Shot(mz, spark); InkFx.Instance.Splash(spark, Vector3.up, 20, Color.white); InkFx.Instance.ImpactFlash(0.05f); }
            Sound.Play(Sfx.GunshotIndoor, 1f, mz);
            Sound.Play(Sfx.MetalClang, 0.9f, spark, 1.7f);                        // the ricochet off the stone
            MayaFlinch(1.6f);
            if (!rolled) Say("VOSS", "Slow.", 1.0f, HeadOf(voss));
            float dL = FitDist(1.6f, 0.8f, 38f);
            var mid = (hero.transform.position + voss.transform.position) * 0.5f;
            SlowTo(0.55f, 0.8f);
            System.Func<float, CineCam.Shot> lowL = u => Static(spark + new Vector3(-0.4f, 0.6f, -dL), (spark + mid) * 0.5f + Vector3.up * 0.3f, 38f);
            yield return Cut(1.0f, lowL, 0.006f);
            yield return UntilDone(hero, 1.6f, lowL);
            float dsh = rolled ? ShiftOf(hero.body, RoofClips.Dodge, RoofClips.DodgeShiftGuess) : 0f;
            if (Mathf.Abs(dsh) > 0.001f) yield return ShiftAlong(hero, dsh, Pick(hero.body, RoofClips.Kneel, "kneel_hand"), 0.1f);
            // the tackle: up off the stone and into him; the gun goes skidding away
            SlowTo(0.5f, 0.2f);
            int d = voss.transform.position.x >= hero.transform.position.x ? 1 : -1;
            var vp = voss.transform.position;
            hero.CinePose(Roof(vp.x - d * 0.95f, GunZ)); hero.SetFacingNow(d);
            voss.PuppetPose(Roof(vp.x, GunZ)); voss.SetFacingNow(-d);
            hero.body.Play(Pick(hero.body, "spear", "shoulder_barge", "rush_strike"), 0.04f);
            voss.PuppetPlay(Pick(voss.body, "spear_v", "knockdown", "hit_front"), 0.04f);
            Sound.Play(Sfx.Struggle, 1f, voss.Chest);
            Sound.Play(Sfx.BodyFall, 1f, voss.Chest);
            var g0 = vossGun != null ? vossGun.position : voss.Chest;
            ShowGun(false);
            var g2 = Stone(Roof(GunX - 0.45f, GunZ));
            FloorGunAt(g0, 0f);
            float dT = FitDist(2.4f, 1.0f, 40f);
            var gm = (g0 + g2) * 0.5f;
            bool down = false;
            yield return Cut(2.0f, u => Static(new Vector3(gm.x, FortressPlan.RoofY + 0.8f, GunZ - dT), new Vector3(gm.x, FortressPlan.RoofY + 0.55f, GunZ), 40f), 0.01f, u =>
            {
                if (floorGun == null) return;
                float k = Mathf.Clamp01(u / 0.3f);
                if (u < 0.3f) floorGun.position = Vector3.Lerp(g0, Stone(g0), k * k);
                else
                {
                    if (!down) { down = true; Sound.Play(Sfx.MetalClang, 0.8f, floorGun.position, 1.3f); Sound.Play(Sfx.Shell, 0.6f, floorGun.position); floorGun.rotation = Quaternion.identity; }
                    float k2 = Mathf.Clamp01((u - 0.3f) / 0.7f);
                    floorGun.position = Vector3.Lerp(Stone(g0), g2, 1f - (1f - k2) * (1f - k2));
                }
                floorGun.Rotate(Vector3.up, 700f * Time.deltaTime, Space.World);
            });
            if (floorGun != null) floorGun.position = g2;
            floorGunSpin = 380f;
            gunAt = g2;
            // they come apart and up on one knee either side of it (off shot: on the pistol turning in the rain)
            SlowTo(1f, 0.8f);
            hero.CinePose(Roof(gunAt.x - RematchHalf, GunZ)); hero.SetFacingNow(1);
            voss.PuppetPose(Roof(gunAt.x + RematchHalf, GunZ)); voss.SetFacingNow(-1);
            hero.body.Play(Pick(hero.body, RoofClips.Kneel, "kneel_hand"), 0.2f);
            voss.PuppetPlay(Pick(voss.body, RoofClips.Kneel, "kneel_hand"), 0.2f);
            yield return Cut(1.1f, u => Static(gunAt + new Vector3(-0.15f, 0.09f, -0.75f), gunAt + new Vector3(0f, 0.03f, 0f), 30f), 0.003f);
            TimeBack();
            rrDuck = false;
        }

        // ================================================================ THE SHOT

        Vector3 LipPoint(float x) => new Vector3(x, FortressPlan.RoofY, LipZ);

        /// <summary>On one knee, aiming; Voss up and back to the broken edge, empty hands; HOLD, RELEASE: his shoulder.
        /// He spins back onto the cracked stones at the lip; they give; he catches the edge with one hand.</summary>
        IEnumerator TheShot()
        {
            float vs = VS;
            rrDuck = true;
            Sound.MusicStop(1.2f);
            rrHeart = 0.6f;
            rrH = hero.transform.position;
            LipStones();
            // where he will stand: on the line from the gun to the lip, the shot's spin back short of it (so the clip
            // ends with his heels at the edge)
            var L = new Vector3(LipX, FortressPlan.RoofY, LipZ + LipStand);
            var dir = L - rrH; dir.y = 0f; dir.Normalize();
            float back = Mathf.Abs(ShiftOf(voss.body, RoofClips.ShoulderHit, RoofClips.ShoulderShiftGuess));
            if (back < 0.01f) back = Mathf.Abs(RoofClips.ShoulderShiftGuess);
            back *= voss.body.Has(RoofClips.ShoulderHit) ? vs : 1f;
            var S = L - dir * back;
            // (a) over his shoulder, the pistol up: Voss gets up, and backs away to the broken edge, the hands open
            voss.PuppetPlay(Pick(voss.body, "getup_face", "getup", "rise"), 0.2f);
            var v0 = voss.transform.position;
            float upT = Mathf.Min(1.1f, LenOf(voss.body, voss.body.CurrentName, 1.1f));
            bool backing = false;
            System.Func<float, CineCam.Shot> ots = u =>
            {
                var to = voss.transform.position - rrH; to.y = 0f; to.Normalize();
                var side = Vector3.Cross(Vector3.up, to);
                return Static(rrH - to * 1.05f + side * 0.42f + Vector3.up * 1.12f, voss.Chest + Vector3.up * 0.1f, 40f);
            };
            float span = 3.3f;
            var vrig = PuppetRig.On(voss.body);
            yield return Cut(span, ots, 0.008f, u =>
            {
                float t = u * span;
                TurnTowards(hero, voss.transform.position, 120f);
                if (t < upT) return;
                if (!backing)
                {
                    backing = true;
                    voss.PuppetPlay(Pick(voss.body, "retreat", "shuffle_back", "katana_retreat", "walk"), 0.2f, Mathf.Max(1f, Vector3.Distance(v0, S) / (span - upT) / 0.7f));
                    if (vrig != null)
                    {
                        System.Func<Vector3> f = () => voss.transform.right;
                        System.Func<Vector3> sd = () => Vector3.Cross(Vector3.up, voss.transform.right);
                        vrig.R.To(() => voss.Chest + f() * 0.34f + sd() * 0.3f + Vector3.down * 0.18f, () => Vector3.down + sd() * 0.6f, 3f);
                        vrig.L.To(() => voss.Chest + f() * 0.34f - sd() * 0.3f + Vector3.down * 0.18f, () => Vector3.down - sd() * 0.6f, 3f);
                    }
                }
                float k = Mathf.Clamp01((t - upT) / (span - upT));
                voss.PuppetPose(Vector3.Lerp(v0, S, k * k * (3f - 2f * k)));
                TurnTowards(voss, rrH, 360f);
            });
            voss.PuppetPose(S);
            voss.LookAtXZ(rrH);
            voss.PuppetPlay(Pick(voss.body, "idle_loose", "idle"), 0.3f);
            // (b) him: the rain, the open hands
            var vh = HeadOf(voss);
            Say("VOSS", "Go on. I taught you that too.", 2.8f, vh);
            var toH = rrH - S; toH.y = 0f; toH.Normalize();
            var sideH = Vector3.Cross(Vector3.up, toH);
            yield return Cut(2.9f, u => Static(vh.position + toH * 1.45f + sideH * 0.35f + Vector3.down * 0.12f, vh.position + Vector3.down * 0.12f, 30f), 0.006f);
            // (c) HOLD to aim: along the barrel at him; the sight steadies; RELEASE to fire
            ScBegin(ScAsk.Own, "HOLD TO AIM", M("PRESS AND HOLD  ·  LET GO TO FIRE", "HOLD  E  ·  LET GO TO FIRE"));
            rrUi = 4;
            rrSteady = 0f;
            yield return null;
            bool wasHeld = PointerDown() || KeyHeld(SKey.E, SKey.Space, SKey.Enter);
            float idle = 0f;
            while (true)
            {
                float rdt = StoryDt;
                bool held = PointerDown() || KeyHeld(SKey.E, SKey.Space, SKey.Enter);
                var gi = GestureInput.Instance; if (gi != null) gi.Flush();
                rrSteady = held ? Mathf.Min(1f, rrSteady + rdt / AimSecs) : Mathf.Max(0f, rrSteady - rdt * 0.7f);
                if (held) { idle = 0f; if (Random.value < 0.05f) Haptics.Vibrate(); } else idle += rdt;
                if (wasHeld && !held && rrSteady >= AimReady) break;
                if (wasHeld && !held) scHow = M("STEADY IT  ·  HOLD LONGER", "STEADY IT  ·  HOLD  E  LONGER");
                if (idle > 14f) { rrSteady = 1f; break; }                            // it plays itself
                scTitle = rrSteady >= AimReady ? "RELEASE TO FIRE" : "HOLD TO AIM";
                wasHeld = held;
                var sh = VossShoulder;
                var eye = HeroHead();
                var to = sh - eye; to.y = 0f; to.Normalize();
                var sd = Vector3.Cross(Vector3.up, to);
                var c = Static(eye + sd * 0.2f + Vector3.up * 0.02f - to * 0.25f, sh + Vector3.down * 0.15f, Mathf.Lerp(34f, 22f, rrSteady));
                c.pos += Sway(0.02f * (1f - rrSteady) + 0.002f, 1.4f, 7f);
                Cine(c);
                yield return null;
            }
            ScEnd();
            rrUi = 0;
            rrHeart = 0f;
            // the shot: his left shoulder
            hero.body.Play(Pick(hero.body, RoofClips.Fire, "gun_shoot"), 0.03f);
            var shoulder = VossShoulder;
            if (InkFx.Instance != null) { InkFx.Instance.Shot(HeroMuzzle, shoulder); InkFx.Instance.ImpactFlash(0.07f); InkFx.Instance.Splash(shoulder, dir, 24, voss.InkColor); }
            Sound.Play(Sfx.GunshotIndoor, 1f, HeroMuzzle);
            Sound.Play(Sfx.Boom, 0.5f, shoulder);
            Lightning(0.9f, 0f, 0f);
            Sound.PlayLater(Sfx.Thunder, 0.7f, 0.9f);
            MayaFlinch(2.6f);
            if (vrig != null) { vrig.R.Off(12f); vrig.L.Off(12f); }
            if (cam != null) cam.Shake(0.12f, 0.2f);
            bool hitClip = voss.body.Has(RoofClips.ShoulderHit);
            voss.PuppetPlay(hitClip ? RoofClips.ShoulderHit : Pick(voss.body, "stumble_back", "hit_front"), 0.03f);
            SlowTo(0.22f, 0.06f);
            // (d) side on to the line he goes back along: spun, back, back onto the cracked stones at the lip
            float hitLen = LenOf(voss.body, voss.body.CurrentName, 1.4f);
            var M0 = (S + L) * 0.5f;
            var perp = Vector3.Cross(Vector3.up, dir);
            if (perp.x < 0f) perp = -perp;                                         // from the far end, looking back over the drop
            float dH = FitDist(back * 0.5f + 0.8f, 1.05f, 38f);
            float gt = 0f;
            bool eased = false;
            while (gt < hitLen)
            {
                if (SkipNow) gt = hitLen;
                gt += Time.deltaTime;
                if (!eased && gt > 0.28f) { eased = true; SlowTo(0.6f, 0.9f); }
                if (!hitClip) voss.PuppetPose(Vector3.Lerp(S, L, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(gt / (hitLen * 0.85f)))));
                var s = Static(M0 + perp * dH + Vector3.up * 1.0f, M0 + Vector3.up * 0.9f, 38f);
                s.pos += Sway(0.008f, 0.55f, 13f);
                Cine(s);
                yield return null;
            }
            // (the V4 clip has carried his body back to the lip itself, the root still at S, its last frame held: he goes
            // over from there, the root moved with him; the stand-in was slid there)
            var r0 = voss.transform.position;
            // (e) the stones under his heels give: low along the lip, they go, and he goes over
            StartCoroutine(StonesGive(0, 3));
            Sound.Play(Sfx.Debris, 0.8f, L);
            Sound.Play(Sfx.Crate, 0.6f, L, 0.7f);
            var over = L + new Vector3(0f, -0.95f, -0.55f);
            yield return Cut(0.75f, u => Static(L + new Vector3(-1.7f, 0.2f, 0.45f), L + new Vector3(0.2f, 0.05f, -0.1f), 34f), 0.004f,
                u => voss.PuppetPose(r0 + (over - L) * (u * u)));
            // (f) the catch: one hand on the broken lip, the jolt down the arm
            HangPose(true);
            Sound.Play(Sfx.BodyFall, 0.8f, LipPoint(LipX));
            Sound.Play(Sfx.EnemyEffort, 0.9f, LipPoint(LipX));
            if (cam != null) cam.Shake(0.16f, 0.25f);
            StartCoroutine(StonesGive(3, 4));
            SlowTo(1f, 0.6f);
            yield return Cut(1.0f, u => HangWide(), 0.006f);
            TimeBack();
            rrHanging = true;
        }

        // ================================================================ the broken lip

        /// <summary>The cracked slabs at the broken lip: where his heels go over, and the one under his hand.</summary>
        void LipStones()
        {
            if (lipStones.Count > 0) return;
            var mat = Flat(new Color(0.15f, 0.15f, 0.16f));
            float[] xs = { LipX - 0.34f, LipX - 0.06f, LipX + 0.22f, LipX + 0.21f };
            float[] zs = { LipZ + 0.16f, LipZ + 0.13f, LipZ + 0.18f, LipZ + 0.12f };
            for (int i = 0; i < xs.Length; i++)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(c.GetComponent<Collider>());
                c.name = "CrackedStone";
                c.transform.localScale = new Vector3(0.26f + 0.03f * (i % 2), 0.06f, 0.24f);
                c.transform.position = new Vector3(xs[i], FortressPlan.RoofY + 0.012f, zs[i]);
                c.transform.rotation = Quaternion.Euler(Random.Range(-3f, 3f), Random.Range(-14f, 14f), Random.Range(-3f, 3f));
                c.GetComponent<Renderer>().sharedMaterial = mat;
                if (i == 3) c.SetActive(false);                                    // (shown under his hand once he hangs)
                lipStones.Add(c.transform);
            }
        }

        IEnumerator StonesGive(int from, int to)
        {
            var go = new List<Transform>();
            var vel = new List<Vector3>();
            for (int i = from; i < to && i < lipStones.Count; i++)
            {
                if (lipStones[i] == null) continue;
                lipStones[i].gameObject.SetActive(true);
                go.Add(lipStones[i]);
                vel.Add(new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0f, 0.4f), Random.Range(-0.9f, -0.4f)));
            }
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                for (int i = 0; i < go.Count; i++)
                {
                    if (go[i] == null) continue;
                    vel[i] += Vector3.down * 9.8f * Time.deltaTime;
                    go[i].position += vel[i] * Time.deltaTime;
                    go[i].Rotate(new Vector3(1f, 0.4f, 0.2f), 260f * Time.deltaTime, Space.Self);
                }
                yield return null;
            }
            foreach (var s in go) if (s != null) s.gameObject.SetActive(false);
        }

        Vector3 HangRoot => new Vector3(LipX, FortressPlan.RoofY - RoofClips.HangDrop * VS, LipZ - RoofClips.HangOut * VS);
        Vector3 VossGripAt => LipPoint(LipX) + RoofClips.GripWrist * VS;
        Vector3 ContactAt => LipPoint(LipX) + RoofClips.Contact;
        Vector3 HeroLipRoot => new Vector3(LipX + RoofClips.HeroSide, FortressPlan.RoofY, LipZ + RoofClips.HeroLipBack);

        /// <summary>Voss hanging from the lip by his right hand, facing the wall, the shot arm hanging dead. `jolt`: he
        /// has just caught it (the body drops the last of the way onto the straightening arm).</summary>
        void HangPose(bool jolt)
        {
            voss.Puppet();
            var root = HangRoot;
            voss.PuppetPose(root + (jolt ? Vector3.up * 0.3f : Vector3.zero));
            voss.LookAtXZ(root + Vector3.forward);
            voss.PuppetPlay(Pick(voss.body, RoofClips.HangOne, "hang"), jolt ? 0.04f : 0f);
            var rig = PuppetRig.On(voss.body);
            if (rig != null)
            {
                float s = VS;
                rig.R.To(() => VossGripAt, () => Vector3.back + Vector3.right * 0.4f, 30f);
                rig.L.To(() => voss.transform.position + new Vector3(RoofClips.DeadWrist.x * s, RoofClips.DeadWrist.y * s, RoofClips.DeadWrist.z * s), () => Vector3.back, 8f);
                rig.nod = -18f;                                                    // looking up at the lip
                rig.headRate = 4f;
            }
            if (lipStones.Count > 3 && lipStones[3] != null)
            {
                lipStones[3].gameObject.SetActive(true);
                lipStones[3].position = new Vector3(LipX + 0.21f, FortressPlan.RoofY + 0.012f, LipZ + 0.12f);
            }
            if (jolt) StartCoroutine(Jolt(root));
        }

        IEnumerator Jolt(Vector3 root)
        {
            var from = root + Vector3.up * 0.3f;
            for (float t = 0f; t < 0.14f && voss != null; t += Time.deltaTime)
            {
                float u = t / 0.14f;
                voss.PuppetPose(Vector3.Lerp(from, root, u * u));
                yield return null;
            }
            if (voss != null) voss.PuppetPose(root + Vector3.down * 0.04f);
            for (float t = 0f; t < 0.25f && voss != null; t += Time.deltaTime)
            {
                voss.PuppetPose(root + Vector3.down * 0.04f * (1f - t / 0.25f));       // the arm takes him, a small bounce
                yield return null;
            }
            if (voss != null) voss.PuppetPose(root);
        }

        /// <summary>Him hanging, seen along the wall from outside the lip, low: head to foot, the drop under him.</summary>
        CineCam.Shot HangWide()
        {
            float vs = VS;
            var look = new Vector3(LipX, FortressPlan.RoofY - 0.78f * vs, LipZ - 0.25f);
            float d = FitDist(0.6f, 1.0f * vs, 40f);
            var from = new Vector3(-0.88f, -0.05f, -0.48f).normalized;
            return Static(look + from * d, look, 40f);
        }

        // ================================================================ THE FALL

        IEnumerator TheFall()
        {
            Sound.Tension(false);
            vossStage = 5;
            if (cam != null) cam.DuelFraming(null);
            if (voss == null) yield break;
            voss.Puppet();
            hero.CinePuppet();
            hero.CineGuard = true;
            barsPx = 92f;
            rrDuck = true;
            float vs = VS;
            if (!rrHanging)
            {
                // TEST (9): straight to him hanging at the lip, the hero on one knee with the pistol
                rrH = Roof(GunX - 0.2f, GunZ);
                hero.CinePose(rrH);
                hero.CineArm(FightStyle.Gun, 1);
                hero.body.Play(Pick(hero.body, RoofClips.KneelAim, "gun_aim"), 0f);
                LipStones();
                HangPose(false);
                hero.LookAtXZ(LipPoint(LipX));
                rrHanging = true;
            }
            Sound.Music("storm", 0.45f, true, 2f);
            // F1 him, hanging by one hand in the rain: along the wall
            yield return Cut(2.2f, u => HangWide(), 0.008f);
            // F2 the pistol slips out of the hero's fingers onto the stone
            var gp = Stone(rrH + hero.transform.right * 0.55f);
            hero.CineArm(FightStyle.Fists);
            FloorGunAt(gp + Vector3.up * 0.5f, Random.Range(0f, 360f));
            floorGunSpin = 0f;
            bool clank = false;
            yield return Cut(1.1f, u => Static(gp + new Vector3(-0.3f, 0.16f, -0.55f), gp + Vector3.up * 0.06f, 30f), 0.003f, u =>
            {
                if (floorGun == null) return;
                float k = Mathf.Clamp01(u / 0.28f);
                floorGun.position = gp + Vector3.up * 0.5f * (1f - k * k);
                if (!clank && k >= 1f) { clank = true; Sound.Play(Sfx.MetalClang, 0.6f, gp, 1.25f); WaterUp(gp, 4); }
            });
            // F3 flat on his front at the lip, his head over it, looking down at him: the two of them
            hero.CinePose(HeroLipRoot);
            hero.LookAtXZ(HeroLipRoot + Vector3.back);
            hero.body.Play(Pick(hero.body, RoofClips.EdgeReach, "prone"), 0f);
            var hrig = PuppetRig.On(hero.body);
            // his right hand on the lip's edge, ready (hero_edge_reach brings it; on the stand-in the IK puts it there)
            System.Func<Vector3> rest = () => LipPoint(ContactAt.x) + new Vector3(0f, 0.02f, 0.04f);
            if (hrig != null) hrig.R.To(rest, () => Vector3.up + Vector3.back * 0.3f, 10f);
            var vh = HeadOf(voss);
            var vrig = PuppetRig.On(voss.body);
            System.Func<float, CineCam.Shot> two = u =>
            {
                var look = new Vector3(LipX - 0.05f, FortressPlan.RoofY - 0.6f, LipZ + 0.3f);
                float d = FitDist(1.25f, 1.15f, 40f);
                var from = new Vector3(-0.78f, 0.22f, -0.58f).normalized;
                return Static(look + from * d * Mathf.Lerp(1.05f, 1f, u), look, 40f);
            };
            Strike(0.9f, 0.4f);
            Say("VOSS", "We're the same, you and me. You know we are.", 3.2f, vh);
            yield return Cut(3.2f, two, 0.008f);
            // F4 from under him: his face turned up, the hero over the edge against the storm
            if (vrig != null) vrig.nod = -32f;
            Say("VOSS", "Give me your hand, son.", 2.4f, vh);
            yield return Cut(2.6f, u => Static(vh.position + new Vector3(0.45f, -0.55f, -1.05f), vh.position + new Vector3(-0.05f, 0.55f, 0.1f), 34f), 0.008f);
            StartCoroutine(HoldWhile(() => scAsk != ScAsk.None, () => Cine(two(1f))));
            yield return ChooseFrom("REACH FOR HIM", "LET GO");
            reached = chosen == 0;
            // the dead arm's lift to the meeting point (it can't hold)
            System.Func<Vector3> deadHang = () => voss.transform.position + new Vector3(RoofClips.DeadWrist.x * vs, RoofClips.DeadWrist.y * vs, RoofClips.DeadWrist.z * vs);
            if (reached)
            {
                // R1 side on, close: his hand down to him; Voss's comes up, shaking; their fingers touch
                float lift = 0f;
                bool touched = false;
                if (hrig != null) hrig.R.To(() => ContactAt + new Vector3(0f, 0.03f, 0.02f), () => Vector3.up + Vector3.back * 0.3f, 2.5f);
                if (vrig != null) vrig.L.To(() => Vector3.Lerp(deadHang(), ContactAt + new Vector3(0f, -0.05f, -0.01f) + Random.insideUnitSphere * 0.006f, lift), () => Vector3.back + Vector3.left * 0.4f, 20f);
                Say("YOU", "Take it.", 1.4f);
                yield return Cut(2.0f, u => Static(ContactAt + new Vector3(-0.85f, 0.05f, -0.55f), ContactAt, 30f), 0.004f, u =>
                {
                    lift = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.1f) / 0.65f));
                    if (!touched && u > 0.78f) { touched = true; Sound.Play(Sfx.Cloth, 0.7f, ContactAt); Sound.Play(Sfx.Heartbeat, 0.9f); }
                });
                // R2 the fingers touch, and slide apart: the shot shoulder can't close them
                Say("VOSS", "...Good boy.", 1.8f, vh);
                yield return Cut(2.0f, u => Static(ContactAt + new Vector3(-0.42f, 0.08f, -0.34f), ContactAt + Vector3.down * 0.05f, 26f), 0.003f,
                    u => lift = Mathf.Lerp(1f, 0.55f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.25f) / 0.6f))));
            }
            else
            {
                Say("YOU", "No. We're not.", 1.8f);
                yield return Cut(2.0f, u => Static(HeroHead() + new Vector3(0.55f, -0.35f, -0.75f), HeroHead(), 30f), 0.008f);
                Say("YOU", "I came home.", 2.4f);
                yield return Cut(2.6f, u => Static(vh.position + new Vector3(0.4f, -0.5f, -1.0f), vh.position + new Vector3(0f, 0.4f, 0.1f), 32f), 0.008f);
            }
            // F5 the lightning finds the broken parapet; the stone under his hand gives
            Lightning(1f, 1f, 0f);
            if (LightningSwap.Instance != null) LightningSwap.Instance.Bolt(LipPoint(LipX) + new Vector3(2f, 40f, -4f), LipPoint(LipX) + Vector3.up * 0.2f, 0.9f);
            nextStrike = Time.unscaledTime + 5f;
            Sound.Play(Sfx.Boom, 1f, LipPoint(LipX));
            if (cam != null) cam.Shake(0.3f, 0.5f);
            if (InkFx.Instance != null) InkFx.Instance.Splash(VossGripAt, Vector3.up, 26, new Color(0.85f, 0.85f, 0.85f));
            Sound.Play(Sfx.Debris, 0.9f, VossGripAt);
            StartCoroutine(StonesGive(3, 4));
            var g0 = VossGripAt;
            if (vrig != null) vrig.R.To(() => g0 + new Vector3(0f, -0.06f, -0.06f), () => Vector3.back + Vector3.right * 0.4f, 30f);
            yield return Cut(0.9f, u => Static(g0 + new Vector3(0.55f, 0.18f, -0.6f), g0 + Vector3.up * 0.02f, 30f), 0.01f);
            // F6 straight down from the lip: the hand reaching in the foreground, and him dropping away into the storm
            if (hrig != null) hrig.R.To(() => ContactAt + new Vector3(0.02f, -0.02f, 0f), () => Vector3.up + Vector3.back * 0.3f, reached ? 6f : 9f);
            if (vrig != null) { vrig.R.Off(16f); vrig.L.Off(10f); vrig.nod = -40f; }
            voss.PuppetPlay(Pick(voss.body, RoofClips.LetGo, "hang_fall", "hit_launch"), 0.06f);
            Sound.Play(Sfx.Wind, 0.6f);
            SlowTo(0.5f, 0.3f);
            var r0 = voss.transform.position;
            var topCam = new Vector3(ContactAt.x - 0.42f, FortressPlan.RoofY + 0.62f, LipZ - 0.3f);
            bool l1 = false, l2 = false;
            float ft = 0f, rel = voss.body.Has(RoofClips.LetGo) ? Fr(RoofClips.LetGoRelease) : 0.05f;
            for (float t = 0f; t < 3.2f; )
            {
                if (SkipNow) t = 3.2f;
                t += StoryDt;
                float dt = Time.deltaTime;
                ft += dt;
                float fall = Mathf.Max(0f, ft - rel);
                voss.PuppetPose(r0 + new Vector3(0f, -4.9f * fall * fall, -0.55f * fall));
                if (!l1 && t > 1.1f) { l1 = true; Lightning(0.8f, 0.8f, 0.4f); }
                if (!l2 && t > 2.4f) { l2 = true; Lightning(0.6f, 0.7f, 0.9f); }
                var s = new CineCam.Shot(topCam, topCam + Vector3.down * 10f, 52f) { up = Vector3.forward };
                s.pos += Sway(0.004f, 0.5f, 13f);
                Cine(s);
                yield return null;
            }
            voss.gameObject.SetActive(false);
            TimeBack();
            // F7 on him, flat at the lip in the rain, the arm still out over the edge; drawn back away from it
            yield return Cut(2.6f, u => CineCam.DronePullAway(hero.transform.position + new Vector3(0f, 0.3f, -0.4f), u, 2.0f, 7f, 0.8f, 5f, 40f), 0.02f,
                u => { if (u > 0.55f && hrig != null) hrig.R.Off(1.5f); });
            if (hrig != null) { hrig.R.Off(3f); hrig.L.Off(3f); }
            foreach (var s in lipStones) if (s != null) Destroy(s.gameObject);
            lipStones.Clear();
            rrDuck = false;
            hero.CineGuard = false;
        }

        // ================================================================ on screen

        void RoofRaceGUI(float w, float h)
        {
            float now = Time.unscaledTime;
            var red = new Color(0.8f, 0.06f, 0.07f);
            // the false start
            if (now - rrFalseAt < 1.3f)
            {
                float a = 1f - Mathf.Clamp01((now - rrFalseAt - 0.8f) / 0.5f);
                int bs = big.fontSize;
                big.fontSize = 54;
                big.normal.textColor = new Color(red.r, red.g, red.b, a);
                GUI.Label(new Rect(0, h * 0.4f, w, 64), Spaced("FALSE START"), big);
                big.fontSize = bs;
            }
            // the race: a track, the gun in the middle, him from the left, Voss from the right
            if (rrUi == 2)
            {
                float tw = Mathf.Min(460f, w - 120f), x0 = (w - tw) * 0.5f, y = h * 0.14f + 124f;      // under the prompt's two lines
                Fill(new Rect(x0, y, tw, 2), new Color(1f, 1f, 1f, 0.4f));
                Fill(new Rect(w * 0.5f - 7, y - 6, 14, 14), new Color(0.05f, 0.05f, 0.05f, 0.9f));
                Fill(new Rect(w * 0.5f - 9, y - 8, 18, 2), red); Fill(new Rect(w * 0.5f - 9, y + 8, 18, 2), red);
                float hxg = x0 + tw * 0.5f * rrHeroFrac, vxg = x0 + tw - tw * 0.5f * rrVossFrac;
                Fill(new Rect(hxg - 6, y - 5, 12, 12), Color.white);
                Fill(new Rect(vxg - 6, y - 5, 12, 12), red);
                cap.alignment = TextAnchor.MiddleCenter;
                cap.normal.textColor = new Color(1f, 1f, 1f, 0.8f);
                GUI.Label(new Rect(x0 - 70, y - 13, 60, 26), "YOU", cap);
                GUI.Label(new Rect(x0 + tw + 10, y - 13, 60, 26), "VOSS", cap);
                cap.alignment = TextAnchor.MiddleLeft;
            }
            // the ring closing on the gun
            if ((rrUi == 3 && rrRingU >= 0f) || now - rrRingDoneAt < 0.35f)
            {
                if (WorldToGui(gunAt + Vector3.up * 0.05f, out var c))
                {
                    if (rrUi == 3 && rrRingU >= 0f)
                    {
                        float u = Mathf.Clamp01(rrRingU);
                        bool open = u >= RingOpen;
                        DrawRing(c, 30f, new Color(1f, 1f, 1f, open ? 0.95f : 0.45f));
                        float r = Mathf.Lerp(170f, 30f, u);
                        DrawRing(c, r, open ? new Color(1f, 1f, 1f, 0.95f) : new Color(red.r, red.g, red.b, 0.9f));
                        if (open) DrawRing(c, r + 3f + 3f * Mathf.Sin(now * 30f), new Color(1f, 1f, 1f, 0.5f));
                    }
                    else
                    {
                        float k = Mathf.Clamp01((now - rrRingDoneAt) / 0.35f);
                        DrawRing(c, 30f + 50f * k, rrRingHit ? new Color(1f, 1f, 1f, 1f - k) : new Color(red.r, red.g, red.b, 1f - k));
                    }
                }
            }
            // the sight on his shoulder: it wanders until it's held steady
            if (rrUi == 4 && voss != null && WorldToGui(VossShoulder, out var sg))
            {
                float wob = (1f - rrSteady) * 34f;
                var p = sg + new Vector2((Mathf.PerlinNoise(now * 1.7f, 0.3f) - 0.5f) * 2f * wob, (Mathf.PerlinNoise(0.8f, now * 1.7f) - 0.5f) * 2f * wob);
                var col = rrSteady >= AimReady ? new Color(1f, 1f, 1f, 0.95f) : new Color(1f, 1f, 1f, 0.55f + 0.3f * rrSteady);
                DrawRing(p, Mathf.Lerp(46f, 20f, rrSteady), col);
                Fill(new Rect(p.x - 1, p.y - 30, 2, 18), col); Fill(new Rect(p.x - 1, p.y + 12, 2, 18), col);
                Fill(new Rect(p.x - 30, p.y - 1, 18, 2), col); Fill(new Rect(p.x + 12, p.y - 1, 18, 2), col);
                if (rrSteady >= AimReady) Fill(new Rect(p.x - 2, p.y - 2, 4, 4), red);
            }
        }
    }
}
