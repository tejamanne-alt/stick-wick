using UnityEngine;

namespace ProjectInk
{
    /// <summary>The light of a torch or a headlamp: a soft volume hanging in the damp air (LightBeam.shader) and the light
    /// it throws on the ground (LightPool.shader), both in Resources/Fx/Light. The hulls and materials are made here, for
    /// the men's torches (TorchHold, at run time) and the car on the hill (RoadBuilder, saved with the scene). The lamp
    /// shines along its +z. tools/light_preview.js draws these numbers without Unity.</summary>
    public static class LightBeam
    {
        // a hand torch: a wide flood with a brighter middle. Lens radius (m), tangent of the half angle, reach (m), how
        // tight the middle is; its strength in the air, on the ground's own picture, and as sheen
        public const float TorchLens = 0.023f, TorchSpread = 0.6f, TorchLength = 9f, TorchHot = 4.5f;
        public const float TorchPower = 0.95f, TorchLift = 9f, TorchSheen = 0.75f;
        // a car's dipped headlamp: very wide, much shallower (HeadFlat: its height to its width), a little down
        public const float HeadLens = 0.09f, HeadSpread = 0.85f, HeadFlat = 0.36f, HeadLength = 42f, HeadHot = 5f, HeadDip = 3f;
        public const float HeadPower = 0.6f, HeadLift = 8f, HeadSheen = 0.6f;

        /// <summary>A light with only a beam (the sets have its light on the ground baked in): lens radius (m), tangent of the
        /// half angle, reach (m), how tight the middle is, its strength in the air.</summary>
        public struct Lamp
        {
            public readonly float lens, spread, length, hot, power;
            public Lamp(float lens, float spread, float length, float hot, float power)
            { this.lens = lens; this.spread = spread; this.length = length; this.hot = hot; this.power = power; }
        }
        // a floodlight on its pole; the fortress's wall floods, seen from the hill; its searchlights, combing the cloud;
        // the helicopter's over the yard; the ones that sweep past the tower's skylight
        public static readonly Lamp Flood = new Lamp(0.18f, 0.7f, 11f, 3f, 1.6f);
        public static readonly Lamp WallFlood = new Lamp(0.25f, 0.45f, 36f, 3.5f, 6f);
        public static readonly Lamp Search = new Lamp(0.6f, 0.1f, 190f, 3f, 150f);
        public static readonly Lamp Heli = new Lamp(0.35f, 0.17f, 65f, 3f, 34f);
        public const float HeliLift = 16f, HeliSheen = 1.8f;                // (its light on the yard moves, so it isn't baked)
        public static readonly Lamp Skylight = new Lamp(0.3f, 0.17f, 15f, 3f, 7f);

        public static readonly Color Warm = new Color(0.96f, 0.96f, 0.92f);

        static readonly int ColorId = Shader.PropertyToID("_Color"), PowerId = Shader.PropertyToID("_Power"),
            ShapeId = Shader.PropertyToID("_Shape"), GroundId = Shader.PropertyToID("_Ground"), LiftId = Shader.PropertyToID("_Lift"),
            SheenId = Shader.PropertyToID("_Sheen"), Lamp0Id = Shader.PropertyToID("_Lamp0"), Lamp1Id = Shader.PropertyToID("_Lamp1"),
            AheadId = Shader.PropertyToID("_Ahead"), LevelId = Shader.PropertyToID("_Level"), SpreadId = Shader.PropertyToID("_Spread");

        static Shader Load(string file, string name)
        {
            var s = Resources.Load<Shader>("Fx/Light/" + file);
            return s != null ? s : Shader.Find(name);
        }

        /// <summary>The light in the air. Its hull is Hull(lens, spread, length); squash the transform's y for a flat one.</summary>
        public static Material BeamMaterial(float lens, float spread, float length, float hot, float power)
        {
            var m = new Material(Load("LightBeam", "ProjectInk/LightBeam"));
            m.SetColor(ColorId, Warm);
            m.SetFloat(PowerId, power);
            m.SetVector(ShapeId, new Vector4(lens / spread, spread, length, hot));
            m.SetVector(GroundId, new Vector4(0f, 0f, 0f, 1f));              // (no ground: SetGround)
            return m;
        }

