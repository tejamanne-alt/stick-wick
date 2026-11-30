using System.Collections.Generic;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>A plain wooden table in the fight lane (fight mode's arenas: ArenaKit). Fighters can stand on it, like a
    /// crate. A man knocked down onto it (or on the floor against it) goes through it: it splits and folds, the top
    /// gone, splinters everywhere, extra damage, and if that finishes him it's a kill by the room (slow motion in
    /// fight mode). Once.</summary>
    public class BreakTable : MonoBehaviour
    {
        public static readonly List<BreakTable> All = new List<BreakTable>();
        public const float HalfW = 0.6f, TopY = 0.76f;

        bool broken;
        readonly HashSet<Enemy> down = new HashSet<Enemy>();
        Collider top;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void Start() { top = GetComponentInChildren<Collider>(); }

        void Update()
        {
            if (broken) return;
            float x = transform.position.x, y = transform.position.y;
            foreach (var e in Enemy.All)
            {
                if (e == null) continue;
                bool isDown = e.IsDown || !e.Alive;
                if (!isDown) { down.Remove(e); continue; }
                if (down.Contains(e)) continue;
                down.Add(e);                                   // he just went down: on it, or against it?
                var p = e.transform.position;
                if (Mathf.Abs(p.x - x) < HalfW + 0.25f && p.y > y - 0.3f && p.y < y + TopY + 0.6f) { Break(e); return; }
            }
        }

        void Break(Enemy e)
        {
            broken = true;
            var at = transform.position + Vector3.up * TopY;
            // the top and the legs go: two halves tipped into a V on the floor
            foreach (Transform c in transform) c.gameObject.SetActive(false);
            if (top != null) top.enabled = false;
            var wood = GetComponentInChildren<Renderer>(true) != null ? GetComponentInChildren<Renderer>(true).sharedMaterial : null;
            for (int s = -1; s <= 1; s += 2)
            {
                var half = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(half.GetComponent<Collider>());
                half.name = "Half";
                half.transform.SetParent(transform, false);
                half.transform.position = transform.position + new Vector3(s * 0.3f, 0.16f, 0f);
                half.transform.rotation = Quaternion.Euler(0f, 0f, -s * 28f);
                half.transform.localScale = new Vector3(0.62f, 0.05f, 0.6f);
                if (wood != null) half.GetComponent<Renderer>().sharedMaterial = wood;
            }
            Sound.Play(Sfx.Crate, 1f, at, 0.8f);
            Sound.Play(Sfx.BodyFall, 1f, at, 0.85f);
            bool wasAlive = e.Alive;
            e.HeldDamage(16f);
            if (InkFx.Instance != null)
            {
                InkFx.Instance.Splash(at, Vector3.up, 38, new Color(0.36f, 0.3f, 0.24f));
                InkFx.Instance.ImpactFlash(0.04f);
            }
            if (CameraDirector.Instance != null) CameraDirector.Instance.Shake(0.22f, 0.25f);
            if (TimeController.Instance != null) TimeController.Instance.HitStop(6);
            var wd = WaveDirector.Instance;
            if (wd != null)
            {
                if (wasAlive && !e.Alive) wd.OnEnvironmentKill(e, "THROUGH THE TABLE!", 220);
                else wd.AddStyle(160, "THROUGH THE TABLE!");
            }
        }
    }
}
