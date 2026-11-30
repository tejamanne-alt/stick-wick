using UnityEngine;

namespace ProjectInk
{
    /// <summary>A prop held in a hand (the walkie-talkie), placed every frame after the clip and the arm IK have posed
    /// the hand (PuppetRig solves in LateUpdate; this runs after it): its grip point in the palm, turned as `aim` says
    /// in the world, not as the hand bone happens to be twisted (an arm lifted by IK keeps the clip's wrist, so a prop
    /// riding the bone points wherever the forearm does: into his face, at the mouth). The prop keeps its own size
    /// whatever the body's scale (it is not parented to the bones).</summary>
    [DefaultExecutionOrder(500)]
    public class HandProp : MonoBehaviour
    {
        public Transform hand, fingers;
        /// <summary>The point of the prop (its own frame, metres) that sits in the palm.</summary>
        public Vector3 grip;
        /// <summary>The prop's world rotation for this frame (the turn is eased towards it).</summary>
        public System.Func<Quaternion> aim;
        /// <summary>How fast the prop turns to a new aim (1/s); 0 snaps.</summary>
        public float turnRate = 9f;
        Quaternion now;
        bool placed;

        /// <summary>Put a prop in a hand. `fingers` (the hand's child bone, the knuckles) places the palm between them.</summary>
        public static HandProp Hold(Transform prop, Transform hand, Transform fingers, Vector3 grip, System.Func<Quaternion> aim)
        {
            if (prop == null) return null;
            prop.SetParent(null, true);
            prop.localScale = Vector3.one;
            var h = prop.GetComponent<HandProp>();
            if (h == null) h = prop.gameObject.AddComponent<HandProp>();
            h.hand = hand;
            h.fingers = fingers;
            h.grip = grip;
            h.aim = aim;
            h.placed = false;
            h.Place(0f);
            return h;
        }

        /// <summary>The middle of the palm: a little over halfway from the wrist to the knuckles.</summary>
        public Vector3 Palm => hand == null ? transform.position : fingers != null ? Vector3.Lerp(hand.position, fingers.position, 0.55f) : hand.position;

        void LateUpdate() => Place(Time.deltaTime);

        public void Place(float dt)
        {
            if (hand == null) return;
            var want = aim != null ? aim() : hand.rotation;
            now = !placed || turnRate <= 0f ? want : Quaternion.Slerp(now, want, 1f - Mathf.Exp(-turnRate * dt));
            placed = true;
            transform.rotation = now;
            transform.position = Palm - now * grip;
        }

        // ---------------------------------------------------------------- the walkie's three holds
        // The walkie's frame (StoryControls.MakeWalkie): +y up to the antenna, the front (speaker, screen) towards -z.

        /// <summary>Where the walkie sits in the fist: the lower half of its body (60 x 130 x 35 mm).</summary>
        public static readonly Vector3 WalkieGrip = new Vector3(0f, 0.05f, 0f);

        /// <summary>Held at the side, carried: tipped well forward out of the fist (upright it would run up inside the
        /// forearm of a hanging hand and not be seen), its screen turned out from the body. f: the way the body faces;
        /// out: from the body to the hand, on the ground.</summary>
        public static Quaternion WalkieAtSide(Vector3 f, Vector3 out_) => Quaternion.LookRotation(-(out_ + Vector3.up * 0.25f), f * 0.75f + Vector3.up * 0.65f);

        /// <summary>Held before the chest, looked at: the screen tipped up to his face, the top away from him.</summary>
        public static Quaternion WalkieAtChest(Vector3 f) => Quaternion.LookRotation(f * 0.5f - Vector3.up * 0.85f, f);

        /// <summary>Held up to talk into: the speaker to the mouth, the antenna up and leaning a little away from the face.</summary>
        public static Quaternion WalkieAtMouth(Vector3 f) => Quaternion.LookRotation(f - Vector3.up * 0.25f, Vector3.up + f * 0.2f);

        /// <summary>The walkie's aim from where the hand is: at the side, before the chest or up at the mouth, blended
        /// by the palm's distance from the mouth and its height between the hips and the chest.</summary>
        public static Quaternion WalkieAim(Vector3 palm, Vector3 f, Vector3 mouth, Vector3 hips, Vector3 chest, float scale, bool showFront = false)
        {
            f.y = 0f;
            f = f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.right;
            float talk = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f * scale, 0.28f * scale, Vector3.Distance(palm, mouth)));
            float up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(hips.y, chest.y, palm.y));
            var out_ = palm - chest;
            out_.y = 0f;
            out_ -= Vector3.Dot(out_, f) * f;
            out_ = out_.sqrMagnitude > 1e-6f ? out_.normalized : Vector3.Cross(Vector3.up, f);
            var held = showFront ? Quaternion.LookRotation(-(f + Vector3.up * 0.45f), Vector3.up) : WalkieAtChest(f);
            return Quaternion.Slerp(Quaternion.Slerp(WalkieAtSide(f, out_), held, up), WalkieAtMouth(f), talk);
        }
    }
}