        /// <summary>The light on the ground: for a PoolMesh lying in its own xz plane, its lamps given in its space.</summary>
        public static Material PoolMaterial(float spread, float flat, float length, float hot, float lift, float sheen)
        {
            var m = new Material(Load("LightPool", "ProjectInk/LightPool"));
            m.SetColor(ColorId, Warm);
            m.SetFloat(LiftId, lift);
            m.SetFloat(SheenId, sheen);
            m.SetVector(SpreadId, new Vector4(spread, spread * flat, length, hot));
            return m;
        }

        /// <summary>The ground (a point on it, its normal, in the world) as the beam's shader wants it: a plane in the
        /// lamp's own space, whatever its scale.</summary>
        public static Vector4 GroundPlane(Transform lamp, Vector3 at, Vector3 normal)
            => lamp.localToWorldMatrix.transpose * new Vector4(normal.x, normal.y, normal.z, -Vector3.Dot(normal, at));

        public static void SetGround(Material m, Vector4 plane) => m.SetVector(GroundId, plane);
        public static void SetGround(MaterialPropertyBlock b, Vector4 plane) => b.SetVector(GroundId, plane);

        /// <summary>Level ground at a height in the world: for a lamp that turns, or several at different heights.</summary>
        public static void SetLevel(Material m, float y) => m.SetVector(LevelId, new Vector4(y, 0f, 0f, 1f));

        public static void SetLamps(Material m, Vector3 lamp0, Vector3 lamp1, Vector3 ahead)
        {
            m.SetVector(Lamp0Id, new Vector4(lamp0.x, lamp0.y, lamp0.z, 1f));
            m.SetVector(Lamp1Id, new Vector4(lamp1.x, lamp1.y, lamp1.z, 1f));
            m.SetVector(AheadId, ahead);
        }

        public static void SetLamp(MaterialPropertyBlock b, Vector3 lamp, Vector3 ahead)
        {
            b.SetVector(Lamp0Id, new Vector4(lamp.x, lamp.y, lamp.z, 1f));
            b.SetVector(AheadId, ahead);
        }

        /// <summary>The hull the beam is drawn in: a closed cone from the lens (z 0) to its end, a hair bigger than the light.
        /// Its end cap's uv is a disc bigger than the screen, for when the eye is inside (the shader lays it over the view).</summary>
        public static Mesh Hull(float lens, float spread, float length)
        {
            const int N = 24;
            float grow = 1.02f / Mathf.Cos(Mathf.PI / N), r0 = lens * grow, r1 = (lens + spread * length) * grow;
            var v = new Vector3[N * 4 + 2];
            var n = new Vector3[v.Length];
            var uv = new Vector2[v.Length];
            var tri = new int[N * 12];
            int c0 = N * 4, c1 = c0 + 1, k = 0;
            v[c0] = Vector3.zero; n[c0] = Vector3.back;
            v[c1] = Vector3.forward * length; n[c1] = Vector3.forward;
            for (int i = 0; i < N; i++)
            {
                float a = 2f * Mathf.PI * i / N;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                v[i] = v[N + i] = d * r0;
                v[N * 2 + i] = v[N * 3 + i] = d * r1 + Vector3.forward * length;
                n[i] = Vector3.back; n[N + i] = n[N * 2 + i] = d; n[N * 3 + i] = Vector3.forward;
                uv[N * 3 + i] = new Vector2(d.x, d.y) * 1.6f;
                int j = (i + 1) % N;
                foreach (int t in new[] { c0, j, i,  N + i, N + j, N * 2 + j,  N + i, N * 2 + j, N * 2 + i,  c1, N * 3 + i, N * 3 + j }) tri[k++] = t;
            }
            var m = new Mesh { name = "LightBeamHull", vertices = v, normals = n, uv = uv, triangles = tri };
            m.RecalculateBounds();
            return m;
        }

        /// <summary>A flat sheet in the xz plane, facing up, `size` metres (its own units), its middle at `middle`.</summary>
        public static Mesh PoolMesh(Vector2 size, Vector3 middle)
        {
            float x = size.x * 0.5f, z = size.y * 0.5f;
            var m = new Mesh
            {
                name = "LightPool",
                vertices = new[] { middle + new Vector3(-x, 0f, -z), middle + new Vector3(-x, 0f, z), middle + new Vector3(x, 0f, z), middle + new Vector3(x, 0f, -z) },
                normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
            m.RecalculateBounds();
            return m;
        }

        public static Transform Make(Transform parent, string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }
    }
}
