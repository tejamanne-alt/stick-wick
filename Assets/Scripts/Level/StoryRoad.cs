using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using SKey = UnityEngine.InputSystem.Key;
#endif

namespace ProjectInk
{
    /// <summary>CHAPTER 5 · THE ROAD (docs/story/story_v2.md): the drive up Kessel Hill in the Handler's
    /// car, the storm building, about four minutes, no fighting. Only him, and her voice on the walkie
    /// on the empty seat beside him: the hot chocolate, counting the thunder, "Are you a bad man?", the
    /// music box song sung wrong, the battery. Then the last hairpin, the floodlights, and the truth: with
    /// the book out of the box, Voss doesn't need him alive any more. It was never a trade.
    ///
    /// The car drives nose first along RoadDrive's curve (RoadBuilder gives it clean pivots: RoadCar on the
    /// road, RoadCarBody on its springs, rolling out of the bends and diving as it brakes, the wheels rolling
    /// and the front pair steering). The cabin, him and the walkie ride in the body, so every shot inside is
    /// filmed in the car's own frame (RoadShots) with the hill going past the windows.
    ///
    /// Camera: a high wide of the hairpins; the car into the first bend; inside, his hands on the wheel, the
    /// insert on the walkie, the "two-shot of nobody" (him and the walkie on the empty seat, framed as if she
    /// were there), a slow push-in on his face, his eyes' view down the road; the strike over the car on the
    /// hill; the last hairpin from above; the fortress filling the windscreen; over his shoulder; and the last
    /// shot from low behind the parked car, him walking up the road into its headlights under the fortress.</summary>
    public partial class StoryIntro
    {
        /// <summary>TEST: 0 the start, 1 the thunder, 2 "are you a bad man?", 3 the battery, 4 the last hairpin.</summary>
        public static int RoadFrom;

        Transform roadCar, carBody, carInterior, wiperL, wiperR, seatWalkie, batteryPip, walkieLcd;
        readonly Transform[] wheelSteer = new Transform[4], wheelSpin = new Transform[4];
        readonly Transform[] searchlights = new Transform[2];
        float roadTitleAt = -1f;
        // the drive: where the car is along the road (m), how fast, where this part of the chapter lets it go
        float carDist, carSpeed, driveTo, carAccel, carRoll, carPitch, wheelAngle, lastSpeed;
        bool seated;

        void BeginRoad()
        {
            phase = Phase.Road;
            HeadWound.Chapter = 3;
            AttachRibbon();
            roadCar = Find("RoadCar");
            carBody = Find("RoadCarBody");
            carInterior = Find("CarInterior");
            wiperL = Find("WiperL");
            wiperR = Find("WiperR");
            string[] wn = { "FL", "FR", "RL", "RR" };
            for (int i = 0; i < 4; i++) { wheelSteer[i] = Find("RoadCarWheel" + wn[i]); wheelSpin[i] = Find("RoadCarWheel" + wn[i] + "_Spin"); }
            for (int i = 0; i < 2; i++) searchlights[i] = Find("Searchlight" + i);
            if (carBody == null) carBody = roadCar;          // an older build of the scene: no springs
            // the storm, building: far lightning, the wind (dry: the rain holds off until the roof, StoryFinale.TheRain)
            FortProps();
            storm = true;
            nextStrike = Time.unscaledTime + 4f;
            Sound.Ambience(0.25f, 0.4f, 1800f);                    // inside a car: the wind, muffled
            Sound.Music("storm", 0.35f, true, 3f);
            // the walkie on the passenger seat, stood leaning on the backrest, facing the dash: it rides in the cabin
            seatWalkie = MakeWalkie("SeatWalkie");
            var cab = carInterior != null ? carInterior : carBody;
            if (cab != null)
            {
                seatWalkie.SetParent(cab, false);
                seatWalkie.localPosition = RoadShots.SeatWalkiePos;
                seatWalkie.localRotation = Quaternion.Euler(RoadShots.SeatWalkieEuler);
            }
            // the battery light, in the status LED's bezel (blinks in 5.7), and the screen's backlight (her voice)
            batteryPip = WalkiePip(seatWalkie, 0.0055f);
            batteryPip.gameObject.SetActive(false);
            walkieLcd = WalkieBacklight(seatWalkie);
            int from = RoadFrom;
            RoadFrom = 0;
            carDist = 0f;
            DriveTo(RoadShots.D51From, RoadShots.D51To);
            StartCoroutine(Road(from));
        }

        // ---------------------------------------------------------------- the car

        /// <summary>This part of the chapter drives from `from` (called on a cut: the car is put there, at the speed for
        /// the road) on towards `to`, where it eases to a stop if the talk runs long.</summary>
        void DriveTo(float from, float to)
        {
            carDist = from;
            carSpeed = lastSpeed = RoadDrive.Cruise(from);
            carAccel = 0f;
            driveTo = Mathf.Max(to, carDist);
        }

