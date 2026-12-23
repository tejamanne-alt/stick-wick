using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectInk
{
    public static partial class ArenaSquads
    {
        /// <summary>THE HOUSE, the Cleaner's men: small rooms, no room to run, never more than six of them. They come through
        /// every door at once, and down the stairs in the hall (3, 7); there are big ones who grab. Their leader is THE
        /// SMOKER, a red mask: he fills the room with smoke and they come out of it as shapes, from the side he isn't
        /// watching.</summary>
        static readonly (int cap, int attackers, float tough, bool boss, string[] waves)[] House =
        {
            (3, 2, 0.80f, false, new[] { "rush3", "doors3", "rush4" }),
            (4, 2, 0.85f, false, new[] { "doors4", "hands1 rush2", "runners3", "doors4" }),
            (5, 2, 0.88f, false, new[] { "rush3", "doors4", "crew5" }),
            (5, 2, 0.92f, false, new[] { "pincer2", "runners4", "hands1 rush3", "crew6" }),
            (5, 2, 0.95f, false, new[] { "doors4", "pipes2 rush2", "crew5", "hands2 rush3" }),
            (6, 2, 0.98f, false, new[] { "pincer3", "crew6", "hold runners2", "doors6" }),
            (6, 3, 1.00f, false, new[] { "doors6", "crew5 pipes1", "hands2 runners3", "doors8" }),
            (6, 3, 1.05f, false, new[] { "crew6", "pipes3 rush2", "hands2 doors4", "pincer3", "crew6 pipes2" }),
            (5, 2, 1.05f, true,  new[] { "doors4", "crew6 pipes1" }),
        };

        static readonly Style HouseStyle = new Style
        {
            rounds = House,
            pool = new[] { "doors6", "hands2 rush3", "pincer3", "runners5", "pipes3 rush2", "hold doors3", "crew6" },
            last = "crew6 doors4 pipes1",
            leader = "THE SMOKER  ·  RED MASK",
            teach = "THE SMOKER  ·  RED MASK: HIT HIM BEFORE HE THROWS",
            down = "SMOKER DOWN", downBanner = "THE SMOKER IS DOWN  ·  THE AIR CLEARS",
        };
    }

    /// <summary>The house's squads (ArenaSquads.House): the smoke.</summary>
    public partial class StoryIntro
    {
        SmokeBank hsSmoke;
        Enemy hsSmoker;
        float hsAt;
        int hsRun;

        void HouseSquadsStart()
        {
            HouseSquadsClear();
            Enemy.CrowdDepth = 0.68f;                                                  // (the rooms are clear to 0.8)
            Enemy.CrowdFloor = arZone == 3 || arArena == BossGround ? HomePlan.Floor2 : 0f;
        }

        void HouseSquadsClear()
        {
            hsRun++;
            if (hsSmoke != null) Destroy(hsSmoke.gameObject);
            hsSmoke = null;
            hsSmoker = null;
            Enemy.Smoke = false;
        }

        void HouseSquadsTick(int active)
        {
            var c = SquadLeader();
            if (c == null || arBossIn)
            {
                hsSmoker = null;
                if (hsSmoke != null) hsSmoke.Clear(1.0f);                              // he's down: the air clears
            }
            Enemy.Smoke = hsSmoke != null && hsSmoke.Thick;
            if (c == null || arBossIn) return;
            if (c != hsSmoker) { hsSmoker = c; hsAt = Time.time + 4f; return; }
            if (hsSmoke != null || Time.time < hsAt) return;
            if (!c.Order("throw_object", 1.3f)) return;
            hsAt = Time.time + 12f;
            StartCoroutine(SmokerThrows(c, hsRun));
        }

        IEnumerator SmokerThrows(Enemy c, int run)
        {
            Sound.Play(Sfx.GunCock, 0.8f, c.Chest);                                     // the pin
            float t = 0f;
            while (t < 0.75f)
            {
                yield return null;
                t += Time.deltaTime;
                if (run != hsRun) yield break;
                if (c == null || !c.Ordering)
                {
                    if (director != null) director.AddStyle(150, "CUT OFF");
                    yield break;
                }
            }
            float y = Enemy.CrowdFloor;
            var at = new Vector3((c.transform.position.x + hero.transform.position.x) * 0.5f, y, 0.4f);
            Sound.Play(Sfx.MetalClang, 0.5f, at, 1.5f);
            Sound.Play(Sfx.Wind, 0.7f, at, 1.3f);
            hsSmoke = SmokeBank.Make(at, hero.arenaMinX + 0.4f, hero.arenaMaxX - 0.4f, y, 8f);
            if (director != null) director.ShowBanner("SMOKE  ·  WATCH YOUR BACK", 1.6f);
        }
    }

    /// <summary>Smoke filling a room: a thick bank right behind the lane (the set goes, the men in the lane stand out black
    /// against it, the ones behind come out of it) and thin wisps in front, so the fight is always readable. It rolls out from
    /// where it was thrown, hangs, and thins.</summary>
    public class SmokeBank : MonoBehaviour
    {
        class Puff { public Transform t; public Renderer r; public Vector3 home; public float size, alpha, delay, phase, spin, shade; }

        const float BehindZ = 0.4f, FrontZ = -0.75f;
        static Texture2D tex;
        static Material mat;
        static readonly int ColorId = Shader.PropertyToID("_Color");

        readonly List<Puff> puffs = new List<Puff>();
        MaterialPropertyBlock block;
        Vector3 from;
        float t, hold, level, leaving = -1f;

        /// <summary>One soft cloud (the pistol's smoke is made of them too).</summary>
        public static Texture2D Puffs { get { if (tex == null) tex = Texture(128); return tex; } }

        /// <summary>Thick enough to hide in.</summary>
        public bool Thick => level > 0.5f;

        public static SmokeBank Make(Vector3 at, float x0, float x1, float floorY, float seconds)
        {
            var s = new GameObject("Smoke").AddComponent<SmokeBank>();
            s.from = at;
            s.hold = seconds;
            s.Build(x0, x1, floorY);
            return s;
        }

        /// <summary>It thins out from now, over this long.</summary>
        public void Clear(float seconds) { if (leaving < 0f || leaving > seconds) leaving = seconds; }

        void Build(float x0, float x1, float y)
        {
            block = new MaterialPropertyBlock();
            if (mat == null) mat = new Material(Shader.Find("Sprites/Default")) { mainTexture = Puffs };
            float width = x1 - x0;
            int behind = Mathf.Clamp(Mathf.RoundToInt(width * 1.9f), 10, 24), front = Mathf.Clamp(Mathf.RoundToInt(width * 0.5f), 4, 8);
            for (int i = 0; i < behind; i++)
                Add(x0, x1, (i + 0.5f) / behind, y + (i % 2 == 0 ? 0.75f : 1.75f) + Random.Range(-0.15f, 0.15f), BehindZ + (i % 3) * 0.03f, Random.Range(2.4f, 3.2f), 0.62f);
            for (int i = 0; i < front; i++)
                Add(x0, x1, (i + 0.5f) / front, y + 0.35f, FrontZ - (i % 2) * 0.05f, Random.Range(2.0f, 2.6f), 0.16f);
        }

        void Add(float x0, float x1, float u, float y, float z, float size, float alpha)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = "Puff";
            q.transform.SetParent(transform, false);
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            float half = size * 0.5f, x = Mathf.Clamp(Mathf.Lerp(x0, x1, u), x0 + half * 0.6f, x1 - half * 0.6f);         // (kept in its own room)
            var home = new Vector3(x, y, z);
            puffs.Add(new Puff { t = q.transform, r = r, home = home, size = size, alpha = alpha, delay = Mathf.Abs(x - from.x) * 0.09f, phase = Random.value * 6.28f, spin = Random.Range(-7f, 7f), shade = Random.Range(0.6f, 0.84f) });
            Pose(puffs[puffs.Count - 1], 0f);
        }

        void Update()
        {
            t += Time.deltaTime;
            if (leaving < 0f && t > hold) leaving = 2.0f;
            if (leaving >= 0f)
            {
                level = Mathf.MoveTowards(level, 0f, Time.deltaTime / Mathf.Max(0.2f, leaving));
                if (level <= 0f) { Destroy(gameObject); return; }
            }
            else level = Mathf.MoveTowards(level, 1f, Time.deltaTime / 1.3f);
            foreach (var p in puffs) Pose(p, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - p.delay) / 1.1f)));
        }

        void Pose(Puff p, float k)
        {
            var start = new Vector3(from.x, from.y + 0.2f, p.home.z);
            var drift = new Vector3(Mathf.Sin(t * 0.45f + p.phase) * 0.28f, Mathf.Sin(t * 0.6f + p.phase * 1.7f) * 0.12f, 0f);
            p.t.position = Vector3.Lerp(start, p.home, k) + drift * k;
            p.t.rotation = Quaternion.Euler(0f, 0f, p.phase * 57f + p.spin * t);
            float s = p.size * Mathf.Lerp(0.25f, 1f, k) * (1f + (1f - level) * 0.25f * k);
            p.t.localScale = new Vector3(s, s, 1f);
            block.SetColor(ColorId, new Color(p.shade, p.shade * 1.01f, p.shade * 1.04f, p.alpha * k * (leaving >= 0f ? level : 1f)));
            p.r.SetPropertyBlock(block);
        }

        /// <summary>A soft cloud: layered noise in a round falloff, lit a little from above.</summary>
        static Texture2D Texture(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "SmokePuff" };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    float f = 0f, a = 0.5f, k = 2.2f;
                    for (int o = 0; o < 4; o++) { f += a * Mathf.PerlinNoise(u * k + 11.3f + o * 7f, v * k + 4.7f + o * 3f); a *= 0.5f; k *= 2.1f; }
                    float d = Mathf.Sqrt(u * u + v * v) + (0.47f - f) * 0.7f;
                    float al = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((0.92f - d) / 0.75f)) * Mathf.Clamp01((1f - Mathf.Max(Mathf.Abs(u), Mathf.Abs(v))) / 0.12f);
                    byte c = (byte)Mathf.Clamp(Mathf.Lerp(205f, 255f, f * 1.1f), 0f, 255f);
                    px[y * n + x] = new Color32(c, c, c, (byte)(al * 255f));
                }
            t.SetPixels32(px);
            t.Apply(true);
            return t;
        }
    }
}
