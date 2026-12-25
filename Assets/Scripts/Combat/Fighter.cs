using UnityEngine;

namespace ProjectInk
{
    public struct HitInfo
    {
        public float damage;
        public int direction;      // +1 pushes towards +X, -1 towards -X
        public float knockback;    // horizontal speed, m/s
        public bool knockdown;     // launch and fall
        public bool heavy;
        public bool hitsDowned;    // can hit an enemy that is already down (finishers, throws)
        public float lift;         // upward launch speed (the sword's rising cut), 0 = default
        public bool low;           // a kick or a slide: goes under a held shield
        public string react;       // the clip the man hit plays (hit_body, hit_legs, hit_chin...); empty = the default
        public Fighter attacker;
    }

    /// <summary>Shared body for the hero and enemies: health, facing, simple 2.5D physics
    /// (gravity, ground snapping on floors and stairs) and tint flashes.</summary>
    public abstract class Fighter : MonoBehaviour
    {
        public ClipPlayer body;
        public float maxHealth = 100f;
        public float gravity = 22f;
        public float arenaMinX = -12.5f, arenaMaxX = 12.5f;

        public float Health { get; protected set; }
        public bool Alive => Health > 0f;
        /// <summary>Back to full health (the training ground's sparring partners, the hero there).</summary>
        public void HealFull() { if (Alive) Health = maxHealth; }
        /// <summary>Some health back (never past full).</summary>
        public void HealBy(float amount) { if (Alive) Health = Mathf.Min(maxHealth, Health + amount); }
        public int Facing { get; private set; } = 1;
        public bool Grounded { get; protected set; } = true;
        /// <summary>Chibi proportions: about 1.45 m tall, hips at 0.70 m. Melee reaches scale with it.</summary>
        public const float BodyScale = 0.76f;
        public Vector3 Chest => transform.position + Vector3.up * 0.92f * transform.localScale.y;
        public float Reach(AttackData a)
        {
            if (a.ranged) return a.reach;
            // a hand-keyed clip (the V3 body) knows the distance at which it lands where it was keyed
            var e = body != null && body.moves != null && a.clip != null ? body.moves.Get(a.clip) : null;
            if (e != null && e.reach > 0f) return e.reach * transform.localScale.x;
            return a.reach * BodyScale * transform.localScale.x;
        }

        [Tooltip("The eyes (built by FighterFactory): two small white ovals that blink.")]
        public Transform[] eyes;
        [Tooltip("How tall the eyes are when open (0.07 round; smaller reads as narrowed slits).")]
        public float eyeOpenY = 0.07f;
        float nextBlink, blinkUntil;
        bool facingSet;

        protected Vector3 velocity;
        /// <summary>How fast the body is moving (props read it: a man flung through a rack shakes it).</summary>
        public Vector3 Velocity => velocity;
        Renderer[] renderers;
        MaterialPropertyBlock _block;
        /// <summary>Made on first use (Unity forbids it in a field initializer); survives a script reload.</summary>
        MaterialPropertyBlock block => _block ??= new MaterialPropertyBlock();
        Color baseColor = Color.black, tintColor;
        float tintUntil;
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int InkCenterId = Shader.PropertyToID("_InkCenter");
        Transform hipsBone;
        bool hipsLooked;

        /// <summary>The ground a scene's "walk" at 1x was paced to cover (m/s), and the everyday walk's own ground speed.</summary>
        public const float SceneWalkPace = 1.18f, EverydayWalkClip = 1.059f;