        /// <summary>The car, every frame: along the curve at a speed for the bend ahead, braking for the end of
        /// its stretch; the body rolling out of the bend and pitching as it brakes or pulls away, a little road
        /// in it; the wheels turning, the front pair steering into the bend.</summary>
        void Drive(float dt)
        {
            if (roadCar == null || dt <= 0f) return;
            float left = driveTo - carDist;
            float want = RoadDrive.Cruise(carDist);
            bool last = driveTo >= RoadDrive.Length - 0.05f;
            want = Mathf.Min(want, last ? Mathf.Sqrt(2f * 1.3f * Mathf.Max(0f, left)) : Mathf.Max(0.8f, 0.8f + left * 0.16f));
            if (left <= 0.01f) want = 0f;
            carSpeed = Mathf.MoveTowards(carSpeed, want, (want > carSpeed ? 1.4f : 2.4f) * dt);
            carDist = Mathf.Min(driveTo, carDist + carSpeed * dt);
            carAccel = Mathf.Lerp(carAccel, (carSpeed - lastSpeed) / dt, 1f - Mathf.Exp(-4f * dt));
            lastSpeed = carSpeed;
            var pos = RoadDrive.Sample(carDist, out var heading, out float k);
            roadCar.position = pos;
            roadCar.rotation = Quaternion.LookRotation(heading, Vector3.up) * Quaternion.Euler(0f, -90f, 0f);   // its nose (+x) along the road
            // the body on its springs
            float roll = Mathf.Clamp(-carSpeed * carSpeed * k * RoadShots.RollPerG, -4f, 4f);
            float pitch = Mathf.Clamp(carAccel * RoadShots.PitchPerAccel, -2.5f, 2.5f);
            carRoll = Mathf.Lerp(carRoll, roll, 1f - Mathf.Exp(-5f * dt));
            carPitch = Mathf.Lerp(carPitch, pitch, 1f - Mathf.Exp(-5f * dt));
            if (carBody != null && carBody != roadCar)
            {
                float rough = Mathf.Clamp01(carSpeed / 4f);
                float bump = (Mathf.PerlinNoise(carDist * 0.9f, 0.37f) - 0.5f) * 0.014f * rough;
                carBody.localPosition = new Vector3(0f, bump, 0f);
                carBody.localRotation = Quaternion.Euler(carRoll + (Mathf.PerlinNoise(carDist * 0.7f, 3.1f) - 0.5f) * 0.6f * rough, 0f, carPitch);
            }
            // the wheels: rolling, the front pair steering (left is towards +z: a negative turn about y)
            wheelAngle = Mathf.Repeat(wheelAngle + carSpeed * dt / RoadPlan.WheelRadius * Mathf.Rad2Deg, 360f);
            float steer = carSpeed > 0.05f ? -Mathf.Atan(2f * RoadPlan.WheelHubX * k) * Mathf.Rad2Deg : 0f;
            for (int i = 0; i < 4; i++)
            {
                if (wheelSteer[i] != null) wheelSteer[i].localRotation = Quaternion.Euler(0f, i < 2 ? steer : 0f, 0f);
                if (wheelSpin[i] != null) wheelSpin[i].localRotation = Quaternion.AngleAxis(-wheelAngle, Vector3.forward);
            }
        }

        /// <summary>At the wheel. The walkie is on the seat beside him before the call and after it; he's seen to take it
        /// (TakeWalkie) and to put it back (PutWalkie), and through the call it never leaves his left hand: before him while he
        /// listens, up at his mouth while he talks (`talking`). A radio is held, and its key pressed, to talk; and it once
        /// changed places, hand to seat, on every cut.
        /// He rides in the driver's seat, posed in the car body's frame every frame (UpdateRoad).</summary>
        void SeatHero(bool talking)
        {
            hero.CinePuppet();
            hero.SetFacing(1);
            seated = true;
            PlaceSeated();
            string clip = hero.body.Has("sit_drive") ? "sit_drive" : hero.body.Has("sit_bound") ? "sit_bound" : "idle";
            if (hero.body.CurrentName != clip) hero.body.Play(clip, 0.25f);
            walkieUpWant = talking && WalkieHeld ? 1f : 0f;
        }

        // Everything the walkie does is these two, eased every frame: how far he's leant over to the seat with his hand on it
        // there (0..1), and how far it's up at his mouth (0..1). The hand and the walkie's turn follow from them: no jumps.
        float seatLean, seatLeanWant, walkieUp, walkieUpWant;

        bool WalkieHeld => seatWalkie != null && seatWalkie.GetComponent<HandProp>() != null;
        Transform RoadCab => carInterior != null ? carInterior : carBody;
        Quaternion SeatWalkieTurn => (RoadCab != null ? RoadCab.rotation : Quaternion.identity) * Quaternion.Euler(RoadShots.SeatWalkieEuler);

        /// <summary>Where his left wrist goes: before him, up at his mouth, or at the walkie on the seat.</summary>
        Vector3 WalkieWrist(PuppetRig rig)
        {
            var held = Vector3.Lerp(CarPt(RoadShots.HoldWrist), WalkieTalkHand(MouthOf(hero.body, rig.Forward, 1f), rig.Forward), Mathf.SmoothStep(0f, 1f, walkieUp));
            // (at the seat: his palm, 2.8 cm on from the wrist, round its grip)
            var grip = CarPt(RoadShots.SeatWalkiePos) + SeatWalkieTurn * HandProp.WalkieGrip;
            var seat = grip - (grip - rig.L.upper.position).normalized * 0.028f;
            return Vector3.Lerp(held, seat, Mathf.SmoothStep(0f, 1f, seatLean));
        }

        void ArmToWalkie(PuppetRig rig, float rate) => rig.L.To(() => WalkieWrist(rig), () => ElbowOut(rig, rig.L, 0.5f), rate);

