using System.Collections;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>FIGHT MODE: Silas the Cleaner's set piece on his own ground, UPSTAIRS (StoryArena, every third round):
    /// the bedroom, where the story fights him (StoryHome: CleanerArrives, UpdateCleaner), with none of the story's
    /// people in the house: he is only the man who comes for him.
    ///
    ///   · HIS GROUND (CleanerGround): the bedroom (x 22.2-33.6 on the upstairs slab) walled in as in the story. It
    ///     has one door, on the left (from Maya's room): his men come through it, or step out of the dark at the back
    ///     of the room (between the bed and the dresser, or in front of the wardrobe), always on the far side from the
    ///     hero; while the hero holds the doorway the side door's men come from the back instead, so nobody arrives
    ///     on top of him. He is put on the rug, facing the door, and given the controls.
    ///   · HIS ENTRANCE (CleanerSetPiece, about 2.5 s, at most 2.9): when his men are down, Silas steps out of the dark at the back
    ///     of the room on the side away from the hero (the story's spot by the window, or by the wardrobe), the knife
    ///     in his hand, and walks out into the lane: a low camera close to the floor turning round him on the far
    ///     side from the hero (the arena's slow motion over the first of it), one line ("They always come home."),
    ///     then the cut back to the fight. The hero is held still only once he is free (a blow or a jump finishes
    ///     first) and gets the controls back as Silas does.
    ///   · HIS PHASES (CleanerTick, the story's own UpdateCleaner): I THE KNIFE (stabs and slashes; parry, or take
    ///     the wrist in a clinch), at 60% II THE CHOKE (the knife knocked away; he wants you from behind, the world
    ///     narrows while he has you), at 30% III ANYTHING (enraged, wild). His health and phase over the fight, as in
    ///     the story. His last blow is the arena's (Enemy.StoryFinale stays ArenaBossFinale).
    ///   · CLEARED (CleanerClear, any time): the entrance stopped, the camera and the hero let go, his knife, his body
    ///     and his men's bodies and dropped weapons on his ground gone, the spawn points put back, every flag reset.</summary>
    public partial class StoryIntro
    {
        // his ground: the bedroom's door (on its left, from Maya's room) and the back of the room, on clear floor:
        // between the bed (x 27.15-28.95 from z 2.0 back) and the dresser (x 32.0-33.2, z 3.57-4.07), in front of the
        // wardrobe (x 23.0-24.2, z 3.4-4.0) and her chair (x 24.9-25.4, z 3.38-3.82); on the slab (z under 2.4)
        static readonly Vector3 ClDoorL = new Vector3(HomePlan.BedroomX0 + 0.5f, HomePlan.Floor2, 0f);
        static readonly Vector3 ClDoorR = new Vector3(HomePlan.BedroomX0 + 0.7f, HomePlan.Floor2, 0f);
        static readonly Vector3 ClBackR = new Vector3(30.8f, HomePlan.Floor2, 2.25f);
        static readonly Vector3 ClBackL = new Vector3(24.8f, HomePlan.Floor2, 2.25f);
        /// <summary>The side door's men while the hero holds the doorway: out of the back right, along the back of the
        /// room (a runner's 2.2 m along it still leaves him clear of the bed's foot as he turns down to the lane).</summary>
        static readonly Vector3 ClBackDoor = new Vector3(32.2f, HomePlan.Floor2, 2.25f);
        const float ClHeroX = 30.0f;
        // Silas: out of the dark at the back (the story's spot by the window, or by the wardrobe), out to the lane
        static readonly Vector3 ClFromR = new Vector3(31.2f, HomePlan.Floor2, 1.9f);
        static readonly Vector3 ClFromL = new Vector3(24.6f, HomePlan.Floor2, 1.9f);
        const float ClWalk = 1.4f;               // m/s, game time (a brisk walk: the scene walk's 1.18 m/s at 1.19x)
        const float ClEntrySecs = 2.3f;          // the shot's length, real seconds (the arena's slow motion over the first 1.6)
        const float ClEntryCap = 2.9f;           // he's let go by then whatever happens (the lane pulls him in)
        const string ClLine = "They always come home.";

        bool clGround, clHeroLocked;
        Coroutine clEntry, clWalk;
        Transform clKnife;
        float clLineUntil = -1f, clWatch;
        CleanerArenaLayer clLayer;
        Vector3[] clPoints;                      // the spawn points as they were before his ground

        // ================================================================ his ground

        bool CleanerGround()
        {
            if (hero == null) return false;
            CleanerClear();
            clGround = true;
            // the bedroom upstairs, as the story walls it in
            SetArena(HomePlan.BedroomX0 + 0.3f, HomePlan.BedroomX1 - 0.3f);
            lookout = null;
            cleaner = null;
            cleanerStage = 0;
            // the hero: on the rug, facing the door they come in by; put down on the floor and given the controls
            var at = new Vector3(ClHeroX, HomePlan.Floor2, 0f);
            hero.CinePuppet();
            hero.CinePose(at);
            hero.SetFacing(-1);
            hero.CineRelease(at);
            hero.runSpeed = runSpeed;
            barsPx = 0f;
            CineOff();
            // the ways in (kept on the far side from him while his men come: CleanerLayerUpdate)
            if (director != null)
            {
                var pts = director.spawnPoints;
                clPoints = new Vector3[pts.Length];
                for (int i = 0; i < pts.Length; i++) clPoints[i] = pts[i] != null ? pts[i].position : Vector3.zero;
            }
            ClDoors();
            clLayer = new GameObject("CleanerArena").AddComponent<CleanerArenaLayer>();
            clLayer.story = this;
            return true;
        }

        /// <summary>His men's ways in: the door (both side doors), and the back of the room on the far side from the
        /// hero; while he stands in the doorway, the side door's men come out of the back right instead.</summary>
        void ClDoors()
        {
            if (director == null || hero == null) return;
            var pts = director.spawnPoints;
            float hx = hero.transform.position.x;
            void At(SpawnKind k, Vector3 p) { int i = (int)k; if (i < pts.Length && pts[i] != null) pts[i].position = p; }
            var back = hx < 27.8f ? ClBackR : ClBackL;
            At(SpawnKind.LeftDoor, ClDoorL);
            At(SpawnKind.RightDoor, hx < 25.8f ? ClBackDoor : ClDoorR);
            At(SpawnKind.Background, back);
            At(SpawnKind.UpperDoor, back);
            At(SpawnKind.Ceiling, back);
        }

        // ================================================================ his entrance

        Enemy CleanerSetPiece(float strength)
        {
            if (director == null || hero == null) return null;
            float hx = hero.transform.position.x;
            // the far side of the room from him: the story's way (out of the back right, by the window), or, with him
            // over there, out of the dark by the wardrobe
            bool fromRight = hx <= 28.4f;
            var from = fromRight ? ClFromR : ClFromL;
            var to = fromRight ? new Vector3(Mathf.Clamp(hx + 2.6f, 30.3f, 31.0f), HomePlan.Floor2, 0f)
                               : new Vector3(25.4f, HomePlan.Floor2, 0f);
            // the story's own Silas (a brute made the Cleaner, dressed, the knife in his hand), spawned where he steps
            // out (the door point moved there for it, so the sound comes from him), his end left to the arena
            var pts = director.spawnPoints;
            int rd = (int)SpawnKind.RightDoor;
            var door = rd < pts.Length ? pts[rd] : null;
            var doorWas = door != null ? door.position : Vector3.zero;
            if (door != null) door.position = from;
            var finale = Enemy.StoryFinale;
            SpawnCleaner(from);
            Enemy.StoryFinale = finale;
            if (door != null) door.position = doorWas;
            if (cleaner == null) return null;
            var c = cleaner;
            c.SetMaxHealth(c.maxHealth * strength);
            c.arenaMinX = hero.arenaMinX;
            c.arenaMaxX = hero.arenaMaxX;
            // (built facing right, turned to the hero, then left: exactly one of those turns changed his facing, and it
            // is eased on the body; one more turn cancels it, so he doesn't spin as the camera finds him)
            if (c.Facing < 0) c.SetFacing(1);
            c.LookAtXZ(to);
            var hand = c.body != null ? c.body.Bone("hand.R") : null;
            clKnife = hand != null ? hand.Find("Knife") : null;
            cleanerStage = 0;
            Sound.Play(Sfx.Creak, 0.9f, from);
            clWatch = 0f;
            clEntry = StartCoroutine(CleanerEntrance(c, to, fromRight));
            return c;
        }

        IEnumerator CleanerEntrance(Enemy c, Vector3 to, bool fromRight)
        {
            float t = 0f;
            bool walked = false, said = false;
            // a lens just off the floor, close, turning round him on the far side from the hero (inside the room the
            // whole time: never in the front wall, never in the bed or the door; the hero over his shoulder)
            float a0 = fromRight ? 75f : -75f, a1 = fromRight ? 50f : -50f;
            c.PuppetPlay("walk", 0f, ClWalk / Fighter.SceneWalkPace);          // walking as he appears; the stride at his pace
            clWalk = StartCoroutine(StrollPath(c, c.PuppetPose, new[] { to }, ClWalk, p => HomePlan.Floor2, false, null,
                                               hero.transform.position.x >= to.x ? 1 : -1, () => walked = true));
            while (!walked && t < ClEntryCap)
            {
                if (c == null || hero == null) break;
                t += StoryDt;
                // the hero held still the moment he's free (a blow or a jump finishes first), in his own idle, facing him
                if (!clHeroLocked && hero.Free && !hero.IsDead && t < ClEntrySecs - 0.6f)
                {
                    hero.CineLock();
                    hero.CineRelease();                  // his own idle, whatever he holds (CineLock alone leaves a run playing)
                    hero.CineLock();
                    hero.SetFacing(c.transform.position.x >= hero.transform.position.x ? 1 : -1);
                    clHeroLocked = true;
                }
                if (!said && t > 0.3f)
                {
                    said = true;
                    Say("THE CLEANER", ClLine, 2.2f, HeadOf(c));
                    clLineUntil = Time.unscaledTime + 2.6f;
                }
                Cine(CineCam.LowAngleArc(c.transform.position + Vector3.up * 1.0f, Mathf.Clamp01(t / ClEntrySecs), 2.0f, a0, a1, 40f));
                yield return null;
            }
            clEntry = null;
            ClEntranceOver(walked);
        }

        /// <summary>The entrance ends (or is cut short): the camera back on the fight, the hero let go, and Silas
        /// standing, facing him, coming (still off the lane, if he was let go early: the lane pulls him in).</summary>
        void ClEntranceOver(bool walked)
        {
            if (!walked && clWalk != null) StopCoroutine(clWalk);
            clWalk = null;
            CineOff();
            ClLetHeroGo();
            var c = cleaner;
            if (c == null || !c.Alive || cleanerStage != 0) return;
            if (hero != null) c.FaceTowards(hero.transform.position.x);
            c.PuppetPlay("idle", 0.2f);
            c.PuppetRelease();
            c.Passive = false;
            cleanerStage = 1;
            ShowStreetBanner("I  ·  THE KNIFE");
            Sound.Tension(true);
        }

        void ClLetHeroGo()
        {
            if (!clHeroLocked) return;
            clHeroLocked = false;
            if (hero == null) return;
            if (hero.CinematicLock) hero.CineRelease();
            hero.runSpeed = runSpeed;
        }

        // ================================================================ his phases

        void CleanerTick()
        {
            if (!FightMode.Active || cleaner == null || clEntry != null) return;
            if (cleanerStage < 1 || cleanerStage >= 5 || !cleaner.Alive) return;
            if (cleaner.Health <= 1.001f) return;        // held at his last for the arena's end: no more phases
            UpdateCleaner();                             // the story's own: the knife, the choke, anything
        }

        // ================================================================ cleared

        void CleanerClear()
        {
            if (!FightMode.Active) return;               // (the story's Cleaner is the story's)
            if (clWalk != null) { StopCoroutine(clWalk); clWalk = null; }
            if (clEntry != null)
            {
                StopCoroutine(clEntry);
                clEntry = null;
                CineOff();
            }
            ClLetHeroGo();
            if (clKnife != null) Destroy(clKnife.gameObject);
            clKnife = null;
            if (cleaner != null) Destroy(cleaner.gameObject);       // his body (alive, the arena takes him anyway)
            cleaner = null;
            cleanerStage = 0;
            clLineUntil = -1f;
            clWatch = 0f;
            if (clLayer != null) Destroy(clLayer.gameObject);
            clLayer = null;
            if (clGround)
            {
                // his men's bodies and the weapons they dropped, on his ground (the next time it's as it was)
                int n = Enemy.Corpses.Count;
                for (int i = 0; i < n; i++)
                {
                    var g = Enemy.Corpses.Dequeue();
                    if (g == null) continue;
                    if (OnClGround(g.transform.position)) Destroy(g);
                    else Enemy.Corpses.Enqueue(g);
                }
                foreach (var p in WeaponPickup.All.ToArray())
                    if (p != null && OnClGround(p.transform.position)) Destroy(p.gameObject);
                // the spawn points as they were
                if (director != null && clPoints != null)
                {
                    var pts = director.spawnPoints;
                    for (int i = 0; i < pts.Length && i < clPoints.Length; i++) if (pts[i] != null) pts[i].position = clPoints[i];
                }
            }
            clPoints = null;
            clGround = false;
        }

        static bool OnClGround(Vector3 p) => p.x > HomePlan.BedroomX0 - 0.3f && p.x < HomePlan.HouseX1 + 0.5f && p.y > HomePlan.Floor2 - 0.8f;

        // ================================================================ every frame (CleanerArenaLayer)

        /// <summary>While his men come: their ways in kept on the far side from him. His knife, once it's knocked out of
        /// his hand: kept in the room (it flies the way he faces: never out through the end wall or into the stairs).</summary>
        internal void CleanerLayerUpdate()
        {
            if (!FightMode.Active) return;
            if (clGround && !arBossIn && phase == Phase.Arena) ClDoors();
            // (a watchdog: an entrance that didn't end lets everyone go)
            if (clEntry != null && (clWatch += StoryDt) > ClEntryCap + 1.5f)
            {
                StopCoroutine(clEntry);
                clEntry = null;
                ClEntranceOver(false);
            }
            if (clKnife != null && clKnife.parent == null)
            {
                var p = clKnife.position;
                float x = Mathf.Clamp(p.x, HomePlan.BedroomX0 + 0.25f, HomePlan.BedroomX1 - 0.2f);
                float z = Mathf.Clamp(p.z, -1.7f, 2.2f);
                float y = Mathf.Max(p.y, HomePlan.Floor2 + 0.02f);
                if (x != p.x || z != p.z || y != p.y) clKnife.position = new Vector3(x, y, z);
            }
        }

        /// <summary>The story's own picture of the fight (HomeGUI, which fight mode's screen doesn't draw): his health and
        /// his phase, the world narrowing in his choke, and his one line as he comes.</summary>
        internal void CleanerLayerGUI()
        {
            if (hero == null || TimeController.Paused || !FightMode.Active || arOver) return;
            Styles();
            float sc = Screen.height / 720f * (Application.isMobilePlatform ? 1.35f : 1.2f);
            scale = sc;
            GUI.matrix = Matrix4x4.Scale(new Vector3(sc, sc, 1f));
            float w = Screen.width / sc, h = Screen.height / sc;
            bool on = cleaner != null && cleaner.Alive && cleanerStage >= 1 && cleanerStage < 5;
            // the choke: the world narrowing
            if (on && cleanerStage >= 2 && hero.IsGrabbedBy(cleaner))
            {
                float k = Mathf.Clamp01(Mathf.Sin(Time.unscaledTime * 2f) * 0.2f + 0.6f);
                for (int i = 0; i < 8; i++)
                {
                    float th = w * 0.03f * (i + 1) * k;
                    var c = new Color(0f, 0f, 0f, 0.13f);
                    Fill(new Rect(0, 0, th, h), c); Fill(new Rect(w - th, 0, th, h), c);
                    Fill(new Rect(0, 0, w, th * 0.6f), c); Fill(new Rect(0, h - th * 0.6f, w, th * 0.6f), c);
                }
            }
            // his health and his phase (top centre, clear of the round's score on the right; on a narrow screen, under
            // the banners instead)
            if (on)
            {
                float bw = Mathf.Min(520f, w - 720f), y = 96f;
                if (bw < 280f) { bw = Mathf.Min(520f, w - 80f); y = h * 0.2f + 118f; }
                float x = (w - bw) * 0.5f;
                Fill(new Rect(x - 2, y - 2, bw + 4, 14), new Color(0f, 0f, 0f, 0.6f));
                Fill(new Rect(x, y, bw * cleaner.HealthFraction, 10), new Color(0.85f, 0.85f, 0.85f));
                foreach (float mk in new[] { 0.6f, 0.3f }) Fill(new Rect(x + bw * mk - 1, y - 3, 2, 16), new Color(0.8f, 0.06f, 0.07f));
                var align = cap.alignment;
                cap.alignment = TextAnchor.MiddleCenter;
                cap.normal.textColor = new Color(1f, 1f, 1f, 0.9f);
                string ph = cleanerStage >= 3 ? "III  ·  ANYTHING" : cleanerStage == 2 ? "II  ·  THE CHOKE" : "I  ·  THE KNIFE";
                GUI.Label(new Rect(x - 120f, y - 30, bw + 240f, 26), Spaced("THE CLEANER") + "     " + ph, cap);
                cap.alignment = align;
            }
            // his one line, as he comes (the story's subtitle)
            if (Time.unscaledTime < clLineUntil && subSpeaker == "THE CLEANER" && subLine == ClLine) DrawSubtitle(w, h, 0f);
            GUI.matrix = Matrix4x4.identity;
        }
    }

    /// <summary>Silas's ground in fight mode: StoryIntro's per-frame upkeep and the picture of his fight, while his round
    /// lasts (made by CleanerGround, gone with CleanerClear).</summary>
    public class CleanerArenaLayer : MonoBehaviour
    {
        public StoryIntro story;

        void Update()
        {
            if (story == null) { Destroy(gameObject); return; }
            story.CleanerLayerUpdate();
        }

        void OnGUI()
        {
            GUI.depth = -1;                              // over the fight's HUD; under the pause button (HudTop)
            if (story != null) story.CleanerLayerGUI();
        }
    }
}