        // ------------------------------------------------------------------ feet that hold the ground
        // In a scene he is moved by hand, along a path, easing in and out, and his walk was asked for at one rate: faster or
        // slower than that, he skated. So in scenes a walk steps at the pace he is really going, whatever rate it was given.
        /// <summary>The ground each walk covers at 1x (m/s), measured: the speed at which its standing foot stays put.</summary>
        static readonly System.Collections.Generic.Dictionary<string, float> Paces = new System.Collections.Generic.Dictionary<string, float>
        {
            { "walk", 1.05f }, { "walk_alone", 0.97f }, { "carry_walk", 1.24f }, { "sneak", 0.8f }, { "katana_walk", 1.3f }, { "rod_walk", 1.39f },
            { "guard_back", 0.71f }, { "rod_back", 0.6f }, { "katana_back", 0.75f },
        };
        Vector3 strideAt;
        Vector3 strideWay, strideFace;
        float stride = -1f;

        /// <summary>Last thing every frame: `scene`, a scene is moving him.</summary>
        protected void MatchStride(bool scene)
        {
            float dt = Time.deltaTime;
            var at = transform.position;
            var way = at - strideAt;
            way.y = 0f;
            float v = dt > 0f ? way.magnitude / dt : 0f;
            strideAt = at;
            var face = transform.right;
            // (set to face left or right and left so: a scene that turns him itself, along his path or to somebody, knows best)
            bool held = Mathf.Abs(face.z) < 0.02f && Vector3.Dot(face, strideFace) > 0.9999f;
            strideFace = face;
            if (!scene || body == null || body.CurrentName == null || transform.parent != null || !Paces.TryGetValue(body.CurrentName, out float pace))
            {
                stride = -1f;
                if (body != null) body.Veer = 0f;
                return;
            }
            if (dt <= 0f || v > 7f) return;                              // (a cut: he is somewhere else, not going there)
            if (stride < 0f && v < 0.25f) return;                        // (not off yet)
            if (stride < 0f) { stride = v; strideWay = way / dt; }
            float ease = 1f - Mathf.Exp(-14f * dt);
            stride = Mathf.Lerp(stride, v, ease);
            strideWay = Vector3.Lerp(strideWay, way / dt, ease);
            // and his body is turned the way he's going (moved across the way he faced, he walked one way and went another);
            // backing off, it stays as it is
            if (!held || body.CurrentName.EndsWith("_back")) body.Veer = 0f;
            else if (strideWay.magnitude > 0.35f)
            {
                float off = Vector3.SignedAngle(face, strideWay, Vector3.up);
                body.Veer = Mathf.Abs(off) > 15f && Mathf.Abs(off) < 130f ? off : 0f;
            }
            body.RunAt(Mathf.Clamp(stride / (pace * Mathf.Max(0.1f, transform.lossyScale.y)), 0.3f, 2.1f));
        }

        protected virtual void Awake()
        {
            Health = maxHealth;
            if (body == null) body = GetComponentInChildren<ClipPlayer>();
            body.CalibrateFacing();
            // the everyday walk (from life, tools/blender/v4_walk_mocap.py) covers EverydayWalkClip m/s at 1x; every scene's
            // walk rate was tuned to the first walk's 1.18 m/s, so it plays at their ratio and the feet stay planted
            // (the hero swaps in his own walk: HeroController)
            body.Substitute("walk", "walk", SceneWalkPace / EverydayWalkClip);
            renderers = GetComponentsInChildren<SkinnedMeshRenderer>(); // body only, not the motion trails
            _block = new MaterialPropertyBlock();
            if (renderers.Length > 0 && renderers[0].sharedMaterial != null && renderers[0].sharedMaterial.HasProperty(ColorId))
                baseColor = renderers[0].sharedMaterial.GetColor(ColorId);
            SetFacing(1);
        }

        /// <summary>Change the body colour (enemies come in colours; the hero is black).</summary>
        public void SetBaseColor(Color c)
        {
            baseColor = c;
            PaleEyes(Mathf.Min(c.r, Mathf.Min(c.g, c.b)) > 0.6f);
            UpdateTint();
        }

        static Material darkEyes;
        Material ownEyes;
        float ownEyeY;
        const float DarkEyeW = 0.052f, DarkEyeH = 0.09f;

