using UnityEngine;

namespace ProjectInk
{
    /// <summary>The key from his coat: a brass safe-deposit key on a worn leather tag stamped with
    /// a bank's mark (a keyhole in a shield) and MERIDIAN TRUST · SAFE DEPOSIT · Nº 417. Shown
    /// full screen at the end of chapter 1 and at the start of chapter 2 (where it dissolves into
    /// the same mark carved over the bank's doors). Drawn in the game's black and white.</summary>
    public partial class StoryIntro
    {
        float keyUi;                       // 0 hidden .. 1 full
        float keyUiTarget;
        Texture2D keyTex;

        void ShowKey(bool on) => keyUiTarget = on ? 1f : 0f;

        float noteUi, noteUiTarget;
        Font noteHand;
        void ShowNote(bool on) => noteUiTarget = on ? 1f : 0f;

        /// <summary>The Foreman's orders, folded in with the key: a torn scrap, in someone else's hand.</summary>
        void NoteGUI(float w, float h)
        {
            noteUi = Mathf.MoveTowards(noteUi, noteUiTarget, StoryDt * 2f);
            if (noteUi <= 0.001f) return;
            float a = noteUi;
            float bh = barsPx * (h / 720f);
            float nh = Mathf.Min(h - bh * 2f - 110f, 270f), nw = nh * 1.55f;
            var r = new Rect((w - nw) * 0.5f + Mathf.Sin(Time.unscaledTime * 0.7f) * 2f, (h - nh) * 0.5f - 12f, nw, nh);
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(-2.5f, r.center);
            Fill(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(0f, 0f, 0f, 0.7f * a));
            Fill(r, new Color(0.84f, 0.83f, 0.8f, a));
            Fill(new Rect(r.x, r.y + nh * 0.5f, nw, 1.5f), new Color(0.6f, 0.6f, 0.58f, a));          // the fold
            for (int i = 0; i < 4; i++)                                                                  // ruled lines
                Fill(new Rect(r.x + nw * 0.06f, r.y + nh * (0.3f + i * 0.17f), nw * 0.88f, 1f), new Color(0.7f, 0.7f, 0.72f, 0.6f * a));
            if (noteHand == null) noteHand = Resources.Load<Font>("Fonts/PermanentMarker-Regular");
            var style = new GUIStyle(sub) { font = noteHand != null ? noteHand : sub.font, fontSize = Mathf.RoundToInt(nh * 0.095f), alignment = TextAnchor.MiddleLeft, wordWrap = true };
            style.normal.textColor = new Color(0.1f, 0.1f, 0.12f, a);
            GUI.Label(new Rect(r.x + nw * 0.08f, r.y + nh * 0.08f, nw * 0.86f, nh * 0.84f), "Only his hand opens 417.\nKeep him alive till nine.\nGet the book.\nThen finish him.\n\n                    \u2014 V.", style);
            GUI.matrix = m;
        }

        float matchUi, matchUiTarget;
        void ShowMatches(bool on) => matchUiTarget = on ? 1f : 0f;

        /// <summary>A cafe's matchbook from his coat pocket: CAFE NOIR (the cafe on the bank's street,
        /// chapter 2: he has been there before).</summary>
        void MatchGUI(float w, float h)
        {
            matchUi = Mathf.MoveTowards(matchUi, matchUiTarget, StoryDt * 2.2f);
            if (matchUi <= 0.001f) return;
            float a = matchUi;
            float bh = barsPx * (h / 720f);
            float mh = Mathf.Min(h - bh * 2f - 120f, 260f), mw = mh * 0.62f;
            var r = new Rect((w - mw) * 0.5f + Mathf.Sin(Time.unscaledTime * 0.8f) * 2f, (h - mh) * 0.5f - 10f, mw, mh);
            Fill(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(0f, 0f, 0f, 0.8f * a));
            Fill(r, new Color(0.1f, 0.1f, 0.11f, a));
            Fill(new Rect(r.x, r.y + mh * 0.82f, mw, mh * 0.18f), new Color(0.75f, 0.74f, 0.7f, a));       // the striker
            for (int i = 0; i < 14; i++)
                Fill(new Rect(r.x + 4 + i * (mw - 8) / 14f, r.y + mh * 0.85f, 2, mh * 0.12f), new Color(0.35f, 0.35f, 0.35f, a));
            int capSize = cap.fontSize, bigSize = big.fontSize;
            var capAlign = cap.alignment;
            cap.alignment = TextAnchor.MiddleCenter;
            big.fontSize = Mathf.RoundToInt(mh * 0.16f);
            big.normal.textColor = new Color(0.9f, 0.9f, 0.88f, a);
            GUI.Label(new Rect(r.x, r.y + mh * 0.22f, mw, mh * 0.2f), "CAFE", big);
            GUI.Label(new Rect(r.x, r.y + mh * 0.4f, mw, mh * 0.2f), "NOIR", big);
            cap.fontSize = Mathf.RoundToInt(mh * 0.05f);
            cap.normal.textColor = new Color(0.6f, 0.6f, 0.58f, a);
            GUI.Label(new Rect(r.x, r.y + mh * 0.62f, mw, mh * 0.08f), Spaced("OPEN LATE"), cap);
            cap.fontSize = capSize; big.fontSize = bigSize; cap.alignment = capAlign;
        }

        /// <summary>The key and its tag on their ring, as one picture (tools/blender/build_key.py), 2 wide to 3 high.</summary>
        static Texture2D KeyTagTexture() => Resources.Load<Texture2D>("Story/Props/KeyTag");

        /// <summary>The key full screen, held in a trembling hand's light: the tag's words are in the picture.</summary>
        void KeyGUI(float w, float h)
        {
            keyUi = Mathf.MoveTowards(keyUi, keyUiTarget, StoryDt * 1.6f);
            if (keyUi <= 0.001f) return;
            if (keyTex == null) keyTex = KeyTagTexture();
            float a = keyUi;
            Fill(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.72f * a));
            float bh = barsPx * (h / 720f);
            float ph = Mathf.Min(h - bh * 2f - 16f, 580f), pw = ph * 2f / 3f;
            float sway = Mathf.Sin(Time.unscaledTime * 0.9f) * 3f;
            var r = new Rect((w - pw) * 0.5f + sway, (h - ph) * 0.5f, pw, ph);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);
            // it swings a little on its ring, as if the hand holding it weren't quite still
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(1.6f * Mathf.Sin(Time.unscaledTime * 1.1f), new Vector2(r.center.x, r.y + ph * 0.06f));
            if (keyTex != null) GUI.DrawTexture(r, keyTex);
            GUI.matrix = m;
            GUI.color = old;
        }
    }
}
