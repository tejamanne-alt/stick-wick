using System.Collections.Generic;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>More to fight with in fight mode's arenas (StoryArena), added to the story's sets at runtime, each in
    /// a place the set's plan says is clear (and checked against what's already there: crates, drums, weapons, the
    /// swings, the doors, him; on flat floor; otherwise it's left out):
    ///   · the street, under the railway: two chains hanging from the deck's underside (StreetPlan, the deck at 6.4 m
    ///     over the lane from x 63 to 91) to swing on: grab, pump, kick them in passing, let go into a flying kick;
    ///   · the park's playground: monkey bars (a bar end-on to the camera on two posts: giant circles, a swing kick);
    ///   · a plain wooden table in the lane of the warehouse's bays, the street, the park and Kessel Hill's road and
    ///     courtyard (BreakTable: stood on, or gone through by a man knocked onto it);
    ///   · the house keeps its own: the glass coffee table, the furniture, the bleach and the wine.
    /// The warehouse already has its hoist chain over the racking and the bar over the mezzanine (StoryBuilder).</summary>
    public static class ArenaKit
    {
        static GameObject root;
        static Material wood, steel, chain;

        public static void Dress(int chapter, int arena, float x0, float x1, float floorY, Material weaponMat)
        {
            if (root != null) Object.Destroy(root);
            root = new GameObject("ArenaKit");
            Mats();
            if (arena < 0) return;                                            // the boss's ground: his set piece is the dressing
            switch (chapter)
            {
                case 1:                                                       // the warehouse: a workbench in every bay
                    Table(Spot(x0, x1, floorY, 0.62f, 0.4f, 0.8f), floorY);
                    break;
                case 3:                                                       // the street
                    if (arena == 2) { Chain(70.8f); Chain(83.5f); }
                    else Table(Spot(x0, x1, floorY, 0.55f, 0.75f, 0.35f), floorY);
                    break;
                case 5:                                                       // the park
                    if (arena == 1) MonkeyBars(Spot(x0, x1, floorY, 0.32f, 0.22f, 0.45f), floorY);
                    Table(Spot(x0, x1, floorY, 0.7f, 0.5f, 0.85f), floorY);
                    break;
                case 6:                                                       // Kessel Hill: the road and the courtyard
                    if (arena == 0 || arena == 3) Table(Spot(x0, x1, floorY, 0.6f, 0.4f, 0.75f), floorY);
                    break;
            }
        }

        static void Mats()
        {
            if (wood != null) return;
            var sh = Shader.Find("Unlit/Color");
            wood = new Material(sh) { color = new Color(0.22f, 0.19f, 0.16f) };
            steel = new Material(sh) { color = new Color(0.16f, 0.17f, 0.18f) };
            chain = new Material(Shader.Find("Sprites/Default")) { color = new Color(0.12f, 0.12f, 0.13f) };
        }

        /// <summary>The first of these places along the zone (fractions of it) that's clear, or NaN.</summary>
        static float Spot(float x0, float x1, float y, params float[] fractions)
        {
            var hero = Object.FindAnyObjectByType<HeroController>();
            var wd = WaveDirector.Instance;
            foreach (var f in fractions)
            {
                float x = Mathf.Lerp(x0 + 1.6f, x1 - 1.6f, f);
                if (Clear(x, y, hero, wd)) return x;
            }
            return float.NaN;
        }

        static bool Clear(float x, float y, HeroController hero, WaveDirector wd)
        {
            const float gap = 1.5f;
            if (hero != null && Mathf.Abs(hero.transform.position.x - x) < 2.2f) return false;
            foreach (var c in Crate.All) if (c != null && Mathf.Abs(c.transform.position.x - x) < gap) return false;
            foreach (var d in OilDrum.All) if (d != null && Mathf.Abs(d.transform.position.x - x) < gap) return false;
            foreach (var w in WeaponPickup.All) if (w != null && Mathf.Abs(w.transform.position.x - x) < gap) return false;
            foreach (var t in Throwable.All) if (t != null && Mathf.Abs(t.transform.position.x - x) < 1.0f && Mathf.Abs(t.transform.position.z) < 1.2f) return false;
            foreach (var s in Swingable.All) if (s != null && Mathf.Abs(s.Grip.x - x) < gap) return false;
            foreach (var p in SetPiece.All) if (p != null && Mathf.Abs(p.transform.position.x - x) < gap && Mathf.Abs(p.transform.position.z) < 1.2f) return false;
            foreach (var g in GlassTable.FindObjectsByType<GlassTable>(FindObjectsSortMode.None)) if (Mathf.Abs(g.transform.position.x - x) < gap) return false;
            if (wd != null)
                foreach (var k in new[] { SpawnKind.RightDoor, SpawnKind.LeftDoor })
                {
                    var t = wd.spawnPoints[(int)k];
                    if (t != null && Mathf.Abs(t.position.x - x) < 1.8f) return false;
                }
            // flat floor at his level, the whole width of it
            for (float dx = -0.7f; dx <= 0.71f; dx += 0.35f)
                if (Mathf.Abs(Fighter.GroundY(new Vector3(x + dx, y + 0.5f, 0f), 0.6f) - y) > 0.06f) return false;
            return true;
        }

        static Transform Box(string name, Vector3 pos, Vector3 size, Material m, Transform parent, bool collider = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (!collider) Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = size;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        static void Table(float x, float y)
        {
            if (float.IsNaN(x)) return;
            var t = new GameObject("ArenaTable").transform;
            t.SetParent(root.transform, false);
            t.position = new Vector3(x, y, 0f);
            float top = BreakTable.TopY;
            Box("Top", new Vector3(x, y + top - 0.03f, 0f), new Vector3(BreakTable.HalfW * 2f, 0.06f, 0.62f), wood, t, true);
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f })
                    Box("Leg", new Vector3(x + sx * (BreakTable.HalfW - 0.07f), y + (top - 0.06f) * 0.5f, sz * 0.24f), new Vector3(0.06f, top - 0.06f, 0.06f), wood, t);
            Box("Rail", new Vector3(x, y + top - 0.12f, 0f), new Vector3(BreakTable.HalfW * 2f - 0.14f, 0.05f, 0.5f), wood, t);
            t.gameObject.AddComponent<BreakTable>();
        }

        static void Chain(float x)
        {
            // from the deck's underside over the lane (the street set: DECK_Z 6.4), the grip at about 2.1 m
            var anchor = new Vector3(x, 6.35f, 0f);
            const float length = 4.25f;
            var go = new GameObject("ArenaChain");
            go.transform.SetParent(root.transform, false);
            go.transform.position = anchor;
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = chain;
            lr.positionCount = 2;
            lr.useWorldSpace = true;
            lr.widthMultiplier = 0.05f;
            lr.startColor = lr.endColor = new Color(0.12f, 0.12f, 0.13f, 1f);
            lr.SetPosition(0, anchor);
            lr.SetPosition(1, anchor + Vector3.down * length);
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var sw = go.AddComponent<Swingable>();
            sw.kind = SwingKind.Rope;
            sw.anchor = anchor;
            sw.length = length;
            sw.line = lr;
            Box("Bracket", anchor + Vector3.up * 0.04f, new Vector3(0.22f, 0.1f, 0.22f), steel, go.transform);
            Box("Hook", anchor + Vector3.down * length, new Vector3(0.1f, 0.14f, 0.1f), steel, go.transform);
        }

        static void MonkeyBars(float x, float y)
        {
            if (float.IsNaN(x)) return;
            float h = 2.35f;
            var go = new GameObject("ArenaBars");
            go.transform.SetParent(root.transform, false);
            var centre = new Vector3(x, y + h, 0f);
            go.transform.position = centre;
            // two posts either side of the lane, the bar across between them (end-on to the camera)
            foreach (var sz in new[] { -0.55f, 0.55f })
                Box("Post", new Vector3(x, y + (h + 0.1f) * 0.5f, sz), new Vector3(0.08f, h + 0.1f, 0.08f), steel, go.transform);
            var rod = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(rod.GetComponent<Collider>());
            rod.name = "Rod";
            rod.transform.SetParent(go.transform, false);
            rod.transform.position = centre;
            rod.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            rod.transform.localScale = new Vector3(0.06f, 0.55f, 0.06f);
            rod.GetComponent<Renderer>().sharedMaterial = steel;
            var sw = go.AddComponent<Swingable>();
            sw.kind = SwingKind.Bar;
            sw.anchor = centre;
        }
    }
}
