using UnityEngine;

namespace ProjectInk
{
    /// <summary>What says "you can take this", the same on everything he can: a soft light behind it, a ring opening on the floor
    /// round it and a gold arrow bobbing over it. Only on a thing he could take this moment (HeroController.CanCollect): with his
    /// hands full, or in a scene, it's gone, and what lies there is only something lying there.</summary>
    public class CollectMark : MonoBehaviour
    {
        /// <summary>The arrow's height over the floor (a tap on it is a tap on the thing).</summary>
        public const float ArrowY = 0.78f;
        const float Range = 11f;

        public Component thing;
        /// <summary>The thing's length along the floor.</summary>
        public float length = 0.3f;
        /// <summary>It can be taken now.</summary>
        public bool Lit { get; private set; }

        static Material glowMat, ringMat, arrowMat;
        Transform glow, ring, arrow;
        Renderer[] rends;
        MaterialPropertyBlock block;
        float a, seed;

        public static CollectMark On(Component thing, float length)
        {
            var go = new GameObject("CollectMark");
            go.transform.SetParent(thing.transform, false);
            var m = go.AddComponent<CollectMark>();
            m.thing = thing;
            m.length = length;
            return m;
        }

        void Start()
        {
            if (glowMat == null)
            {
                glowMat = Make(64, (x, y) => { float r = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y)); return new Color(1f, 1f, 1f, r * r); });
                // white, with a dark rim either side: it reads on a pale floor and on a black one
                ringMat = Make(128, (x, y) =>
                {
                    float d = Mathf.Abs(Mathf.Sqrt(x * x + y * y) - 0.86f);
                    float w = Mathf.Clamp01((0.055f - d) * 40f), dark = Mathf.Clamp01((0.11f - d) * 22f) * 0.55f;
                    return new Color(w, w, w, Mathf.Max(w, dark));
                });
                arrowMat = Make(96, (x, y) =>
                {
                    float white = Arrow(x, y, 0f), dark = Arrow(x, y, 0.1f);
                    return new Color(Mathf.Lerp(0.05f, 1f, white), Mathf.Lerp(0.04f, 0.8f, white), Mathf.Lerp(0.03f, 0.26f, white), Mathf.Max(white, dark * 0.85f));
                });
            }
            glow = Quad("Glow", glowMat);
            ring = Quad("Ring", ringMat);
            arrow = Quad("Arrow", arrowMat);
            rends = new[] { glow.GetComponent<Renderer>(), ring.GetComponent<Renderer>(), arrow.GetComponent<Renderer>() };
            block = new MaterialPropertyBlock();
            seed = Random.value * 3f;
            foreach (var r in rends) r.enabled = false;
        }

        /// <summary>A stem and a head, pointing down; `grow`: its outline.</summary>
        static float Arrow(float x, float y, float grow)
        {
            float ax = Mathf.Abs(x);
            float stem = Mathf.Min(0.17f + grow - ax, Mathf.Min(0.78f + grow - y, y + 0.1f));
            float head = Mathf.Min((y + 0.8f + grow * 1.4f) * 0.72f - ax, 0.1f + grow - y);
            return Mathf.Clamp01(Mathf.Max(stem, head) * 24f);
        }

        static Material Make(int n, System.Func<float, float, Color> f)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++) t.SetPixel(x, y, f((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f));
            t.Apply();
            return new Material(Shader.Find("Sprites/Default")) { mainTexture = t };
        }

        Transform Quad(string name, Material m)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            DestroyImmediate(q.GetComponent<Collider>());
            q.name = name;
            q.transform.SetParent(transform, false);
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return q.transform;
        }

        void Tint(int i, float alpha)
        {
            rends[i].GetPropertyBlock(block);
            block.SetColor("_RendererColor", new Color(1f, 1f, 1f, alpha));
            block.SetColor("_Color", new Color(1f, 1f, 1f, alpha));
            rends[i].SetPropertyBlock(block);
        }

        void LateUpdate()
        {
            if (thing == null || rends == null) return;
            var hero = AttackTokens.Hero;
            var p = thing.transform.position;
            Lit = hero != null && !hero.CinematicLock && !hero.IsDead && Mathf.Abs(p.y - hero.transform.position.y) < 1.2f && hero.CanCollect(thing);
            bool show = Lit && Mathf.Abs(p.x - hero.transform.position.x) < Range;
            a = Mathf.MoveTowards(a, show ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            foreach (var r in rends) r.enabled = a > 0.01f;
            if (a <= 0.01f) return;
            var cam = Camera.main;
            var face = cam != null ? Quaternion.LookRotation(cam.transform.forward, cam.transform.up) : Quaternion.identity;
            float t = Time.unscaledTime + seed, breathe = 0.5f + 0.5f * Mathf.Sin(t * 3.4f);
            glow.SetPositionAndRotation(p + new Vector3(0f, 0.07f, 0.12f), face);
            Size(glow, length + 0.55f, 0.5f);
            Tint(0, a * (0.34f + 0.2f * breathe));
            // the ring, opening from the thing outwards, again and again
            float u = Mathf.Repeat(t / 1.5f, 1f), d = Mathf.Lerp(0.4f, length + 0.75f, 1f - (1f - u) * (1f - u));
            ring.SetPositionAndRotation(p + new Vector3(0f, 0.015f, 0f), Quaternion.Euler(90f, 0f, 0f));
            Size(ring, d, d * 0.8f);
            Tint(1, a * Mathf.Sin(u * Mathf.PI));
            arrow.SetPositionAndRotation(p + new Vector3(0f, ArrowY - 0.1f + 0.07f * Mathf.Abs(Mathf.Sin(t * 2.6f)), -0.1f), face);
            Size(arrow, 0.24f, 0.24f);
            Tint(2, a);
        }

        /// <summary>World size, whatever the thing it hangs on is scaled to.</summary>
        void Size(Transform q, float w, float h)
        {
            var s = transform.lossyScale;
            q.localScale = new Vector3(w / Mathf.Max(0.01f, s.x), h / Mathf.Max(0.01f, s.y), 1f);
        }
    }
}
