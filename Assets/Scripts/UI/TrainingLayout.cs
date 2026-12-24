using System.Collections.Generic;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>THE TRAINING GROUND'S SCREEN, laid out. Pure geometry: only Rect, Vector2 and Mathf, no
    /// Unity runtime calls, so the headless audit (tools/ui_audit) compiles and checks this very file for
    /// every lesson, state, aspect and safe area. Units are the story's IMGUI canvas: y down, h = 720 /
    /// boost (533 on a phone, 600 on a desktop), w by the aspect; the safe area (a notch, rounded corners,
    /// a gesture bar) is an inset on each side.
    ///
    /// Reserved zones, top to bottom:
    ///   TOP BAR   pause and ? (top left, where the story's scenes keep their pause), the lesson's name (top
    ///             centre: a small kicker line over the spaced title, shrunk to fit), the buttons (top right)
    ///   STACK     under the name: the rep dots, the steps (little phone screens) and their words in columns
    ///             that never overlap, the status line
    ///   BAND      under the stack: YOUR TURN, GOT IT, a line of dialogue, the HUD's banners and callouts
    ///             (one at a time)
    ///   ACTION    the rest: the fighters, the big guides (kept inside it), the words by the control (pushed
    ///             clear of everything else)
    /// The tap pads stand at the sides, on the thumbs' arcs (HIGH above the high/low line, LOW below), under
    /// the buttons; the stack and the band narrow to keep clear of them. The stack and the band are a fixed
    /// height, so nothing moves from lesson to lesson.</summary>
    public static class TrainingLayout
    {
        /// <summary>Text measured in the game's two faces: display (Bebas Neue) or body (Barlow Condensed).</summary>
        public interface IMeasure
        {
            /// <summary>One line's width at this size.</summary>
            float Width(string text, bool display, int size);
            /// <summary>The height of the text wrapped to this width.</summary>
            float Height(string text, bool display, int size, float width);
        }

        /// <summary>Where on the screen a step is made (drawn as a little phone screen).</summary>
        public enum Gest { TapHigh, TapLow, TapMan, SwipeAt, SwipeAway, SwipeUp, SwipeUpAt, Hold, CrouchHold, Creep, HoldMan, SwipeDown,
                           // with a pipe or a sword in hand (the swipe is the line: TrainingWeapons)
                           CutAt, CutAway, CutDown, CutUp, CutAtDown, CutLow, CutLine, HoldSelf, DrawOut,
                           // the finger holding the run slides, never lifted: up the flying knee, across the superman punch,
                           // down the slide tackle (GestureInput.RunSlide)
                           SlideUp, SlideAcross, SlideDown,
                           // one stroke with a corner in it: down, then the way he goes (GestureInput.Corner)
                           Roll }

        /// <summary>The pad a thumb taps on one half of the screen (none: that half isn't used).</summary>
        public enum Pad { None, High, Low }

        /// <summary>What the layout needs of a step: its gesture, its words, and for a tap which pad each half
        /// lights: `near` on the man's side, `far` on the other (behind the hero).</summary>
        public struct StepInfo
        {
            public Gest g;
            public string say;
            public Pad near, far;
            public bool Taps => near != Pad.None || far != Pad.None;
            public bool TwoSided => near != Pad.None && far != Pad.None;
        }

        public static Pad DefaultNear(Gest g) => g == Gest.TapHigh ? Pad.High : g == Gest.TapLow ? Pad.Low : Pad.None;

        public static bool IsTrack(Gest g) => g == Gest.SwipeAt || g == Gest.SwipeAway || g == Gest.SwipeUp || g == Gest.SwipeUpAt || g == Gest.SwipeDown ||
                                              g == Gest.CutAt || g == Gest.CutAway || g == Gest.CutDown || g == Gest.CutUp || g == Gest.CutAtDown ||
                                              g == Gest.CutLow || g == Gest.CutLine || g == Gest.DrawOut || g == Gest.CrouchHold || IsSlide(g);
        /// <summary>The running finger's slide (it starts where the run is held, and is never lifted).</summary>
        /// <summary>The corner of a stroke that has one (the roll): straight down from its start, level with its end.</summary>
        public static Vector2 CornerOf(Vector2 a, Vector2 b) => new Vector2(a.x, b.y);
        public static bool IsSlide(Gest g) => g == Gest.SlideUp || g == Gest.SlideAcross || g == Gest.SlideDown;
        /// <summary>A hold with a way to go (the run, the creep): a disc with chevrons streaming that way.</summary>
        public static bool IsWayHold(Gest g) => g == Gest.Hold || g == Gest.Creep;

        public static string Spaced(string s) => string.IsNullOrEmpty(s) ? s : string.Join(" ", s.ToCharArray());

        // ================================================================ the screen

        public struct View
        {
            public float w, h;           // the canvas
            public float l, r, t, b;     // the safe area's insets
            public float Cx => (l + w - r) * 0.5f;
            public float Right => w - r;
            public float Bottom => h - b;
            public Rect Safe => new Rect(l, t, w - l - r, h - t - b);

            /// <summary>The canvas for a screen in pixels, its safe area (pixels, origin bottom left, as
            /// Screen.safeArea) and the GUI scale.</summary>
            public static View Of(float screenW, float screenH, Rect safe, float scale)
            {
                var v = new View { w = screenW / scale, h = screenH / scale };
                if (safe.width > 1f && safe.height > 1f)
                {
                    v.l = Mathf.Max(0f, safe.xMin / scale);
                    v.r = Mathf.Max(0f, (screenW - safe.xMax) / scale);
                    v.t = Mathf.Max(0f, (screenH - safe.yMax) / scale);
                    v.b = Mathf.Max(0f, safe.yMin / scale);
                }
                return v;
            }
        }

        // the grid (GUI units). Corner elements keep clear of the red corner brackets (inset 10, 4 thick)
        public const float Edge = 20f, TopY = 18f, Gap = 12f;
        public const float BracketInset = 10f, BracketLen = 46f, BracketThick = 4f;
        public const float PauseW = 62f, PauseH = 48f, BtnW = 170f, BtnH = 38f, BtnGap = 6f;
        public const float PanelH = 50f, DotsY = 74f, DotsH = 10f, IconsY = 88f, IconsH = 50f, CapY = 142f, CapH = 36f,
                           StatusY = 180f, StatusH = 16f, StackBottom = 198f, BandY = 206f, BandH = 70f, ActionTop = 284f;
        public const int TitleMax = 34, TitleMin = 20, KickerSize = 13, CapMax = 14, CapMin = 11, StatusSize = 14, PillSize = 19, PillFrozen = 26;

        // ================================================================ the top bar

        /// <summary>The HUD's pause and ? in the training ground: top left (as in the story's scenes).</summary>
        public static Rect PauseRect(View v) => new Rect(v.l + Edge, v.t + TopY, PauseW, PauseH);
        public static Rect HelpRect(View v) { var p = PauseRect(v); return new Rect(p.xMax + 8f, p.y, PauseW, PauseH); }

        public struct Buttons { public Rect main, prev, next, free; }

        /// <summary>WATCH AGAIN (or TRY IT NOW), ‹ PREV · NEXT ›, FREE PLAY: top right, the same in every state
        /// (they no longer drop under WATCH's bar, which put them on the pads).</summary>
        public static Buttons LessonButtons(View v)
        {
            float x = v.Right - Edge - BtnW, y = v.t + TopY;
            float half = (BtnW - 8f) * 0.5f;
            return new Buttons
            {
                main = new Rect(x, y, BtnW, BtnH),
                prev = new Rect(x, y + BtnH + BtnGap, half, BtnH),
                next = new Rect(x + half + 8f, y + BtnH + BtnGap, half, BtnH),
                free = new Rect(x, y + (BtnH + BtnGap) * 2f, BtnW, BtnH),
            };
        }

        public struct TitleBox
        {
            public Rect panel, kicker, name;
            public int nameSize;
            public string kickerText, nameText;
        }

        /// <summary>"SWORD · CROSSFIRE: THE KNEELING CIRCLE" → kicker "SWORD · CROSSFIRE", name "THE KNEELING
        /// CIRCLE": the name after the last ": " (else the last " · "), what comes before as a small kicker.</summary>
        public static void SplitTitle(string title, out string kicker, out string name)
        {
            kicker = null; name = title ?? "";
            int c = name.LastIndexOf(": ", System.StringComparison.Ordinal);
            int d = name.LastIndexOf(" · ", System.StringComparison.Ordinal);
            if (c > 0) { kicker = name.Substring(0, c); name = name.Substring(c + 2); }
            else if (d > 0) { kicker = name.Substring(0, d); name = name.Substring(d + 3); }
        }

        /// <summary>The half width the top centre allows: between the pause and ? and the buttons.</summary>
        public static float TitleHalf(View v)
        {
            var help = HelpRect(v);
            var B = LessonButtons(v);
            return Mathf.Min(v.Cx - (help.xMax + Gap), (B.main.x - Gap) - v.Cx);
        }

        /// <summary>The lesson's name, top centre: a kicker line (the lesson's number and group) over the spaced
        /// name, which steps its size down until it fits between the pause and ? and the buttons.</summary>
        public static TitleBox LessonTitle(View v, IMeasure m, string title, int index, int count)
        {
            SplitTitle(title, out var kick, out var name);
            var T = new TitleBox
            {
                nameText = Spaced(name),
                kickerText = (index + 1) + " / " + count + (string.IsNullOrEmpty(kick) ? "" : "   ·   " + kick),
            };
            float maxW = Mathf.Max(120f, 2f * TitleHalf(v));
            const float pad = 22f;
            int size = TitleMax;
            while (size > TitleMin && m.Width(T.nameText, true, size) + 2f * pad > maxW) size--;
            T.nameSize = size;
            float need = Mathf.Max(m.Width(T.nameText, true, size), m.Width(T.kickerText, false, KickerSize)) + 2f * pad;
            float pw = Mathf.Min(maxW, Mathf.Max(need, Mathf.Min(300f, maxW)));
            T.panel = new Rect(v.Cx - pw * 0.5f, v.t + TopY, pw, PanelH);
            T.kicker = new Rect(T.panel.x + 6f, T.panel.y + 3f, pw - 12f, 15f);
            T.name = new Rect(T.panel.x + 6f, T.panel.y + 17f, pw - 12f, 31f);
            return T;
        }

        // ================================================================ the stack

        /// <summary>How far the stack and the band may reach either side of the centre: clear of the buttons and
        /// of the pads (HIGH, with its breathing rings) on both sides, whichever lesson is up.</summary>
        public static float ZoneHalf(View v)
        {
            float padReach = v.h * 0.14f + PadR(v) * PadSoft;
            var B = LessonButtons(v);
            float left = v.l + padReach + Gap;
            float right = Mathf.Min(B.main.x, v.Right - padReach) - Gap;
            return Mathf.Max(60f, Mathf.Min(v.Cx - left, right - v.Cx));
        }

        public static Rect Dots(View v, int reps)
        {
            float w = Mathf.Max(1, reps) * 18f - 8f;
            return new Rect(v.Cx - w * 0.5f, v.t + DotsY, w, DotsH);
        }

        public struct StripBox
        {
            public Rect[] icons, caps;
            public Rect area;
            public int capSize;
        }

        /// <summary>The steps as little phone screens in a row under the name, each with its words in a column of
        /// its own (wrapped to two lines at most, the type stepping down until every one fits).</summary>
        public static StripBox Strip(View v, IMeasure m, StepInfo[] steps)
        {
            int n = Mathf.Max(1, steps.Length);
            float Z = 2f * ZoneHalf(v), gap = 18f;
            float iw = Mathf.Min(84f, (Z - (n - 1) * gap) / n), ih = Mathf.Min(IconsH, iw * 0.6f);
            float pitchMax = n == 1 ? 340f : 200f;
            float pitch = Mathf.Max(iw + gap, Mathf.Min(Z / n, pitchMax));
            float x0 = v.Cx - pitch * n * 0.5f;
            var S = new StripBox { icons = new Rect[n], caps = new Rect[n] };
            float cw = pitch - 8f;
            for (int i = 0; i < n; i++)
            {
                float cx = x0 + pitch * (i + 0.5f);
                S.icons[i] = new Rect(cx - iw * 0.5f, v.t + IconsY + (IconsH - ih) * 0.5f, iw, ih);
                S.caps[i] = new Rect(cx - cw * 0.5f, v.t + CapY, cw, CapH);
            }
            int size = CapMax;
            for (; size > CapMin; size--)
            {
                bool fits = true;
                for (int i = 0; i < steps.Length && fits; i++) fits = m.Height(steps[i].say ?? "", false, size, cw) <= CapH + 0.5f;
                if (fits) break;
            }
            S.capSize = size;
            S.area = new Rect(x0, v.t + IconsY, pitch * n, CapY + CapH - IconsY);
            return S;
        }

        public static Rect Status(View v, IMeasure m, string text)
        {
            float w = m.Width(text, false, StatusSize) + 8f;
            return new Rect(v.Cx - w * 0.5f, v.t + StatusY, w, StatusH);
        }

        /// <summary>The band under the stack: one thing at a time (a stamp, a line of dialogue, a banner).</summary>
        public static Rect Band(View v)
        {
            float half = ZoneHalf(v);
            return new Rect(v.Cx - half, v.t + BandY, half * 2f, BandH);
        }

        /// <summary>Where the guides go: under the band, inside the safe area, clear of the corner brackets and of
        /// WATCH's bottom bar (a tenth of the height: the film's mark sits in it).</summary>
        public static Rect Action(View v)
        {
            float top = v.t + ActionTop, m = BracketInset + BracketThick + 4f;
            float bottom = Mathf.Min(v.Bottom - m, v.h * 0.9f - 6f);
            return new Rect(v.l + m, top, v.w - v.l - v.r - 2f * m, Mathf.Max(40f, bottom - top));
        }

        /// <summary>The biggest size (from `max` down to `min`) at which the text fits the width.</summary>
        public static int Fit(IMeasure m, string text, bool display, float width, int max, int min)
        {
            int s = max;
            while (s > min && m.Width(text, display, s) > width) s--;
            return s;
        }

        // ================================================================ the pads

        public const float PadHard = 1.06f, PadSoft = 1.45f;
        public static float PadR(View v) => v.h * 0.085f;

        /// <summary>A pad's centre: on the arc a thumb sweeps from its bottom corner. LOW low and further in, HIGH
        /// above the high/low line and near the edge (inset from the safe edge).</summary>
        public static Vector2 PadAt(View v, int side, bool high)
        {
            float inX = v.h * (high ? 0.14f : 0.32f), y = v.h * (high ? 0.4f : 0.8f);
            return new Vector2(side > 0 ? v.Right - inX : v.l + inX, y);
        }

        public static Rect Square(Vector2 c, float r) => new Rect(c.x - r, c.y - r, r * 2f, r * 2f);

        // ================================================================ the controls

        public static float TrackW(View v) => v.h * 0.1f;
        public static float HoldR(View v) => v.h * 0.09f;
        public static float ReticleR(View v) => v.h * 0.11f;
        public const float ReticleTick = 16f;

        /// <summary>The run's hold, placed for the slide that follows it (the same finger): low for a slide up, mid for
        /// one across, high for one down, so the slide's track fits under the band and above the bottom.</summary>
        static float RunHoldY(Gest next) => next == Gest.SlideUp ? 0.8f : next == Gest.SlideAcross ? 0.7f : next == Gest.SlideDown ? 0.62f : 0.6f;

        /// <summary>Where a step's control starts and ends (GUI units) before it's fitted: `c` the hero's chest,
        /// `man` the man's chest, `line` the fencer's cut (y down; zero: none), `side` the man's side; `next` the step
        /// after it (a run's hold is placed for the slide that follows).</summary>
        public static void Raw(View v, Gest g, int side, Vector2 c, Vector2 man, Vector2 line, out Vector2 a, out Vector2 b, Gest next = Gest.Hold)
        {
            float w = v.w, h = v.h;
            switch (g)
            {
                case Gest.TapHigh: a = b = PadAt(v, side, true); return;
                case Gest.TapLow: a = b = PadAt(v, side, false); return;
                case Gest.TapMan: case Gest.HoldMan: a = b = man; return;
                case Gest.SwipeAt: a = c + new Vector2(side * w * 0.05f, 0f); b = a + new Vector2(side * w * 0.26f, 0f); return;
                case Gest.SwipeAway: a = c + new Vector2(-side * w * 0.05f, 0f); b = a + new Vector2(-side * w * 0.24f, 0f); return;
                case Gest.SwipeUp: a = c + new Vector2(0f, h * 0.05f); b = a + new Vector2(0f, -h * 0.3f); return;
                case Gest.SwipeUpAt: a = c + new Vector2(side * w * 0.04f, h * 0.05f); b = a + new Vector2(side * w * 0.15f, -h * 0.27f); return;
                case Gest.Hold: a = new Vector2(side > 0 ? w * 0.78f : w * 0.22f, h * RunHoldY(next)); b = a + new Vector2(side * w * 0.12f, 0f); return;
                case Gest.SlideUp: case Gest.SlideAcross: case Gest.SlideDown:
                    {
                        // from where the run is held (the same finger), a short quick slide its way
                        Raw(v, Gest.Hold, side, c, man, line, out var ha, out var hb, g);
                        Fit(v, Gest.Hold, ref ha, ref hb);
                        a = ha;
                        b = a + (g == Gest.SlideUp ? new Vector2(0f, -h * 0.16f) : g == Gest.SlideDown ? new Vector2(0f, h * 0.16f) : new Vector2(side * h * 0.18f, 0f));
                        return;
                    }
                case Gest.CrouchHold: a = new Vector2(side > 0 ? w * 0.7f : w * 0.3f, h * 0.38f); b = a + new Vector2(0f, h * 0.16f); return;
                case Gest.Creep:
                    {
                        Raw(v, Gest.CrouchHold, side, c, man, line, out var ca, out var cb);
                        Fit(v, Gest.CrouchHold, ref ca, ref cb);
                        a = cb; b = a + new Vector2(side * w * 0.07f, 0f); return;
                    }
                case Gest.Roll: a = new Vector2(side > 0 ? w * 0.62f : w * 0.38f, h * 0.42f); b = a + new Vector2(side * w * 0.17f, h * 0.24f); return;
                case Gest.SwipeDown: a = c + new Vector2(side * w * 0.14f, -h * 0.12f); b = a + new Vector2(0f, h * 0.26f); return;
                case Gest.CutAt: a = c + new Vector2(side * w * 0.04f, -h * 0.04f); b = a + new Vector2(side * w * 0.24f, 0f); return;
                case Gest.CutAway: a = c + new Vector2(side * w * 0.24f, -h * 0.04f); b = a + new Vector2(-side * w * 0.24f, 0f); return;
                case Gest.CutDown: a = c + new Vector2(side * w * 0.12f, -h * 0.16f); b = a + new Vector2(0f, h * 0.3f); return;
                case Gest.CutUp: a = c + new Vector2(side * w * 0.12f, h * 0.14f); b = a + new Vector2(0f, -h * 0.3f); return;
                case Gest.CutAtDown: a = c + new Vector2(side * w * 0.03f, -h * 0.14f); b = a + new Vector2(side * w * 0.18f, h * 0.24f); return;
                case Gest.CutLow: a = new Vector2(c.x + side * w * 0.04f, h * 0.8f); b = a + new Vector2(side * w * 0.24f, 0f); return;
                case Gest.CutLine:
                    {
                        var L = line.sqrMagnitude > 0.0001f ? line.normalized : new Vector2(side, 0f);
                        a = c + new Vector2(side * w * 0.12f, 0f) - L * w * 0.11f; b = a + L * w * 0.22f; return;
                    }
                case Gest.HoldSelf: a = b = c; return;
                case Gest.DrawOut: a = c; b = a + new Vector2(side * w * 0.24f, 0f); return;
            }
            a = b = c;
        }

        /// <summary>A control kept inside the action zone: a swipe's start (and its rings) inside, its end cut
        /// short so the arrowhead stays inside (never shorter than a sure swipe); a hold's disc and its chevrons
        /// inside. Taps (the pads) and anything on a man or on the hero stay where they are.</summary>
        public static void Fit(View v, Gest g, ref Vector2 a, ref Vector2 b)
        {
            var Z = Action(v);
            float T = TrackW(v);
            if (g == Gest.Roll)
            {
                a = ClampIn(a, Z, T * 0.9f);
                b.y = Mathf.Max(b.y, a.y + v.h * 0.17f);                           // (the way down is half the stroke: never squeezed out of it)
                b = ClampIn(b, Z, T * 1.1f, T * 0.95f);                            // (room for the arrowhead past the end)
                return;
            }
            if (IsTrack(g))
            {
                var d = b - a;                                                // (its way and length kept as the start moves in)
                // the start inside (its rings), and far enough in across the track's way for the arrowhead's barbs
                var ud = d.sqrMagnitude > 1f ? d.normalized : Vector2.right;
                float mx = T * (0.55f + 0.35f * Mathf.Abs(ud.y)), my = T * (0.55f + 0.35f * Mathf.Abs(ud.x));
                if (g != Gest.DrawOut && !IsSlide(g)) a = ClampIn(a, Z, mx, my);   // (a slide starts under the held finger)
                float L = d.magnitude;
                if (L < 1f) { b = a; return; }
                var u = d / L;
                var n = new Vector2(-u.y, u.x);
                float tMax = L;
                if (g == Gest.CrouchHold) tMax = Mathf.Min(tMax, Reach(a, u, Vector2.zero, Z, T * 0.8f));
                else
                {
                    tMax = Mathf.Min(tMax, Reach(a, u, u * T * 0.95f, Z, 2f));
                    tMax = Mathf.Min(tMax, Reach(a, u, n * T * 0.85f, Z, 2f));
                    tMax = Mathf.Min(tMax, Reach(a, u, -n * T * 0.85f, Z, 2f));
                }
                float minLen = Mathf.Min(L, v.h * (IsSlide(g) ? 0.09f : 0.12f));      // (a slide needs 7% of the height)
                if (tMax < minLen && g != Gest.DrawOut && !IsSlide(g))
                {
                    // no room for a sure swipe ahead: start it further back instead (the start stays inside)
                    a = ClampIn(a - u * (minLen - tMax), Z, T * 0.55f);
                    tMax = Mathf.Min(minLen, Reach(a, u, u * T * 0.95f, Z, 2f));
                }
                b = a + u * Mathf.Max(tMax, minLen);
                return;
            }
            if (IsWayHold(g))
            {
                if (g == Gest.Creep) return;                                  // it starts where the crouch ended
                float R = HoldR(v);
                var d = b - a;
                var u = d.sqrMagnitude > 1f ? d.normalized : Vector2.right;
                var off = b - a;
                // the disc inside, and its chevrons (out to 3.8 R that way)
                a = ClampIn(a, Z, R * 1.05f);
                float over = (a.x + u.x * R * 3.8f) - (Z.xMax - 2f);
                if (u.x > 0f && over > 0f) a.x -= over;
                float under = (Z.xMin + 2f) - (a.x + u.x * R * 3.8f);
                if (u.x < 0f && under > 0f) a.x += under;
                b = a + off;
            }
        }

        static Vector2 ClampIn(Vector2 p, Rect z, float m) => ClampIn(p, z, m, m);
        static Vector2 ClampIn(Vector2 p, Rect z, float mx, float my) =>
            new Vector2(Mathf.Clamp(p.x, z.xMin + mx, Mathf.Max(z.xMin + mx, z.xMax - mx)), Mathf.Clamp(p.y, z.yMin + my, Mathf.Max(z.yMin + my, z.yMax - my)));

        /// <summary>How far along u from a the point (a + u t + off), widened by m, stays inside z.</summary>
        static float Reach(Vector2 a, Vector2 u, Vector2 off, Rect z, float m)
        {
            float t = float.MaxValue;
            var p = a + off;
            if (u.x > 1e-4f) t = Mathf.Min(t, (z.xMax - m - p.x) / u.x);
            if (u.x < -1e-4f) t = Mathf.Min(t, (z.xMin + m - p.x) / u.x);
            if (u.y > 1e-4f) t = Mathf.Min(t, (z.yMax - m - p.y) / u.y);
            if (u.y < -1e-4f) t = Mathf.Min(t, (z.yMin + m - p.y) / u.y);
            return Mathf.Max(0f, t);
        }

        /// <summary>A step's control, fitted (GUI units).</summary>
        public static void Control(View v, Gest g, int side, Vector2 c, Vector2 man, Vector2 line, out Vector2 a, out Vector2 b, Gest next = Gest.Hold)
        {
            Raw(v, g, side, c, man, line, out a, out b, next);
            Fit(v, g, ref a, ref b);
        }

        /// <summary>How far the chevrons of a hold with a way to go may stream (disc radii), to stay on screen.</summary>
        public static float ChevronReach(View v, Vector2 a, Vector2 toward)
        {
            float R = HoldR(v);
            var Z = Action(v);
            var d = toward - a;
            var u = d.sqrMagnitude > 1f ? d.normalized : Vector2.right;
            return Mathf.Clamp(Reach(a, u, Vector2.zero, Z, R * 0.4f) / R, 1.3f, 3.45f);
        }

        /// <summary>The control's footprint as rects: `hard` (the track, the discs, the reticle, the arrowhead)
        /// and `soft` (the rings breathing out, the comet's glow).</summary>
        public static void Footprint(View v, Gest g, Vector2 a, Vector2 b, List<Rect> hard, List<Rect> soft)
        {
            float T = TrackW(v);
            if (g == Gest.Roll)
            {
                // down to the corner, then a track like any other to the end
                var k0 = CornerOf(a, b);
                int kn = Mathf.Max(1, Mathf.CeilToInt((k0 - a).magnitude / (T * 0.5f)));
                for (int i = 0; i <= kn; i++) hard.Add(Square(Vector2.Lerp(a, k0, i / (float)kn), T * 0.5f));
                if (soft != null) soft.Add(Square(a, T * 1.1f));
                Footprint(v, Gest.SwipeAt, k0, b, hard, null);
                return;
            }
            if (IsTrack(g))
            {
                var d = b - a;
                float L = d.magnitude;
                var u = L > 0.5f ? d / L : Vector2.right;
                var n = new Vector2(-u.y, u.x);
                int k = Mathf.Max(1, Mathf.CeilToInt(L / (T * 0.5f)));
                for (int i = 0; i <= k; i++) hard.Add(Square(a + d * (i / (float)k), T * 0.5f));
                if (g == Gest.CrouchHold) hard.Add(Square(b, T * 0.8f));
                if (IsSlide(g)) hard.Add(Square(a, HoldR(v) * 1.05f));          // the held thumb, marked where the slide starts
                else
                {
                    var tip = b + u * T * 0.95f;
                    var p1 = b + n * T * 0.85f;
                    var p2 = b - n * T * 0.85f;
                    float x0 = Mathf.Min(tip.x, Mathf.Min(p1.x, p2.x)), x1 = Mathf.Max(tip.x, Mathf.Max(p1.x, p2.x));
                    float y0 = Mathf.Min(tip.y, Mathf.Min(p1.y, p2.y)), y1 = Mathf.Max(tip.y, Mathf.Max(p1.y, p2.y));
                    hard.Add(new Rect(x0 - 4.5f, y0 - 4.5f, x1 - x0 + 9f, y1 - y0 + 9f));
                }
                if (soft != null) soft.Add(Square(a, T * 1.1f));
                return;
            }
            switch (g)
            {
                case Gest.TapMan:
                case Gest.HoldMan:
                    hard.Add(Square(a, ReticleR(v) + ReticleTick));
                    if (soft != null) soft.Add(Square(a, ReticleR(v) * 1.5f));
                    return;
                case Gest.HoldSelf:
                    hard.Add(Square(a, HoldR(v) * 1.05f));
                    return;
                case Gest.Hold:
                case Gest.Creep:
                    {
                        float R = HoldR(v);
                        hard.Add(Square(a, R * 1.05f));
                        var d = b - a;
                        var u = d.sqrMagnitude > 1f ? d.normalized : Vector2.right;
                        float reach = ChevronReach(v, a, b);
                        for (float s = 1.25f; s <= reach + 0.01f; s += 0.55f) hard.Add(Square(a + u * R * s, R * 0.35f));
                        return;
                    }
            }
        }

        // ================================================================ the words by the control

        /// <summary>The words by the control: tried below or above it (then right, left and the corners), shifted to
        /// stay on screen, and the first spot that's clear of every obstacle taken (if none is, the one that
        /// covers least).</summary>
        public static Rect Place(View v, Rect anchor, Vector2 size, bool aboveFirst, List<Rect> obstacles)
        {
            var zone = new Rect(v.l + 8f, v.t + 8f, v.w - v.l - v.r - 16f, v.h - v.t - v.b - 16f);
            const float g = 8f;
            float cx = anchor.center.x - size.x * 0.5f, cy = anchor.center.y - size.y * 0.5f;
            var below = new Vector2(cx, anchor.yMax + g);
            var above = new Vector2(cx, anchor.y - g - size.y);
            var c = new List<Vector2>
            {
                aboveFirst ? above : below, aboveFirst ? below : above,
                new Vector2(anchor.xMax + g, cy), new Vector2(anchor.x - g - size.x, cy),
            };
            foreach (var y in new[] { above.y, below.y, cy })
                foreach (float dx in new[] { 0.6f, -0.6f, 1.2f, -1.2f, 1.8f, -1.8f })
                    c.Add(new Vector2(cx + dx * size.x, y));
            // then outward from the first choice, ring by ring, the nearest clear spot
            var first = c[0];
            for (float rad = 14f; rad <= 280f; rad += 14f)
                for (int k = 0; k < 16; k++)
                {
                    float ang = k * Mathf.PI / 8f;
                    c.Add(first + new Vector2(Mathf.Cos(ang) * rad * 1.6f, Mathf.Sin(ang) * rad));
                }
            Rect best = default;
            float bestCost = float.MaxValue;
            foreach (var p in c)
            {
                var r = new Rect(Mathf.Clamp(p.x, zone.xMin, Mathf.Max(zone.xMin, zone.xMax - size.x)),
                                 Mathf.Clamp(p.y, zone.yMin, Mathf.Max(zone.yMin, zone.yMax - size.y)), size.x, size.y);
                float cost = 0f;
                foreach (var o in obstacles) cost += OverlapArea(r, o);
                if (cost <= 0.01f) return r;
                if (cost < bestCost) { bestCost = cost; best = r; }
            }
            return best;
        }

        /// <summary>One half's pads as obstacles: both discs, and the rings breathing out of the lit one.</summary>
        public static void PadRects(View v, int side, Pad lit, List<Rect> into)
        {
            float R = PadR(v);
            into.Add(Square(PadAt(v, side, true), R * (lit == Pad.High ? PadSoft : PadHard)));
            into.Add(Square(PadAt(v, side, false), R * (lit == Pad.Low ? PadSoft : PadHard)));
        }

        public static float OverlapArea(Rect a, Rect b)
        {
            float w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            float h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return w > 0f && h > 0f ? w * h : 0f;
        }

        /// <summary>The words' size: one line at `size`, or two (wrapped) if one would be wider than the screen
        /// allows.</summary>
        public static Vector2 PillBox(View v, IMeasure m, string text, int size, out bool wrapped)
        {
            float maxW = Mathf.Min(v.w - v.l - v.r - 40f, 620f);
            float w = m.Width(text, true, size) + 24f;
            wrapped = w > maxW;
            if (!wrapped) return new Vector2(w, m.Height(text, true, size, 9999f) + 10f);
            return new Vector2(maxW, m.Height(text, true, size, maxW - 24f) + 12f);
        }

        // ================================================================ a lesson in the story's own fight (StoryLessons)

        /// <summary>Its name over one line of why, top centre, under the pause button.</summary>
        public static Rect LivePanel(View v, IMeasure m, string title, string why, out int titleSize, out int whySize)
        {
            float maxW = Mathf.Min(560f, 2f * ZoneHalf(v));
            titleSize = Fit(m, Spaced(title), true, maxW - 32f, TitleMax, TitleMin);
            whySize = Fit(m, why, false, maxW - 32f, 16, 11);
            float w = Mathf.Clamp(Mathf.Max(m.Width(Spaced(title), true, titleSize), m.Width(why, false, whySize)) + 40f, 240f, maxW);
            return new Rect(v.Cx - w * 0.5f, v.t + 66f, w, 62f);
        }

        /// <summary>SKIP: bottom centre, away from both thumbs.</summary>
        public static Rect LiveSkip(View v) => new Rect(v.Cx - 60f, v.Bottom - 46f, 120f, 34f);

        // ================================================================ what shows when

        public struct State
        {
            public bool demo;        // WATCH
            public bool frozen;      // YOUR TURN: the world held for the next control
            public bool guided;      // the first rep (one control at a time)
            public bool done;        // GOT IT
            public bool turnStamp;   // YOUR TURN's stamp is up (its first second)
            public bool dipDone;     // on the marks (not mid-dip)
            public bool waiting;     // a timed step before its moment (WAIT FOR IT...)
            public int step;         // the step lit: the demo's, or the next to make (-1 none)
        }

        public struct Show
        {
            public bool dots, status, guide, pill, stamp, keepHolding;
            public Pad near, far;    // the pads up, per side (None: that side has none)
            public int step;
        }

        /// <summary>What's on screen in a lesson in this state (the game draws by it; the audit checks by it).</summary>
        public static Show Visible(State s, StepInfo[] steps)
        {
            var o = new Show { step = s.step };
            o.dots = !s.demo;
            o.status = !s.demo && !s.guided && !s.done;
            o.stamp = s.done || (!s.demo && s.turnStamp);
            bool live = s.dipDone && !s.done;
            bool has = s.step >= 0 && s.step < steps.Length;
            o.guide = live && has && !steps[s.step].Taps;
            o.pill = live && has && (!s.demo || s.frozen);
            // the pads: while the step is a tap; before the demo's first step, a lesson of nothing but taps shows its first
            int pi = has ? s.step : -1;
            if (!has && live && steps.Length > 0 && System.Array.TrueForAll(steps, x => x.Taps)) pi = 0;
            if (live && pi >= 0 && steps[pi].Taps) { o.near = steps[pi].near; o.far = steps[pi].far; }
            // a tap with the other thumb while this one holds (the run, then the knee): the hold, faintly, still there
            o.keepHolding = live && has && s.step > 0 && steps[s.step].Taps && steps[s.step].near == Pad.None && steps[s.step - 1].g == Gest.Hold;
            return o;
        }

        /// <summary>The words' anchor and which way they lean: the control's footprint.</summary>
        public static Rect PillAnchor(View v, StepInfo st, Show show, int side, Vector2 a, Vector2 b, out bool aboveFirst)
        {
            aboveFirst = false;
            if (st.Taps)
            {
                if (st.TwoSided)
                {
                    // both thumbs: at the top of the action zone, between the two sides' pads
                    var Z = Action(v);
                    return new Rect(v.Cx - 1f, Z.y - 8f, 2f, 2f);
                }
                bool far = st.near == Pad.None;
                var p = PadAt(v, far ? -side : side, (far ? st.far : st.near) == Pad.High);
                aboveFirst = (far ? st.far : st.near) == Pad.Low;
                return Square(p, PadR(v) * PadHard);
            }
            var hard = new List<Rect>();
            Footprint(v, st.g, a, b, hard, null);
            var r = hard[0];
            foreach (var x in hard) r = Union(r, x);
            aboveFirst = r.center.y > v.h * 0.6f;
            return r;
        }

        public static Rect Union(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));

        /// <summary>The red corner brackets of YOUR TURN (inside the safe area), as rects.</summary>
        public static void Brackets(View v, List<Rect> into)
        {
            float L0 = BracketLen, T0 = BracketThick, i = BracketInset;
            float x0 = v.l + i, x1 = v.Right - i, y0 = v.t + i, y1 = v.Bottom - i;
            into.Add(new Rect(x0, y0, L0, T0)); into.Add(new Rect(x0, y0, T0, L0));
            into.Add(new Rect(x1 - L0, y0, L0, T0)); into.Add(new Rect(x1 - T0, y0, T0, L0));
            into.Add(new Rect(x0, y1 - T0, L0, T0)); into.Add(new Rect(x0, y1 - L0, T0, L0));
            into.Add(new Rect(x1 - L0, y1 - T0, L0, T0)); into.Add(new Rect(x1 - T0, y1 - L0, T0, L0));
        }

        // ================================================================ free play

        public struct FreeBox
        {
            public Rect head, title, sub, cont, lessons, toggle, list, band;
            public Rect[] chips;
            public float rowH;
            public int titleSize, btnSize, chipSize;
            public bool stacked;
        }

        public const int RowMax = 15, RowMin = 10;

        /// <summary>FREE PLAY: the MOVES list down the right, the header (title, the two buttons, the weapon chips)
        /// centred between the pause and ? and the list, and the band for banners under it.</summary>
        public static FreeBox FreePlay(View v, IMeasure m, int rows, string contLabel, string lessonsLabel, string[] chipLabels)
        {
            var F = new FreeBox();
            float rw = Mathf.Clamp(v.w * 0.24f, 190f, 250f);
            F.toggle = new Rect(v.Right - Edge - rw, v.t + TopY, rw, 30f);
            float y0 = F.toggle.yMax + 4f;
            float avail = v.Bottom - 12f - y0 - 8f;
            F.rowH = Mathf.Min(24f, avail / Mathf.Max(1, rows));
            F.list = new Rect(F.toggle.x, y0, rw, F.rowH * rows + 8f);
            float spanL = HelpRect(v).xMax + Gap, spanR = F.toggle.x - Gap;
            float cx = (spanL + spanR) * 0.5f, cw = Mathf.Min(560f, spanR - spanL);
            F.head = new Rect(cx - cw * 0.5f, v.t + TopY, cw, 58f);
            F.titleSize = Fit(m, Spaced("FREE PLAY"), true, cw - 24f, TitleMax, TitleMin);
            F.title = new Rect(F.head.x, F.head.y + 2f, cw, 34f);
            F.sub = new Rect(F.head.x, F.head.y + 37f, cw, 20f);
            float by = F.head.yMax + 8f, half = (cw - 12f) * 0.5f;
            int fitHalf = Mathf.Min(Fit(m, contLabel, true, Mathf.Min(260f, half) - 16f, 16, 11), Fit(m, lessonsLabel, true, Mathf.Min(260f, half) - 16f, 16, 11));
            F.stacked = fitHalf < 13;
            if (!F.stacked)
            {
                float bw = Mathf.Min(260f, half);
                F.lessons = new Rect(cx - 6f - bw, by, bw, 42f);
                F.cont = new Rect(cx + 6f, by, bw, 42f);
                F.btnSize = fitHalf;
                by += 42f + 8f;
            }
            else
            {
                float bw = Mathf.Min(320f, cw);
                F.cont = new Rect(cx - bw * 0.5f, by, bw, 40f);
                F.lessons = new Rect(cx - bw * 0.5f, by + 46f, bw, 40f);
                F.btnSize = Mathf.Min(Fit(m, contLabel, true, bw - 16f, 16, 11), Fit(m, lessonsLabel, true, bw - 16f, 16, 11));
                by += 86f + 8f;
            }
            int nc = chipLabels.Length;
            float chipW = Mathf.Min(120f, (cw - 8f * (nc - 1)) / nc);
            F.chips = new Rect[nc];
            F.chipSize = 16;
            for (int i = 0; i < nc; i++)
            {
                F.chips[i] = new Rect(cx - (chipW * nc + 8f * (nc - 1)) * 0.5f + i * (chipW + 8f), by, chipW, 36f);
                F.chipSize = Mathf.Min(F.chipSize, Fit(m, chipLabels[i], true, chipW - 10f, 16, 11));
            }
            F.band = new Rect(F.head.x, by + 36f + 10f, cw, BandH);
            return F;
        }

        /// <summary>A row of the MOVES list: its words' size, stepped down until the title fits.</summary>
        public static int RowSize(IMeasure m, string text, float rowH, float width)
        {
            int max = Mathf.Clamp(Mathf.FloorToInt(rowH * 0.85f), RowMin, RowMax);
            return Fit(m, text, false, width, max, RowMin);
        }

        /// <summary>A lesson's name in the MOVES list: the weapon's prefix dropped (the list is already that weapon's).</summary>
        public static string RowTitle(string title)
        {
            if (title == null) return "";
            foreach (var p in new[] { "PIPE · ", "SWORD · " }) if (title.StartsWith(p, System.StringComparison.Ordinal)) return title.Substring(p.Length);
            return title;
        }
    }
}
