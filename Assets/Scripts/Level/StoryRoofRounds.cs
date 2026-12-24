using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>The one-on-one with Voss, in three rounds, each played its own way (then the gun: StoryRoofRace.cs).
    ///   I   THE TEACHER  swords. He learns you: the same cut twice running and he meets it and answers. He calls his cuts
    ///                    aloud, truly at first; then he lies. The red line never does. (And the blade-lock, the Kata of Three.)
    ///   II  THE STORM    the katana thrown away (SWIPE), his wrist caught as he cuts (TAP on the ring), the blade twisted out
    ///                    of his hand (SWIPE). Then the lamps go: his eyes, the taps of his cane before he comes, and the
    ///                    lightning. He circles you in it. (Never blind: the dark is a veil, and lifts at every strike.)
    ///   III THE EDGE     bare hands. A clean blow drives him back along the roof, his drive you. Once, he swings the cane at
    ///                    your head from the side: Maya calls it, SWIPE DOWN. At the broken edge he turns you: your heels are
    ///                    over it. TAP to stay on, SWIPE to turn him.
    /// Dying starts the round again, not the fight (RoofRound).</summary>
    public partial class StoryIntro
    {
        /// <summary>The round a retry starts from.</summary>
        public static int RoofRound = 1;
        const float StormFrom = 0.64f, StormTo = 0.49f, EdgeTo = 0.37f;      // his health: II begins, II ends, III ends
        const float StormSecs = 55f, EdgeX0 = 153.6f, EdgeX1 = 160.7f;

        // ================================================================ I. what he reads, what he calls

        int calledCuts, calledLies;
        bool lastCallLied, liedSaid;
        float readSaidAt = -99f;
        int readsSaid;

        void RoundsReset()
        {
            calledCuts = calledLies = 0;
            lastCallLied = liedSaid = false;
            readSaidAt = -99f;
            readsSaid = 0;
            darkOn = false;
            edgeOn = edgeWarned = edgeBusy = false;
            if (voss == null) return;
            voss.WindupMul = 1f;
            voss.OnWindup = VossWindsUp;
            voss.OnReadsCut = VossReads;
        }

        void VossReads()
        {
            MayaFlinch(0.6f);
            if (Voice.Speaking || Time.unscaledTime - readSaidAt < 7f) return;      // (never over his own line: the next time, then)
            readSaidAt = Time.unscaledTime;
            Say("VOSS", readsSaid++ == 0 ? "You showed me that one already." : "Again? I know that cut. I taught it.", 1.9f, HeadOf(voss));
            nextTaunt = Mathf.Max(nextTaunt, Time.unscaledTime + 6f);
        }

        /// <summary>He begins an attack: in round one he names the cut (or another); in the dark, two taps of the cane.</summary>
        void VossWindsUp()
        {
            if (voss == null || vossStage != 1) return;
            if (darkOn) { StartCoroutine(DarkTaps()); return; }
            if (!voss.KatanaBoss || kataStarted) return;
            if (Voice.Speaking) { lastCallLied = false; return; }          // in the middle of a line: he cuts without calling it (the red line still tells)
            string cut = voss.KatanaCutName;
            string truth = cut == "yoko" ? "Side." : cut == "gyaku" ? "Low." : cut == "tsuki" ? "Straight." : "High.";
            calledCuts++;
            bool lie = calledCuts > 3 && (calledCuts == 4 || Random.value < 0.45f);
            string word = truth;
            if (lie) { var o = new List<string> { "High.", "Low.", "Side." }; o.Remove(truth); word = o[Random.Range(0, o.Count)]; calledLies++; }
            lastCallLied = lie;
            Say("VOSS", word, 0.8f, HeadOf(voss));
            nextTaunt = Mathf.Max(nextTaunt, Time.unscaledTime + 3f);
        }

        /// <summary>A cut of his met though he'd called another: he's pleased, the once.</summary>
        void RoundsParry()
        {
            if (!lastCallLied || liedSaid || voss == null || !voss.KatanaBoss || kataStarted) return;
            liedSaid = true;
            Say("VOSS", "...Good. Watch the blade. Never the man.", 2.4f, HeadOf(voss));
            nextTaunt = Mathf.Max(nextTaunt, Time.unscaledTime + 7f);
        }

        // ================================================================ II. THE STORM

        System.Func<Vector3> rrRingAt;                    // where the closing ring is drawn (null: on the gun)

        IEnumerator StormRound()
        {
            RoofRound = 2;
            hero.HealBy(hero.maxHealth * 0.35f);
            ShowStreetBanner("II  ·  THE STORM");
            yield return NotYours();
            yield return CatchTheWrist();
            DarkBegins();
        }

        /// <summary>He cuts at a man with empty hands. The ring closes on his wrist: TAP. Missed, the cut lands (never the last of
        /// him), and he cuts again, slower, until the player catches it (from the fourth on, a tap a little early does it too:
        /// nobody is stuck here, and nothing is caught without a tap). Then SWIPE: the blade twisted out.</summary>
        IEnumerator CatchTheWrist()
        {
            hero.CinePuppet();
            voss.Puppet();
            barsPx = 92f;
            const float gap = 0.62f;                       // the wrist holds' own (HeroContact.VictimGap)
            float cx = Mathf.Clamp((hero.transform.position.x + voss.transform.position.x) * 0.5f, FortressPlan.RoofX0 + 12f, 157f);
            var hAt = Roof(cx - gap * 0.5f);
            var vHold = Roof(cx + gap * 0.5f);
            var vCut = hAt + X * 1.45f;
            hero.CinePose(hAt); hero.SetFacingNow(1);
            voss.SetFacingNow(-1);
            hero.body.Play(Pick(hero.body, "guard_up", "idle"), 0.1f);
            var hand = voss.body.Bone("hand.R");
            System.Func<Vector3> wrist = () => hand != null ? hand.position : voss.Chest + Vector3.up * 0.4f;
            float d = FitDist(1.25f, 1.05f, 34f);
            System.Func<float, CineCam.Shot> side = u => Static(new Vector3(cx + 0.35f, FortressPlan.RoofY + 1.15f, -d * Mathf.Lerp(1.06f, 1f, u)), new Vector3(cx + 0.35f, FortressPlan.RoofY + 1.02f, 0f), 34f);
            Say("VOSS", "Then die with empty hands.", 1.7f, HeadOf(voss));
            voss.PuppetPose(vCut);
            voss.PuppetPlay(Pick(voss.body, "katana_guard", "idle"), 0.1f);
            yield return Cut(1.1f, side, 0.008f);
            bool caught = false;
            for (int go = 0; !caught; go++)
            {
                float secs = 1.15f + 0.2f * Mathf.Min(go, 4), open = go < 3 ? 0.68f : 0.45f;
                voss.PuppetPose(vCut);
                voss.PuppetPlay(Pick(voss.body, "k_windup_high", "katana_guard"), 0.12f, 0.5f / secs);
                Sound.Play(Sfx.SwordSwing, 0.4f, voss.Chest, 1.5f);
                Sound.Play(Sfx.SlowmoIn, 0.5f);
                ScBegin(ScAsk.Own, "CATCH HIS WRIST", M("TAP AS THE RING CLOSES", "E  AS THE RING CLOSES"));
                rrUi = 3;
                rrRingAt = wrist;
                rrRingU = 0f;
                rrRingHit = false;
                bool tapped = false, cutting = false;
                yield return null;
                for (float t = 0f; t < secs * 1.12f && !tapped; )
                {
                    t += StoryDt;
                    rrRingU = t / secs;
                    if (!cutting && rrRingU > 0.62f)
                    {
                        // the cut itself, slowed: it's on its way down as the ring meets his wrist
                        cutting = true;
                        voss.body.Play(Pick(voss.body, "kesa", "k_windup_high"), 0.06f, true, 0.36f / secs);
                    }
                    if (cutting) voss.PuppetPose(Vector3.Lerp(vCut, vHold + X * 0.35f, Mathf.InverseLerp(0.62f, 1.05f, rrRingU)));
                    if (TapNow() && t > 0.25f) { tapped = true; caught = rrRingU >= open; }
                    var s = side(1f);
                    s.pos += Sway(0.006f, 0.6f, 11f);
                    Cine(s);
                    yield return null;
                }
                rrRingHit = caught;
                rrRingDoneAt = Time.unscaledTime;
                ScEnd();
                rrUi = 0;
                if (caught) break;
                // the cut goes through
                Sound.Play(Sfx.SwordHit, 1f, hero.Chest);
                hero.body.Play(Pick(hero.body, "hit_chin", "hit_front"), 0.03f);
                voss.body.Play(Pick(voss.body, "kesa", "idle"), 0.03f); voss.body.Seek(0.24f);
                if (InkFx.Instance != null) InkFx.Instance.ImpactFlash(0.04f);
                if (cam != null) cam.Shake(0.12f, 0.2f);
                MayaFlinch(1f);
                hero.HeldHurt(Mathf.Min(9f, Mathf.Max(0f, hero.Health - 1f)));
                Say("VOSS", tapped ? "Too soon. Wait for it." : "Too late.", 1.3f, HeadOf(voss));
                yield return Cut(1.0f, side, 0.01f);
                hero.body.Play(Pick(hero.body, "guard_up", "idle"), 0.15f);
            }
            // caught: time stops on it
            voss.PuppetPose(vHold);
            hero.body.Play(Pick(hero.body, "arm_catch", "clinch_enter", "idle"), 0.03f);
            voss.PuppetPlay(Pick(voss.body, "arm_catch_v", "clinch_enter_v", "idle"), 0.03f);
            Sound.Play(Sfx.PunchLight, 1f, wrist());
            Sound.Play(Sfx.Cloth, 0.8f, wrist());
            Haptics.Vibrate();
            if (TimeController.Instance != null) TimeController.Instance.HitStop(6);
            SlowTo(0.45f, 0.1f);
            Strike(0.95f, 0.5f);
            yield return Cut(0.55f, side, 0.006f);
            hero.body.Play(Pick(hero.body, "arm_hold", "clinch_strain", "idle"), 0.08f);
            voss.PuppetPlay(Pick(voss.body, "arm_hold_v", "clinch_strain_v", "idle"), 0.08f);
            TimeBack();
            System.Func<CineCam.Shot> close = () => Static(wrist() + new Vector3(-0.55f, 0.18f, -1.35f), Vector3.Lerp(wrist(), hero.Chest, 0.35f), 36f);
            StartCoroutine(HoldWhile(() => scAsk != ScAsk.None, () => Cine(close())));
            yield return SwipeTo("TWIST THE BLADE AWAY", 0, 0f, null, M("SWIPE", "ANY ARROW"));
            // the twist: his fingers open, and it rings away over the stones
            hero.body.Play(Pick(hero.body, "arm_break", "elbow"), 0.04f);
            voss.PuppetPlay(Pick(voss.body, "arm_break_v", "hit_front"), 0.04f);
            Sound.Play(Sfx.Bone, 1f, wrist());
            Sound.Play(Sfx.SwordClash, 1f, wrist(), 0.7f);
            var at = wrist();
            voss.ShowCaneBlade(false);
            voss.KatanaBoss = false;
            StartCoroutine(BladeRingsAway(at));
            if (cam != null) cam.Shake(0.14f, 0.2f);
            if (TimeController.Instance != null) TimeController.Instance.HitStop(4);
            voss.HeldDamage(Mathf.Max(0f, voss.Health - voss.maxHealth * StormFrom));
            yield return Cut(1.1f, side, 0.01f);
            // apart: he shoves himself off, and looks at his empty hand
            hero.body.Play(Pick(hero.body, "shove", "push"), 0.05f);
            voss.PuppetPlay(Pick(voss.body, "stumble_back", "shoved_v", "idle"), 0.05f);
            Sound.Play(Sfx.WhooshBig, 0.6f, voss.Chest);
            yield return Cut(0.8f, side, 0.01f, u => voss.PuppetPose(vHold + X * (1.7f * (1f - (1f - u) * (1f - u)))));
            rrRingAt = null;
            kataDone = true;
        }

        /// <summary>The cane's blade, out of his hand: up, over, down on the stones and skidding.</summary>
        IEnumerator BladeRingsAway(Vector3 at)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(b.GetComponent<Collider>());
            b.name = "CaneBladeLoose";
            b.transform.localScale = new Vector3(0.018f, 0.03f, 0.8f);
            b.GetComponent<Renderer>().sharedMaterial = Flat(new Color(0.78f, 0.79f, 0.82f));
            var p = at; var v = new Vector3(-1.6f, 3.6f, 2.2f);
            float floor = FortressPlan.RoofY + 0.02f, spin = 900f;
            int rings = 0;
            for (float t = 0f; t < 2.6f && b != null; t += Time.deltaTime)
            {
                v += Vector3.down * 9.8f * Time.deltaTime;
                p += v * Time.deltaTime;
                if (p.y < floor)
                {
                    p.y = floor;
                    if (rings < 3) Sound.Play(Sfx.MetalClang, 0.8f - 0.25f * rings, p, 1.2f + 0.15f * rings);
                    rings++;
                    v = new Vector3(v.x * 0.6f, rings < 3 ? -v.y * 0.3f : 0f, v.z * 0.6f);
                    spin *= 0.45f;
                    b.transform.rotation = Quaternion.Euler(0f, b.transform.eulerAngles.y, 90f);
                    WaterUp(p, 5);
                }
                b.transform.position = p;
                b.transform.Rotate(rings == 0 ? new Vector3(1f, 0.4f, 0f) : Vector3.up, spin * Time.deltaTime, Space.World);
                yield return null;
            }
        }

        // ---------------------------------------------------------------- the dark

        bool darkOn, darkCircling;
        float darkK, darkFrom, darkLitUntil, darkNext, darkCircleAt;
        int darkCircles;
        RoofVeil veil;

        void DarkBegins()
        {
            CineOff();
            barsPx = 0f;
            voss.PuppetRelease();
            voss.Passive = false;
            hero.CineRelease();
            hero.runSpeed = runSpeed;
            darkOn = true;
            darkCircling = false;
            darkCircles = 0;
            darkFrom = Time.unscaledTime;
            darkNext = Time.unscaledTime + 2.2f;
            darkCircleAt = Time.unscaledTime + 9f;
            voss.WindupMul = 1.55f;
            Sound.Play(Sfx.Static, 0.5f, null, 0.7f);
            Say("VOSS", "The lamps are gone. Can you still find me?", 2.8f, HeadOf(voss));
            nextTaunt = Time.unscaledTime + 12f;
        }

        void UpdateDark()
        {
            float now = Time.unscaledTime;
            bool lit = now < darkLitUntil || !darkOn || hero.IsDead || TimeController.Instance != null && TimeController.Instance.InSlowMo;
            darkK = Mathf.MoveTowards(darkK, lit ? 0f : 1f, StoryDt * (lit ? 9f : 1.6f));
            if (darkK > 0.001f || darkOn)
            {
                if (veil == null) veil = RoofVeil.Make();
                veil.Set(darkK, voss, hero);
            }
            if (!darkOn) return;
            if (now >= darkNext)
            {
                Strike(0.95f, Random.Range(0.15f, 0.5f));
                LightningSwap.Strike(0.9f);
                darkLitUntil = now + 0.95f;
                darkNext = now + Random.Range(2.6f, 3.6f);
                nextStrike = now + 60f;                                        // this round's strikes are its own
            }
        }

        /// <summary>Two taps of the cane, a ripple in the water at its foot: he's coming.</summary>
        IEnumerator DarkTaps()
        {
            for (int i = 0; i < 2; i++)
            {
                if (voss == null || !darkOn) yield break;
                var foot = voss.transform.position + voss.transform.right * 0.3f;
                Sound.Play(Sfx.Latch, 1f, foot, 1.35f);
                WaterUp(foot, 7);
                StartCoroutine(Ripple(foot));
                Haptics.Vibrate();
                yield return new WaitForSeconds(0.22f);
            }
        }

        IEnumerator Ripple(Vector3 at)
        {
            var r = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(r.GetComponent<Collider>());
            r.name = "CaneRipple";
            r.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            r.transform.position = Stone(at) + Vector3.up * 0.02f;
            var m = new Material(Shader.Find("Sprites/Default")) { mainTexture = RingTex(), renderQueue = 3100 };
            r.GetComponent<Renderer>().sharedMaterial = m;
            for (float t = 0f; t < 0.6f; t += StoryDt)
            {
                float u = t / 0.6f;
                r.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 2.2f, u);
                m.color = new Color(0.9f, 0.94f, 1f, 0.85f * (1f - u));
                yield return null;
            }
            Destroy(r);
            Destroy(m);
        }

        static Texture2D ringTex;
        static Texture2D RingTex()
        {
            if (ringTex != null) return ringTex;
            const int n = 96;
            ringTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f).magnitude;
                    float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.86f) / 0.1f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(255 * a * a));
                }
            ringTex.SetPixels32(px);
            ringTex.Apply();
            return ringTex;
        }

        /// <summary>In the dark he walks round behind the hero, his eyes going past, and is on the other side.</summary>
        IEnumerator DarkCircle()
        {
            darkCircling = true;
            darkCircles++;
            var a = voss.transform.position;
            float hx = hero.transform.position.x;
            float side = Mathf.Sign(a.x - hx);
            float to = Mathf.Clamp(hx - side * 3.0f, voss.arenaMinX + 0.6f, voss.arenaMaxX - 0.6f);
            if (Mathf.Abs(to - hx) < 1.6f) { darkCircling = false; darkCircleAt = Time.unscaledTime + 5f; yield break; }
            voss.Puppet();
            if (darkCircles == 1) Say("VOSS", "Over here.", 1.2f, HeadOf(voss));
            voss.PuppetPlay(Pick(voss.body, "sneak", "walk"), 0.15f, 1.5f);
            float secs = Mathf.Abs(to - a.x) / 2.9f;
            darkNext = Mathf.Max(darkNext, Time.unscaledTime + secs * 0.8f);
            for (float t = 0f; t < secs && darkOn && !hero.IsDead; t += Time.deltaTime)
            {
                float u = t / secs;
                var p = new Vector3(Mathf.Lerp(a.x, to, u), a.y, 1.5f * Mathf.Sin(u * Mathf.PI));
                var step = p - voss.transform.position;
                voss.PuppetPose(p);
                if (step.sqrMagnitude > 1e-6f) voss.LookAtXZ(p + Vector3.Lerp(step.normalized, (hero.transform.position - p).normalized, 0.45f));
                yield return null;
            }
            voss.PuppetPose(new Vector3(voss.transform.position.x, a.y, 0f));
            voss.FaceTowards(hero.transform.position.x);
            voss.PuppetPlay("idle", 0.15f);
            voss.PuppetRelease();
            voss.Passive = false;
            darkCircleAt = Time.unscaledTime + Random.Range(9f, 13f);
            darkCircling = false;
        }

        // ================================================================ III. THE EDGE

        bool edgeOn, edgeWarned, edgeBusy;
        float edgeAt, edgeVossHp, edgeHeroHp, edgePushV, edgePushH;

        IEnumerator EdgeRound(bool cut)
        {
            edgeBusy = true;
            RoofRound = 3;
            darkOn = false;
            voss.WindupMul = 1f;
            hero.HealBy(hero.maxHealth * 0.35f);
            hero.CinePuppet();
            voss.Puppet();
            barsPx = 92f;
            Strike(1f, 0.3f);
            hero.CinePose(Roof(EdgeX0)); hero.SetFacingNow(1);
            voss.PuppetPose(Roof(EdgeX0 + 2.1f)); voss.SetFacingNow(-1);
            hero.body.Play(Pick(hero.body, "guard_up", "idle"), 0.1f);
            voss.PuppetPlay(Pick(voss.body, "guard_up", "idle"), 0.1f);
            ShowStreetBanner("III  ·  THE EDGE");
            // past the two of them to the broken end, the storm beyond it: where this goes
            Say("VOSS", "No blades. No light. Nowhere left behind me.", 2.8f, HeadOf(voss));
            yield return Cut(3.0f, u => Glow(Static(Roof(EdgeX0 - Mathf.Lerp(2.6f, 1.9f, CineCam.Ease(u)), -1.9f) + Vector3.up * 1.35f, Roof(EdgeX0 + 4.5f, 0.2f) + Vector3.up * 0.9f, 42f), 9f, 22f, 12f), 0.012f);
            CineOff();
            barsPx = 0f;
            SetArena(148f, EdgeX1 + 0.6f);
            if (cam != null) cam.SetBounds(FortressPlan.RoofX0 - 4f, FortressPlan.EdgeX + 8f);
            voss.PuppetRelease();
            voss.Passive = false;
            hero.CineRelease();
            hero.runSpeed = runSpeed;
            edgeAt = Time.unscaledTime;
            edgeVossHp = voss.Health;
            edgeHeroHp = hero.Health;
            edgePushV = edgePushH = 0f;
            nextTaunt = Time.unscaledTime + 9f;
            nextStrike = Time.unscaledTime + 6f;
            edgeOn = true;
            edgeBusy = false;
        }

        /// <summary>Every frame of round three: blows move the fight along the roof.</summary>
        void UpdateEdge(bool free)
        {
            float dt = Time.deltaTime;
            float vd = edgeVossHp - voss.Health, hd = edgeHeroHp - hero.Health;
            edgeVossHp = voss.Health; edgeHeroHp = hero.Health;
            if (vd > 0.5f) { edgePushV += Mathf.Clamp(0.32f + vd * 0.022f, 0.35f, 1.1f); WaterUp(voss.transform.position, 6); }
            if (hd > 0.5f) edgePushH += Mathf.Clamp(0.3f + hd * 0.03f, 0.3f, 0.9f);
            if (!edgeBusy)
            {
                edgePushV = Shoved(voss, 1f, edgePushV, dt);
                edgePushH = Shoved(hero, -1f, edgePushH, dt);
            }
            if (!free || edgeBusy) return;
            float vx = voss.transform.position.x;
            bool near = Mathf.Abs(vx - hero.transform.position.x) < 3.4f && hero.Grounded;
            // once, on the way: the cane, from the side
            if (!edgeWarned && near && (Time.unscaledTime - edgeAt > 11f || vx > (EdgeX0 + EdgeX1) * 0.5f + 0.4f)) { edgeWarned = true; StartCoroutine(MayaCalls()); return; }
            if (edgeWarned && (vx >= EdgeX1 - 0.15f || voss.HealthFraction <= EdgeTo)) StartCoroutine(OnTheEdge());
        }

        static float Shoved(Fighter f, float dir, float left, float dt)
        {
            if (left <= 0f || f == null) return 0f;
            float step = Mathf.Min(left, Mathf.Max(0.6f, left * 7f) * dt);
            var p = f.transform.position;
            p.x = Mathf.Clamp(p.x + dir * step, f.arenaMinX, f.arenaMaxX);
            f.transform.position = p;
            return left - step;
        }

        /// <summary>He brings the cane round at the hero's head; she sees it first.</summary>
        IEnumerator MayaCalls()
        {
            edgeBusy = true;
            hero.CinePuppet();
            voss.Puppet();
            barsPx = 92f;
            float hx = hero.transform.position.x;
            int side = voss.transform.position.x >= hx ? 1 : -1;
            hero.CinePose(Roof(hx)); hero.SetFacingNow(side);
            var vAt = Roof(hx + side * 1.15f);
            voss.PuppetPose(vAt); voss.SetFacingNow(-side);
            hero.body.Play("idle", 0.1f);
            voss.PuppetPlay(Pick(voss.body, "rod_windup", "windup", "idle"), 0.1f, 0.5f);
            var mh = maya != null ? HeadOf(maya) : null;
            Sound.Play(Sfx.SlowmoIn, 0.7f);
            SlowTo(0.25f, 0.15f);
            // her, out of the doorway
            mayaFlinchUntil = 0f;
            Say("MAYA", "PAPA! LOOK OUT!", 1.5f, mh);
            if (mh != null) yield return Cut(0.85f, u => Static(mh.position + new Vector3(0.8f, 0.0f, -1.0f), mh.position + Vector3.down * 0.05f, 30f), 0.01f);
            // the cane, coming round
            float d = FitDist(1.3f, 1.05f, 36f);
            var look = Roof(hx + side * 0.55f) + Vector3.up * 1.0f;
            System.Func<float, CineCam.Shot> two = u => Static(look + new Vector3(0f, 0.12f, -d), look, 36f);
            voss.PuppetPlay(Pick(voss.body, "rod_swing", "roundhouse"), 0.05f, 0.8f);
            Sound.Play(Sfx.WhooshBig, 0.8f, voss.Chest, 0.8f);
            StartCoroutine(HoldWhile(() => scAsk != ScAsk.None, () => Cine(two(1f))));
            yield return SwipeTo("DUCK THE CANE", -2, 1.35f);
            bool ok = scOk;
            if (ok)
            {
                hero.body.Play(Pick(hero.body, "duck", "crouch_idle"), 0.04f);
                SlowTo(0.4f, 0.1f);
                Sound.Play(Sfx.Whoosh, 1f, hero.Chest + Vector3.up * 0.5f, 0.8f);
                yield return Cut(0.55f, two, 0.006f);
                // up from under it: everything he has
                SlowTo(1f, 0.25f);
                hero.body.Play(Pick(hero.body, "uppercut", "rising_knee", "palm_strike"), 0.03f);
                yield return Cut(0.2f, two, 0.006f);
                voss.PuppetPlay(Pick(voss.body, "head_back", "hit_chin", "hit_front"), 0.03f);
                Sound.Play(Sfx.PunchHeavy, 1f, voss.Chest);
                Sound.Play(Sfx.CineHit, 0.8f);
                if (InkFx.Instance != null) { InkFx.Instance.Burst(voss.Chest + Vector3.up * 0.3f, 1.2f); InkFx.Instance.ImpactFlash(0.04f); }
                if (cam != null) cam.Shake(0.2f, 0.25f);
                if (TimeController.Instance != null) TimeController.Instance.HitStop(6);
                Strike(1f, 0.2f);
                voss.HeldDamage(Mathf.Min(voss.maxHealth * 0.05f, Mathf.Max(0f, voss.Health - voss.maxHealth * EdgeTo)));
                if (director != null) director.AddStyle(300, "SHE SAW IT FIRST");
                Say("MAYA", "Get him, Papa!", 0.9f, mh);
                yield return Cut(0.8f, two, 0.012f, u => voss.PuppetPose(vAt + X * side * (1.6f * (1f - (1f - u) * (1f - u)))));
            }
            else
            {
                SlowTo(1f, 0.15f);
                hero.body.Play(Pick(hero.body, "hit_chin", "hit_front"), 0.03f);
                Sound.Play(Sfx.PunchHeavy, 1f, hero.Chest);
                Sound.Play(Sfx.HeroHurt, 0.9f);
                if (cam != null) cam.Shake(0.16f, 0.2f);
                hero.HeldHurt(Mathf.Min(14f, Mathf.Max(0f, hero.Health - 1f)));
                yield return Cut(0.8f, two, 0.012f, u => hero.CinePose(Roof(hx - side * 0.7f * (1f - (1f - u) * (1f - u)))));
            }
            TimeBack();
            CineOff();
            barsPx = 0f;
            voss.PuppetRelease();
            voss.Passive = false;
            hero.CineRelease();
            hero.runSpeed = runSpeed;
            edgeVossHp = voss.Health; edgeHeroHp = hero.Health;
            edgePushV = edgePushH = 0f;
            edgeBusy = false;
        }

        /// <summary>The broken edge: he turns the hero onto it, his heels over the drop. TAP: stay on the roof. Then SWIPE: turn
        /// him, so it's his back to it. He tears loose, and there's only one thing left in his coat.</summary>
        IEnumerator OnTheEdge()
        {
            edgeBusy = true;
            hero.CinePuppet();
            voss.Puppet();
            barsPx = 92f;
            Strike(1f, 0.15f);
            const float gap = 0.62f;
            float ex = LipX - 0.9f;                                               // short of where he goes over later
            var lip = Roof(ex, LipZ + 0.32f);                                     // heels on it
            var inn = lip + Vector3.forward * gap;
            System.Action<bool, float> stand = (heroOut, push) =>
            {
                var o = lip + Vector3.forward * push; var i = inn + Vector3.forward * push;
                hero.CinePose(heroOut ? o : i); voss.PuppetPose(heroOut ? i : o);
                hero.LookAtXZ(heroOut ? i : o); voss.LookAtXZ(heroOut ? o : i);
            };
            stand(true, 0f);
            hero.body.Play(Pick(hero.body, "clinch_strain", "clinch", "idle"), 0.05f);
            voss.PuppetPlay(Pick(voss.body, "clinch_strain_v", "clinch_v", "idle"), 0.05f);
            Sound.Play(Sfx.Struggle, 1f, hero.Chest);
            Sound.Play(Sfx.Wind, 0.8f);
            // along the edge, the drop to one side, the roof to the other
            var mid = lip + new Vector3(0f, 0.95f, gap * 0.5f);
            System.Func<float, CineCam.Shot> along = u => Glow(Static(mid + new Vector3(-3.1f, 0.55f, -0.75f), mid + Vector3.down * 0.08f, 38f), 5f, 14f, 9f, mid);
            StartCoroutine(PebblesOver(lip));
            Say("VOSS", "One step, son. That's all it ever was.", 2.4f, HeadOf(voss));
            float w = 0f;
            bool over = false;
            float began = Time.unscaledTime;
            StartCoroutine(HoldWhile(() => scAsk != ScAsk.None, () =>
            {
                // the harder he holds the further in they come; losing, he's bent back out over it
                w = Mathf.Lerp(w, scProgress, 1f - Mathf.Exp(-6f * StoryDt));
                stand(true, Mathf.Lerp(-0.07f, 0.2f, w));
                hero.transform.rotation *= Quaternion.Euler(0f, 0f, Mathf.Lerp(17f, 0f, w) + 1.5f * Mathf.Sin(Time.unscaledTime * 7f));
                var s = along(0f);
                s.pos += Sway(0.012f, 0.7f, 13f);
                Cine(s);
                if (!over && Time.unscaledTime - began > 9f) over = true;
            }));
            yield return MashTo("STAY ON THE ROOF", 13, null, 0.12f, 0.1f, 6f);
            hero.transform.rotation = Quaternion.Euler(0f, hero.transform.eulerAngles.y, 0f);
            if (over) hero.HeldHurt(Mathf.Min(10f, Mathf.Max(0f, hero.Health - 1f)));     // it took too much out of him
            StartCoroutine(HoldWhile(() => scAsk != ScAsk.None, () => { stand(true, 0.2f); Cine(along(0f)); }));
            yield return SwipeTo("TURN HIM", 0, 0f, null, M("SWIPE", "ANY ARROW"));
            // round: the two of them change places on the lip
            Sound.Play(Sfx.Cloth, 1f, hero.Chest);
            Sound.Play(Sfx.WhooshBig, 0.8f, hero.Chest);
            var c0 = (lip + inn) * 0.5f + Vector3.forward * 0.2f;
            yield return Cut(0.45f, along, 0.01f, u =>
            {
                var o = Quaternion.AngleAxis(180f * Mathf.SmoothStep(0f, 1f, u), Vector3.up) * (Vector3.back * gap * 0.5f);
                hero.CinePose(c0 + o); voss.PuppetPose(c0 - o);
                hero.LookAtXZ(c0 - o); voss.LookAtXZ(c0 + o);
            });
            // the shove: his heels on nothing, his arms out
            hero.body.Play(Pick(hero.body, "shove", "push"), 0.04f);
            voss.PuppetPlay(Pick(voss.body, "shoved_v", "stumble_back", "hit_front"), 0.04f, 0.7f);
            Sound.Play(Sfx.PunchHeavy, 0.9f, voss.Chest);
            Strike(1f, 0.1f);
            SlowTo(0.35f, 0.1f);
            StartCoroutine(PebblesOver(lip));
            var v1 = voss.transform.position; var h1 = hero.transform.position;
            yield return Cut(1.2f, along, 0.008f, u =>
            {
                voss.PuppetPose(v1 + Vector3.back * 0.16f * Mathf.Sin(Mathf.Clamp01(u * 1.3f) * Mathf.PI * 0.5f));
                hero.CinePose(h1 + Vector3.forward * 0.9f * Mathf.SmoothStep(0f, 1f, (u - 0.35f) / 0.65f));       // off him, clear of his face
            });
            Say("VOSS", "...There he is.", 1.6f, HeadOf(voss));
            SlowTo(1f, 0.5f);
            yield return Cut(1.5f, u => Glow(FaceOf(voss, Mathf.Lerp(1.9f, 1.5f, u), 32f, true), 5f, 14f, 9f, voss.Chest), 0.008f);
            TimeBack();
            edgeOn = false;
            edgeBusy = false;
            float over2 = voss.Health - voss.maxHealth * GunAt;
            if (over2 > 0f) voss.HeldDamage(over2);
            yield return GunGoesDown();
        }

        /// <summary>Bits of the broken stone going over the lip.</summary>
        IEnumerator PebblesOver(Vector3 lip)
        {
            var mat = Flat(new Color(0.2f, 0.2f, 0.21f));
            var go = new List<Transform>(); var v = new List<Vector3>();
            for (int i = 0; i < 9; i++)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(c.GetComponent<Collider>());
                c.name = "Pebble";
                c.transform.localScale = Vector3.one * Random.Range(0.03f, 0.09f);
                c.transform.position = lip + new Vector3(Random.Range(-0.45f, 0.45f), 0.03f, Random.Range(-0.3f, -0.1f));
                c.transform.rotation = Random.rotation;
                c.GetComponent<Renderer>().sharedMaterial = mat;
                go.Add(c.transform); v.Add(new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.3f, 1.4f), Random.Range(-1.6f, -0.6f)));
            }
            Sound.Play(Sfx.Crawl, 0.8f, lip);
            for (float t = 0f; t < 2.2f; t += Time.deltaTime)
            {
                for (int i = 0; i < go.Count; i++)
                {
                    v[i] += Vector3.down * 9.8f * Time.deltaTime;
                    go[i].position += v[i] * Time.deltaTime;
                    go[i].Rotate(new Vector3(1f, 0.6f, 0.2f), 300f * Time.deltaTime, Space.Self);
                }
                yield return null;
            }
            foreach (var g in go) if (g != null) Destroy(g.gameObject);
        }

        // ================================================================ the rounds, every frame

        /// <summary>Rounds two and three. True: they have the frame.</summary>
        bool UpdateRounds(bool free, float hp)
        {
            UpdateDark();
            if (edgeBusy) return true;
            if (darkOn)
            {
                if (free && !darkCircling && (hp <= StormTo || Time.unscaledTime - darkFrom > StormSecs)) { StartCoroutine(EdgeRound(false)); return true; }
                if (free && !darkCircling && darkCircles < 3 && Time.unscaledTime > darkCircleAt && voss.CanCircle
                    && Mathf.Abs(voss.transform.position.x - hero.transform.position.x) > 1.5f) StartCoroutine(DarkCircle());
                return false;
            }
            if (edgeOn) { UpdateEdge(free); return edgeBusy; }
            return false;
        }

        /// <summary>The bar over the fight: which round, and in the third where the edge is.</summary>
        void RoundsGUI(float w, float x, float y, float bw)
        {
            if (!edgeOn || voss == null) return;
            float a = 150f, b = FortressPlan.EdgeX, ty = y + 26f;
            System.Func<float, float> at = px => x + bw * Mathf.InverseLerp(a, b, px);
            var red = new Color(0.8f, 0.06f, 0.07f);
            Fill(new Rect(x, ty, bw - 26f, 2f), new Color(1f, 1f, 1f, 0.45f));
            for (int i = 0; i < 3; i++) Fill(new Rect(x + bw - 22f + i * 8f, ty + i * 3f, 5f, 2f), new Color(red.r, red.g, red.b, 0.9f - 0.25f * i));   // it breaks off
            Fill(new Rect(at(hero.transform.position.x) - 5f, ty - 5f, 10f, 12f), Color.white);
            Fill(new Rect(at(voss.transform.position.x) - 5f, ty - 5f, 10f, 12f), red);
            cap.alignment = TextAnchor.MiddleRight;
            cap.normal.textColor = new Color(1f, 1f, 1f, 0.8f);
            GUI.Label(new Rect(x + bw - 160f, ty + 10f, 160f, 24f), "THE EDGE", cap);
            cap.alignment = TextAnchor.MiddleLeft;
        }

        string RoundName => edgeOn || edgeBusy ? "III  ·  THE EDGE" : darkOn || kataStarted ? "II  ·  THE STORM" : "I  ·  THE TEACHER";
    }

    /// <summary>The storm's dark over the last roof: a veil before the lens, not a black screen (the men, the stones and the sky are
    /// still there under it), and over it their eyes, which it doesn't touch.</summary>
    [DefaultExecutionOrder(1000)]
    public class RoofVeil : MonoBehaviour
    {
        Material dark, eye;
        readonly List<Transform> glows = new List<Transform>();
        float k;
        Fighter a, b;
        const float Deep = 0.54f;

        public static RoofVeil Make()
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = "RoofVeil";
            var v = q.AddComponent<RoofVeil>();
            v.dark = new Material(Shader.Find("Sprites/Default")) { color = Color.clear, renderQueue = 3050 };
            v.eye = new Material(Shader.Find("Sprites/Default")) { color = Color.white, renderQueue = 3090, mainTexture = Soft() };
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = v.dark;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int i = 0; i < 4; i++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(g.GetComponent<Collider>());
                g.name = "EyeGlow";
                g.transform.SetParent(q.transform.parent, false);
                g.GetComponent<Renderer>().sharedMaterial = v.eye;
                v.glows.Add(g.transform);
            }
            return v;
        }

        static Texture2D Soft()
        {
            const int n = 48;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f).magnitude;
                    float v = Mathf.Clamp01(1f - d);
                    px[y * n + x] = new Color32(235, 242, 255, (byte)(255 * v * v));
                }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        public void Set(float amount, Fighter voss, Fighter hero) { k = amount; a = voss; b = hero; }

        void LateUpdate()
        {
            var c = Camera.main;
            bool on = c != null && k > 0.002f;
            GetComponent<Renderer>().enabled = on;
            if (on)
            {
                float d = c.nearClipPlane + 0.25f, hgt = 2.4f * d * Mathf.Tan(c.fieldOfView * 0.5f * Mathf.Deg2Rad);
                transform.position = c.transform.position + c.transform.forward * d;
                transform.rotation = c.transform.rotation;
                transform.localScale = new Vector3(hgt * Mathf.Max(1f, c.aspect), hgt, 1f);
                dark.color = new Color(0.008f, 0.012f, 0.024f, Deep * k);
                eye.color = new Color(1f, 1f, 1f, 0.95f * k);
            }
            for (int i = 0; i < glows.Count; i++)
            {
                var f = i < 2 ? a : b;
                var e = f != null && f.eyes != null && f.eyes.Length > 1 ? f.eyes[i % 2] : null;
                bool show = false;
                if (on && e != null && f.gameObject.activeInHierarchy)
                {
                    // only the ones looking this way
                    var mid = (f.eyes[0].position + f.eyes[1].position) * 0.5f;
                    var head = f.body != null ? f.body.Bone("head") : null;
                    var hm = head != null ? head.Find("HeadMid") : null;
                    var from = hm != null ? hm.position : mid;
                    show = Vector3.Dot(e.position - from, c.transform.position - e.position) > 0f;
                    var to = (c.transform.position - e.position).normalized;
                    glows[i].position = e.position + to * 0.05f;
                    glows[i].rotation = c.transform.rotation;
                    glows[i].localScale = Vector3.one * (i < 2 ? 0.34f : 0.24f);
                }
                glows[i].gameObject.SetActive(show);
            }
        }
    }
}
