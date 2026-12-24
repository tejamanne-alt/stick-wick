using System.Collections;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>Her ribbon goes back in her hair, on the last roof: he unwinds it from his wrist, draws it out between his hands, passes
    /// it over her to the back of her head, brings the ends together there and pulls the bow tight. His hands do it; the player's drag moves them.</summary>
    public partial class StoryIntro
    {
        Transform hairRibbon;                                   // on her head, from here to the end of the game

        /// <summary>The red ribbon, tied at the back of her head (every scene after the last roof).</summary>
        void TieRibbon()
        {
            if (wristBand != null) { Destroy(wristBand.gameObject); wristBand = null; }
            PutOnRibbon();
        }

        void PutOnRibbon()
        {
            if (maya == null || hairRibbon != null && hairRibbon.IsChildOf(maya.transform)) return;
            HerHead(out var mid, out float r, out var fwd, out var up);
            hairRibbon = Ribbon.Tied(HeadBone(maya), mid, r, fwd, up);
        }

        /// <summary>Her head as it is: its middle, its radius, the way she faces and up out of her crown.</summary>
        void HerHead(out Vector3 mid, out float r, out Vector3 fwd, out Vector3 up)
        {
            var hd = HeadBone(maya);
            var m = HeadMid(maya.body);
            mid = m != null ? m.position : hd.position;
            r = 0.2f * Mathf.Abs(maya.transform.lossyScale.y);
            fwd = GazeOf(maya);
            var e = maya.eyes;
            if (e != null && e.Length > 1 && e[0] != null && e[1] != null)
            {
                r = ((e[0].position - mid).magnitude + (e[1].position - mid).magnitude) * 0.5f;       // (they sit on the ball)
                var side = (e[1].position - e[0].position).normalized;
                var look = ((e[0].position + e[1].position) * 0.5f - mid).normalized;
                // square to her eyes, and as far above her gaze as they were put (BuildEyes)
                up = Vector3.Cross(side, look).normalized;
                if (Vector3.Dot(up, Vector3.up) < 0f) up = -up;
                look = Quaternion.AngleAxis(11.4f, Vector3.Cross(up, look)) * look;
                up = (up - look * Vector3.Dot(up, look)).normalized;
                fwd = look;
                return;
            }
            up = Vector3.up;
        }

        IEnumerator TieHerRibbon()
        {
            // on the cut she's an arm's length from him, not against his chest: room for his hands, and to see them
            maya.PuppetPose(hero.transform.position + new Vector3(-0.56f, 0f, -0.04f));
            yield return null;
            HerHead(out var mid, out float r, out var fwd, out var up);
            var turn = Quaternion.LookRotation(fwd, up);
            var knot = mid + turn * (Ribbon.Back(0f) * r * Ribbon.KnotOut);
            var bowSide = turn * (Ribbon.BowTurn * Vector3.right);
            var to = hero.transform.position - mid; to.y = 0f; to.Normalize();          // from her to him
            var z = Vector3.back;                                                        // the camera's side: his left hand's
            var rig = PuppetRig.On(hero.body);
            // his nearer hand is the one the camera sees: it stays on this side of her
            var near = rig.Near(hero.transform.position + Vector3.up + z);
            var far = rig.Other(near);
            Vector3 palmN = near.hand.position, palmF = far.hand.position;
            Vector3 startN = palmN, startF = palmF;
            // (the wrist is short of the palm)
            Vector3 Wrist(PuppetRig.Arm a, Vector3 palm) => palm - (palm - a.fore.position).normalized * 0.07f;
            near.To(() => Wrist(near, palmN), () => Vector3.down + to * 0.6f + z * 0.7f, 5f);
            far.To(() => Wrist(far, palmF), () => Vector3.down + to * 0.6f - z * 0.7f, 5f);
            var slack = new Ribbon.Slack();
            float shown = 0f, want = 0f, breath = 0f;
            Transform bow = null;
            float S(float a, float b) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, shown));
            float nearRight = Vector3.Dot(turn * Vector3.right, z) >= 0f ? 1f : -1f;
            var before = mid + to * (r + 0.13f) + Vector3.down * 0.05f;                 // in front of him, over her brow
            void Pose()
            {
                breath += StoryDt;
                float unwind = S(0f, 0.1f), draw = S(0.08f, 0.26f), lift = S(0.24f, 0.42f), lay = S(0.4f, 0.58f), cross = S(0.58f, 0.72f), pull = S(0.74f, 0.94f);
                // hands: together at his wrist; apart, the ribbon between them; up; down either side of her head; round behind it; out, tight
                var n1 = before + z * 0.05f; var f1 = before + z * 0.02f + Vector3.up * 0.03f;
                var n2 = before + z * 0.2f; var f2 = before - z * 0.2f;
                var n3 = mid + up * (r + 0.12f) + z * (r + 0.05f) - to * 0.03f; var f3 = mid + up * (r + 0.12f) - z * (r + 0.05f) - to * 0.03f;
                var n4 = mid + z * (r + 0.05f) + up * r * 0.1f - to * r * 0.35f; var f4 = mid - z * (r + 0.05f) + up * r * 0.1f - to * r * 0.35f;
                float nearBow = Vector3.Dot(bowSide, z) >= 0f ? 1f : -1f;
                // (each hand stays its own side of the knot: reaching for the middle, his arm went through her head)
                var n5 = knot + bowSide * nearBow * (r * 0.72f) - to * 0.01f; var f5 = knot - bowSide * nearBow * (r * 0.72f) - to * 0.01f;
                var n6 = knot + bowSide * nearBow * (r * 0.85f + 0.03f) - to * 0.03f; var f6 = knot - bowSide * nearBow * (r * 0.85f + 0.03f) - to * 0.03f;
                Vector3 Way(Vector3 s, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 e, Vector3 f)
                {
                    var v = Vector3.Lerp(s, a, unwind);
                    v = Vector3.Lerp(v, b, draw); v = Vector3.Lerp(v, c, lift); v = Vector3.Lerp(v, d, lay);
                    v = Vector3.Lerp(v, e, cross) + (cross > 0f && cross < 1f ? (v - mid).normalized * (Mathf.Sin(cross * Mathf.PI) * 0.07f) : Vector3.zero);
                    v = Vector3.Lerp(v, f, pull);
                    var off = v - mid;                                           // his hands go round her head
                    return lift > 0.5f && off.magnitude < r + 0.075f ? mid + off.normalized * (r + 0.075f) : v;
                }
                palmN = Way(startN, n1, n2, n3, n4, n5, n6);
                palmF = Way(startF, f1, f2, f3, f4, f5, f6);
                if (unwind > 0.6f && wristBand != null) { Destroy(wristBand.gameObject); wristBand = null; Sound.Play(Sfx.Cloth, 0.5f, palmN); }
                if (wristBand == null && lay < 1f)
                {
                    // between his hands: hanging in a curve, then over her and down behind her head
                    float sag = Mathf.Lerp(0.03f, 0.07f, draw) * (1f - lift * 0.6f);
                    Vector3 hN = Hold(near), hF = Hold(far);
                    slack.Draw(u =>
                    {
                        var line = Vector3.Lerp(hN, hF, u) + Vector3.down * (4f * u * (1f - u) * sag);
                        var over = mid + turn * Ribbon.Back(Mathf.Lerp(75f, -75f, u) * nearRight) * (r * 1.03f);
                        float end = Mathf.Clamp01(Mathf.Min(u, 1f - u) * 7f);
                        var at = Vector3.Lerp(line, over, lay * end);
                        var d = at - mid;                                         // (round her head, never through it)
                        return lift > 0.5f && d.magnitude < r * 1.03f ? mid + d.normalized * (r * 1.03f) : at;
                    }, u =>
                    {
                        return Vector3.Slerp((up - to * 0.5f).normalized, turn * Ribbon.Back(Mathf.Lerp(75f, -75f, u) * nearRight), lay);
                    }, r * 0.27f);
                }
                if (lay >= 1f)
                {
                    if (hairRibbon == null) { PutOnRibbon(); if (hairRibbon != null) { bow = hairRibbon.Find("RibbonBow"); Sound.Play(Sfx.Cloth, 0.6f, mid); } }
                    // the two ends brought together behind her; then the loops drawn out of the knot, small to full, a last tug
                    float grow = pull <= 0f ? 0f : Mathf.Lerp(0.12f, 1f, pull) + 0.07f * Mathf.Sin(Mathf.Clamp01(Mathf.InverseLerp(0.9f, 1f, shown)) * Mathf.PI);
                    if (bow != null) { bow.gameObject.SetActive(grow > 0f); if (grow > 0f) bow.localScale = Vector3.one * grow; }
                    if (grow <= 0f)
                    {
                        Vector3 hN = Hold(near), hF = Hold(far);
                        slack.Draw(u => u < 0.5f ? Vector3.Lerp(hN, knot, u * 2f) - to * (0.03f * Mathf.Sin(u * 2f * Mathf.PI)) : Vector3.Lerp(knot, hF, u * 2f - 1f) - to * (0.03f * Mathf.Sin((u * 2f - 1f) * Mathf.PI)),
                            u => -to, r * 0.24f);
                    }
                    else slack.Hide();
                }
            }
            Vector3 Hold(PuppetRig.Arm a) => a.hand.position + (a.hand.position - a.fore.position).normalized * 0.07f;
            // past her shoulder to him: his face, his hands either side of her head, the storm's glow behind
            var at = Vector3.Lerp(mid, HeroHead(), 0.42f) + Vector3.up * 0.02f;
            var from = new Vector3(-1.25f, 0.16f, -1.45f).normalized;
            System.Func<float, CineCam.Shot> shot = u => Glow(Static(at + from * Mathf.Lerp(2.05f, 1.85f, u), at, 30f), 1.7f, 5.2f, 3.4f, at + Vector3.up * 0.25f);
            // his hands follow the drag at the pace of hands, however fast the thumb is
            bool asking = true;
            StartCoroutine(HoldWhile(() => asking, () =>
            {
                shown = Mathf.MoveTowards(shown, want * 0.94f, StoryDt / 3.4f);
                Pose();
                Cine(shot(Mathf.Clamp01(shown)));
            }));
            yield return DragTo("TIE HER RIBBON", Vector2.up, p => want = Mathf.Max(want, p), knot);
            want = 1f;
            while (shown < 0.935f) yield return null;
            asking = false;
            yield return null;
            Sound.Play(Sfx.Cloth, 0.8f, knot);
            Sound.Play(Sfx.MusicNote, 0.5f);
            for (; shown < 1f;) { shown = Mathf.MoveTowards(shown, 1f, StoryDt / 6f); Pose(); Cine(shot(shown)); yield return null; }
            if (bow != null) bow.localScale = Vector3.one;
            slack.Destroy();
            // his hands down to her shoulders; she looks up at him
            near.To(() => Wrist(near, mid + z * (r * 0.8f) + Vector3.down * (r + 0.09f)), () => Vector3.down + to * 0.6f + z * 0.7f, 5f);
            far.To(() => Wrist(far, mid - z * (r * 0.8f) + Vector3.down * (r + 0.09f)), () => Vector3.down + to * 0.6f - z * 0.7f, 5f);
            Vector3 lastN = palmN, lastF = palmF;
            float down = 0f;
            near.target = () => Wrist(near, Vector3.Lerp(lastN, mid + z * (r * 0.8f) + Vector3.down * (r + 0.09f), Mathf.SmoothStep(0f, 1f, down)));
            far.target = () => Wrist(far, Vector3.Lerp(lastF, mid - z * (r * 0.8f) + Vector3.down * (r + 0.09f), Mathf.SmoothStep(0f, 1f, down)));
            var mRig = PuppetRig.On(maya.body);
            mRig.nod = -14f;
            yield return Cut(3.0f, u => Glow(Static(Vector3.Lerp(at, mid + up * 0.06f, 0.6f * CineCam.Ease(u)) + from * Mathf.Lerp(1.85f, 1.5f, CineCam.Ease(u)), Vector3.Lerp(at, mid + up * 0.06f, 0.6f * CineCam.Ease(u)), 30f), 1.7f, 5.2f, 3.4f, at + Vector3.up * 0.25f), 0.008f,
                u => down = Mathf.Clamp01(u * 2.6f));
            mRig.nod = 0f;
        }
    }
}
