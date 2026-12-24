using System.Collections.Generic;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>A thing let go of, whatever its shape: it falls, meets the floor under it and ends lying flat on it.
    /// A sheet (the door-man's iron) lands on its lower edge, turns a little and tips over like a door off its hinges,
    /// clangs, rocks once or twice and lies on its face; a small thing (a knife, a crowbar, a pistol) tumbles, clatters
    /// and lies on its side. It measures its own meshes, so what rests on the floor is its real face. (It used to be
    /// given one fixed rotation at the end, whatever it was.)</summary>
    public class ShieldFall : MonoBehaviour
    {
        public Vector3 velocity;

        const float G = 18f, MaxLying = 10;
        static readonly List<ShieldFall> lying = new List<ShieldFall>();

        bool ready, sheet, rest;
        static int count;
        float lift;                         // a second sheet down on the first: a hair higher, never in one plane with it (they'd flicker)
        int impacts;
        float recheckAt;
        Quaternion q0;
        Vector3 centre;                     // the box's middle in the object's own frame, its scale taken in
        Vector3 nl, ul;                     // its thin and its long axis, own frame
        float hN, hU, hW;                   // half sizes along them (and across)

        /// <summary>Everything dropped is cleared away (a new round on the same floor, with the bodies).</summary>
        public static void ClearAll()
        {
            foreach (var f in lying) if (f != null) Destroy(f.gameObject);
            lying.Clear();
        }

        void OnDestroy() { lying.Remove(this); }

        void Update()
        {
            Step(Mathf.Min(Time.deltaTime, 0.05f));
        }

        /// <summary>Down and still at once (the scene has skipped past its fall).</summary>
        public void Settle() { for (int i = 0; i < 300 && !rest; i++) Step(0.02f); }

        void Step(float dt)
        {
            if (dt <= 0f) return;
            if (!ready) Begin();
            if (rest)
            {
                // what it lay on is gone (a pane of glass, a crate): down again
                if (Time.time < recheckAt) return;
                recheckAt = Time.time + 0.5f;
                var under = sheet ? edge : at;
                if (under.y - (sheet ? 0f : hN) - Floor(under) < 0.25f) return;
                rest = false;
                velocity = Vector3.zero;
                if (sheet) grounded = false; else StartHop();
            }
            if (sheet) Sheet(dt); else Small(dt);
        }

        void Begin()
        {
            ready = true;
            lying.RemoveAll(f => f == null);
            lying.Add(this);
            if (lying.Count > MaxLying && lying[0] != this)
            {
                var old = lying[0];
                lying.RemoveAt(0);
                old.enabled = false;
                old.gameObject.AddComponent<BodySink>();
            }
            Measure();
            lift = count++ % 4 * 0.014f;
            q0 = transform.rotation;
            var c = transform.position + q0 * centre;
            sheet = hN < 0.25f * Mathf.Min(hU, hW) && hU > 0.35f;
            if (sheet) BeginSheet(c); else { at = c; StartHop(); }
        }

        /// <summary>Its box from its meshes: the thinnest side is the one it will lie on; of the other two, a sheet's
        /// long axis is the one standing up now, a small thing's the longer.</summary>
        void Measure()
        {
            var s = transform.lossyScale;
            Vector3 lo = Vector3.one * 1e9f, hi = -lo;
            foreach (var mf in GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var b = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var p = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    p = Vector3.Scale(transform.InverseTransformPoint(mf.transform.TransformPoint(p)), s);
                    lo = Vector3.Min(lo, p);
                    hi = Vector3.Max(hi, p);
                }
            }
            if (lo.x > hi.x) { lo = Vector3.one * -0.05f; hi = -lo; }
            centre = (lo + hi) * 0.5f;
            var h = (hi - lo) * 0.5f;
            int n = h.x <= h.y && h.x <= h.z ? 0 : h.y <= h.z ? 1 : 2;
            int a = (n + 1) % 3, c = (n + 2) % 3;
            bool aUp = h[n] < 0.25f * Mathf.Min(h[a], h[c])
                ? Mathf.Abs((transform.rotation * Axis(a)).y) >= Mathf.Abs((transform.rotation * Axis(c)).y)
                : h[a] >= h[c];
            int u = aUp ? a : c, w = aUp ? c : a;
            nl = Axis(n); ul = Axis(u);
            hN = h[n]; hU = h[u]; hW = h[w];
        }

        static Vector3 Axis(int i) => i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;

        void Place(Vector3 c, Quaternion q)
        {
            transform.rotation = q;
            transform.position = c - q * centre;
        }

        static bool FloorAt(Vector3 p, float up, out float y)
        {
            var o = p + Vector3.up * up;
            o.y = Mathf.Min(o.y, Fighter.ProbeCeiling);
            bool hit = Physics.Raycast(o, Vector3.down, out var h, 40f, ~0, QueryTriggerInteraction.Ignore);
            y = hit ? h.point.y : 0f;
            return hit;
        }

        static float Floor(Vector3 p) { FloorAt(p, 0.3f, out float y); return y; }

        static bool Blocked(Vector3 from, Vector3 dir, float len) =>
            Physics.Raycast(from, dir, len, ~0, QueryTriggerInteraction.Ignore);

        // ---------------------------------------------------------------- a sheet: on its edge, then over

        Vector3 edge;                       // the middle of the lower edge it tips over
        Vector3 fallDir, faceDir;           // the way it goes down; the way its face looks before it has turned there
        float nose, tilt, spin, age, edgeZ0, edgeZ1;
        bool grounded, knocked;

        void BeginSheet(Vector3 c)
        {
            if ((q0 * ul).y < 0f) ul = -ul;
            tilt = Mathf.Min(0.5f, Vector3.Angle(q0 * ul, Vector3.up) * Mathf.Deg2Rad);
            spin = 1.1f;
            var foot = c - q0 * ul * hU;
            foot.y = Mathf.Max(foot.y, Floor(foot));
            fallDir = PickFall(foot);
            var f = q0 * nl;
            f.y = 0f;
            faceDir = f.sqrMagnitude > 1e-4f ? f.normalized : fallDir;
            if (Vector3.Dot(faceDir, fallDir) < 0f) { nl = -nl; faceDir = -faceDir; }
            Axes(0f, out var up, out var n);
            edge = c - up * hU + n * hN;
            edgeZ0 = edge.z;
            edgeZ1 = edge.z + fallDir.z * 0.3f;
        }

        /// <summary>The way with room for it: towards the camera if the floor is there and level (clear of the lane, the
        /// man who held it and the hero), else along the lane, up a stair rather than down it, else away.</summary>
        Vector3 PickFall(Vector3 foot)
        {
            float side = velocity.x >= 0f ? 1f : -1f, best = 1e9f;
            var pick = Vector3.back;
            bool on = FloorAt(foot, 0.3f, out float h0);
            var dirs = new[] { Vector3.back, new Vector3(-side, 0f, 0f), new Vector3(side, 0f, 0f), Vector3.forward };
            for (int i = 0; i < dirs.Length; i++)
            {
                var d = dirs[i];
                var across = new Vector3(d.z, 0f, d.x) * (hW * 0.9f);
                var b = new Vector3(foot.x, h0, foot.z) + (d.x == 0f ? d * 0.3f : Vector3.zero);
                float cost = i * 0.05f, len = hU * 2f;
                foreach (float y in new[] { 0.3f, 1.0f })
                    if (Blocked(b + Vector3.up * y, d, len + 0.1f)) cost += 3f;
                for (int k = 1; k <= 4; k++)
                    for (int s = -1; s <= 1; s++)
                    {
                        bool hit = FloorAt(b + d * (len * k / 4f) + across * s, 0.9f, out float y);
                        if (on && !hit) { cost += 2f; continue; }
                        float dy = y - h0;
                        if (Mathf.Abs(dy) > 0.06f) cost += dy > 0f ? dy : Mathf.Min(2f, -dy * 3f);
                    }
                // along the lane: not down through the hero, nor over a man, if the other way is free
                if (d.x != 0f)
                {
                    bool InWay(Fighter m) => m != null && Mathf.Abs(m.transform.position.y - h0) < 1f && (m.transform.position.x - foot.x) * d.x > 0f && (m.transform.position.x - foot.x) * d.x < len + 0.3f;
                    if (InWay(AttackTokens.Hero)) cost += 1.5f;
                    foreach (var e in Enemy.All) if (InWay(e)) { cost += 0.6f; break; }
                }
                if (cost < best) { best = cost; pick = d; }
            }
            return pick;
        }

        // the walls across the lane that have a doorway in it and no collider (build_home_set.py DOORS1, DOORS2; the
        // garden's back fence): in front of the lane a sheet has to come down on one side of them or the other
        static readonly float[] HomeDown = { 3f, 9f, 15f, 25f }, HomeUp = { 14f, 22f }, ParkGate = { ParkPlan.GateX }, None = { };
        static float[] CrossWalls(float y) =>
            LevelLayout.Kind == LayoutKind.Home ? (y > HomePlan.Floor2 - 0.5f ? HomeUp : HomeDown) : LevelLayout.Kind == LayoutKind.Park ? ParkGate : None;

        /// <summary>Where along the lane it can lie clear of those walls, nearest to where it is.</summary>
        float ClearX(float x)
        {
            if (fallDir.z == 0f) return x;
            float need = hW + 0.15f;
            foreach (float w in CrossWalls(edge.y))
                if (Mathf.Abs(x - w) < need) return w + (x - w >= 0f ? need : -need);
            return x;
        }

        /// <summary>Its long axis and the way its face looks, at this tilt and this far through its turn.</summary>
        void Axes(float turned, out Vector3 up, out Vector3 n)
        {
            var d = Vector3.Slerp(faceDir, fallDir, turned);
            d.y = 0f;
            d.Normalize();
            up = Vector3.up * Mathf.Cos(tilt) + d * Mathf.Sin(tilt);
            n = d * Mathf.Cos(tilt) - Vector3.up * Mathf.Sin(tilt);
        }

        /// <summary>How far over it can go: flat, or leaning on the highest thing under it (a stair's edges, a crate).</summary>
        float FlatTilt(Vector3 d)
        {
            float a = 0f;
            float h0 = Floor(edge);
            for (int k = 1; k <= 6; k++)
            {
                float s = hU * 2f * k / 6f;
                FloorAt(edge + d * s, 0.9f, out float y);
                a = Mathf.Max(a, Mathf.Atan2(y - h0, s));
            }
            return Mathf.PI * 0.5f - Mathf.Min(a, 1.2f);
        }

        void Sheet(float dt)
        {
            age += dt;
            float turned = Mathf.SmoothStep(0f, 1f, age / 0.5f);
            // the lower edge: through the air, then on the floor, sliding to a stop
            if (Mathf.Abs(velocity.x) > 0.01f)
            {
                float dir = Mathf.Sign(velocity.x), step = velocity.x * dt;
                if (Blocked(new Vector3(edge.x, edge.y + 0.4f, edge.z), new Vector3(dir, 0f, 0f), hW * 0.6f + Mathf.Abs(step))) { velocity.x *= -0.25f; step = 0f; }
                edge.x += step;
            }
            float clear = ClearX(edge.x);
            edge.x = Mathf.MoveTowards(edge.x, clear, 2f * dt);
            edge.z = Mathf.Lerp(edgeZ0, edgeZ1, turned);
            float floor = Floor(edge);
            if (grounded && edge.y - floor > 0.25f) grounded = false;
            if (!grounded)
            {
                velocity.y -= G * dt;
                edge.y += velocity.y * dt;
                if (edge.y <= floor && velocity.y < 0f)
                {
                    edge.y = floor;
                    grounded = true;
                    if (-velocity.y > 1.2f) Clang(knocked ? 0.8f : 0.4f, knocked ? 0.7f : 0.95f);
                    velocity.y = 0f;
                }
            }
            else
            {
                edge.y = Mathf.MoveTowards(edge.y, floor, 3f * dt);
                velocity.x = Mathf.MoveTowards(velocity.x, 0f, 7f * dt);
            }
            // over it goes: a plank falling about its foot, faster the further over it is
            if (grounded) spin += 0.55f * G / Mathf.Max(0.3f, hU) * Mathf.Sin(tilt) * dt;
            tilt += spin * dt;
            Axes(turned, out var up, out var n);
            var dNow = new Vector3(up.x, 0f, up.z).normalized;
            float flat = tilt > 0.6f ? FlatTilt(dNow) : Mathf.PI * 0.5f;
            // a flight of steps: the floor's collider is a ramp under the treads, their noses a riser (0.2) above it
            float slope = Mathf.PI * 0.5f - flat;
            nose = Mathf.MoveTowards(nose, slope > 0.12f ? 0.2f * Mathf.Cos(slope) : 0f, 1.2f * dt);
            if (tilt >= flat)
            {
                bool first = !knocked;
                knocked = true;
                tilt = Mathf.Max(flat, tilt - spin * dt * 2f);              // (the floor under it rises as it slides: no jump)
                if (tilt - flat < 0.02f) tilt = flat;
                if (grounded)
                {
                    if (first) { Clang(1f, 0.7f); velocity.x += fallDir.x * 0.5f; }
                    else if (spin > 0.5f) Clang(0.35f, 0.85f);
                    spin = spin > 0.45f && impacts < 4 ? -spin * (first ? 0.24f : 0.32f) : 0f;
                    impacts++;
                }
                else spin = 0f;
                if (grounded && spin == 0f && tilt == flat && turned >= 1f && edge.x == clear && Mathf.Abs(velocity.x) < 0.01f && Mathf.Abs(edge.y - floor) < 0.002f)
                    { rest = true; recheckAt = Time.time + 0.5f; }
                Axes(turned, out up, out n);
            }
            var q = Quaternion.LookRotation(n, up) * Quaternion.Inverse(Quaternion.LookRotation(nl, ul));
            if (age < 0.15f) q = Quaternion.Slerp(q0, q, age / 0.15f);
            Place(edge + up * hU - n * hN + Vector3.up * (lift * Mathf.Clamp01(tilt)) - n * nose, q);
        }

        // ---------------------------------------------------------------- a small thing: end over end, then on its side

        Vector3 at;
        Quaternion hopFrom, hopTo;
        float hopT, hopU, hopTurns;
        bool sliding;

        void StartHop()
        {
            hopFrom = transform.rotation;
            var n = hopFrom * nl;
            var l = hopFrom * ul;
            if (n.y < 0f) nl = -nl;
            l.y = 0f;
            if (l.sqrMagnitude < 0.05f) l = new Vector3(velocity.x >= 0f ? 1f : -1f, 0f, -0.4f);
            hopTo = Quaternion.LookRotation(Vector3.up, l.normalized) * Quaternion.Inverse(Quaternion.LookRotation(nl, ul));
            float drop = Mathf.Max(0f, at.y - Floor(at) - hN);
            hopT = Mathf.Max(0.05f, (velocity.y + Mathf.Sqrt(velocity.y * velocity.y + 2f * G * drop)) / G);
            hopU = 0f;
            hopTurns = impacts == 0 && hopT > 0.3f ? (velocity.x >= 0f ? -360f : 360f) : 0f;
            sliding = false;
        }

        void Small(float dt)
        {
            if (Mathf.Abs(velocity.x) > 0.01f)
            {
                float step = velocity.x * dt;
                if (Blocked(at + Vector3.up * 0.05f, new Vector3(Mathf.Sign(step), 0f, 0f), 0.1f + Mathf.Abs(step))) { velocity.x *= -0.3f; step = 0f; }
                at.x += step;
            }
            at.z += velocity.z * dt;
            float floor = Floor(at);
            if (sliding)
            {
                velocity.x = Mathf.MoveTowards(velocity.x, 0f, 6f * dt);
                velocity.z = Mathf.MoveTowards(velocity.z, 0f, 6f * dt);
                if (at.y - hN - floor > 0.2f) { velocity.y = 0f; StartHop(); return; }
                at.y = Mathf.MoveTowards(at.y, floor + hN, 2f * dt);
                Place(at, hopTo);
                if (velocity.x == 0f && velocity.z == 0f && Mathf.Abs(at.y - floor - hN) < 0.001f) { rest = true; recheckAt = Time.time + 0.5f; }
                return;
            }
            hopU = Mathf.Min(1f, hopU + dt / hopT);
            velocity.y -= G * dt;
            at.y += velocity.y * dt;
            var q = Quaternion.Slerp(hopFrom, hopTo, hopU);
            if (hopTurns != 0f) q = Quaternion.AngleAxis(hopTurns * hopU, Vector3.forward) * q;
            else if (impacts > 0) q = Quaternion.AngleAxis(14f / impacts * Mathf.Sin(hopU * Mathf.PI), hopTo * ul) * q;      // rocking as it hops
            // no corner of it under the floor
            var w = Vector3.Cross(nl, ul);
            float low = Mathf.Abs((q * nl).y) * hN + Mathf.Abs((q * ul).y) * hU + Mathf.Abs((q * w).y) * hW;
            if (at.y - low < floor)
            {
                at.y = floor + low;
                if (hopU >= 1f)
                {
                    float hit = -velocity.y;
                    impacts++;
                    Clang(impacts == 1 ? 0.8f : 0.3f, impacts == 1 ? 1.1f : 1.3f);
                    velocity.x *= 0.5f;
                    velocity.z *= 0.4f;
                    velocity.y = hit * 0.28f;
                    if (velocity.y > 0.5f && impacts < 3) { transform.rotation = q; StartHop(); }
                    else { velocity.y = 0f; sliding = true; }
                }
            }
            Place(at, q);
        }

        void Clang(float volume, float pitch) => Sound.Play(Sfx.MetalClang, volume, transform.position, pitch);
    }
}
