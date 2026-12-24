using System.Collections.Generic;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>Maya's red ribbon, the game's one red, as cloth wherever it appears: thin satin sheets (Shaders/Ribbon) gathered into
    /// pleats at the knot, loops that puff and droop, a band drawn tight round the middle, and tails that really hang: they swing
    /// as she moves, blow in the wind and lie against her head.
    ///   Tied(head...)           at the back of her head
    ///   Bow(parent, size)       a bow alone
    ///   WristBand(forearm)      wound twice round his wrist, a small bow on top (chapter 4 on)
    ///   Lying(position)         dropped in the wet grass by the swings, crumpled, a loose end trailing
    ///   Slack                   a loose length of it, between two hands</summary>
    public static class Ribbon
    {
        static Material cloth;

        static Material Cloth()
        {
            if (cloth == null)
            {
                var sh = Resources.Load<Shader>("Shaders/Ribbon");
                cloth = new Material(sh != null ? sh : Shader.Find("Unlit/Color")) { name = "RibbonCloth", color = new Color(0.74f, 0.05f, 0.07f) };
            }
            return cloth;
        }

        /// <summary>One line across the cloth: its middle, the way its width runs, the way its face looks, how wide, how deep its
        /// pleats, how much light gets to it.</summary>
        public struct Row
        {
            public Vector3 p, side, n;
            public float w, pleat, light;
        }

        const int Across = 11;

        public static Mesh NewSheet(Transform parent, string name)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            var m = new Mesh { name = name };
            g.AddComponent<MeshFilter>().sharedMesh = m;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = Cloth();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return m;
        }

        /// <summary>A sheet of cloth through its rows. `notch`: its far end cut in a V.</summary>
        public static void Fill(Mesh m, Row[] rows, bool notch)
        {
            int S = rows.Length, n = S * Across;
            bool fresh = m.vertexCount != n;
            var v = new Vector3[n]; var tan = new Vector4[n];
            var uv = new Vector2[n]; var col = new Color[n];
            float len = 0f;
            for (int i = 0; i < S; i++)
            {
                var r = rows[i];
                var along = (rows[Mathf.Min(S - 1, i + 1)].p - rows[Mathf.Max(0, i - 1)].p).normalized;
                if (i > 0) len += (r.p - rows[i - 1].p).magnitude;
                float cut = notch ? Mathf.Clamp01((i - (S - 4)) / 3f) * r.w * 0.55f : 0f;
                for (int k = 0; k < Across; k++)
                {
                    float x = k / (Across - 1f) * 2f - 1f;
                    // pleats gathered at the knot, opening out into a soft belly across the width
                    float fold = Mathf.Cos(x * Mathf.PI * 2.5f + 0.4f) * r.pleat + (1f - x * x) * r.w * 0.07f;
                    v[i * Across + k] = r.p + r.side * (x * r.w * 0.5f) + r.n * fold - along * (cut * (1f - Mathf.Abs(x)));
                    tan[i * Across + k] = new Vector4(along.x, along.y, along.z, 1f);
                    uv[i * Across + k] = new Vector2(k / (Across - 1f), len);
                    float dip = r.pleat > 1e-5f ? 0.86f + 0.14f * Mathf.Cos(x * Mathf.PI * 2.5f + 0.4f) : 1f;      // the bottoms of the folds
                    float l = r.light * dip;
                    col[i * Across + k] = new Color(l, l, l, 1f);
                }
            }
            if (fresh)
            {
                m.Clear();
                m.vertices = v;
                var t = new int[(S - 1) * (Across - 1) * 6];
                int o = 0;
                for (int i = 0; i + 1 < S; i++)
                    for (int k = 0; k + 1 < Across; k++)
                    {
                        int a = i * Across + k, b = a + Across;
                        t[o++] = a; t[o++] = b; t[o++] = a + 1;
                        t[o++] = a + 1; t[o++] = b; t[o++] = b + 1;
                    }
                m.triangles = t;
            }
            else m.vertices = v;
            m.tangents = tan;
            m.uv = uv;
            m.colors = col;
            m.RecalculateNormals();
            m.RecalculateBounds();
        }

        /// <summary>One loop of the bow, out from the knot along x (`s` = 1 or -1), its face to +z: out across the front, round, and
        /// back behind a little higher, so its inside shows; narrow and pleated in the knot, full at its end, drooping.</summary>
        static void Loop(Transform root, float s, float L, float W, float droop)
        {
            const int S = 27;
            var rows = new Row[S];
            for (int i = 0; i < S; i++)
            {
                float u = i / (S - 1f), a = u * Mathf.PI * 2f;
                float o = Mathf.Pow(0.5f - 0.5f * Mathf.Cos(a), 0.8f);                        // 0 in the knot, 1 at its end
                float open = Mathf.SmoothStep(0f, 1f, o / 0.7f);
                float back = Mathf.SmoothStep(0f, 1f, (u - 0.42f) / 0.3f);
                rows[i].p = new Vector3(s * L * o, L * (back * 0.13f * open - droop * o * o), L * 0.27f * Mathf.Sin(a) * (0.45f + 0.55f * o));
                rows[i].w = Mathf.Lerp(W * 0.36f, W, open) * (1f + 0.04f * Mathf.Sin(u * 17f + s));
                rows[i].side = Quaternion.Euler(0f, 0f, s * (-9f + 14f * back)) * Vector3.up;
                rows[i].p.z += L * 0.3f * o * o;                                             // its ends stand out from what it's tied to
                rows[i].pleat = L * 0.05f * Mathf.Pow(1f - o, 1.3f) + L * 0.008f * Mathf.Sin(u * 11f);
                rows[i].light = Mathf.Lerp(0.62f, 1f, open) * Mathf.Lerp(1f, 0.8f, back);
            }
            Face(rows, new Vector3(s * L * 0.55f, 0f, L * 0.12f));
            Fill(NewSheet(root, "Loop"), rows, false);
        }

        /// <summary>Each row's face: square to the cloth, outwards from `mid`.</summary>
        static void Face(Row[] r, Vector3 mid)
        {
            for (int i = 0; i < r.Length; i++)
            {
                var along = r[Mathf.Min(r.Length - 1, i + 1)].p - r[Mathf.Max(0, i - 1)].p;
                var n = Vector3.Cross(r[i].side, along).normalized;
                r[i].n = Vector3.Dot(n, r[i].p - mid) < 0f ? -n : n;
            }
            // (at the knot, where `mid` can't tell: as its neighbour)
            for (int i = r.Length / 2; i > 0; i--) if (Vector3.Dot(r[i - 1].n, r[i].n) < 0f) r[i - 1].n = -r[i - 1].n;
            for (int i = r.Length / 2; i + 1 < r.Length; i++) if (Vector3.Dot(r[i + 1].n, r[i].n) < 0f) r[i + 1].n = -r[i + 1].n;
        }

        /// <summary>The knot: a turn of the ribbon drawn tight round the middle, its folds running round it, a little askew.</summary>
        static void Knot(Transform root, float L, float W)
        {
            const int S = 21;
            var rows = new Row[S];
            var skew = Quaternion.Euler(0f, 0f, 7f);
            for (int i = 0; i < S; i++)
            {
                float a = i / (S - 1f) * Mathf.PI * 2f;
                rows[i].p = skew * new Vector3(0f, Mathf.Cos(a) * W * 0.27f, Mathf.Sin(a) * L * 0.17f);
                rows[i].side = skew * Vector3.right;
                rows[i].n = (skew * new Vector3(0f, Mathf.Cos(a), Mathf.Sin(a) * 1.3f)).normalized;
                rows[i].w = L * 0.3f * (1f + 0.1f * Mathf.Sin(a * 2f + 0.7f));
                rows[i].pleat = L * 0.016f;
                rows[i].light = 0.94f;
            }
            Fill(NewSheet(root, "Knot"), rows, false);
        }

        /// <summary>A bow. Its knot at the root, its face to local +z, loops out along x, two tails from under the knot. `loose`:
        /// they hang and blow (else there are none: Lying has its own). `skull`: what they lie against, and how big it is.</summary>
        public static Transform Bow(Transform parent, float size, bool loose = true, Transform skull = null, float skullR = 0f)
        {
            var root = new GameObject("RibbonBow").transform;
            if (parent != null) root.SetParent(parent, false);
            float W = size * 0.62f;
            Loop(root, 1f, size, W, 0.10f);
            Loop(root, -1f, size * 0.95f, W, 0.16f);
            Knot(root, size, W);
            if (loose)
                for (int i = 0; i < 2; i++)
                {
                    var t = root.gameObject.AddComponent<RibbonFlutter>();
                    t.Set(new Vector3(i == 0 ? -size * 0.07f : size * 0.09f, -size * 0.1f, -size * 0.02f), size * (i == 0 ? 1.7f : 1.4f), W * 0.62f, i, skull, skullR);
                }
            return root;
        }

        /// <summary>The bow at the back of a head, where hair would be tied, its tails hanging down behind. Nothing over the top or round
        /// the front. In metres whatever the head's scale; `mid`, `radius`, `fwd`, `up`: her head as it is now.</summary>
        public static Transform Tied(Transform head, Vector3 mid, float radius, Vector3 fwd, Vector3 up)
        {
            var root = new GameObject("RibbonTied").transform;
            root.SetParent(head, false);
            root.localScale = Vector3.one / Mathf.Max(0.01f, Mathf.Abs(head.lossyScale.x));
            root.position = mid;
            root.rotation = Quaternion.LookRotation(fwd, up);
            var bow = Bow(root, radius * 0.85f, true, root, radius * 1.03f);
            bow.localPosition = Back(0f) * (radius * KnotOut);
            bow.localRotation = BowTurn;
            return root;
        }

        /// <summary>Across the back of a head, in the head's own axes (x her right, y up, z the way she faces): 0 where the bow sits, positive
        /// degrees towards her right ear.</summary>
        public static Vector3 Back(float degrees) => Quaternion.AngleAxis(-degrees, Vector3.up) * BackMid;
        static readonly Vector3 BackMid = new Vector3(0f, 0.16f, -0.99f).normalized;
        /// <summary>How far out from the middle of her head the knot is, in head radii: against it.</summary>
        public const float KnotOut = 1.08f;
        /// <summary>The bow at the back: its face away from her head.</summary>
        public static readonly Quaternion BowTurn = Quaternion.LookRotation(BackMid, Vector3.up);

        /// <summary>Round his wrist: wound twice (round the forearm bone, whose length runs along local y), a small bow on top.</summary>
        public static Transform WristBand(Transform forearm)
        {
            var root = new GameObject("Ribbon").transform;
            root.SetParent(forearm, false);
            root.localPosition = new Vector3(0f, 0.16f, 0f);
            const int S = 57;
            const float r = 0.058f;
            var rows = new Row[S];
            for (int i = 0; i < S; i++)
            {
                float u = i / (S - 1f), a = u * Mathf.PI * 4f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                rows[i].p = d * (r + 0.002f * u) + Vector3.up * (Mathf.Lerp(-0.013f, 0.013f, u) + 0.002f * Mathf.Sin(a * 1.5f));
                rows[i].n = d;
                rows[i].side = Quaternion.AngleAxis(7f * Mathf.Sin(a * 0.5f), d) * Vector3.up;
                rows[i].w = 0.026f;
                rows[i].pleat = 0.0012f;
                rows[i].light = 0.94f;
            }
            Fill(NewSheet(root, "Band"), rows, false);
            var bow = Bow(root, 0.05f);
            bow.localPosition = new Vector3(r + 0.008f, 0f, 0f);
            bow.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.up);
            return root;
        }

        /// <summary>Dropped in the wet grass: the bow on its back, crushed, one end short, the other trailing off across the grass.</summary>
        public static Transform Lying(Vector3 at, float yaw)
        {
            var root = new GameObject("Ribbon").transform;
            root.position = at;
            root.rotation = Quaternion.Euler(0f, yaw, 0f);
            var bow = Bow(root, 0.085f, false);
            bow.localPosition = new Vector3(0f, 0.016f, 0f);
            bow.localRotation = Quaternion.Euler(-90f, 0f, 0f) * Quaternion.Euler(0f, 0f, 12f);
            bow.localScale = new Vector3(1f, 1f, 0.6f);
            Trail(root, new Vector3(0.01f, 0.008f, -0.02f), 40f, 0.27f, 1f);
            Trail(root, new Vector3(-0.01f, 0.007f, -0.02f), 118f, 0.12f, -1f);
            return root;
        }

        static void Trail(Transform root, Vector3 from, float heading, float len, float curl)
        {
            const int S = 21;
            var rows = new Row[S];
            var p = from;
            for (int i = 0; i < S; i++)
            {
                float u = i / (S - 1f);
                var d = Quaternion.Euler(0f, heading + curl * 38f * Mathf.Sin(u * 5.2f), 0f) * Vector3.right;
                if (i > 0) p += d * (len / (S - 1f));
                float lift = 0.011f * Mathf.Pow(Mathf.Sin(u * Mathf.PI * 2.4f), 2f) * (1f - 0.5f * u);      // it buckles up off the grass here and there
                rows[i].p = new Vector3(p.x, from.y * (1f - u) + 0.004f + lift, p.z);
                rows[i].side = Quaternion.AngleAxis(24f * Mathf.Sin(u * 7f + curl), d) * Vector3.Cross(Vector3.up, d);
                rows[i].n = Vector3.Cross(d, rows[i].side);
                rows[i].w = 0.034f * Mathf.Lerp(0.5f, 1f, u * 5f);
                rows[i].pleat = 0.003f * (1f - u);
                rows[i].light = 0.95f;
            }
            Fill(NewSheet(root, "Trail"), rows, true);
        }

        /// <summary>A loose length of it through points in the world (between his hands as he ties it).</summary>
        public class Slack
        {
            readonly GameObject go;
            readonly Mesh mesh;
            readonly Row[] rows = new Row[33];

            public Slack()
            {
                go = new GameObject("RibbonSlack");
                mesh = NewSheet(go.transform, "Slack");
            }

            /// <summary>`at(u)`: where it runs, 0 to 1; `face(u)`: roughly the way it looks there.</summary>
            public void Draw(System.Func<float, Vector3> at, System.Func<float, Vector3> face, float width)
            {
                go.SetActive(true);
                int S = rows.Length;
                for (int i = 0; i < S; i++) rows[i].p = at(i / (S - 1f));
                for (int i = 0; i < S; i++)
                {
                    float u = i / (S - 1f), end = Mathf.Min(u, 1f - u);
                    var along = (rows[Mathf.Min(S - 1, i + 1)].p - rows[Mathf.Max(0, i - 1)].p).normalized;
                    var side = Vector3.Cross(face(u), along);
                    if (side.sqrMagnitude < 1e-6f) side = i > 0 ? rows[i - 1].side : Vector3.up;
                    rows[i].side = side.normalized;
                    rows[i].n = Vector3.Cross(along, rows[i].side).normalized;
                    rows[i].w = width * Mathf.Lerp(0.45f, 1f, end * 8f);                    // bunched in his fingers
                    rows[i].pleat = width * 0.1f * Mathf.Clamp01(1f - end * 8f);
                    rows[i].light = 0.96f;
                }
                Fill(mesh, rows, false);
            }

            public void Hide() { if (go != null) go.SetActive(false); }
            public void Destroy() { if (go != null) Object.Destroy(go); }
        }
    }

    /// <summary>A loose tail of the ribbon: cloth hanging from the knot. It swings as she moves, blows in the wind, and lies against
    /// her head without going into it.</summary>
    [DefaultExecutionOrder(500)]
    public class RibbonFlutter : MonoBehaviour
    {
        /// <summary>How hard the wind blows (1 = a breeze; the blast's hot wind in the walk-out: 3).</summary>
        public static float Wind = 1f;

        /// <summary>How wide the tails stand apart (sideways for each metre down).</summary>
        const float Spread = 0.5f;
        const int N = 11;
        readonly Vector3[] p = new Vector3[N], q = new Vector3[N];
        readonly Ribbon.Row[] rows = new Ribbon.Row[N];
        Vector3 from;
        float len, width, skullR, seed;
        Transform skull;
        Mesh mesh;
        Transform sheet;
        bool started;

        public void Set(Vector3 at, float length, float w, int which, Transform skull, float skullR)
        {
            from = at; len = length; width = w; seed = which * 2.3f; this.skull = skull; this.skullR = skullR;
            mesh = Ribbon.NewSheet(transform, "Tail");
            sheet = transform.GetChild(transform.childCount - 1);
        }

        void LateUpdate()
        {
            if (mesh == null) return;
            float scale = Mathf.Abs(transform.lossyScale.x), step = len * scale / (N - 1);
            if (step < 1e-5f) return;
            var a = transform.TransformPoint(from);
            // (at the back of her head: down behind her, a little apart)
            var outward = skull != null ? skull.TransformDirection(new Vector3(seed > 0f ? -0.55f : 0.55f, -0.7f, -0.45f)).normalized
                : transform.TransformDirection(new Vector3(seed > 0f ? 0.5f : -0.5f, -0.6f, 0.35f)).normalized;
            // new here, or moved on a cut: it hangs already, settled
            bool jump = !started || (a - p[0]).sqrMagnitude > 0.16f;
            if (jump)
            {
                for (int i = 0; i < N; i++) p[i] = q[i] = a + (outward * Mathf.Min(1f, 2.5f / (i + 1f)) + Vector3.down).normalized * (step * i);
                started = true;
            }
            int turns = jump ? 40 : 1;
            float dt = jump ? 1f / 60f : Mathf.Min(Time.deltaTime, 1f / 30f);
            if (dt > 1e-5f)
                for (int n = 0; n < turns; n++) Step(a, outward, step, dt, Time.time + (jump ? (n - turns) * dt : 0f));
            Draw();
        }

        void Step(Vector3 a, Vector3 outward, float step, float dt, float time)
        {
            float w = Mathf.Max(0f, Wind);
            // it blows across the picture and a little towards it, in gusts, out of step with the other tail
            float gust = 0.55f + 0.45f * Mathf.Sin(time * 1.3f + seed) + 0.3f * Mathf.Sin(time * 3.7f + seed * 1.7f);
            // the two of them part from the knot as they hang, like a V upside down: the satin's own stiffness
            var apart = transform.right * ((seed > 0f ? 1f : -1f) * 7f * Spread);
            for (int i = 1; i < N; i++)
            {
                float u = i / (N - 1f);
                var blow = new Vector3(1.1f, 0.25f, -0.5f) * (w * w * 0.8f * gust);
                blow += new Vector3(0f, 0f, 1f) * (Mathf.Sin(time * (5f + 2f * w) - u * 5f + seed) * 1.6f * w);
                var v = (p[i] - q[i]) * Mathf.Exp(-3.2f * dt);
                q[i] = p[i];
                p[i] += v + (Vector3.down * 7f + apart + blow * u) * (dt * dt);
            }
            for (int k = 0; k < 5; k++)
            {
                p[0] = a;
                p[1] = Vector3.Lerp(p[1], a + (outward + Vector3.down * 0.5f).normalized * step, 0.5f);      // it leaves the knot stiffly
                for (int i = 0; i + 1 < N; i++)
                {
                    var d = p[i + 1] - p[i];
                    float m = d.magnitude;
                    if (m < 1e-6f) continue;
                    var fix = d * ((m - step) / m);
                    if (i == 0) p[1] -= fix; else { p[i] += fix * 0.5f; p[i + 1] -= fix * 0.5f; }
                }
                if (skull != null)
                    for (int i = 1; i < N; i++)
                    {
                        var d = p[i] - skull.position;
                        float r = skullR * 1.02f;
                        if (d.sqrMagnitude < r * r) { d = d.normalized * r; p[i] = skull.position + d; }
                        // and never across her face
                        var face = skull.forward;
                        float over = Vector3.Dot(d, face) - skullR * 0.12f;
                        if (over > 0f) p[i] -= face * over;
                    }
            }
        }

        void Draw()
        {
            float s = Mathf.Max(1e-4f, Mathf.Abs(sheet.lossyScale.x));
            var side = sheet.InverseTransformDirection(transform.right);
            for (int i = 0; i < N; i++) rows[i].p = sheet.InverseTransformPoint(p[i]);
            for (int i = 0; i < N; i++)
            {
                float u = i / (N - 1f);
                var along = (rows[Mathf.Min(N - 1, i + 1)].p - rows[Mathf.Max(0, i - 1)].p).normalized;
                if (skull != null)
                {
                    // flat to her head where it lies on it
                    var d = p[i] - skull.position;
                    float near = Mathf.Clamp01(1.5f - (d.magnitude - skullR) / (0.03f * s + 1e-4f));
                    if (near > 0f)
                    {
                        var flat = Vector3.Cross(sheet.InverseTransformDirection(d.normalized), along);
                        if (flat.sqrMagnitude > 1e-4f) side = Vector3.Slerp(side, Vector3.Dot(flat, side) < 0f ? -flat.normalized : flat.normalized, near * 0.6f);
                    }
                }
                side = side - along * Vector3.Dot(side, along);
                side = side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.Cross(along, Vector3.forward).normalized;
                rows[i].side = Quaternion.AngleAxis(14f * Mathf.Sin(u * 4f + seed), along) * side;
                rows[i].n = Vector3.Cross(along, rows[i].side);
                rows[i].w = width * Mathf.Lerp(0.5f, 1f, u * 3f);
                rows[i].pleat = width * 0.07f * (1f - u);
                rows[i].light = Mathf.Lerp(0.7f, 1f, u * 4f);
            }
            Ribbon.Fill(mesh, rows, true);
        }
    }
}
