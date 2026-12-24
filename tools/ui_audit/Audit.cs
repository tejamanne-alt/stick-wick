// The training ground's screen, checked headless: compiles the game's own Assets/Scripts/UI/TrainingLayout.cs
// against Unity's CoreModule (Rect, Vector2, Mathf) and lays out every lesson, every lit step, WATCH / YOUR TURN
// (guided, frozen, on your own) / GOT IT, at several aspects, both GUI scales (phone, desktop), with and without a
// notch, and the fighters at a few places; then checks that nothing the training draws overlaps anything else
// and that it all stays on screen and its words fit. Text is measured with the real faces' advance widths
// (extract.py). Run: tools/ui_audit/run.sh
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using UnityEngine;
using ProjectInk;
using L = ProjectInk.TrainingLayout;

sealed class Metrics : L.IMeasure
{
    readonly Dictionary<int, float>[] adv = new Dictionary<int, float>[2];
    readonly float[] line = new float[2];
    public Metrics(JsonElement fonts)
    {
        int i = 0;
        foreach (var k in new[] { "display", "body" })
        {
            var f = fonts.GetProperty(k);
            adv[i] = f.GetProperty("adv").EnumerateObject().ToDictionary(p => int.Parse(p.Name), p => (float)p.Value.GetDouble());
            line[i] = (float)f.GetProperty("line").GetDouble();
            i++;
        }
    }
    float W(string t, int f, int size) { float w = 0f; foreach (char c in t) w += adv[f].TryGetValue(c, out var a) ? a : 0.55f; return w * size * 1.03f; }
    public float Width(string text, bool display, int size) => W(text ?? "", display ? 0 : 1, size);
    public float Height(string text, bool display, int size, float width)
    {
        int f = display ? 0 : 1, lines = 1;
        float x = 0f, sp = W(" ", f, size);
        foreach (var word in (text ?? "").Split(' '))
        {
            float ww = W(word, f, size);
            if (x > 0f && x + sp + ww > width) { lines++; x = ww; }
            else x += (x > 0f ? sp : 0f) + ww;
        }
        return lines * line[f] * size;
    }
}

static class Audit
{
    struct El { public string name, group; public Rect r; public bool hard; }