        /// <summary>The walkie into his left hand (HandProp: in the palm after the arm IK every frame, real size; its battery pip
        /// and its screen go with it), turned as it stood on the seat while his hand's there.</summary>
        void WalkieInHisHand()
        {
            if (seatWalkie == null || hero == null || hero.body == null || WalkieHeld) return;
            var hand = hero.body.Bone("hand.L");
            var rig = PuppetRig.On(hero.body);
            if (hand == null || rig == null) return;
            HandProp hp = null;
            hp = HandProp.Hold(seatWalkie, hand, hero.body.Bone("fingers.L"), HandProp.WalkieGrip, () =>
            {
                var f = rig.Forward;
                float up = Mathf.SmoothStep(0f, 1f, walkieUp), lean = Mathf.SmoothStep(0f, 1f, seatLean);
                // listening: held by its foot, upright, its face half to him and half to the empty seat
                var left = Vector3.Cross(f, Vector3.up);
                var listen = Quaternion.LookRotation(f * 0.6f - left * 0.8f - Vector3.up * 0.2f, Vector3.up + f * 0.1f);
                if (hp != null) hp.grip = Vector3.Lerp(new Vector3(0f, 0.012f, 0f), HandProp.WalkieGrip, Mathf.Max(up, lean));
                return Quaternion.Slerp(Quaternion.Slerp(listen, HandProp.WalkieAtMouth(f), up), SeatWalkieTurn, lean);
            });
            if (hp != null) hp.turnRate = 0f;                         // (eased by the two above; a lag of its own would trail the car's turns)
        }

        /// <summary>He leans across, takes the walkie off the seat with his left hand (the near one) and sits up with it at his
        /// mouth. Seen, start to end, from the bonnet.</summary>
        IEnumerator TakeWalkie()
        {
            var rig = PuppetRig.On(hero.body);
            if (rig == null || seatWalkie == null || WalkieHeld) yield break;
            rig.LookTowards(CarPt(RoadShots.SeatWalkiePos), 40f);
            rig.nod = 10f;
            seatLeanWant = 1f;
            ArmToWalkie(rig, 1.6f);
            yield return Cut(0.9f, u => Nobody(), 0.004f);
            seatLean = 1f;
            Sound.Play(Sfx.Cloth, 0.5f, CarPt(RoadShots.SeatWalkiePos));
            WalkieInHisHand();
            yield return Cut(0.12f, u => Nobody(), 0.004f);
            rig.turn = 0f;
            rig.nod = 0f;
            seatLeanWant = 0f;
            walkieUpWant = 1f;
            yield return Cut(0.75f, u => Nobody(), 0.004f);
        }

        /// <summary>The call's over: he leans across and stands it on the empty seat again, and his hand goes back to the wheel.</summary>
        IEnumerator PutWalkie()
        {
            var rig = PuppetRig.On(hero.body);
            if (rig == null || !WalkieHeld) { WalkieOnSeat(); yield break; }
            walkieUpWant = 0f;
            yield return Cut(0.6f, u => Nobody(), 0.004f);             // he holds on to it a moment
            rig.LookTowards(CarPt(RoadShots.SeatWalkiePos), 40f);
            rig.nod = 10f;
            seatLeanWant = 1f;
            yield return Cut(0.95f, u => Nobody(), 0.004f);
            seatLean = 1f;
            WalkieOnSeat();
            Sound.Play(Sfx.Cloth, 0.4f, CarPt(RoadShots.SeatWalkiePos));
            rig.turn = 0f;
            rig.nod = 0f;
            seatLeanWant = 0f;
            rig.L.Off(1.4f);
        }

        /// <summary>A checkpoint inside the call: it's in his hand already.</summary>
        void WalkieAlreadyHeld()
        {
            var rig = PuppetRig.On(hero.body);
            if (rig == null) return;
            seatLean = seatLeanWant = walkieUp = walkieUpWant = 0f;
            ArmToWalkie(rig, 30f);
            WalkieInHisHand();
        }

        /// <summary>Put down: back on the passenger seat, leaning on the backrest, riding in the cabin.</summary>
        void WalkieOnSeat()
        {
            if (seatWalkie == null) return;
            var hp = seatWalkie.GetComponent<HandProp>();
            if (hp != null) DestroyImmediate(hp);                     // (now: a pick-up in the same frame makes a fresh one)
            var cab = carInterior != null ? carInterior : carBody;
            if (cab == null) return;
            seatWalkie.SetParent(cab, false);
            seatWalkie.localPosition = RoadShots.SeatWalkiePos;
            seatWalkie.localRotation = Quaternion.Euler(RoadShots.SeatWalkieEuler);
            seatWalkie.localScale = Vector3.one;
        }

        void PlaceSeated()
        {
            if (!seated || hero == null || carBody == null) return;
            // (the lean: about his hips; his arm alone is 13 cm short of the seat)
            var tilt = Quaternion.AngleAxis(RoadShots.SeatLean * Mathf.SmoothStep(0f, 1f, seatLean), Vector3.right);
            var hip = RoadShots.DriverRoot + Vector3.up * RoadShots.SeatHip;
            hero.transform.SetPositionAndRotation(carBody.TransformPoint(hip - tilt * (Vector3.up * RoadShots.SeatHip)), carBody.rotation * tilt);
        }

