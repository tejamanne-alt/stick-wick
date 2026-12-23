using System.Collections.Generic;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>Side-on 2.5D gameplay camera that frames the hero and every active attacker,
    /// plus screen shake and the slow-motion orbit "kill cam". After any orbit it always
    /// returns to the same side, so left on screen stays left for the controls.</summary>
    [RequireComponent(typeof(Camera))]
    public class CameraDirector : MonoBehaviour
    {
        public static CameraDirector Instance { get; private set; }

        public Transform hero;
        public float minDistance = 7.5f;
        public float maxDistance = 14f;
        public float height = 1.6f;
        public float lookHeight = 1.1f;
        public float followSmooth = 0.18f;
        public float minX = -12f, maxX = 12f;

        readonly List<Transform> extras = new List<Transform>();
        Camera cam;
        Vector3 focus, focusVel;
        float distance, distanceVel;

        // shake
        float shakeAmp, shakeUntil;
        // kill cam
        Vector3 orbitPivot;
        float orbitStart, orbitDuration, orbitAngle;
        bool orbiting;
        // zoom punch
        float punchUntil, punchAmount;
        float baseFov;

        public bool Orbiting => orbiting;

        Transform focusTarget;
        float focusUntil, focusStart;

        /// <summary>Close in on one subject (a boss entrance) for a few real seconds.</summary>
        public void Focus(Transform t, float realSeconds)
        {
            if (focusTarget == null || UnityEngine.Time.unscaledTime > focusUntil) focusStart = UnityEngine.Time.unscaledTime;
            focusTarget = t;
            focusUntil = UnityEngine.Time.unscaledTime + realSeconds;
        }

        // scripted shots (the opening cinematic): blended over the gameplay camera by weight
        Vector3 scriptPos, scriptLook;
        float scriptWeight, scriptFov;
        /// <summary>A Dutch angle for the scripted shot (degrees of roll), weighted with it.</summary>
        public float ScriptRoll;
        /// <summary>The scripted shot's up direction (an overhead looking straight down needs one); zero = world up.</summary>
        public Vector3 ScriptUp;

        /// <summary>Drive the camera from a cutscene this frame. weight 1 = fully scripted,
        /// 0 = gameplay framing; fov 0 keeps the gameplay field of view.</summary>
        public void Scripted(Vector3 pos, Vector3 look, float weight, float fov = 0f)
        {
            scriptPos = pos;
            scriptLook = look;
            scriptWeight = Mathf.Clamp01(weight);
            scriptFov = fov;
        }

        void Awake()
        {
            Instance = this;
            cam = GetComponent<Camera>();
            baseFov = cam.fieldOfView;
        }

        void Start()
        {
            minDistance = Mathf.Max(minDistance, 10.5f);
            if (hero != null) focus = hero.position;
            distance = minDistance;
            Snap();
        }

        public void SetFramed(IEnumerable<Transform> targets)
        {
            extras.Clear();
            foreach (var t in targets)
                if (t != null) extras.Add(t);
        }

        public void Shake(float amplitude, float seconds)
        {
            shakeAmp = Mathf.Max(shakeAmp * 0.5f, amplitude);
            shakeUntil = Mathf.Max(shakeUntil, UnityEngine.Time.unscaledTime + seconds);
        }

        public void ZoomPunch(float fovDelta, float seconds)
        {
            punchAmount = fovDelta;
            punchUntil = UnityEngine.Time.unscaledTime + seconds;
        }

        /// <summary>Drop any kill-cam orbit or focus (a cutscene takes the camera).</summary>
        public void CancelOrbit() { orbiting = false; focusUntil = 0f; }

        /// <summary>Orbit around a point (the final blow) by `angle` degrees and back.</summary>
        public void KillCam(Vector3 pivot, float realSeconds = 1.3f, float angle = 110f)
        {
            angle = Mathf.Clamp(angle, -38f, 38f);     // a gentle arc: a big swing shows the cut-away building's open side
            orbitPivot = pivot;
            orbitStart = UnityEngine.Time.unscaledTime;
            orbitDuration = realSeconds;
            orbitAngle = angle;
            orbiting = true;
        }

        [Tooltip("Inner faces of the side walls: the camera never shows past them if it can help it.")]
        public float wallX = 13.0f;
        [Tooltip("How far behind the fight lane the back wall stands: the frame is measured there, where it's widest.")]
        public float backZ = 2.6f;
        /// <summary>A stretch of a long building the framing keeps to (a fight zone), instead of
        /// the symmetric ±wallX; NaN for none.</summary>
        public float boundMinX = float.NaN, boundMaxX = float.NaN;
        public void SetBounds(float min, float max) { boundMinX = min; boundMaxX = max; }
        public void ClearBounds() { boundMinX = boundMaxX = float.NaN; }
        float WallLo => float.IsNaN(boundMinX) ? -wallX - 0.3f : boundMinX;
        float WallHi => float.IsNaN(boundMaxX) ? wallX + 0.3f : boundMaxX;
        const float BodyHeight = 1.35f;     // feet to the top of the head, chibi scale
        readonly List<Transform> candidates = new List<Transform>();

        float zoomGoal = 10.5f;

        // FIGHT MODE framing (StoryArena: the story's places, 3-5 men on him at once): every man in the fight in the
        // shot and big enough to read. Men within frameRadius of him are framed (nearest first); one still coming in
        // from a far door gets the HUD's edge arrow until he's closer. The shot pulls back no further than
        // maxDistance (a body stays about a sixth of the screen's height), and may look up to boundsSlack past the
        // zone's limits (every set goes on past them: the next room, more hall, more street) so a small room can
        // still hold a man at either end of it.
        float frameRadius = float.PositiveInfinity, maxDistance2 = float.PositiveInfinity, boundsSlack;

        // past one end of the zone, the fight lane itself (not the back wall) may show this far: where the zone's end is
        // open set (the foot of a stair, more of the hill), not a wall. Measured at the back wall, the zone's limit
        // left the lane's own view ending ~1.6 m INSIDE it (backZ x the half-width's slope), so a man at the limit, or
        // the hero put 0.4 m inside it at a stair's foot, stood half off the screen
        float laneSlackLo, laneSlackHi;
        /// <summary>Let the shot see the fight lane `lo`/`hi` metres past the zone's ends (0: the walls hold).</summary>
        public void SetLaneSlack(float lo, float hi) { laneSlackLo = Mathf.Max(0f, lo); laneSlackHi = Mathf.Max(0f, hi); }

        /// <summary>Fight mode's framing on (or back to the story's and the Tower's).</summary>
        public void FightFraming(bool on)
        {
            frameRadius = on ? 13f : float.PositiveInfinity;
            maxDistance2 = on ? 14.5f : float.PositiveInfinity;
            boundsSlack = on ? 3f : 0f;
        }

        // DUEL framing (the last roof): the hero and one opponent are the shot, centred, big: it comes in to duelMin and
        // pulls back no further than duelMax (at 32 deg a body is a third of the screen's height at 7 m), whoever else is
        // alive in the scene (the story's puppets count as men: a child at the door pulled it wide, the men tiny at its
        // edge). Further duelists are onlookers: framed only when they fit (see Frame)
        readonly List<Transform> duelists = new List<Transform>();
        float duelMin = 7f, duelMax = 11f;
        /// <summary>Frame a duel: `opponent` always with the hero, `onlookers` when they fit. Null opponent: off.</summary>
        public void DuelFraming(Transform opponent, float min = 7f, float max = 11f, params Transform[] onlookers)
        {
            duelists.Clear();
            if (opponent == null) return;
            duelists.Add(opponent);
            if (onlookers != null) foreach (var t in onlookers) if (t != null) duelists.Add(t);
            duelMin = min;
            duelMax = Mathf.Max(min, max);
        }

        /// <summary>The building is the frame: the shot never shows past the side walls, below the
        /// floor or above the roof, which also caps how far it can pull back (so fighters never
        /// get tiny). Inside that limit it holds the hero, always, plus as many enemies as fit,
        /// nearest first (those on other levels count as further away). Anyone left out gets a
        /// coloured arrow at the screen edge from the HUD.</summary>
        void Frame(out Vector3 center, out float dist)
        {
            float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float tanH = tanV * Mathf.Max(0.5f, cam.aspect);
            // the frame may show a strip of floor below and the underside of the roof, but never past the
            // side walls or over the roof. Measured at the BACK WALL (backZ behind the fighters), where the
            // view is widest and tallest: measured at the fighters, it poked out past the building there
            float floorY = -groundBelow, roofY = Fighter.RoofY + 0.3f;
            // the furthest it may pull back: the whole building from wall to wall, and no further (the
            // walls win over minDistance: in a small room the camera comes in rather than see outside)
            float wallLo = WallLo - boundsSlack, wallHi = WallHi + boundsSlack;
            // the limits are the fight lane's (its ends, 0.9 m past where he can go), not the back wall's: there he was pinned to
            // the edge of the screen at either end of every zone
            if (!float.IsNaN(boundMinX)) wallLo = Mathf.Min(wallLo, boundMinX - laneSlackLo - backZ * tanH);
            if (!float.IsNaN(boundMaxX)) wallHi = Mathf.Max(wallHi, boundMaxX + laneSlackHi + backZ * tanH);
            // limits that aren't this place's (none set yet, so the first hall's 13 m either side of x 0; or the last zone's):
            // he's outside them, so they don't hold. (Voss's fight began with the frame stuck at x 13 and him at 152; the same
            // after every walk the player is handed, until the next zone set its own)
            var at = hero.position;
            if (at.x < wallLo || at.x > wallHi) { wallLo = at.x - 40f; wallHi = at.x + 40f; }
            if (at.y + BodyHeight > roofY) roofY = at.y + 40f;
            float dMax = Mathf.Min((roofY - floorY) * 0.5f / tanV, (wallHi - wallLo) * 0.5f / tanH) - backZ;
            dMax = Mathf.Min(Mathf.Max(dMax, 4f), Mathf.Min(maxDistance2, storyMax));
            bool duel = duelists.Count > 0 && duelists[0] != null;
            if (duel) dMax = Mathf.Min(dMax, duelMax);
            float dMin = Mathf.Min(duel ? duelMin : minDistance, dMax);
            float sx = tanH * SafeX, sy = tanV * SafeY;

            var h = hero.position;
            float loX = h.x, hiX = h.x, loY = h.y, hiY = h.y + BodyHeight;
            candidates.Clear();
            if (duel) candidates.Add(duelists[0]);                 // a duel: his opponent, and nobody else moves the shot
            else
            {
                foreach (var t in extras) if (t != null && Mathf.Abs(t.position.x - h.x) <= Mathf.Min(frameRadius, storyRadius)) candidates.Add(t);
                candidates.Sort((a, b) => Score(a.position, h).CompareTo(Score(b.position, h)));
            }
            foreach (var t in candidates)
            {
                var p = t.position;
                float nLoX = Mathf.Min(loX, p.x), nHiX = Mathf.Max(hiX, p.x);
                float nLoY = Mathf.Min(loY, p.y), nHiY = Mathf.Max(hiY, p.y + BodyHeight);
                float need = Mathf.Max(((nHiX - nLoX) * 0.5f + PadX) / sx, ((nHiY - nLoY) * 0.5f + PadY) / sy);
                if (need > dMax) continue;              // would push the shot out of the building
                loX = nLoX; hiX = nHiX; loY = nLoY; hiY = nHiY;
            }
            dist = Mathf.Clamp(Mathf.Max(((hiX - loX) * 0.5f + PadX) / sx, ((hiY - loY) * 0.5f + PadY) / sy), dMin, dMax);

            // centre on the group, aiming a little high so the HUD never covers a head ...
            float cx = (loX + hiX) * 0.5f;
            // ... leading a run: the frame goes ahead of him (up to 1.8 m at full pace) so what he runs into is
            // on screen in time, settling back when he stops
            cx += runLead;
            float cy = (loY + hiY) * 0.5f + SafeCentreY * dist * tanV;
            // ... keep the hero comfortably inside ...
            float hx = dist * tanH * SafeX - PadX, hyTop = dist * tanV * 0.70f, hyBot = dist * tanV * 0.86f;
            cx = Mathf.Clamp(cx, h.x - hx, h.x + hx);
            cy = Mathf.Clamp(cy, h.y + BodyHeight - hyTop, h.y + hyBot);
            // a duel's onlookers (a child in the doorway behind them): in the shot when they can be, without moving its
            // centre off the two men; it may pull back a little for them (1.5 m), never past duelMax. Measured at their
            // own depth (behind the lane the view is wider)
            if (duel)
                for (int i = 1; i < duelists.Count; i++)
                {
                    var t = duelists[i];
                    if (t == null || !t.gameObject.activeInHierarchy) continue;
                    float need = (Mathf.Abs(t.position.x - cx) + PadX) / sx - Mathf.Max(0f, t.position.z);
                    if (need <= Mathf.Min(dMax, dist + 1.5f)) dist = Mathf.Max(dist, need);
                }
            // ... and never look past the building (its extent at the back wall, where the view is widest)
            float halfW = (dist + backZ) * tanH, halfH = (dist + backZ) * tanV;
            cx = halfW < (wallHi - wallLo) * 0.5f ? Mathf.Clamp(cx, wallLo + halfW, wallHi - halfW) : (wallLo + wallHi) * 0.5f;
            cy = halfH < (roofY - floorY) * 0.5f ? Mathf.Clamp(cy, floorY + halfH, roofY - halfH) : (floorY + roofY) * 0.5f;
            center = new Vector3(cx, cy, 0f);
        }

        /// <summary>How "far" an enemy is from the hero for framing: other levels count extra.</summary>
        static float Score(Vector3 p, Vector3 hero) => Mathf.Abs(p.x - hero.x) + 1.8f * Mathf.Abs(p.y - hero.y);

        // the safe part of the screen, in -1..1 screen units: sides at ±0.84, top at 0.70 (HUD), bottom at -0.86
        const float SafeX = 0.93f, SafeY = 0.80f, SafeCentreY = 0.08f;
        const float PadX = 0.45f, PadY = 0.3f;      // a body's half width; a little air above heads and under feet

        /// <summary>Slide the camera (and its aim, together) so the hero's feet and head sit inside
        /// a safe frame: clear of the screen sides, and below the HUD at the top. Works for any
        /// shot, including orbits, in the camera's own right/up directions.</summary>
        void KeepHeroInShot(ref Vector3 pos, ref Vector3 look)
        {
            if (hero == null) return;
            float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float tanH = tanV * Mathf.Max(0.5f, cam.aspect);
            const float limX = 0.93f, limTop = 0.84f, limBottom = -0.93f;
            for (int pass = 0; pass < 6; pass++)
            {
                var rot = Quaternion.LookRotation(look - pos, Vector3.up);
                var inv = Quaternion.Inverse(rot);
                Vector3 shift = Vector3.zero;
                var cf = inv * (hero.position + Vector3.up * 0.05f - pos);
                var ch = inv * (hero.position + Vector3.up * BodyHeight - pos);
                if (cf.z < 0.5f || ch.z < 0.5f)
                    shift.z = Mathf.Min(cf.z, ch.z) - 3f;                         // he is behind us: back right off
                else
                {
                    float fy = cf.y / (cf.z * tanV), hy = ch.y / (ch.z * tanV);
                    float band = limTop - limBottom;
                    if (hy - fy > band * 0.95f)
                        shift.z = -(ch.z * ((hy - fy) / (band * 0.9f) - 1f) + 0.5f);   // too close to fit him: back away
                    else
                    {
                        foreach (var c in new[] { cf, ch })
                        {
                            float hx = c.x / (c.z * tanH);
                            if (hx > limX) shift.x = Mathf.Max(shift.x, (hx - limX) * c.z * tanH);
                            if (hx < -limX) shift.x = Mathf.Min(shift.x, (hx + limX) * c.z * tanH);
                        }
                        if (hy > limTop) shift.y = (hy - limTop) * ch.z * tanV;
                        else if (fy < limBottom) shift.y = (fy - limBottom) * cf.z * tanV;
                    }
                }
                if (shift == Vector3.zero) break;
                var world = rot * shift;
                pos += world;
                if (shift.z == 0f) look += world;
            }
        }

        void Snap()
        {
            focus += Vector3.up * BodyHeight * 0.5f;
            transform.position = focus + new Vector3(0f, distance * 0.1f, -distance);
            transform.LookAt(focus);
        }

        float runLead, leadLastX, leadVel;
        Vector3 lastHero;

        // a story level's own limits (Kessel Hill: long open roads, floors 30 m up): men further off than this from him
        // aren't framed (the HUD's arrow points at them), it pulls back no further than this, and the ground may show this
        // far below the floor
        float storyRadius = float.PositiveInfinity, storyMax = float.PositiveInfinity, groundBelow = 0.9f;
        /// <summary>A level's framing limits; call with none to go back to the usual.</summary>
        public void LevelFraming(float radius = float.PositiveInfinity, float furthest = float.PositiveInfinity, float below = 0.9f)
        {
            storyRadius = radius; storyMax = furthest; groundBelow = below;
        }

        void LateUpdate()
        {
            if (hero == null) return;
            float dt = UnityEngine.Time.unscaledDeltaTime;
            // how fast he's going (from where he is, smoothed): a run pulls the frame ahead of him
            if (UnityEngine.Time.deltaTime > 0f)
            {
                float v = (hero.position.x - leadLastX) / UnityEngine.Time.deltaTime;
                leadVel = Mathf.Lerp(leadVel, Mathf.Abs(v) < 12f ? v : 0f, 1f - Mathf.Exp(-6f * dt));
            }
            leadLastX = hero.position.x;
            float leadWant = Mathf.Abs(leadVel) > 2.6f ? Mathf.Clamp(leadVel * 0.4f, -1.8f, 1.8f) : 0f;
            runLead = Mathf.MoveTowards(runLead, leadWant, dt * (Mathf.Abs(leadWant) > Mathf.Abs(runLead) ? 2.5f : 1.5f));

            // frame the hero and everyone in the fight, on both floors (see Frame)
            Frame(out Vector3 target, out float want);
            // zoom with hysteresis: small changes in the group's spread do not make the shot breathe
            if (want > zoomGoal + 0.4f || want < zoomGoal - 1.2f) zoomGoal = want;
            // put somewhere else (a scene's cut), or behind a cutscene's own shot: already there when it's this camera's turn.
            // (It used to fly after him from where it last was: 300 m at 40 m/s from the title to Kessel's road, eight
            // seconds of empty hillside with him pinned to the screen's edge)
            bool put = (hero.position - lastHero).sqrMagnitude > 36f;
            lastHero = hero.position;
            if (put || scriptWeight > 0.999f)
            {
                zoomGoal = distance = want;
                focus = target;
                focusVel = Vector3.zero;
                distanceVel = 0f;
                if (put) { runLead = leadVel = 0f; }
            }
            focus = Vector3.SmoothDamp(focus, target, ref focusVel, 0.22f, 40f, dt);
            distance = Mathf.SmoothDamp(distance, zoomGoal, ref distanceVel, zoomGoal > distance ? 0.45f : 0.9f, 25f, dt);

            // a slight downward look, so both floors and the floor itself read
            Vector3 pos = focus + new Vector3(0f, distance * 0.1f, -distance);
            Vector3 look = focus;

            if (focusTarget != null && UnityEngine.Time.unscaledTime < focusUntil)
            {
                float kIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((UnityEngine.Time.unscaledTime - focusStart) / 0.35f));
                float kOut = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((focusUntil - UnityEngine.Time.unscaledTime) / 0.45f));
                float k = Mathf.Min(kIn, kOut);
                var fp = focusTarget.position + Vector3.up * 1.1f;
                // a close shot of the subject that still holds the hero: centre between them,
                // pulled back as far as their separation needs
                var hp = hero.position + Vector3.up * 0.8f;
                float tanH = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * Mathf.Max(0.5f, cam.aspect);
                bool both = focusTarget != hero && Vector3.Distance(hp, fp) < 9f;
                var c = both ? (fp + hp) * 0.5f : fp;
                float back = both ? Mathf.Max(3.6f, (Mathf.Abs(fp.x - hp.x) * 0.5f + 1.4f) / tanH) : 3.6f;
                pos = Vector3.Lerp(pos, c + new Vector3(-1.0f, 0.25f, -back), 0.85f * k);
                look = Vector3.Lerp(look, c, 0.85f * k);
            }

            if (scriptWeight > 0.0001f)
            {
                pos = Vector3.Lerp(pos, scriptPos, scriptWeight);
                look = Vector3.Lerp(look, scriptLook, scriptWeight);
            }

            if (orbiting)
            {
                float u = (UnityEngine.Time.unscaledTime - orbitStart) / orbitDuration;
                if (u >= 1f) orbiting = false;
                else
                {
                    // out and back: ease to the far angle, then return to the gameplay side
                    float w = Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI);
                    float ang = orbitAngle * Mathf.SmoothStep(0f, 1f, w);
                    var rot = Quaternion.Euler(-8f * w, ang, 0f);
                    // orbit the middle of the kill and the hero, wide enough to keep him in it
                    var hp = hero.position + Vector3.up * 0.8f;
                    bool both = Vector3.Distance(hp, orbitPivot) < 8f;
                    var mid = both ? (orbitPivot + hp) * 0.5f : orbitPivot;
                    float radius = both ? Mathf.Max(2.9f, Vector3.Distance(hp, orbitPivot) * 1.15f + 1.6f) : 2.9f;
                    var close = mid + rot * new Vector3(0, 0.4f, -radius);
                    pos = Vector3.Lerp(pos, close, w);
                    look = Vector3.Lerp(look, mid + Vector3.up * 0.2f, w);
                }
            }

            // the guarantee: whatever the shot, the hero stays in it
            if (scriptWeight < 0.01f) KeepHeroInShot(ref pos, ref look);   // emergency net only (wide limits)

            if (UnityEngine.Time.unscaledTime < shakeUntil)
            {
                float k = (shakeUntil - UnityEngine.Time.unscaledTime) * 8f;
                float a = shakeAmp * Mathf.Clamp01(k);
                float n = UnityEngine.Time.unscaledTime * 60f;
                pos += new Vector3(Mathf.PerlinNoise(n, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, n) - 0.5f, 0f) * (2f * a);
            }
            else shakeAmp = 0f;

            float fov = baseFov;
            if (UnityEngine.Time.unscaledTime < punchUntil) fov -= punchAmount;
            if (scriptFov > 0f && scriptWeight > 0.0001f)
            {
                fov = Mathf.Lerp(fov, scriptFov, scriptWeight);
                if (scriptWeight > 0.999f) cam.fieldOfView = fov;   // hard cuts between shots
            }
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, 1f - Mathf.Exp(-25f * dt));

            transform.position = pos;
            var up = scriptWeight > 0.999f && ScriptUp.sqrMagnitude > 0.01f ? ScriptUp : Vector3.up;
            transform.rotation = Quaternion.LookRotation(look - pos, up);
            if (scriptWeight > 0.0001f && Mathf.Abs(ScriptRoll) > 0.01f) transform.rotation *= Quaternion.Euler(0f, 0f, ScriptRoll * scriptWeight);
        }
    }
}
