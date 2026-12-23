using System.Collections.Generic;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>What every cutscene leans on to keep its people in the picture: the real middle of a head, a face shot that finds
    /// a side nobody is standing on, and a stage cleared of the last fight's bodies and drums before a scene plays there.</summary>
    public partial class StoryIntro
    {
        /// <summary>The middle of a head ball. (The head bone starts at the neck: aimed at that, a close shot cut the head off
        /// under the bars, all through the game.)</summary>
        static Transform HeadMid(ClipPlayer body)
        {
            var hd = body != null ? body.Bone("head") : null;
            if (hd == null) return null;
            var mid = hd.Find("HeadMid");
            if (mid != null) return mid;
            // (a scene built before FighterFactory put one there: as BuildEyes measures it, near enough)
            mid = new GameObject("HeadMid").transform;
            mid.SetParent(hd, false);
            mid.position = hd.position + hd.up * 0.19f * Mathf.Abs(hd.lossyScale.y);
            return mid;
        }

        /// <summary>The head's own bone (what's tied or carried on it goes by this).</summary>
        static Transform HeadBone(Enemy e)
        {
            var hd = e != null && e.body != null ? e.body.Bone("head") : null;
            return hd != null ? hd : e != null ? e.transform : null;
        }

        /// <summary>The way a face looks, level: from the middle of the head to between the eyes.</summary>
        static Vector3 GazeOf(Fighter f)
        {
            var mid = f != null ? HeadMid(f.body) : null;
            if (mid != null && f.eyes != null && f.eyes.Length > 1 && f.eyes[0] != null && f.eyes[1] != null)
            {
                var g = (f.eyes[0].position + f.eyes[1].position) * 0.5f - mid.position;
                g.y = 0f;
                if (g.magnitude > 0.05f * Mathf.Abs(mid.lossyScale.y)) return g.normalized;
            }
            return f != null ? Vector3.right * f.Facing : Vector3.right;
        }

        class FacePick { public int frame = -9; public Vector3 dir; }
        readonly Dictionary<Fighter, FacePick> facePicks = new Dictionary<Fighter, FacePick>();

        /// <summary>A shot of someone's face, three quarters on, from `dist`: of the sides it could be seen from, the clearest, with no
        /// one else, no drum and no crate before the lens or across him. Picked as the shot begins and kept while it lasts (it goes
        /// with his head). `anySide`: from the back of the set too, where there's something to see there (the roof).</summary>
        CineCam.Shot FaceOf(Fighter f, float dist, float fov, bool anySide = false)
        {
            var mid = f != null ? HeadMid(f.body) : null;
            if (mid == null) return new CineCam.Shot(hero.transform.position + new Vector3(0f, 1.2f, -3f), hero.transform.position + Vector3.up, fov);
            var H = mid.position;
            if (!facePicks.TryGetValue(f, out var pick)) facePicks[f] = pick = new FacePick();
            if (Time.frameCount > pick.frame + 2)
            {
                var gaze = GazeOf(f);
                float best = float.MaxValue;
                foreach (float a in new[] { 38f, -38f, 55f, -55f, 24f, -24f, 72f, -72f, 90f, -90f })
                    foreach (float up in new[] { 0f, 0.22f, -0.16f, 0.5f })
                    {
                        var dir = (Quaternion.AngleAxis(a, Vector3.up) * gaze + Vector3.up * up).normalized;
                        float s = Mathf.Abs(Mathf.Abs(a) - 38f) * 0.012f + Mathf.Abs(up) * 0.9f + FaceBlocked(f, H + dir * dist, H);
                        if (!anySide && dir.z > 0.12f) s += 6f;                   // the sets are open to the front only
                        if (s < best) { best = s; pick.dir = dir; }
                    }
            }
            pick.frame = Time.frameCount;
            return new CineCam.Shot(H + pick.dir * dist, H + Vector3.down * 0.03f, fov);
        }

        /// <summary>How much stands between a lens and a head: whole blocks count 3 and more, a body crowding the line a little.</summary>
        float FaceBlocked(Fighter of, Vector3 lens, Vector3 H)
        {
            float s = lens.y < of.transform.position.y + 0.12f ? 4f : 0f;
            void Ball(Vector3 p, float r)
            {
                var ab = H - lens;
                float t = Mathf.Clamp(Vector3.Dot(p - lens, ab) / ab.sqrMagnitude, 0f, 0.9f);
                float d = (p - (lens + ab * t)).magnitude;
                if (d < r + 0.04f) s += 3f + (1f - t) * 3f;                          // (nearer the lens, it fills more of it)
                else if (d < r + 0.25f * (1f - t) + 0.12f) s += 0.7f;
                if ((p - lens).magnitude < r + 0.25f) s += 5f;
            }
            void Body(Fighter g, bool head)
            {
                float k = Mathf.Abs(g.transform.lossyScale.y);
                if (head) { var m = HeadMid(g.body); if (m != null) Ball(m.position, 0.21f * k); }
                foreach (var n in new[] { "chest", "hips", "hand.L", "hand.R", "shin.L", "shin.R" })
                {
                    var b = g.body != null ? g.body.Bone(n) : null;
                    if (b != null) Ball(b.position, (n == "chest" || n == "hips" ? 0.16f : 0.08f) * k);
                }
            }
            // (his own arms too, a forearm thrown across the face)
            foreach (var n in new[] { "hand.L", "hand.R", "forearm.L", "forearm.R" })
            {
                var b = of.body.Bone(n);
                if (b != null) Ball(b.position, 0.07f);
            }
            if (of != hero) Body(hero, true);
            foreach (var e in Enemy.All)
                if (e != null && e != of && e.isActiveAndEnabled && (e.transform.position - of.transform.position).sqrMagnitude < 16f) Body(e, true);
            foreach (var d in OilDrum.All) if (d != null && d.isActiveAndEnabled) Ball(d.transform.position + Vector3.up * 0.35f, 0.45f);
            foreach (var c in Crate.All) if (c != null && c.isActiveAndEnabled) Ball(c.transform.position + Vector3.up * 0.3f, 0.45f);
            return s;
        }

        /// <summary>Before a scene plays where a fight has been: the last fight's men, drums and crates within `r` of it are gone (on the
        /// cut), so nobody plays it with a dead man through him, or a drum before his face. `keep`: the scene's own people.</summary>
        void ClearStage(float x, float r, params Enemy[] keep)
        {
            float y = hero != null ? hero.transform.position.y : 0f;
            foreach (var e in Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None))      // (the dead are off Enemy.All: the very ones lying there)
            {
                if (e == null || System.Array.IndexOf(keep, e) >= 0 ) continue;
                if (Mathf.Abs(e.transform.position.x - x) < r && Mathf.Abs(e.transform.position.y - y) < 1.5f) e.gameObject.SetActive(false);
            }
            foreach (var d in OilDrum.All.ToArray())
                if (d != null && Mathf.Abs(d.transform.position.x - x) < r && Mathf.Abs(d.transform.position.z) < 1.6f && Mathf.Abs(d.transform.position.y - y) < 1.5f) d.gameObject.SetActive(false);
            foreach (var c in Crate.All.ToArray())
                if (c != null && Mathf.Abs(c.transform.position.x - x) < r && Mathf.Abs(c.transform.position.z) < 1.6f && Mathf.Abs(c.transform.position.y - y) < 1.5f) c.gameObject.SetActive(false);
        }
    }
}