        /// <summary>A pale figure (Maya, Elena) has dark eyes, a little larger: everyone's off-white ones were lost on her
        /// white face. Back to the ordinary ones if the figure goes dark again.</summary>
        void PaleEyes(bool pale)
        {
            if (eyes == null || pale == (ownEyes != null)) return;
            if (pale)
            {
                ownEyeY = eyeOpenY;
                eyeOpenY = Mathf.Max(eyeOpenY, DarkEyeH);
                if (darkEyes == null) darkEyes = new Material(Shader.Find("Unlit/Color")) { name = "DarkEyes", color = new Color(0.05f, 0.05f, 0.06f) };
            }
            else eyeOpenY = ownEyeY;
            foreach (var e in eyes)
            {
                var r = e != null ? e.GetComponent<Renderer>() : null;
                if (r == null) continue;
                if (pale) ownEyes = r.sharedMaterial;
                r.sharedMaterial = pale ? darkEyes : ownEyes;
                e.localScale = new Vector3(pale ? DarkEyeW : 0.04f, e.localScale.y, pale ? DarkEyeW : 0.04f);
            }
            if (!pale) ownEyes = null;
        }

        public void SetFacing(int dir)
        {
            int f = dir >= 0 ? 1 : -1;
            // turning round is eased on the body, so it never snaps
            if (facingSet && f != Facing && body != null) body.EaseTurn(180f);
            facingSet = true;
            Facing = f;
            transform.rotation = Quaternion.Euler(0f, Facing > 0 ? 0f : 180f, 0f);
        }

        /// <summary>Face that way at once, no eased turn: for a clip that has already turned the body (a finisher that
        /// ends with him round the other way), cut straight into a clip made facing the new way.</summary>
        public void SetFacingNow(int dir)
        {
            facingSet = true;
            Facing = dir >= 0 ? 1 : -1;
            transform.rotation = Quaternion.Euler(0f, Facing > 0 ? 0f : 180f, 0f);
            if (body != null) body.StopTurn();
        }

        /// <summary>A shove from the world (a gust of wind on the wall walk, a rolling barrel).</summary>
        public void Push(float vx) { velocity.x += vx; }

        /// <summary>Turned to face a point in the room, depth included (a clerk across his counter, a man at a
        /// table): not only left or right. A later SetFacing / FaceTowards turns him back to the side view.</summary>
        public void LookAtXZ(Vector3 at)
        {
            float dx = at.x - transform.position.x, dz = at.z - transform.position.z;
            if (dx * dx + dz * dz < 0.0004f) return;
            Facing = dx >= 0f ? 1 : -1;
            facingSet = true;
            transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(-dz, dx) * Mathf.Rad2Deg, 0f);
        }

        public void FaceTowards(float x)
        {
            if (Mathf.Abs(x - transform.position.x) > 0.05f) SetFacing(x > transform.position.x ? 1 : -1);
        }

        public void Tint(Color c, float seconds)
        {
            tintColor = c;
            tintUntil = Time.time + seconds;
        }

        protected void UpdateTint()
        {
            UpdateEyes();
            Color c = Time.time < tintUntil ? tintColor : baseColor;
            block.SetColor(ColorId, c);
            // the V3 body's ink shader shades the far limbs by their depth behind this point
            if (!hipsLooked) { hipsLooked = true; hipsBone = body != null ? body.Bone("hips") : null; }
            var centre = hipsBone != null ? hipsBone.position : transform.position + Vector3.up * 0.7f;
            block.SetVector(InkCenterId, new Vector4(centre.x, centre.y, centre.z, 1f));
            foreach (var r in renderers) if (r != null) r.SetPropertyBlock(block);
        }

        /// <summary>Dead in the story, his eyes shut for good. A man who dies in a scene (the Foreman, Silas, Elena) is
        /// never brought to 0 health (a boss is held at 1 for his finale), so <see cref="Alive"/> still says he lives.</summary>
        public bool EyesShut { get; set; }

        /// <summary>The lids held by the scene: 1 open and still (no blinking: the dead don't), down to 0 closed. Below 0: his own.</summary>
        public float Lids { get; set; } = -1f;

