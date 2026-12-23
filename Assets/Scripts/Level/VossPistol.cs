using System.Collections;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>Voss's pistol (chapter 6, the roof): the model of tools/blender/build_pistol.py (Resources/Story/Props/Pistol),
    /// and how it works. Its frame is FighterFactory's pistol's: the origin in the fist, +z the barrel, +y up. The slide goes
    /// back and forward (drawn, fired), stays back on an empty magazine, the hammer with it; a shot throws a case out to the
    /// right, a flash from the muzzle, and smoke that hangs. All in game time, so the slow motion shows it.</summary>
    public class VossPistol : MonoBehaviour
    {
        /// <summary>The barrel's end.</summary>
        public static readonly Vector3 Muzzle = new Vector3(0f, 0.036f, 0.171f);
        /// <summary>Half its thickness: how high its middle lies when it's on its side.</summary>
        public const float HalfThick = 0.0165f;

        const float Travel = 0.026f, Cocked = -32f;             // metres back; degrees the hammer turns to its cocked place
        static readonly Vector3 Port = new Vector3(0.010f, 0.046f, 0.050f), HammerPin = new Vector3(0f, 0.016f, -0.050f);

        static GameObject model;
        static Material mat, flashMat, smokeMat, brass;
        static bool tried;
        static readonly int FlashId = Shader.PropertyToID("_Flash");

        Transform slide, hammer;
        bool locked, moving;
        float flash;

        /// <summary>The real model is there (else the caller keeps the plain one).</summary>
        static bool Load()
        {
            if (!tried)
            {
                tried = true;
                model = Resources.Load<GameObject>("Story/Props/Pistol");
                var tex = Resources.Load<Texture2D>("Story/Props/Pistol");
                var sh = Resources.Load<Shader>("Story/Props/Pistol");
                if (sh == null) sh = Shader.Find("Unlit/Texture");
                if (model != null && tex != null && sh != null) mat = new Material(sh) { mainTexture = tex, name = "VossPistol" };
            }
            return model != null && mat != null;
        }

        /// <summary>Put it on `root` (FighterFactory's pistol frame). Null if the model is missing.</summary>
        public static VossPistol On(Transform root)
        {
            if (root == null || !Load()) return null;
            var had = root.GetComponent<VossPistol>();
            if (had != null) return had;
            var m = Instantiate(model, root, false).transform;
            m.name = "Pistol";
            StoryIntro.AlignProp(m);
            foreach (var r in m.GetComponentsInChildren<Renderer>(true))
            {
                var mats = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            foreach (var c in m.GetComponentsInChildren<Collider>(true)) Destroy(c);
            var v = root.gameObject.AddComponent<VossPistol>();
            v.slide = v.Pivot("SlidePivot", Vector3.zero, m, "Slide", "BeadsSlide");
            v.hammer = v.Pivot("HammerPivot", HammerPin, m, "Hammer");
            v.Pose(0f, 0f);
            return v;
        }

        /// <summary>A moving part's own frame, square to the pistol's (the model's axes are the file's).</summary>
        Transform Pivot(string name, Vector3 at, Transform m, params string[] parts)
        {
            var p = new GameObject(name).transform;
            p.SetParent(transform, false);
            p.localPosition = at;
            foreach (var n in parts)
                foreach (var t in m.GetComponentsInChildren<Transform>(true))
                    if (t.name == n) { t.SetParent(p, true); break; }
            return p;
        }

        void Pose(float back, float cock)
        {
            if (slide != null) slide.localPosition = Vector3.back * (Travel * back);
            if (hammer != null) { hammer.localPosition = HammerPin; hammer.localRotation = Quaternion.Euler(Cocked * cock, 0f, 0f); }
        }

        void OnEnable() { moving = false; Pose(locked ? 1f : 0f, locked ? 1f : cockedNow ? 1f : 0f); }
        bool cockedNow;

        void Update()
        {
            // the lightning on it (one material for all of them: it's one pistol)
            float want = LightningSwap.Instance != null && LightningSwap.Instance.Lit ? 1f : 0f;
            flash = want > flash ? 1f : Mathf.MoveTowards(flash, 0f, Time.unscaledDeltaTime * 5f);
            mat.SetFloat(FlashId, flash);
        }

        /// <summary>The slide held back: the magazine's empty. (Or let forward again.)</summary>
        public bool Locked { get => locked; set { locked = value; if (!moving) Pose(value ? 1f : 0f, value || cockedNow ? 1f : 0f); } }

        /// <summary>He racks it: back, a beat, and home. `wait` game seconds from now.</summary>
        public void Rack(float wait)
        {
            if (isActiveAndEnabled) StartCoroutine(Racking(wait));
        }

        IEnumerator Racking(float wait)
        {
            for (float t = 0f; t < wait; t += Time.deltaTime) yield return null;
            moving = true;
            for (float t = 0f; t < 0.16f; t += Time.deltaTime) { float u = Mathf.SmoothStep(0f, 1f, t / 0.16f); Pose(u, u); yield return null; }
            for (float t = 0f; t < 0.09f; t += Time.deltaTime) { Pose(1f, 1f); yield return null; }
            for (float t = 0f; t < 0.05f; t += Time.deltaTime) { Pose(1f - t / 0.05f, 1f); yield return null; }
            cockedNow = true;
            moving = false;
            Pose(0f, 1f);
        }

        /// <summary>It goes off. The last round: the slide stays back. `floorY`: where the case lands.</summary>
        public void Fire(bool last, float floorY)
        {
            if (!isActiveAndEnabled) return;
            StartCoroutine(Cycle(last));
            Vector3 mz = transform.TransformPoint(Muzzle), fwd = transform.forward;
            PistolShot.Flash(FlashMat(), mz, fwd);
            PistolShot.Smoke(SmokeMat(), mz, fwd);
            PistolShot.Case(Brass(), transform.TransformPoint(Port), transform.right * 1.7f + Vector3.up * 1.9f - fwd * 0.35f, fwd, floorY);
        }

        IEnumerator Cycle(bool last)
        {
            moving = true;
            for (float t = 0f; t < 0.030f; t += Time.deltaTime) { Pose(t / 0.030f, 1f); yield return null; }
            Pose(1f, 1f);
            yield return null;
            cockedNow = true;
            if (last) { locked = true; moving = false; yield break; }
            for (float t = 0f; t < 0.055f; t += Time.deltaTime) { Pose(1f - Mathf.SmoothStep(0f, 1f, t / 0.055f), 1f); yield return null; }
            moving = false;
            Pose(0f, 1f);
        }

        static Material FlashMat()
        {
            if (flashMat == null)
            {
                flashMat = new Material(Shader.Find("Legacy Shaders/Particles/Additive") ?? Shader.Find("Sprites/Default")) { mainTexture = Resources.Load<Texture2D>("Fx/fx_glow") };
                if (flashMat.HasProperty("_TintColor")) flashMat.SetColor("_TintColor", new Color(0.5f, 0.46f, 0.38f, 0.5f));
            }
            return flashMat;
        }
        static Material SmokeMat()
        {
            if (smokeMat == null) smokeMat = new Material(Shader.Find("Sprites/Default")) { mainTexture = SmokeBank.Puffs };
            return smokeMat;
        }
        static Material Brass()
        {
            if (brass == null) brass = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.62f, 0.55f, 0.38f) };
            return brass;
        }
    }

    /// <summary>What a shot leaves in the air: each piece looks after itself and is gone.</summary>
    public class PistolShot : MonoBehaviour
    {
        enum Kind { Flash, Smoke, Case }
        Kind kind;
        float t, life, size, spin, floorY;
        Vector3 v, axis;
        bool landed;
        Renderer r;
        MaterialPropertyBlock block;
        static readonly int ColorId = Shader.PropertyToID("_Color");

        static PistolShot Make(Kind k, PrimitiveType p, Material m, Vector3 at, float life)
        {
            var go = GameObject.CreatePrimitive(p);
            Destroy(go.GetComponent<Collider>());
            go.name = "Shot" + k;
            go.transform.position = at;
            var s = go.AddComponent<PistolShot>();
            s.kind = k;
            s.life = life;
            s.r = go.GetComponent<Renderer>();
            s.r.sharedMaterial = m;
            s.r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            s.r.receiveShadows = false;
            s.block = new MaterialPropertyBlock();
            return s;
        }

        /// <summary>A round burst at the muzzle and three tongues: ahead, and up to each side.</summary>
        public static void Flash(Material m, Vector3 at, Vector3 fwd)
        {
            for (int i = 0; i < 5; i++)
            {
                var s = Make(Kind.Flash, PrimitiveType.Quad, m, at + fwd * (i < 2 ? 0.02f : 0.09f), i == 0 ? 0.075f : 0.05f);
                s.size = i == 0 ? 0.55f : i == 1 ? 0.22f : 0.30f;
                s.axis = i < 2 ? Vector3.zero : Quaternion.AngleAxis(i == 2 ? 0f : i == 3 ? 34f : -34f, Vector3.Cross(fwd, Vector3.up).normalized) * fwd;
                s.Place();
            }
        }

        public static void Smoke(Material m, Vector3 at, Vector3 fwd)
        {
            for (int i = 0; i < 9; i++)
            {
                var s = Make(Kind.Smoke, PrimitiveType.Quad, m, at + fwd * (0.02f * i), Random.Range(0.9f, 1.7f));
                s.size = Random.Range(0.07f, 0.13f);
                s.v = fwd * Random.Range(0.15f, 1.1f) + new Vector3(Random.Range(-0.06f, 0.06f), Random.Range(0.08f, 0.26f), Random.Range(-0.06f, 0.06f));
                s.spin = Random.Range(-40f, 40f);
                s.landed = i % 2 == 0;                                  // (which way it starts turned)
                s.Place();
            }
        }

        public static void Case(Material m, Vector3 at, Vector3 vel, Vector3 along, float floorY)
        {
            var s = Make(Kind.Case, PrimitiveType.Cylinder, m, at, 5f);
            s.transform.localScale = new Vector3(0.0095f, 0.0095f, 0.0095f);          // 9 mm by 19
            s.transform.up = along;
            s.v = vel;
            s.axis = Vector3.Cross(along, Vector3.up).normalized + along * 0.2f;
            s.spin = 1500f;
            s.floorY = floorY + 0.005f;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            t += dt;
            if (t >= life) { Destroy(gameObject); return; }
            if (kind == Kind.Case)
            {
                if (landed) return;
                v += Vector3.down * 9.8f * dt;
                var p = transform.position + v * dt;
                transform.Rotate(axis, spin * dt, Space.World);
                if (p.y < floorY)
                {
                    p.y = floorY;
                    if (v.y < -0.7f) { v = new Vector3(v.x * 0.55f, -v.y * 0.38f, v.z * 0.55f); spin *= 0.6f; }
                    else { landed = true; var u = transform.up; u.y = 0f; if (u.sqrMagnitude > 1e-4f) transform.up = u.normalized; }     // on its side
                }
                transform.position = p;
                return;
            }
            if (kind == Kind.Smoke)
            {
                v = Vector3.Lerp(v, new Vector3(0.10f, 0.16f, 0f), 1f - Mathf.Exp(-3.5f * dt));      // it loses its push and goes with the wind
                transform.position += v * dt;
            }
            Place();
        }

        void Place()
        {
            var cam = Camera.main;
            if (cam == null) return;
            float u = Mathf.Clamp01(t / life);
            var to = transform.position - cam.transform.position;
            if (kind == Kind.Flash)
            {
                float s = size * (0.75f + 0.5f * u);
                if (axis == Vector3.zero) { transform.rotation = Quaternion.LookRotation(cam.transform.forward, cam.transform.up); transform.localScale = new Vector3(s, s, 1f); }
                else
                {
                    var side = Vector3.Cross(to, axis);
                    transform.rotation = side.sqrMagnitude > 1e-8f ? Quaternion.LookRotation(Vector3.Cross(axis, side).normalized * Mathf.Sign(Vector3.Dot(Vector3.Cross(axis, side), to)), axis) : cam.transform.rotation;
                    transform.localScale = new Vector3(s * 0.22f, s, 1f);
                }
                return;
            }
            transform.rotation = Quaternion.LookRotation(cam.transform.forward, cam.transform.up) * Quaternion.Euler(0f, 0f, spin * t + (landed ? 140f : 0f));
            float k = size * (1f + 3.2f * u);
            transform.localScale = new Vector3(k, k, 1f);
            block.SetColor(ColorId, new Color(0.74f, 0.76f, 0.80f, 0.34f * Mathf.Clamp01(t / 0.06f) * (1f - u) * (1f - u)));
            r.SetPropertyBlock(block);
        }
    }
}
