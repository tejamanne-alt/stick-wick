using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace ProjectInk.EditorTools
{
    /// <summary>CHAPTER 5: THE ROAD (docs/story/story_v2.md). Puts the night drive up Kessel Hill together
    /// (tools/blender/build_road_set.py): the hairpins, the cuttings, the barriers and the pines, the
    /// valley's lights, the fortress at the top. Every lit part has two bakes, the storm night and lit by
    /// a strike, and LightningSwap flickers between them. RoadCar (the exterior, parked at the stop) gets
    /// its headlight beams (children "Headlight*"); CarInterior stays where the story films it
    /// (RoadPlan.InteriorOrigin), with its wipers ("WiperL"/"WiperR": clean pivots on their spindles) and
    /// the windscreen glass (transparent: the rain is the story's). The top road shines wet; mist on the
    /// hill; the floodlights' cones. Floors where people stand: the top road and the stop.</summary>
    public static class RoadBuilder
    {
        public const string SetPath = "Assets/Art/Road/RoadSet.fbx";
        public const float RoofY = 60f;
        public const float LaneX0 = -60f, LaneX1 = 50f;

        public static void Build(Transform room, Transform spawnRoot, Transform[] points, out Vector3 heroStart)
        {
            var env = new GameObject("Road").transform;
            env.SetParent(room, false);
            AssetDatabase.ImportAsset(SetPath, ImportAssetOptions.ForceUpdate);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(SetPath);
            if (model == null) throw new BuildFailedException("RoadSet.fbx missing - run tools/blender/build_road_set.py");
            var set = (GameObject)Object.Instantiate(model, room);
            set.name = "RoadSet";
            StoryBuilder.AlignAxes(set.transform);

            var swapR = new List<Renderer>();
            var swapN = new List<Material>();
            var swapF = new List<Material>();
            var glass = PrototypeBuilder.Mat("RoadWindscreen", "Sprites/Default", new Color(0.75f, 0.8f, 0.85f, 0.07f));
            var cityLights = PrototypeBuilder.Mat("RoadCityLights", "Unlit/Color", new Color(0.92f, 0.92f, 0.9f));
            // the car's glass: dark, half see-through from outside (a camera on the bonnet films the cabin through the
            // windscreen), gone from inside (Unlit/Transparent culls its back faces)
            var tint = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var tpx = new Color[16];
            for (int i = 0; i < 16; i++) tpx[i] = new Color(0.02f, 0.024f, 0.03f, 0.5f);
            tint.SetPixels(tpx); tint.Apply();
            var carGlass = EnvironmentBuilder.TexMat("RoadCarGlass", "Unlit/Transparent", EnvironmentBuilder.SaveTex("RoadCarGlassTint", tint, TextureWrapMode.Clamp), Vector2.one);
            foreach (var r in set.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                string n = r.gameObject.name;
                Material m;
                if (n == "Windscreen") m = glass;
                else if (n == "RoadCarGlass") m = carGlass;
                else if (n == "RoadCityLights") m = cityLights;
                else
                {
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Road/Story_{n}.png");
                    m = EnvironmentBuilder.TexMat("Road_" + n, "Unlit/Texture", tex, Vector2.one);
                    var flash = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Road/Story_{n}_Lightning.png");
                    if (flash != null)
                    {
                        swapR.Add(r); swapN.Add(m);
                        swapF.Add(EnvironmentBuilder.TexMat("Road_" + n + "_Lightning", "Unlit/Texture", flash, Vector2.one));
                    }
                }
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = m;
                r.sharedMaterials = mats;
            }
            foreach (var c in set.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            var swap = room.gameObject.AddComponent<LightningSwap>();
            swap.renderers = swapR.ToArray(); swap.normal = swapN.ToArray(); swap.flash = swapF.ToArray();

            Transform Find(string name)
            {
                foreach (var t in set.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
                return null;
            }

            // the car: clean pivots (whatever axes the import gave the meshes), so the story drives it nose first and
            // turns its parts about their own axes. RoadCar (on the road, +x its nose, +z its left) > RoadCarBody (on
            // its springs: it rolls and pitches) > the body's mesh, the cabin and the headlights; the wheels hang off
            // RoadCar: RoadCarWheelXX (the front pair steer about y) > RoadCarWheelXX_Spin (they roll about z) > mesh.
            // (Setting a rotation on the imported mesh itself threw away the import's axis conversion: the car went
            // up the hill lying on its side, nose back.) All of it is set up at rest at the stop, facing +x.
            Transform Pivot(string name, Vector3 at, Transform parent)
            {
                var t = new GameObject(name).transform;
                t.SetParent(parent != null ? parent : room, false);
                t.position = at;
                t.rotation = Quaternion.identity;
                return t;
            }
            Transform carPivot = null, bodyPivot = null;
            var carMesh = Find("RoadCar");
            if (carMesh != null)
            {
                carMesh.name = "RoadCar_Mesh";
                carPivot = Pivot("RoadCar", RoadPlan.CarStop, room);
                bodyPivot = Pivot("RoadCarBody", RoadPlan.CarStop, carPivot);
                carMesh.SetParent(bodyPivot, true);
                var carGlassT = Find("RoadCarGlass");
                if (carGlassT != null) carGlassT.SetParent(bodyPivot, true);
                foreach (var wn in new[] { "FL", "FR", "RL", "RR" })
                {
                    var w = Find("RoadCarWheel" + wn);
                    if (w == null) continue;
                    w.name = "RoadCarWheel" + wn + "_Mesh";
                    var steer = Pivot("RoadCarWheel" + wn, w.position, carPivot);       // the mesh's origin is its hub
                    var spin = Pivot("RoadCarWheel" + wn + "_Spin", w.position, steer);
                    w.SetParent(spin, true);
                }
            }
            // the cabin rides in the body (filmed where the car is): its pivot at InteriorOrigin while it is set up, the
            // wipers on clean pivots on their spindles (wiper.localRotation = Quaternion.AngleAxis(a, RoadPlan.WiperAxis)),
            // the windscreen glass with it; then the whole cabin into the body at the car's origin
            var cabMesh = Find("CarInterior");
            if (cabMesh != null)
            {
                cabMesh.name = "CarInterior_Mesh";
                var cab = Pivot("CarInterior", RoadPlan.InteriorOrigin, room);
                foreach (var wn in new[] { "WiperL", "WiperR" })
                {
                    var w = Find(wn);
                    if (w == null) continue;
                    var pivot = Pivot(wn, w.position, cab);
                    w.name = wn + "_Mesh";
                    w.SetParent(pivot, true);
                }
                cabMesh.SetParent(cab, true);
                if (bodyPivot != null)
                {
                    cab.SetParent(bodyPivot, false);
                    cab.localPosition = Vector3.zero;
                    cab.localRotation = Quaternion.identity;
                }
            }

            var beamTex = EnvironmentBuilder.SaveTex("RoadBeam", EnvironmentBuilder.ConeTexture(128, 256), TextureWrapMode.Clamp);
            var glowTex = EnvironmentBuilder.SaveTex("RoadGlow", EnvironmentBuilder.GlowTexture(128), TextureWrapMode.Clamp);
            // the headlights, in the body: from each lamp a wide, shallow, soft beam (a true volume: LightBeam.cs), the
            // lamps' glare; and the two lamps' light on the road, lying on it with the car (not rolling with the body)
            if (bodyPivot != null)
            {
                var lampMat = EnvironmentBuilder.TexMat("RoadHeadGlow", "Legacy Shaders/Particles/Additive", glowTex, Vector2.one, new Color(0.6f, 0.6f, 0.6f, 0.5f));
                const float L = LightBeam.HeadLength;
                float dip = LightBeam.HeadDip * Mathf.Deg2Rad;
                var ahead = new Vector3(Mathf.Cos(dip), -Mathf.Sin(dip), 0f);
                var hull = Saved(LightBeam.Hull(LightBeam.HeadLens, LightBeam.HeadSpread, L), "Road_HeadBeamHull.asset");
                var beamMat = Saved(LightBeam.BeamMaterial(LightBeam.HeadLens, LightBeam.HeadSpread, L, LightBeam.HeadHot, LightBeam.HeadPower), "RoadHeadBeam.mat");
                var poolMat = Saved(LightBeam.PoolMaterial(LightBeam.HeadSpread, LightBeam.HeadFlat, L, LightBeam.HeadHot, LightBeam.HeadLift, LightBeam.HeadSheen), "RoadHeadPool.mat");
                var lights = new GameObject("Headlights").transform;
                lights.SetParent(bodyPivot, false);
                foreach (float side in new[] { 1f, -1f })
                {
                    var lamp = RoadPlan.HeadlampLocal; lamp.z *= side;
                    string nm = side > 0f ? "HeadlightL" : "HeadlightR";
                    var beam = LightBeam.Make(lights, nm, hull, beamMat);
                    beam.localPosition = lamp;
                    beam.localRotation = Quaternion.LookRotation(ahead, Vector3.up);
                    beam.localScale = new Vector3(1f, LightBeam.HeadFlat, 1f);
                    // (the road under the car, in the lamp's space: the same for both, they are level)
                    LightBeam.SetGround(beamMat, LightBeam.GroundPlane(beam, bodyPivot.position, bodyPivot.up));
                    var glow = StoryBuilder.Quad(lights, nm + "Glow", Vector3.zero, new Vector2(1.1f, 0.75f), lampMat);
                    glow.localPosition = lamp + new Vector3(0.05f, 0f, 0f);
                    glow.localRotation = Quaternion.Euler(0f, -90f, 0f);
                }
                // (tipped up a hair, so where the hill road steepens ahead it doesn't sink under it)
                var sheet = Saved(LightBeam.PoolMesh(new Vector2(L, L), new Vector3(L * 0.5f + 2f, 0f, 0f)), "Road_HeadPoolSheet.asset");
                var pool = LightBeam.Make(carPivot, "HeadlightPool", sheet, poolMat);
                pool.localPosition = new Vector3(0f, 0.05f, 0f);
                pool.localRotation = Quaternion.Euler(0f, 0f, 0.4f);
                Vector3 In(float z) => pool.InverseTransformPoint(carPivot.TransformPoint(new Vector3(RoadPlan.HeadlampLocal.x, RoadPlan.HeadlampLocal.y, z)));
                LightBeam.SetLamps(poolMat, In(RoadPlan.HeadlampLocal.z), In(-RoadPlan.HeadlampLocal.z), pool.InverseTransformDirection(carPivot.TransformDirection(ahead)));
                EditorUtility.SetDirty(beamMat);
                EditorUtility.SetDirty(poolMat);
            }

            // the fortress, readable from the hill: a beam down the face from each floodlight on its walls ("floodlights
            // on every wall"), two searchlights up on the keep and the tower combing the cloud (StoryRoad sweeps
            // "Searchlight0/1" about their local z), and the storm's glow behind it, so it stands black against the sky
            {
                var fortBeam = EnvironmentBuilder.TexMat("RoadWallFloodBeam", "Legacy Shaders/Particles/Additive", beamTex, Vector2.one, new Color(0.12f, 0.12f, 0.12f, 0.5f));
                var searchBeam = EnvironmentBuilder.TexMat("RoadSearchBeam", "Legacy Shaders/Particles/Additive", beamTex, Vector2.one, new Color(0.14f, 0.14f, 0.15f, 0.5f));
                var fortGlow = EnvironmentBuilder.TexMat("RoadWallFloodGlow", "Legacy Shaders/Particles/Additive", glowTex, Vector2.one, new Color(0.5f, 0.5f, 0.5f, 0.5f));
                var stormMat = EnvironmentBuilder.TexMat("RoadStormGlow", "Legacy Shaders/Particles/Additive", glowTex, Vector2.one, new Color(0.3f, 0.3f, 0.32f, 0.5f));
                var fort = new GameObject("FortressLights").transform;
                fort.SetParent(env, false);
                for (int i = 0; i < RoadPlan.WallFloods.Length; i++)
                {
                    var b = BeamMesh(fort, "WallFloodBeam" + i, 24f, 0.5f, 9f, fortBeam, 3);
                    b.position = RoadPlan.WallFloods[i];
                    b.rotation = Quaternion.FromToRotation(Vector3.right, RoadPlan.WallFloodAim.normalized);
                    var g = StoryBuilder.Quad(fort, "WallFloodGlow" + i, RoadPlan.WallFloods[i] + new Vector3(0f, 0f, -0.3f), new Vector2(2.6f, 2.6f), fortGlow);
                    g.rotation = Quaternion.identity;
                }
                for (int i = 0; i < RoadPlan.Searchlights.Length; i++)
                {
                    var pivot = new GameObject("Searchlight" + i).transform;
                    pivot.SetParent(fort, false);
                    pivot.position = RoadPlan.Searchlights[i];
                    pivot.rotation = Quaternion.identity;
                    var b = BeamMesh(pivot, "SearchBeam" + i, 140f, 0.8f, 16f, searchBeam, 3);
                    b.localPosition = Vector3.zero;
                    b.localRotation = Quaternion.identity;                     // along the pivot's +x; StoryRoad turns it up
                    pivot.localRotation = Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(0f, 0f, 60f);   // up over the valley (StoryRoad sweeps it)
                }
                var storm = StoryBuilder.Quad(fort, "StormGlow", new Vector3(186f, 34f, 6f), new Vector2(210f, 120f), stormMat);
                storm.rotation = Quaternion.Euler(0f, 90f, 0f);                // facing back down the road (-x)
            }

            // the floor where people stand: the top road and the stop (the climb below has no floor: the
            // car is driven along RoadPlan.Path)
            var hidden = PrototypeBuilder.Mat("RoadGroundHidden", "Unlit/Color", Color.black);
            var floor = PrototypeBuilder.Box(room, "Ground", new Vector3(-5f, -2f, 0f), new Vector3(110f, 4f, 9f), hidden);
            floor.GetComponent<Renderer>().enabled = false;

            // wet: the top road shines in the floodlight, rippling in the rain
            var mask = EnvironmentBuilder.SaveTex("RoadWetMask", StoryBuilder.WetMask(256));
            var wet = PrototypeBuilder.Mat("RoadWetTop", "ProjectInk/WetFloor", Color.white);
            wet.SetTexture("_WetTex", mask);
            wet.SetFloat("_WetScale", 0.08f);
            wet.SetFloat("_Base", 0.18f);
            wet.SetFloat("_Puddle", 0.75f);
            wet.SetFloat("_Ripple", 0.004f);
            var wetRoad = FloorQuad(env, "WetRoad", new Vector3(0f, 0.03f, -0.2f), new Vector2(96f, 5.0f), wet);
            wetRoad.gameObject.AddComponent<PlanarReflection>();

            // the floodlights' cones (the stop, the cliff road), mist on the top and low cloud on the hill
            var coneTex = EnvironmentBuilder.SaveTex("RoadCone", EnvironmentBuilder.ConeTexture(128, 256), TextureWrapMode.Clamp);
            var glowT = EnvironmentBuilder.SaveTex("RoadFloodGlowTex", EnvironmentBuilder.GlowTexture(128), TextureWrapMode.Clamp);
            var coneMat = EnvironmentBuilder.TexMat("RoadFloodCone", "Legacy Shaders/Particles/Additive", coneTex, Vector2.one, new Color(0.16f, 0.16f, 0.16f, 0.5f));
            var fglowMat = EnvironmentBuilder.TexMat("RoadFloodGlow", "Legacy Shaders/Particles/Additive", glowT, Vector2.one, new Color(0.6f, 0.6f, 0.6f, 0.5f));
            var floods = new GameObject("Floodlights").transform;
            floods.SetParent(env, false);
            foreach (var (pos, aim, nm) in new[] { (RoadPlan.StopFloodlight, new Vector3(RoadPlan.CarStop.x, 0f, RoadPlan.CarStop.z - 0.6f), "Stop"),
                                                   (new Vector3(38f, 5.9f, 1.4f), new Vector3(34f, 0f, -1.5f), "Road") })
            {
                var head = pos + new Vector3(0f, -0.15f, -0.75f);
                var cone = BeamMesh(floods, "FloodCone_" + nm, Vector3.Distance(head, aim) * 1.05f, 0.6f, pos.y * 1.1f, coneMat, 3);
                cone.position = head;
                cone.rotation = Quaternion.FromToRotation(Vector3.right, (aim - head).normalized);
                StoryBuilder.Quad(floods, "FloodGlow_" + nm, new Vector3(pos.x, pos.y - 0.1f, pos.z - 0.9f), new Vector2(2.0f, 2.0f), fglowMat);
            }
            var hazeMat = EnvironmentBuilder.TexMat("RoadMist", "Sprites/Default", null, Vector2.one, Color.white);
            StoryBuilder.HazeStrip(env, "TopMist", new Vector3(0f, 0f, 3.2f), 100f, 1.6f, hazeMat);
            StoryBuilder.HazeStrip(env, "StopMist", new Vector3(-12f, 0f, -3.6f), 30f, 0.9f, hazeMat);
            for (int k = 0; k < 5; k++)
            {
                // low cloud lying along each leg's drop side, thicker further down
                float y = -12f - k * 12f, z = -6f - k * 18f;
                StoryBuilder.HazeStrip(env, "HillMist" + k, new Vector3(-80f, y, z), 170f, 4f + k * 1.5f, hazeMat);
            }

            for (int i = 0; i < 5; i++)
                points[i] = PrototypeBuilder.Point(spawnRoot, ((SpawnKind)i).ToString(), new Vector3(20f, 0f, 0f));
            heroStart = RoadPlan.GetOutSpot;
        }

        /// <summary>Kept as an asset, so the scene can hold on to it.</summary>
        static T Saved<T>(T made, string file) where T : Object
        {
            string path = "Assets/Generated/" + file;
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(made, path);
            return made;
        }

        /// <summary>A beam of light: `planes` quads crossed round local +x, from a narrow end at the lamp to a wide
        /// end `length` along it, bright at the lamp (the cone texture, its tip up). Three planes read as a beam
        /// from any side; two (a cross) go flat seen along them.</summary>
        static Transform BeamMesh(Transform parent, string name, float length, float w0, float w1, Material m, int planes = 2)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mesh = new Mesh { name = name };
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int pl = 0; pl < planes; pl++)
            {
                float a = Mathf.PI * pl / planes;
                var axis = new Vector3(0f, Mathf.Cos(a), Mathf.Sin(a));
                int k = v.Count;
                v.Add(-axis * w0 * 0.5f); v.Add(axis * w0 * 0.5f);
                v.Add(axis * w1 * 0.5f + Vector3.right * length); v.Add(-axis * w1 * 0.5f + Vector3.right * length);
                uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(0, 0));
                tri.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateBounds();
            string path = $"Assets/Generated/Road_{name}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        internal static Transform FloorQuad(Transform parent, string name, Vector3 at, Vector2 size, Material m)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = name;
            q.transform.SetParent(parent, false);
            q.transform.position = at;
            q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            q.transform.localScale = new Vector3(size.x, size.y, 1f);
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return q.transform;
        }
    }
}
