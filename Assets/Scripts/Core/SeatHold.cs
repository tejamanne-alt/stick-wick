using UnityEngine;

namespace ProjectInk
{
    /// <summary>Somebody sitting on a chair, kept there: whatever clip plays, the hips stay at the seat's height and the
    /// feet flat on the floor in front of it. (The sitting clips can't be trusted with it: sit_bound's middle key was
    /// posed on the floor by its lowest foot, 8 cm under its first and last, so its three-second loop rode the whole man
    /// up and down in his chair; sit_shock and sit_slump sit at yet other heights.) What moves is what would: he
    /// breathes, now and then he works at the rope, he leans, a blow rocks him and he settles.
    /// Runs after the clip has posed the bones and before PuppetRig (his hands).</summary>
    [DefaultExecutionOrder(150)]
    public class SeatHold : MonoBehaviour
    {
        /// <summary>From the hips' middle down to the seat under him, for a body of scale 1.</summary>
        public const float Under = 0.074f;
        const float Ankle = 0.059f, ToeDown = 0.25f;      // standing: the ankle's height, how far the foot slopes to its toes

        /// <summary>The seat's top (world y), and the floor his feet are on.</summary>
        public float seatTop, floor;
        /// <summary>0..1: how much he breathes, how much he works at the rope.</summary>
        public float breath = 1f, struggle = 1f;
        /// <summary>Degrees he leans forward from the hips; the rate he gets there (1/s).</summary>
        public float lean, leanRate = 3f;

        Transform hips, spine, chest, head;
        readonly Transform[] thigh = new Transform[2], shin = new Transform[2], foot = new Transform[2], toes = new Transform[2];
        float leanNow, breathNow = 1f, struggleNow = 1f, phase, nextPull, pull = 9f, pullSide = 1f;
        float rock, rockV;                                // a blow: degrees back from upright, sprung

        public static SeatHold On(ClipPlayer body, float seatTop, float floor)
        {
            if (body == null) return null;
            var h = body.GetComponent<SeatHold>();
            if (h == null) h = body.gameObject.AddComponent<SeatHold>();
            h.seatTop = seatTop;
            h.floor = floor;
            h.hips = body.Bone("hips"); h.spine = body.Bone("spine"); h.chest = body.Bone("chest"); h.head = body.Bone("head");
            for (int i = 0; i < 2; i++)
            {
                string s = i == 0 ? ".L" : ".R";
                h.thigh[i] = body.Bone("thigh" + s); h.shin[i] = body.Bone("shin" + s);
                h.foot[i] = body.Bone("foot" + s); h.toes[i] = body.Bone("toes" + s);
            }
            h.nextPull = 2.5f;
            return h;
        }

        /// <summary>A blow from in front: he rocks back over the chair and settles (degrees, about).</summary>
        public void Rock(float degrees) { rockV -= degrees * 14f; }

        void LateUpdate()
        {
            if (hips == null) return;
            float dt = Time.deltaTime;
            float s = transform.lossyScale.y;
            var f = transform.right; f.y = 0f; f.Normalize();
            var side = Vector3.Cross(Vector3.up, f);           // rotating up towards forward: a lean forward

            // on the seat, over his root: never up or down with the clip
            var root = transform.position;
            hips.position = new Vector3(root.x, seatTop + Under * s, root.z);

            // his back: a slow breath, a pull at the rope every few seconds, the lean, a blow
            breathNow = Mathf.MoveTowards(breathNow, breath, dt);
            struggleNow = Mathf.MoveTowards(struggleNow, struggle, dt * 2f);
            phase += dt * 1.75f;
            float b = Mathf.Sin(phase) * breathNow;
            leanNow = Mathf.Lerp(leanNow, lean, 1f - Mathf.Exp(-leanRate * dt));
            nextPull -= dt;
            pull += dt;
            if (nextPull <= 0f) { nextPull = Random.Range(4.5f, 8f); pull = 0f; pullSide = -pullSide; }
            const float PullSecs = 1.3f;
            float env = pull < PullSecs ? Mathf.Sin(pull / PullSecs * Mathf.PI) : 0f;
            env *= env * struggleNow;
            float twist = pullSide * env * (5f + 2.5f * Mathf.Sin(pull * 11f));
            // (in steps short enough for the spring at any frame rate)
            for (float left = Mathf.Min(dt, 0.1f); left > 1e-5f; left -= 0.01f)
            {
                float h = Mathf.Min(left, 0.01f);
                rockV += (-90f * rock - 11f * rockV) * h;
                rock += rockV * h;
            }
            rock = Mathf.Max(rock, -16f);
            Turn(spine, Quaternion.AngleAxis(leanNow * 0.6f + rock * 0.5f + env * 3f, side) * Quaternion.AngleAxis(twist * 0.5f, Vector3.up));
            Turn(chest, Quaternion.AngleAxis(leanNow * 0.4f + rock * 0.4f - b * 1.1f, side) * Quaternion.AngleAxis(twist * 0.5f, Vector3.up));
            Turn(head, Quaternion.AngleAxis(-leanNow * 0.7f + rock * 0.9f + b * 0.6f, side) * Quaternion.AngleAxis(-twist * 0.6f, Vector3.up));

            // his feet: under his knees, flat on the floor
            for (int i = 0; i < 2; i++)
            {
                if (thigh[i] == null || shin[i] == null || foot[i] == null) continue;
                Vector3 S = thigh[i].position, K = shin[i].position, A = foot[i].position;
                float l1 = (K - S).magnitude, l2 = (A - K).magnitude;
                var T = new Vector3(S.x, floor + Ankle * s, S.z) + f * l1 * (i == 0 ? 0.98f : 0.93f);
                Leg(thigh[i], shin[i], foot[i], T, f + Vector3.up * 0.6f, l1, l2);
                if (toes[i] == null) continue;
                var want = f * 0.968f + Vector3.down * ToeDown;
                foot[i].rotation = Quaternion.FromToRotation(toes[i].position - foot[i].position, want) * foot[i].rotation;
                toes[i].rotation = Quaternion.FromToRotation(toes[i].up, f) * toes[i].rotation;
            }
        }

        static void Turn(Transform b, Quaternion q) { if (b != null) b.rotation = q * b.rotation; }

        /// <summary>Two bones to a point, the knee towards `pole`.</summary>
        static void Leg(Transform up, Transform low, Transform end, Vector3 T, Vector3 pole, float l1, float l2)
        {
            if (l1 < 1e-4f || l2 < 1e-4f) return;
            var S = up.position;
            var to = T - S;
            float d = Mathf.Clamp(to.magnitude, Mathf.Abs(l1 - l2) + 1e-3f, (l1 + l2) * 0.999f);
            var dir = to.normalized;
            var perp = (pole - Vector3.Dot(pole, dir) * dir).normalized;
            float c = Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2f * l1 * d), -1f, 1f);
            var K = S + dir * (c * l1) + perp * (Mathf.Sqrt(1f - c * c) * l1);
            up.rotation = Quaternion.FromToRotation(low.position - S, K - S) * up.rotation;
            low.rotation = Quaternion.FromToRotation(end.position - low.position, S + dir * d - low.position) * low.rotation;
        }
    }
}