    static int Main(string[] args)
    {
        var doc = JsonDocument.Parse(File.ReadAllText(args[0])).RootElement;
        var m = new Metrics(doc.GetProperty("fonts"));
        var lessons = doc.GetProperty("lessons").EnumerateArray().ToList();
        var aspects = (args.Length > 1 ? args[1] : "16:9,20:9,4:3").Split(',');
        var failures = new Dictionary<string, (int n, string example)>();
        int scenarios = 0, checks = 0;
        void Fail(string kind, string where) { checks++; if (failures.TryGetValue(kind, out var f)) failures[kind] = (f.n + 1, f.example); else failures[kind] = (1, where); }

        // the story's real-time lessons (StoryLessons.LiveGUI): the panel, the control, the words, SKIP, for a man on either side
        foreach (var asp in aspects)
        foreach (float hh in new[] { 720f / 1.35f, 720f / 1.2f })
        foreach (var notch in new[] { "none", "left", "right" })
        {
            var p = asp.Split(':');
            float w = hh * float.Parse(p[0]) / float.Parse(p[1]);
            var v = new L.View { w = w, h = hh, l = notch == "left" ? 54f : 0f, r = notch == "right" ? 54f : 0f };
            foreach (var les in doc.GetProperty("live").EnumerateArray())
            {
                string title = les.GetProperty("title").GetString(), why = les.GetProperty("why").GetString();
                var box = L.LivePanel(v, m, title, why, out int ts, out int ws);
                checks += 2;
                if (m.Width(L.Spaced(title), true, ts) > box.width - 16f) Fail("live: title wider than its panel", $"{asp} · {title}");
                if (m.Width(why, false, ws) > box.width - 16f) Fail("live: why wider than its panel", $"{asp} · {why}");
                foreach (var sj in les.GetProperty("steps").EnumerateArray())
                foreach (int side in new[] { 1, -1 })
                foreach (var (hx, cy) in new[] { (0.5f, 0.72f), (0.22f, 0.66f), (0.78f, 0.78f), (0.4f, 0.82f) })
                {
                    scenarios++;
                    var g = Enum.Parse<L.Gest>(sj.GetProperty("g").GetString());
                    string say = sj.GetProperty("say").GetString();
                    var near = Enum.Parse<L.Pad>(sj.GetProperty("near").GetString()); var far = Enum.Parse<L.Pad>(sj.GetProperty("far").GetString());
                    bool look = sj.GetProperty("look").GetBoolean();
                    string at = $"{asp} {(hh < 550 ? "phone" : "desktop")} notch:{notch} · {title} · {say} · side {side} hero {hx}w/{cy}h";
                    var info = new L.StepInfo { g = g, say = say, near = near, far = far };
                    var hero = new Vector2(w * hx, hh * cy);
                    var man = hero + new Vector2(side * 1.3f * 0.16f * hh, 0f);
                    man.x = Mathf.Clamp(man.x, w * 0.12f, w * 0.88f);              // (a man to tap is well on the screen: OnScreen)
                    Vector2 a = default, b = default;
                    var taken = new List<Rect> { box, L.LiveSkip(v) };
                    var ctl = new List<Rect>();
                    if (look) { }
                    else if (info.Taps)
                    {
                        if (near != L.Pad.None) L.PadRects(v, side, near, ctl);
                        if (far != L.Pad.None) L.PadRects(v, -side, far, ctl);
                    }
                    else
                    {
                        L.Control(v, g, side, hero, man, Vector2.zero, out a, out b);
                        L.Footprint(v, g, a, b, ctl, null);
                        // long enough to read as what it is
                        float len = (b - a).magnitude;
                        checks++;
                        if (L.IsTrack(g) && len < hh * (L.IsSlide(g) ? 0.075f : 0.09f)) Fail("live: a swipe too short to read", at + $" · {len / hh:F3}h");
                        if (g == L.Gest.Roll && (Mathf.Abs(b.x - a.x) < hh * 0.07f || Mathf.Abs(b.y - a.y) < hh * 0.07f)) Fail("live: the roll's corner too small", at);
                    }
                    foreach (var r in ctl)
                    {
                        checks += 2;
                        if (L.OverlapArea(r, box) > 1f && !(g == L.Gest.TapMan || g == L.Gest.HoldMan || g == L.Gest.HoldSelf)) Fail("live: the control under the panel", at);
                        if (L.OverlapArea(r, L.LiveSkip(v)) > 1f && !(g == L.Gest.TapMan || g == L.Gest.HoldMan || g == L.Gest.HoldSelf || g == L.Gest.Hold)) Fail("live: the control on SKIP", at);
                        if (r.xMin < -0.5f || r.xMax > w + 0.5f || r.yMin < -0.5f || r.yMax > hh + 0.5f) Fail("live: the control off the screen", at);
                    }
                    taken.AddRange(ctl);
                    bool above = false;
                    var show = new L.Show { step = 0, near = near, far = far };
                    var anchor = look ? new Rect(v.Cx - 1f, hh * 0.6f, 2f, 2f) : L.PillAnchor(v, info, show, side, a, b, out above);
                    var size = L.PillBox(v, m, say + (say.Contains("FAST") ? "   0 / 4" : ""), L.PillFrozen, out _);
                    var pill = L.Place(v, anchor, size, above, taken);
                    checks += 2;
                    float over = taken.Sum(t => L.OverlapArea(pill, t));
                    if (over > 1f) Fail("live: the words on something else", at + $" · {over:F0}");
                    if (pill.xMin < v.l - 0.5f || pill.xMax > v.Right + 0.5f || pill.yMax > hh + 0.5f) Fail("live: the words off the screen", at);
                }
            }
        }

        foreach (var asp in aspects)
        foreach (float hh in new[] { 720f / 1.35f, 720f / 1.2f })            // phone, desktop
        foreach (var notch in new[] { "none", "left", "right" })
        {
            var p = asp.Split(':');
            float w = hh * float.Parse(p[0]) / float.Parse(p[1]);
            var v = new L.View { w = w, h = hh, l = notch == "left" ? 54f : 0f, r = notch == "right" ? 54f : 0f };
            string at = $"{asp} {(hh < 550 ? "phone" : "desktop")} notch:{notch}";
            for (int li = 0; li < lessons.Count; li++)
            {
                var les = lessons[li];
                string title = les.GetProperty("title").GetString();
                int reps = les.GetProperty("reps").GetInt32();
                var steps = les.GetProperty("steps").EnumerateArray().Select(s => new L.StepInfo
                {
                    g = Enum.Parse<L.Gest>(s.GetProperty("g").GetString()), say = s.GetProperty("say").GetString(),
                    near = Enum.Parse<L.Pad>(s.GetProperty("near").GetString()), far = Enum.Parse<L.Pad>(s.GetProperty("far").GetString()),
                }).ToArray();
                // the fixed parts
                var T = L.LessonTitle(v, m, title, li, lessons.Count);
                checks++; if (m.Width(T.nameText, true, T.nameSize) > T.name.width + 0.5f) Fail("title wider than its panel", $"{at} · {title} @{T.nameSize}");
                checks++; if (m.Width(T.kickerText, false, L.KickerSize) > T.kicker.width + 0.5f) Fail("kicker wider than its panel", $"{at} · {title}");
                var S = L.Strip(v, m, steps);
                for (int i = 0; i < steps.Length; i++) { checks++; if (m.Height(steps[i].say, false, S.capSize, S.caps[i].width) > L.CapH + 0.5f) Fail("step words over two lines", $"{at} · {title} · {steps[i].say} @{S.capSize}"); }
                var band = L.Band(v);
                foreach (var word in new[] { "YOUR TURN", "GOT IT" })
                { checks++; if (m.Width(L.Spaced(word), true, L.Fit(m, L.Spaced(word), true, band.width, 64, 30)) > band.width) Fail("stamp wider than the band", $"{at} · {word}"); }
                // the running finger's slides: from exactly where the run is held, long enough for GestureInput.RunSlide (7% of
                // the height) and at the angle that reads as the right shot (over 25 degrees up or down, else across)
                for (int i = 1; i < steps.Length; i++)
                {
                    if (!L.IsSlide(steps[i].g)) continue;
                    foreach (var (hx2, cy2) in new[] { (0.45f, 0.80f), (0.35f, 0.72f) })
                    {
                        var hero2 = new Vector2(w * hx2, hh * cy2);
                        L.Control(v, steps[i - 1].g, 1, hero2, hero2, Vector2.zero, out var ha, out _, steps[i].g);
                        L.Control(v, steps[i].g, 1, hero2, hero2, Vector2.zero, out var sa0, out var sb0);
                        var d = sb0 - sa0;
                        float ang = Mathf.Atan2(-d.y, Mathf.Abs(d.x)) * Mathf.Rad2Deg;          // (screen y is up)
                        var want = steps[i].g == L.Gest.SlideUp ? "up" : steps[i].g == L.Gest.SlideDown ? "down" : "across";
                        var reads = ang > 25f ? "up" : ang < -25f ? "down" : "across";
                        checks += 3;
                        if (steps[i - 1].g != L.Gest.Hold || (ha - sa0).magnitude > 0.5f) Fail("slide not from the held finger", $"{at} · {title}");
                        if (d.magnitude < hh * 0.07f * 1.15f) Fail("slide too short for RunSlide", $"{at} · {title} · {d.magnitude:F0} < {hh * 0.07f:F0}");
                        if (reads != want) Fail("slide reads at the wrong angle", $"{at} · {title} · {ang:F0} degrees");
                    }
                }
                var B = L.LessonButtons(v);
                foreach (var (hx, cy) in new[] { (0.45f, 0.80f), (0.35f, 0.72f), (0.55f, 0.84f) })
                for (int step = -1; step < steps.Length; step++)
                foreach (var mode in new[] { "watch", "guided", "frozen", "alone" })
                {
                    scenarios++;
                    var st = new L.State { demo = mode == "watch", frozen = mode == "frozen", guided = mode == "guided" || mode == "frozen", dipDone = true, step = step };
                    var show = L.Visible(st, steps);
                    var hero = new Vector2(w * hx, hh * cy);
                    var man = hero + new Vector2(1.3f * 0.16f * hh, 0f);
                    int side = 1;
                    var els = new List<El>();
                    void Add(string n, string g, Rect r, bool hard = true) => els.Add(new El { name = n, group = g, r = r, hard = hard });
                    Add("pause", "pause", L.PauseRect(v)); Add("?", "help", L.HelpRect(v)); Add("title", "title", T.panel);
                    Add("WATCH AGAIN", "b1", B.main); Add("PREV", "b2", B.prev); Add("NEXT", "b3", B.next); Add("FREE PLAY", "b4", B.free);
                    for (int i = 0; i < steps.Length; i++) { Add($"step icon {i}", $"icon{i}", S.icons[i]); Add($"step words {i}", $"cap{i}", S.caps[i]); }
                    Add("band", "band", band);
                    if (show.dots) Add("dots", "dots", L.Dots(v, reps));
                    if (show.status) Add("status", "status", L.Status(v, m, "again  ·  on your own"));
                    if (st.demo)
                    {
                        // WATCH: the viewfinder's corners, and in the bottom bar the film's mark and the words a touch brings up
                        var br = new List<Rect>(); L.Brackets(v, br); foreach (var r in br) Add("bracket", "brackets", r);
                        float barH = hh * 0.1f;
                        Add("WATCH mark", "watch", new Rect(v.l + 24f, hh - barH * 0.5f - 7f, 14f, 14f));
                        Add("WATCH", "watchword", new Rect(v.l + 46f, hh - barH * 0.5f - 12f, m.Width(L.Spaced("WATCH"), false, 15), 24f));
                        const string touch = "watching  ·  your turn is next  (or TRY IT NOW)";
                        float tw = m.Width(touch, false, 17);
                        // (word-wrapped in the band)
                        float tw2 = Mathf.Min(tw, band.width), th2 = m.Height(touch, false, 17, band.width);
                        checks++; if (th2 > band.height - 8f) Fail("watching words taller than the band", $"{at}");
                        Add("watching words", "band", new Rect(band.center.x - tw2 * 0.5f, band.y + 8f, tw2, th2));
                        Add("WATCH bottom bar", "watchbar", new Rect(0f, hh - barH, w, barH), false);
                    }
                    float R = L.PadR(v);
                    bool padsLit = step >= 0;
                    foreach (var (pad, s) in new[] { (show.near, side), (show.far, -side) })
                        if (pad != L.Pad.None)
                            foreach (bool high in new[] { true, false })
                            {
                                var c = L.PadAt(v, s, high);
                                Add($"pad {(s > 0 ? "R" : "L")}{(high ? "HIGH" : "LOW")}", $"pad{s}{high}", L.Square(c, R * L.PadHard));
                                if (padsLit && (pad == L.Pad.High) == high) Add($"pad {(s > 0 ? "R" : "L")}{(high ? "HIGH" : "LOW")} rings", $"pad{s}{high}", L.Square(c, R * L.PadSoft), false);
                                checks++; if (high ? c.y + R * L.PadHard > hh * 0.55f : c.y - R * L.PadHard < hh * 0.55f) Fail("pad across the high/low line", $"{at} · {title}");
                            }
                    var occupied = els.Where(e => e.hard || e.group.StartsWith("pad")).Select(e => e.r).ToList();
                    if (show.keepHolding)
                    {
                        L.Control(v, steps[step - 1].g, side, hero, man, Vector2.zero, out var ha, out _);
                        var kr = L.Square(ha, L.HoldR(v) * 1.05f); Add("keep holding", "keep", kr); occupied.Add(kr);
                    }
                    Vector2 a = default, b = default;
                    if (step >= 0 && (show.guide || show.pill))
                    {
                        var si = steps[step];
                        if (si.Taps) { bool far = si.near == L.Pad.None; a = b = L.PadAt(v, far ? -side : side, (far ? si.far : si.near) == L.Pad.High); }
                        else L.Control(v, si.g, side, hero, man, Vector2.zero, out a, out b, step + 1 < steps.Length ? steps[step + 1].g : L.Gest.Hold);
                        if (show.guide)
                        {
                            var hard = new List<Rect>(); var soft = new List<Rect>();
                            L.Footprint(v, si.g, a, b, hard, soft);
                            foreach (var r in hard) { Add($"guide {si.g}", "guide", r); occupied.Add(r); }
                        }
                        if (show.pill)
                        {
                            int size = st.frozen ? L.PillFrozen : L.PillSize;
                            var box = L.PillBox(v, m, si.say, size, out _);
                            var anchor = L.PillAnchor(v, si, show, side, a, b, out bool above);
                            Add($"words \"{si.say}\"", "pill", L.Place(v, anchor, box, above, occupied));
                        }
                    }
                    // overlaps: every pair of different things (a pad's rings only against the fixed interface)
                    for (int i = 0; i < els.Count; i++)
                        for (int j = i + 1; j < els.Count; j++)
                        {
                            var e1 = els[i]; var e2 = els[j];
                            if (e1.group == e2.group) continue;
                            if (e1.group == "watchbar" || e2.group == "watchbar")
                            {
                                // WATCH's bottom bar: nothing the lesson draws goes into it but its own mark and the corners
                                var other = e1.group == "watchbar" ? e2 : e1;
                                if (!other.hard || other.group == "watch" || other.group == "watchword" || other.group == "brackets" || other.group.StartsWith("pad")) continue;
                                // (what sits on a fighter, the ring on the man, a hold or a draw from the hero, overlaps the bar as his feet do)
                                if (other.name == "guide TapMan" || other.name == "guide HoldMan" || other.name == "guide HoldSelf" || other.name == "guide DrawOut") continue;
                            }
                            else if (!e1.hard || !e2.hard)
                            {
                                var other = e1.hard ? e1 : e2;
                                if (other.group.StartsWith("pad") || other.group == "guide" || other.group == "keep" || other.group == "brackets") continue;
                            }
                            checks++;
                            if (L.OverlapArea(e1.r, e2.r) > 1f) Fail($"{Kind(e1)} × {Kind(e2)}", $"{at} · {title} · step {step} {mode} · hero {hx}w/{cy}h");
                        }
                    // on screen (the safe area for everything the thumb or the eye needs)
                    foreach (var e in els)
                    {
                        if (!e.hard) continue;
                        checks++;
                        var sa = v.Safe;
                        if (e.r.xMin < sa.xMin - 0.5f || e.r.xMax > sa.xMax + 0.5f || e.r.yMin < sa.yMin - 0.5f || e.r.yMax > sa.yMax + 0.5f)
                            Fail($"{Kind(e)} outside the safe area", $"{at} · {title} · step {step} {mode} · hero {hx}w/{cy}h · {e.r}");
                    }
                    // the steps never on the man's ring
                    if (step >= 0 && (steps[step].g == L.Gest.TapMan || steps[step].g == L.Gest.HoldMan))
                    { checks++; if (L.OverlapArea(S.area, L.Square(man, L.ReticleR(v) * 1.5f)) > 0f) Fail("steps on the man's ring", $"{at} · {title}"); }
                }
            }
        }
        Console.WriteLine($"{scenarios} screens laid out, {checks} checks, aspects {string.Join(" ", aspects)} × phone/desktop × notch none/left/right × 3 fighter spots × {lessons.Count} lessons × every lit step × WATCH/guided/frozen/alone");
        if (failures.Count == 0) { Console.WriteLine("no overlaps, nothing off the safe area, every title, step and stamp fits"); return 0; }
        foreach (var kv in failures.OrderByDescending(k => k.Value.n)) Console.WriteLine($"FAIL {kv.Key}: {kv.Value.n}   e.g. {kv.Value.example}");
        return 1;
    }

    static string Kind(El e) => e.name.StartsWith("words") ? "words by the control" : e.name.StartsWith("step icon") ? "step icon" : e.name.StartsWith("step words") ? "step words" : e.name;
}