        void UpdateEyes()
        {
            if (eyes == null || eyes.Length == 0) return;
            if (Lids >= 0f && !EyesShut)
            {
                foreach (var e in eyes)
                    if (e != null) e.localScale = new Vector3(e.localScale.x, Mathf.Lerp(0.012f, eyeOpenY, Lids), e.localScale.z);
                return;
            }
            float t = Time.time;
            if (t > nextBlink) { blinkUntil = t + 0.11f; nextBlink = t + Random.Range(2.2f, 5.5f); }
            bool closed = !Alive || EyesShut || t < blinkUntil;
            foreach (var e in eyes)
                if (e != null) e.localScale = new Vector3(e.localScale.x, closed ? 0.012f : eyeOpenY, e.localScale.z);
        }

        /// <summary>Height of the walkable surface under a point (floors, stairs, landings).</summary>
        /// <summary>Underside of the roof for the current building (set by LevelLayout).</summary>
        public static float RoofY = 6.8f;
        /// <summary>Highest point a floor probe starts from: just under the roof slab, so its top
        /// is never mistaken for a floor (nobody can end up standing on the roof).</summary>
        public static float ProbeCeiling => RoofY - 0.3f;
        /// <summary>Highest a fighter's feet may go: their head meets the roof.</summary>
        public static float HeadRoom => RoofY - 1.6f;

        public static float GroundY(Vector3 p, float probeUp = 0.9f)
        {
            var origin = p + Vector3.up * probeUp;
            origin.y = Mathf.Min(origin.y, ProbeCeiling);
            if (Physics.Raycast(origin, Vector3.down, out var hit, 40f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point.y;
            return 0f;
        }

        /// <summary>How far another fighter (or a thing) stands above or below this one, off the ground: on a flight of
        /// stairs the slope's own rise between them is taken off (LevelNav.StairRise), so a man two steps up the stair
        /// is on the same floor for every reach and target check. Flat floors: the plain height difference.</summary>
        public float FloorDy(Component other) => Mathf.Abs(FloorDySigned(other));
        public float FloorDySigned(Component other)
        {
            var a = transform.position; var b = other.transform.position;
            return b.y - a.y - (LevelNav.Active ? LevelNav.StairRise(a, b) : 0f);
        }

        /// <summary>While set, the ground probe starts below the fighter's feet, so they drop
        /// through the floor they stand on (diving down to the level below).</summary>
        protected float dropThroughUntil;
        float fallStartY;

        /// <summary>The level a fighter is on: 0 = ground floor, 1 = upper floor.</summary>
        public int Level => transform.position.y > 1.9f ? 1 : 0;

        /// <summary>Floor under a fighter in the air: probes from just above the higher of where
        /// the feet were and are, so a thin platform passed from below is not landed on, while
        /// one fallen onto from above is.</summary>
        float ProbeAir(Vector3 p, float prevY)
        {
            if (Time.time < dropThroughUntil) return Probe(p);
            var origin = new Vector3(p.x, Mathf.Min(Mathf.Max(prevY, p.y) + 0.5f, ProbeCeiling), p.z);
            return Physics.Raycast(origin, Vector3.down, out var hit, 40f, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y : 0f;
        }

        /// <summary>The floor `to` along the lane from p, walked there step by step as his feet would (up a real stair, never up onto
        /// one that only passes over his head).</summary>
        protected float FloorAlong(Vector3 p, float to)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(to - p.x) / 0.1f));
            float x0 = p.x;
            for (int i = 1; i <= n; i++)
            {
                p.x = Mathf.Lerp(x0, to, i / (float)n);
                float y = Probe(p);
                if (Mathf.Abs(y - p.y) > 0.55f) break;
                p.y = y;
            }
            return p.y;
        }

