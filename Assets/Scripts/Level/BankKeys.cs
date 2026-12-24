using UnityEngine;

namespace ProjectInk
{
    /// <summary>The front of box 417 and its two keys (tools/blender/build_key.py: Resources/Story/Props/Keys): the brass number plate,
    /// two locks standing out of the door whose barrels turn, the guard key on its steel disc and his own on its leather tag.
    /// Each goes in by a hand and is let go; turned, the tag goes on hanging straight.</summary>
    public class BankKeys : MonoBehaviour
    {
        /// <summary>The locks, from the box's middle (its own two keyholes); the plate over its painted number. The faces' z.</summary>
        static readonly Vector3 LockL = new Vector3(0.08f, 0f, -0.0055f), LockR = new Vector3(0.17f, 0f, -0.0055f), PlateAt = new Vector3(-0.08f, 0.02f, 0.0005f);
        const float Size = 1.35f, Out = 0.075f;

        static GameObject model;
        static Material mat;
        static bool tried;

        class One { public Transform root, turn, plug, hand; public float into, turned, held, wantHeld; public int from; }
        readonly One[] keys = { new One { from = -1 }, new One { from = 1 } };
        Transform front;

        static bool Load()
        {
            if (!tried)
            {
                tried = true;
                model = Resources.Load<GameObject>("Story/Props/Keys");
                var tex = Resources.Load<Texture2D>("Story/Props/Keys");
                var sh = Resources.Load<Shader>("Story/Props/Pistol");                      // (the same metal under the same kind of light)
                if (sh == null) sh = Shader.Find("Unlit/Texture");
                if (model != null && tex != null) mat = new Material(sh) { mainTexture = tex, name = "BankKeys" };
            }
            return model != null && mat != null;
        }

        /// <summary>On the door whose middle is `box`. Null without the model. `his`, `bank`: the colours of the two hands.</summary>
        public static BankKeys On(Vector3 box, Color his, Color bank)
        {
            if (!Load()) return null;
            var b = new GameObject("Box417Front").AddComponent<BankKeys>();
            b.transform.position = box;
            b.front = b.Frame("Front", b.transform, Vector3.zero, 1f);
            b.Piece("Plate", b.Frame("PlateAt", b.front, PlateAt, 1f));
            for (int i = 0; i < 2; i++)
            {
                var k = b.keys[i];
                var at = i == 0 ? LockL : LockR;
                b.Piece("Lock", b.Frame("LockAt", b.front, at, Size));
                k.plug = b.Frame("PlugAt", b.front, at, Size);
                b.Piece("Plug", k.plug);
                k.root = b.Frame(i == 0 ? "HisKeyAt" : "BankKeyAt", b.transform, at, Size);
                k.turn = b.Frame("Turn", k.root, Vector3.zero, 1f);
                b.Piece(i == 0 ? "HisKey" : "BankKey", k.turn);
                b.Piece(i == 0 ? "HisTag" : "BankTag", k.root);
                k.hand = Hand(k.root, i == 0 ? his : bank, k.from);
                k.root.gameObject.SetActive(false);
            }
            return b;
        }

        Transform Frame(string n, Transform parent, Vector3 at, float size)
        {
            var t = new GameObject(n).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            t.localScale = Vector3.one * size;
            return t;
        }