        void UpdateRoad()
        {
            UpdateStorm();
            Drive(StoryDt);
            seatLean = Mathf.MoveTowards(seatLean, seatLeanWant, StoryDt * 1.3f);
            walkieUp = Mathf.MoveTowards(walkieUp, walkieUpWant, StoryDt * 3f);
            PlaceSeated();
            // the wipers rest: the storm is dry
            if (wiperL != null) wiperL.localRotation = Quaternion.identity;
            if (wiperR != null) wiperR.localRotation = Quaternion.identity;
            if (batteryPip != null && batteryPip.gameObject.activeSelf) batteryPip.GetComponent<Renderer>().enabled = Mathf.Repeat(Time.unscaledTime * 1.6f, 1f) < 0.5f;
            // her voice lights the walkie's screen
            if (walkieLcd != null) walkieLcd.gameObject.SetActive(Time.unscaledTime < walkieRxUntil);
            // the fortress's searchlights comb the cloud: up 50-70 degrees, swinging either side of south (over the
            // valley, across the road's view of them)
            for (int i = 0; i < 2; i++)
                if (searchlights[i] != null)
                    searchlights[i].localRotation = SearchlightTurn(Time.unscaledTime, i);
        }

        /// <summary>A searchlight's turn at time t: its beam (local +x) yawed round from south and raised.</summary>
        static Quaternion SearchlightTurn(float t, int i) =>
            Quaternion.Euler(0f, 90f + 38f * Mathf.Sin(t * (0.17f + 0.06f * i) + i * 2.1f), 0f) * Quaternion.Euler(0f, 0f, 60f + 10f * Mathf.Sin(t * 0.23f + i));

        // ---------------------------------------------------------------- the shots

        Vector3 CarPt(Vector3 local) => carBody != null ? carBody.TransformPoint(local) : local;
        Vector3 CarAt => roadCar != null ? roadCar.position : RoadPlan.CarStop;

        /// <summary>Inside: a rig in the car body's frame, the camera's up the body's (it leans with the car).</summary>
        CineCam.Shot In(Vector3 pos, Vector3 look, float fov)
        {
            var s = new CineCam.Shot(CarPt(pos), CarPt(look), fov);
            if (carBody != null) s.up = carBody.up;
            return s;
        }

        CineCam.Shot Hands() => In(RoadShots.HandsPos, RoadShots.HandsLook, RoadShots.HandsFov);
        CineCam.Shot Nobody() => In(RoadShots.NobodyPos, RoadShots.NobodyLook, RoadShots.NobodyFov);
        // (on the walkie, wherever it is: on the seat, or in his hand)
        CineCam.Shot OnWalkie() => WalkieHeld ? In(RoadShots.HandWalkiePos, RoadShots.HandWalkieLook, RoadShots.HandWalkieFov) : In(RoadShots.WalkiePos, RoadShots.WalkieLook, RoadShots.WalkieFov);
        CineCam.Shot WalkieClose() => WalkieHeld ? In(RoadShots.HandWalkieClosePos, RoadShots.HandWalkieCloseLook, RoadShots.HandWalkieCloseFov) : In(RoadShots.WalkieClosePos, RoadShots.WalkieCloseLook, RoadShots.WalkieCloseFov);
        CineCam.Shot Pov(float fov = RoadShots.PovFov) => In(RoadShots.PovPos, RoadShots.PovLook, fov);
        CineCam.Shot Ots() => In(RoadShots.OtsPos, RoadShots.OtsLook, RoadShots.OtsFov);

        /// <summary>The slow push-in on his face, from the bonnet through the windscreen: u 0 far, 1 near.</summary>
        CineCam.Shot Face(float u) => In(Vector3.Lerp(RoadShots.FacePosFar, RoadShots.FacePosNear, CineCam.Ease(u)), RoadShots.FaceLook, RoadShots.FaceFov);

        /// <summary>Outside: a world rig that keeps the car in it (a pan that follows it, `follow` of the way).</summary>
        CineCam.Shot Follow(Vector3 pos, Vector3 look, float follow, float fov) => new CineCam.Shot(pos, Vector3.Lerp(look, CarAt + Vector3.up * 0.8f, follow), fov);

        /// <summary>His line: the walkie up to his mouth, its key pressed.</summary>
        IEnumerator Talk(string line, float secs, System.Func<CineCam.Shot> shot)
        {
            SeatHero(true);
            Say("YOU", line, secs);
            yield return Cut(secs + 0.2f, u => shot(), 0.004f);
        }

        /// <summary>Her line: the walkie let down before him, her voice from it (the close shots are on it).</summary>
        IEnumerator Her(string line, float secs, System.Func<CineCam.Shot> shot)
        {
            SeatHero(false);
            Walkie(line, secs);
            yield return Cut(secs + 0.2f, u => shot(), 0.004f);
        }

        // the thunder on its way from her to him: when it left her (0: none), how long it takes, whether it's in, and tapped
        float thunderT = -1f, thunderGap, thunderTapT = -1f;
        bool thunderIn;

