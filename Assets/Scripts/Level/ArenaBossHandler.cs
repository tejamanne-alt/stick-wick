using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>FIGHT MODE: THE HANDLER on his own ground, the car park (StoryArena, the campaign's last round), with his van.
    ///
    /// THE GROUND: the car park as the story's last stretch has it (StartParkZone(3): its walls, its ways in: the park
    /// gate, the exit past the van, the empty bays), the white van at its place by the exit with its back doors shut, the
    /// hero at the gate, released. No lookout and none of the story's men: the arena brings his crew.
    ///
    /// THE ENTRANCE (his men down; about three seconds, the first half in the arena's slow motion): the van's back doors
    /// are flung open from inside and slam round against its sides, and he steps down out of the dark of the load space
    /// and walks out to the lane, the camera low and curving round him as the story films him (its low-angle arc), one
    /// short line. The hero is held only once he stands free (never caught in a move or in the air), turns to the noise,
    /// and has his hands back the moment the Handler has squared up to him.
    ///
    /// HIS PHASES: the story's own (UpdateHandler): I THE GRIP (bear hugs, haymakers), II THE KNUCKLES at 60% (brass
    /// knuckles, quick strings), III CORNERED at 30% (wild, enraged), his van open behind him. The story's fight has no
    /// part for the van (it has gone up the hill road by then), so its part here is his way in. The last blow is the
    /// arena's (Enemy.StoryFinale stays StoryArena's: no address, no hill, nobody of the story's).
    ///
    /// CLEAR: the doors shut, the van where it stands, the load space's dark gone, his stage back to 0, him gone, the
    /// hero's hands and the camera given back if the entrance still had them.</summary>
    public partial class StoryIntro
    {
        // the van (found once, at its place by the exit) and its back doors' hinges (ParkBuilder.RigMovingParts)
        Transform hnVan, hnHingeL, hnHingeR, hnDoorway;
        Vector3 hnVanLocalPos;
        Quaternion hnVanLocalRot, hnRestL, hnRestR;
        /// <summary>Which way round (degrees about the vertical) swings each door out of the van's back, measured on the set.</summary>
        float hnSignL = 1f, hnSignR = -1f;
        Coroutine hnEntrance;
        bool hnComing, hnHeroHeld, hnCamOn, hnDoorsOk;
        float hnLaneUntil, hnWatch;

        /// <summary>The load floor at the back doors (the bumper's top: the doors start 0.62 up).</summary>
        const float HnSill = 0.6f;
        /// <summary>The walk's rate on his way out: his own stride, the feet planted (Fighter.SceneWalkPace at his size).</summary>
        const float HnWalkRate = 1.2f;
        /// <summary>Seconds (game time) a flung door takes to reach the van's side; then a small bounce off it.</summary>
        const float HnSwingT = 0.42f;

        /// <summary>His one line, the first time and each time he comes back.</summary>
        static readonly string[] HnLines = { "Tonight, you're the job.", "Back again? So am I.", "You put me down. I get back up." };

        // ================================================================ the ground

        bool HandlerGround()
        {
            HnFindVan();
            HnVanBack();
            handler = null;
            handlerStage = 0;
            hnLaneUntil = 0f;
            const int z = 3;
            float x0 = PZ0(z), x1 = PZ1(z), mid = (x0 + x1) * 0.5f;
            SetArena(x0 + 0.6f, x1 - 0.6f);
            if (director != null)
            {
                var pts = director.spawnPoints;
                void At(SpawnKind k, Vector3 p) { var t = pts[(int)k]; if (t != null) t.position = p; }
                At(SpawnKind.RightDoor, new Vector3(x1 - 0.8f, 0f, 0f));          // from the exit, past the van (it stands off the lane)
                At(SpawnKind.LeftDoor, new Vector3(x0 + 0.8f, 0f, 0f));           // in through the park's gate
                At(SpawnKind.Background, ParkBackSpawn(z, mid));                  // across the empty bays
                At(SpawnKind.UpperDoor, new Vector3(mid, 0f, 4f));
                At(SpawnKind.Ceiling, new Vector3(mid, 0f, 4f));
            }
            lookout = null;                                                       // nobody on watch: his crew comes for him
            // the hero just inside the gate, facing the van down the car park (StartParkZone(3, true))
            hero.CinePose(new Vector3(x0 + 1.6f, 0f, 0f));
            hero.SetFacing(1);
            hero.CineRelease();
            hero.runSpeed = runSpeed;
            barsPx = 0f;
            CineOff();
            Sound.Tension(true);
            return true;
        }

        // ================================================================ his entrance

        Enemy HandlerSetPiece(float strength)
        {
            if (director == null || hero == null) return null;
            HnFindVan();
            if (!hnDoorsOk) return null;                                          // no doors to open: he comes as a fighter (StoryArena's own)
            if (hnEntrance != null) { StopCoroutine(hnEntrance); hnEntrance = null; }
            hnComing = false;
            HnLetGo();
            HnVanBack();
            // the story's Handler (SpawnHandler), but the last blow stays the arena's
            WaveDirector.BossWeapon = FightStyle.Fists;
            WaveDirector.StoryBoss = true;
            int tokens = AttackTokens.Max;
            var h = director.SpawnScripted(EnemyType.Brute, SpawnKind.RightDoor);
            if (h == null) return null;
            h.MakeHandler(h.maxHealth * 0.8f * strength);
            AttackTokens.Max = tokens;                                            // (his set-up resets it: the round's plan keeps it)
            Dress(h.body, Look.Handler);
            h.Puppet();
            handler = h;
            handlerStage = 0;
            hnLaneUntil = 0f;
            hnEntrance = StartCoroutine(HnEntrance(h));                           // (poses him in the van before it returns)
            return h;
        }

        IEnumerator HnEntrance(Enemy h)
        {
            hnComing = true;
            hnWatch = 0f;
            var hp = hero.transform.position;
            float back = ParkPlan.VanX - ParkPlan.VanLength * 0.5f, vz = ParkPlan.VanZ;
            var hingeR = hnHingeR != null ? hnHingeR.position : ParkPlan.VanHingeR;
            var hingeL = hnHingeL != null ? hnHingeL.position : ParkPlan.VanHingeL;
            // the near door goes right round against the van's side, unless he stands where it would swing (its edge
            // passes 0.9 m off the van, beside the lane): then it is thrown open square and held there
            bool rWide = !(hp.z > 0.55f && Mathf.Abs(hp.x - hingeR.x) < 0.85f);
            float rOpen = rWide ? 258f : 95f, lOpen = 258f;
            // his way out: in the load space behind the near door's half, standing on the floor at the sill; down off
            // the back of the van; out to the lane, 2 m or more off the hero, never through the near door
            var path = new List<Vector3> { new Vector3(back + 0.45f, HnSill, vz - 0.45f) };      // (his swinging hands behind the shut doors)
            var foot = rWide ? new Vector3(back - 0.68f, 0f, vz - 0.75f) : new Vector3(back - 1.45f, 0f, vz - 0.5f);
            path.Add(foot);
            float mx = rWide ? back - 1.1f : back - 1.5f;
            if (Mathf.Abs(mx - hp.x) < 2f) mx = rWide && hp.x <= mx ? hp.x + 2f : hp.x - 2f;
            if (!rWide) mx = Mathf.Min(mx, foot.x - 0.15f);
            mx = Mathf.Clamp(mx, hero.arenaMinX + 0.8f, hero.arenaMaxX - 0.8f);
            if (mx > foot.x + 0.25f) path.Add(new Vector3(foot.x + 0.25f, 0f, 1.1f));     // clear of the door lying along the van's side
            path.Add(new Vector3(mx, 0f, 0.2f));
            float L = 0f;
            for (int i = 0; i + 1 < path.Count; i++) L += HnXZ(path[i], path[i + 1]);
            float speed = Fighter.SceneWalkPace * h.transform.localScale.x * HnWalkRate;
            h.PuppetPose(path[0]);
            float yaw = HnYaw(path[1] - path[0]);
            h.LookAtXZ(path[0] + HnDir(yaw));
            h.PuppetPlay("walk", 0.1f, HnWalkRate);
            int side = HnSide(path, L);
            if (cam != null) cam.CancelOrbit();                                   // a multi-kill's orbit still turning: the van has the camera
            hnCamOn = true;
            // the doors are kicked open from inside
            var doorAt = new Vector3(back, 1.3f, vz);
            Sound.Play(Sfx.CarDoor, 0.95f, doorAt, 0.9f);
            Sound.Play(Sfx.PunchHeavy, 0.5f, doorAt, 0.7f);
            int visit = Mathf.Max(0, arRound / 3 - 1);
            string line = HnLines[visit == 0 ? 0 : 1 + (visit - 1) % 2];
            float t = 0f, real = 0f, walked = 0f, turnFor = 0f, nextStep = 0.35f;
            bool slamR = false, slamL = false, landed = false, said = false, arrived = false;
            int face = hero.transform.position.x >= path[path.Count - 1].x ? 1 : -1;
            while (h != null && h.Alive)
            {
                float dt = Time.deltaTime;                                        // he, the doors: game time (the arena's slow motion)
                t += dt;
                real += StoryDt;                                                  // (paused: stands still)
                // the hero: held as soon as he stands free (never frozen in a move), turned to the noise
                if (!hnHeroHeld && hnCamOn && !arrived && hero.Free)
                {
                    hero.CineLock();
                    hnHeroHeld = true;
                    hero.SetFacing(h.transform.position.x >= hero.transform.position.x ? 1 : -1);
                }
                // still in a move well into it: the camera goes back to him (he plays on), the entrance carries on
                if (hnCamOn && !hnHeroHeld && t > 0.7f) { hnCamOn = false; CineOff(); }
                // the doors: flung round, the slam, a small bounce off the van's sides
                float aR = HnSwing(t, rOpen), aL = HnSwing(t - 0.06f, lOpen);
                HnDoor(hnHingeR, hnRestR, hnSignR, aR);
                HnDoor(hnHingeL, hnRestL, hnSignL, aL);
                if (hnDoorway != null && !hnDoorway.gameObject.activeSelf && Mathf.Max(aR, aL) > 25f) hnDoorway.gameObject.SetActive(true);
                if (!slamR && t >= HnSwingT)
                {
                    slamR = true;
                    Sound.Play(rWide ? Sfx.MetalClang : Sfx.Door, rWide ? 0.75f : 0.5f, hingeR + Vector3.up, 0.85f);
                    if (rWide && cam != null) cam.Shake(0.1f, 0.18f);
                }
                if (!slamL && t - 0.06f >= HnSwingT) { slamL = true; Sound.Play(Sfx.MetalClang, 0.55f, hingeL + Vector3.up, 0.8f); }
                if (!arrived)
                {
                    // out of the dark, down off the back of the van, out to the lane, the way he faces
                    if (t > 0.1f) walked = Mathf.Min(L, walked + speed * dt);
                    if (real > 7f) walked = L;                                    // (a stall: never left standing in the van)
                    var at = HnAlong(path, walked, out int seg, out float s);
                    if (seg == 0) at.y = HnSill * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(back, back - 0.5f, at.x)));   // down off the sill in one long step
                    h.PuppetPose(at);
                    yaw = Mathf.MoveTowardsAngle(yaw, HnYaw(path[seg + 1] - path[seg]), 260f * dt);
                    h.LookAtXZ(at + HnDir(yaw));
                    if (t > nextStep && walked < L) { nextStep = t + 0.45f / HnWalkRate; Sound.Play(Sfx.Footstep, 0.55f, at, 0.78f); }
                    if (!landed && (seg > 0 || at.x <= back - 0.5f))
                    {
                        landed = true;
                        Sound.Play(Sfx.Land, 0.7f, at, 0.85f);
                        if (cam != null) cam.Shake(0.06f, 0.15f);
                    }
                    if (!said && walked >= 0.6f) { said = true; Say("THE HANDLER", line, 2.4f, HeadOf(h)); }
                    // the hero (not held) walked up to him: he stops there
                    bool met = !hnHeroHeld && seg > 0 && HnXZ(hero.transform.position, at) < 1.15f;
                    if (walked >= L || met)
                    {
                        arrived = true;
                        h.PuppetPlay("idle", 0.2f);
                        turnFor = 0.6f;
                    }
                }
                else
                {
                    // on his mark: he turns on the spot to face the hero
                    face = hero.transform.position.x >= h.transform.position.x ? 1 : -1;
                    float want = face > 0 ? 0f : 180f;
                    yaw = Mathf.MoveTowardsAngle(yaw, want, 400f * dt);
                    h.LookAtXZ(h.transform.position + HnDir(yaw));
                    turnFor -= dt;
                    if (Mathf.Abs(Mathf.DeltaAngle(yaw, want)) < 1f || turnFor <= 0f || real > 8f) break;
                }
                // the camera: low, curving round him as he comes (the story's low-angle arc)
                if (hnCamOn)
                {
                    float u = L > 0.01f ? walked / L : 1f;
                    var shot = CineCam.LowAngleArc(h.transform.position + Vector3.up * 1.2f, u, 3.6f, side * 55f, side * 15f, 36f);
                    shot.pos = HnSafeCam(shot.pos);
                    Cine(shot);
                }
                yield return null;
            }
            // he's in the fight
            if (h != null && h.Alive)
            {
                var p = h.transform.position;
                p.y = 0f;
                h.PuppetPose(p);
                h.LookAtXZ(p + new Vector3(face, 0f, 0f));
                h.SetFacing(face);
                h.PuppetRelease();
                h.Passive = false;
                handlerStage = 1;
                ShowStreetBanner("I  ·  THE GRIP");
                Sound.Tension(true);
                if (Mathf.Abs(p.z) > 0.25f) hnLaneUntil = Time.time + 1.5f;
            }
            HnLetGo();
            hnComing = false;
            hnEntrance = null;
        }

        // ================================================================ his phases

        void HandlerTick()
        {
            // StoryArena's own Handler (no van to come out of): his phases all the same
            if (handler == null && arBoss != null && arBoss.Alive && arBoss.Handler) { handler = arBoss; if (handlerStage == 0) handlerStage = 1; }
            if (hnComing)
            {
                // (a watch on the entrance: whatever became of it, never a hero held or a man left in the van)
                hnWatch += StoryDt;
                if (hnWatch > 12f) HnLetLoose();
                return;
            }
            if (handler == null || !handler.Alive) return;
            // let go short of the lane (the hero walked up to him): into it over a stride or two
            if (Time.time < hnLaneUntil && !handler.IsDown && !handler.Carried && !handler.HoldingHero)
            {
                var p = handler.transform.position;
                if (Mathf.Abs(p.z) > 0.05f) { p.z = Mathf.MoveTowards(p.z, 0f, 1.6f * Time.deltaTime); handler.transform.position = p; }
            }
            if (handler.Health <= 1.01f) return;                                  // his last blow: the arena's finale has him
            if (handlerStage >= 1 && handlerStage < 5) UpdateHandler();           // the story's: the grip, the knuckles, cornered
        }

        // ================================================================ putting it back

        void HandlerClear()
        {
            if (hnEntrance != null) { StopCoroutine(hnEntrance); hnEntrance = null; }
            hnComing = false;
            HnLetGo();
            if (handler != null && FightMode.Active) Destroy(handler.gameObject);
            handler = null;
            handlerStage = 0;
            hnLaneUntil = 0f;
            HnVanBack();
        }

        /// <summary>The entrance cut short: he's in the fight where he stands, on the ground, the hero's hands back.</summary>
        void HnLetLoose()
        {
            if (hnEntrance != null) { StopCoroutine(hnEntrance); hnEntrance = null; }
            hnComing = false;
            HnLetGo();
            if (handler == null || !handler.Alive) return;
            var p = handler.transform.position;
            p.y = 0f;
            p.z = Mathf.Min(p.z, 0.2f);
            handler.PuppetPose(p);
            handler.FaceTowards(hero.transform.position.x);
            handler.PuppetRelease();
            if (handlerStage == 0) handlerStage = 1;
        }

        /// <summary>The hero's hands and the camera back, if the entrance has them.</summary>
        void HnLetGo()
        {
            if (hnCamOn) { hnCamOn = false; CineOff(); }
            if (hnHeroHeld)
            {
                hnHeroHeld = false;
                if (hero != null && hero.CinematicLock) { hero.CineRelease(); hero.runSpeed = runSpeed; }
            }
        }

        // ================================================================ the van

        void HnFindVan()
        {
            if (hnVan == null)
            {
                hnVan = Find("Van");
                if (hnVan == null) hnVan = Find("VanBody");
                if (hnVan != null) { hnVanLocalPos = hnVan.localPosition; hnVanLocalRot = hnVan.localRotation; }
            }
            if (hnHingeL == null)
            {
                hnHingeL = Find("VanDoorLHinge");
                if (hnHingeL != null) { hnRestL = hnHingeL.localRotation; hnSignL = HnOpenSign(hnHingeL, 1f); }
            }
            if (hnHingeR == null)
            {
                hnHingeR = Find("VanDoorRHinge");
                if (hnHingeR != null) { hnRestR = hnHingeR.localRotation; hnSignR = HnOpenSign(hnHingeR, -1f); }
            }
            // both doors there and hung on their hinges (a hinge with no door under it would leave the door shut)
            hnDoorsOk = hnHingeL != null && hnHingeR != null &&
                        hnHingeL.GetComponentInChildren<MeshFilter>() != null && hnHingeR.GetComponentInChildren<MeshFilter>() != null;
            if (hnDoorway == null)
            {
                // the dark of the load space, seen once the doors are open (the baked van is closed behind them): just
                // inside the doors' frame, facing the park like the van's back
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(q.GetComponent<Collider>());
                q.name = "HandlerVanDoorway";
                q.transform.position = new Vector3(ParkPlan.VanX - ParkPlan.VanLength * 0.5f - 0.012f, 1.44f, ParkPlan.VanZ);
                q.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                q.transform.localScale = new Vector3(1.86f, 1.6f, 1f);
                var r = q.GetComponent<Renderer>();
                r.sharedMaterial = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.045f, 0.045f, 0.05f) };
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                hnDoorway = q.transform;
                q.SetActive(false);
            }
        }

        /// <summary>The van at its place, its doors shut, no dark in its back.</summary>
        void HnVanBack()
        {
            if (hnVan != null) { hnVan.localPosition = hnVanLocalPos; hnVan.localRotation = hnVanLocalRot; }
            HnDoor(hnHingeL, hnRestL, hnSignL, 0f);
            HnDoor(hnHingeR, hnRestR, hnSignR, 0f);
            if (hnDoorway != null) hnDoorway.gameObject.SetActive(false);
        }

        /// <summary>A back door open by `deg` degrees from shut (about the vertical through its hinge).</summary>
        static void HnDoor(Transform hinge, Quaternion rest, float sign, float deg)
        {
            if (hinge == null) return;
            hinge.localRotation = rest;
            if (Mathf.Abs(deg) > 0.01f) hinge.RotateAround(hinge.position, Vector3.up, sign * deg);
        }

        /// <summary>Which way round opens a door out of the van's back (towards the park, -x), tried on the set itself
        /// (the baked set's axes may be mirrored): the door's middle swung by +60 degrees moves out, or in.</summary>
        static float HnOpenSign(Transform hinge, float fallback)
        {
            var mf = hinge.GetComponentInChildren<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return fallback;
            var rest = hinge.localRotation;
            var c = mf.sharedMesh.bounds.center;
            float x0 = mf.transform.TransformPoint(c).x;
            hinge.RotateAround(hinge.position, Vector3.up, 60f);
            float x1 = mf.transform.TransformPoint(c).x;
            hinge.localRotation = rest;
            if (Mathf.Abs(x1 - x0) < 0.05f) return fallback;
            return x1 < x0 ? 1f : -1f;
        }

        /// <summary>A flung door's angle at t (game seconds): fast, slowing into the van's side, a small bounce off it.</summary>
        static float HnSwing(float t, float open)
        {
            if (t <= 0f) return 0f;
            if (t < HnSwingT) { float u = 1f - t / HnSwingT; return open * (1f - u * u * u); }
            float k = Mathf.Clamp01((t - HnSwingT) / 0.32f);
            return open - Mathf.Min(8f, open * 0.04f) * Mathf.Sin(k * Mathf.PI) * (1f - k);
        }

        // ================================================================ his way out, the camera

        static float HnXZ(Vector3 a, Vector3 b) => new Vector2(b.x - a.x, b.z - a.z).magnitude;
        static float HnYaw(Vector3 d) => Mathf.Atan2(d.z, d.x) * Mathf.Rad2Deg;
        static Vector3 HnDir(float yaw) => new Vector3(Mathf.Cos(yaw * Mathf.Deg2Rad), 0f, Mathf.Sin(yaw * Mathf.Deg2Rad));

        /// <summary>The point `d` metres (on the ground) along the way; which leg of it, and how far along that leg.</summary>
        static Vector3 HnAlong(List<Vector3> path, float d, out int seg, out float s)
        {
            for (int i = 0; i + 1 < path.Count; i++)
            {
                float len = HnXZ(path[i], path[i + 1]);
                if (d <= len || i + 2 == path.Count)
                {
                    seg = i;
                    s = len > 1e-4f ? Mathf.Clamp01(d / len) : 1f;
                    return Vector3.Lerp(path[i], path[i + 1], s);
                }
                d -= len;
            }
            seg = 0;
            s = 1f;
            return path[path.Count - 1];
        }

        /// <summary>Which side the camera curves round him on: from the park's side (it sees the doors fly open and the
        /// dark he steps out of), unless the hero stands in that lens's way; then from the van's side (the near door
        /// slams against the flank in front of it, he steps round the van's back).</summary>
        int HnSide(List<Vector3> path, float L)
        {
            var hp = hero.transform.position;
            float Room(int s)
            {
                float best = 99f;
                for (int i = 0; i <= 4; i++)
                {
                    float u = i / 4f;
                    var at = HnAlong(path, L * u, out _, out _);
                    var c = CineCam.LowAngleArc(at + Vector3.up * 1.2f, u, 3.6f, s * 55f, s * 15f, 36f).pos;
                    best = Mathf.Min(best, HnXZ(c, hp));
                }
                return best;
            }
            float left = Room(-1), right = Room(1);
            return left >= 2.2f || left >= right ? -1 : 1;
        }

        /// <summary>A lens never in the hero (a body's reach off him) nor in the van or against its side.</summary>
        Vector3 HnSafeCam(Vector3 p)
        {
            var h = hero.transform.position;
            var d = new Vector2(p.x - h.x, p.z - h.z);
            if (d.sqrMagnitude < 1.4f * 1.4f)
            {
                if (d.sqrMagnitude < 1e-4f) d = new Vector2(0f, -1f);
                d = d.normalized * 1.4f;
                p.x = h.x + d.x;
                p.z = h.z + d.y;
            }
            float back = ParkPlan.VanX - ParkPlan.VanLength * 0.5f;
            if (p.x > back - 0.4f && p.x < back + ParkPlan.VanLength + 0.4f && p.z > ParkPlan.VanZ - 1.4f) p.z = ParkPlan.VanZ - 1.4f;
            return p;
        }
    }
}