        /// <summary>One named part of the model under `to`, in its own frame.</summary>
        void Piece(string part, Transform to)
        {
            var m = Instantiate(model, to, false).transform;
            m.name = part;
            StoryIntro.AlignProp(m);
            foreach (var r in m.GetComponentsInChildren<Renderer>(true))
            {
                r.enabled = r.name == part;
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            foreach (var c in m.GetComponentsInChildren<Collider>(true)) Destroy(c);
        }

        /// <summary>A hand as these people have them: a round palm, a finger and a thumb on the key's bow, the arm going off to its man.</summary>
        static Transform Hand(Transform root, Color c, int side)
        {
            var h = new GameObject("KeyHand").transform;
            h.SetParent(root, false);
            var m = new Material(Shader.Find("Unlit/Color")) { color = c };
            void Limb(Vector3 a, Vector3 b, float r)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(h, false);
                g.transform.localPosition = (a + b) * 0.5f;
                g.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
                g.transform.localScale = new Vector3(r * 2f, (b - a).magnitude * 0.5f + r, r * 2f);
                var rd = g.GetComponent<Renderer>();
                rd.sharedMaterial = m;
                rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // (metres at the key's own size: finger and thumb either side of the bow, z -0.03)
            var palm = new Vector3(side * 0.012f, -0.012f, -0.082f);
            Limb(new Vector3(0.0065f, 0.002f, -0.027f), new Vector3(0.013f, 0.004f, -0.052f), 0.0062f);
            Limb(new Vector3(0.013f, 0.004f, -0.052f), palm + new Vector3(0.006f, 0.006f, 0.008f), 0.0072f);
            Limb(new Vector3(-0.0065f, -0.001f, -0.028f), new Vector3(-0.013f, -0.004f, -0.050f), 0.0068f);
            Limb(new Vector3(-0.013f, -0.004f, -0.050f), palm + new Vector3(-0.006f, 0f, 0.008f), 0.0078f);
            for (int i = 0; i < 3; i++) Limb(palm + new Vector3(0.004f, -0.008f - 0.011f * i, 0.018f), palm + new Vector3(0.012f, -0.006f - 0.011f * i, -0.004f), 0.0070f);      // the others, curled
            Limb(palm, palm + new Vector3(side * 0.004f, -0.016f, -0.010f), 0.021f);
            Limb(palm + new Vector3(side * 0.006f, -0.014f, -0.014f), palm + new Vector3(side * 0.05f, -0.24f, -0.17f), 0.0185f);        // (from below: across the locks it hid the turn)
            return h;
        }

        One Key(bool bank) => keys[bank ? 1 : 0];

        /// <summary>How far in: 0 before the lock, 1 home.</summary>
        public void Into(bool bank, float u)
        {
            var k = Key(bank);
            if (!k.root.gameObject.activeSelf) k.held = k.wantHeld;                 // it comes in the hand
            k.root.gameObject.SetActive(true);
            k.into = Mathf.Clamp01(u);
        }

        /// <summary>The hand on it, or let go and drawn away.</summary>
        public void Hold(bool bank, bool on) => Key(bank).wantHeld = on ? 1f : 0f;

        /// <summary>Both turned: 0 upright, 1 a quarter round, the barrels with them.</summary>
        public void Turn(float u) { foreach (var k in keys) k.turned = u; }

        public void Hide() => gameObject.SetActive(false);

        void LateUpdate()
        {
            for (int i = 0; i < 2; i++)
            {
                var k = keys[i];
                k.held = Mathf.MoveTowards(k.held, k.wantHeld, Time.unscaledDeltaTime * 2.6f);
                var home = i == 0 ? LockL : LockR;
                // it comes up to the lock, finds it, slides in
                float a = Mathf.SmoothStep(0f, 1f, k.into / 0.55f), b = Mathf.SmoothStep(0f, 1f, (k.into - 0.6f) / 0.4f);
                k.root.localPosition = home + new Vector3(k.from * 0.05f * (1f - a), -0.15f * (1f - a), -(Out * (1f - b) + 0.10f * (1f - a)));
                k.turn.localRotation = Quaternion.Euler(0f, 0f, -90f * k.turned);
                k.plug.localRotation = k.turn.localRotation;
                float off = 1f - Mathf.SmoothStep(0f, 1f, k.held);
                k.hand.localPosition = new Vector3(k.from * 0.06f, -0.17f, -0.10f) * off;
                k.hand.localRotation = Quaternion.Euler(0f, 0f, -24f * k.turned);
                k.hand.gameObject.SetActive(off < 0.995f);
            }
        }
    }
}
