using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using SKey = UnityEngine.InputSystem.Key;
#endif

namespace ProjectInk
{
    /// <summary>The story's own controls (docs/story/story_v2.md §5): the few gestures that let the
    /// player take part in a scene instead of watching it. One set, the same all game, each shown with
    /// a prompt the first time and the same look every time after:
    ///
    ///   TAP an object   look at a clue (a glowing ring on it; or E to take the next one)
    ///   HOLD            do something hard (open his eyes, the palm on the glass, the walkie's button)
    ///   MASH            break free, run (tap fast; or E / Space fast)
    ///   SWIPE           act fast in a cinematic (a swipe the right way; or the arrow / A D keys)
    ///   CHOOSE          answer (two or three lines; tap one, or 1 2 3)
    ///   DRAG            move a physical thing (turn the photo, pull the ribbon; or hold E)
    ///
    /// A prompt waits until the player answers it: only what they do after it came up counts (a finger already down,
    /// a key already held, a press on the pause button or in the pause menu are not answers), and nothing is taken as
    /// done without them. The one exception is a SWIPE with a `window`: a fight's challenge, where being late has its
    /// own outcome (scOk false), which the scene plays.
    /// Input is read from the Input System directly (pointer, touch and keyboard).</summary>
    public partial class StoryIntro
    {
        enum ScAsk { None, Hold, Mash, Swipe, Choose, Tap, Drag, Own }   // Own: a scene's own prompt (it draws its own; the words here)

        ScAsk scAsk;
        string scTitle, scHow;
        float scAt, scProgress, scFlash = -1f;
        Vector3 scWorld;
        bool scHasWorld;
        string[] scOptions;
        int scHover = -1;
        Vector2 scDragDir = Vector2.right;
        readonly List<Vector3> scTargets = new List<Vector3>();
        readonly List<string> scLabels = new List<string>();
        readonly List<bool> scDone = new List<bool>();
        bool scTap;                                   // the swipe on now is answered by a tap: no arrow of dots
        int scSwipe;                                  // which way the swipe must go: -1 left, 1 right, 2 up, -2 down, 0 any
        /// <summary>The line the player chose in the last CHOOSE (0-based).</summary>
        int chosen;
        /// <summary>Whether the last SWIPE was made in time (false: the scene's safe outcome).</summary>
        bool scOk;
        bool pointerWasDown;
        Vector2 pressAt, dragFrom;
        float pressTime;
        bool scOldPress, scOldKey, scHeldWas;                    // a finger / a key already down when the prompt came up: not an answer to it

        // ================================================================ input (the Input System)

#if ENABLE_INPUT_SYSTEM
        static bool PointerDown()
        {
            var p = Pointer.current;
            return p != null && p.press.isPressed;
        }

        static Vector2 PointerPos()
        {
            var p = Pointer.current;
            return p != null ? p.position.ReadValue() : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        }

        static bool KeyHeld(params SKey[] keys)
        {
            var kb = Keyboard.current;
            if (kb == null) return false;
            foreach (var k in keys) if (kb[k].isPressed) return true;
            return false;
        }

        static bool KeyTapped(params SKey[] keys)
        {
            var kb = Keyboard.current;
            if (kb == null) return false;
            foreach (var k in keys) if (kb[k].wasPressedThisFrame) return true;
            return false;
        }
        static bool AnyKeyTapped()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.anyKey.wasPressedThisFrame) return true;
            return false;                                 // (fingers and the mouse: GestureInput.AnyPressThisFrame, which leaves out the buttons)
        }
#else
        // no Input System in this build: the story's prompts wait (never the legacy Input API)
        enum SKey { E, Space, Enter, D, A, LeftArrow, RightArrow, W, UpArrow, S, DownArrow, Escape, Digit1, Digit2, Digit3, Numpad1, Numpad2, Numpad3 }
        static bool PointerDown() => false;
        static Vector2 PointerPos() => new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        static bool KeyHeld(params SKey[] keys) => false;
        static bool KeyTapped(params SKey[] keys) => false;
        static bool AnyKeyTapped() => false;