        /// <summary>One strike over the fortress: on her walkie at once, in the air here `gap` seconds later. `ask`: the player
        /// taps on the real one (a tap too soon says so and nothing more; none at all, and it goes on). She counts between.</summary>
        IEnumerator ThunderGap(float gap, float loud, bool ask, params string[] count)
        {
            SeatHero(false);
            nextStrike = Time.unscaledTime + 60f;
            yield return Cut(Random.Range(0.9f, 1.4f), u => Pov(), 0.003f);
            // the flash, far up over the fortress: light needs no time
            Lightning(0.5f, 0f, 0f);
            if (LightningSwap.Instance != null) LightningSwap.Instance.Bolt(CarPt(new Vector3(70f + Random.Range(0f, 20f), 60f, Random.Range(-20f, 20f))), CarPt(new Vector3(80f, 0f, Random.Range(-12f, 12f))), 0.5f);
            yield return Cut(0.3f, u => Pov(), 0.003f);
            Sound.PlayTake(Sfx.ThunderWalkie, 0, 1f);
            walkieRxUntil = Time.unscaledTime + 1.1f;
            thunderT = 0f; thunderGap = gap; thunderTapT = -1f; thunderIn = false;
            if (ask) ScBegin(ScAsk.Own, "WAIT FOR THE THUNDER", M("TAP WHEN YOU HEAR IT OUTSIDE", "E  WHEN YOU HEAR IT OUTSIDE"));
            bool wasDown = PointerDown();
            int said = 0;
            float onWalkie = Mathf.Min(0.95f, gap * 0.6f);
            while (thunderT < gap + (ask ? 1.5f : 1.1f))
            {
                if (SkipNow) break;
                float dt = StoryDt;
                thunderT += dt;
                // on the walkie as it comes through; then the two of them, waiting
                Cine(thunderT < onWalkie ? OnWalkie() : Nobody());
                if (said < count.Length && thunderT > (ask ? 0.45f + said : 1.2f) && !thunderIn) Walkie(count[said++], ask ? 0.8f : 1.5f);
                if (!thunderIn && thunderT >= gap)
                {
                    thunderIn = true;
                    Sound.PlayTake(Sfx.ThunderOpen, 0, loud);
                    if (cam != null) cam.Shake(0.04f + 0.08f * loud, 0.45f);
                    Haptics.Vibrate();
                    if (ask && thunderTapT < 0f) scTitle = "NOW!";
                }
                if (ask && dt > 0f)
                {
                    bool down = PointerDown();
                    if ((down && !wasDown) || KeyTapped(SKey.E, SKey.Space, SKey.Enter))
                    {
                        if (thunderT < gap - 0.15f) scHow = "NOT YET  ·  THAT WAS HERS";
                        else if (thunderTapT < 0f)
                        {
                            thunderTapT = thunderT;
                            scTitle = "YOU HEARD IT";
                            scHow = "";
                        }
                    }
                    wasDown = down;
                    if (thunderTapT >= 0f && thunderIn && thunderT > thunderTapT + 0.7f) break;
                }
                yield return null;
            }
            if (ask) ScEnd();
            thunderT = -1f;
        }

        /// <summary>The thunder crossing from her to him, for a phone with its sound low: a line as long as the wait (always the
        /// same speed: the line gets shorter as he gets nearer), a dot going along it, a ring as it's in.</summary>
        void ThunderLine(float w, float h)
        {
            if (thunderT < 0f || scAsk != ScAsk.Own) return;
            float len = w * 0.095f * thunderGap, y = h * 0.76f, x0 = (w - len) * 0.5f, x1 = x0 + len;
            float x = Mathf.Lerp(x0, x1, thunderT / thunderGap);
            Fill(new Rect(x0, y - 1f, len, 2f), new Color(1f, 1f, 1f, 0.28f));
            Fill(new Rect(x0, y - 1.5f, x - x0, 3f), new Color(1f, 1f, 1f, 0.85f));
            Fill(new Rect(x - 5f, y - 5f, 10f, 10f), Color.white);
            var al = cap.alignment; int fs = cap.fontSize;
            cap.fontSize = 18;
            cap.normal.textColor = new Color(0.72f, 0.82f, 0.95f, 0.95f);
            cap.alignment = TextAnchor.MiddleRight;
            GUI.Label(new Rect(x0 - 176f, y - 14f, 160f, 28f), Spaced("MAYA"), cap);
            cap.normal.textColor = new Color(1f, 1f, 1f, 0.95f);
            cap.alignment = TextAnchor.MiddleLeft;
            GUI.Label(new Rect(x1 + 18f, y - 14f, 160f, 28f), Spaced("YOU"), cap);
            cap.alignment = al; cap.fontSize = fs;
            float first = Mathf.Clamp01(thunderT / 0.5f), last = Mathf.Clamp01((thunderT - thunderGap) / 0.5f);
            if (first < 1f) DrawRing(new Vector2(x0, y), 8f + 26f * first, new Color(0.72f, 0.82f, 0.95f, 1f - first));
            if (thunderIn && last < 1f) DrawRing(new Vector2(x1, y), 8f + 44f * last, new Color(1f, 1f, 1f, 1f - last));
            if (thunderTapT >= 0f) DrawRing(new Vector2(x1, y), 14f, Color.white);
        }

