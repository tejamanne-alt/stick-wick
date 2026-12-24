using UnityEngine;

namespace ProjectInk
{
    /// <summary>A wall on the camera side of the building (the warehouse's front walls). It is
    /// really there, and every shot from inside sees it; while the camera is outside it (the
    /// side-on fight, and the cinematic angles from beyond it) it is cut away, so we see in.</summary>
    [DefaultExecutionOrder(5000)]                    // after the camera has moved: before it, a cut from inside to outside showed the wall for a frame
    public class CutawayWall : MonoBehaviour
    {
        [Tooltip("World z of the wall's inner face: the camera further out than this sees through it.")]
        public float insideZ = -1.15f;
        /// <summary>A story shot from outside wants the house whole (the street at dusk): show every front wall.</summary>
        public static bool ShowAll;
        Renderer[] rs;
        bool shown = true;
        float innerZ, x0, x1;

        // Walls whose insideZ lies in the thickness of the wall, or beyond it: their real inner face (a hair on our side).
        // A camera gliding out through one passed the inner face first, and until insideZ the wall it was in filled the picture.
        static float InnerFace(string wall, float insideZ)
        {
            if (wall.StartsWith("HomeFront") || wall.StartsWith("BankFront")) return -1.95f;
            if (wall.StartsWith("FortHallFront")) return -2.45f;
            return insideZ;
        }

        void Awake()
        {
            rs = GetComponentsInChildren<Renderer>(true);
            innerZ = Mathf.Max(insideZ, InnerFace(name, insideZ));
            x0 = float.MaxValue; x1 = float.MinValue;
            foreach (var r in rs) { x0 = Mathf.Min(x0, r.bounds.min.x); x1 = Mathf.Max(x1, r.bounds.max.x); }
        }

        void LateUpdate()
        {
            var c = Camera.main;
            if (c == null) return;
            // cut away from its inner face out; past its ends (the pavement beside the bank) only from beyond it
            var p = c.transform.position;
            bool show = ShowAll || p.z > (p.x > x0 && p.x < x1 ? innerZ : insideZ);
            if (show == shown) return;
            shown = show;
            foreach (var r in rs) if (r != null) r.enabled = show;
        }
    }
}