#endif

        /// <summary>Screen pixels (origin bottom left) to the story GUI's space (scaled, origin top left).</summary>
        Vector2 ToGui(Vector2 px) => new Vector2(px.x / Mathf.Max(0.01f, scale), (Screen.height - px.y) / Mathf.Max(0.01f, scale));

        bool WorldToGui(Vector3 world, out Vector2 g)
        {
            g = Vector2.zero;
            var c = Camera.main;
            if (c == null) return false;
            var s = c.WorldToScreenPoint(world);
            if (s.z < 0.05f) return false;
            g = ToGui(new Vector2(s.x, s.y));
            return true;
        }

        void ScBegin(ScAsk kind, string title, string how)
        {
            scAsk = kind;
            scTitle = title;
            scHow = how;
            scAt = Time.unscaledTime;
            scProgress = 0f;
            scHover = -1;
            pointerWasDown = scOldPress = scHeldWas = PointerDown();
            scOldKey = KeyHeld(SKey.E, SKey.Space, SKey.Enter);
            if (GestureInput.Instance != null) GestureInput.Instance.Flush();
        }

        /// <summary>The player is pressing (or holding E), with a press made since the prompt came up.</summary>
        bool ScHeld()
        {
            bool down = PointerDown(), key = KeyHeld(SKey.E, SKey.Space, SKey.Enter);
            if (!down) scOldPress = false;
            else if (!scHeldWas && GestureInput.IsBlocked(PointerPos())) scOldPress = true;     // (begun on an on-screen button)
            if (!key) scOldKey = false;
            scHeldWas = down;
            if (TimeController.Paused) { scOldPress = down; scOldKey = key; return false; }     // (a press in the pause menu)
            return (down && !scOldPress) || (key && !scOldKey);
        }

        /// <summary>A new tap this frame (a finger, the mouse, any key), taken from the rest of the game. Not a press on an
        /// on-screen button, nor anything while the game is paused.</summary>
        bool ScTap()
        {
            bool down = PointerDown();
            var gi = GestureInput.Instance;
            bool tap = (down && !pointerWasDown && !GestureInput.IsBlocked(PointerPos())) || AnyKeyTapped() || (gi != null && gi.AnyPressThisFrame);
            if (gi != null) gi.Flush();
            pointerWasDown = down;
            return tap && !TimeController.Paused && !KeyTapped(SKey.Escape);
        }

        void ScEnd()
        {
            scAsk = ScAsk.None;
            scTitle = scHow = null;
            scHasWorld = false;
            scFlash = Time.unscaledTime;
            if (GestureInput.Instance != null) GestureInput.Instance.Flush();
        }

        static string M(string mobile, string keys) => Application.isMobilePlatform ? mobile : keys;

        // ================================================================ the gestures

        /// <summary>HOLD: keep pressing until the ring fills (`secs` of holding; it drains when let go).
        /// `frame` runs every frame with the progress 0..1 (the scene reacts as it fills).</summary>
        IEnumerator HoldTo(string title, float secs, System.Action<float> frame = null, Vector3? at = null)
        {
            ScBegin(ScAsk.Hold, title, M("PRESS AND HOLD", "HOLD  E"));
            scHasWorld = at.HasValue;
            if (at.HasValue) scWorld = at.Value;
            yield return null;
            while (scProgress < 1f)
            {
                bool held = ScHeld();
                scProgress = Mathf.Clamp01(scProgress + (held ? 1f / secs : -0.6f / secs) * StoryDt);
                if (held && Random.value < 0.08f) Haptics.Vibrate();
                frame?.Invoke(scProgress);
                yield return null;
            }
            Sound.Play(Sfx.Cloth, 0.5f, null, 1.2f);
            ScEnd();
        }

        /// <summary>What a MASH can't fall back below (a strand that has gone stays gone): the caller raises it.</summary>
        float mashFloor;

        /// <summary>MASH: `taps` fast presses. It drains between them (`drain` a second, `drainGrow` more as it fills:
        /// the thing fights back hardest at the end), so it must be quick and kept up. Never below `mashFloor`.
        /// After `mercyAfter` seconds of trying, the drain eases off (to a third over six seconds): nobody is stuck
        /// for good. While it's losing, the prompt says so.</summary>
        IEnumerator MashTo(string title, int taps, System.Action<float> frame = null, float drain = 0.08f, float drainGrow = 0f, float mercyAfter = -1f)
        {
            string fast = M("TAP FAST", "TAP  E  FAST"), faster = M("TAP FASTER", "TAP  E  FASTER");
            ScBegin(ScAsk.Mash, title, fast);
            mashFloor = 0f;
            yield return null;
            float tried = 0f, losing = 0f, lastTap = Time.unscaledTime;
            while (scProgress < 1f)
            {
                bool tap = ScTap();
                float dt = StoryDt;
                tried += dt;
                if (tap)
                {
                    lastTap = Time.unscaledTime;
                    scProgress = Mathf.Clamp01(scProgress + 1f / taps + 0.001f);
                    Haptics.Vibrate();
                    Sound.Play(Sfx.Struggle, 0.35f + 0.25f * scProgress, null, Random.Range(0.9f, 1.15f));
                    frame?.Invoke(scProgress);
                    if (scProgress >= 0.999f) { scProgress = 1f; break; }       // full: done, before any drain
                }
                else
                {
                    float mercy = mercyAfter > 0f && tried > mercyAfter ? Mathf.Lerp(1f, 0.33f, (tried - mercyAfter) / 6f) : 1f;
                    scProgress = Mathf.Max(mashFloor, scProgress - (drain + drainGrow * scProgress) * mercy * dt);
                }
                // losing ground (a pause in the taps with something to lose): say so, once it's clear
                bool slipping = Time.unscaledTime - lastTap > 0.28f && scProgress > mashFloor + 0.02f;
                losing = slipping ? losing + dt : 0f;
                scHow = losing > 0.35f ? faster : fast;
                frame?.Invoke(scProgress);
                yield return null;
            }
            ScEnd();
        }

        /// <summary>SWIPE: one swipe the right way (dir: -1 left, 1 right, 2 up, -2 down, 0 any), begun and ended after
        /// the prompt came up. With `window` 0 it waits for the player, however long. With a `window` (real seconds, a
        /// bar running down): a fight's challenge only, where the scene plays what being late costs (`scOk` false).</summary>
        IEnumerator SwipeTo(string title, int dir, float window, System.Action<float> frame = null, string how = null, bool tap = false)
        {
            string arrow = dir == -1 ? "LEFT" : dir == 1 ? "RIGHT" : dir == 2 ? "UP" : dir == -2 ? "DOWN" : "";
            ScBegin(ScAsk.Swipe, title, how ?? M("SWIPE " + arrow, dir == -1 ? "A  /  LEFT" : dir == 1 ? "D  /  RIGHT" : dir == 2 ? "W  /  UP" : dir == -2 ? "S  /  DOWN" : "ANY ARROW"));
            scSwipe = dir;
            scTap = tap;                                  // a tap does it too (the moment it's down)
            scOk = false;
            yield return null;
            if (tap) pointerWasDown = PointerDown();      // (a finger already resting there isn't one)
            float t0 = 0f;
            bool began = false;                           // the stroke on now was begun since the prompt came up
            while (window <= 0f || t0 < window)
            {
                if (TimeController.Paused) { began = false; pointerWasDown = PointerDown(); yield return null; continue; }
                if (Time.unscaledTime - ffEndAt > 0.4f) t0 += StoryDt;     // (a skip straight to it: the clock starts once the black has cleared)
                scProgress = window > 0f ? t0 / window : 0f;
                bool down = PointerDown();
                var pos = PointerPos();
                if (down && !pointerWasDown)
                {
                    began = !GestureInput.IsBlocked(pos);
                    pressAt = pos; pressTime = Time.unscaledTime;
                    if (tap && began) scOk = true;
                }
                if (tap && KeyTapped(SKey.E, SKey.Space, SKey.Enter)) scOk = true;
                if (!down && pointerWasDown && began)
                {
                    began = false;
                    var d = pos - pressAt;
                    if (d.magnitude > Screen.height * 0.07f && Time.unscaledTime - pressTime < (window > 0f ? 0.6f : 1.2f))
                    {
                        int got = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? (d.x < 0 ? -1 : 1) : (d.y > 0 ? 2 : -2);
                        if (dir == 0 || got == dir) scOk = true;
                    }
                }
                pointerWasDown = down;
                if ((dir == -1 || dir == 0) && KeyTapped(SKey.A, SKey.LeftArrow)) scOk = true;
                if ((dir == 1 || dir == 0) && KeyTapped(SKey.D, SKey.RightArrow)) scOk = true;
                if ((dir == 2 || dir == 0) && KeyTapped(SKey.W, SKey.UpArrow)) scOk = true;
                if ((dir == -2 || dir == 0) && KeyTapped(SKey.S, SKey.DownArrow)) scOk = true;
                frame?.Invoke(scProgress);
                if (scOk) break;
                yield return null;
            }
            if (scOk) { Haptics.Vibrate(); Sound.Play(Sfx.Whoosh, 0.6f); }
            ScEnd();
        }

        /// <summary>CHOOSE: two or three lines on screen; tap one, or press its number. Sets `chosen`.</summary>
        IEnumerator ChooseFrom(params string[] options)
        {
            ScBegin(ScAsk.Choose, null, null);
            scOptions = options;
            chosen = -1;
            yield return null;
            while (chosen < 0)
            {
                if (KeyTapped(SKey.Digit1, SKey.Numpad1)) chosen = 0;
                else if (options.Length > 1 && KeyTapped(SKey.Digit2, SKey.Numpad2)) chosen = 1;
                else if (options.Length > 2 && KeyTapped(SKey.Digit3, SKey.Numpad3)) chosen = 2;
                yield return null;
            }
            Sound.Play(Sfx.Cloth, 0.45f, null, 1.25f);
            scOptions = null;
            ScEnd();
        }

        /// <summary>TAP: rings on things in the world; tap each one (any order), or E for the next.
        /// `onTap(i)` runs as each is taken (a coroutine can be started from it); the scene waits
        /// for `busy` to clear before the next tap counts.</summary>
        IEnumerator TapThings(Vector3[] where, string[] labels, System.Func<int, IEnumerator> onTap)
        {
            scTargets.Clear(); scLabels.Clear(); scDone.Clear();
            for (int i = 0; i < where.Length; i++) { scTargets.Add(where[i]); scLabels.Add(labels != null && i < labels.Length ? labels[i] : null); scDone.Add(false); }
            int left = where.Length;
            while (left > 0)
            {
                ScBegin(ScAsk.Tap, null, M("TAP WHAT YOU WANT TO LOOK AT", "CLICK IT  ·  OR  E"));
                yield return null;
                int pick = -1;
                while (pick < 0)
                {
                    bool down = PointerDown();
                    if (TimeController.Paused) { pointerWasDown = down; yield return null; continue; }
                    if (down && !pointerWasDown && !GestureInput.IsBlocked(PointerPos()))
                    {
                        var g = ToGui(PointerPos());
                        float best = 70f;
                        for (int i = 0; i < scTargets.Count; i++)
                        {
                            if (scDone[i] || !WorldToGui(scTargets[i], out var at)) continue;
                            float d = Vector2.Distance(g, at);
                            if (d < best) { best = d; pick = i; }
                        }
                    }
                    pointerWasDown = down;
                    if (pick < 0 && KeyTapped(SKey.E, SKey.Space, SKey.Enter))
                        for (int i = 0; i < scDone.Count; i++) if (!scDone[i]) { pick = i; break; }
                    yield return null;
                }
                scDone[pick] = true;
                left--;
                Sound.Play(Sfx.Glint, 0.5f);
                ScEnd();
                if (onTap != null) yield return onTap(pick);
            }
            scTargets.Clear();
        }

        /// <summary>DRAG: pull along a screen direction (or hold E) until it's done; `frame(p)` moves
        /// the thing with the drag.</summary>
        IEnumerator DragTo(string title, Vector2 dir, System.Action<float> frame = null, Vector3? at = null)
        {
            string how = Mathf.Abs(dir.x) >= Mathf.Abs(dir.y) ? (dir.x < 0 ? "DRAG LEFT" : "DRAG RIGHT") : (dir.y > 0 ? "DRAG UP" : "DRAG DOWN");
            ScBegin(ScAsk.Drag, title, M(how, how + "  ·  OR HOLD  E"));
            scDragDir = dir.normalized;
            scHasWorld = at.HasValue;
            if (at.HasValue) scWorld = at.Value;
            yield return null;
            float pulled = 0f;
            while (scProgress < 1f)
            {
                bool held = ScHeld();                                         // (a press since the prompt came up)
                bool down = held && PointerDown(), key = held && KeyHeld(SKey.E, SKey.Space) && !scOldKey;
                var pos = PointerPos();
                if (down && !pointerWasDown) dragFrom = pos;
                if (down)
                {
                    float along = Vector2.Dot(pos - dragFrom, scDragDir) / (Screen.height * 0.28f);
                    pulled = Mathf.Max(pulled, Mathf.Clamp01(along));
                }
                else if (!key) pulled = Mathf.MoveTowards(pulled, scProgress >= 0.98f ? 1f : Mathf.Floor(pulled * 4f) / 4f, StoryDt);
                pointerWasDown = down;
                if (key) pulled = Mathf.Min(1f, pulled + StoryDt / 1.2f);
                scProgress = pulled;
                frame?.Invoke(scProgress);
                yield return null;
            }
            Sound.Play(Sfx.Cloth, 0.55f);
            ScEnd();
        }

        // ================================================================ the walkie

        /// <summary>Until when her voice is coming through (a walkie on show lights its screen meanwhile).</summary>
        float walkieRxUntil;

        /// <summary>Maya, on her toy walkie-talkie: the radio's crackle, then her voice.</summary>
        void Walkie(string line, float secs)
        {
            Sound.Play(Sfx.Static, 0.35f, null, 1.6f);
            Say("WALKIE", line, secs);
            walkieRxUntil = Mathf.Max(Time.unscaledTime + secs, subUntil);
        }

        IEnumerator WalkieLine(string line, float secs, System.Action frame = null)
        {
            Walkie(line, secs);
            yield return HoldFor(secs + 0.2f, frame);
        }

        IEnumerator HoldFor(float secs, System.Action frame = null)
        {
            float over = 0f;
            for (float t0 = 0f; t0 < secs || LineHolds(ref over); t0 += StoryDt) { if (SkipNow) t0 = secs; frame?.Invoke(); yield return null; }
        }

        /// <summary>The walkie-talkie's frame (every hold and placement is in it): the root at the middle of its base,
        /// +y up to the antenna (its tip at y 0.22, the antenna at +x), the front (speaker, screen, status light)
        /// towards -z; the body 60 x 130 x 35 mm (x -0.03..0.03, y 0.005..0.135, z -0.0175..0.0175).</summary>
        static readonly Vector3 WalkieLedPos = new Vector3(-0.017f, 0.1225f, -0.0172f);
        static readonly Vector3 WalkieLcdPos = new Vector3(0f, 0.0925f, -0.0186f);
        static readonly Vector2 WalkieLcdSize = new Vector2(0.036f, 0.019f);
        static GameObject walkieModel;
        static Material walkieMat;
        static bool walkieTried;

        /// <summary>Maya's walkie-talkie (an object for his hand, her pocket, a seat, a stone): the model built and
        /// baked by tools/blender/build_walkie.py (Resources/Story/Props/Walkie.fbx and Walkie.png): the moulded
        /// shell and its battery pack, the speaker grille's holes, the LCD, the keys, the push-to-talk bar, the
        /// knobs, the segmented antenna, the belt clip, the screws. The four-primitive stand-in if it is missing.</summary>
        static Transform MakeWalkie(string name)
        {
            var root = new GameObject(name).transform;
            if (!walkieTried)
            {
                walkieTried = true;
                walkieModel = Resources.Load<GameObject>("Story/Props/Walkie");
                var tex = Resources.Load<Texture2D>("Story/Props/Walkie");
                var sh = Shader.Find("Unlit/Texture");
                if (walkieModel != null && tex != null && sh != null) walkieMat = new Material(sh) { mainTexture = tex, name = "Walkie" };
            }
            if (walkieModel != null && walkieMat != null)
            {
                var m = Object.Instantiate(walkieModel, root, false);
                m.name = "Model";
                AlignProp(m.transform);
                foreach (var r in m.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                    for (int i = 0; i < mats.Length; i++) mats[i] = walkieMat;
                    r.sharedMaterials = mats;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
                foreach (var c in m.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
                return root;
            }
            var body = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.82f, 0.82f, 0.8f) };
            var dark = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.08f, 0.08f, 0.09f) };
            void Part(PrimitiveType p, Vector3 at, Vector3 s, Material mt)
            {
                var g = GameObject.CreatePrimitive(p);
                Object.Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(root, false);
                g.transform.localPosition = at;
                g.transform.localScale = s;
                g.GetComponent<Renderer>().sharedMaterial = mt;
            }
            Part(PrimitiveType.Cube, new Vector3(0f, 0.07f, 0f), new Vector3(0.06f, 0.13f, 0.035f), body);
            Part(PrimitiveType.Cylinder, new Vector3(0.018f, 0.17f, 0f), new Vector3(0.008f, 0.05f, 0.008f), dark);
            Part(PrimitiveType.Cube, new Vector3(0f, 0.09f, -0.019f), new Vector3(0.042f, 0.04f, 0.004f), dark);
            Part(PrimitiveType.Cube, new Vector3(0f, 0.035f, -0.019f), new Vector3(0.02f, 0.02f, 0.004f), dark);
            return root;
        }

        /// <summary>A walkie in someone's hand (HandProp, placed after the arm IK every frame): its grip in the palm, held
        /// upright at the side, before the chest, or up with its speaker at the mouth, by where the hand is. showFront:
        /// before the chest with its screen turned out (Maya, holding hers up); otherwise tipped up to the face (him,
        /// looking at it). `scale`: the body's (Maya 0.58).</summary>
        static HandProp WalkieInHand(Transform walkie, ClipPlayer body, Transform hand, float scale, bool showFront)
        {
            if (walkie == null || body == null || hand == null) return null;
            bool left = hand == body.Bone("hand.L");
            var fingers = body.Bone(left ? "fingers.L" : "fingers.R");
            var rig = PuppetRig.On(body);
            Transform hips = body.Bone("hips"), chest = body.Bone("chest"), head = body.Bone("head");
            return HandProp.Hold(walkie, hand, fingers, HandProp.WalkieGrip, () =>
            {
                var f = rig.Forward;
                var root = body.transform.position;
                var mouth = MouthOf(body, f, scale);
                var palm = fingers != null ? Vector3.Lerp(hand.position, fingers.position, 0.55f) : hand.position;
                return HandProp.WalkieAim(palm, f, mouth, hips != null ? hips.position : root + Vector3.up * 0.7f * scale,
                    chest != null ? chest.position : root + Vector3.up * 0.95f * scale, scale, showFront);
            });
        }

        /// <summary>The front of the face where a mouth would be: the "Mouth" marker FighterFactory puts on the head ball
        /// (on its surface, below the eyes); without it, a guess out in front of the head.</summary>
        static Vector3 MouthOf(ClipPlayer body, Vector3 forward, float scale)
        {
            var head = body != null ? body.Bone("head") : null;
            var m = head != null ? head.Find("Mouth") : null;
            if (m != null) return m.position;
            var hp = head != null ? head.position : (body != null ? body.transform.position : Vector3.zero) + Vector3.up * 1.2f * scale;
            return hp + Vector3.up * 0.12f * scale + forward * 0.3f * scale;
        }

        /// <summary>Where a hand (its wrist: the IK's target) goes to talk into the walkie it holds: the walkie upright
        /// just in front of the face, its speaker (above the fist) at the mouth, its front 1 cm off it. In the walkie's own
        /// sizes (it is real-size in every hand).</summary>
        static Vector3 WalkieTalkHand(Vector3 mouth, Vector3 forward) => mouth + forward * 0.02f + Vector3.down * 0.06f;

        /// <summary>A prop's FBX in the walkie's frame, whatever axes the import gave it (as StoryBuilder.AlignAxes
        /// does for the sets): its Mark_X/Y/Z empties say where Blender's axes went; Blender (x, y, z) is the
        /// prop's (x, z, y).</summary>
        internal static void AlignProp(Transform model)
        {
            Transform mx = null, my = null, mz = null;
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Mark_X") mx = t;
                if (t.name == "Mark_Y") my = t;
                if (t.name == "Mark_Z") mz = t;
            }
            if (mx == null || my == null || mz == null) return;
            model.localPosition = Vector3.zero;
            model.localRotation = Quaternion.identity;
            model.localScale = Vector3.one;
            var parent = model.parent;
            Vector3 L(Transform t) => (parent != null ? parent.InverseTransformPoint(t.position) : t.position) / 10f;
            var M = new Matrix4x4(L(mx), L(my), L(mz), new Vector4(0, 0, 0, 1));
            var T = new Matrix4x4(new Vector4(1, 0, 0, 0), new Vector4(0, 0, 1, 0), new Vector4(0, 1, 0, 0), new Vector4(0, 0, 0, 1));
            var C = T * M.inverse;
            float det = C.determinant;
            var S = det < 0f ? Matrix4x4.Scale(new Vector3(-1f, 1f, 1f)) : Matrix4x4.identity;
            var R = C * S;
            Vector3 fwd = R.GetColumn(2), up = R.GetColumn(1);
            float k = fwd.magnitude;
            model.localRotation = Quaternion.LookRotation(fwd, up);
            model.localScale = new Vector3(det < 0f ? -k : k, k, k);
            foreach (var t in new[] { mx, my, mz }) Object.Destroy(t.gameObject);
        }

        /// <summary>A light in the walkie's status LED bezel (the battery's red pip): `size` across.</summary>
        static Transform WalkiePip(Transform walkie, float size)
        {
            var pip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(pip.GetComponent<Collider>());
            pip.name = "Pip";
            pip.transform.SetParent(walkie, false);
            pip.transform.localPosition = WalkieLedPos;
            pip.transform.localScale = new Vector3(size, size, size * 0.7f);
            var r = pip.GetComponent<Renderer>();
            r.sharedMaterial = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.9f, 0.05f, 0.06f) };
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return pip.transform;
        }

        /// <summary>The walkie's screen lit (a pale wash over the LCD, the digits still read through it): off until shown.</summary>
        static Transform WalkieBacklight(Transform walkie)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(q.GetComponent<Collider>());
            q.name = "Backlight";
            q.transform.SetParent(walkie, false);
            q.transform.localPosition = WalkieLcdPos;
            q.transform.localRotation = Quaternion.identity;            // the quad faces -z: out of the screen
            q.transform.localScale = new Vector3(WalkieLcdSize.x, WalkieLcdSize.y, 1f);
            var sh = Shader.Find("Sprites/Default");
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = new Material(sh != null ? sh : Shader.Find("Unlit/Color")) { color = new Color(0.86f, 0.9f, 0.9f, 0.42f) };
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            q.SetActive(false);
            return q.transform;
        }

        // ================================================================ how they look

        /// <summary>One silhouette each (docs/story/story_v2.md §4), built onto the stick rig.</summary>
        enum Look { CrewBoss, CrewCaller, CrewSmoker, CrewTracker, CrewCaptain, Foreman, Clerk, Driver, Cleaner, Handler, Warden, Voss, Harrow, Maya }

        static Material Ink(Color c) => new Material(Shader.Find("Unlit/Color")) { color = c };

        /// <summary>The looks are drawn with the front at -z; where the front really is in this body's trunk bones (the V4 body's is another
        /// way: Silas wore his apron on his hip, the masks sat on an ear). Read off its face.</summary>
        static Quaternion dressTurn = Quaternion.identity;

        static Quaternion FrontOf(ClipPlayer body)
        {
            var head = body.Bone("head");
            if (head == null) return Quaternion.identity;
            Transform mid = head.Find("HeadMid"), mouth = head.Find("Mouth");
            if (mid == null || mouth == null) return Quaternion.identity;
            var f = mouth.localPosition - mid.localPosition;
            f.y = 0f;
            return f.sqrMagnitude < 1e-6f ? Quaternion.identity : Quaternion.FromToRotation(Vector3.back, f.normalized);
        }

        static Transform Bit(Transform parent, PrimitiveType p, Vector3 at, Vector3 s, Material m, Vector3? euler = null)
        {
            if (parent == null) return null;
            var g = GameObject.CreatePrimitive(p);
            Object.Destroy(g.GetComponent<Collider>());
            g.name = "Look";
            g.transform.SetParent(parent, false);
            var turn = parent.name == "head" || parent.name == "chest" || parent.name == "spine" || parent.name == "hips" ? dressTurn : Quaternion.identity;
            g.transform.localPosition = turn * at;
            g.transform.localRotation = turn * Quaternion.Euler(euler ?? Vector3.zero);
            g.transform.localScale = s;
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g.transform;
        }

        /// <summary>Dress a body (hero, enemy or puppet) in a character's look. Bones: hips, spine,
        /// chest, head, upperarm/forearm/hand .L/.R. Positions are in each bone's own space (its
        /// length runs along +y).</summary>
        static void Dress(ClipPlayer body, Look look)
        {
            if (body == null) return;
            dressTurn = FrontOf(body);
            var head = body.Bone("head");
            var chest = body.Bone("chest");
            var spine = body.Bone("spine");
            var hips = body.Bone("hips");
            var handR = body.Bone("hand.R");
            var handL = body.Bone("hand.L");
            var black = Ink(new Color(0.03f, 0.03f, 0.035f));
            var white = Ink(new Color(0.9f, 0.9f, 0.88f));
            var grey = Ink(new Color(0.5f, 0.5f, 0.5f));
            var silver = Ink(new Color(0.78f, 0.79f, 0.8f));
            switch (look)
            {
                case Look.CrewBoss:     // a red hard hat (seen across the hall)
                    var red = Ink(new Color(0.85f, 0.07f, 0.06f));
                    Bit(head, PrimitiveType.Sphere, new Vector3(0f, 0.19f, 0f), new Vector3(0.31f, 0.21f, 0.31f), red);
                    Bit(head, PrimitiveType.Cylinder, new Vector3(0f, 0.15f, 0f), new Vector3(0.38f, 0.01f, 0.38f), red);
                    break;
                case Look.CrewCaller:   // the street's: a red flat cap, a phone at his ear
                    var redc = Ink(new Color(0.85f, 0.07f, 0.06f));
                    Bit(head, PrimitiveType.Sphere, new Vector3(0f, 0.2f, -0.02f), new Vector3(0.31f, 0.12f, 0.32f), redc);
                    Bit(head, PrimitiveType.Cube, new Vector3(0f, 0.17f, -0.18f), new Vector3(0.21f, 0.018f, 0.1f), redc, new Vector3(-12f, 0f, 0f));
                    Bit(handL, PrimitiveType.Cube, new Vector3(0f, 0.05f, -0.02f), new Vector3(0.035f, 0.09f, 0.012f), black);
                    break;
                case Look.CrewSmoker:   // the house's: a red breathing mask, two filters, dark lenses
                    var redm = Ink(new Color(0.85f, 0.07f, 0.06f));
                    Bit(head, PrimitiveType.Sphere, new Vector3(0f, 0.06f, -0.09f), new Vector3(0.24f, 0.27f, 0.2f), redm);
                    Bit(head, PrimitiveType.Cylinder, new Vector3(-0.09f, -0.01f, -0.16f), new Vector3(0.085f, 0.03f, 0.085f), black, new Vector3(70f, 0f, 40f));
                    Bit(head, PrimitiveType.Cylinder, new Vector3(0.09f, -0.01f, -0.16f), new Vector3(0.085f, 0.03f, 0.085f), black, new Vector3(70f, 0f, -40f));
                    Bit(head, PrimitiveType.Sphere, new Vector3(-0.055f, 0.11f, -0.175f), new Vector3(0.075f, 0.06f, 0.03f), black);
                    Bit(head, PrimitiveType.Sphere, new Vector3(0.055f, 0.11f, -0.175f), new Vector3(0.075f, 0.06f, 0.03f), black);
                    break;
                case Look.CrewTracker:  // the park's: a red band round his head, its two tails behind
                    var redt = Ink(new Color(0.85f, 0.07f, 0.06f));
                    Bit(head, PrimitiveType.Cylinder, new Vector3(0f, 0.13f, 0f), new Vector3(0.305f, 0.026f, 0.31f), redt);
                    Bit(head, PrimitiveType.Cube, new Vector3(-0.03f, 0.06f, 0.18f), new Vector3(0.04f, 0.17f, 0.012f), redt, new Vector3(-24f, 0f, 9f));
                    Bit(head, PrimitiveType.Cube, new Vector3(0.03f, 0.08f, 0.19f), new Vector3(0.04f, 0.14f, 0.012f), redt, new Vector3(-38f, 0f, -11f));
                    break;
                case Look.CrewCaptain:  // the fortress's: a steel cap, a red crest over it from front to back
                    var redk = Ink(new Color(0.85f, 0.07f, 0.06f));
                    var steelk = Ink(new Color(0.3f, 0.31f, 0.34f));
                    Bit(head, PrimitiveType.Sphere, new Vector3(0f, 0.15f, 0f), new Vector3(0.32f, 0.25f, 0.33f), steelk);
                    for (int i = 0; i < 6; i++)
                    {
                        float ca = Mathf.Lerp(-58f, 78f, i / 5f) * Mathf.Deg2Rad;
                        Bit(head, PrimitiveType.Sphere, new Vector3(0f, 0.15f + Mathf.Cos(ca) * 0.16f, Mathf.Sin(ca) * 0.19f), new Vector3(0.05f, 0.13f, 0.1f), redk, new Vector3(ca * Mathf.Rad2Deg, 0f, 0f));
                    }
                    break;
                case Look.Foreman:      // a hard hat, a hi-vis vest with its two pale bands
                    Bit(head, PrimitiveType.Sphere, new Vector3(0f, 0.19f, 0f), new Vector3(0.3f, 0.2f, 0.3f), white);
                    Bit(head, PrimitiveType.Cylinder, new Vector3(0f, 0.15f, 0f), new Vector3(0.36f, 0.008f, 0.36f), white);
                    Bit(chest, PrimitiveType.Cube, new Vector3(0f, 0.02f, -0.118f), new Vector3(0.2f, 0.03f, 0.02f), white);
                    Bit(spine, PrimitiveType.Cube, new Vector3(0f, 0.04f, -0.122f), new Vector3(0.2f, 0.03f, 0.02f), white);
                    break;
                case Look.Clerk:        // glasses, a waistcoat
                    Bit(head, PrimitiveType.Cube, new Vector3(0f, 0.15f, -0.13f), new Vector3(0.18f, 0.012f, 0.01f), black);
                    Bit(chest, PrimitiveType.Cube, new Vector3(0f, 0f, -0.09f), new Vector3(0.2f, 0.16f, 0.03f), grey);
                    break;
                case Look.Driver:       // a flat cap, a leather jacket's collar
                    Bit(head, PrimitiveType.Sphere, new Vector3(0f, 0.2f, -0.02f), new Vector3(0.29f, 0.1f, 0.3f), black);
                    Bit(head, PrimitiveType.Cube, new Vector3(0f, 0.17f, -0.17f), new Vector3(0.2f, 0.015f, 0.09f), black, new Vector3(-12f, 0f, 0f));
                    Bit(chest, PrimitiveType.Cube, new Vector3(0f, 0.11f, 0f), new Vector3(0.3f, 0.06f, 0.24f), black);
                    break;
                case Look.Cleaner:      // Silas: slicked hair, a long apron, gloves, a scalpel
                    Bit(head, PrimitiveType.Sphere, new Vector3(0f, 0.19f, 0.03f), new Vector3(0.28f, 0.12f, 0.29f), black);
                    Bit(chest, PrimitiveType.Cube, new Vector3(0f, -0.06f, -0.13f), new Vector3(0.17f, 0.24f, 0.012f), white);
                    ApronSkirt.On(body, Bit(hips, PrimitiveType.Cube, new Vector3(0f, -0.14f, -0.125f), new Vector3(0.24f, 0.34f, 0.012f), white));
                    Bit(handR, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.07f, black);
                    Bit(handL, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.07f, black);
                    break;
                case Look.Handler:      // a broken-nosed boxer: a tracksuit's stripes, brass knuckles
                    foreach (var arm in new[] { "upperarm.L", "upperarm.R", "forearm.L", "forearm.R" })
                        Bit(body.Bone(arm), PrimitiveType.Cube, new Vector3(0f, 0.08f, -0.035f), new Vector3(0.012f, 0.16f, 0.012f), white);
                    Bit(handR, PrimitiveType.Cube, new Vector3(0f, 0.03f, 0f), new Vector3(0.08f, 0.025f, 0.03f), silver);
                    Bit(handL, PrimitiveType.Cube, new Vector3(0f, 0.03f, 0f), new Vector3(0.08f, 0.025f, 0.03f), silver);
                    break;
                case Look.Warden:       // bald, a chain round his shoulder
                    for (int i = 0; i < 9; i++)
                    {
                        float a = i / 9f * Mathf.PI * 2f;
                        Bit(chest, PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * 0.16f, 0.06f + Mathf.Sin(a) * 0.12f, -0.08f), new Vector3(0.05f, 0.03f, 0.03f), grey, new Vector3(0f, 0f, a * Mathf.Rad2Deg));
                    }
                    break;
                case Look.Voss:         // silver hair, a long dark coat, gloves, the cane
                    Bit(head, PrimitiveType.Sphere, new Vector3(0f, 0.19f, 0.02f), new Vector3(0.3f, 0.16f, 0.3f), silver);
                    Bit(chest, PrimitiveType.Cube, new Vector3(0f, 0.12f, 0f), new Vector3(0.34f, 0.08f, 0.26f), black);
                    Bit(hips, PrimitiveType.Cube, new Vector3(0f, -0.3f, 0.02f), new Vector3(0.32f, 0.62f, 0.24f), black);
                    Bit(handR, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.075f, black);
                    Bit(handL, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.075f, black);
                    var cane = Bit(handL, PrimitiveType.Cylinder, new Vector3(0f, -0.42f, 0f), new Vector3(0.022f, 0.42f, 0.022f), black);
                    if (cane != null) { cane.name = "Cane"; Bit(handL, PrimitiveType.Sphere, new Vector3(0f, 0.01f, 0f), Vector3.one * 0.05f, silver); }
                    break;
                case Look.Harrow:       // a raincoat, a hat brim
                    Bit(head, PrimitiveType.Cylinder, new Vector3(0f, 0.2f, 0f), new Vector3(0.34f, 0.008f, 0.34f), grey);
                    Bit(head, PrimitiveType.Cylinder, new Vector3(0f, 0.25f, 0f), new Vector3(0.24f, 0.06f, 0.24f), grey);
                    Bit(hips, PrimitiveType.Cube, new Vector3(0f, -0.25f, 0.02f), new Vector3(0.3f, 0.5f, 0.22f), grey);
                    break;
                case Look.Maya:         // two pigtails (the ribbon is the story's: AttachBow)
                    Bit(head, PrimitiveType.Sphere, new Vector3(0.15f, 0.12f, 0.02f), new Vector3(0.09f, 0.14f, 0.09f), white);
                    Bit(head, PrimitiveType.Sphere, new Vector3(-0.15f, 0.12f, 0.02f), new Vector3(0.09f, 0.14f, 0.09f), white);
                    break;
            }
        }

        // ================================================================ on screen

        Texture2D scDisc;

        void ControlsGUI(float w, float h)
        {
            if (scDisc == null) scDisc = Radial(64, true);
            float k = Mathf.Clamp01((Time.unscaledTime - scAt) / 0.3f);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
            var red = new Color(0.8f, 0.06f, 0.07f);
            if (scAsk == ScAsk.None)
            {
                // the little white burst as one is done
                if (scFlash > 0f && Time.unscaledTime - scFlash < 0.35f)
                {
                    float f = (Time.unscaledTime - scFlash) / 0.35f;
                    DrawRing(new Vector2(w * 0.5f, h * 0.62f), 40f + 60f * f, new Color(1f, 1f, 1f, 0.6f * (1f - f)));
                }
                return;
            }
            Vector2 c = new Vector2(w * 0.5f, h * 0.62f);
            if (scHasWorld && WorldToGui(scWorld, out var wg)) c = wg;
            if (scTitle != null)
            {
                int bs = big.fontSize;
                big.fontSize = 40;
                big.normal.textColor = new Color(1f, 1f, 1f, k);
                GUI.Label(new Rect(0, h * 0.14f, w, 54), Spaced(scTitle), big);
                big.fontSize = bs;
                Fill(new Rect(w * 0.5f - 60 * k, h * 0.14f + 54, 120 * k, 3), new Color(red.r, red.g, red.b, k));
            }
            if (scHow != null)
            {
                prompt.normal.textColor = new Color(1f, 1f, 1f, (0.55f + 0.45f * pulse) * k);
                GUI.Label(new Rect(0, h * 0.14f + 64, w, 34), Spaced(scHow), prompt);
            }
            switch (scAsk)
            {
                case ScAsk.Hold:
                case ScAsk.Drag:
                    {
                        float r = 36f;
                        DrawRing(c, r + 4f * pulse, new Color(1f, 1f, 1f, 0.55f * k));
                        var o = GUI.color;
                        GUI.color = new Color(red.r, red.g, red.b, 0.85f * k);
                        float fr = r * scProgress;
                        GUI.DrawTexture(new Rect(c.x - fr, c.y - fr, fr * 2f, fr * 2f), scDisc);
                        GUI.color = o;
                        if (scAsk == ScAsk.Drag)
                        {
                            var d = new Vector2(scDragDir.x, -scDragDir.y);
                            for (int i = 0; i < 3; i++)
                            {
                                float u = Mathf.Repeat(Time.unscaledTime * 1.2f - i * 0.25f, 1f);
                                var p = c + d * (50f + 60f * u);
                                Fill(new Rect(p.x - 4, p.y - 4, 8, 8), new Color(1f, 1f, 1f, 0.7f * (1f - u) * k));
                            }
                        }
                        break;
                    }
                case ScAsk.Mash:
                    {
                        float bw = 320f, x = (w - bw) * 0.5f, y = h * 0.62f;
                        Fill(new Rect(x - 2, y - 2, bw + 4, 18), new Color(0f, 0f, 0f, 0.6f * k));
                        Fill(new Rect(x, y, bw * scProgress, 14), new Color(red.r, red.g, red.b, k));
                        float s = 30f + 12f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 14f));
                        DrawRing(new Vector2(w * 0.5f, y - 50f), s, new Color(1f, 1f, 1f, 0.7f * k));
                        break;
                    }
                case ScAsk.Swipe:
                    {
                        Vector2 d = scSwipe == -1 ? Vector2.left : scSwipe == 1 ? Vector2.right : scSwipe == 2 ? Vector2.down : scSwipe == -2 ? Vector2.up : Vector2.right;
                        if (scTap) DrawRing(new Vector2(w * 0.5f, h * 0.6f), 26f + 22f * Mathf.Repeat(Time.unscaledTime * 1.6f, 1f), new Color(1f, 1f, 1f, 0.8f * (1f - Mathf.Repeat(Time.unscaledTime * 1.6f, 1f)) * k));
                        else for (int i = 0; i < 4; i++)
                        {
                            float u = Mathf.Repeat(Time.unscaledTime * 2f - i * 0.2f, 1f);
                            var p = new Vector2(w * 0.5f, h * 0.6f) + d * (-80f + 160f * u);
                            Fill(new Rect(p.x - 6, p.y - 6, 12, 12), new Color(1f, 1f, 1f, 0.8f * (1f - u) * k));
                        }
                        if (scProgress > 0f) Fill(new Rect(w * 0.5f - 120, h * 0.6f + 40, 240 * (1f - scProgress), 4), new Color(red.r, red.g, red.b, k));
                        break;
                    }
                case ScAsk.Choose:
                    {
                        if (scOptions == null) break;
                        float bw = Mathf.Min(560f, w - 80f), bh = 52f, gap = 12f;
                        float total = scOptions.Length * bh + (scOptions.Length - 1) * gap;
                        float y0 = h * 0.5f - total * 0.5f;
                        var mp = ToGui(PointerPos());
                        scHover = -1;
                        for (int i = 0; i < scOptions.Length; i++)
                        {
                            var r = new Rect((w - bw) * 0.5f, y0 + i * (bh + gap), bw, bh);
                            bool hov = r.Contains(mp);
                            if (hov) scHover = i;
                            Fill(r, new Color(0f, 0f, 0f, (hov ? 0.82f : 0.66f) * k));
                            Fill(new Rect(r.x, r.y, 4, r.height), new Color(red.r, red.g, red.b, k));
                            cap.alignment = TextAnchor.MiddleLeft;
                            cap.normal.textColor = new Color(1f, 1f, 1f, (hov ? 1f : 0.86f) * k);
                            GUI.Label(new Rect(r.x + 22, r.y, r.width - 30, r.height), (Application.isMobilePlatform ? "" : (i + 1) + "    ") + scOptions[i], cap);
                            if (GUI.Button(r, GUIContent.none, GUIStyle.none) && chosen < 0) chosen = i;
                            if (Event.current.type == EventType.Repaint) GestureInput.BlockGui(r, scale);
                        }
                        break;
                    }
                case ScAsk.Tap:
                    {
                        for (int i = 0; i < scTargets.Count; i++)
                        {
                            if (scDone[i] || !WorldToGui(scTargets[i], out var at)) continue;
                            float r = 22f + 6f * Mathf.Sin(Time.unscaledTime * 4f + i);
                            DrawRing(at, r, new Color(1f, 1f, 1f, 0.8f * k));
                            var o = GUI.color;
                            GUI.color = new Color(1f, 1f, 1f, 0.5f * k);
                            GUI.DrawTexture(new Rect(at.x - 5, at.y - 5, 10, 10), scDisc);
                            GUI.color = o;
                            if (scLabels[i] != null)
                            {
                                cap.alignment = TextAnchor.MiddleCenter;
                                cap.normal.textColor = new Color(1f, 1f, 1f, 0.8f * k);
                                GUI.Label(new Rect(at.x - 120, at.y + r + 4, 240, 24), Spaced(scLabels[i]), cap);
                                cap.alignment = TextAnchor.MiddleLeft;
                            }
                        }
                        break;
                    }
            }
        }

        void DrawRing(Vector2 c, float r, Color col)
        {
            if (ring == null) return;
            var o = GUI.color;
            GUI.color = col;
            GUI.DrawTexture(new Rect(c.x - r, c.y - r, r * 2f, r * 2f), ring);
            GUI.color = o;
        }
    }
}
