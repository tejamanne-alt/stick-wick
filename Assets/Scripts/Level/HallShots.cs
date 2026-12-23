using UnityEngine;

namespace ProjectInk
{
    /// <summary>Chapter 7's hall (StoryEpilogue.EpHall): its cameras, as offsets from the drawer's front
    /// (EpiloguePlan.HallDrawer: x and z from it, y a height). tools/blender/hall_shots.py reads these numbers and
    /// renders every shot without Unity (docs/previews/hall/). He stands at EpiloguePlan.HallSpot facing -x, his
    /// left side to the cameras on the -z side (the hand with Maya's ribbon does the work).</summary>
    public static class HallShots
    {
        // the way in: from the front door's end of the hall, down its length to the bright back door
        public static readonly Vector3 FarPos = new Vector3(0.19f, 1.5f, 4.28f);
        public static readonly Vector3 FarPush = new Vector3(0f, -0.05f, -0.55f);      // the slow push while he walks up
        public static readonly Vector3 FarLook = new Vector3(0.59f, 0.95f, -2.22f);    // down the hall (mixed with him)
        public const float FarFov = 46f, FarFollow0 = 0.45f, FarFollow1 = 0.75f;
        // over his head to her photo (from the foot of the stairs, above his eye line): the photo near square on, the
        // top of his head in the corner of the frame
        public static readonly Vector3 OtsPos = new Vector3(1.5f, 1.68f, 0.66f);
        public const float OtsFov = 36f, OtsDrop = 0.04f;
        // low, from his left: him looking up at her photo (the look-at between his head and it); turning to the kitchen
        public static readonly Vector3 FacePos = new Vector3(0.75f, 0.9f, -1.25f);
        public const float FaceFov = 42f, FaceToPhoto = 0.45f;
        // after the drawer is shut: from the profile camera, a crane up and a tilt to her photo
        public static readonly Vector3 RiseBy = new Vector3(0f, 0.3f, 0f);
        public const float RiseFov = 38f, RiseDrop = 0.04f;
        // him and the drawer, from his left, head to foot: the pull, and the push (the drag)
        public static readonly Vector3 ProfilePos = new Vector3(0.62f, 1.26f, -1.72f);
        public static readonly Vector3 ProfileLook = new Vector3(0.22f, 1.03f, 0.03f);
        public const float ProfileFov = 47f;
        // the book in his hand, against the light wall beyond him; his head bowed over it
        public static readonly Vector3 BookPos = new Vector3(0.4f, 1.15f, -1.55f);
        public static readonly Vector3 BookLook = new Vector3(0.3f, 1.05f, 0.05f);
        public const float BookFov = 40f;
        // down into the open drawer: the book laid in it, his hand on it
        public static readonly Vector3 InsertPos = new Vector3(0.5f, 1.45f, -0.35f);
        public static readonly Vector3 InsertLook = new Vector3(0.16f, 0.62f, 0f);
        public const float InsertFov = 40f;
        // him, his hand on it ("It'll be me.")
        public static readonly Vector3 MediumPos = new Vector3(0.15f, 1.22f, -1.6f);
        public static readonly Vector3 MediumLook = new Vector3(0.42f, 1.08f, 0.05f);
        public const float MediumFov = 44f;
        // the way out: from the corridor by the stairs, down the hall to the kitchen's door; then to her photo
        public static readonly Vector3 EndPos = new Vector3(0.06f, 1.42f, 1.83f);
        public static readonly Vector3 EndLook = new Vector3(0.74f, 1.0f, -3.12f);
        public const float EndFov = 46f, EndFollow = 0.35f;
        public static readonly Vector3 FinalPos = new Vector3(0.62f, 1.46f, 1.0f);
        public const float FinalFov = 30f, FinalDrop = 0.12f;

        /// <summary>An offset of this table in the world.</summary>
        public static Vector3 At(Vector3 v) => new Vector3(EpiloguePlan.HallDrawer.x + v.x, v.y, EpiloguePlan.HallDrawer.z + v.z);
    }
}
