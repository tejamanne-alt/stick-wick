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
    ///       (Longer than it was, with a block of the parapet down in each lane: SWIPE UP to clear it.)
    ///   THE DIVE: both dive, time almost stopped, a ring closing on the gun: TAP as it closes. Lost: Voss has it,
    ///       fires, SWIPE to roll; the tackle; the gun skids away; a second, shorter race (it can't be lost twice).
    ///   THE TUSSLE: his hand closes on it and so does Voss's: TAP to tear it free.
    ///   THE SHOT: on one knee, aiming; Voss stops at the broken edge, empty hands. HOLD to aim, RELEASE to fire: his
    ///       shoulder; he spins back onto the cracked stones at the lip, they give, he catches the edge one-handed.
    ///   THE FALL: him hanging by one hand, the shot arm dead; the hero flat on the stones at the lip reaching down;
    ///       GIVE HIM YOUR HAND / REFUSE; either way the stone gives and he falls, seen from straight above the lip.
    /// Every number that comes from the V4 clips is in RoofClips; the staging's own numbers are below it.</summary>
    public partial class StoryIntro
    {
        // ================================================================ the numbers the clips set

        /// <summary>THE ROOF RACE's clip-dependent numbers, every one measured on the finished V4 clips
        /// (tools/blender/v4_roof_race.py prints them; stickman_v4_clips.json holds frames / endShift / hitFrame).
        /// Points are in a body's own clip frame: x along his facing, y to his LEFT, z up, metres at scale 1 (Voss's
        /// 1.04 is applied where he is placed: ClipPt). A clip's endShift is read from its MoveSet entry; the measured
        /// value below is only the fallback if an import ever drops it. Frames at 30 fps.</summary>
        static class RoofClips
        {
            // ---- I. the blade-lock: katana_bind (hero) + katana_bind_v (Voss), 40f loops, made as a pair
            public const string Bind = "katana_bind", BindV = "katana_bind_v";
            public const float BindGap = 1.062f;           // root to root (Voss x1.04, facing the hero)
            public static readonly Vector3 BindCross = new Vector3(0.545f, -0.020f, 0.997f);    // the blades cross (the hero's frame)
            // ---- "Not yours.": katana_discard_big, 30f: the katana leaves his hand at f18
            public const string DiscardBig = "katana_discard_big";
            public const int DiscardRelease = 18;
            public const int DiscardReleaseOld = 11;       // (the plain katana_discard's, 22f: the safe fallback)
            public static readonly Vector3 DiscardHand = new Vector3(0.101f, -0.468f, 1.269f);  // hand.R at the release
            public static readonly Vector3 DiscardVel = new Vector3(-10.237f, -13.623f, 4.407f);   // its velocity, m/s: out to his right, back, up
            public static readonly Vector3 DiscardBlade = new Vector3(0.123f, -0.874f, 0.469f);   // the blade's direction at the release
            // ---- the race
            public const string Kneel = "race_kneel";      // 60f loop: down on one knee, a hand on the stone
            public const string Rise = "race_rise";        // 14f: up off the knee; its last frame is the run's f0 moved on by endShift
            public const float RiseShift = 1.300f;
            public const string DiveGrab = "race_dive_grab";   // 36f: the dive, the grab, a roll over the gun, up on the right knee aiming
            public const int GrabFrame = 14;               // the fingers close on the grip
            /// <summary>Under the palm at the grab (between the wrist (1.865, -0.082) and the fingers' base (1.887, -0.037)): where
            /// the gun lies.</summary>
            public static readonly Vector3 GrabPalm = new Vector3(1.876f, -0.060f, 0f);
            public const float DiveGrabShift = 2.505f;     // its last frame is race_kneel_aim's f0 (a cut, no blend)
            public const string DiveMiss = "race_dive_miss";   // 30f: the dive that's short; on his chest, a skid, up on both knees
            public const int SlapFrame = 15;               // the palm slaps the wet stone...
            public static readonly Vector3 SlapHand = new Vector3(1.825f, -0.129f, 0.061f);     // ...here
            public static readonly Vector3 MissEndHand = new Vector3(1.995f, -0.129f, 0.061f);  // where the skid leaves it (f20 on)
            public const int SkidEndFrame = 20;
            public const float DiveMissShift = 1.712f;
            public const string KneelAim = "race_kneel_aim";   // 60f loop: on the right knee, the pistol up (chest 0.75 up)
            public static readonly Vector3 AimMuzzle = new Vector3(0.682f, -0.029f, 0.768f);
            public const string Fire = "race_fire";        // 10f from race_kneel_aim: the shot on f1, the recoil
            public const int FireFrame = 1;
            public const string Dodge = "race_dodge";      // 18f from the run: a forward roll, up in a crouch
            public const float DodgeShift = 1.686f;
            // ---- the shot: vs_shoulder_hit, 44f: his RIGHT shoulder; three steps back; the third finds nothing
            public const string ShoulderHit = "vs_shoulder_hit";
            public const float ShoulderShift = -1.600f;
            public const float HitLipBack = 1.45f;         // the lip this far behind where he stands when he's hit
            public static readonly Vector3 HitEndWrist = new Vector3(-1.646f, 0.095f, 1.002f);  // hand.L at the last frame, up for the lip
            // ---- the fall: hero_edge_reach + vs_hang_one (90f loops, a pair), vs_let_go (40f)
            public const string HangOne = "vs_hang_one", EdgeReach = "hero_edge_reach", LetGo = "vs_let_go";
            /// <summary>The pair's frame is the hero's: the lip along his y at x 0, its top z 0; the hero's root on it
            /// (flat on his front, his head out over it). Voss's root (facing the hero, his scale already in it):</summary>
            public static readonly Vector3 HangRootH = new Vector3(0.229f, -0.320f, -1.664f);
            public static readonly Vector3 HangGripH = new Vector3(0.052f, -0.372f, 0.005f);   // his left wrist on the lip
            public static readonly Vector3 TouchWristH = new Vector3(0.100f, -0.030f, -0.117f); // the hero's right wrist f30-60: the hands
            public const int Touch = 30, Slip = 60, Dropped = 84, PairLen = 90;
            public const int ArmStirs = 8;                 // vs_hang_one: the dead arm starts to come up (hold before it)
            public const int HeroEmpty = 68;               // hero_edge_reach: the hand closed on nothing, still down over the lip
            public const int LetGoRelease = 6;             // vs_let_go: the fingers leave the stone; the clip itself falls
            public const int LetGoLen = 40;
            /// <summary>vs_let_go's hips at its last frame are falling this fast (his frame, scale 1, m/s): the fall goes on
            /// from there in code.</summary>
            public static readonly Vector3 LetGoEndVel = new Vector3(-1.11f, 0f, -10.95f);
        }

        // ================================================================ the staging

        const float GunX = 160.4f, GunZ = 2.0f;          // where THE SHOT is fired from (its marks and the lip's); the lane 2 m in from the front edge
        const float RaceX = 156.8f;                        // where the gun stops first: room for a longer run either side of it
        const float ThrownHalf = 3.6f;                     // how far each man is thrown from it
        const float StandoffHalf = 6.6f;                   // each man's knee from the gun: the rise, a run, a fallen stone to clear, the dive
        const float RaceStone = 2.75f, HopFrom = 0.62f, HopLen = 1.3f, HopAsk = 1.4f;     // the stone, from his knee; the hop over it
        const float RematchGunDX = 0.3f, RematchHalf = 4.9f;   // the second race: the gun a little further on, shorter
        /// <summary>The loser's dive is short: he lands on his knees this far (root to root) in front of the winner, up the
        /// barrel (and never through the winner's roll: tools/blender v4_fin_warden's gap, 0.30 m at the closest).</summary>
        const float DiveSep = 1.35f;
        // the broken lip: the terrace's front edge (z -3.2) past the last battlement (x 162; the corner gargoyle's wing
        // reaches x 162.26), short of the rubble (x >= 163.17 near z -1.4; build_fortress_set.py)
        const float LipX = 163.0f, LipZ = -3.2f;
        const float ShotMaxAngle = 20f;                   // Voss's facing at the shot off the edge's normal, at most
        const float BindAt = 0.88f, KataAt = 0.75f, GunAt = 0.35f;     // Voss's health: the blade-lock, the kata, the gun
        const float RaceScale = 0.36f, DiveScale = 0.15f;
        const float HeroKick = 1.0f, HeroDrag = 3f, HeroVMax = 6.0f, HeroVMin = 1.3f;   // the race, game m/s
        const float VossPace = 4.5f, Rubber = 0.22f;
        const float RingOpen = 0.68f, RingGrace = 0.14f, RingDeaf = 0.3f;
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
        float rrLipX = LipX;                               // the lip pair's origin along the edge (where his hand caught it)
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

        /// <summary>A point given in a body's clip frame (x along `fwd`, y his left, z up) at the body's scale `s`, in the world.</summary>
        static Vector3 ClipPt(Vector3 root, Vector3 fwd, Vector3 c, float s = 1f)
        {
            fwd.y = 0f;
            fwd.Normalize();
            var left = Vector3.Cross(fwd, Vector3.up);                    // (facing +x: his left is +z)
            return root + (fwd * c.x + left * c.y + Vector3.up * c.z) * s;
        }

        static Vector3 ClipPt(Fighter f, Vector3 c, float s = 1f) => ClipPt(f.transform.position, f.transform.right, c, s);

        /// <summary>The root that puts clip point `c` (at scale `s`) on world point `at`, facing `fwd`.</summary>
        static Vector3 RootFor(Vector3 at, Vector3 fwd, Vector3 c, float s = 1f)
        {
            var off = ClipPt(Vector3.zero, fwd, c, s);
            return new Vector3(at.x - off.x, FortressPlan.RoofY, at.z - off.z);
        }

        /// <summary>The lip pair's frame: the hero flat at the lip facing out over it (-z), his root on its edge.</summary>
        Vector3 LipOrigin => new Vector3(rrLipX, FortressPlan.RoofY, LipZ);
        static Vector3 LipOut => Vector3.back;
        Vector3 LipPt(Vector3 h) => ClipPt(LipOrigin, LipOut, h);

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
        IEnumerator ShiftAlong(Fighter f, float shift, string next, float fade, bool cut = false)
        {
            if (f == null || f.body == null) yield break;
            var v = f.transform.right * shift;
            v.y = 0f;
            PoseAt(f, f.transform.position + v);
            // `cut`: the clip ended exactly on `next`'s first frame (moved on by its shift): no blend, nothing to hold
            PlayOn(f, next, fade, 1f, cut);
            if (cut || v.sqrMagnitude < 1e-6f) yield break;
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
        bool TapNow() => ScTap();

        static Material Flat(Color c) => new Material(Shader.Find("Unlit/Color")) { color = c };

        /// <summary>The pistol, free in the world, lying on its side, its middle at the root.</summary>
        static Transform MakePistol(string name)
        {
            var t = new GameObject(name).transform;
            var m = new GameObject("Model").transform;
            m.SetParent(t, false);
            bool real = VossPistol.On(m) != null;
            if (!real) FighterFactory.Model(m, FightStyle.Gun, Flat(new Color(0.025f, 0.025f, 0.03f)));
            // on its side: its +x up, the grip turned out flat; centred on the root
            m.localRotation = Quaternion.Euler(0f, 0f, 90f);
            m.localPosition = new Vector3(-0.03f, real ? VossPistol.HalfThick : 0.0225f, -0.06f);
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
                if (heroGun != null) return heroGun.TransformPoint(VossPistol.Muzzle);
                var m = hero.pistol != null ? hero.pistol.transform.Find("Muzzle") : null;
                return m != null ? m.position : ClipPt(hero, RoofClips.AimMuzzle);
            }
        }

        Transform heroGun;                                 // Voss's pistol, in the hero's hand

        /// <summary>The hero has the gun: the same pistol, not his own plain one (hidden while this one's in his hand).</summary>
        void HeroTakesGun()
        {
            hero.CineArm(FightStyle.Gun, 1);
            if (hero.pistol == null || heroGun != null) return;
            var g = GunInHand(hero, "RoofGunHeld");
            if (g == null) return;
            if (g.GetComponent<VossPistol>() == null) { Destroy(g.gameObject); return; }      // (no model: he keeps the plain one)
            foreach (var r in hero.pistol.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            g.SetParent(hero.pistol.transform, true);                                       // shown and hidden with it
            heroGun = g;
        }

        /// <summary>A shot from it: the slide, the case, the flash, the smoke.</summary>
        void GunFires(Transform gun, bool last)
        {
            var p = gun != null ? gun.GetComponent<VossPistol>() : null;
            if (p != null) p.Fire(last, FortressPlan.RoofY + 0.012f);
        }

        /// <summary>His right shoulder (vs_shoulder_hit is made for a shot there: the left hand goes onto it).</summary>
        Vector3 VossShoulder
        {
            get
            {
                var b = voss != null && voss.body != null ? voss.body.Bone("upperarm.R") : null;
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
            if (hero.CinematicLock || scAsk != ScAsk.None || EndItOn || bindOn || voss == null || Voice.Speaking) return;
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
            RoundsParry();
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
            // where the blades cross (the pair's measured point, from the hero's root): the sparks; it goes with the push
            var cross = ClipPt(hero, RoofClips.BindCross);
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
                cross = ClipPt(hero, RoofClips.BindCross);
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
            subDue = float.MaxValue;                       // (the blow doesn't wait for him to finish his line, LineHolds: he talks on over it)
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
                if (!Voice.Breath) Say("VOSS", "...Better.", 1.4f, HeadOf(voss));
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
            // katana_discard_big flings the blade out to his RIGHT: facing +x that is over the front edge (-z), into the
            // storm; facing -x it would go back across the roof into the tower. So for the throw he faces +x: if he is on
            // Voss's right, the two swap places (the cut from the duel to this low shot hides it)
            if (big && hero.Facing < 0)
            {
                var hp = hero.transform.position; var vp = voss.transform.position;
                hero.CinePose(new Vector3(vp.x, hp.y, hp.z)); voss.PuppetPose(new Vector3(hp.x, vp.y, vp.z));
                hero.SetFacingNow(1); voss.SetFacingNow(-1);
            }
            // (his blade out of the picture: he's stepped back)
            voss.PuppetPose(new Vector3(hero.transform.position.x + hero.Facing * Mathf.Max(3.2f, Mathf.Abs(voss.transform.position.x - hero.transform.position.x)), hero.transform.position.y, 0f));
            string dc = big ? RoofClips.DiscardBig : "katana_discard";
            float rel = Fr(big ? RoofClips.DiscardRelease : RoofClips.DiscardReleaseOld);
            Sound.Music("duel", 0.25f, true, 0.6f);
            // (a) on him, low, three-quarters: he looks at the blade in his hands... and it goes (on the clip's own frame), when
            // the player says so
            int f = hero.Facing;
            System.Func<CineCam.Shot> onHim = () => Static(HeroHead() + new Vector3(f * 1.5f, -0.45f, -2.1f), hero.Chest + Vector3.up * 0.25f, 34f);
            hero.body.Play(Pick(hero.body, "katana_guard", "idle"), 0.15f);
            StartCoroutine(HoldWhile(() => scAsk != ScAsk.None, () => { var sh = onHim(); sh.pos += Sway(0.01f, 0.55f, 13f); Cine(sh); }));
            yield return SwipeTo("THROW YOUR KATANA AWAY", 0, 0f, null, M("SWIPE", "ANY ARROW"));
            if (hero.body.Has(dc)) hero.body.Play(dc, 0.08f);
            for (float t = 0f; t < rel + 1.5f && hero.body.Has(dc) && hero.body.CurrentName == dc && hero.body.Time < rel; )
            {
                if (SkipNow) break;
                t += StoryDt;
                var sh = onHim();
                sh.pos += Sway(0.01f, 0.55f, 13f);
                Cine(sh);
                yield return null;
            }
            Transform blade = null;
            if (hero.sword != null && hero.sword.activeInHierarchy)
            {
                var src = hero.sword.transform;
                blade = Instantiate(hero.sword, src.position, src.rotation).transform;
                blade.localScale = src.lossyScale;
                foreach (var tr in blade.GetComponentsInChildren<TrailRenderer>()) tr.emitting = false;
                // it leaves the hand as the clip throws it: the wrist's measured velocity (out to his right, back and up;
                // 0.8 of it: the hand outruns the hilt it lets go of) turning end over end, about the axis square to the
                // blade and its flight
                var v = big ? ClipPt(Vector3.zero, hero.transform.right, RoofClips.DiscardVel) * 0.8f
                            : new Vector3(-f * 1.2f, 3.2f, -5.8f);
                var along = big ? ClipPt(Vector3.zero, hero.transform.right, RoofClips.DiscardBlade) : Vector3.up;
                var axis = Vector3.Cross(along, v);
                if (axis.sqrMagnitude < 1e-4f) axis = Vector3.forward;
                StartCoroutine(FlyBlade(blade, v, axis.normalized));
            }
            hero.DiscardKatana();
            Sound.Play(Sfx.SlowmoIn, 0.8f);
            Sound.Play(Sfx.WhooshBig, 0.9f, hero.Chest);
            SlowTo(0.22f, 0.12f);
            // (b) after it: the blade turning over and over, out past the edge into the rain; a strike lights it. The
            // camera rides behind it and off to the side of its flight, whichever way that goes
            var last = blade != null ? blade.position : hero.Chest;
            var prev = last;
            var chase = new Vector3(f, 0.25f, 1f).normalized;
            bool lit = false;
            yield return Cut(2.3f, u =>
            {
                if (blade != null) { prev = last; last = blade.position; }
                var d = last - prev; d.y = 0f;
                if (d.sqrMagnitude > 1e-8f)
                {
                    d.Normalize();
                    var want = (-d * 1.5f + Vector3.Cross(Vector3.up, d) * 0.7f + Vector3.up * 0.35f).normalized;
                    chase = Vector3.Slerp(chase, want, 1f - Mathf.Exp(-4f * StoryDt));
                }
                return Static(last + chase * 1.8f, last, 36f);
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
            yield return Cut(1.8f, u => FaceOf(hero, Mathf.Lerp(1.7f, 1.35f, CineCam.Ease(u)), 32f), 0.01f);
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
            ShowStreetBanner("THE GUN");
            darkOn = edgeOn = false;
            if (veil != null) veil.Set(0f, null, null);
            darkK = 0f;
            voss.WindupMul = 1f;
            gunAt = Stone(Roof(RaceX, GunZ));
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
            Say("VOSS", "Enough of the old ways.", 1.6f, HeadOf(voss));
            yield return Cut(1.3f, u => Static(hero.transform.position + new Vector3(-1.0f, 1.55f, -1.25f), voss.Chest + Vector3.up * 0.15f, 38f), 0.012f);
            // (a2) the pistol itself, close: the slide drawn back and let go, the rain on it
            if (vossGun != null && vossGun.GetComponent<VossPistol>() != null)
            {
                vossGun.GetComponent<VossPistol>().Rack(0.22f);
                Sound.PlayLater(Sfx.GunCock, 0.26f, 1f, vossGun.position);
                yield return Cut(1.15f, u =>
                {
                    var c = vossGun.TransformPoint(new Vector3(0f, 0.015f, 0.055f));
                    return Static(c + new Vector3(-0.16f + 0.05f * u, 0.07f, -0.50f), c, 30f);
                }, 0.0025f);
            }
            else Sound.Play(Sfx.GunCock, 1f, voss.Chest);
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
                GunFires(vossGun, false);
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
            yield return Cut(0.45f, u => Static(w0 + new Vector3(0.1f, 0.42f, -1.5f), w0 + Vector3.down * 0.12f, 36f), 0.01f,
                u => { if (floorGun != null) { floorGun.position = w0 + new Vector3(0.1f * u, 0.25f * u, 0f); floorGun.Rotate(Vector3.right, 600f * Time.deltaTime, Space.World); } });
            w0 = floorGun.position;
            // (e) one blow each, at once: both thrown back across the wet stones; the gun spins up out of it and down
            // between them, skids, and stops dead centre
            hero.body.Play(Pick(hero.body, "palm_strike", "push", "jab"), 0.03f);
            voss.PuppetPlay(Pick(voss.body, "elbow", "palm_strike", "jab"), 0.03f);
            SlowTo(0.35f, 0.1f);
            Sound.Play(Sfx.SlowmoIn, 0.7f);
            float dE = FitDist(ThrownHalf + 0.95f, 1.05f, 40f);
            System.Func<float, CineCam.Shot> wideE = u => Static(gunAt + new Vector3(0f, 0.92f, -dE), gunAt + Vector3.up * 0.7f, 40f);
            var hA = hero.transform.position; var vA = voss.transform.position;
            var hB = Roof(gunAt.x - ThrownHalf, GunZ); var vB = Roof(gunAt.x + ThrownHalf, GunZ);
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
            // (f) at the stone: the pistol turning to a stop in the rain (the two of them get up on one knee, out of shot:
            // each a little further back, where the race needs them: the rise, a run, the dive)
            hero.CinePose(Roof(gunAt.x - StandoffHalf, GunZ)); voss.PuppetPose(Roof(gunAt.x + StandoffHalf, GunZ));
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
            yield return Tussle();
            yield return TheShot();
            vossStage = 5;
        }

        // ================================================================ THE STANDOFF

        /// <summary>Holds a shot for `secs` real seconds; a tap ends it early as a false start.</summary>
        IEnumerator Watch(float secs, System.Func<float, CineCam.Shot> shot, float sway, System.Action<float> each = null)
        {
            float over = 0f;
            for (float t = 0f; (t < secs || LineHolds(ref over)) && !rrFalse; )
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

        static Vector3 EyesOf(Fighter f) => f.eyes != null && f.eyes.Length > 1 && f.eyes[0] != null && f.eyes[1] != null ? (f.eyes[0].position + f.eyes[1].position) * 0.5f : f.Chest + Vector3.up * 0.4f;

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
            // (from out over the front edge, up high enough that the picture ends at it: lower, it showed the wall under the roof)
            System.Func<float, CineCam.Shot> wide = u => Static(gunAt + new Vector3(0f, 0.31f * dW, -dW * Mathf.Lerp(1.05f, 0.98f, u)), gunAt + Vector3.up * 0.6f, 38f);
            ScBegin(ScAsk.Own, null, M("WAIT FOR THE THUNDER  ·  THEN TAP FAST", "WAIT FOR THE THUNDER  ·  THEN TAP  E  FAST"));
            rrUi = 1;
            yield return null;
            if (!rematch)
            {
                // S1 the two of them, symmetrical, the gun dead centre
                Say("VOSS", "Like the yard at Kessel. First hand on it.", 2.4f, HeadOf(voss));
                yield return Watch(2.2f, wide, 0.004f);
                // S2 his eyes
                if (!rrFalse) { Say("YOU", "...I remember.", 1.6f); yield return Watch(1.4f, u => { var e = EyesOf(hero); return Static(e + new Vector3(0.62f, 0.02f, -0.34f), e + Vector3.back * 0.03f, 30f); }, 0.002f); }
                // S3 and Voss's
                if (!rrFalse) yield return Watch(1.0f, u => FaceOf(voss, Mathf.Lerp(1.7f, 1.55f, u), 30f, true), 0.002f);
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
            // S6 the two again, still, the dark coming down on them; perhaps a flicker far off, without a sound (not the one); and
            // the thunder
            if (!rrFalse)
            {
                if (veil == null) veil = RoofVeil.Make();
                bool bait = !rematch && Random.value < 0.6f, baited = false;
                float deep = 0f;
                yield return Watch(Random.Range(1.3f, 2.1f) + (bait ? 0.7f : 0f), wide, 0.003f, u =>
                {
                    deep = Mathf.SmoothStep(0f, 1f, u * 1.6f);
                    veil.Set(deep, voss, hero);
                    if (bait && !baited && u > 0.45f) { baited = true; Lightning(0.3f, 0f, 99f); }
                });
                veil.Set(rrFalse ? deep * 0.5f : 0f, voss, hero);
            }
            rrHeart = 0f;
            nextStrike = Time.unscaledTime + 9f;
            if (!rrFalse) TheThunder();
            else
            {
                rrFalseAt = Time.unscaledTime;
                Sound.Play(Sfx.Splash, 0.8f, hero.transform.position);
                Sound.PlayLater(Sfx.Thunder, 0.5f, 0.6f);
                if (veil != null) veil.Set(0f, null, null);
            }
            if (!rematch) StartCoroutine(StonesFall());
            ScEnd();
            rrUi = 0;
        }

        float rrGoAt = -9f;

        /// <summary>GO. The strike hits the tower's rod right over them: the whole screen white, the roof in daylight for a second, the
        /// bolt down the middle of the picture, the crack and the thunder on top of each other.</summary>
        void TheThunder()
        {
            rrGoAt = Time.unscaledTime;
            Strike(1f, 0f);
            flashFrames = 3;
            flashWhite = 1f;
            blueUntil = Time.unscaledTime + 0.9f;
            StartCoroutine(HoldTheLight(1.15f));
            if (LightningSwap.Instance != null)
                LightningSwap.Instance.Bolt(new Vector3(gunAt.x - 4f, 52f, 34f), new Vector3(gunAt.x + 1.2f, FortressPlan.RoofY + 1.5f, 13f), 1.5f, 1.15f);
            Sound.Play(Sfx.Thunder, 1f);
            Sound.Play(Sfx.Thunder, 1f, null, 1.5f);                             // (the crack of one overhead, on top)
            Sound.Play(Sfx.CineHit, 1f);
            Haptics.Vibrate();
            if (cam != null) cam.Shake(0.34f, 0.6f);
            MayaFlinch(2f);
        }

        IEnumerator HoldTheLight(float secs)
        {
            LightningSwap.Held = true;
            for (float t = 0f; t < secs; t += StoryDt) yield return null;
            LightningSwap.Held = false;
        }

        // ---------------------------------------------------------------- the stones the strike brings down

        readonly List<Transform> raceStones = new List<Transform>();

        /// <summary>The strike splits the parapet: a block down in each man's lane.</summary>
        IEnumerator StonesFall()
        {
            foreach (var o in raceStones) if (o != null) Destroy(o.gameObject);
            raceStones.Clear();
            var mat = Flat(new Color(0.21f, 0.21f, 0.23f));
            var top = Flat(new Color(0.3f, 0.3f, 0.32f));
            var at = new[] { Roof(gunAt.x - StandoffHalf + RaceStone, GunZ), Roof(gunAt.x + StandoffHalf - RaceStone, GunZ) };
            foreach (var p in at)
            {
                var root = new GameObject("FallenStone").transform;
                for (int i = 0; i < 6; i++)
                {
                    var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Destroy(c.GetComponent<Collider>());
                    c.transform.SetParent(root, false);
                    bool big = i < 2;
                    c.transform.localScale = big ? new Vector3(0.4f, i == 0 ? 0.34f : 0.22f, 0.8f) : Vector3.one * Random.Range(0.06f, 0.15f);
                    c.transform.localPosition = i == 0 ? new Vector3(0f, 0.17f, 0f) : i == 1 ? new Vector3(0.05f, 0.4f, -0.08f) : new Vector3(Random.Range(-0.45f, 0.45f), 0.05f, Random.Range(-0.6f, 0.6f));
                    c.transform.localRotation = Quaternion.Euler(big ? Random.Range(-4f, 4f) : Random.Range(0f, 90f), Random.Range(-14f, 14f), Random.Range(-6f, 6f));
                    c.GetComponent<Renderer>().sharedMaterial = i == 1 ? top : mat;
                }
                root.position = p + Vector3.up * 5f;
                raceStones.Add(root);
            }
            for (float t = 0f; t < 0.34f; t += StoryDt)
            {
                float u = Mathf.Clamp01(t / 0.34f);
                for (int i = 0; i < raceStones.Count; i++) if (raceStones[i] != null) { raceStones[i].position = at[i] + Vector3.up * (5f * (1f - u * u)); }
                yield return null;
            }
            for (int i = 0; i < raceStones.Count; i++)
            {
                if (raceStones[i] == null) continue;
                raceStones[i].position = at[i];
                WaterUp(at[i], 16);
                Sound.Play(Sfx.PunchHeavy, 0.9f, at[i], 0.7f);
            }
            Sound.Play(Sfx.Crawl, 0.9f, gunAt);
            if (cam != null) cam.Shake(0.14f, 0.2f);
        }

        /// <summary>A swipe up (or the up key) this frame, through the taps.</summary>
        bool UpNow()
        {
            bool down = PointerDown();
            var pos = PointerPos();
            if (down && !upDown) upAt = pos;
            upDown = down;
            return down && pos.y - upAt.y > Screen.height * 0.06f || KeyTapped(SKey.W, SKey.UpArrow);
        }
        bool upDown;
        Vector2 upAt;

        // ================================================================ THE RACE

        bool rrHeroFirst;

        /// <summary>Where a man's dive starts if the gun is to be under his palm at the grab (race_dive_grab f14).</summary>
        Vector3 GrabLaunch(Fighter f, Vector3 fwd) => RootFor(gunAt, fwd, RoofClips.GrabPalm, f == (Fighter)voss ? VS : 1f);

        /// <summary>The run's playback rate in the last strides, so its loop comes round to its frame 0 (the left foot's
        /// strike: race_dive_grab / race_dive_miss start on it) exactly as he reaches his launch: the dive goes in on a
        /// cut, no blend, no skipped step. `rem` metres to go at `sp` m/s; `baseRate` the rate that keeps his feet planted.</summary>
        static void LockRunPhase(ClipPlayer b, float rem, float sp, float baseRate)
        {
            var e = b != null ? b.Current : null;
            if (e == null || !e.loop || sp < 0.1f) return;
            float need = rem / sp;
            if (need > 0.75f) { b.SetSpeed(baseRate); return; }
            float len = e.Length, r1 = len - Mathf.Repeat(b.Time, len);
            if (r1 < 0.02f) r1 += len;
            float a = r1 / Mathf.Max(0.02f, need), c = (r1 + len) / Mathf.Max(0.02f, need);
            float rate = Mathf.Abs(a - baseRate) <= Mathf.Abs(c - baseRate) ? a : c;
            b.SetSpeed(Mathf.Clamp(rate, baseRate * 0.7f, baseRate * 1.45f));
        }

        /// <summary>TAP FAST: each tap a stride; he runs at his own pace, held close. Sets rrHeroFirst. Each runs to his
        /// launch (GrabLaunch): race_rise carries him its endShift, the run the rest.</summary>
        IEnumerator Race(bool rematch, bool falseStart)
        {
            ScBegin(ScAsk.Own, "TAP FAST", M("ALTERNATE YOUR THUMBS", "TAP  E  FAST"));
            rrUi = 2;
            Sound.Music("duel", 0.75f, true, 0.2f);
            SlowTo(RaceScale, 0.25f);
            float vs = VS;
            var h0 = hero.transform.position; var v0 = voss.transform.position;
            float hx0 = h0.x, vx0 = v0.x;
            var hL = GrabLaunch(hero, X); var vL = GrabLaunch(voss, -X);
            float hTot = Mathf.Max(0.2f, hL.x - hx0);
            float vTot = Mathf.Max(0.2f, vx0 - vL.x);
            bool hRiseClip = hero.body.Has(RoofClips.Rise), vRiseClip = voss.body.Has(RoofClips.Rise);
            float hRiseLen = LenOf(hero.body, RoofClips.Rise, Fr(14)), vRiseLen = LenOf(voss.body, RoofClips.Rise, Fr(14));
            float hRiseSh = Mathf.Min(ShiftOf(hero.body, RoofClips.Rise, RoofClips.RiseShift), hTot);
            float vRiseSh = Mathf.Min(ShiftOf(voss.body, RoofClips.Rise, RoofClips.RiseShift) * vs, vTot);
            // (the palm's few cm to the side: each drifts onto his line over the run)
            System.Func<float, float> hZ = p => Mathf.Lerp(h0.z, hL.z, Mathf.Clamp01(p / hTot));
            System.Func<float, float> vZ = p => Mathf.Lerp(v0.z, vL.z, Mathf.Clamp01(p / vTot));
            // phases: 0 waiting, 1 rising (the clip moves him, the root holds), 2 running
            int hPh = 0, vPh = 0;
            float hT = 0f, vT = 0f, hp = 0f, vp = 0f, hv = 2.4f, vv = 2.4f, hStep = 0f, vStep = 0f;
            float hWait = falseStart ? 0.42f : 0.02f, vWait = falseStart ? 0f : 0.1f;
            if (falseStart)
            {
                hero.body.Play(Pick(hero.body, "whiff_stumble", "slip", "stumble_back"), 0.05f);
                Say("VOSS", "Too early. You always were.", 1.8f, HeadOf(voss));
            }
            // the stone in each lane: slow for it, SWIPE UP, over; too late and he catches his foot on it
            bool stones = !rematch, asking = false, tripped = false;
            int hop = 0;                                                         // 0 before it, 1 in the air, 2 over it
            float hopT = 0f, hopP = 0f, vHopP = -1f;
            float camD = -1f, onHero = 0f;
            float t = 0f;
            rrHeroFirst = false;
            while (true)
            {
                float dt = Time.deltaTime;
                t += dt;
                bool up = UpNow();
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
                    float rs = 1f + 0.4f * Mathf.Clamp01(hv / HeroVMax);
                    hT += dt * rs;
                    hero.body.SetSpeed(rs);
                    // its last frame is the run's frame 0 moved on by the shift: the root on, the run in on a cut
                    if (hT >= hRiseLen) { hPh = 2; hp = hRiseSh; hero.CinePose(Roof(hx0 + hp, hZ(hp))); hero.body.Play("run", 0.06f, true, 1f, hRiseSh > 0.001f); }
                }
                if (hPh == 2)
                {
                    float sp = Mathf.Max(hv, HeroVMin), lift = 0f;
                    if (stones && hop == 0)
                    {
                        if (!asking && hp > RaceStone - HopAsk)
                        {
                            asking = true;
                            up = false; upAt = PointerPos();                 // (the swipe is one made from here on, not a tapping thumb's drift)
                            SlowTo(0.17f, 0.08f);
                            Sound.Play(Sfx.SlowmoIn, 0.6f);
                            scTitle = "JUMP THE STONE";
                            scHow = M("SWIPE UP", "W  /  UP");
                            scAt = Time.unscaledTime;
                        }
                        bool late = hp > RaceStone - 0.42f;
                        if (asking && (up || late))
                        {
                            hop = 1; hopT = 0f; hopP = hp; tripped = !up;
                            scTitle = "TAP FAST"; scHow = M("ALTERNATE YOUR THUMBS", "TAP  E  FAST");
                            SlowTo(RaceScale, 0.15f);
                            hero.body.Play(tripped ? Pick(hero.body, "whiff_stumble", "trip") : Pick(hero.body, "jump_run", "vault"), 0.05f);
                            Sound.Play(tripped ? Sfx.HeroHurt : Sfx.Whoosh, 0.8f, hero.transform.position);
                            if (tripped) { Sound.Play(Sfx.PunchLight, 0.8f, hero.transform.position); if (cam != null) cam.Shake(0.1f, 0.15f); }
                            else Haptics.Vibrate();
                        }
                    }
                    if (hop == 1)
                    {
                        // over it in one stride at his speed; caught on it, a stumble across and most of his speed gone
                        // (however early he goes, he comes down past it)
                        float len = tripped ? 0.95f : Mathf.Max(HopLen, RaceStone + HopLen - HopFrom - hopP), secs = tripped ? 0.62f : len / Mathf.Max(3.8f, sp);
                        hopT += dt;
                        float u = Mathf.Clamp01(hopT / secs);
                        hp = Mathf.Min(hopP + len * u, hTot);
                        lift = (tripped ? 0.3f : 0.72f) * 4f * u * (1f - u);
                        hero.CinePose(Roof(hx0 + hp, hZ(hp)) + Vector3.up * lift);
                        if (u >= 1f)
                        {
                            hop = 2;
                            if (tripped) hv = HeroVMin;
                            hero.body.Play("run", 0.08f, true, 1f);
                            Sound.Play(Sfx.Splash, 0.6f, hero.transform.position); WaterUp(hero.transform.position, 8);
                        }
                    }
                    else
                    {
                        hp = Mathf.Min(hp + sp * dt, hTot);
                        hero.CinePose(Roof(hx0 + hp, hZ(hp)));
                        LockRunPhase(hero.body, hTot - hp, sp, sp / RaceRunRate);
                    }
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
                    if (vT >= vRiseLen) { vPh = 2; vp = vRiseSh; voss.PuppetPose(Roof(vx0 - vp, vZ(vp))); if (voss.body.Has("run")) voss.body.Play("run", 0.06f, true, 1f, vRiseSh > 0.001f); }
                }
                if (vPh == 2)
                {
                    vp = Mathf.Min(vp + vv * dt, vTot);
                    float vl = 0f;
                    if (stones && vHopP < 0f && vp > RaceStone - HopFrom) { vHopP = vp; if (voss.body.Has("jump_run")) voss.body.Play("jump_run", 0.05f); }
                    if (stones && vHopP >= 0f && vp - vHopP < HopLen) { float u = (vp - vHopP) / HopLen; vl = 0.62f * 4f * u * (1f - u); }
                    else
                    {
                        if (stones && vHopP >= 0f && voss.body.CurrentName == "jump_run") { voss.body.Play("run", 0.08f, true, 1f); WaterUp(voss.transform.position, 8); }
                        LockRunPhase(voss.body, vTot - vp, vv, vv / (RaceRunRate * vs));
                    }
                    voss.PuppetPose(Roof(vx0 - vp, vZ(vp)) + Vector3.up * vl);
                    vStep += vv * dt;
                    if (vStep > 1.2f) { vStep = 0f; Sound.Play(Sfx.Splash, 0.25f, voss.transform.position, Random.Range(0.85f, 1.1f)); WaterUp(voss.transform.position, 4); }
                }
                // the low camera between them, tracking, coming in as they close
                float hx = hero.transform.position.x, vx = voss.transform.position.x;
                float want = Mathf.Clamp(FitDist((vx - hx) * 0.5f + 0.8f, 1.0f, 44f), 3.4f, 9.5f);
                if (stones && asking && hop == 0) want = 4.2f;
                camD = camD < 0f ? want : Mathf.Lerp(camD, want, 1f - Mathf.Exp(-6f * StoryDt));
                // (as he comes to the stone, on him and it)
                onHero = Mathf.MoveTowards(onHero, stones && asking && hop == 0 ? 1f : 0f, StoryDt * 5f);
                float cxr = Mathf.Lerp((hx + vx) * 0.5f, hx + 0.8f, Mathf.SmoothStep(0f, 1f, onHero));
                var c = Static(new Vector3(cxr, FortressPlan.RoofY + 0.85f, GunZ - camD), new Vector3(cxr, FortressPlan.RoofY + 0.88f, GunZ), 44f);
                c.pos += Sway(0.02f, 0.9f, 13f);
                Cine(c);
                bool hIn = hPh == 2 && hop != 1 && hp >= hTot - 0.001f, vIn = vPh == 2 && vp >= vTot - 0.001f;
                if (hIn || vIn) { rrHeroFirst = hIn && (!vIn || rrHeroFrac >= rrVossFrac); break; }
                yield return null;
            }
            ScEnd();
            rrUi = 0;
        }

        // ================================================================ THE DIVE

        /// <summary>The gun skids across the stone from `a` to `b` (game seconds), spinning, slowing: knocked from under one
        /// palm, it comes to rest at the other man's hand.</summary>
        IEnumerator Squirt(Vector3 a, Vector3 b, float secs)
        {
            if (floorGun == null) yield break;
            floorGun.gameObject.SetActive(true);
            floorGunSpin = 0f;
            Sound.Play(Sfx.MetalClang, 0.8f, a, 1.35f);
            WaterUp(a, 6);
            for (float t = 0f; t < secs && floorGun != null; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / secs), e = 1f - (1f - k) * (1f - k);
                floorGun.position = Vector3.Lerp(a, b, e);
                floorGun.Rotate(Vector3.up, Mathf.Lerp(1100f, 60f, k) * Time.deltaTime, Space.World);
                yield return null;
            }
            if (floorGun != null) floorGun.position = b;
            Sound.Play(Sfx.Shell, 0.6f, b);
        }

        /// <summary>Both dive; time almost stops; the ring closes on the gun: TAP as it closes. Sets rrGot.
        /// The staging (every number the clips'): the leader dives from his launch, so the grab puts his palm on the gun;
        /// the one behind dives short: his slap lands where race_dive_miss leaves him on his knees DiveSep in front of the
        /// winner, up the barrel, and never through the winner's roll over the gun. If the leader's fingers close wrong
        /// (the ring missed; the rematch's slip) his palm knocks the gun skidding into the other man's hand.</summary>
        IEnumerator Dive(bool heroFirst, bool rematch)
        {
            float vs = VS;
            Fighter lead = heroFirst ? hero : (Fighter)voss, trail = heroFirst ? (Fighter)voss : hero;
            float sL = heroFirst ? 1f : vs, sT = heroFirst ? vs : 1f;
            var fL = heroFirst ? X : -X;                                           // the leader's forward
            bool leadGrabs = !(rematch && !heroFirst);                            // (the rematch: Voss, ahead, slips)
            // the marks (a cut from the race hides the trailer's step to his)
            var lRoot = RootFor(gunAt, fL, RoofClips.GrabPalm, sL);
            float slapU = DiveSep + (RoofClips.DiveGrabShift - RoofClips.GrabPalm.x) * sL - (RoofClips.SlapHand.x - RoofClips.DiveMissShift) * sT;
            var slap = gunAt + fL * slapU;
            var tRoot = new Vector3(slap.x + fL.x * RoofClips.SlapHand.x * sT, FortressPlan.RoofY, GunZ);
            PoseAt(lead, lRoot); lead.SetFacingNow(heroFirst ? 1 : -1);
            PoseAt(trail, tRoot); trail.SetFacingNow(heroFirst ? -1 : 1);
            string lClip = Pick(lead.body, leadGrabs ? RoofClips.DiveGrab : RoofClips.DiveMiss, "reach_grab", "slide_tackle");
            string tClip = Pick(trail.body, RoofClips.DiveMiss, "fall_face", "knockdown");
            // both go in on their run's frame 0 (the launch's own): a cut, with the camera's
            lead.body.Play(lClip, 0f, true, 1f, true);
            trail.body.Play(tClip, 0f, true, 1f, true);
            Sound.Play(Sfx.WhooshBig, 0.9f, gunAt);
            Sound.Play(Sfx.SlowmoIn, 0.8f);
            SlowTo(DiveScale, 0.3f);
            float grabT = Fr(RoofClips.GrabFrame);
            ScBegin(ScAsk.Own, heroFirst ? "TAP" : null, heroFirst ? M("AS THE RING CLOSES", "E  AS THE RING CLOSES") : null);
            rrUi = heroFirst ? 3 : 0;
            rrRingU = heroFirst ? 0f : -1f;
            rrRingHit = false;
            bool decided = false, good = false;
            float gt = 0f, rt = 0f;
            // (a) low, side on, both of them head to foot flying at it (the frame holds from the leader's heels to the
            // trailer's); the pistol, still turning, comes round under the leader's hand
            floorGunSpin = 0f;
            float x0 = Mathf.Min(lRoot.x, tRoot.x) - 0.6f, x1 = Mathf.Max(lRoot.x, tRoot.x) + 0.6f;
            float dD = Mathf.Min(FitDist((x1 - x0) * 0.5f, 0.8f, 50f), GunZ - LipZ - 0.15f);      // (never out past the front battlements)
            var look = new Vector3((x0 + x1) * 0.5f, gunAt.y + 0.32f, gunAt.z);
            var gunYaw = Quaternion.Euler(0f, Mathf.Atan2(fL.x, fL.z) * Mathf.Rad2Deg, 0f);    // its barrel along his hand
            yield return null;
            while (gt < grabT + (heroFirst ? RingGrace * grabT : 0f))
            {
                float dt = Time.deltaTime;
                gt += dt; rt += StoryDt;
                if (floorGun != null && gt < grabT)
                    floorGun.rotation = Quaternion.RotateTowards(floorGun.rotation, gunYaw,
                        Quaternion.Angle(floorGun.rotation, gunYaw) * Mathf.Clamp01(dt / Mathf.Max(dt, grabT - gt)));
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
                var s = Static(look + new Vector3(0f, -0.06f, -dD * Mathf.Lerp(1f, 0.96f, rt / 3f)), look, 50f);
                s.pos += Sway(0.004f, 0.5f, 13f);
                Cine(s);
                yield return null;
            }
            rrGot = rematch || (heroFirst && decided && good);
            if (heroFirst && !decided) rrRingDoneAt = Time.unscaledTime;
            ScEnd();
            rrUi = 0;
            rrRingU = -1f;
            // (b) the hands: the leader's fingers close on the grip... or his palm comes down on it wrong and knocks it away
            bool leaderWins = leadGrabs && (!heroFirst || rrGot);
            var squirtTo = gunAt;
            if (!leaderWins && leadGrabs && lead.body.Has(RoofClips.DiveMiss))
            {
                // the ring missed: the launch is the same in both clips (to f12): on into the miss from here
                float now = lead.body.Time;
                lead.body.Play(RoofClips.DiveMiss, 0.08f); lead.body.Seek(now);
            }
            var winner = leaderWins ? lead : trail;
            var loser = leaderWins ? trail : lead;
            float sW = winner == (Fighter)voss ? vs : 1f, sLo = loser == (Fighter)voss ? vs : 1f;
            if (leaderWins)
            {
                if (floorGun != null) floorGun.gameObject.SetActive(false);
                if (winner == (Fighter)hero) HeroTakesGun(); else ShowGun(true);
                Sound.Play(Sfx.GunCock, 0.6f, gunAt, winner == (Fighter)hero ? 1.1f : 0.9f);
                Sound.PlayLater(Sfx.Splat, 0.25f, 0.7f, slap);                      // the other palm on the wet stone, short
                WaterUp(gunAt, 10);
            }
            else
            {
                // from his slap (f15) to the other's hand where his skid leaves it (f20), a little after
                var rest = Stone(ClipPt(winner, RoofClips.MissEndHand, sW) - fL * 0.06f);    // (stopping at his fingers)
                squirtTo = rest;
                float wait = Mathf.Max(0f, Fr(RoofClips.SlapFrame) - lead.body.Time);
                StartCoroutine(SquirtAfter(wait, Stone(gunAt), rest, Fr(RoofClips.SkidEndFrame + 3 - RoofClips.SlapFrame)));
                Sound.PlayLater(Sfx.Splat, 0.25f, 0.7f, slap);
            }
            SlowTo(0.1f, 0.15f);
            yield return Cut(1.2f, u => Static(gunAt + new Vector3(lead == voss ? 1.0f : -1.0f, 0.42f, -1.4f), gunAt + new Vector3(lead == voss ? -0.35f : 0.35f, 0.2f, 0f), 42f), 0.002f);
            // (c) up out of it: the winner up onto one knee, aiming (the grab's own end; from his knees after the skid, the
            // gun up off the stone), the loser on his knees up the barrel; time comes back. Both in, head to foot
            SlowTo(1f, 1.4f);
            Sound.Play(Sfx.SlowmoOut, 0.6f);
            bool wGrab = leaderWins;
            var wEnd = winner.transform.position + winner.transform.right * ((wGrab ? RoofClips.DiveGrabShift : RoofClips.DiveMissShift) * sW);
            var lEnd = loser.transform.position + loser.transform.right * (RoofClips.DiveMissShift * sLo);
            float cx0 = Mathf.Min(wEnd.x, lEnd.x) - 0.7f, cx1 = Mathf.Max(wEnd.x, lEnd.x) + 0.7f;
            float dU = Mathf.Min(FitDist((cx1 - cx0) * 0.5f, 0.95f, 38f), GunZ - LipZ - 0.15f);
            var cLook = new Vector3((cx0 + cx1) * 0.5f, FortressPlan.RoofY + 0.6f, GunZ);
            System.Func<float, CineCam.Shot> upShot = u => Static(cLook + new Vector3(0f, -0.05f, -dU), cLook, 38f);
            yield return UntilDone(winner, 3.5f, upShot);
            // its end shift: the winner's root under him, aiming; the loser's under him too, settling onto one knee
            string aim = Pick(winner.body, RoofClips.KneelAim, "gun_aim", "gun_idle");
            float wsh = ShiftOf(winner.body, wGrab ? RoofClips.DiveGrab : RoofClips.DiveMiss, wGrab ? RoofClips.DiveGrabShift : RoofClips.DiveMissShift) * sW;
            float lsh = ShiftOf(loser.body, RoofClips.DiveMiss, RoofClips.DiveMissShift) * sLo;
            if (!wGrab)
            {
                // the gun up off the stone into his hand as he comes up
                if (floorGun != null) floorGun.gameObject.SetActive(false);
                if (winner == (Fighter)hero) HeroTakesGun(); else ShowGun(true);
                Sound.Play(Sfx.GunCock, 0.6f, squirtTo, winner == (Fighter)hero ? 1.1f : 0.9f);
            }
            StartCoroutine(ShiftAlong(loser, lsh, Pick(loser.body, RoofClips.Kneel, "kneel_hand", "kneel_hold"), 0.35f));
            yield return ShiftAlong(winner, wsh, aim, wGrab ? 0f : 0.3f, wGrab && winner.body.Has(RoofClips.KneelAim));
            yield return Cut(0.5f, upShot, 0.006f);
            TimeBack();
        }

        IEnumerator SquirtAfter(float wait, Vector3 a, Vector3 b, float secs)
        {
            for (float t = 0f; t < wait; t += Time.deltaTime) yield return null;
            yield return Squirt(a, b, secs);
        }

        // ================================================================ the dive lost: the shot, the roll, the tackle

        IEnumerator Rematch()
        {
            float vs = VS;
            rrDuck = true;
            // Voss up on one knee, the gun on the hero; the hero on one knee in front of him
            voss.LookAtXZ(hero.transform.position);
            var hPos = hero.transform.position;
            SlowTo(0.3f, 0.3f);
            System.Func<float, CineCam.Shot> ots = u => Static(voss.transform.position + new Vector3(0.7f, 1.05f * vs, -1.05f), hero.transform.position + Vector3.up * 0.55f, 38f);
            yield return Cut(0.9f, ots, 0.006f);
            StartCoroutine(HoldWhile(() => scAsk != ScAsk.None, () => Cine(ots(1f))));
            SlowTo(0.2f, 0.2f);
            yield return SwipeTo("ROLL", 0, 1.8f);
            bool rolled = scOk;
            // he throws himself forward and low (race_dodge: a roll along his facing), turned a little off the line so
            // the roll goes under the barrel and past Voss's side (towards the front edge: the camera's side)
            var toV = voss.transform.position - hPos; toV.y = 0f;
            float dist = toV.magnitude;
            toV.Normalize();
            float off = Mathf.Clamp(Mathf.Asin(Mathf.Clamp01(0.7f / RoofClips.DodgeShift)) * Mathf.Rad2Deg, 15f, 32f);
            var rollDir = Quaternion.AngleAxis(toV.x >= 0f ? off : -off, Vector3.up) * toV;      // (+x facing: towards -z)
            bool dodge = rolled && hero.body.Has(RoofClips.Dodge);
            if (dodge) hero.body.Play(RoofClips.Dodge, 0.12f);
            else if (rolled) hero.body.Play(Pick(hero.body, "dodge", "slip"), 0.04f);
            else hero.body.Play(Pick(hero.body, "hit_front", "slip"), 0.04f);
            // the shot, along his barrel: where the hero's chest was
            voss.body.Play(Pick(voss.body, RoofClips.Fire, "gun_shoot"), 0.03f);
            var mz = VossMuzzle;
            var aimAt = hPos + Vector3.up * 0.75f;
            var miss = mz + (aimAt - mz).normalized * 14f;
            if (InkFx.Instance != null) { InkFx.Instance.Shot(mz, rolled ? miss : aimAt); InkFx.Instance.ImpactFlash(0.05f); }
            GunFires(vossGun, false);
            Sound.Play(Sfx.GunshotIndoor, 1f, mz);
            if (rolled) Sound.Play(Sfx.Whoosh, 0.7f, aimAt, 1.6f);                // it goes over him
            MayaFlinch(1.6f);
            if (!rolled) Say("VOSS", "Slow.", 1.0f, HeadOf(voss));
            var mid = (hPos + voss.transform.position) * 0.5f;
            float dL = Mathf.Min(FitDist(dist * 0.5f + 1.1f, 0.8f, 40f), GunZ - LipZ - 0.15f);
            SlowTo(0.55f, 0.8f);
            System.Func<float, CineCam.Shot> lowL = u => Static(new Vector3(mid.x, FortressPlan.RoofY + 0.55f, mid.z - dL), new Vector3(mid.x, FortressPlan.RoofY + 0.45f, mid.z), 40f);
            yield return Cut(0.15f, lowL, 0.006f, u =>
            {
                // the turn onto the roll's line as he goes down (the blend from his knee into it hides it)
                if (dodge) TurnTowards(hero, hero.transform.position + rollDir, 360f);
            });
            if (dodge) TurnTowards(hero, hero.transform.position + rollDir, 0f);
            yield return Cut(0.85f, lowL, 0.006f);
            yield return UntilDone(hero, 1.6f, lowL);
            if (dodge) yield return ShiftAlong(hero, ShiftOf(hero.body, RoofClips.Dodge, RoofClips.DodgeShift), Pick(hero.body, "crouch_idle", RoofClips.Kneel, "kneel_hand"), 0.12f);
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
            var g2 = Stone(Roof(RaceX + RematchGunDX, GunZ));
            FloorGunAt(g0, 0f);
            float dT = FitDist(Mathf.Max(2.4f, Mathf.Abs(g0.x - g2.x) * 0.5f + 0.9f), 1.0f, 40f);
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
            foreach (var st in raceStones) if (st != null) Destroy(st.gameObject);           // (kicked aside in the tackle: nothing in the short race's way)
            raceStones.Clear();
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

        // ================================================================ both hands on it

        /// <summary>He has it, and Voss has hold of it too: up between them, four hands on it. TAP: tear it free. Too slow and it goes
        /// off past his ear.</summary>
        IEnumerator Tussle()
        {
            rrDuck = true;
            int d = voss.transform.position.x >= hero.transform.position.x ? 1 : -1;
            var c = Roof(hero.transform.position.x + d * 0.31f, GunZ);
            hero.CinePose(c - X * d * 0.31f); hero.SetFacingNow(d);
            voss.PuppetPose(c + X * d * 0.31f); voss.SetFacingNow(-d);
            hero.body.Play(Pick(hero.body, "clinch_strain", "clinch", "idle"), 0.08f);
            voss.PuppetPlay(Pick(voss.body, "clinch_strain_v", "clinch_v", "idle"), 0.08f);
            Sound.Play(Sfx.Struggle, 1f, hero.Chest);
            Sound.Play(Sfx.PunchHeavy, 0.7f, hero.Chest);
            var hrig = PuppetRig.On(hero.body); var vrig = PuppetRig.On(voss.body);
            float w = 0f, lean = 0f;
            System.Func<Vector3> grip = () => c + new Vector3(-d * lean, 1.42f + 0.05f * Mathf.Sin(Time.unscaledTime * 9f) + 0.16f * w, -0.16f);
            hrig.R.To(grip, () => Vector3.down + Vector3.back * 0.5f, 9f);
            hrig.L.To(() => grip() + new Vector3(-d * 0.05f, -0.07f, 0.05f), () => Vector3.down + Vector3.forward * 0.4f, 9f);
            vrig.R.To(() => grip() + new Vector3(d * 0.06f, 0.05f, -0.02f), () => Vector3.down + Vector3.back * 0.5f, 9f);
            vrig.L.To(() => grip() + new Vector3(d * 0.07f, -0.05f, 0.05f), () => Vector3.down + Vector3.forward * 0.4f, 9f);
            float dC = FitDist(0.95f, 0.72f, 38f);
            System.Func<CineCam.Shot> shot = () => Glow(Static(c + new Vector3(0f, 1.12f, -dC), c + Vector3.up * 1.18f, 38f), 5f, 14f, 9f, c + Vector3.up * 1.2f);
            Say("VOSS", "Give it to me. You won't. You never could.", 2.4f, HeadOf(voss));
            bool shotOff = false;
            float began = Time.unscaledTime;
            StartCoroutine(HoldWhile(() => scAsk != ScAsk.None, () =>
            {
                w = Mathf.Lerp(w, scProgress, 1f - Mathf.Exp(-7f * StoryDt));
                lean = Mathf.Lerp(-0.12f, 0.16f, w);
                if (!shotOff && Time.unscaledTime - began > 5.5f)
                {
                    shotOff = true;
                    var mz = HeroMuzzle;
                    if (InkFx.Instance != null) { InkFx.Instance.Shot(mz, mz + new Vector3(-d * 6f, 5f, 3f)); InkFx.Instance.ImpactFlash(0.05f); }
                    Sound.Play(Sfx.GunshotIndoor, 1f, mz);
                    MayaFlinch(1.4f);
                    if (cam != null) cam.Shake(0.2f, 0.25f);
                    hero.HeldHurt(Mathf.Min(8f, Mathf.Max(0f, hero.Health - 1f)));
                }
                var s = shot();
                s.pos += Sway(0.014f, 0.8f, 13f);
                Cine(s);
            }));
            yield return MashTo("TEAR THE GUN FREE", 15, null, 0.13f, 0.12f, 6f);
            subDue = float.MaxValue;                       // (the elbow doesn't wait for his line)
            // free: an elbow, and he's down; back onto one knee with it
            hrig.R.Off(9f); hrig.L.Off(12f); vrig.R.Off(12f); vrig.L.Off(12f);
            hero.body.Play(Pick(hero.body, "elbow", "palm_strike"), 0.04f);
            voss.PuppetPlay(Pick(voss.body, "hit_chin", "hit_front"), 0.05f);
            Sound.Play(Sfx.PunchHeavy, 1f, voss.Chest);
            Sound.Play(Sfx.Bone, 0.8f, voss.Chest);
            if (cam != null) cam.Shake(0.16f, 0.2f);
            if (TimeController.Instance != null) TimeController.Instance.HitStop(5);
            var v0 = voss.transform.position;
            yield return Cut(0.4f, u => shot(), 0.012f, u => voss.PuppetPose(v0 + X * d * 0.9f * u));
            voss.PuppetPlay(Pick(voss.body, RoofClips.Kneel, "kneel_hand", "kneel_hold"), 0.25f);
            hero.body.Play(Pick(hero.body, RoofClips.KneelAim, "gun_aim"), 0.25f);
            v0 = voss.transform.position;
            float dK = FitDist(1.5f, 0.95f, 38f);
            yield return Cut(0.8f, u => Static(c + new Vector3(d * 0.45f, 0.75f, -dK), c + new Vector3(d * 0.45f, 0.7f, 0f), 38f), 0.008f, u => voss.PuppetPose(v0 + X * d * 0.45f * Mathf.Clamp01(u * 3f)));
            foreach (var o in raceStones) if (o != null) Destroy(o.gameObject);
            raceStones.Clear();
        }

        // ================================================================ THE SHOT

        /// <summary>Where Voss stands for the shot: facing the hero (at most ShotMaxAngle off the edge's normal), the lip
        /// exactly HitLipBack (x his scale) behind him, so vs_shoulder_hit's third step goes over it; and along the edge
        /// so the left hand it ends reaching up with comes down on the pair's grip point (rrLipX). `step`: where that
        /// third step goes over.</summary>
        Vector3 ShotSpot(Vector3 from, out Vector3 face, out Vector3 step)
        {
            float vs = VS;
            var grip = LipPt(RoofClips.HangGripH);
            var w = ClipPt(Vector3.zero, Vector3.right, RoofClips.HitEndWrist, vs);          // (facing +x)
            var S = new Vector3(rrLipX, FortressPlan.RoofY, LipZ + RoofClips.HitLipBack * vs);
            face = Vector3.forward;
            for (int i = 0; i < 5; i++)
            {
                var to = from - S; to.y = 0f;
                if (to.sqrMagnitude < 1e-4f) break;
                float ang = Mathf.Clamp(Vector3.SignedAngle(Vector3.forward, to.normalized, Vector3.up), -ShotMaxAngle, ShotMaxAngle);
                face = Quaternion.AngleAxis(ang, Vector3.up) * Vector3.forward;
                var wr = Quaternion.FromToRotation(Vector3.right, face) * w;                  // the end wrist from his root
                // the edge (z) HitLipBack behind him along his back; along it, the wrist over the grip
                S = new Vector3(grip.x - wr.x, FortressPlan.RoofY, LipZ + face.z * RoofClips.HitLipBack * vs);
            }
            step = S - face * RoofClips.HitLipBack * vs;
            return S;
        }

        RoofGlow roofGlow;

        /// <summary>The storm's pale glow in the rain behind Voss (or `of`), square to this shot: he's black, and so is the sky over the
        /// drop. Gone by itself the frame after the last shot that asks for it.</summary>
        CineCam.Shot Glow(CineCam.Shot s, float behind, float w, float h, Vector3? of = null)
        {
            if (voss == null && of == null) return s;
            var on = of ?? voss.Chest;
            if (roofGlow == null)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(q.GetComponent<Collider>());
                q.name = "RoofGlow";
                var qr = q.GetComponent<Renderer>();
                qr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                qr.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = Radial(128, false), color = new Color(0.42f, 0.45f, 0.52f, 0.78f), renderQueue = 2950 };
                roofGlow = q.AddComponent<RoofGlow>();
            }
            var f = (on - s.pos).normalized;
            var t = roofGlow.transform;
            t.position = on + f * behind;
            t.rotation = Quaternion.LookRotation(f);
            t.localScale = new Vector3(w, h, 1f);
            roofGlow.Asked();
            return s;
        }

        /// <summary>On one knee, aiming; Voss up and back to the broken edge, empty hands; HOLD, RELEASE: his right shoulder.
        /// He spins back, three steps; the third finds nothing past the lip; tipping, his left hand finds its edge.</summary>
        IEnumerator TheShot()
        {
            float vs = VS;
            rrDuck = true;
            Sound.MusicStop(1.2f);
            rrHeart = 0.6f;
            // (the race is run further back along the roof; the shot's marks are by the lip: both moved along on the cut)
            var along = X * (GunX + 0.63f - hero.transform.position.x);
            hero.CinePose(hero.transform.position + along);
            voss.PuppetPose(voss.transform.position + along);
            rrH = hero.transform.position;
            rrLipX = LipX;
            var S = ShotSpot(rrH, out var face, out var L);
            rrLipStep = L;
            LipStones();
            var dir = -face;                                                       // the way the shot drives him
            float back = RoofClips.HitLipBack * vs;
            // (a) over his shoulder, the pistol up: Voss gets up, and backs away to the broken edge, the hands open
            voss.PuppetPlay(Pick(voss.body, "getup", "rise", "getup_face"), 0.3f);
            var v0 = voss.transform.position;
            float upT = Mathf.Min(1.1f, LenOf(voss.body, voss.body.CurrentName, 1.1f));
            bool backing = false;
            System.Func<float, CineCam.Shot> ots = u =>
            {
                var to = voss.transform.position - rrH; to.y = 0f; to.Normalize();
                var side = Vector3.Cross(Vector3.up, to);
                return Glow(Static(rrH - to * 1.05f + side * 0.42f + Vector3.up * 1.0f, voss.Chest + Vector3.up * 0.1f, 40f), 6f, 16f, 9f);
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
                    voss.PuppetPlay(Pick(voss.body, "guard_back", "retreat", "shuffle_back", "katana_retreat", "walk"), 0.2f, Mathf.Max(1f, Vector3.Distance(v0, S) / (span - upT) / 0.7f));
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
                // facing back at the hero as he goes; the last of it onto his mark's facing
                var want = Vector3.Slerp((rrH - voss.transform.position).normalized, face, Mathf.SmoothStep(0f, 1f, (k - 0.7f) / 0.3f));
                TurnTowards(voss, voss.transform.position + want, 360f);
            });
            voss.PuppetPose(S);
            voss.LookAtXZ(S + face);
            voss.PuppetPlay(Pick(voss.body, "idle_loose", "idle"), 0.3f);
            // (b) him: the rain, the open hands
            var vh = HeadBone(voss);
            Say("VOSS", "Go on. I taught you that too.", 2.8f, vh);
            var toH = rrH - S; toH.y = 0f; toH.Normalize();
            var sideH = Vector3.Cross(Vector3.up, toH);
            yield return Cut(2.9f, u => Glow(Static(vh.position + toH * 1.75f + sideH * 0.4f + Vector3.up * 0.02f, vh.position + Vector3.up * 0.12f, 30f), 6f, 16f, 9f), 0.006f,
                u => TurnTowards(hero, S, 90f));
            // (c) HOLD to aim: along the barrel at him; the sight steadies; RELEASE to fire
            ScBegin(ScAsk.Own, "HOLD TO AIM", M("PRESS AND HOLD  ·  LET GO TO FIRE", "HOLD  E  ·  LET GO TO FIRE"));
            rrUi = 4;
            rrSteady = 0f;
            yield return null;
            bool wasHeld = false;                                                  // (a finger down from before isn't his aim: a new press)
            while (true)
            {
                float rdt = StoryDt;
                if (TimeController.Paused) { ScHeld(); wasHeld = false; yield return null; continue; }       // (the pause let go of it: not a shot)
                bool held = ScHeld();
                var gi = GestureInput.Instance; if (gi != null) gi.Flush();
                rrSteady = held ? Mathf.Min(1f, rrSteady + rdt / AimSecs) : Mathf.Max(0f, rrSteady - rdt * 0.7f);
                if (held && Random.value < 0.05f) Haptics.Vibrate();
                if (wasHeld && !held && rrSteady >= AimReady) break;
                if (wasHeld && !held) scHow = M("STEADY IT  ·  HOLD LONGER", "STEADY IT  ·  HOLD  E  LONGER");
                scTitle = rrSteady >= AimReady ? "RELEASE TO FIRE" : "HOLD TO AIM";
                wasHeld = held;
                var sh = VossShoulder;
                var eye = HeroHead();
                var to = sh - eye; to.y = 0f; to.Normalize();
                var sd = Vector3.Cross(Vector3.up, to);
                // beside his head, just ahead of it (behind it, his own head was half the picture, and over Voss); Voss whole
                // under the words, the glow behind him
                var c = Glow(Static(eye + sd * 0.24f + Vector3.up * 0.05f + to * 0.12f, sh + Vector3.up * Mathf.Lerp(0.10f, 0.16f, rrSteady), Mathf.Lerp(34f, 27f, rrSteady)), 6f, 16f, 9f);
                c.pos += Sway(0.02f * (1f - rrSteady) + 0.002f, 1.4f, 7f);
                Cine(c);
                yield return null;
            }
            ScEnd();
            rrUi = 0;
            rrHeart = 0f;
            // the shot (race_fire: it goes off on its frame 1): his right shoulder
            hero.body.Play(Pick(hero.body, RoofClips.Fire, "gun_shoot"), 0.03f);
            var shoulder = VossShoulder;
            if (InkFx.Instance != null) { InkFx.Instance.Shot(HeroMuzzle, shoulder); InkFx.Instance.ImpactFlash(0.07f); InkFx.Instance.Splash(shoulder, dir, 24, voss.InkColor); }
            GunFires(heroGun, true);                                              // the last round: the slide stays back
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
            // (d) side on to the line he goes back along (from the far end, over the rubble, looking back over the drop):
            // spun, back, back, the third step past the lip
            float hitLen = LenOf(voss.body, voss.body.CurrentName, Fr(44));
            var M0 = (S + L) * 0.5f;
            var perp = Vector3.Cross(Vector3.up, dir);
            if (perp.x < 0f) perp = -perp;
            float dH = FitDist(back * 0.5f + 0.8f, 1.05f, 38f);
            float gt = 0f;
            bool eased = false;
            var stand = voss.transform.position;
            while (gt < hitLen && !(hitClip && voss.body.Finished))
            {
                if (SkipNow) break;
                gt += Time.deltaTime;
                if (!eased && gt > 0.28f) { eased = true; SlowTo(0.6f, 0.9f); }
                if (!hitClip) voss.PuppetPose(Vector3.Lerp(stand, L, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(gt / (hitLen * 0.85f)))));
                // (the glow far back: nearer, it cuts a line across the floor)
                var s = Glow(Static(M0 + perp * dH + Vector3.up * 1.0f, M0 + Vector3.up * 0.9f, 38f), 15f, 40f, 17f);
                s.pos += Sway(0.008f, 0.55f, 13f);
                Cine(s);
                yield return null;
            }
            // (e) the stones under his heel give; he goes over, his left hand up: it comes down on the lip's edge. His last
            // frame held, he falls about that hand (it drops straight onto the grip point; the body turns square to the wall
            // round it, the last of his turn), low along the lip
            StartCoroutine(StonesGive(0, 3));
            Sound.Play(Sfx.Debris, 0.8f, L);
            Sound.Play(Sfx.Crate, 0.6f, L, 0.7f);
            var grip = LipPt(RoofClips.HangGripH);
            var hangFace = -LipOut;
            var r0 = voss.transform.position;
            var q0 = voss.transform.rotation;
            var wEnd = hitClip ? ClipPt(voss, RoofClips.HitEndWrist, vs) : voss.Chest + Vector3.up * 0.5f;
            var local = Quaternion.Inverse(q0) * (wEnd - r0);
            var q1 = Quaternion.Euler(0f, Mathf.Atan2(-hangFace.z, hangFace.x) * Mathf.Rad2Deg, 0f);
            float drop = Mathf.Max(0.05f, wEnd.y - grip.y);
            float fallT = Mathf.Sqrt(2f * drop / 9.8f);
            float ft = 0f;
            var lowLip = new Vector3(L.x, FortressPlan.RoofY, LipZ);
            yield return Cut(Mathf.Max(0.75f, fallT / 0.6f + 0.2f), u => Static(lowLip + new Vector3(-1.7f, 0.2f, 0.45f), lowLip + new Vector3(0.2f, 0.05f, -0.1f), 34f), 0.004f, u =>
            {
                ft = Mathf.Min(fallT, ft + Time.deltaTime);
                float k = ft / fallT, e = k * k * (3f - 2f * k);
                var wr = new Vector3(Mathf.Lerp(wEnd.x, grip.x, e), wEnd.y - drop * k * k, Mathf.Lerp(wEnd.z, grip.z, e));
                var q = Quaternion.Slerp(q0, q1, e);
                voss.transform.rotation = q;
                voss.PuppetPose(wr - q * local);
            });
            // (f) the catch: hanging by the left hand from the lip, the shot arm dead; the jolt down the arm
            HangPose(true);
            Sound.Play(Sfx.BodyFall, 0.8f, grip);
            Sound.Play(Sfx.EnemyEffort, 0.9f, grip);
            if (cam != null) cam.Shake(0.16f, 0.25f);
            SlowTo(1f, 0.6f);
            yield return Cut(1.0f, u => HangWide(), 0.006f);
            TimeBack();
        }

        // ================================================================ the broken lip

        Vector3 rrLipStep = new Vector3(LipX - 0.35f, 0f, LipZ);

        /// <summary>The cracked slabs at the broken lip: three where his heel goes over, one under his hand on the edge.
        /// Laid flush (their tops a centimetre over the stone: the clips' feet and fingers rest on the roof's own skin).</summary>
        void LipStones()
        {
            if (lipStones.Count > 0) return;
            var mat = Flat(new Color(0.15f, 0.15f, 0.16f));
            var g = LipPt(RoofClips.HangGripH);
            float[] xs = { rrLipStep.x - 0.28f, rrLipStep.x, rrLipStep.x + 0.28f, g.x };
            float[] zs = { LipZ + 0.16f, LipZ + 0.13f, LipZ + 0.17f, LipZ + 0.11f };
            for (int i = 0; i < xs.Length; i++)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(c.GetComponent<Collider>());
                c.name = "CrackedStone";
                c.transform.localScale = new Vector3(0.26f + 0.03f * (i % 2), 0.06f, 0.24f);
                c.transform.position = new Vector3(xs[i], FortressPlan.RoofY - 0.02f, zs[i]);
                c.transform.rotation = Quaternion.Euler(Random.Range(-1.5f, 1.5f), Random.Range(-10f, 10f), Random.Range(-1.5f, 1.5f));
                c.GetComponent<Renderer>().sharedMaterial = mat;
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

        Vector3 HangRoot => LipPt(RoofClips.HangRootH);
        Vector3 VossGripAt => LipPt(RoofClips.HangGripH);
        Vector3 ContactAt => LipPt(RoofClips.TouchWristH);
        Vector3 HeroLipRoot => LipOrigin;

        // the lip pair's clock: 0 Voss breathing on its first frames (the arm still dead), the hero still; 1 the reach
        // playing (both on one clock, so the hands meet on f30); the hero stops on his empty hand (f68)
        int rrPair;
        float rrPairT, rrPairOff;

        /// <summary>Voss hanging from the lip by his left hand, facing the wall, the shot arm hanging dead (vs_hang_one, held
        /// on its first frames until the choice). `jolt`: he has just caught it.</summary>
        void HangPose(bool jolt)
        {
            voss.Puppet();
            var root = HangRoot;
            voss.PuppetPose(root);
            voss.LookAtXZ(root - LipOut);
            bool pair = voss.body.Has(RoofClips.HangOne);
            if (pair) { voss.body.Play(RoofClips.HangOne, 0f, true, 0f, true); voss.body.Seek(0f); }
            else voss.PuppetPlay(Pick(voss.body, "hang"), 0f);
            var rig = PuppetRig.On(voss.body);
            if (rig != null) { rig.R.Off(30f); rig.L.Off(30f); rig.nod = 0f; rig.turn = 0f; }
            if (lipStones.Count > 3 && lipStones[3] != null)
            {
                lipStones[3].gameObject.SetActive(true);
                var g = VossGripAt;
                lipStones[3].position = new Vector3(g.x, FortressPlan.RoofY - 0.026f, LipZ + 0.11f);
            }
            rrHanging = true;
            rrPair = 0;
            rrPairT = 0f;
            StartCoroutine(PairClock());
            if (jolt) StartCoroutine(Jolt(root));
        }

        IEnumerator PairClock()
        {
            float idleT = 0f;
            while (rrHanging && voss != null && voss.gameObject.activeInHierarchy)
            {
                float dt = Time.deltaTime;
                float vT, hT;
                if (rrPair == 0)
                {
                    idleT += dt * 0.3f;
                    vT = Mathf.PingPong(idleT, Fr(RoofClips.ArmStirs - 2));
                    hT = 0f;
                    rrPairOff = vT;
                }
                else
                {
                    rrPairT += dt * 0.75f;                                          // touch at 1.33 s, the slip at 2.67 s
                    float k = Mathf.Clamp01(rrPairT / 0.25f);
                    vT = Mathf.Min(rrPairT + rrPairOff * (1f - k * k * (3f - 2f * k)), Fr(RoofClips.PairLen));
                    hT = Mathf.Min(rrPairT, Fr(RoofClips.HeroEmpty));
                }
                if (voss.body.CurrentName == RoofClips.HangOne) voss.body.Seek(vT);
                if (hero.body.CurrentName == RoofClips.EdgeReach) hero.body.Seek(hT);
                yield return null;
            }
        }

        IEnumerator Jolt(Vector3 root)
        {
            var from = root + Vector3.up * 0.06f;
            for (float t = 0f; t < 0.1f && voss != null; t += Time.deltaTime)
            {
                float u = t / 0.1f;
                voss.PuppetPose(Vector3.Lerp(from, root + Vector3.down * 0.03f, u * u));
                yield return null;
            }
            for (float t = 0f; t < 0.25f && voss != null; t += Time.deltaTime)
            {
                voss.PuppetPose(root + Vector3.down * 0.03f * (1f - t / 0.25f));       // the arm takes him, a small bounce
                yield return null;
            }
            if (voss != null) voss.PuppetPose(root);
        }

        /// <summary>Him hanging, seen along the wall from outside the lip, low: head to foot, the drop under him.</summary>
        CineCam.Shot HangWide()
        {
            float vs = VS;
            var r = HangRoot;
            var look = new Vector3(r.x, FortressPlan.RoofY - 0.78f * vs, LipZ - 0.25f);
            float d = FitDist(0.6f, 1.0f * vs, 40f);
            var from = new Vector3(-0.88f, -0.05f, -0.48f).normalized;
            return Glow(Static(look + from * d, look, 40f), 6f, 20f, 12f);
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
                rrH = Roof(GunX + 0.6f, GunZ);
                rrLipX = LipX;
                hero.CinePose(rrH);
                HeroTakesGun();
                hero.body.Play(Pick(hero.body, RoofClips.KneelAim, "gun_aim"), 0f);
                LipStones();
                HangPose(false);
                hero.LookAtXZ(LipPt(RoofClips.HangGripH));
            }
            Sound.Music("storm", 0.45f, true, 2f);
            // F1 him, hanging by one hand in the rain: along the wall
            yield return Cut(2.2f, u => HangWide(), 0.008f);
            // F2 the pistol slips out of the hero's fingers onto the stone (hero_edge_reach wants his right hand empty)
            var gp = Stone(rrH + hero.transform.right * 0.8f + Vector3.back * 0.3f);       // clear of his foot (it fell under it, unseen)
            hero.CineArm(FightStyle.Fists);
            FloorGunAt(gp + Vector3.up * 0.5f, Random.Range(0f, 360f));
            { var fp = floorGun.GetComponentInChildren<VossPistol>(true); if (fp != null) fp.Locked = true; }      // empty: as he fired it
            floorGunSpin = 0f;
            bool clank = false;
            yield return Cut(1.1f, u => Static(gp + new Vector3(-0.3f, 0.16f, -0.55f), gp + Vector3.up * 0.06f, 30f), 0.003f, u =>
            {
                if (floorGun == null) return;
                float k = Mathf.Clamp01(u / 0.28f);
                floorGun.position = gp + Vector3.up * 0.5f * (1f - k * k);
                if (!clank && k >= 1f) { clank = true; Sound.Play(Sfx.MetalClang, 0.6f, gp, 1.25f); WaterUp(gp, 4); }
            });
            // F3 flat on his front at the lip, his head over it, looking down at him: the two of them (the pair, on one clock)
            hero.CinePose(HeroLipRoot);
            hero.LookAtXZ(HeroLipRoot + LipOut);
            bool pairH = hero.body.Has(RoofClips.EdgeReach);
            if (pairH) { hero.body.Play(RoofClips.EdgeReach, 0f, true, 0f, true); hero.body.Seek(0f); }
            else hero.body.Play(Pick(hero.body, "prone"), 0f);
            var hrig = PuppetRig.On(hero.body);
            if (hrig != null) { hrig.R.Off(30f); hrig.L.Off(30f); }
            var vh = HeadBone(voss);
            var mid = (LipOrigin + HangRoot) * 0.5f;
            // (all of these from Voss's right, where his free arm comes up to the hero's hand: from his left, his own head was
            // over it, and filled the close shots)
            var midP = new Vector3(mid.x, FortressPlan.RoofY - 0.6f, LipZ + 0.3f);
            var fromR = new Vector3(0.78f, 0.22f, -0.58f).normalized;
            System.Func<float, CineCam.Shot> two = u => Glow(Static(midP + fromR * FitDist(1.25f, 1.15f, 40f) * Mathf.Lerp(1.05f, 1f, u), midP, 40f), 6f, 20f, 12f);
            // the choice: the two of them to the right, clear of its buttons
            System.Func<float, CineCam.Shot> choice = u => Glow(Static(midP + fromR * 3.5f, midP - new Vector3(0.58f, 0f, 0.78f).normalized * 2.3f, 40f), 6f, 20f, 12f);
            System.Func<float, CineCam.Shot> under = u =>
            {
                var at = vh.position + new Vector3(0.12f, 0.32f, 0.1f);
                return Glow(Static(at + new Vector3(0.8f, -0.5f, -0.75f).normalized * Mathf.Lerp(1.75f, 1.65f, u), at, 36f), 6f, 18f, 11f);
            };
            Strike(0.9f, 0.4f);
            Say("VOSS", "We're the same, you and me. You know we are.", 3.2f, vh);
            yield return Cut(3.2f, two, 0.008f);
            // F4 from under him: his face turned up, the hero over the edge against the storm
            Say("VOSS", "Give me your hand, son.", 2.4f, vh);
            yield return Cut(2.6f, under, 0.008f);
            StartCoroutine(HoldWhile(() => scAsk != ScAsk.None, () => Cine(choice(1f))));
            yield return ChooseFrom("GIVE HIM YOUR HAND", "REFUSE");
            reached = chosen == 0;
            var contact = ContactAt;
            if (reached)
            {
                // R1 side on, close: his hand down to him; Voss's dead arm comes up, shaking; their hands touch (f30)
                rrPair = 1;
                bool touched = false, slid = false;
                Say("YOU", "Take it.", 1.4f);
                yield return Cut(2.0f, u => Glow(Static(contact + Vector3.up * 0.02f + new Vector3(0.75f, -0.3f, -0.85f).normalized * 1.6f, contact + Vector3.up * 0.02f, 34f), 5f, 16f, 10f), 0.004f, u =>
                {
                    if (!touched && rrPairT >= Fr(RoofClips.Touch)) { touched = true; Sound.Play(Sfx.Cloth, 0.7f, contact); Sound.Play(Sfx.Heartbeat, 0.9f); }
                });
                // R2 the hands held; then the grip slides apart (f60): the shot shoulder can't close it
                Say("VOSS", "...Good boy.", 1.8f, vh);
                yield return Cut(2.0f, u => Glow(Static(contact + new Vector3(-0.06f, 0.02f, 0f) + new Vector3(0.7f, -0.42f, -0.9f).normalized * 1.3f, contact + new Vector3(-0.06f, 0.02f, 0f), 32f), 5f, 16f, 10f), 0.003f, u =>
                {
                    if (!touched && rrPairT >= Fr(RoofClips.Touch)) { touched = true; Sound.Play(Sfx.Cloth, 0.7f, contact); }
                    if (!slid && rrPairT >= Fr(RoofClips.Slip)) { slid = true; Sound.Play(Sfx.Cloth, 0.5f, contact, 1.3f); }
                });
            }
            else
            {
                // (no reach: the pair stays on its first frames, the hands never near)
                Say("YOU", "No. We're not.", 1.8f);
                yield return Cut(2.0f, u => Glow(Static(HeroHead() + new Vector3(0.8f, -0.42f, -0.8f).normalized * Mathf.Lerp(1.45f, 1.35f, u), HeroHead(), 34f), 6f, 18f, 11f), 0.008f);
                Say("YOU", "I came home.", 2.4f);
                yield return Cut(2.6f, under, 0.008f);
            }
            // F5 the lightning finds the broken parapet; the stone under his hand gives
            var g0 = VossGripAt;
            // (from his left, along the lip: from the other side the hero's head was over the hand)
            System.Func<CineCam.Shot> gripShot = () => Glow(Static(g0 + Vector3.down * 0.03f + new Vector3(-1f, 0.22f, -0.45f).normalized * 0.95f, g0 + Vector3.down * 0.03f, 32f), 5f, 16f, 10f);
            Lightning(1f, 1f, 0f);
            if (LightningSwap.Instance != null) LightningSwap.Instance.Bolt(g0 + new Vector3(2f, 40f, -4f), g0 + Vector3.up * 0.2f, 0.9f);
            nextStrike = Time.unscaledTime + 5f;
            Sound.Play(Sfx.Boom, 1f, g0);
            if (cam != null) cam.Shake(0.3f, 0.5f);
            if (InkFx.Instance != null) InkFx.Instance.Splash(g0, Vector3.up, 26, new Color(0.85f, 0.85f, 0.85f));
            Sound.Play(Sfx.Debris, 0.9f, g0);
            StartCoroutine(StonesGive(3, 4));
            yield return Cut(0.9f, u => gripShot(), 0.01f);
            // (the reach: on until his arm has dropped and the hang is back on its first frame, where vs_let_go starts)
            for (float w = 0f; reached && rrPairT < Fr(RoofClips.PairLen) && w < 3f; w += StoryDt) { Cine(gripShot()); yield return null; }
            // F6 straight down from the lip: (his empty hand in the foreground) and him dropping away into the storm. The
            // clip falls by itself (from f6) for its 40 frames; then the root goes on from its last speed
            rrHanging = false;
            bool letClip = voss.body.Has(RoofClips.LetGo);
            if (letClip) voss.body.Play(RoofClips.LetGo, reached ? 0f : 0.1f, true, 1f, reached);
            else voss.PuppetPlay(Pick(voss.body, "hang_fall", "hit_launch"), 0.06f);
            Sound.Play(Sfx.Wind, 0.6f);
            SlowTo(0.5f, 0.3f);
            var r0 = voss.transform.position;
            var topCam = new Vector3(r0.x - 0.23f, FortressPlan.RoofY + 0.62f, LipZ - 0.55f);       // (clear of the hero's head)
            var hips = voss.body.Bone("hips");
            var v = ClipPt(Vector3.zero, voss.transform.right, RoofClips.LetGoEndVel, vs);
            bool l1 = false, l2 = false, free = false;
            float ft = 0f, rel = letClip ? Fr(RoofClips.LetGoRelease) : 0.05f, len = Fr(RoofClips.LetGoLen);
            var rf = r0;
            for (float t = 0f; t < 3.2f; )
            {
                if (SkipNow) t = 3.2f;
                t += StoryDt;
                float dt = Time.deltaTime;
                ft += dt;
                if (letClip)
                {
                    // the clip's own fall to its last frame; then on in code from its speed there
                    if (!free && voss.body.Time >= len - 0.001f) { free = true; rf = voss.transform.position; }
                    if (free) { v += Vector3.down * 9.8f * dt; rf += v * dt; voss.PuppetPose(rf); }
                }
                else
                {
                    float fall = Mathf.Max(0f, ft - rel);
                    voss.PuppetPose(r0 + new Vector3(0f, -4.9f * fall * fall, -0.55f * fall));
                }
                if (!l1 && t > 1.1f) { l1 = true; Lightning(0.8f, 0.8f, 0.4f); }
                if (!l2 && t > 2.4f) { l2 = true; Lightning(0.6f, 0.7f, 0.9f); }
                var s = new CineCam.Shot(topCam, topCam + Vector3.down * 10f, 52f) { up = Vector3.forward };
                s.pos += Sway(0.004f, 0.5f, 13f);
                Cine(s);
                // (the shot ends before the ground under the lip comes up to meet him)
                if (hips != null && hips.position.y < FortressPlan.Up + 2.2f) break;
                yield return null;
            }
            voss.gameObject.SetActive(false);
            TimeBack();
            // F7 on him, flat at the lip in the rain, the arm still out over the edge; drawn back away from it
            yield return Cut(2.6f, u => CineCam.DronePullAway(hero.transform.position + new Vector3(0f, 0.3f, 0.4f), u, 2.0f, 7f, 0.8f, 5f, 40f), 0.02f);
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
            // GO: the strike itself, white over everything, dying away
            float go = now - rrGoAt;
            if (go < 0.75f)
            {
                float a = Mathf.Pow(1f - Mathf.Clamp01(go / 0.6f), 1.6f);
                Fill(new Rect(0, 0, w, h), new Color(0.96f, 0.98f, 1f, a));
                int bs = big.fontSize;
                big.fontSize = 88;
                big.normal.textColor = new Color(red.r, red.g, red.b, 1f - Mathf.Clamp01((go - 0.45f) / 0.3f));
                GUI.Label(new Rect(0, h * 0.4f, w, 110), Spaced("GO"), big);
                big.fontSize = bs;
            }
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
                if (WorldToGui(rrRingAt != null ? rrRingAt() : gunAt + Vector3.up * 0.05f, out var c))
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

    /// <summary>Shown only while a shot asks for it, every frame.</summary>
    public class RoofGlow : MonoBehaviour
    {
        int asked;
        Renderer rend;
        public void Asked()
        {
            asked = Time.frameCount;
            if (rend == null) rend = GetComponent<Renderer>();
            rend.enabled = true;
        }
        void LateUpdate() { if (rend != null && Time.frameCount > asked + 1) rend.enabled = false; }
    }
}
