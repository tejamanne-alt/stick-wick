using UnityEngine;

namespace ProjectInk
{
    /// <summary>CHAPTER 5 · THE ROAD: the camera rigs and the drive, as data (StoryRoad films with them;
    /// tools/blender/road_shots.py reads this file to render every shot without Unity, so keep the
    /// "public static readonly Vector3 X = new Vector3(..f, ..f, ..f);" and "public const float X = ..f;" forms).
    ///
    /// Inside the car the rigs are in the car body's own frame: x forward, y up, z the car's left (the
    /// driver sits at z -0.37: right-hand drive), origin on the ground under the car's middle. The cabin,
    /// him and the walkie ride in that frame, so the hill, the barriers and the lightning go past the
    /// windows while the camera stays put in the car. Outside, the rigs are world points.</summary>
    public static class RoadShots
    {
        // ---------------------------------------------------------------- inside (car body frame)
        /// <summary>Where he is posed at the wheel (the rig's root: his head's top clears the headliner, his hands
        /// reach the rim).</summary>
        public static readonly Vector3 DriverRoot = new Vector3(-0.520f, 0.160f, -0.370f);
        /// <summary>The walkie on the empty seat: stood on the cushion, leaning on the backrest, its face to the dash.</summary>
        public static readonly Vector3 SeatWalkiePos = new Vector3(-0.604f, 0.486f, 0.370f);
        public static readonly Vector3 SeatWalkieEuler = new Vector3(16.0f, -90.0f, 0.0f);

        // the walkie taken off that seat and put back: how far he leans over for it (degrees, about his hips, SeatHip above
        // his root: his arm alone is 13 cm short)
        public const float SeatLean = 29f;
        public const float SeatHip = 0.36f;
        /// <summary>Through the call it's in his left hand; while he listens, his wrist is here: before his chest, upright, its face to his.</summary>
        public static readonly Vector3 HoldWrist = new Vector3(-0.200f, 0.880f, -0.100f);
        // her lines, on the walkie in his hand: from where she'd sit
        public static readonly Vector3 HandWalkiePos = new Vector3(-0.440f, 1.040f, 0.400f);
        public static readonly Vector3 HandWalkieLook = new Vector3(-0.170f, 0.930f, -0.110f);
        public const float HandWalkieFov = 34f;
        // 5.7 closer: the battery light, the screen, the keys
        public static readonly Vector3 HandWalkieClosePos = new Vector3(-0.370f, 1.020f, 0.240f);
        public static readonly Vector3 HandWalkieCloseLook = new Vector3(-0.170f, 0.945f, -0.105f);
        public const float HandWalkieCloseFov = 30f;