        IEnumerator Road(int from)
        {
            barsPx = 92f;
            SeatHero(false);
            if (from >= 1 && from <= 3) WalkieAlreadyHeld();
            if (from <= 0)
            {
                // ------------------------------------------------ 5.0 black: the title (the car is on its way)
                blackout = 1f;
                roadTitleAt = Time.unscaledTime;
                Sound.Play(Sfx.CarRev, 0.6f);
                yield return RealWait(3.6f);
                // ------------------------------------------------ 5.1 high and wide: the hairpins stacked up the hill, a pair
                // of headlights climbing the first leg, the fortress lit at the top; the lens drifts with the car
                StartCoroutine(FadeIn(1.4f));
                yield return Cut(6.0f, u => Follow(Vector3.Lerp(RoadShots.EstPos, RoadShots.EstLook, RoadShots.EstPush * CineCam.Ease(u)), RoadShots.EstLook, RoadShots.EstFollow, RoadShots.EstFov), 0.0f);
                // ------------------------------------------------ 5.1b into the first hairpin from its outside: nose first,
                // leaning out of the bend, the beams sweeping the chevrons
                DriveTo(RoadShots.DBend1From, RoadShots.DBend1To);
                Sound.Play(Sfx.CarRev, 0.35f, CarAt, 0.9f);
                yield return Cut(3.6f, u => Follow(RoadShots.Bend1Pos, CarAt, 1f, RoadShots.Bend1Fov), 0.006f);
                // ------------------------------------------------ 5.2 inside: his hands on the wheel, the ribbon on his wrist;
                // the walkie crackles back to life as he climbs
                DriveTo(RoadShots.D52From, RoadShots.D52To);
                SeatHero(false);
                yield return Cut(3.0f, u => Hands(), 0.004f);
                Sound.Play(Sfx.Static, 0.5f, CarPt(RoadShots.SeatWalkiePos), 1.4f);
                yield return Cut(1.2f, u => OnWalkie(), 0.003f);
                yield return Her("...pa? ...Papa?", 2.0f, OnWalkie);
                yield return TakeWalkie();
                SeatHero(true);
                StartCoroutine(HoldWhile(() => scAsk != ScAsk.None, () => Cine(Face(0f))));
                yield return HoldTo("HOLD TO TALK", 1.0f, null);
                yield return Talk("I'm here, sweetheart. I'm driving to you.", 2.6f, () => Face(0.2f));
                // ------------------------------------------------ 5.3 the two-shot of nobody
                yield return Her("They put me in a big room with a window. There's a giant telescope.", 3.8f, Nobody);
                yield return Her("The man with the cane gave me hot chocolate.", 2.8f, OnWalkie);
                yield return Talk("Don't drink anything he gives you.", 2.2f, () => Face(0.35f));
                SeatHero(false);
                yield return Cut(1.0f, u => Nobody(), 0.004f);
                yield return Her("...I already drank it. It was nice.", 2.6f, OnWalkie);
                yield return Cut(2.0f, u => Face(0.3f + 0.1f * u), 0.004f);          // he almost smiles
            }
            if (from <= 1)
            {
                if (from == 1) yield return FadeIn(0.5f);
                DriveTo(RoadShots.D54From, RoadShots.D54To);
                // ------------------------------------------------ 5.4 the thunder: "when will you come to me?" The storm is over
                // her: her walkie sends him the thunder at once, and the sound itself comes up the valley after it (3 s a
                // kilometre). The nearer he is, the shorter the wait between the two
                nextStrike = Time.unscaledTime + 60f;                     // (the storm's own strikes hold off: only these are heard)
                yield return Her("Papa? When will you come to me?", 2.6f, OnWalkie);
                yield return Talk("Soon, sweetheart.", 1.6f, () => Face(0.35f));
                yield return ThunderGap(5.0f, 0.6f, false, "That was loud!");
                yield return Talk("Did you hear that? You heard it first. Then I did.", 3.2f, () => Face(0.4f));
                yield return Talk("The storm's over you. The closer I get, the sooner it reaches me.", 3.8f, Ots);
                yield return Talk("When we hear it together, I'm there.", 2.8f, () => Face(0.45f));
                yield return Her("I'll count!", 1.4f, OnWalkie);
                yield return ThunderGap(4.2f, 0.65f, true, "One...", "Two...", "Three...", "Four...");
                yield return Her("Four! That's a long time, Papa.", 2.6f, OnWalkie);
                yield return ThunderGap(2.5f, 0.8f, true, "One...", "Two...");
                yield return Her("Only two! You're coming!", 2.4f, OnWalkie);
                yield return ThunderGap(1.0f, 1f, true, "One...");
                yield return Her("One! It was nearly the same!", 2.4f, OnWalkie);
                // outside: the whole hill lit by the strike, the car small on it, nearly under the storm
                DriveTo(RoadShots.D54Strike, RoadShots.D54To);
                Strike(1f, 0.8f);
                yield return Cut(2.4f, u => Follow(RoadShots.StrikePos, CarAt, 1f, RoadShots.StrikeFov), 0.01f);
                yield return Talk("That's where I'm going. Right under it.", 2.6f, () => Face(0.5f));
            }
            if (from <= 2)
            {
                if (from == 2) yield return FadeIn(0.5f);
                DriveTo(RoadShots.D55From, RoadShots.D55To);
                // ------------------------------------------------ 5.5 "are you a bad man?": the slow push-in on his face
                yield return Cut(1.4f, u => Face(u * 0.15f + 0.45f), 0.004f);
                yield return Her("Papa? The cane man says you used to be like him.", 3.0f, Nobody);
                yield return Her("Are you a bad man?", 2.2f, OnWalkie);
                SeatHero(false);                                     // (he doesn't answer at once)
                float push = 0.55f;
                StartCoroutine(HoldWhile(() => scAsk != ScAsk.None, () => { push = Mathf.MoveTowards(push, 0.85f, StoryDt * 0.04f); Cine(Face(push)); }));
                yield return ChooseFrom("\"I was.\"", "\"Not any more.\"", "\"I don't know, sweetheart.\"");
                if (chosen == 0)
                {
                    yield return Talk("I was.", 1.8f, () => Face(0.85f));
                    yield return Her("Mama says people can change. Like caterpillars.", 3.2f, Nobody);
                }
                else if (chosen == 1)
                {
                    yield return Talk("Not any more.", 1.8f, () => Face(0.85f));
                    yield return Her("Good. Because I need a good one.", 2.6f, Nobody);
                }
                else
                {
                    yield return Talk("I don't know, sweetheart.", 2.0f, () => Face(0.85f));
                    yield return Her("I know. You're my papa.", 2.4f, Nobody);
                }
                SeatHero(false);
                yield return Cut(1.6f, u => Nobody(), 0.004f);
                // ------------------------------------------------ a breath: the car round the third hairpin, from above
                DriveTo(RoadShots.D56Bend, RoadShots.D55To);
                yield return Cut(3.0f, u => Follow(RoadShots.Bend3Pos, CarAt, 1f, RoadShots.Bend3Fov), 0.006f);
                // ------------------------------------------------ 5.6 the music box song: he hums it, badly
                yield return Her("Can you sing the music box song? Mama sings it when it's dark.", 3.4f, OnWalkie);
                SeatHero(true);
                int note = 0;
                int[] wrong = { 0, 4, 7, 5, 3, 9, 2 };
                float nextNote = 0f;
                StartCoroutine(HoldWhile(() => scAsk != ScAsk.None, () => Cine(Face(0.8f))));
                yield return HoldTo("HOLD TO HUM", 4.0f, p =>
                {
                    if (Time.unscaledTime >= nextNote && (PointerDown() || KeyHeld(SKey.E, SKey.Space)))
                    {
                        nextNote = Time.unscaledTime + 0.55f;
                        Sound.Play(Sfx.MusicNote, 0.35f, null, Mathf.Pow(2f, wrong[note++ % wrong.Length] / 12f) * 0.7f);
                    }
                });
                yield return Her("Hee hee... That's wrong.", 2.2f, OnWalkie);
                yield return Talk("I'll practise.", 1.8f, () => Face(0.85f));
                SeatHero(false);
            }
            if (from <= 3)
            {
                if (from == 3) yield return FadeIn(0.5f);
                DriveTo(RoadShots.D57From, RoadShots.D57To);
                // ------------------------------------------------ 5.7 the battery: the red pip blinking on the walkie
                if (batteryPip != null) batteryPip.gameObject.SetActive(true);
                yield return Cut(1.6f, u => WalkieClose(), 0.003f);
                yield return Her("Papa, the light is blinking.", 2.2f, WalkieClose);
                SeatHero(true);
                yield return Talk("That's the battery. Turn it off now, and keep it hidden.", 3.0f, () => Face(0.85f));
                yield return Talk("Turn it on only when you see me. Promise?", 2.6f, () => Face(0.9f));
                // the setup for the walk-out (docs/story/walkout.md): two clicks means you're okay
                yield return Talk("And if you can't talk, click it twice. Two clicks means you're okay.", 3.2f, Ots);
                yield return Her("Two clicks. Okay.", 1.8f, WalkieClose);
                Sound.PlayTake(Sfx.WalkieClick, 0, 0.7f, CarPt(RoadShots.SeatWalkiePos));
                yield return Cut(0.5f, u => WalkieClose(), 0.003f);
                Sound.PlayTake(Sfx.WalkieClick, 1, 0.7f, CarPt(RoadShots.SeatWalkiePos));
                yield return Cut(0.9f, u => WalkieClose(), 0.003f);
                yield return Her("Promise. Over and out.", 2.2f, WalkieClose);
                Sound.Play(Sfx.PhoneClick, 0.6f, CarPt(RoadShots.SeatWalkiePos));
                if (batteryPip != null) batteryPip.gameObject.SetActive(false);
                SeatHero(false);
                yield return PutWalkie();
                yield return Cut(2.4f, u => Nobody(), 0.003f);           // silence; the engine; the wind
            }
            // ------------------------------------------------ 5.8 the last hairpin; the fortress fills the windscreen; the truth
            if (from == 4) yield return FadeIn(0.5f);
            DriveTo(RoadShots.D58From, RoadDrive.Length);
            Sound.Music("storm", 0.55f, true, 1.5f);
            yield return Cut(3.2f, u => Follow(RoadShots.Bend4Pos, CarAt, 1f, RoadShots.Bend4Fov), 0.006f);
            // eyes first: he looks up; then what he sees, as the storm breaks
            Sound.Play(Sfx.Heartbeat, 0.8f);
            yield return Cut(1.8f, u => Face(0.6f + 0.2f * u), 0.004f);
            Strike(1f, 0.2f);
            DriveTo(RoadShots.D58Pov, RoadDrive.Length);              // (out of the bend: the road straight ahead to the fortress)
            yield return Cut(3.2f, u => In(RoadShots.PovPos, RoadShots.PovLook58, Mathf.Lerp(RoadShots.PovFov58From, RoadShots.PovFov58To, CineCam.Ease(u))), 0.006f);
            DriveTo(RoadShots.D58Ots, RoadDrive.Length);              // (a cut on in time: further up the last straight)
            Say("YOU", "...Floodlights on every wall. Men on every wall.", 3.0f);
            yield return Cut(3.2f, u => In(RoadShots.Ots58Pos, RoadShots.Ots58Look, RoadShots.Ots58Fov), 0.004f);
            Say("YOU", "The book's out of the box. He doesn't need me alive any more.", 3.4f);
            yield return Cut(3.6f, u => Face(0.85f + 0.1f * u), 0.004f);
            Say("YOU", "It was never a trade.", 2.4f);
            Strike(0.9f, 0.1f);
            yield return Cut(2.6f, u => Face(1f), 0.004f);
            // ------------------------------------------------ 5.9 the walkie on the empty seat; he takes it and gets out
            while (carSpeed > 0.05f && !SkipNow) { Cine(Nobody()); yield return null; }      // (it has rolled to a stop in the floodlight)
            yield return Cut(2.2f, u => OnWalkie(), 0.004f);
            Say("YOU", "Then I'll go through all of them.", 2.4f);
            yield return Cut(2.4f, u => Nobody(), 0.004f);
            yield return TakeWalkie();                               // off the seat, into his hand
            Say("YOU", "...Over and out.", 1.8f);
            yield return Cut(2.0f, u => Nobody(), 0.004f);
            Sound.Play(Sfx.CarDoor, 0.9f, CarPt(RoadShots.DriverRoot));
            Sound.Ambience(0.4f, 0.25f, 22000f);                    // out into the wind
            WalkieInHisHand();                                       // he takes it with him: in his hand at his side (and if that was skipped)
            {
                var rig = PuppetRig.On(hero.body);
                if (rig != null) { rig.L.Off(30f); rig.turn = 0f; rig.nod = 0f; }
                var hand = hero.body.Bone("hand.L");
                if (seatWalkie != null && hand != null) WalkieInHand(seatWalkie, hero.body, hand, 1f, false);      // (carried now: turned as a walk carries it)
                var hp = seatWalkie != null ? seatWalkie.GetComponent<HandProp>() : null;
                if (hp != null) hp.turnRate = 9f;
            }
            seated = false;
            seatLean = seatLeanWant = walkieUp = walkieUpWant = 0f;
            hero.CinePose(RoadPlan.GetOutSpot);
            hero.transform.rotation = Quaternion.identity;
            hero.SetFacing(1);
            hero.body.Play("walk", 0.2f, true, 0.75f);
            // the last shot: a long lens from far down the road, closing slowly as he walks past the parked car and on
            // into its headlights, the fortress's gate and keep standing right over the two of them with their
            // floodlights; a strike lights it all; the card fades in over the end
            var out0 = RoadPlan.GetOutSpot;
            float walked = 0f;
            StartCoroutine(HoldFor(RoadShots.LastSecs + 6.0f, () => { walked += StoryDt; hero.CinePose(out0 + Vector3.right * (0.72f * walked)); }));
            float t0 = Time.unscaledTime;
            bool struck = false, carded = false;
            yield return Cut(RoadShots.LastSecs, u =>
            {
                float since = Time.unscaledTime - t0;
                if (!struck && since > 3.4f) { struck = true; Strike(1f, 0.6f); }
                if (!carded && since > RoadShots.LastCardAt)
                {
                    carded = true;
                    cardAt = Time.unscaledTime;
                    cardLine = "It was never a trade.";
                    cardTitle = "THE ROAD";
                }
                float e = CineCam.Ease(u);
                return new CineCam.Shot(Vector3.Lerp(RoadShots.LastPos0, RoadShots.LastPos1, e), Vector3.Lerp(RoadShots.LastLook0, RoadShots.LastLook1, e),
                                        Mathf.Lerp(RoadShots.LastFov0, RoadShots.LastFov1, e));
            }, 0.004f);
            if (!carded)
            {
                cardAt = Time.unscaledTime;
                cardLine = "It was never a trade.";
                cardTitle = "THE ROAD";
            }
            yield return RealWait(6.0f - (RoadShots.LastSecs - RoadShots.LastCardAt));
            CineOff();
            phase = Phase.End;
        }