        float Probe(Vector3 p)
        {
            if (Time.time < dropThroughUntil)
            {
                var below = p + Vector3.down * 0.35f;
                below.y = Mathf.Min(below.y, ProbeCeiling);
                return Physics.Raycast(below, Vector3.down, out var hit, 40f, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y : 0f;
            }
            // walking: step up at most a stair's worth, so you pass under open stairs and slabs ...
            if (!LevelNav.Active) return GroundY(p);
            float g = GroundY(p, 0.35f);
            // beside a stair that stands past the lane: on the floor, by it, unless he's taking it or is up on it already. (Its
            // ramp lifted everyone who walked past its foot: the men of the courtyard stuck there, half on it, half off)
            if (LevelNav.AsideFlight(p.x, p.y, out float tread, out float under, out _) && Mathf.Abs(g - tread) < 0.15f && tread > under + 0.02f
                && !TakingStair && p.y < under + 0.32f)
                g = Physics.Raycast(new Vector3(p.x, Mathf.Min(g, tread) - 0.03f, p.z), Vector3.down, out var past, 40f, ~0, QueryTriggerInteraction.Ignore) && past.point.y > under - 0.5f
                    ? past.point.y : under;
            // ... except onto a crate, which anyone can step up on (and stand on to fight)
            if (Physics.Raycast(p + Vector3.up * 0.9f, Vector3.down, out var crateHit, 1.3f, ~0, QueryTriggerInteraction.Ignore) &&
                crateHit.point.y > g && crateHit.collider.GetComponentInParent<Crate>() != null)
                g = crateHit.point.y;
            return g;
        }

        /// <summary>He means to climb the stair he's at the foot of (LevelNav.AsideFlight).</summary>
        protected virtual bool TakingStair => false;

        /// <summary>Move by velocity, apply gravity, land on the ground and follow stairs.
        /// Returns the wall side (-1/+1) if the fighter was stopped by the arena edge.</summary>
        protected int Integrate(float dt)
        {
            var p = transform.position;
            float prevY = p.y;
            p.x += velocity.x * dt;
            p.z += velocity.z * dt;
            int wall = 0;
            if (p.x < arenaMinX) { p.x = arenaMinX; wall = -1; }
            else if (p.x > arenaMaxX) { p.x = arenaMaxX; wall = 1; }
            float ground = Grounded ? Probe(p) : ProbeAir(p, prevY);
            if (Grounded)
            {
                if (velocity.y > 0.01f || p.y - ground > 0.55f)   // jumped, or walked off a ledge
                {
                    Grounded = false;
                    fallStartY = p.y;
                }
                else p.y = Mathf.MoveTowards(p.y, ground, 12f * dt); // follow steps
            }
            if (!Grounded)
            {
                velocity.y -= gravity * dt;
                p.y += velocity.y * dt;
                // the roof: a flying fighter bumps their head and falls back into the hall
                if (p.y > HeadRoom && velocity.y > 0f) { p.y = HeadRoom; velocity.y = 0f; }
                ground = ProbeAir(p, prevY);
                fallStartY = Mathf.Max(fallStartY, p.y);
                if (p.y <= ground && velocity.y <= 0f)
                {
                    p.y = ground;
                    velocity.y = 0f;
                    Grounded = true;
                    transform.position = p;
                    OnLanded(fallStartY - ground);
                    return wall;
                }
            }
            transform.position = p;
            return wall;
        }

        protected virtual void OnLanded(float fallHeight) { }

        // ------------------------------------------------------------------ ledge climbing
        // A platform's edge: fighters jump up, hang by their hands, and pull up onto it.
        // (LedgeX/LedgeY are the classic hall's single ledge; the tower passes each ledge in.)
        public static float LedgeX = 0f, LedgeY = 3.2f;
        float ledgeX, ledgeY;
        int ledgeDir = -1;                          // which way the floor lies from the hanging fighter
        const float HangDrop = 1.43f;               // hands above the feet with the arms straight up (the old body)
        // the V4 body's hang (v4_hang.py: EDGE_X, H_TOP; HeroHangV4): root 0.22 off the edge, 1.6 under its top;
        // its climb (hang_climb) ends standing 0.26 past the edge. With the old numbers a V4 man's hands floated
        // 0.17 above the lip.
        bool V4Hang => body != null && body.Has("hang_climb");
        protected enum LedgeStage { None, Jump, Hang, Climb }
        protected LedgeStage ledge = LedgeStage.None;
        float ledgeTime, hangSeconds;
        Vector3 ledgeFrom;

        public bool OnLedge => ledge != LedgeStage.None;
        public bool Hanging => ledge == LedgeStage.Hang || ledge == LedgeStage.Jump;
        /// <summary>Where to stand on the floor below to jump for the ledge.</summary>
        public static float LedgeFootX => LedgeX + 0.25f;

        /// <summary>Jump from the floor below up to the classic hall's ledge.</summary>
        protected void BeginLedgeClimb(float hang) => BeginLedgeClimb(hang, LedgeX, LedgeY, -1);

        /// <summary>Jump up to the ledge at (x, y), hang, then climb onto the floor lying towards `dir`.</summary>
        protected void BeginLedgeClimb(float hang, float x, float y, int dir)
        {
            ledgeX = x; ledgeY = y; ledgeDir = dir >= 0 ? 1 : -1;
            ledge = LedgeStage.Jump;
            ledgeTime = 0f;
            hangSeconds = hang;
            ledgeFrom = transform.position;
            velocity = Vector3.zero;
            SetFacing(ledgeDir);                    // face the floor we are climbing onto
            body.Play("hang", 0.08f);
        }

        /// <summary>Advance the ledge sequence. Returns true while it owns the fighter.</summary>
        protected bool UpdateLedge(float dt)
        {
            if (ledge == LedgeStage.None) return false;
            ledgeTime += dt;
            var hangPos = V4Hang ? new Vector3(ledgeX - ledgeDir * 0.22f, ledgeY - 1.6f, 0f)
                                 : new Vector3(ledgeX - ledgeDir * 0.2f, ledgeY - HangDrop, 0f);
            switch (ledge)
            {
                case LedgeStage.Jump:
                    float u = Mathf.Clamp01(ledgeTime / 0.28f);
                    var p = Vector3.Lerp(ledgeFrom, hangPos, u);
                    p.y += Mathf.Sin(u * Mathf.PI) * 0.35f;        // a little arc up to the edge
                    transform.position = p;
                    if (u >= 1f) { ledge = LedgeStage.Hang; ledgeTime = 0f; }
                    break;
                case LedgeStage.Hang:
                    transform.position = hangPos;
                    if (ledgeTime >= hangSeconds)
                    {
                        ledge = LedgeStage.Climb;
                        ledgeTime = 0f;
                        if (V4Hang) body.Play("hang_climb", 0.06f);         // (from where he hangs; placed on top when it ends)
                        else
                        {
                            // the climb clip starts from the hanging offset and ends standing here
                            transform.position = new Vector3(ledgeX + ledgeDir * 0.24f, ledgeY, 0f);
                            body.Play("climb_up", 0.02f);
                        }
                    }
                    break;
                case LedgeStage.Climb:
                    if (body.Finished)
                    {
                        if (V4Hang) transform.position = new Vector3(ledgeX + ledgeDir * 0.26f, ledgeY, 0f);
                        ledge = LedgeStage.None;
                        Grounded = true;
                        velocity = Vector3.zero;
                        OnLedgeClimbed();
                        return false;
                    }
                    break;
            }
            return true;
        }

        /// <summary>Let go of the ledge (hit while hanging).</summary>
        protected void DropFromLedge()
        {
            if (ledge == LedgeStage.None) return;
            ledge = LedgeStage.None;
            Grounded = false;
            velocity = new Vector3(-ledgeDir * 0.5f, 0f, 0f);
        }

        protected virtual void OnLedgeClimbed() { }

        public abstract void TakeHit(HitInfo hit);
    }
}