        // 5.2 his hands on the wheel, the ribbon on his wrist: low by the gear stick, looking up the ivory rim to his
        // left hand against the windscreen (the road in it), so the black hand reads on the wheel and the sky
        public static readonly Vector3 HandsPos = new Vector3(0.080f, 0.700f, -0.020f);
        public static readonly Vector3 HandsLook = new Vector3(0.030f, 0.880f, -0.260f);
        public const float HandsFov = 44f;
        // the insert on the walkie on the seat (from the glovebox, down on it; the seat round it)
        public static readonly Vector3 WalkiePos = new Vector3(-0.260f, 0.700f, 0.280f);
        public static readonly Vector3 WalkieLook = new Vector3(-0.600f, 0.580f, 0.370f);
        public const float WalkieFov = 34f;
        // 5.7 closer: the battery light, the screen, the keys
        public static readonly Vector3 WalkieClosePos = new Vector3(-0.400f, 0.660f, 0.330f);
        public static readonly Vector3 WalkieCloseLook = new Vector3(-0.585f, 0.600f, 0.370f);
        public const float WalkieCloseFov = 28f;
        // his face: a camera on the bonnet, through the windscreen (inside, his 40 cm head was a black disc filling the
        // frame); the slow push-in dollies it up the bonnet. He is black against the pale headliner and seats.
        public static readonly Vector3 FacePosFar = new Vector3(1.550f, 1.220f, -0.050f);
        public static readonly Vector3 FacePosNear = new Vector3(1.050f, 1.200f, -0.120f);
        public static readonly Vector3 FaceLook = new Vector3(-0.460f, 1.100f, -0.300f);
        public const float FaceFov = 26f;
        // 5.3 the two-shot of nobody, on the bonnet too: him on the left, the empty seat on the right with the walkie
        // stood on it, framed as if she were sitting there
        public static readonly Vector3 NobodyPos = new Vector3(1.620f, 1.460f, 0.120f);
        public static readonly Vector3 NobodyLook = new Vector3(-0.550f, 0.860f, -0.020f);
        public const float NobodyFov = 32f;
        // his eyes' view through the windscreen (just in front of his face): the road in the headlights
        public static readonly Vector3 PovPos = new Vector3(-0.220f, 1.160f, -0.370f);
        public static readonly Vector3 PovLook = new Vector3(12.000f, 0.700f, -0.370f);
        public const float PovFov = 50f;
        /// <summary>5.8: his eyes lifted to the fortress up the last straight, the lens closing on it (PovFov58 from, to).</summary>
        public static readonly Vector3 PovLook58 = new Vector3(12.000f, 1.900f, -0.370f);
        public const float PovFov58From = 44f, PovFov58To = 20f;
        // over his shoulder, from between the front seats: his head on the right, the windscreen and the road in it
        public static readonly Vector3 OtsPos = new Vector3(-0.980f, 1.260f, 0.080f);
        public static readonly Vector3 OtsLook = new Vector3(3.000f, 0.980f, -0.550f);
        public const float OtsFov = 50f;
        /// <summary>5.8, lower and lifted: the fortress up the road between the mirror and his head.</summary>
        public static readonly Vector3 Ots58Pos = new Vector3(-0.950f, 1.120f, 0.180f);
        public static readonly Vector3 Ots58Look = new Vector3(3.000f, 1.500f, -0.200f);
        public const float Ots58Fov = 44f;

        // ---------------------------------------------------------------- outside (world)
        // 5.1 the establishing wide from the south-west: the hairpins stacked up the hill's face, the headlights on the
        // bottom leg, the fortress lit at the top right
        public static readonly Vector3 EstPos = new Vector3(-230.000f, 10.000f, -120.000f);
        public static readonly Vector3 EstLook = new Vector3(-47.000f, -25.000f, -46.000f);
        public const float EstFov = 36f, EstFollow = 0.1f, EstPush = 0.12f;   // (a slow push in, EstPush of the way to the look)
        // 5.1b into the first hairpin from its outside, low: it comes round nose first, its lamps into the lens
        public static readonly Vector3 Bend1Pos = new Vector3(-2.000f, -44.000f, -62.000f);
        public const float Bend1Fov = 36f;
        // 5.4 the strike right on top of them: the car small on the second leg, the hill lit by it
        public static readonly Vector3 StrikePos = new Vector3(-60.000f, -8.000f, -75.000f);
        public const float StrikeFov = 34f;
        // 5.6 a breath between the beats: the car round the third hairpin, from above its outside
        public static readonly Vector3 Bend3Pos = new Vector3(2.000f, -12.000f, -30.000f);
        public const float Bend3Fov = 44f;
        // 5.8 the last hairpin, from above on the uphill side: the car swings round below, the fortress lit above
        public static readonly Vector3 Bend4Pos = new Vector3(-158.000f, 4.000f, 6.000f);
        public const float Bend4Fov = 40f;
        // 5.9 the last shot: a long lens from 60 m down the road, 1.7 m up, closing slowly (15 to 11 degrees) as he walks
        // past the parked car and on into its headlights: the compression stands the fortress, its floodlit gate and
        // keep, right over the small car and the small black man in the light on the road; a strike lights it all;
        // the card fades in over the end. (The old shot, 10 m off with a 40-degree lens, had the cliff fill half the
        // frame, the fortress a speck behind a pine, and the car out of the frame.)
        public static readonly Vector3 LastPos0 = new Vector3(-60.000f, 1.700f, -2.000f);
        public static readonly Vector3 LastLook0 = new Vector3(60.000f, 6.000f, 0.600f);
        public static readonly Vector3 LastPos1 = new Vector3(-60.000f, 1.800f, -2.000f);
        public static readonly Vector3 LastLook1 = new Vector3(60.000f, 5.600f, 0.600f);
        public const float LastFov0 = 15f, LastFov1 = 11f, LastSecs = 6.6f, LastCardAt = 5.4f;