        // ---------------------------------------------------------------- on screen

        void RoadGUI(float w, float h)
        {
            if (roadTitleAt > 0f)
            {
                float t0 = Time.unscaledTime - roadTitleAt;
                float a = Mathf.Clamp01(t0 / 0.8f) * Mathf.Clamp01((3.6f - t0) / 0.8f);
                if (a > 0f)
                {
                    cap.alignment = TextAnchor.MiddleCenter;
                    cap.fontSize = 22;
                    cap.normal.textColor = new Color(1f, 1f, 1f, 0.8f * a);
                    GUI.Label(new Rect(0, h * 0.38f, w, 30), Spaced("CHAPTER 5"), cap);
                    int bs = big.fontSize;
                    big.fontSize = 84;
                    big.normal.textColor = new Color(1f, 1f, 1f, a);
                    GUI.Label(new Rect(0, h * 0.38f + 30, w, 96), Spaced("THE ROAD"), big);
                    big.fontSize = bs;
                    Fill(new Rect(w * 0.5f - 110 * a, h * 0.38f + 128, 220 * a, 3), new Color(0.8f, 0.06f, 0.07f, a));
                    cap.alignment = TextAnchor.MiddleLeft;
                    cap.fontSize = 20;
                }
            }
            PromptsGUI(w, h);
            ThunderLine(w, h);
        }
    }
}
