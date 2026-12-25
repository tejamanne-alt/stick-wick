using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectInk
{
    /// <summary>CHAPTER 2: THE BANK (docs/story/chapter2_bank.md), shot by shot. The morning after:
    /// the key's mark is carved over MERIDIAN TRUST's doors. He walks in (you walk him), slides the
    /// key under the glass; the clerk's screen flags the box; Harrow takes him down through the gate
    /// and the round door; two keys turn; box 417. While he is alone, upstairs the clerk makes a
    /// call. In the box (you open it): a ring (his
    /// wedding comes back, and her: Elena), the book, a letter he wrote to his lawyer for after his death ("Get them
    /// out." Them?), and the deed to a house: the number comes back over its door, and he knows it's home. (That he has
    /// a daughter is kept for chapter 3.) He walks out into the white morning, and across the road a black car's door opens.</summary>
    public partial class StoryIntro
    {
        int chapter = 1;

        // the bank's plan (BankBuilder / build_bank_set.py)
        const float BankDoorX = -0.4f, TellerX = 16.1f, ClerkZ = 3.25f, GateX = 28.5f, VaultX = 33f, TableX = 39.5f, TableY = 0.93f, TableZ = 0.75f;
        BankKeys boxKeys;

        /// <summary>A key brought to its lock in a hand, slid home, and let go.</summary>
        IEnumerator KeyIn(bool bank, System.Action shot)
        {
            if (boxKeys != null) { boxKeys.Hold(bank, true); boxKeys.Into(bank, 0f); }
            bool home = false;
            for (float u = 0f; u < 1f; )
            {
                u = Mathf.Min(1f, u + StoryDt / 1.25f);
                if (boxKeys != null) boxKeys.Into(bank, u);
                if (!home && u > 0.62f) { home = true; Sound.Play(Sfx.KnifeGrab, 0.42f, Box417, bank ? 1.7f : 1.55f); }
                shot();
                yield return null;
            }
            Sound.Play(Sfx.Latch, 0.3f, Box417, 1.8f);
            if (boxKeys != null) boxKeys.Hold(bank, false);
            yield return Hold(0.75f, shot);
        }

        static readonly Vector3 Box417 = new Vector3(37.25f, 1.45f, 2.72f);
        // the viewing table (build_bank_set.py TABLE): 2.0 long (x 38.5..40.5), 0.9 deep (z 0.3..1.2), a chair
        // behind it at x 39.7, z 1.6. Nobody walks through it: Harrow sets the box down from its right-hand end
        // and the hero stands at its front; the box sits towards that end, in his reach.
        static readonly Vector3 BoxOnTable = new Vector3(TableX + 0.45f, TableY + 0.13f, TableZ);
        const float HeroAtTable = TableX - 0.4f;

        Enemy clerk, harrow, guard, waitA, waitB;
        Transform depositBox, boxLid, pouch, ringOnHand, phoneProp, carDoor, doorL, doorR, emptySlot;

        /// <summary>Where a box is when a man carries it in both hands before him.</summary>
        static Vector3 CarriedBy(Enemy e) => e.transform.position + e.transform.rotation * new Vector3(0.36f, 0f, 0f) + new Vector3(0f, 0.95f, 0f);

        /// <summary>A walk along waypoints (through a doorway, round a table): the point a fraction k of the way
        /// along, by distance; `ahead` is the direction he's walking there (to face it).</summary>
        static Vector3 AlongPath(Vector3[] pts, float k, out Vector3 ahead)
        {
            float total = 0f;
            for (int i = 1; i < pts.Length; i++) total += Vector3.Distance(pts[i - 1], pts[i]);
            float d = Mathf.Clamp01(k) * total;
            for (int i = 1; i < pts.Length; i++)
            {
                float seg = Vector3.Distance(pts[i - 1], pts[i]);
                if (d <= seg || i == pts.Length - 1)
                {
                    ahead = pts[i] - pts[i - 1];
                    return Vector3.Lerp(pts[i - 1], pts[i], seg > 0.0001f ? Mathf.Clamp01(d / seg) : 1f);
                }
                d -= seg;
            }
            ahead = Vector3.right;
            return pts[pts.Length - 1];
        }

        static float PathLength(Vector3[] pts)
        {
            float total = 0f;
            for (int i = 1; i < pts.Length; i++) total += Vector3.Distance(pts[i - 1], pts[i]);
            return total;
        }

        /// <summary>A man walked along waypoints over `seconds` (facing the way he walks), each frame calling `shot`.</summary>
        IEnumerator WalkPath(Enemy e, Vector3[] pts, float seconds, string clip, System.Action shot)
        {
            if (e == null) yield break;
            e.PuppetPlay(clip, 0.1f, 0.85f);
            float t = 0f;
            while (t < seconds)
            {
                t += StoryDt;
                var at = AlongPath(pts, Mathf.SmoothStep(0f, 1f, t / seconds), out var ahead);
                e.PuppetPose(at);
                if (ahead.sqrMagnitude > 0.0001f) e.LookAtXZ(at + ahead);
                if (shot != null) shot();
                yield return null;
            }
        }
        string tapTitle, tapHow;
        float tapAt = -1f;
        string walkTitle;
        bool walkRun;                      // (and he may run it: said under the prompt)
        float walkAlpha;
        int bankUi;                        // 0 none, 1 the clerk's screen, 3 the ring, 4 the memory, 5 the letter, 6 the title, 7 the book, 8 the deed, 9 the house
        float bankUiAt;
        string titleBig, titleSmall;
        Texture2D[] memories;
        Font hand;

        void BeginBank()
        {
            phase = Phase.Bank;
            StartCoroutine(Bank());
        }

        IEnumerator Bank()
        {
            hero.CinePuppet();
            hero.SetFacing(1);
            hero.CinePose(new Vector3(-22f, 0f, 0f));
            if (hero.body.Has("idle_loose")) hero.body.Play("idle_loose", 0f);
            barsPx = 92f;
            SpawnBankPeople();
            BuildBankProps();
            var tableAt = BoxOnTable;
            int startAt = BankFrom;
            BankFrom = 0;

            if (startAt <= 0)
            {

            // ------------------------------------------------------------ B1 the street at dawn
            Sound.Play(Sfx.Wind, 0.5f);
            ShowTitle("CHAPTER 2", "THE BANK");
            float t1 = 0f;
            while (t1 < 4.6f)
            {
                t1 += StoryDt;
                float k = Mathf.SmoothStep(0f, 1f, t1 / 4.6f);
                EndShot(Vector3.Lerp(new Vector3(-31f, 9.5f, -23f), new Vector3(-27f, 7.5f, -18f), k), new Vector3(-6f, 3f, 4f), 46f);
                if (t1 > 2.2f && t1 - StoryDt <= 2.2f) Sound.Play(Sfx.Rotor, 0.12f, null, 0.5f);      // a far-off engine
                yield return null;
            }
            bankUi = 0;

            // ------------------------------------------------------------ B2 the match cut: the key, then the same mark in stone
            ShowKey(true);
            Sound.Play(Sfx.Drone, 0.4f);
            yield return Hold(2.4f, () => EndShot(HeadC() + new Vector3(0.4f, -0.4f, -1.0f), HeadC() + Vector3.down * 0.5f, 30f));
            ShowKey(false);
            Sound.Play(Sfx.FlashCut, 0.4f);
            float t2 = 0f;
            while (t2 < 6.3f)
            {
                t2 += StoryDt;
                float k = Mathf.SmoothStep(0f, 1f, t2 / 6.3f);
                if (t2 > 0.5f && t2 - StoryDt <= 0.5f) Say("YOU", "The same mark as the key. This is the place.", 2.4f);
                if (t2 > 3.6f && t2 - StoryDt <= 3.6f) Say("YOU", "I have to get to that box before they do.", 2.4f);
                EndShot(Vector3.Lerp(new Vector3(-7f, 4.6f, 0.4f), new Vector3(-5.2f, 5.0f, 0.2f), k), new Vector3(0f, 5.3f, 0f), 34f);
                yield return null;
            }

            // ------------------------------------------------------------ B3 down the street: nine o'clock
            Bell(3);
            yield return Hold(1.2f, () => EndShot(new Vector3(-23.2f, 1.5f, -2.4f), new Vector3(-6f, 2.4f, 0.8f), 40f));
            Say("YOU", "Nine o'clock. They're opening.", 2.0f);
            yield return Hold(2.2f, () => EndShot(new Vector3(-23.2f, 1.5f, -2.4f), new Vector3(-6f, 2.4f, 0.8f), 40f));

            // ------------------------------------------------------------ B3b the guard comes to the glass doors, unlocks them, opens them
            System.Action doorsShot = () => EndShot(new Vector3(-4.8f, 1.55f, -2.2f), new Vector3(-0.5f, 1.35f, 0.1f), 36f);
            if (guard != null)
            {
                guard.PuppetPlay("walk", 0.1f, 0.85f);
                guard.SetFacing(-1);
                float tg = 0f;
                while (tg < 2.2f)
                {
                    tg += StoryDt;
                    guard.PuppetPose(Vector3.Lerp(new Vector3(3.2f, 0f, 0.4f), new Vector3(0.0f, 0f, 0.15f), Mathf.SmoothStep(0f, 1f, tg / 2.1f)));
                    if (Time.unscaledTime > footAt) { footAt = Time.unscaledTime + 0.55f; Sound.Play(Sfx.Footstep, 0.3f, guard.transform.position, 1.1f); }
                    doorsShot();
                    yield return null;
                }
                guard.PuppetPlay("idle_loose", 0.15f);
                // keys from his belt, into the lock: the key turns, the bolt drops
                Sound.Play(Sfx.KnifeGrab, 0.3f, new Vector3(-0.6f, 1.1f, 0f), 1.6f);
                guard.PuppetPlay("unlock", 0.12f, 1f);                     // the key in the lock (his hand, not a punch)
                yield return Hold(0.7f, doorsShot);
                Sound.Play(Sfx.Latch, 0.8f, new Vector3(-0.6f, 1.1f, 0f), 1.3f);
                yield return Hold(0.5f, doorsShot);
                Sound.Play(Sfx.Latch, 0.7f, new Vector3(-0.6f, 0.2f, 0f), 0.9f);       // the floor bolt
                yield return Hold(0.4f, doorsShot);
                // he pushes both leaves out and steps out onto the step, holding one
                guard.PuppetPlay("walk", 0.1f, 0.7f);
                Sound.Play(Sfx.Door, 0.6f, new Vector3(-0.6f, 1f, 0f), 1.0f);
                float tdo = 0f;
                while (tdo < 1.4f)
                {
                    tdo += StoryDt;
                    float k = Mathf.SmoothStep(0f, 1f, tdo / 1.2f);
                    if (doorL != null) doorL.localRotation = Quaternion.Euler(0f, -78f * k, 0f);
                    if (doorR != null) doorR.localRotation = Quaternion.Euler(0f, 78f * k, 0f);
                    guard.PuppetPose(Vector3.Lerp(new Vector3(0.0f, 0f, 0.15f), new Vector3(-1.25f, 0f, 1.55f), k));
                    doorsShot();
                    yield return null;
                }
                guard.SetFacing(-1);
                guard.PuppetPlay("sentry", 0.2f);                         // on his post: a guard's stand, not a fighter's
            }
            Say("YOU", "If I've been here before... someone in there knows my face.", 2.8f);
            yield return Hold(3.0f, () => EndShot(HeadC() + new Vector3(0.5f, 0.0f, -1.2f), HeadC(), 32f));

            // ------------------------------------------------------------ B4 play: walk to the doors; the guard's good morning
            // the walk to the doors: one smooth dolly, wide down the street at first, easing in as he
            // nears the doors to a medium shot that is exactly the next shot's frame (no cut, no jerk)
            {
                float walkFrom = hero.transform.position.x;
                Vector3 camNow = Vector3.zero, camVel = Vector3.zero, lookNow = Vector3.zero, lookVel = Vector3.zero;
                float lead = 0f, leadVel = 0f;
                bool primed = false;
                yield return PlayerWalk(-2.0f, StreetLo(), 2.5f, Application.isMobilePlatform ? "HOLD THE RIGHT SIDE TO WALK" : "HOLD  D  OR  RIGHT ARROW  TO WALK", 1, () =>
                {
                    var hp = hero.transform.position;
                    float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(walkFrom, -2.0f, hp.x));
                    // (measured from him: run at 4.6 m/s and a camera smoothed in the world trails him by more than a metre and a
                    // half, him at the picture's edge) and further ahead of him the faster he goes
                    lead = Mathf.SmoothDamp(lead, Mathf.Max(0f, Mathf.Abs(hero.Velocity.x) - 1.4f) * 0.42f * (1f - u), ref leadVel, 0.5f, Mathf.Infinity, StoryDt);
                    var wantPos = new Vector3(lead, 0f, 0f) + Vector3.Lerp(new Vector3(-1.4f, 2.6f, -8.0f), new Vector3(-0.6f, 1.6f, -2.0f), u);
                    var wantLook = new Vector3(lead, 0f, 0f) + Vector3.Lerp(new Vector3(0.6f, 1.2f, 0.4f), new Vector3(0.5f, 1.3f, 0.8f), u);
                    if (!primed) { primed = true; camNow = wantPos; lookNow = wantLook; }
                    camNow = Vector3.SmoothDamp(camNow, wantPos, ref camVel, 0.35f, Mathf.Infinity, StoryDt);
                    lookNow = Vector3.SmoothDamp(lookNow, wantLook, ref lookVel, 0.35f, Mathf.Infinity, StoryDt);
                    var on = new Vector3(hp.x, 0f, 0f);
                    EndShot(on + camNow, on + lookNow, Mathf.Lerp(42f, 36f, u));
                });
            }
            hero.CinePuppet();
            if (guard != null) guard.LookAtXZ(hero.transform.position);
            Say("GUARD", "Morning, sir.", 1.6f, HeadT(guard));
            yield return Hold(1.7f, () => EndShot(new Vector3(-2.6f, 1.6f, -2.0f), new Vector3(-1.5f, 1.3f, 0.8f), 36f));
            // in through the open doors: the street's air gives way to the hush of marble
            Sound.Play(Sfx.Footstep, 0.5f, null, 1.0f);
            Sound.Ambience(0f, 0.75f, 5000f);
            // the guard follows him back in: round the open leaf, through the doorway (z -1.2..1.2: never the
            // stone beside it), to his post by the lectern
            var guardIn = new[] { new Vector3(-1.25f, 0f, 1.55f), new Vector3(-1.0f, 0f, 0.7f), new Vector3(0.5f, 0f, 0.7f), new Vector3(1.8f, 0f, 1.4f) };
            float guardS = 0f, guardLen = PathLength(guardIn);
            yield return PuppetWalk(2.2f, 2.2f, () =>
            {
                if (guard != null && hero.transform.position.x > 0.2f && guardS < guardLen)
                {
                    if (guard.body.CurrentName != "walk") guard.PuppetPlay("walk", 0.1f, 0.8f);
                    guardS = Mathf.Min(guardLen, guardS + StoryDt * 1.6f);
                    var at = AlongPath(guardIn, guardS / guardLen, out var ahead);
                    guard.PuppetPose(at);
                    guard.LookAtXZ(at + ahead);
                }
                EndShot(new Vector3(3.6f, 1.7f, -1.4f), hero.transform.position + Vector3.up * 1.2f, 40f);
            });
            if (guard != null) { guard.PuppetPose(new Vector3(1.8f, 0f, 1.4f)); guard.PuppetPlay("sentry", 0.2f); }

            // ------------------------------------------------------------ B5 the lobby, wide; the guard watches him pass
            if (guard != null) guard.FaceTowards(hero.transform.position.x);
            Sound.Play(Sfx.Footstep, 0.4f, null, 1.1f);
            yield return Hold(2.8f, () =>
            {
                if (guard != null) guard.FaceTowards(hero.transform.position.x);
                float k = Mathf.Clamp01(StoryDt);
                EndShot(new Vector3(2.0f, 2.2f, -1.2f), new Vector3(16f, 3.4f, 8f), 54f);
            });

            // ------------------------------------------------------------ B6 play: to the teller's window
            yield return PlayerWalk(TellerX - 0.3f, 0.6f, 2.4f, Application.isMobilePlatform ? "HOLD THE RIGHT SIDE: TO THE COUNTER" : "HOLD  D  OR  RIGHT ARROW: TO THE COUNTER", 1, SideDolly(1));
            hero.CinePuppet();
            hero.SetFacing(1);
            if (hero.body.Has("idle_loose")) hero.body.Play("idle_loose", 0.3f);

            }

            if (startAt <= 1)
            {
            if (startAt == 1) TestState(1);
            // ------------------------------------------------------------ B7 through the glass
            System.Action overShoulder = () => EndShot(new Vector3(TellerX - 0.9f, 1.75f, -0.9f), Head(clerk, new Vector3(TellerX, 1.5f, ClerkZ)), 32f);
            if (clerk != null) clerk.LookAtXZ(hero.transform.position);       // across the counter, at him (not off to one side)
            Say("CLERK", "Good morning. How can I help you?", 2.4f, HeadT(clerk));
            yield return Hold(2.6f, overShoulder);
            Sound.Play(Sfx.KnifeGrab, 0.35f, null, 1.5f);                  // the key, slid under the glass
            yield return Hold(0.6f, overShoulder);
            Say("YOU", "Box four-seventeen.", 1.8f);
            yield return Hold(2.0f, overShoulder);

            // ------------------------------------------------------------ B8 her screen (only we see it)
            bankUi = 1; bankUiAt = Time.unscaledTime;
            Sound.Play(Sfx.Glint, 0.5f, null, 1.6f);
            Sound.Play(Sfx.Heartbeat, 0.35f);
            yield return Hold(2.8f, () => EndShot(new Vector3(TellerX + 0.2f, 1.45f, ClerkZ + 0.9f), new Vector3(TellerX - 0.2f, 1.3f, ClerkZ - 0.2f), 30f));
            bankUi = 0;

            // ------------------------------------------------------------ B9 her smile, a beat too bright
            Say("CLERK", "Of course. Mr. Pell will take you down.", 2.6f, HeadT(clerk));
            yield return Hold(2.8f, () => EndShot(Head(clerk, new Vector3(TellerX, 1.5f, ClerkZ)) + new Vector3(-0.2f, 0.05f, -1.4f), Head(clerk, new Vector3(TellerX, 1.5f, ClerkZ)), 28f));

            // ------------------------------------------------------------ B10 Harrow; the corridor; the gate; the round door
            if (harrow != null)
            {
                harrow.PuppetPose(new Vector3(24.5f, 0f, 0.3f));
                harrow.SetFacing(-1);
                harrow.PuppetPlay("walk", 0.1f, 0.9f);
                float th = 0f;
                while (th < 2.6f)
                {
                    th += StoryDt;
                    harrow.PuppetPose(new Vector3(Mathf.Lerp(24.5f, TellerX + 1.4f, Mathf.SmoothStep(0f, 1f, th / 2.4f)), 0f, 0.3f));
                    EndShot(new Vector3(TellerX + 0.6f, 1.6f, -3.6f), new Vector3(TellerX + 1.6f, 1.3f, 0.3f), 38f);
                    yield return null;
                }
                harrow.PuppetPlay("idle_loose", 0.2f);
            }
            Say("MR. PELL", "This way, sir.", 1.6f, HeadT(harrow));
            yield return Hold(1.6f, () => EndShot(new Vector3(TellerX + 0.6f, 1.6f, -3.6f), new Vector3(TellerX + 1.0f, 1.3f, 0.3f), 38f));
            // both walk: Harrow a step ahead
            if (harrow != null) { harrow.SetFacing(1); harrow.PuppetPlay("walk", 0.1f, 0.9f); }
            hero.SetFacing(1);
            if (hero.body.Has("walk")) hero.body.Play("walk", 0.2f, true, 0.8f);
            float tw = 0f, hx0 = hero.transform.position.x;
            bool buzzed = false, spoke = false;
            const float WalkDur = 9.5f;
            float endX = TableX - 1.2f;
            while (tw < WalkDur)
            {
                tw += StoryDt;
                float k = Mathf.SmoothStep(0f, 1f, tw / WalkDur);
                float x = Mathf.Lerp(hx0, endX, k);
                hero.CinePose(new Vector3(x, 0f, 0f));
                if (harrow != null) harrow.PuppetPose(new Vector3(x + 1.3f, 0f, 0.35f));
                if (Time.unscaledTime > footAt) { footAt = Time.unscaledTime + 0.55f; Sound.Play(Sfx.Footstep, 0.45f, hero.transform.position, 1.05f); }
                if (!buzzed && x > GateX - 3.5f) { buzzed = true; Sound.Play(Sfx.Static, 0.25f, new Vector3(GateX, 1f, 0f), 1.4f); Sound.Play(Sfx.Latch, 0.7f, new Vector3(GateX, 1f, 0f)); }
                if (!spoke && x > GateX - 1.5f) { spoke = true; Say("MR. PELL", "We haven't seen you in a long time, sir.", 2.8f, HeadT(harrow)); Sound.Play(Sfx.Drone, 0.25f); }
                // tracking alongside, then on through the round door
                var cp = new Vector3(x + 0.8f, 1.55f, -2.9f);
                EndShot(cp, new Vector3(x + 1.6f, 1.3f, 0.6f), x > VaultX - 2f ? 46f : 40f);
                yield return null;
            }
            if (hero.body.Has("idle_loose")) hero.body.Play("idle_loose", 0.3f);
            if (harrow != null) { harrow.SetFacing(-1); harrow.PuppetPlay("idle_loose", 0.2f); }
            System.Action twoShot = () => EndShot(new Vector3(endX + 0.65f, 1.5f, -2.4f), new Vector3(endX + 0.65f, 1.35f, 0.3f), 36f);
            Say("YOU", "How long has it been?", 1.8f);
            yield return Hold(2.0f, twoShot);
            Say("MR. PELL", "Six years, sir. Paid in cash. Twenty years in advance.", 3.0f, HeadT(harrow));
            yield return Hold(3.2f, twoShot);
            Say("YOU", "...Of course I did.", 1.8f);
            yield return Hold(2.0f, twoShot);
            Say("MR. PELL", "And your standing instruction is still in place, sir.", 2.8f, HeadT(harrow));
            yield return Hold(3.0f, twoShot);
            Say("MR. PELL", "If anything happens to you, the box goes to your lawyer. Your instructions, sir.", 3.4f, HeadT(harrow));
            yield return Hold(3.6f, twoShot);
            Say("YOU", "...So that's what keeps me breathing.", 2.4f);
            yield return Hold(2.6f, twoShot);

            }

            if (startAt <= 2)
            {
            if (startAt == 2) TestState(2);
            // ------------------------------------------------------------ B11 two keys: the bank's and his (dual control)
            // they step up to the wall of boxes, side by side
            {
                var hFrom = hero.transform.position;
                var mFrom = harrow != null ? harrow.transform.position : Vector3.zero;
                var hTo = new Vector3(Box417.x - 0.55f, 0f, 2.05f);
                var mTo = new Vector3(Box417.x + 0.5f, 0f, 2.05f);
                if (hero.body.Has("walk")) hero.body.Play("walk", 0.2f, true, 0.8f);
                if (harrow != null) { harrow.SetFacing(-1); harrow.PuppetPlay("walk", 0.1f, 0.8f); }
                float tb = 0f;
                while (tb < 1.6f)
                {
                    tb += StoryDt;
                    float k = Mathf.SmoothStep(0f, 1f, tb / 1.5f);
                    hero.CinePose(Vector3.Lerp(hFrom, hTo, k));
                    if (harrow != null) harrow.PuppetPose(Vector3.Lerp(mFrom, mTo, k));
                    EndShot(new Vector3(Box417.x, 1.7f, -0.7f), new Vector3(Box417.x, 1.35f, 2.6f), 44f);
                    yield return null;
                }
                hero.SetFacing(1);
                if (hero.body.Has("idle_loose")) hero.body.Play("idle_loose", 0.2f);
                if (harrow != null) { harrow.SetFacing(-1); harrow.PuppetPlay("idle_loose", 0.2f); }
            }
            System.Action wallShot = () => EndShot(new Vector3(Box417.x, 1.65f, 0.4f), new Vector3(Box417.x, 1.35f, 2.6f), 40f);
            // from the side, close: the number, and the two keys standing out of their locks
            System.Action keysShot = () => EndShot(Box417 + new Vector3(-0.24f, 0.13f, -0.50f), Box417 + new Vector3(0.055f, -0.004f, -0.02f), 25f);
            Say("MR. PELL", "Box four-seventeen. My key goes in first, sir...", 2.6f, HeadT(harrow));
            yield return Hold(1.4f, wallShot);
            yield return KeyIn(true, keysShot);
            Say("MR. PELL", "...and then yours.", 1.6f, HeadT(harrow));
            yield return Hold(0.7f, keysShot);
            yield return KeyIn(false, keysShot);
            Say("MR. PELL", "And your hand on the glass, sir. It reads the palm and the pulse.", 3.2f, HeadT(harrow));
            yield return Hold(3.0f, wallShot);
            {
                var glass = Box417 + new Vector3(-0.7f, 0.05f, -0.05f);
                bool scanning = true;
                StartCoroutine(HoldWhile(() => scanning, () => EndShot(glass + new Vector3(-0.2f, 0.12f, -0.75f), glass, 26f)));
                palmAt = Time.unscaledTime;
                yield return HoldTo("PALM ON THE GLASS", 1.8f, p => palmScan = p, glass);
                scanning = false;
                palmScan = 1f;
                Sound.Play(Sfx.Latch, 0.5f, glass, 1.6f);
                Sound.Play(Sfx.Glint, 0.4f, glass, 1.3f);
            }
            Say("MR. PELL", "Together.", 1.2f, HeadT(harrow));
            // a hand to each, and both round at once
            if (boxKeys != null) { boxKeys.Hold(true, true); boxKeys.Hold(false, true); }
            yield return Hold(0.6f, keysShot);
            palmScan = 0f;
            for (float tk = 0f; tk < 0.6f; )
            {
                tk += StoryDt;
                if (boxKeys != null) boxKeys.Turn(Mathf.SmoothStep(0f, 1f, tk / 0.55f));
                keysShot();
                yield return null;
            }
            Sound.Play(Sfx.Latch, 0.8f, Box417, 1.45f);
            Sound.Play(Sfx.Latch, 0.6f, Box417, 1.2f);
            // the hands away: two keys, a quarter round, side by side
            if (boxKeys != null) { boxKeys.Hold(true, false); boxKeys.Hold(false, false); }
            yield return Hold(1.1f, keysShot);
            if (boxKeys != null) boxKeys.Hide();
            // the little door swings, and Harrow draws the long box out of the wall
            Sound.Play(Sfx.KnifeGrab, 0.6f, Box417, 0.7f);
            if (harrow != null) harrow.PuppetPlay("cross", 0.1f, 0.4f);
            var slotIn = Box417 + new Vector3(0f, 0f, 0.33f);
            var slotOut = Box417 + new Vector3(0f, 0f, -0.36f);
            float tp = 0f;
            while (tp < 1.0f)
            {
                tp += StoryDt;
                if (depositBox != null) depositBox.position = Vector3.Lerp(slotIn, slotOut, Mathf.SmoothStep(0f, 1f, tp / 0.95f));
                EndShot(new Vector3(Box417.x - 0.6f, 1.55f, 0.6f), Box417 + new Vector3(0.1f, -0.05f, -0.2f), 34f);
                yield return null;
            }
            if (emptySlot != null) emptySlot.gameObject.SetActive(true);
            // he carries it, both hands, to the table in the viewing booth, and sets it down
            if (harrow != null)
            {
                harrow.SetFacing(1);
                harrow.PuppetPlay("carry_walk", 0.1f, 0.85f);               // the box in both hands before him
                var mFrom = harrow.transform.position;
                // behind the table (clear of its chair at z 1.6), round its right-hand end, to set it down from there
                var carry = new[] { mFrom, new Vector3(TableX + 1.4f, 0f, 2.2f), new Vector3(TableX + 1.35f, 0f, TableZ) };
                float tc = 0f, dur = 2.6f;
                while (tc < dur)
                {
                    tc += StoryDt;
                    float k = Mathf.SmoothStep(0f, 1f, tc / (dur - 0.1f));
                    var at = AlongPath(carry, k, out var ahead);
                    harrow.PuppetPose(at);
                    if (ahead.sqrMagnitude > 0.0001f) harrow.LookAtXZ(at + ahead);
                    if (depositBox != null) depositBox.position = Vector3.Lerp(slotOut, CarriedBy(harrow), Mathf.Clamp01(tc / 0.4f));
                    EndShot(new Vector3(TableX - 1.4f, 1.7f, -1.9f), harrow.transform.position + new Vector3(0.4f, 1.0f, 0f), 40f);
                    yield return null;
                }
                harrow.SetFacing(-1);                                          // facing along the table, the box before him over its end
                harrow.PuppetPlay("carry_stand", 0.15f);
                var held = depositBox != null ? depositBox.position : tableAt;
                float td = 0f;
                while (td < 0.7f)
                {
                    td += StoryDt;
                    if (depositBox != null) depositBox.position = Vector3.Lerp(held, tableAt, Mathf.SmoothStep(0f, 1f, td / 0.6f));
                    EndShot(new Vector3(TableX - 1.4f, 1.7f, -1.9f), tableAt + Vector3.up * 0.2f, 38f);
                    yield return null;
                }
                harrow.PuppetPlay("idle_loose", 0.2f);
            }
            else if (depositBox != null) depositBox.position = tableAt;
            Sound.Play(Sfx.Crate, 0.35f, tableAt, 1.4f);
            // the hero comes to the table; Harrow steps back
            hero.SetFacing(1);
            if (hero.body.Has("walk")) hero.body.Play("walk", 0.2f, true, 0.8f);
            {
                var hFrom = hero.transform.position;
                var mFrom = harrow != null ? harrow.transform.position : Vector3.zero;
                float tw2 = 0f;
                while (tw2 < 1.4f)
                {
                    tw2 += StoryDt;
                    float k = Mathf.SmoothStep(0f, 1f, tw2 / 1.3f);
                    // (out from the wall to the front of the table first: its corner is at x 38.5, z 0.3)
                    var heroTo = new[] { hFrom, new Vector3(TableX - 1.3f, 0f, 0f), new Vector3(HeroAtTable, 0f, 0f) };
                    hero.CinePose(AlongPath(heroTo, k, out _));
                    if (harrow != null) harrow.PuppetPose(Vector3.Lerp(mFrom, new Vector3(TableX + 1.8f, 0f, 0.9f), k));
                    EndShot(new Vector3(TableX - 1.6f, 1.8f, -1.6f), tableAt + Vector3.up * 0.3f, 40f);
                    yield return null;
                }
                if (hero.body.Has("idle_loose")) hero.body.Play("idle_loose", 0.2f);
                if (harrow != null) { harrow.SetFacing(-1); harrow.PuppetPlay("idle_loose", 0.2f); }
            }
            Say("MR. PELL", "Take all the time you need, sir. Ring the bell when you're finished.", 3.0f, HeadT(harrow));
            yield return Hold(3.2f, () => EndShot(new Vector3(TableX - 1.6f, 1.8f, -1.6f), tableAt + Vector3.up * 0.3f, 40f));
            Say("YOU", "Thank you.", 1.2f);
            yield return Hold(1.2f, () => EndShot(new Vector3(TableX - 1.6f, 1.8f, -1.6f), tableAt + Vector3.up * 0.3f, 40f));
            if (harrow != null)
            {
                // behind the table (clear of the chair), then out through the round door where its opening is
                // widest at the floor (z 0.3: its centre), not through the steel beside it
                var leave = new[] { harrow.transform.position, new Vector3(TableX + 1.8f, 0f, 2.3f), new Vector3(TableX - 2.0f, 0f, 2.3f),
                                    new Vector3(TableX - 3.0f, 0f, 0.3f), new Vector3(VaultX - 1.5f, 0f, 0.3f) };
                yield return WalkPath(harrow, leave, 3.6f, "walk",
                    () => EndShot(new Vector3(TableX + 1.4f, 1.6f, -1.8f), new Vector3(VaultX + 1f, 1.4f, 0.4f), 44f));
                harrow.gameObject.SetActive(false);
            }
            Sound.Play(Sfx.Door, 0.5f, new Vector3(VaultX, 1f, 0f), 0.7f);

            // ------------------------------------------------------------ B12 meanwhile, upstairs: a call
            if (clerk != null)
            {
                clerk.SetFacing(1);
                AttachPhone(clerk);
            }
            Say("CLERK", "Yes, Mr. V... He's here. He's opening it now.", 3.0f, HeadT(clerk));
            yield return Hold(3.0f, () => EndShot(Head(clerk, new Vector3(TellerX, 1.5f, ClerkZ)) + new Vector3(1.2f, 0.75f, -1.5f), Head(clerk, new Vector3(TellerX, 1.5f, ClerkZ)), 30f));
            if (phoneProp != null) phoneProp.gameObject.SetActive(false);

            }

            if (startAt <= 3)
            {
            if (startAt == 3) TestState(3);
            // ------------------------------------------------------------ B13 alone. Play: open it
            hero.CinePose(new Vector3(HeroAtTable, 0f, 0f));
            hero.SetFacing(1);
            if (hero.body.Has("idle_loose")) hero.body.Play("idle_loose", 0.2f);
            Sound.Ambience(0.0f, 0.4f, 3000f);
            // (from above its front edge, down into it: from lower the near wall hid all there is to see)
            System.Action boxShot = () => EndShot(tableAt + new Vector3(-0.09f, 0.95f, -0.5f), tableAt + new Vector3(0f, -0.06f, 0.01f), 36f);
            for (int i = 0; i < RingLights; i++) RingShot(i);                 // (in hand before he opens the pouch)
            yield return WaitTap("OPEN THE BOX", "TAP", boxShot);
            Sound.Play(Sfx.Latch, 0.6f, tableAt, 1.2f);
            float to = 0f;
            while (to < 0.8f)
            {
                to += StoryDt;
                if (boxLid != null) boxLid.localRotation = Quaternion.Euler(-105f * Mathf.SmoothStep(0f, 1f, to / 0.8f), 0f, 0f);
                boxShot();
                yield return null;
            }
            yield return Hold(1.0f, boxShot);

            // ------------------------------------------------------------ B15 play: the pouch; a ring
            yield return WaitTap("THE POUCH", "TAP", boxShot);
            if (pouch != null) pouch.gameObject.SetActive(false);
            Sound.Play(Sfx.Glint, 0.8f);
            bankUi = 3; bankUiAt = Time.unscaledTime;
            yield return Hold(1.2f, boxShot);
            Say("YOU", "A ring. A wedding ring...", 2.2f);
            yield return Hold(2.3f, boxShot);
            Say("YOU", "\"E. — always.\" Who is E...?", 2.4f);
            Sound.Play(Sfx.Heartbeat, 0.5f);
            yield return Hold(2.6f, boxShot);

            // ------------------------------------------------------------ B16 the memory: their wedding, and her
            bankUi = 4; bankUiAt = Time.unscaledTime;
            Sound.Ambience(0f, 0.15f, 1500f);
            Sound.Play(Sfx.MemoryElena, 1f);                               // the waltz, and each memory's own sound
            float tm = 0f;
            int said = 0;
            while (tm < MemorySeconds)
            {
                tm += StoryDt;
                while (said < MemoryLines.Length && tm >= MemStart(MemoryLines[said].still) + MemoryLines[said].at)
                {
                    var l = MemoryLines[said++];
                    Say("HER", l.line, l.secs);
                }
                boxShot();
                yield return null;
            }
            bankUi = 0;

            // ------------------------------------------------------------ B17 her name
            Sound.Ambience(0.0f, 0.35f, 3000f);
            Sound.Play(Sfx.Breath, 0.6f, null, 0.9f);
            Say("YOU", "...Elena.", 2.6f);
            yield return Hold(2.8f, () => EndShot(HeadC() + new Vector3(0.35f, 0.02f, -0.75f), HeadC(), 28f));
            Say("YOU", "...I have a wife.", 2.4f);
            Sound.Play(Sfx.Heartbeat, 0.6f);
            yield return Hold(2.8f, () => EndShot(HeadC() + new Vector3(0.3f, 0.0f, -0.7f), HeadC(), 27f));
            bankUi = 0;

            // ------------------------------------------------------------ B17b the book: forty-one names, in his hand, every order signed V.
            yield return WaitTap("THE BLACK BOOK", "TAP", boxShot);
            Sound.Play(Sfx.Cloth, 0.6f, null, 1.1f);
            bankUi = 7; bankUiAt = Time.unscaledTime; bookPage = 0f;
            yield return Hold(1.6f, boxShot);
            Say("YOU", "My handwriting.", 1.8f);
            yield return Hold(2.0f, boxShot);
            Say("YOU", "Names. Dates. Money.", 2.2f);
            yield return Hold(2.4f, boxShot);
            StartCoroutine(HoldWhile(() => scAsk != ScAsk.None, boxShot));
            yield return DragTo("TURN THE PAGE", Vector2.left, p => bookPage = p);
            Sound.Play(Sfx.Cloth, 0.5f, null, 1.6f);
            Say("YOU", "And every order signed... \"V.\"", 2.6f);
            Sound.Play(Sfx.Drone, 0.35f);
            yield return Hold(2.8f, boxShot);
            Say("YOU", "Forty-one names.", 2.0f);
            yield return Hold(2.2f, boxShot);
            Say("YOU", "I didn't keep this to remember them. I kept it so he'd leave us alone.", 3.6f);
            yield return Hold(3.8f, () => EndShot(HeadC() + new Vector3(0.3f, 0.0f, -0.75f), HeadC(), 28f));
            Say("YOU", "This is what V wants.", 2.2f);
            yield return Hold(2.4f, boxShot);
            bankUi = 0;

            // ------------------------------------------------------------ B18 play: put it on
            yield return WaitTap("PUT IT ON", "TAP", () => EndShot(HeadC() + new Vector3(0.35f, 0.02f, -0.75f), HeadC(), 28f));
            WearRing();
            Sound.Play(Sfx.Glint, 0.5f, null, 0.8f);
            // his hand comes up before him, and he looks at it (it was down behind his hip, the ring out of sight)
            var handL = hero.body != null ? hero.body.Bone("hand.L") : null;
            var arms = PuppetRig.On(hero.body);
            if (arms != null)
            {
                arms.L.To(() => hero.transform.position + new Vector3(0.43f, 1.24f + 0.006f * Mathf.Sin(Time.time * 1.6f), -0.06f), () => new Vector3(0.1f, -1f, -0.35f), 5f);
                arms.nod = 16f;
            }
            float lean = 0f;
            yield return Hold(3.0f, () =>
            {
                lean += StoryDt;
                var hp = handL != null ? handL.position : hero.transform.position + Vector3.up;
                float k = Mathf.SmoothStep(0f, 1f, lean / 3f);
                EndShot(hp + new Vector3(0.16f, 0.16f, Mathf.Lerp(-1.0f, -0.86f, k)), hp + new Vector3(Mathf.Lerp(-0.13f, -0.08f, k), 0.09f, 0f), 29f);       // his face and his hand, leaning in to the hand
            });
            if (arms != null) { arms.L.Off(2.5f); arms.nod = 0f; }

            // ------------------------------------------------------------ B19 play: the letter, written to be read once he was dead
            System.Func<float, System.Action> onHim = fov => () => EndShot(HeadC() + new Vector3(0.35f, 0.02f, -0.75f), HeadC(), fov);
            yield return WaitTap("THE LETTER", "TAP", boxShot);
            Sound.Play(Sfx.Cloth, 0.7f, null, 1.5f);
            bankUi = 5; bankUiAt = Time.unscaledTime;
            yield return Hold(1.6f, boxShot);
            Say("YOU", "My handwriting. But it isn't to me.", 2.6f);
            yield return Hold(2.8f, boxShot);
            Say("YOU", "\"If you're reading this, I'm dead.\"", 2.8f);
            Sound.Play(Sfx.Drone, 0.35f);
            yield return Hold(3.0f, boxShot);
            Say("YOU", "\"Give the book to the police.\"", 2.4f);
            yield return Hold(2.6f, boxShot);
            Say("YOU", "\"They'll come for E. Get them out.\"", 2.8f);
            yield return Hold(3.0f, boxShot);
            bankUi = 0;
            Sound.Play(Sfx.Heartbeat, 0.8f);
            Say("YOU", "Get... \"them\"?", 2.0f);
            yield return Hold(2.4f, onHim(28f));
            Say("YOU", "Who else is there?", 2.2f);
            yield return Hold(2.6f, onHim(27f));

            // ------------------------------------------------------------ B19b play: the paper under it: the deed to a house
            yield return WaitTap("THE LAST PAPER", "TAP", boxShot);
            Sound.Play(Sfx.Cloth, 0.7f, null, 1.2f);
            bankUi = 8; bankUiAt = Time.unscaledTime;
            yield return Hold(1.8f, boxShot);
            Say("YOU", "A deed. To a house.", 2.2f);
            yield return Hold(2.4f, boxShot);
            Say("YOU", "Two names signed it. Mine... and hers.", 2.8f);
            yield return Hold(3.0f, boxShot);
            Say("YOU", "\"Fourteen, Alder Lane.\"", 2.4f);
            yield return Hold(2.4f, boxShot);
            // the day they moved in, once more: and this time, the number over the door
            Sound.Play(Sfx.FlashCut, 0.7f);
            Sound.Play(Sfx.Tinnitus, 0.25f);
            bankUi = 9; bankUiAt = Time.unscaledTime;
            yield return Hold(0.9f, boxShot);
            Say("HER", "Welcome home.", 2.0f);
            yield return Hold(HouseSeconds - 0.9f, boxShot);
            bankUi = 0;
            Sound.Play(Sfx.FlashCut, 0.5f);
            Sound.Play(Sfx.Breath, 0.6f, null, 0.9f);
            yield return Hold(0.7f, onHim(28f));
            Say("YOU", "...Home.", 2.0f);
            yield return Hold(2.4f, onHim(27f));
            Sound.Play(Sfx.Cloth, 0.6f);

            }
            if (startAt == 4) TestState(4);

            // ------------------------------------------------------------ B20 play: back out through the lobby
            if (depositBox != null) depositBox.gameObject.SetActive(false);
            hero.CinePose(new Vector3(21.5f, 0f, 0f));
            hero.SetFacing(-1);
            Sound.Ambience(0f, 0.75f, 5000f);
            if (clerk != null) clerk.SetFacing(1);                      // she won't meet his eyes
            if (guard != null) { guard.PuppetPose(new Vector3(3.2f, 0f, 1.3f)); guard.SetFacing(1); guard.PuppetPlay("sentry", 0f); }
            Sound.Play(Sfx.Heartbeat, 0.35f);
            yield return PlayerWalk(TellerX + 0.4f, 1.0f, 2.4f, Application.isMobilePlatform ? "HOLD THE LEFT SIDE TO WALK OUT" : "HOLD  A  OR  LEFT ARROW  TO WALK OUT", -1, SideDolly(-1));
            // past the counter: she's on the phone again, low, her back to him
            hero.CineLock();
            if (clerk != null) { clerk.SetFacing(1); AttachPhone(clerk); }
            if (hero.body.Has("idle_loose")) hero.body.Play("idle_loose", 0.3f);
            Say("CLERK", "...Yes, Mr. V. He took it with him. He's leaving now.", 3.0f, HeadT(clerk));
            yield return Hold(3.2f, () => EndShot(Head(clerk, new Vector3(TellerX, 1.5f, ClerkZ)) + new Vector3(-1.05f, 0.6f, -1.35f), Head(clerk, new Vector3(TellerX, 1.5f, ClerkZ)), 30f));
            Sound.Play(Sfx.Heartbeat, 0.7f);
            Say("YOU", "...\"Mr. V.\"", 1.8f);
            yield return Hold(2.0f, () => EndShot(HeadC() + new Vector3(-0.45f, 0.02f, -0.9f), HeadC(), 28f));
            Say("YOU", "Then he knows I have it.", 2.0f);
            yield return Hold(2.2f, () => EndShot(HeadC() + new Vector3(-0.4f, 0.0f, -0.85f), HeadC(), 27f));
            if (phoneProp != null) phoneProp.gameObject.SetActive(false);
            yield return PlayerWalk(-1.2f, 1.0f, 2.4f, Application.isMobilePlatform ? "HOLD THE LEFT SIDE TO WALK OUT" : "HOLD  A  OR  LEFT ARROW  TO WALK OUT", -1, SideDolly(-1));

            // ------------------------------------------------------------ B21 outside: the white morning; across the road, a door opens
            hero.CinePuppet();
            Sound.Play(Sfx.Door, 0.6f, new Vector3(0f, 1f, 0f), 0.8f);
            Sound.Ambience(0f, 0.55f, 22000f);
            if (hero.body.Has("walk")) hero.body.Play("walk", 0.2f, true, 0.75f);
            float tx = 0f;
            var exit0 = hero.transform.position;
            bool engine = false, door = false;
            while (tx < 5.0f)
            {
                tx += StoryDt;
                hero.CinePose(Vector3.Lerp(exit0, new Vector3(-6f, 0f, -0.6f), Mathf.SmoothStep(0f, 1f, tx / 4.5f)));
                if (!engine && tx > 1.0f) { engine = true; Sound.Play(Sfx.Rotor, 0.25f, new Vector3(-6f, 0.6f, -26f), 0.35f); }
                if (tx > 0.3f && tx - StoryDt <= 0.3f) Say("YOU", "Elena... I'm coming home.", 2.2f);
                if (!door && tx > 2.6f) { door = true; Sound.Play(Sfx.Door, 0.5f, new Vector3(-6f, 1f, -26f), 1.2f); }
                if (carDoor != null && tx > 2.6f) carDoor.localRotation = Quaternion.Euler(0f, -55f * Mathf.SmoothStep(0f, 1f, (tx - 2.6f) / 1.0f), 0f);
                EndShot(new Vector3(-1.4f, 1.55f, 1.2f), Vector3.Lerp(hero.transform.position + Vector3.up * 1.2f, new Vector3(-6f, 1.0f, -26f), Mathf.SmoothStep(0f, 1f, (tx - 1.8f) / 2f)), 38f);
                yield return null;
            }
            yield return Hold(2.0f, () => EndShot(new Vector3(-1.4f, 1.55f, 1.2f), new Vector3(-6f, 1.0f, -26f), 30f));

            // ------------------------------------------------------------ B22 the men get out of the car: on, into the street (the chapter goes on)
            yield return OnToTheStreet();
        }

        /// <summary>TEST checkpoints: the bank as it is at that point of the story.</summary>
        void TestState(int at)
        {
            barsPx = 92f;
            Sound.Ambience(0f, 0.75f, 5000f);
            if (doorL != null) doorL.localRotation = Quaternion.Euler(0f, -78f, 0f);
            if (doorR != null) doorR.localRotation = Quaternion.Euler(0f, 78f, 0f);
            if (guard != null) { guard.PuppetPose(new Vector3(1.8f, 0f, 1.4f)); guard.SetFacing(-1); guard.PuppetPlay("sentry", 0f); }
            hero.SetFacing(1);
            if (hero.body.Has("idle_loose")) hero.body.Play("idle_loose", 0f);
            switch (at)
            {
                case 1: hero.CinePose(new Vector3(TellerX - 0.3f, 0f, 0f)); break;
                case 2:
                    hero.CinePose(new Vector3(TableX - 1.2f, 0f, 0f));
                    if (harrow != null) { harrow.PuppetPose(new Vector3(TableX + 1.35f, 0f, TableZ)); harrow.SetFacing(-1); harrow.PuppetPlay("idle_loose", 0f); }
                    break;
                case 3:
                    hero.CinePose(new Vector3(HeroAtTable, 0f, 0f));
                    if (harrow != null) harrow.gameObject.SetActive(false);
                    if (depositBox != null) depositBox.position = BoxOnTable;
                    if (emptySlot != null) emptySlot.gameObject.SetActive(true);
                    Sound.Ambience(0.0f, 0.4f, 3000f);
                    break;
                case 4:
                    if (harrow != null) harrow.gameObject.SetActive(false);
                    if (emptySlot != null) emptySlot.gameObject.SetActive(true);
                    WearRing();
                    break;
            }
        }

        // ---------------------------------------------------------------- the people of the bank

        void SpawnBankPeople()
        {
            if (director == null) return;
            Enemy Person(Vector3 at, int facing, Color c, string clip)
            {
                var e = director.SpawnScripted(EnemyType.Brawler, SpawnKind.Background);
                if (e == null) return null;
                e.Puppet();
                e.Passive = true;
                e.PuppetPose(at);
                e.SetFacing(facing);
                e.SetBaseColor(c);
                e.PuppetPlay(clip, 0f);
                return e;
            }
            // civilians are greys (only fighters carry colour in this world)
            clerk = Person(new Vector3(TellerX, 0f, ClerkZ), -1, new Color(0.2f, 0.2f, 0.22f), "idle_loose");
            if (clerk != null) Dress(clerk.body, Look.Clerk);
            if (clerk != null) clerk.LookAtXZ(new Vector3(TellerX - 0.3f, 0f, 0f));   // facing her window, where customers stand
            harrow = Person(new Vector3(24.5f, 0f, 0.3f), -1, new Color(0.3f, 0.3f, 0.32f), "idle_loose");
            guard = Person(new Vector3(3.2f, 0f, 0.4f), -1, new Color(0.08f, 0.08f, 0.1f), "sentry");     // a security guard, not a fighter
            waitA = Person(new Vector3(3.0f, 0f, 7.6f), 1, new Color(0.24f, 0.24f, 0.26f), "idle_loose");
            waitB = Person(new Vector3(8.6f, 0f, 7.7f), -1, new Color(0.34f, 0.34f, 0.36f), "idle_loose");
        }

        static Transform HeadT(Enemy e) => e != null && e.body != null ? (e.body.Bone("head") ?? e.transform) : null;

        static Vector3 Head(Enemy e, Vector3 fallback)
        {
            var h = HeadT(e);
            return h != null ? h.position + h.up * 0.2f : fallback;
        }

        void AttachPhone(Enemy e)
        {
            var h = HeadT(e);
            if (h == null) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.name = "DeskPhone";
            phoneProp = go.transform;
            phoneProp.SetParent(h, false);
            phoneProp.localPosition = new Vector3(0.12f, 0.05f, 0f);
            phoneProp.localScale = new Vector3(0.05f, 0.2f, 0.06f) / Mathf.Max(0.01f, h.lossyScale.x);
            go.GetComponent<Renderer>().material = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.06f, 0.06f, 0.07f) };
        }

        // ---------------------------------------------------------------- the props

        void BuildBankProps()
        {
            var unlit = Shader.Find("Unlit/Color");
            Transform Part(Transform parent, string n, Vector3 lp, Vector3 ls, Color c)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(g.GetComponent<Collider>());
                g.name = n;
                g.transform.SetParent(parent, false);
                g.transform.localPosition = lp;
                g.transform.localScale = ls;
                g.GetComponent<Renderer>().material = new Material(unlit) { color = c };
                return g.transform;
            }
            // box 417: a long steel box with a hinged lid; inside, the black book, a velvet pouch, the letter, the deed under it
            depositBox = new GameObject("Box417").transform;
            depositBox.position = Box417 + new Vector3(0f, 0f, 0.33f);        // in the wall, its face flush with the others
            var steel = new Color(0.32f, 0.33f, 0.34f);
            Part(depositBox, "Bottom", new Vector3(0f, -0.12f, 0f), new Vector3(0.46f, 0.02f, 0.62f), steel);
            Part(depositBox, "SideL", new Vector3(-0.22f, 0f, 0f), new Vector3(0.02f, 0.24f, 0.62f), steel);
            Part(depositBox, "SideR", new Vector3(0.22f, 0f, 0f), new Vector3(0.02f, 0.24f, 0.62f), steel);
            Part(depositBox, "Front", new Vector3(0f, 0f, -0.3f), new Vector3(0.46f, 0.24f, 0.02f), steel * 1.1f);
            Part(depositBox, "Back", new Vector3(0f, 0f, 0.3f), new Vector3(0.46f, 0.24f, 0.02f), steel);
            var hinge = new GameObject("LidHinge").transform;
            hinge.SetParent(depositBox, false);
            hinge.localPosition = new Vector3(0f, 0.12f, 0.3f);
            boxLid = hinge;
            Part(hinge, "Lid", new Vector3(0f, 0.01f, -0.31f), new Vector3(0.47f, 0.02f, 0.63f), steel * 1.15f);
            Part(depositBox, "BookPages", new Vector3(-0.108f, -0.085f, 0.11f), new Vector3(0.165f, 0.034f, 0.225f), new Color(0.6f, 0.59f, 0.55f));
            Part(depositBox, "BookCover", new Vector3(-0.112f, -0.065f, 0.11f), new Vector3(0.175f, 0.008f, 0.235f), new Color(0.035f, 0.035f, 0.04f));
            // its inside, in its own shadow (the same grey all over, it looked like a solid block)
            Part(depositBox, "InFloor", new Vector3(0f, -0.1095f, 0f), new Vector3(0.42f, 0.001f, 0.58f), steel * 0.42f);
            Part(depositBox, "InL", new Vector3(-0.2095f, 0f, 0f), new Vector3(0.001f, 0.238f, 0.58f), steel * 0.55f);
            Part(depositBox, "InR", new Vector3(0.2095f, 0f, 0f), new Vector3(0.001f, 0.238f, 0.58f), steel * 0.78f);
            Part(depositBox, "InFront", new Vector3(0f, 0f, -0.2895f), new Vector3(0.42f, 0.238f, 0.001f), steel * 0.5f);
            Part(depositBox, "InBack", new Vector3(0f, 0f, 0.2895f), new Vector3(0.42f, 0.238f, 0.001f), steel * 0.66f);
            pouch = Pouch(depositBox, new Vector3(0.105f, -0.109f, 0.1f));
            Part(depositBox, "Deed", new Vector3(0.02f, -0.108f, -0.13f), new Vector3(0.34f, 0.004f, 0.24f), new Color(0.7f, 0.69f, 0.65f));
            Part(depositBox, "Envelope", new Vector3(0f, -0.105f, -0.12f), new Vector3(0.3f, 0.01f, 0.18f), new Color(0.82f, 0.81f, 0.78f));
            // box 417's front: its plate, its two locks, and the keys that go in them
            boxKeys = BankKeys.On(Box417, new Color(0.02f, 0.02f, 0.02f), new Color(0.34f, 0.34f, 0.35f));
            emptySlot = Part(new GameObject("EmptySlot").transform, "Hole", Box417 + new Vector3(0f, 0f, -0.035f), new Vector3(0.47f, 0.29f, 0.01f), new Color(0.02f, 0.02f, 0.025f));
            emptySlot.parent.gameObject.SetActive(true);
            emptySlot.gameObject.SetActive(false);
            // the bell on the viewing table
            var bell = new GameObject("TableBell").transform;
            bell.position = new Vector3(TableX + 0.75f, TableY + 0.02f, TableZ + 0.25f);
            Part(bell, "Base", new Vector3(0f, 0.01f, 0f), new Vector3(0.1f, 0.02f, 0.1f), new Color(0.12f, 0.12f, 0.13f));
            Part(bell, "Dome", new Vector3(0f, 0.05f, 0f), new Vector3(0.08f, 0.06f, 0.08f), new Color(0.82f, 0.81f, 0.76f));

            // the front doors: two glass leaves in bronze frames, locked overnight; they swing out
            var glassMat = new Material(Shader.Find("Sprites/Default")) { color = new Color(0.78f, 0.8f, 0.84f, 0.22f) };
            var bronze = new Color(0.5f, 0.49f, 0.45f);
            Transform Leaf(string n, float hingeZ, float dir)
            {
                var hinge = new GameObject(n).transform;
                hinge.position = new Vector3(-0.6f, 0f, hingeZ);
                float w = 1.16f;
                var pane = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(pane.GetComponent<Collider>());
                pane.transform.SetParent(hinge, false);
                pane.transform.localPosition = new Vector3(0f, 1.6f, dir * w * 0.5f);
                pane.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                pane.transform.localScale = new Vector3(w, 3.1f, 1f);
                pane.GetComponent<Renderer>().material = glassMat;
                Part(hinge, "Stile", new Vector3(0f, 1.6f, 0.02f * dir), new Vector3(0.06f, 3.2f, 0.06f), bronze);
                Part(hinge, "StileOut", new Vector3(0f, 1.6f, dir * (w - 0.03f)), new Vector3(0.06f, 3.2f, 0.06f), bronze);
                Part(hinge, "Rail", new Vector3(0f, 0.06f, dir * w * 0.5f), new Vector3(0.06f, 0.12f, w), bronze);
                Part(hinge, "Top", new Vector3(0f, 3.15f, dir * w * 0.5f), new Vector3(0.06f, 0.08f, w), bronze);
                Part(hinge, "PushBar", new Vector3(-0.05f, 1.05f, dir * w * 0.55f), new Vector3(0.04f, 0.04f, w * 0.7f), new Color(0.75f, 0.74f, 0.7f));
                return hinge;
            }
            doorL = Leaf("FrontDoorL", -1.2f, 1f);
            doorR = Leaf("FrontDoorR", 1.2f, -1f);
            // the teller counter's glass, clear: the clerk is seen through it
            var counterGlass = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(counterGlass.GetComponent<Collider>());
            counterGlass.name = "CounterGlass";
            counterGlass.transform.position = new Vector3(17.5f, 1.85f, 1.95f);
            counterGlass.transform.localScale = new Vector3(11f, 1.4f, 1f);
            counterGlass.GetComponent<Renderer>().material = new Material(Shader.Find("Sprites/Default")) { color = new Color(0.8f, 0.82f, 0.86f, 0.14f) };
            for (int i = 0; i < 3; i++)                                               // a few glints across it
            {
                var gl = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(gl.GetComponent<Collider>());
                gl.transform.position = new Vector3(13.2f + i * 3.6f, 1.95f, 1.94f);
                gl.transform.rotation = Quaternion.Euler(0f, 0f, -30f);
                gl.transform.localScale = new Vector3(0.08f, 1.1f, 1f);
                gl.GetComponent<Renderer>().material = new Material(Shader.Find("Sprites/Default")) { color = new Color(1f, 1f, 1f, 0.18f) };
            }

            // the car across the road: its driver's door, which will open
            carDoor = new GameObject("CarDoorHinge").transform;
            carDoor.position = new Vector3(-6.0f + 1.0f, 0.65f, -25.75f);
            Part(carDoor, "CarDoor", new Vector3(-0.6f, 0f, 0f), new Vector3(1.2f, 0.9f, 0.05f), new Color(0.03f, 0.03f, 0.035f));
        }

        /// <summary>The velvet pouch the ring is in: a soft bag gathered at its neck, its drawstring round it.</summary>
        static Transform Pouch(Transform parent, Vector3 at)
        {
            var root = new GameObject("Pouch").transform;
            root.SetParent(parent, false);
            root.localPosition = at;
            root.localRotation = Quaternion.Euler(0f, 24f, 0f);
            root.localScale = Vector3.one * 1.3f;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var tri = new List<int>();
            // lying on its side a little: a full belly, drawn in to the neck, the mouth frilled open past the cord
            var bag = new[] { new Vector2(0.001f, 0.001f), new Vector2(0.034f, 0.002f), new Vector2(0.046f, 0.012f), new Vector2(0.047f, 0.024f), new Vector2(0.040f, 0.037f), new Vector2(0.026f, 0.047f),
                              new Vector2(0.013f, 0.054f), new Vector2(0.0095f, 0.060f), new Vector2(0.014f, 0.067f), new Vector2(0.021f, 0.074f), new Vector2(0.017f, 0.0745f), new Vector2(0.004f, 0.064f) };
            Turned(bag, 72, v, n, tri, (a, j, p) =>
            {
                float gather = Mathf.InverseLerp(2f, 7f, j);                    // the folds run up into the cord
                float f = 1f + gather * 0.16f * Mathf.Sin(a * 11f + Mathf.Sin(a * 3f) * 1.4f) + 0.05f * Mathf.Sin(a * 3f + j * 0.7f);
                return new Vector3(p.x * f * 1.08f + p.y * 0.25f, p.y * (1f + 0.05f * Mathf.Sin(a * 2f + 1f)), p.z * f);
            });
            Shaded("Velvet", root, v, n, tri, k => Color.Lerp(new Color(0.018f, 0.018f, 0.024f), new Color(0.34f, 0.34f, 0.4f), Mathf.Pow(k, 2.6f)));
            v = new List<Vector3>(); n = new List<Vector3>(); tri = new List<int>();
            var cord = new Vector2[9];
            for (int i = 0; i < cord.Length; i++) { float q = i * Mathf.PI * 2f / (cord.Length - 1); cord[i] = new Vector2(0.0115f + 0.0022f * Mathf.Cos(q), 0.0022f * Mathf.Sin(q)); }
            Turned(cord, 40, v, n, tri, null);
            Shaded("Cord", root, v, n, tri, k => Color.Lerp(new Color(0.12f, 0.12f, 0.12f), new Color(0.62f, 0.61f, 0.58f), k)).localPosition = new Vector3(0.015f, 0.06f, 0f);
            return root;
        }

        /// <summary>A section (x from the axis, y along it) turned round y; `each` may push a point about (its angle, its place in the section).</summary>
        static void Turned(Vector2[] section, int round, List<Vector3> v, List<Vector3> n, List<int> tri, System.Func<float, int, Vector3, Vector3> each)
        {
            int m = section.Length;
            for (int i = 0; i <= round; i++)
                for (int j = 0; j < m; j++)
                {
                    float a = i * Mathf.PI * 2f / round;
                    var p = new Vector3(section[j].x * Mathf.Cos(a), section[j].y, section[j].x * Mathf.Sin(a));
                    v.Add(each != null ? each(a, j, p) : p);
                    if (i < round && j < m - 1)
                    {
                        int k = i * m + j;
                        tri.AddRange(new[] { k, k + 1, k + m, k + 1, k + m + 1, k + m });
                    }
                }
            // each point's own facing, from its neighbours
            for (int i = 0; i <= round; i++)
                for (int j = 0; j < m; j++)
                {
                    int i0 = (i + round - 1) % round, i1 = (i + 1) % round;
                    var d1 = v[i1 * m + j] - v[i0 * m + j];
                    var d2 = v[i * m + Mathf.Min(j + 1, m - 1)] - v[i * m + Mathf.Max(j - 1, 0)];
                    n.Add(Vector3.Cross(d2, d1).normalized);
                }
        }

        /// <summary>A small thing with its light painted on (nothing here is lit): `tone` gives the colour for how much light a point
        /// gets, 0..1, from up and to the left.</summary>
        static Transform Shaded(string name, Transform parent, List<Vector3> v, List<Vector3> n, List<int> tri, System.Func<float, Color> tone)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var c = new List<Color>();
            var light = new Vector3(-0.45f, 0.8f, -0.4f).normalized;
            foreach (var q in n) c.Add(tone(Mathf.Clamp01(Vector3.Dot(q, light) * 0.5f + 0.5f)));
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v); mesh.SetColors(c); mesh.SetTriangles(tri, 0); mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            var solid = Resources.Load<Shader>("Shaders/Painted");
            r.material = new Material(solid != null ? solid : Shader.Find("Sprites/Default"));
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        void WearRing()
        {
            var hand = hero.body != null ? hero.body.Bone("fingers.L") ?? hero.body.Bone("hand.L") : null;
            if (hand == null || ringOnHand != null) return;
            // a band round his finger (it was a disc, right through it): its section turned, the gold's light and dark laid on it
            var v = new List<Vector3>(); var n = new List<Vector3>(); var tri = new List<int>();
            const int Round = 40;
            var section = new[] { new Vector2(0.88f, -0.3f), new Vector2(0.95f, -0.36f), new Vector2(1f, -0.24f), new Vector2(1.03f, 0f), new Vector2(1f, 0.24f), new Vector2(0.95f, 0.36f), new Vector2(0.88f, 0.3f) };
            Turned(section, Round, v, n, tri, null);
            ringOnHand = Shaded("Ring", hand, v, n, tri, k => Color.Lerp(new Color(0.36f, 0.24f, 0.10f), new Color(1f, 0.88f, 0.62f), Mathf.Pow(k, 1.3f)));
            // (his fingers lie across the hand, three rolls one on the next, each longer than it is deep: it goes round the outer one)
            ringOnHand.localPosition = new Vector3(0f, 0.042f, 0.004f);
            ringOnHand.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ringOnHand.localScale = new Vector3(0.0275f, 0.030f, 0.0345f);
        }

        // ---------------------------------------------------------------- beats the player plays

        float StreetLo() => -24.5f;

        /// <summary>Hand him over: hold to walk towards `toX` (or away, dir -1), at a walking pace,
        /// the camera following; back to the story when he gets there.</summary>
        /// <summary>The walks of the bank's lobby, the house and the park: a camera on rails beside him, the rooms going by behind (the fight's
        /// camera had him a hand high at the picture's bottom edge). It keeps to him, up a step with him, and looks further on the
        /// faster he goes. `ease`: seconds to come over from where the camera is (out of a fight); 0 cuts to it.</summary>
        System.Action SideDolly(int dir, float ease = 0f)
        {
            float lead = 0f, leadVel = 0f, y = hero.transform.position.y, yVel = 0f, t = 0f;
            var c = Camera.main;
            Vector3 from = c != null ? c.transform.position : Vector3.zero, fromLook = from + (c != null ? c.transform.forward * 5f : Vector3.forward);
            float fromFov = c != null ? c.fieldOfView : 38f;
            return () =>
            {
                t += StoryDt;
                lead = Mathf.SmoothDamp(lead, Mathf.Clamp(Mathf.Abs(hero.Velocity.x) * 0.28f, 0f, 1.3f), ref leadVel, 0.5f, Mathf.Infinity, StoryDt);
                y = Mathf.SmoothDamp(y, hero.transform.position.y, ref yVel, 0.25f, Mathf.Infinity, StoryDt);
                float x = hero.transform.position.x + dir * lead;
                Vector3 at = new Vector3(x - dir * 0.5f, y + 1.6f, -4.8f), look = new Vector3(x + dir * 0.25f, y + 1.02f, 0.4f);
                float k = ease > 0f && c != null ? Mathf.SmoothStep(0f, 1f, t / ease) : 1f;
                EndShot(Vector3.Lerp(from, at, k), Vector3.Lerp(fromLook, look, k), Mathf.Lerp(fromFov, 38f, k));
            };
        }

        IEnumerator PlayerWalk(float toX, float minX, float pace, string prompt, int dir = 1, System.Action frame = null)
        {
            float lo = dir > 0 ? Mathf.Min(minX, hero.transform.position.x - 0.5f) : toX - 0.4f;
            float hi = dir > 0 ? toX + 0.4f : hero.transform.position.x + 0.5f;
            hero.arenaMinX = lo; hero.arenaMaxX = hi;
            if (cam != null) { cam.SetBounds(lo - 3f, hi + 3f); cam.Scripted(Vector3.zero, Vector3.zero, 0f); }
            barsPx = 0f;
            hero.runSpeed = pace;
            hero.ScriptedPace = pace;                  // a hold moves at the scene's pace (walking, or running if it's that fast)
            // tap, then hold runs, as on any floor, and comes down to a walk for what waits at the end
            hero.ScriptedRunOK = true;
            hero.ScriptedMark = pace < 2.8f ? toX : float.NaN;      // (a chase doesn't slow up)
            walkRun = pace < 2.8f;                     // (said under the prompt, unless a plain hold runs already)
            hero.SetFacing(dir);
            hero.CineRelease();
            hero.NewWalk();
            walkTitle = prompt;
            float from = hero.transform.position.x;
            while (dir > 0 ? hero.transform.position.x < toX - 0.15f : hero.transform.position.x > toX + 0.15f)
            {
                if (hero.WalkBlocked && hero.WalkBlockDir == dir) break;               // held short of the mark (something in the way): the scene goes on
                float moved = Mathf.Abs(hero.transform.position.x - from);
                walkAlpha = Mathf.MoveTowards(walkAlpha, moved < 1.2f ? 1f : 0f, StoryDt * 2f);
                if (Time.unscaledTime > footAt && hero.Velocity.sqrMagnitude > 0.2f) { footAt = Time.unscaledTime + Mathf.Clamp(0.5f / hero.Velocity.magnitude, 0.27f, 0.6f); Sound.Play(Sfx.Footstep, 0.4f, hero.transform.position, 1.0f); }   // (half a metre a step)
                frame?.Invoke();
                yield return null;
            }
            walkAlpha = 0f;
            walkTitle = null;
            hero.ScriptedPace = 0f;
            hero.ScriptedRunOK = false;
            hero.ScriptedMark = float.NaN;
            walkRun = false;
            hero.runSpeed = runSpeed;
            hero.CineLock();
            barsPx = 92f;
            if (cam != null) cam.ClearBounds();
        }

        /// <summary>A few steps he takes on his own (the story walks him).</summary>
        IEnumerator PuppetWalk(float toX, float seconds, System.Action frame)
        {
            if (hero.body.Has("walk")) hero.body.Play("walk", 0.2f, true, 0.8f);
            var from = hero.transform.position;
            float t = 0f;
            while (t < seconds)
            {
                t += StoryDt;
                if (SkipNow) t = seconds;
                hero.CinePose(new Vector3(Mathf.Lerp(from.x, toX, t / seconds), 0f, 0f));
                frame();
                yield return null;
            }
            if (hero.body.Has("idle_loose")) hero.body.Play("idle_loose", 0.3f);
        }

        /// <summary>Wait for the player's tap (a finger, the mouse, any key), pressed after the prompt came up, the shot held.</summary>
        IEnumerator WaitTap(string title, string how, System.Action frame)
        {
            tapTitle = title; tapHow = how; tapAt = Time.unscaledTime;
            var gi = GestureInput.Instance;
            if (gi != null) gi.Flush();
            pointerWasDown = PointerDown();
            yield return null;
            bool done = false;
            while (!done)
            {
                // (a press made since the prompt came up, not the queue: a finger lifted from before it queued a command too;
                // a third of a second first, for the words to be there)
                if (ScTap() && Time.unscaledTime - tapAt > 0.3f) done = true;
                frame();
                yield return null;
            }
            Sound.Play(Sfx.Cloth, 0.4f, null, 1.3f);
            tapTitle = null;
            tapAt = -1f;
        }

        /// <summary>The clock strikes: `n` slow chimes in the hall.</summary>
        void Bell(int n)
        {
            for (int i = 0; i < n; i++) Sound.PlayLater(Sfx.MetalClang, 0.2f + i * 1.1f, 0.22f, new Vector3(13f, 9.6f, 15f));
        }

        void ShowTitle(string small, string big)
        {
            titleSmall = small; titleBig = big;
            bankUi = 6; bankUiAt = Time.unscaledTime;
        }

        // ---------------------------------------------------------------- what is drawn over the picture

        // how long each memory holds (tools/blender/render_memories.py and the sound use the same)
        static readonly float[] MemoryDur = { 2.8f, 2.8f, 2.6f, 2.6f, 2.6f, 2.4f, 2.6f, 5.6f };
        const float MemorySeconds = 24.0f;
        static float MemStart(int still) { float t = 0f; for (int i = 0; i < still; i++) t += MemoryDur[i]; return t; }
        // what she says in them: (which memory, how far in, the line, how long it shows)
        static readonly (int still, float at, string line, float secs)[] MemoryLines =
        {
            (0, 0.5f, "You're soaked! You'll catch a cold, you know.", 2.3f),
            (1, 1.3f, "Yes... YES!", 1.4f),
            (4, 0.5f, "Welcome home.", 1.9f),
            (7, 0.3f, "Hey... look at me. You're here now.", 2.6f),
            (7, 2.95f, "Promise me you'll always come home.", 2.6f),
        };
        string cardTitle = "THE HITMAN";

        void BankGUI(float w, float h)
        {
            float t = Time.unscaledTime - bankUiAt;
            var oldCapAlign = cap.alignment;
            int capSize = cap.fontSize, bigSize = big.fontSize;
            cap.alignment = TextAnchor.MiddleCenter;
            switch (bankUi)
            {
                case 6:   // the chapter's title over the street
                    {
                        float a = Mathf.Clamp01(t / 0.8f) * Mathf.Clamp01((4.4f - t) / 0.8f);
                        cap.fontSize = 22;
                        cap.normal.textColor = new Color(1f, 1f, 1f, 0.8f * a);
                        GUI.Label(new Rect(0, h * 0.36f, w, 30), Spaced(titleSmall), cap);
                        big.fontSize = 78;
                        big.normal.textColor = new Color(1f, 1f, 1f, a);
                        GUI.Label(new Rect(0, h * 0.36f + 30, w, 90), Spaced(titleBig), big);
                        Fill(new Rect(w * 0.5f - 110 * a, h * 0.36f + 122, 220 * a, 3), new Color(0.8f, 0.06f, 0.07f, a));
                        break;
                    }
                case 1: ScreenGUI(w, h, t); break;
                case 3: RingGUI(w, h, t); break;
                case 4: MemoryGUI(w, h, t); break;
                case 5: EnvelopeGUI(w, h, t); break;
                case 7: BookGUI(w, h, t); break;
                case 8: DeedGUI(w, h, t); break;
                case 9: HouseGUI(w, h, t); break;
            }
            PalmGUI(w, h);
            PromptsGUI(w, h);
            cap.alignment = oldCapAlign; cap.fontSize = capSize; big.fontSize = bigSize;
        }

        /// <summary>The player's prompts in a directed scene: walk (HOLD TO WALK), and tap.</summary>
        void PromptsGUI(float w, float h)
        {
            int bigSize = big.fontSize;
            if (walkTitle != null && walkAlpha > 0.01f)
            {
                prompt.normal.textColor = new Color(1f, 1f, 1f, 0.9f * walkAlpha);
                float py = walkRun ? Mathf.Min(h * 0.72f, h - subBottom - 94f) : h * 0.72f;      // (clear of a line of dialogue)
                GUI.Label(new Rect(0, py, w, 40), Spaced(walkTitle), prompt);
                if (walkRun) GUI.Label(new Rect(0, py + 34f, w, 40), Spaced("TAP, THEN HOLD, TO RUN"), prompt);
            }
            if (tapTitle != null)
            {
                float k = Mathf.Clamp01((Time.unscaledTime - tapAt) / 0.4f);
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
                big.fontSize = 54;
                big.normal.textColor = new Color(1f, 1f, 1f, k);
                GUI.Label(new Rect(0, h * 0.16f, w, 70), Spaced(tapTitle), big);
                Fill(new Rect(w * 0.5f - 70 * k, h * 0.16f + 68, 140 * k, 3), new Color(0.8f, 0.06f, 0.07f, k));
                prompt.normal.textColor = new Color(1f, 1f, 1f, (0.55f + 0.45f * pulse) * k);
                GUI.Label(new Rect(0, h * 0.16f + 80, w, 36), Spaced(tapHow), prompt);
                if (ring != null)
                {
                    float r = 34f + 10f * pulse;
                    var o = GUI.color;
                    GUI.color = new Color(1f, 1f, 1f, 0.6f * k);
                    GUI.DrawTexture(new Rect(w * 0.5f - r, h * 0.62f - r, r * 2f, r * 2f), ring);
                    GUI.color = o;
                }
            }
            big.fontSize = bigSize;
        }

        /// <summary>B8: the clerk's screen. A flag on the box, blinking red.</summary>
        void ScreenGUI(float w, float h, float t)
        {
            float a = Mathf.Clamp01(t / 0.3f);
            float bh = barsPx * (h / 720f);
            float sh = Mathf.Min(h - bh * 2f - 60f, 380f), sw = sh * 1.5f;
            var r = new Rect((w - sw) * 0.5f, (h - sh) * 0.5f, sw, sh);
            Fill(new Rect(r.x - 10, r.y - 10, r.width + 20, r.height + 20), new Color(0.03f, 0.03f, 0.035f, a));
            Fill(r, new Color(0.1f, 0.11f, 0.12f, a));
            float u = sh / 100f;
            cap.alignment = TextAnchor.MiddleLeft;
            cap.fontSize = Mathf.RoundToInt(4.6f * u);
            cap.normal.textColor = new Color(0.7f, 0.72f, 0.75f, a);
            GUI.Label(new Rect(r.x + 6 * u, r.y + 4 * u, sw, 8 * u), Spaced("MERIDIAN TRUST") + "   ·   VAULT ACCESS", cap);
            Fill(new Rect(r.x + 6 * u, r.y + 13 * u, sw - 12 * u, 0.4f * u), new Color(1f, 1f, 1f, 0.2f * a));
            cap.fontSize = Mathf.RoundToInt(6.4f * u);
            cap.normal.textColor = new Color(1f, 1f, 1f, a);
            GUI.Label(new Rect(r.x + 6 * u, r.y + 20 * u, sw, 10 * u), "BOX   417", cap);
            cap.fontSize = Mathf.RoundToInt(5f * u);
            GUI.Label(new Rect(r.x + 6 * u, r.y + 34 * u, sw, 8 * u), "HOLDER", cap);
            Fill(new Rect(r.x + 40 * u, r.y + 35.5f * u, 60 * u, 5f * u), new Color(0f, 0f, 0f, a));
            GUI.Label(new Rect(r.x + 6 * u, r.y + 46 * u, sw, 8 * u), "LAST ACCESS        11 YEARS", cap);
            bool on = Mathf.Repeat(t * 2.2f, 1f) < 0.62f;
            var flag = new Rect(r.x + 6 * u, r.y + 64 * u, sw - 12 * u, 18 * u);
            Fill(flag, new Color(0.75f, 0.06f, 0.06f, (on ? 0.95f : 0.4f) * a));
            cap.alignment = TextAnchor.MiddleCenter;
            cap.fontSize = Mathf.RoundToInt(6f * u);
            cap.normal.textColor = new Color(1f, 1f, 1f, a);
            GUI.Label(flag, Spaced("FLAG") + "  :  " + Spaced("NOTIFY ON ACCESS"), cap);
        }

        const int RingLights = 8;
        static Texture2D[] ringShots;

        /// <summary>His ring, photographed (tools/blender/build_ring.py): the same picture under a soft light in eight places.</summary>
        static Texture2D RingShot(int i)
        {
            if (ringShots == null) ringShots = new Texture2D[RingLights];
            if (ringShots[i] == null) ringShots[i] = Resources.Load<Texture2D>("Story/Props/Ring_" + (i + 1));
            return ringShots[i];
        }

        /// <summary>B15: the ring on its pouch's velvet, the words engraved inside the band; the light goes slowly round the gold
        /// (each picture fades into the next, which is what a light moving over does) as we lean in.</summary>
        void RingGUI(float w, float h, float t)
        {
            float a = Mathf.Clamp01(t / 0.6f);
            a = a * a * (3f - 2f * a);
            Fill(new Rect(0, 0, w, h), new Color(0.012f, 0.012f, 0.014f, 0.97f * a));
            float ih = h * Mathf.Lerp(1.0f, 1.09f, Mathf.SmoothStep(0f, 1f, t / 7f)), iw = ih * 1.5f;
            var r = new Rect((w - iw) * 0.5f, h * 0.47f - ih * 0.5f, iw, ih);
            float at = Mathf.SmoothStep(0f, 1f, (t - 0.3f) / 6f) * (RingLights - 1);
            int i = Mathf.Min((int)at, RingLights - 2);
            var o = GUI.color;
            Texture2D from = RingShot(i), to = RingShot(i + 1);
            GUI.color = new Color(1f, 1f, 1f, a);
            if (from != null) GUI.DrawTexture(r, from);
            GUI.color = new Color(1f, 1f, 1f, a * (at - i));
            if (to != null) GUI.DrawTexture(r, to);
            GUI.color = o;
        }

        /// <summary>B16: the memory. Soft white stills of their wedding and their life, slowly
        /// pushing in and dissolving one into the next.</summary>
        void MemoryGUI(float w, float h, float t)
        {
            int count = MemoryDur.Length;
            if (memories == null)
            {
                memories = new Texture2D[count];
                for (int i = 0; i < count; i++) memories[i] = Resources.Load<Texture2D>($"Story/Memories/wed_{i + 1}");
            }
            float a = Mathf.Clamp01(t / 0.8f) * Mathf.Clamp01((MemorySeconds - t) / 0.8f);
            Fill(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, a));
            for (int i = 0; i < count; i++)
            {
                float per = MemoryDur[i];
                float lt = t - MemStart(i);
                float ka = Mathf.Clamp01((lt + 0.6f) / 0.9f) * Mathf.Clamp01((per + 0.6f - lt) / 0.9f);
                if (ka <= 0f || memories[i] == null) continue;
                float zoom = 1.04f + 0.08f * Mathf.Clamp01(lt / per);
                float iw = w * zoom, ih = iw * 9f / 16f;
                if (ih < h * zoom) { ih = h * zoom; iw = ih * 16f / 9f; }
                var o = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, ka * a);
                GUI.DrawTexture(new Rect((w - iw) * 0.5f, (h - ih) * 0.5f, iw, ih), memories[i]);
                // the soft glow of remembering
                GUI.color = new Color(1f, 1f, 1f, 0.16f * ka * a);
                if (vig != null) GUI.DrawTexture(new Rect(-w * 0.1f, -h * 0.1f, w * 1.2f, h * 1.2f), disc);
                GUI.color = o;
            }
            if (vig != null) { var o = GUI.color; GUI.color = new Color(0f, 0f, 0f, 0.6f * a); GUI.DrawTexture(new Rect(-w * 0.05f, -h * 0.05f, w * 1.1f, h * 1.1f), vig); GUI.color = o; }
        }

        /// <summary>B19: the letter, in his own hand, to his lawyer, to be read once he's dead; the cash behind it.</summary>
        void EnvelopeGUI(float w, float h, float t)
        {
            float a = Mathf.Clamp01(t / 0.45f);
            float bh = barsPx * (h / 720f);
            float eh = Mathf.Min(h - bh * 2f - 80f, 330f), ew = eh * 1.75f;
            var r = new Rect((w - ew) * 0.5f, (h - eh) * 0.5f - 10f, ew, eh);
            // the cash, fanned out behind
            for (int i = 0; i < 3; i++)
            {
                var n = new Rect(r.x + ew * 0.55f + i * 14f, r.y - eh * 0.18f + i * 8f, ew * 0.42f, eh * 0.4f);
                Fill(n, new Color(0.62f - i * 0.04f, 0.63f - i * 0.04f, 0.6f - i * 0.04f, a));
                Fill(new Rect(n.x + n.width * 0.42f, n.y, n.width * 0.08f, n.height), new Color(0.3f, 0.3f, 0.3f, a));     // the band
            }
            Fill(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(0.1f, 0.1f, 0.1f, a));
            Fill(r, new Color(0.86f, 0.85f, 0.82f, a));
            Fill(new Rect(r.x, r.y, r.width, 2), new Color(0.6f, 0.6f, 0.58f, a));
            if (hand == null) hand = Resources.Load<Font>("Fonts/PermanentMarker-Regular");
            var style = new GUIStyle(sub) { font = hand != null ? hand : sub.font, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            // a line of it: its middle and its letters' height (parts of the paper's height), written at `at` seconds
            void Line(string words, float mid, float size, float at)
            {
                style.fontSize = Mathf.RoundToInt(eh * size);
                style.normal.textColor = new Color(0.1f, 0.1f, 0.12f, a * Mathf.Clamp01((t - at) / 0.8f));
                GUI.Label(new Rect(r.x, r.y + eh * (mid - 0.1f), ew, eh * 0.2f), words, style);
            }
            Line("TO MY LAWYER", 0.13f, 0.075f, 0.4f);
            Line("If you're reading this, I'm dead.", 0.32f, 0.085f, 1.2f);
            Line("Give the book to the police.", 0.48f, 0.085f, 2.2f);
            Line("They'll come for E.", 0.64f, 0.085f, 3.2f);
            Line("Get them out.", 0.84f, 0.125f, 4.2f);
        }

        /// <summary>B19b: the deed to the house: a legal paper, its address, the registry's stamp, and two names signed at
        /// the foot of it, hers and his.</summary>
        void DeedGUI(float w, float h, float t)
        {
            float a = Mathf.Clamp01(t / 0.45f);
            float bh = barsPx * (h / 720f);
            float ph = Mathf.Min(h - bh * 2f - 60f, 370f), pw = ph * 1.32f;
            var r = new Rect((w - pw) * 0.5f, (h - ph) * 0.5f - 6f + (1f - a) * 24f, pw, ph);
            var ink = new Color(0.1f, 0.1f, 0.12f, a);
            Fill(new Rect(r.x + 6, r.y + 8, r.width, r.height), new Color(0f, 0f, 0f, 0.5f * a));
            Fill(r, new Color(0.84f, 0.83f, 0.78f, a));
            // a double rule round it, and the folds it has lain in for years
            var b1 = new Rect(r.x + pw * 0.025f, r.y + pw * 0.025f, pw * 0.95f, ph - pw * 0.05f);
            Border(b1, 2f, new Color(0.25f, 0.25f, 0.26f, a));
            Border(new Rect(b1.x + 5, b1.y + 5, b1.width - 10, b1.height - 10), 1f, new Color(0.25f, 0.25f, 0.26f, 0.7f * a));
            for (int i = 1; i < 3; i++)
            {
                Fill(new Rect(r.x, r.y + ph * i / 3f, pw, 1.5f), new Color(0f, 0f, 0f, 0.16f * a));
                Fill(new Rect(r.x, r.y + ph * i / 3f + 1.5f, pw, 1.5f), new Color(1f, 1f, 1f, 0.3f * a));
            }
            // its heading and its lines of small print
            int capWas = cap.fontSize, bigWas = big.fontSize;
            big.fontSize = Mathf.RoundToInt(ph * 0.1f);
            big.normal.textColor = ink;
            GUI.Label(new Rect(r.x, r.y + ph * 0.055f, pw, ph * 0.13f), Spaced("DEED OF PROPERTY"), big);
            for (int i = 0; i < 3; i++)
                Fill(new Rect(r.x + pw * 0.12f, r.y + ph * (0.215f + i * 0.04f), pw * (i == 2 ? 0.5f : 0.76f), 2f), new Color(0f, 0f, 0f, 0.28f * a));
            cap.fontSize = Mathf.RoundToInt(ph * 0.042f);
            cap.normal.textColor = new Color(0.3f, 0.3f, 0.31f, a);
            GUI.Label(new Rect(r.x, r.y + ph * 0.345f, pw, ph * 0.06f), Spaced("THE HOUSE KNOWN AS"), cap);
            big.fontSize = Mathf.RoundToInt(ph * 0.165f);
            GUI.Label(new Rect(r.x, r.y + ph * 0.39f, pw, ph * 0.2f), "14 ALDER LANE", big);
            for (int i = 0; i < 2; i++)
                Fill(new Rect(r.x + pw * 0.12f, r.y + ph * (0.625f + i * 0.04f), pw * (i == 1 ? 0.44f : 0.76f), 2f), new Color(0f, 0f, 0f, 0.28f * a));
            // the registry's stamp
            var sc = new Vector2(r.x + pw * 0.5f, r.y + ph * 0.8f);
            float sr = ph * 0.105f;
            var m0 = GUI.matrix;
            GUIUtility.RotateAroundPivot(-12f, (Vector2)GUI.matrix.MultiplyPoint3x4(sc));
            DrawRing(sc, sr, new Color(0.3f, 0.3f, 0.33f, 0.75f * a));
            cap.fontSize = Mathf.RoundToInt(ph * 0.032f);
            cap.normal.textColor = new Color(0.3f, 0.3f, 0.33f, 0.8f * a);
            GUI.Label(new Rect(sc.x - sr * 1.5f, sc.y - ph * 0.03f, sr * 3f, ph * 0.06f), "REGISTERED", cap);
            GUI.matrix = m0;
            // signed: her name, and his, a scrawl nobody could read
            if (hand == null) hand = Resources.Load<Font>("Fonts/PermanentMarker-Regular");
            var style = new GUIStyle(sub) { font = hand != null ? hand : sub.font, fontSize = Mathf.RoundToInt(ph * 0.085f), alignment = TextAnchor.LowerCenter, wordWrap = false };
            var pen = new Color(0.08f, 0.08f, 0.12f, a);
            style.normal.textColor = pen;
            float sy = r.y + ph * 0.86f, sw = pw * 0.24f;
            GUI.Label(new Rect(r.x + pw * 0.66f, sy - ph * 0.14f, sw, ph * 0.14f), "Elena", style);
            var sx = r.x + pw * 0.115f;
            for (int i = 0; i < Scrawl.Length - 1; i++)
                Stroke(new Vector2(sx + Scrawl[i].x * sw * 0.8f, sy - Scrawl[i].y * ph * 0.1f), new Vector2(sx + Scrawl[i + 1].x * sw * 0.8f, sy - Scrawl[i + 1].y * ph * 0.1f), ph * 0.009f, pen);
            Fill(new Rect(r.x + pw * 0.09f, sy, sw, 1.5f), new Color(0f, 0f, 0f, 0.5f * a));
            Fill(new Rect(r.x + pw * 0.66f, sy, sw, 1.5f), new Color(0f, 0f, 0f, 0.5f * a));
            cap.fontSize = capWas; big.fontSize = bigWas;
        }

        static readonly Vector2[] Scrawl =
        {
            new Vector2(0f, 0.2f), new Vector2(0.1f, 0.95f), new Vector2(0.16f, 0.15f), new Vector2(0.27f, 0.6f), new Vector2(0.33f, 0.2f),
            new Vector2(0.44f, 0.5f), new Vector2(0.5f, 0.22f), new Vector2(0.62f, 0.42f), new Vector2(0.7f, 0.25f), new Vector2(1f, 0.55f),
        };

        static void Border(Rect r, float th, Color c)
        {
            Fill(new Rect(r.x, r.y, r.width, th), c);
            Fill(new Rect(r.x, r.yMax - th, r.width, th), c);
            Fill(new Rect(r.x, r.y, th, r.height), c);
            Fill(new Rect(r.xMax - th, r.y, th, r.height), c);
        }

        /// <summary>A pen stroke from a to b, its ends a little over so the next one joins it.</summary>
        static void Stroke(Vector2 a, Vector2 b, float th, Color c)
        {
            var d = b - a;
            var m0 = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, (Vector2)GUI.matrix.MultiplyPoint3x4(a));
            Fill(new Rect(a.x - th * 0.4f, a.y - th * 0.5f, d.magnitude + th * 0.8f, th), c);
            GUI.matrix = m0;
        }

        const float HouseSeconds = 4.4f;

        /// <summary>The day they moved in, come back (the memory's fifth still): the view goes to the door and her face under it, and the number on
        /// its plate, blank the first time he remembered it, comes up: 14.</summary>
        void HouseGUI(float w, float h, float t)
        {
            if (houseTex == null) houseTex = Resources.Load<Texture2D>("Story/Memories/wed_5");
            var tex = houseTex;
            Fill(new Rect(0, 0, w, h), Color.black);
            if (tex == null) return;
            float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 3.2f)), zoom = Mathf.Lerp(1.05f, 1.8f, u);
            float iw = w * zoom, ih = iw * 9f / 16f;
            if (ih < h * zoom) { ih = h * zoom; iw = ih * 16f / 9f; }
            // the plate over the door, on the picture; the view slides so it comes to the middle, never past the picture's edge
            var plate = new Rect(0.6325f, 0.215f, 0.062f, 0.055f);
            float x = Mathf.Clamp(w * 0.5f - Mathf.Lerp(0.5f, plate.center.x - 0.05f, u) * iw, w - iw, 0f);
            float y = Mathf.Clamp(h * 0.5f - Mathf.Lerp(0.5f, plate.center.y + 0.14f, u) * ih, h - ih, 0f);
            GUI.DrawTexture(new Rect(x, y, iw, ih), tex);
            int bigWas = big.fontSize;
            big.fontSize = Mathf.RoundToInt(ih * plate.height * 0.95f);
            big.normal.textColor = new Color(0.1f, 0.1f, 0.11f, Mathf.Clamp01((t - 1.3f) / 0.9f));
            float grow = ih * 0.03f;                                      // (the label's own box a little over the plate: nothing clipped)
            GUI.Label(new Rect(x + plate.x * iw - grow, y + plate.y * ih - grow, plate.width * iw + grow * 2f, plate.height * ih + grow * 2f), "14", big);
            big.fontSize = bigWas;
            if (vig != null) { var o = GUI.color; GUI.color = new Color(0f, 0f, 0f, 0.6f); GUI.DrawTexture(new Rect(-w * 0.05f, -h * 0.05f, w * 1.1f, h * 1.1f), vig); GUI.color = o; }
            Fill(new Rect(0, 0, w, h), new Color(1f, 1f, 1f, 0.8f * Mathf.Clamp01(1f - t / 0.3f)));        // in on a white flash
        }
    
        // ---------------------------------------------------------------- story v2: the palm, the faces, the book

        float palmScan, palmAt = -1f, bookPage;
        Texture2D houseTex;

        /// <summary>The palm scanner as he holds his hand on it: a pale bar sweeping down the glass,
        /// the outline of a hand, ACCEPTED when it's done.</summary>
        void PalmGUI(float w, float h)
        {
            if (palmScan <= 0.001f || palmAt < 0f) return;
            float s = Mathf.Min(h * 0.3f, 200f);
            var r = new Rect(w - s - 40f, h * 0.5f - s * 0.65f, s, s * 1.3f);
            Fill(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(0f, 0f, 0f, 0.7f));
            Fill(r, new Color(0.12f, 0.13f, 0.14f, 0.9f));
            // the hand: a palm and four fingers and a thumb, drawn in light
            var hc = new Color(0.8f, 0.85f, 0.9f, 0.35f + 0.5f * palmScan);
            Fill(new Rect(r.x + s * 0.28f, r.y + s * 0.62f, s * 0.44f, s * 0.46f), hc);
            for (int i = 0; i < 4; i++) Fill(new Rect(r.x + s * (0.29f + i * 0.11f), r.y + s * (0.22f + (i == 1 || i == 2 ? -0.04f : 0f)), s * 0.08f, s * 0.42f), hc);
            Fill(new Rect(r.x + s * 0.12f, r.y + s * 0.7f, s * 0.18f, s * 0.08f), hc);
            float y = r.y + r.height * Mathf.Repeat(Time.unscaledTime * 0.8f, 1f);
            Fill(new Rect(r.x, y, r.width, 2f), new Color(1f, 1f, 1f, 0.8f));
            Fill(new Rect(r.x, r.yMax + 8, r.width * palmScan, 4), new Color(0.8f, 0.06f, 0.07f));
            cap.alignment = TextAnchor.MiddleCenter;
            cap.normal.textColor = Color.white;
            GUI.Label(new Rect(r.x, r.yMax + 16, r.width, 24), palmScan >= 0.999f ? Spaced("ACCEPTED") : Spaced("READING"), cap);
            cap.alignment = TextAnchor.MiddleLeft;
        }

        /// <summary>The black book open on the table: his own hand, a name, a date, a sum and "V." on
        /// every line. Dragging turns the page.</summary>
        void BookGUI(float w, float h, float t)
        {
            float a = Mathf.Clamp01(t / 0.45f);
            float bh = barsPx * (h / 720f);
            float ph = Mathf.Min(h - bh * 2f - 70f, 360f), pw = ph * 0.74f;
            var left = new Rect(w * 0.5f - pw, (h - ph) * 0.5f, pw, ph);
            var right = new Rect(w * 0.5f, (h - ph) * 0.5f, pw, ph);
            Fill(new Rect(left.x - 10, left.y - 8, pw * 2f + 20, ph + 16), new Color(0.03f, 0.03f, 0.035f, a));       // the black cover
            if (hand == null) hand = Resources.Load<Font>("Fonts/PermanentMarker-Regular");
            var style = new GUIStyle(sub) { font = hand != null ? hand : sub.font, fontSize = Mathf.RoundToInt(ph * 0.042f), alignment = TextAnchor.MiddleLeft };
            string[][] pages =
            {
                new[] { "03.02  K. ADLER  ·  the docks  ·  40  ·  V.", "17.04  R. MOSS  ·  Hotel Lark  ·  25  ·  V.", "09.06  T. VANCE  ·  his car  ·  30  ·  V.", "22.08  S. ORLOV  ·  the bridge  ·  50  ·  V.", "11.11  P. KANE  ·  the opera  ·  35  ·  V.", "30.12  M. HOLT  ·  at home  ·  20  ·  V." },
                new[] { "14.01  D. GRAY  ·  the station  ·  45  ·  V.", "02.03  L. FINCH  ·  the casino  ·  60  ·  V.", "19.05  A. STROM  ·  the yard  ·  30  ·  V.", "28.07  J. LOWE  ·  his office  ·  40  ·  V.", "06.09  E. NASH  ·  the river  ·  25  ·  V.", "41 — I'M OUT." },
            };
            for (int side = 0; side < 2; side++)
            {
                var r = side == 0 ? left : right;
                Fill(r, new Color(0.84f, 0.83f, 0.79f, a));
                int pg = side == 0 ? 0 : 1;
                if (side == 1 && bookPage < 0.5f) pg = 0;
                for (int i = 0; i < 6; i++)
                {
                    Fill(new Rect(r.x + pw * 0.06f, r.y + ph * (0.14f + i * 0.13f) + ph * 0.06f, pw * 0.88f, 1f), new Color(0.6f, 0.6f, 0.62f, 0.5f * a));
                    bool last = pages[pg][i].StartsWith("41");
                    style.normal.textColor = last ? new Color(0.62f, 0.05f, 0.06f, a) : new Color(0.1f, 0.1f, 0.12f, a);
                    if (side == 0 && pg == 0 || side == 1) GUI.Label(new Rect(r.x + pw * 0.07f, r.y + ph * (0.14f + i * 0.13f), pw * 0.9f, ph * 0.08f), pages[side == 0 ? 0 : (bookPage < 0.5f ? 0 : 1)][i], style);
                }
            }
            // the page, turning
            if (bookPage > 0.02f && bookPage < 0.98f)
            {
                float k = bookPage;
                float x = Mathf.Lerp(right.xMax, left.x, k);
                Fill(new Rect(Mathf.Min(x, w * 0.5f), right.y, Mathf.Abs(w * 0.5f - x), ph), new Color(0.92f, 0.91f, 0.88f, a));
                Fill(new Rect(x - 2, right.y, 4, ph), new Color(0f, 0f, 0f, 0.25f * a));
            }
            Fill(new Rect(w * 0.5f - 1, left.y, 2, ph), new Color(0f, 0f, 0f, 0.4f * a));               // the spine
        }
    }
}