        // ---------------------------------------------------------------- the drive (metres along RoadPlan.Path)
        /// <summary>Where each part of the chapter drives: it starts at `From` (on the cut into it; the drive is told
        /// in ellipses, so a part may begin a little back down the same kind of road the last one left) and eases to
        /// a stop at `To` only if the talk runs long. The outside shots fall where the story is: the first leg (5.1),
        /// the first hairpin (5.1b), the second leg under the strike (5.4), the third hairpin (5.6), the last (5.8).</summary>
        public const float D51From = 128f, D51To = 200f;
        public const float DBend1From = 214f, DBend1To = 246f;
        public const float D52From = 250f, D52To = 470f;
        public const float D54From = 330f, D54Strike = 498f, D54To = 600f;
        public const float D55From = 480f, D56Bend = 528f, D55To = 650f;
        public const float D57From = 548f, D57To = 662f;
        public const float D58From = 664f, D58Pov = 740f, D58Ots = 790f;
        /// <summary>Speeds (m/s): on the straights, round a hairpin; the body's lean per m/s² sideways, its pitch per m/s² along.</summary>
        public const float CruiseStraight = 5.2f, CruiseBend = 3.0f, RollPerG = 1.2f, PitchPerAccel = 0.9f;
    }

    /// <summary>The car's line: a Catmull-Rom curve through RoadPlan.Path (5 m apart), by distance, with its
    /// heading and its signed curvature (+ turning left), so the car turns smoothly through the hairpins
    /// instead of snapping from one 5 m chord to the next.</summary>
    public static class RoadDrive
    {
        static float[] cum;

        static void Init()
        {
            if (cum != null) return;
            var p = RoadPlan.Path;
            cum = new float[p.Length];
            for (int i = 1; i < p.Length; i++) cum[i] = cum[i - 1] + Vector3.Distance(p[i - 1], p[i]);
        }

        public static float Length { get { Init(); return cum[cum.Length - 1]; } }

        public static Vector3 Sample(float s, out Vector3 heading, out float curvLeft)
        {
            Init();
            var p = RoadPlan.Path;
            int n = p.Length;
            s = Mathf.Clamp(s, 0f, cum[n - 1]);
            int lo = 0, hi = n - 2;
            while (lo < hi) { int mid = (lo + hi + 1) / 2; if (cum[mid] <= s) lo = mid; else hi = mid - 1; }
            int i = lo;
            float seg = cum[i + 1] - cum[i];
            float t = seg > 1e-6f ? (s - cum[i]) / seg : 0f;
            Vector3 p1 = p[i], p2 = p[Mathf.Min(i + 1, n - 1)];
            Vector3 p0 = i > 0 ? p[i - 1] : 2f * p1 - p2;
            Vector3 p3 = i + 2 < n ? p[i + 2] : 2f * p2 - p1;
            Vector3 a = 2f * p0 - 5f * p1 + 4f * p2 - p3, b = -p0 + 3f * p1 - 3f * p2 + p3;
            Vector3 pos = 0.5f * (2f * p1 + (p2 - p0) * t + a * t * t + b * t * t * t);
            Vector3 d1 = 0.5f * ((p2 - p0) + 2f * a * t + 3f * b * t * t);
            Vector3 d2 = 0.5f * (2f * a + 6f * b * t);
            float sp = d1.magnitude;
            heading = sp > 1e-6f ? d1 / sp : Vector3.right;
            Vector3 dh = (d2 - heading * Vector3.Dot(heading, d2)) / Mathf.Max(1e-6f, sp * sp);
            var flat = new Vector3(heading.x, 0f, heading.z).normalized;
            curvLeft = Vector3.Dot(dh, new Vector3(-flat.z, 0f, flat.x));
            return pos;
        }

        /// <summary>How fast to go here: the cruise, slowed for the tightest bend in the next 14 m.</summary>
        public static float Cruise(float s)
        {
            float k = 0f;
            for (int j = 0; j <= 4; j++) { Sample(s + j * 3.5f, out _, out float c); k = Mathf.Max(k, Mathf.Abs(c)); }
            return Mathf.Lerp(RoadShots.CruiseStraight, RoadShots.CruiseBend, Mathf.Clamp01(k / 0.09f));
        }
    }
}
