using UnityEngine;

namespace ProjectInk
{
    /// <summary>The lower half of an apron: from the waist down the front of the thighs, so it hangs when he stands, swings with his step and
    /// lies over his lap when he sits (fixed to the hips it went down through the chair).</summary>
    [DefaultExecutionOrder(600)]                     // after the seat, the limbs and the props have settled
    public class ApronSkirt : MonoBehaviour
    {
        Transform hips, thL, thR, shL, shR;
        Vector3 down = Vector3.down;
        bool started;

        public static void On(ClipPlayer body, Transform cloth)
        {
            if (body == null || cloth == null) return;
            var a = cloth.gameObject.AddComponent<ApronSkirt>();
            a.hips = body.Bone("hips");
            a.thL = body.Bone("thigh.L"); a.thR = body.Bone("thigh.R");
            a.shL = body.Bone("shin.L"); a.shR = body.Bone("shin.R");
            a.front = cloth.localPosition;
            a.front.y = 0f;
            a.front.Normalize();
        }

        Vector3 front;

        void LateUpdate()
        {
            if (hips == null || thL == null || thR == null || shL == null || shR == null) return;
            float size = transform.lossyScale.y / Mathf.Max(1e-4f, transform.localScale.y);
            // the leg that's further forward carries it
            var f = hips.TransformDirection(front);
            Vector3 dl = (shL.position - thL.position).normalized, dr = (shR.position - thR.position).normalized;
            float k = Mathf.Clamp01(0.5f + Vector3.Dot(dr - dl, f) * 0.9f);
            var want = Vector3.Slerp(dl, dr, k);
            if (want.sqrMagnitude < 0.01f) return;
            down = started ? Vector3.Slerp(down, want.normalized, 1f - Mathf.Exp(-16f * Time.deltaTime)).normalized : want.normalized;
            started = true;
            var side = Vector3.Cross(f, hips.up).normalized;
            var n = Vector3.Cross(side, down).normalized;                    // out of the thighs' front (their top, sat down)
            if (Vector3.Dot(n, f + hips.up) < 0f) n = -n;
            var top = (thL.position + thR.position) * 0.5f + hips.up * (0.02f * size);
            transform.SetPositionAndRotation(top + down * (transform.localScale.y * 0.5f * size) + n * (0.077f * size), Quaternion.LookRotation(n, -down));
        }
    }
}
