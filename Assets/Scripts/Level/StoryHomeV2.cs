using System.Collections;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>CHAPTER 3 · HOME, the story v2 beats (docs/story/story_v2.md): Harrow's card and Elena's
    /// note on the hall table, the photo of V behind the family photo (flash 2: "I'm out, Voss."),
    /// the walkie-talkie missing from Maya's shelf, and the kitchen chair: three questions for Silas,
    /// his father's call, the scalpel, and "...Silas? Silas!"</summary>
    public partial class StoryIntro
    {
        float hallCardAt = -1f, vPhotoAt = -1f, homeFlashAt = -1f, phoneAt = -1f, cutAt = -1f;
        Texture2D vPhotoTex, homeFlashTex;
        string phoneName = "V.";

        static Vector3 FindPos(string name, Vector3 fallback)
        {
            var g = GameObject.Find(name);
            return g != null ? g.transform.position : fallback;
        }

        // ---------------------------------------------------------------- the hall table

        IEnumerator HallCard()
        {
            var card = FindPos("HarrowCard", new Vector3(6.3f, 0.92f, 3.3f));
            System.Func<float, CineCam.Shot> shot = u => CineCam.DollyIn(card, new Vector3(0.15f, -0.6f, 1f), u, 2.2f, 1.2f, 36f);
            yield return Move(1.8f, shot);
            StartCoroutine(HoldWhile(() => scAsk != ScAsk.None, () => Cine(shot(1f))));
            yield return TapThings(new[] { card }, new[] { "THE HALL TABLE" }, i => null);
            Sound.Play(Sfx.Cloth, 0.5f, card, 1.5f);
            hallCardAt = Time.unscaledTime;
            yield return Hold(1.4f, () => Cine(shot(1f)));
            Say("YOU", "\"Detective Harrow. Organised Crime.\"", 2.6f);
            yield return Hold(2.8f, () => Cine(shot(1f)));
            Say("YOU", "And a note... her hand.", 2.0f);
            yield return Hold(2.2f, () => Cine(shot(1f)));
            Say("HER", "\"He came again. Says you'd be safe if you talk. Call him?\"", 3.4f);
            yield return Hold(3.6f, () => Cine(shot(1f)));
            hallCardAt = -1f;
            Say("YOU", "...Someone came asking about me. That's why.", 2.8f);
            yield return Hold(3.0f, () => Cine(new CineCam.Shot(HeroHead() + new Vector3(0.6f, 0.05f, -1.1f), HeroHead(), 30f)));
        }

        // ---------------------------------------------------------------- the photo of V

        IEnumerator PhotoOfV()
        {
            // he turns the family photo over: another, older one tucked behind it
            yield return DragTo("TURN IT OVER", Vector2.left, p => { if (p > 0.5f && vPhotoAt < 0f) { vPhotoAt = Time.unscaledTime; photoAt = -1f; Sound.Play(Sfx.Cloth, 0.5f, null, 1.6f); } });
            if (vPhotoAt < 0f) { vPhotoAt = Time.unscaledTime; photoAt = -1f; }
            Sound.Play(Sfx.Piano, 0.5f, null, 0.8f);
            yield return RealWait(1.4f);
            Say("YOU", "Another photo, behind it.", 2.0f);
            yield return RealWait(2.2f);
            Say("YOU", "...Me. Twenty, maybe.", 2.2f);
            yield return RealWait(2.4f);
            Say("YOU", "And him. The coat.", 2.0f);
            yield return RealWait(2.2f);
            Say("YOU", "\"To my best student. — V.\"", 2.6f);
            Sound.Play(Sfx.Heartbeat, 0.8f);
            yield return RealWait(2.8f);
            // flash 2: his office, years ago; the gun on the desk
            yield return HomeFlash("Story/Flash/voss_1", 3.0f, "YOU", "I'm out, Voss.");
            Say("YOU", "...Voss.", 1.8f);
            yield return RealWait(2.0f);
            Say("YOU", "You raised me.", 2.0f);
            yield return RealWait(2.2f);
            Say("YOU", "And I walked out. Six years ago...", 2.6f);
            yield return RealWait(2.8f);
            Say("YOU", "...For her.", 2.0f);                                      // (Maya is six: the last line of the letter's "them")
            yield return RealWait(2.4f);
            Say("YOU", "And the boy behind you... who's he?", 2.6f);
            yield return RealWait(2.8f);
            vPhotoAt = -1f;
        }

        IEnumerator HomeFlash(string still, float secs, string who, string line)
        {
            homeFlashTex = Resources.Load<Texture2D>(still);
            Sound.Play(Sfx.FlashCut, 0.9f);
            Sound.Play(Sfx.Tinnitus, 0.4f);
            homeFlashAt = Time.unscaledTime;
            if (who != null) Say(who, line, secs);
            yield return RealWait(secs);
            homeFlashAt = -1f;
            Sound.Play(Sfx.FlashCut, 0.6f);
        }

        // ---------------------------------------------------------------- her shelf

        IEnumerator ShelfWalkie()
        {
            // the walkie left on her shelf (PlaceShelfWalkie: the game's model on its outline in the dust, its twin's
            // clean outline beside it); the close-up is on the walkie, 7 cm up
            if (shelfWalkie == null) PlaceShelfWalkie();
            var w = shelfWalkie != null ? shelfWalkie.position : ShelfWalkieSpot;
            var wLook = w + Vector3.up * 0.07f;
            System.Func<float, CineCam.Shot> shot = u => CineCam.DollyIn(wLook, new Vector3(-0.3f, -0.2f, 1f), u, 2.0f, 1.0f, 34f);
            yield return Move(1.6f, shot);
            StartCoroutine(HoldWhile(() => scAsk != ScAsk.None, () => Cine(shot(1f))));
            yield return TapThings(new[] { wLook }, new[] { "HER SHELF" }, i => null);
            Sound.Play(Sfx.Static, 0.25f, w, 1.8f);
            Say("YOU", "Walkie-talkies. A pair... and one's gone.", 2.8f);
            yield return Hold(3.0f, () => Cine(shot(1f)));
            Say("YOU", "She took one with her.", 2.2f);
            yield return Hold(2.4f, () => Cine(shot(1f)));

            // he goes to it: past the toy chest (x 15.15-16.05, z 3.45-3.95 under the shelf) to its right, square to
            // the wall, the walkie just over his left shoulder (the shelf is above it: his left hand is the near one)
            var from = hero.transform.position;
            var stand = new Vector3(w.x + 0.08f, from.y, 3.68f);
            var via = new Vector3(w.x + 0.23f, from.y, 2.2f);                          // round the rocking horse (x 16.7-17.6, z 2.7-2.9)
            System.Action onShelf = () => Cine(new CineCam.Shot(new Vector3(15.6f, w.y + 0.25f, 3.15f), Vector3.Lerp(wLook, HeroHead(), 0.35f), 36f));
            hero.body.Play("walk", 0.2f, true, 0.9f);
            yield return StrollPath(hero, hero.CinePose, new[] { via, stand }, 1.1f, p => from.y, true,
                () => Cine(new CineCam.Shot(new Vector3(17.6f, from.y + 1.6f, 0.9f), Vector3.Lerp(HeroHead(), wLook, 0.5f), 44f)));
            hero.LookAtXZ(hero.transform.position + Vector3.forward);
            hero.body.Play(hero.body.Has("idle_loose") ? "idle_loose" : "idle", 0.3f);
            var rig = PuppetRig.On(hero.body);
            var walkie = shelfWalkie;
            if (rig != null && rig.L.hand != null && walkie != null)
            {
                // the reach: his wrist to the walkie's grip (the lower half of its body), a hand's breadth short of it
                // so the palm closes on it; the elbow out and down; he leans in a little
                var grip = walkie.TransformPoint(HandProp.WalkieGrip);
                System.Func<Vector3> reach = () =>
                {
                    var sh = rig.L.upper != null ? rig.L.upper.position : hero.transform.position + Vector3.up;
                    return grip - (grip - sh).normalized * 0.045f;
                };
                System.Func<Vector3> elbowOut = () => Vector3.down - Vector3.Cross(Vector3.up, rig.Forward) * 0.5f;
                rig.L.To(reach, elbowOut, 1.8f);
                rig.chestNod = 6f;
                rig.LookTowards(w, 40f);
                rig.nod = -8f;
                yield return Hold(0.75f, onShelf);
                // he takes it: into his palm (HandProp), turned from how it stood to how it is held, over half a second
                var held = WalkieInHand(walkie, hero.body, rig.L.hand, 1f, false);
                if (held != null)
                {
                    var aim = held.aim;
                    float t0 = Time.time;
                    held.aim = () => Quaternion.Slerp(ShelfWalkieTurn, aim(), Mathf.SmoothStep(0f, 1f, (Time.time - t0) / 0.5f));
                    float rate = held.turnRate;
                    held.turnRate = 0f;
                    held.Place(0f);
                    held.turnRate = rate;
                }
                Sound.Play(Sfx.Cloth, 0.3f, w, 1.9f);
                yield return Hold(0.35f, onShelf);
                // back before his chest, the screen tipped up to him; he turns from the wall to look at it
                rig.L.To(() =>
                {
                    var c = rig.Chest;
                    var side = Vector3.Cross(Vector3.up, rig.Forward);                    // his right
                    return (c != null ? c.position : hero.transform.position + Vector3.up) + rig.Forward * 0.24f + Vector3.down * 0.06f - side * 0.04f;
                }, elbowOut, 2.4f);
                rig.chestNod = 0f;
                rig.turn = 0f;
                rig.nod = 14f;
                yield return Hold(0.5f, onShelf);
            }
            var faceRoom = hero.transform.position + new Vector3(-0.3f, 0f, -1f);
            var d0 = hero.transform.right;
            System.Func<CineCam.Shot> onHim = () =>
            {
                var f = hero.transform.right; f.y = 0f; f.Normalize();
                var side = Vector3.Cross(Vector3.up, f);
                var look = HeroHead() + Vector3.down * 0.32f;
                return new CineCam.Shot(look + f * 1.25f - side * 0.4f + Vector3.up * 0.05f, look, 34f);
            };
            yield return Move(0.6f, u => onHim(), u =>
            {
                var d1 = faceRoom - hero.transform.position; d1.y = 0f;
                hero.LookAtXZ(hero.transform.position + Vector3.Slerp(d0, d1.normalized, Mathf.SmoothStep(0f, 1f, u)));
            });
            hero.LookAtXZ(faceRoom);
            Say("YOU", "Then I'll keep the other.", 2.2f);
            yield return Hold(2.4f, () => Cine(onHim()));
            // into his coat: the hand in under the lapel, the cloth, and it's gone
            if (rig != null)
            {
                rig.L.To(() =>
                {
                    var c = rig.Chest;
                    var side = Vector3.Cross(Vector3.up, rig.Forward);
                    return (c != null ? c.position : hero.transform.position + Vector3.up) + rig.Forward * 0.09f + Vector3.down * 0.04f + side * 0.06f;
                }, () => Vector3.down - Vector3.Cross(Vector3.up, rig.Forward) * 0.4f, 3.2f);
                rig.nod = 0f;
                yield return Hold(0.4f, () => Cine(onHim()));
            }
            if (walkie != null)
            {
                var hp = walkie.GetComponent<HandProp>();
                if (hp != null) Destroy(hp);
                walkie.gameObject.SetActive(false);
            }
            Sound.Play(Sfx.Cloth, 0.6f, hero.Chest, 1.3f);
            if (rig != null) rig.L.Off(2.5f);
            yield return Hold(0.8f, () => Cine(onHim()));
            // the shelf: two clean outlines in the dust now
            yield return Hold(1.6f, () => Cine(new CineCam.Shot(w + new Vector3(-0.45f, 0.35f, -0.75f), w + new Vector3(-0.06f, 0.02f, 0f), 30f)));
            // and back into the middle of her room
            hero.body.Play("walk", 0.2f, true, 0.9f);
            yield return StrollPath(hero, hero.CinePose, new[] { via, from }, 1.1f, p => from.y, true,
                () => Cine(new CineCam.Shot(new Vector3(17.6f, from.y + 1.6f, -1.6f), HeroHead() + Vector3.down * 0.3f, 44f)), 1);
            hero.body.Play(hero.body.Has("idle_loose") ? "idle_loose" : "idle", 0.3f);
        }

        // ---------------------------------------------------------------- the kitchen chair

        /// <summary>The top of the kitchen chair's seat, and where his wrists are tied, behind its back.</summary>
        const float ChairSeat = 0.34f;
        static readonly Vector3 ChairWrists = new Vector3(29.49f, 0.45f, 0.9f);
        SeatHold cleanerSeat;

        /// <summary>Silas in the chair: held on its seat (SeatHold: the clip alone rode him up and down in it), his hands
        /// round behind its back.</summary>
        void SitCleaner()
        {
            if (cleaner == null || cleaner.body == null) return;
            cleaner.TakeKnife();                       // (started from the checkpoint, he hasn't been disarmed yet)
            cleanerSeat = SeatHold.On(cleaner.body, ChairSeat, 0f);
            var rig = PuppetRig.On(cleaner.body);
            if (rig == null) return;
            rig.L.To(() => ChairWrists + Vector3.back * 0.045f, () => Vector3.back + Vector3.right * 0.3f, 100f);
            rig.R.To(() => ChairWrists + Vector3.forward * 0.045f, () => Vector3.forward + Vector3.right * 0.3f, 100f);
            rig.L.weight = rig.R.weight = 1f;
            rig.nod = 0f;
        }

        /// <summary>The scalpel that was taped under the seat: a flat steel handle, the short blade (+z the point).</summary>
        static Transform MakeScalpel()
        {
            var t = new GameObject("Scalpel").transform;
            var steel = Flat(new Color(0.62f, 0.64f, 0.68f));
            var edge = Flat(new Color(0.95f, 0.96f, 0.98f));
            Bit(t, PrimitiveType.Cube, new Vector3(0f, 0f, 0.02f), new Vector3(0.016f, 0.008f, 0.14f), steel);
            Bit(t, PrimitiveType.Cube, new Vector3(0f, 0f, 0.12f), new Vector3(0.022f, 0.004f, 0.07f), edge);
            Bit(t, PrimitiveType.Cube, new Vector3(-0.005f, 0f, 0.165f), new Vector3(0.012f, 0.004f, 0.024f), edge);
            return t;
        }

        IEnumerator ChairTalk(Transform ch, System.Func<Vector3> cHead, Vector3 two)
        {
            System.Action overShoulder = () => Cine(new CineCam.Shot(new Vector3(26.9f, 1.6f, -1.05f), cHead() + Vector3.left * 0.25f, 36f));
            System.Action onSilas = () => Cine(new CineCam.Shot(new Vector3(30.1f, 0.95f, -1.3f), cHead(), 30f));
            System.Action onYou = () => Cine(new CineCam.Shot(HeroHead() + new Vector3(0.7f, -0.05f, -1.0f), HeroHead(), 30f));
            var sRig = cleaner != null ? PuppetRig.On(cleaner.body) : null;
            Say("YOU", "Look at me.", 1.6f);
            yield return Hold(1.1f, overShoulder);
            if (sRig != null) { sRig.headRate = 2.2f; sRig.nod = -16f; }                 // his head comes up
            yield return Hold(0.7f, overShoulder);
            Say("THE CLEANER", "Go on, then. You taught me this too.", 2.6f, ch);
            yield return Hold(2.8f, onSilas);
            // three questions; one stays unasked
            var asked = new bool[4];
            string[] q = { "\"Where is my daughter?\"", "\"Why Elena?\"", "\"Who are you?\"", "\"Why are you still here?\"" };
            for (int round = 0; round < 3; round++)
            {
                var opts = new System.Collections.Generic.List<string>();
                var map = new System.Collections.Generic.List<int>();
                for (int i = 0; i < 4; i++) if (!asked[i]) { opts.Add(q[i]); map.Add(i); }
                StartCoroutine(HoldWhile(() => scAsk != ScAsk.None, overShoulder));
                yield return ChooseFrom(opts.ToArray());
                int pick = map[chosen];
                asked[pick] = true;
                Say("YOU", q[pick].Trim('"'), 2.0f);
                yield return Hold(2.2f, onYou);
                switch (pick)
                {
                    case 0:
                        Say("THE CLEANER", "Alive. She's leverage. That's all you get.", 2.8f, ch);
                        yield return Hold(3.0f, onSilas);
                        break;
                    case 1:
                        Say("THE CLEANER", "He said bring her. ...I didn't feel like it.", 3.0f, ch);
                        yield return Hold(3.2f, onSilas);
                        Say("THE CLEANER", "Every day of my life it was you. \"He'd have done it cleaner.\"", 3.4f, ch);
                        yield return Hold(3.6f, onSilas);
                        Say("THE CLEANER", "So I did it cleaner.", 2.0f, ch);
                        Sound.Play(Sfx.Heartbeat, 0.8f);
                        yield return Hold(2.4f, onYou);
                        break;
                    case 2:
                        Say("THE CLEANER", "You don't even remember me.", 2.2f, ch);
                        yield return Hold(2.4f, onSilas);
                        Say("THE CLEANER", "...Of course you don't. Nobody ever remembers the son.", 3.0f, ch);
                        yield return Hold(3.2f, onSilas);
                        break;
                    case 3:
                        Say("THE CLEANER", "He sent me back to mop up my own mess. Like a dog.", 3.0f, ch);
                        yield return Hold(3.2f, onSilas);
                        Say("THE CLEANER", "Then the Driver called. Said you were coming home. Why not finish it myself?", 3.6f, ch);
                        yield return Hold(3.8f, onSilas);
                        break;
                }
            }
            // the phone on the table: V. (the kitchen island's worktop, its front edge at z 1.7, top 0.985: a real
            // phone lying there, not a shot of the air between the two of them)
            var phonePos = new Vector3(28.4f, 0.991f, 1.85f);
            if (homePhone != null)
            {
                homePhone.SetParent(null, true);
                homePhone.position = phonePos;
                homePhone.rotation = Quaternion.LookRotation(Vector3.down, Quaternion.Euler(0f, 18f, 0f) * Vector3.right);   // face up
                homePhone.gameObject.SetActive(true);
            }
            Sound.Play(Sfx.PhoneBuzz, 1f, phonePos);
            phoneAt = Time.unscaledTime;
            phoneName = "V.";
            System.Action onPhone = () => Cine(new CineCam.Shot(phonePos + new Vector3(-0.1f, 0.55f, -0.5f), phonePos, 30f));
            yield return Hold(1.4f, onPhone);
            Say("THE CLEANER", "...That'll be my father.", 2.2f, ch);
            yield return Hold(2.2f, onSilas);
            StartCoroutine(HoldWhile(() => scAsk != ScAsk.None, () => { onPhone(); if (Random.value < 0.02f) Sound.Play(Sfx.PhoneBuzz, 0.6f, phonePos); }));
            yield return SwipeTo("ANSWER IT", 2, 0f);
            phoneAt = -1f;
            Sound.Play(Sfx.PhoneClick, 0.8f);
            Sound.MusicStop(1f);
            // (cut) he has it at his ear, turned away from the chair to take it: the flex let go, a phone's stand (not
            // a fighter's guard), the Cleaner now behind him (so BEHIND YOU is true)
            DropFlex();
            hero.LookAtXZ(hero.transform.position + new Vector3(-0.3f, 0f, -1f));
            hero.body.Play(hero.body.Has("talk_walkie") ? "talk_walkie" : "idle_loose", 0f);
            if (homePhone != null) homePhone.gameObject.SetActive(false);
            System.Action phoneClose = () => Cine(new CineCam.Shot(HeroHead() + new Vector3(-0.55f, -0.02f, -0.75f), HeroHead(), 26f));
            phoneClose();
            yield return null;                                                     // the pose in place before the phone goes in his hand
            PhoneToHand();
            Say("PHONE", "Silas? Is it done?", 2.2f);
            yield return Hold(2.6f, phoneClose);
            yield return Hold(1.2f, phoneClose);
            Say("PHONE", "...Ah. It's you.", 2.0f);
            yield return Hold(2.2f, phoneClose);
            Say("PHONE", "Hello, son.", 1.8f);
            Sound.Play(Sfx.Heartbeat, 0.7f);
            yield return Hold(2.2f, phoneClose);
            Say("PHONE", "A detective at your door... you know what that looks like to me.", 3.4f);
            yield return Hold(3.6f, phoneClose);
            Say("PHONE", "I'm sorry about Elena. That was never the plan.", 3.0f);
            yield return Hold(3.2f, phoneClose);
            Say("PHONE", "Maya's safe. Bring me the book, and you can take her home.", 3.4f);
            yield return Hold(3.2f, phoneClose);
            // behind him: the hand finds the scalpel taped under the seat
            // and he comes up off the chair's back with it, time running down to almost nothing: it holds there, the blade
            // creeping in, until the player turns on him (it used to run on by itself after a second and a half)
            float reach = 0f;
            var scalpel = MakeScalpel();
            if (sRig != null && sRig.L.hand != null)
            {
                var wrist0 = ChairWrists + Vector3.back * 0.045f;
                sRig.nod = -8f;
                sRig.L.To(() =>
                {
                    // out from behind the back, round its side, and up in at him
                    var c = sRig.Chest != null ? sRig.Chest.position : cleaner.Chest;
                    var f = sRig.Forward;
                    var p1 = new Vector3(29.34f, 0.5f, 0.42f);
                    var p2 = c + f * (0.44f + 0.12f * Mathf.Max(0f, reach - 1f)) + Vector3.up * 0.16f + Vector3.back * 0.12f;
                    float u = Mathf.Clamp01(reach);
                    return Vector3.Lerp(Vector3.Lerp(wrist0, p1, u), Vector3.Lerp(p1, p2, u), u);
                }, () => Vector3.back + Vector3.right * 0.4f + Vector3.down * 0.5f, 100f);
                HandProp.Hold(scalpel, sRig.L.hand, cleaner.body.Bone("fingers.L"), Vector3.zero, () => Quaternion.LookRotation(sRig.Forward + Vector3.up * 0.3f, Vector3.back));
            }
            if (cleanerSeat != null) { cleanerSeat.struggle = 0f; cleanerSeat.leanRate = 8f; cleanerSeat.lean = 24f; }
            Sound.Play(Sfx.Knife, 0.9f, cHead());
            Sound.Play(Sfx.SlowmoIn, 0.6f);
            var tc = TimeController.Instance;
            float behind = 0f;
            StartCoroutine(HoldWhile(() => scAsk != ScAsk.None, () =>
            {
                behind += StoryDt;
                float k = Mathf.SmoothStep(0f, 1f, behind / 1.3f);
                reach = k + 0.6f * (1f - Mathf.Exp(-Mathf.Max(0f, behind - 1.1f) * 0.12f));
                if (tc != null) tc.CineScale = Mathf.Lerp(0.6f, 0.04f, k);
                var s = new CineCam.Shot(new Vector3(28.6f, 1.12f, -2.2f), new Vector3(28.5f, 0.82f, 0.75f), 36f);
                s.pos += Sway(0.006f, 0.5f, 11f);
                Cine(s);
            }));
            yield return SwipeTo("BEHIND YOU", 1, 0f);
            if (tc != null) tc.CineScale = 1f;
            // one move: the reflex he can't remember learning (round to the chair, under the white flash); the phone
            // goes from his hand to the floor
            cutAt = Time.unscaledTime;
            Sound.Play(Sfx.PunchHeavy, 1f, cHead());
            Sound.Play(Sfx.Bone, 0.9f, cHead());
            if (InkFx.Instance != null) InkFx.Instance.ImpactFlash(0.08f);
            if (cleaner != null) hero.LookAtXZ(cleaner.transform.position);
            hero.body.Play(hero.body.Has("gyaku_zuki") ? "gyaku_zuki" : "idle", 0.03f);
            if (cleaner != null)
            {
                // the blow rocks him back over the chair, and he goes limp in it (from a third of a second into sit_slump:
                // it starts from the jolt's pose); his arm drops, the scalpel with it
                cleaner.PuppetPlay("sit_slump", 0.25f);
                cleaner.body.Seek(0.33f);
                cleaner.EyesShut = true;
                if (cleanerSeat != null) { cleanerSeat.lean = 0f; cleanerSeat.leanRate = 5f; cleanerSeat.breath = 0f; cleanerSeat.struggle = 0f; cleanerSeat.Rock(16f); }
                if (sRig != null)
                {
                    sRig.nod = 0f;
                    sRig.L.Off(3.5f);
                }
            }
            {
                var hp = scalpel.GetComponent<HandProp>();
                if (hp != null) DestroyImmediate(hp);
                scalpel.position = new Vector3(28.72f, 0.004f, 0.42f);
                scalpel.rotation = Quaternion.Euler(0f, 250f, 0f);
                Sound.PlayLater(Sfx.Shell, 0.3f, 0.5f, scalpel.position);
            }
            Sound.Play(Sfx.DeathBreath, 0.8f, cHead());
            var floorPhone = new Vector3(28.25f, 0.0055f, 0.12f);                 // by his feet, clear of the bleach (a prop at 28.6)
            if (homePhone != null)
            {
                homePhone.SetParent(null, true);
                homePhone.position = floorPhone;
                homePhone.rotation = Quaternion.LookRotation(Vector3.down, Quaternion.Euler(0f, -35f, 0f) * Vector3.right);
                homePhone.gameObject.SetActive(true);
            }
            yield return Hold(1.2f, () => Cine(CineCam.Roll(new Vector3(28.4f, 1.3f, -3.4f), two, 1f, 0f, -9f, 36f)));
            if (hero.body.Has("idle_loose")) hero.body.Play("idle_loose", 0.5f);    // the fist comes down (a one-shot holds its last frame)
            // the phone on the floor, the line still open
            Sound.Play(Sfx.Crate, 0.4f, floorPhone, 1.6f);
            System.Action onFloor = () => Cine(new CineCam.Shot(floorPhone + new Vector3(-0.35f, 0.25f, -0.45f), floorPhone, 30f));
            phoneAt = Time.unscaledTime; phoneName = "CALL CONNECTED";
            yield return Hold(1.0f, onFloor);
            Say("PHONE", "...Silas?", 1.6f);
            yield return Hold(2.0f, onFloor);
            Say("PHONE", "Silas!", 1.4f);
            yield return Hold(2.6f, onFloor);
            yield return Hold(1.6f, onFloor);
            Say("PHONE", "...Bring me the book. Then we're even.", 3.0f);
            yield return Hold(3.2f, onFloor);
            Sound.Play(Sfx.PhoneClick, 0.7f);
            phoneAt = -1f;
            yield return Hold(1.0f, onFloor);
            Say("YOU", "...Silas.", 1.6f);
            yield return Hold(1.8f, onYou);
            Say("YOU", "Your son.", 1.8f);
            yield return Move(3.4f, u => CineCam.DollyOut(HeroHead(), new Vector3(0.5f, -0.1f, 1f), u, 1.4f, 4.6f, 34f));
        }

        /// <summary>The phone into his right hand at his ear (talk_walkie holds the hand there): its screen (-z) to his
        /// face, its length along the hand (forearm to hand), then carried by the hand bone. Posed from where the bones
        /// are in the world, not from the bone's own axes.</summary>
        void PhoneToHand()
        {
            if (homePhone == null || hero.body == null) return;
            var hand = hero.body.Bone("hand.R");
            var fore = hero.body.Bone("forearm.R");
            if (hand == null) return;
            var face = head != null ? head.position : hero.transform.position + Vector3.up * 1.5f;
            var toFace = face - hand.position;
            var along = fore != null ? hand.position - fore.position : Vector3.up;
            if (toFace.sqrMagnitude < 1e-6f || along.sqrMagnitude < 1e-6f) return;
            toFace.Normalize();
            along.Normalize();
            homePhone.SetParent(null, true);
            homePhone.position = hand.position + toFace * 0.035f + along * 0.03f;
            homePhone.rotation = Quaternion.LookRotation(-toFace, along);
            homePhone.SetParent(hand, true);
            homePhone.gameObject.SetActive(true);
        }

        // ---------------------------------------------------------------- on screen

        void HomeV2GUI(float w, float h)
        {
            if (markerFont == null) markerFont = Resources.Load<Font>("Fonts/PermanentMarker-Regular");
            if (hallCardAt > 0f)
            {
                float a = Mathf.Clamp01((Time.unscaledTime - hallCardAt) / 0.4f);
                Fill(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.5f * a));
                // the card: crisp, printed
                float cw = Mathf.Min(w * 0.36f, 380f), chh = cw * 0.57f;
                var c = new Rect(w * 0.5f - cw - 20f, h * 0.5f - chh * 0.6f, cw, chh);
                Fill(new Rect(c.x - 3, c.y - 3, c.width + 6, c.height + 6), new Color(0f, 0f, 0f, 0.7f * a));
                Fill(c, new Color(0.93f, 0.93f, 0.91f, a));
                cap.alignment = TextAnchor.MiddleCenter;
                cap.fontSize = Mathf.RoundToInt(chh * 0.1f);
                cap.normal.textColor = new Color(0.15f, 0.15f, 0.17f, a);
                GUI.Label(new Rect(c.x, c.y + chh * 0.1f, cw, chh * 0.16f), Spaced("CITY POLICE"), cap);
                cap.fontSize = Mathf.RoundToInt(chh * 0.15f);
                cap.normal.textColor = new Color(0.05f, 0.05f, 0.06f, a);
                GUI.Label(new Rect(c.x, c.y + chh * 0.34f, cw, chh * 0.2f), "DET. J. HARROW", cap);
                cap.fontSize = Mathf.RoundToInt(chh * 0.09f);
                cap.normal.textColor = new Color(0.3f, 0.3f, 0.32f, a);
                GUI.Label(new Rect(c.x, c.y + chh * 0.56f, cw, chh * 0.14f), Spaced("ORGANISED CRIME"), cap);
                GUI.Label(new Rect(c.x, c.y + chh * 0.74f, cw, chh * 0.14f), "555 0117", cap);
                cap.alignment = TextAnchor.MiddleLeft;
                cap.fontSize = 20;
                // the note: her hand
                float nw = cw * 0.95f, nh = nw * 0.7f;
                var n = new Rect(w * 0.5f + 20f, h * 0.5f - nh * 0.5f, nw, nh);
                var m0 = GUI.matrix;
                GUIUtility.RotateAroundPivot(3f, (Vector2)GUI.matrix.MultiplyPoint3x4(n.center));
                Fill(new Rect(n.x - 3, n.y - 3, n.width + 6, n.height + 6), new Color(0f, 0f, 0f, 0.6f * a));
                Fill(n, new Color(0.86f, 0.85f, 0.8f, a));
                var st = new GUIStyle(sub) { font = markerFont != null ? markerFont : sub.font, fontSize = Mathf.RoundToInt(nh * 0.1f), alignment = TextAnchor.MiddleLeft, wordWrap = true };
                st.normal.textColor = new Color(0.1f, 0.1f, 0.13f, a * Mathf.Clamp01((Time.unscaledTime - hallCardAt - 2.5f) / 0.8f));
                GUI.Label(new Rect(n.x + nw * 0.08f, n.y + nh * 0.06f, nw * 0.86f, nh * 0.88f), "He came again.\nSays you'd be safe if you talk.\nCall him?\n          — E.", st);
                GUI.matrix = m0;
            }
            if (vPhotoAt > 0f)
            {
                if (vPhotoTex == null) vPhotoTex = Resources.Load<Texture2D>("Story/Memories/vphoto");
                float t0 = Time.unscaledTime - vPhotoAt;
                float a = Mathf.Clamp01(t0 / 0.5f);
                Fill(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.6f * a));
                float ph = Mathf.Min(h * 0.56f, 360f), pw = ph * 1.5f;
                var m0 = GUI.matrix;
                GUIUtility.RotateAroundPivot(2f, (Vector2)GUI.matrix.MultiplyPoint3x4(new Vector2(w * 0.5f, h * 0.46f)));
                var r = new Rect((w - pw) * 0.5f, h * 0.46f - ph * 0.5f, pw, ph);
                Fill(new Rect(r.x - 12, r.y - 12, r.width + 24, r.height + 56), new Color(0.8f, 0.78f, 0.72f, a));      // an older, yellowed border
                var o = GUI.color;
                GUI.color = new Color(0.95f, 0.92f, 0.86f, a);
                if (vPhotoTex != null) GUI.DrawTexture(r, vPhotoTex, ScaleMode.ScaleAndCrop);
                else Fill(r, new Color(0.3f, 0.3f, 0.3f, a));
                GUI.color = o;
                var st = new GUIStyle(sub) { font = markerFont != null ? markerFont : sub.font, fontSize = Mathf.RoundToInt(ph * 0.075f), alignment = TextAnchor.MiddleCenter };
                st.normal.textColor = new Color(0.12f, 0.12f, 0.14f, a * Mathf.Clamp01((t0 - 5.5f) / 0.8f));
                GUI.Label(new Rect(r.x, r.yMax + 6, pw, 40), "To my best student.  — V.", st);
                GUI.matrix = m0;
            }
            if (homeFlashAt > 0f && homeFlashTex != null)
            {
                float t0 = Time.unscaledTime - homeFlashAt;
                Fill(new Rect(0, 0, w, h), Color.black);
                if (Mathf.Repeat(t0 * 6f, 1f) > 0.07f && t0 > 0.05f)
                {
                    float zoom = 1.06f + 0.04f * t0;
                    float jx = (Mathf.PerlinNoise(t0 * 9f, 0.2f) - 0.5f) * 14f, jy = (Mathf.PerlinNoise(0.6f, t0 * 9f) - 0.5f) * 10f;
                    float iw = w * zoom, ih = iw * 9f / 16f;
                    if (ih < h * zoom) { ih = h * zoom; iw = ih * 16f / 9f; }
                    GUI.DrawTexture(new Rect((w - iw) * 0.5f + jx, (h - ih) * 0.5f + jy, iw, ih), homeFlashTex);
                }
            }
            if (flashAt > 0f)
            {
                cap.alignment = TextAnchor.MiddleCenter;
                cap.normal.textColor = new Color(1f, 1f, 1f, 0.7f);
                GUI.Label(new Rect(0, h * 0.08f, w, 30), Spaced("WHAT HAPPENED HERE"), cap);
                cap.alignment = TextAnchor.MiddleLeft;
            }
            if (phoneAt > 0f)
            {
                float t0 = Time.unscaledTime - phoneAt;
                float a = Mathf.Clamp01(t0 / 0.3f);
                float ph = Mathf.Min(h * 0.5f, 320f), pw = ph * 0.5f;
                var r = new Rect(w - pw - 50f, (h - ph) * 0.5f, pw, ph);
                Fill(new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 12), new Color(0.02f, 0.02f, 0.025f, a));
                Fill(r, new Color(0.08f, 0.09f, 0.1f, a));
                float pulse = 0.5f + 0.5f * Mathf.Sin(t0 * 6f);
                DrawRing(new Vector2(r.center.x, r.y + ph * 0.32f), pw * 0.22f + pulse * 6f, new Color(1f, 1f, 1f, 0.4f * a));
                big.fontSize = Mathf.RoundToInt(ph * 0.12f);
                big.normal.textColor = new Color(1f, 1f, 1f, a);
                GUI.Label(new Rect(r.x, r.y + ph * 0.24f, pw, ph * 0.16f), phoneName, big);
                big.fontSize = 72;
                cap.alignment = TextAnchor.MiddleCenter;
                cap.fontSize = Mathf.RoundToInt(ph * 0.05f);
                cap.normal.textColor = new Color(1f, 1f, 1f, 0.7f * a);
                GUI.Label(new Rect(r.x, r.y + ph * 0.5f, pw, ph * 0.08f), phoneName == "V." ? Spaced("INCOMING CALL") : Spaced("ON THE FLOOR"), cap);
                cap.alignment = TextAnchor.MiddleLeft;
                cap.fontSize = 20;
            }
            if (cutAt > 0f && Time.unscaledTime - cutAt < 0.12f) Fill(new Rect(0, 0, w, h), Color.white);
        }
    }
}
