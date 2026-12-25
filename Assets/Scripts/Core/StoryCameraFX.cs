using UnityEngine;

namespace ProjectInk
{
    /// <summary>Two lens effects for the story's cinematics, with no custom shaders:
    /// BLUR (waking eyes out of focus): the frame is halved a few times over and brought back up, so it softens;
    /// GLITCH (a fractured memory): horizontal slices of the frame jump sideways for a frame or two.
    /// Costs nothing when both are zero (the component switches itself off).</summary>
    [RequireComponent(typeof(Camera))]
    public class StoryCameraFX : MonoBehaviour
    {
        public static StoryCameraFX Instance { get; private set; }

        /// <summary>0 = sharp, 1 = badly out of focus.</summary>
        public float Blur;
        /// <summary>0 = clean, 1 = torn apart.</summary>
        public float Glitch;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        public static void Set(float blur, float glitch)
        {
            if (Instance == null) return;
            Instance.Blur = blur;
            Instance.Glitch = glitch;
            Instance.enabled = blur > 0.01f || glitch > 0.01f;
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            Texture frame = src;
            RenderTexture soft = null;
            if (Blur > 0.01f)
            {
                // halved again and again, and brought back up the same way: every step blends its neighbours, so it goes soft like
                // a lens out of focus (shrunk to a sixteenth in one go it only took one pixel in many: a blocky picture)
                float depth = Mathf.Lerp(0.6f, 4f, Blur);
                int steps = Mathf.CeilToInt(depth);
                src.filterMode = FilterMode.Bilinear;
                var from = src;
                for (int i = 0; i < steps; i++) from = Half(from, src, Mathf.Pow(2f, Mathf.Min(i + 1, depth)));       // (the last by part of a step: it clears without jumps)
                for (int i = steps - 1; i >= 1; i--) from = Half(from, src, Mathf.Pow(2f, i));
                soft = from;
                frame = soft;
            }
            Graphics.Blit(frame, dst);
            if (Glitch > 0.01f)
            {
                int w = dst != null ? dst.width : Screen.width, h = dst != null ? dst.height : Screen.height;
                RenderTexture.active = dst;
                GL.PushMatrix();
                GL.LoadPixelMatrix(0, w, h, 0);
                int slices = 7 + Mathf.RoundToInt(Glitch * 9f);
                for (int i = 0; i < slices; i++)
                {
                    float y = Random.value * h;
                    float sh = h * Random.Range(0.01f, 0.07f) * (0.5f + Glitch);
                    float dx = (Random.value - 0.5f) * w * 0.12f * Glitch;
                    Graphics.DrawTexture(new Rect(dx, y, w, sh), frame, new Rect(0f, 1f - (y + sh) / h, 1f, sh / h), 0, 0, 0, 0);
                }
                GL.PopMatrix();
            }
            if (soft != null) RenderTexture.ReleaseTemporary(soft);
        }

        /// <summary>`from` drawn at 1/`div` of the frame's size (the one before it is let go, unless it's the frame itself).</summary>
        static RenderTexture Half(RenderTexture from, RenderTexture frame, float div)
        {
            var to = RenderTexture.GetTemporary(Mathf.Max(8, Mathf.RoundToInt(frame.width / div)), Mathf.Max(8, Mathf.RoundToInt(frame.height / div)), 0, frame.format);
            to.filterMode = FilterMode.Bilinear;
            Graphics.Blit(from, to);
            if (from != frame) RenderTexture.ReleaseTemporary(from);
            return to;
        }
    }
}
