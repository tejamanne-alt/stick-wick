using System;
using System.Collections;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>END IT: every boss, in story and fight mode. His health runs out; Enemy.FinalBlow holds him at the last
    /// of it, staggering, and hands him to the scene's StoryFinale, which is wrapped in EndIt. So this moment comes first:
    ///   time drops almost to a stop, the edges darken, a heartbeat; a red ring pulses on him: END IT · TAP.
    ///   For EndItLock seconds nothing counts (the punch being mashed when he broke doesn't fire it). Then one tap,
    ///   anywhere, plays his finish. With nothing for EndItWait seconds, it plays by itself. Nothing else he does
    ///   lands meanwhile, and nothing touches him.
    /// No button: a gesture on the scene, as everything is. A tap on the pause or ? button is a button, not this tap.
    /// The clock stops while the game is paused. In fight mode the prompt is the same (a prompt, not a line spoken).</summary>
    public partial class StoryIntro
    {
        const float EndItLock = 0.4f, EndItWait = 3f, EndItScale = 0.08f;
        Enemy endItBoss;
        float endItShown, endItGoneAt = -9f;
        Vector3 endItLast;

        /// <summary>The END IT moment is on (a boss broken, waiting for the tap).</summary>
        public bool EndItOn => endItBoss != null;

        /// <summary>A StoryFinale with the END IT moment in front of it.</summary>
        Action<Enemy, HitInfo> EndIt(Action<Enemy, HitInfo> finish) =>
            (e, hit) => { if (e != null && hero != null && !EndItOn) StartCoroutine(EndItMoment(e, hit, finish)); };

        IEnumerator EndItMoment(Enemy boss, HitInfo hit, Action<Enemy, HitInfo> finish)
        {
            endItBoss = boss;
            endItShown = 0f;
            var tc = TimeController.Instance;
            var gi = GestureInput.Instance;
            bool guard = hero.CineGuard;
            hero.CineGuard = true;
            Sound.Play(Sfx.SlowmoIn, 0.8f);
            Sound.Play(Sfx.Heartbeat, 1f);
            float beat = 0f;
            while (boss != null)
            {
                if (TimeController.Paused) { yield return null; continue; }        // the clock stops with the game
                float dt = Time.unscaledDeltaTime;
                endItShown += dt;
                beat += dt;
                if (tc != null) tc.SlowMo(EndItScale, 0.5f, 0.15f, 0.2f);         // topped up while it waits
                StoryCameraFX.Set(Mathf.Min(0.45f, endItShown * 1.5f), 0f);
                if (beat > 0.75f) { beat = 0f; Sound.Play(Sfx.Heartbeat, 0.8f); }
                endItLast = boss.Chest;
                bool tapped = gi != null && gi.AnyPressThisFrame && endItShown >= EndItLock;
                if (gi != null) gi.Flush();                                         // nothing else he does lands
                if (tapped || endItShown >= EndItWait) break;
                yield return null;
            }
            if (gi != null) gi.Flush();
            if (tc != null) tc.Clear();
            StoryCameraFX.Set(0f, 0f);
            Sound.Play(Sfx.CineHit, 0.7f);
            hero.CineGuard = guard;
            endItBoss = null;
            endItGoneAt = Time.unscaledTime;
            if (boss != null) finish(boss, hit);
        }

        /// <summary>The ring on him and the words; a white flash on the tap.</summary>
        void EndItGUI(float w, float h)
        {
            float now = Time.unscaledTime;
            float gone = now - endItGoneAt;
            if (!EndItOn && gone > 0.25f) return;
            if (!WorldToGui(EndItOn && endItBoss != null ? endItBoss.Chest : endItLast, out var c)) return;
            var o = GUI.color;
            if (!EndItOn)
            {
                // the tap: the ring snaps shut in a flash
                float k = Mathf.Clamp01(gone / 0.25f);
                float rr = 70f * (1f - 0.7f * k);
                GUI.color = new Color(1f, 1f, 1f, 1f - k);
                GUI.DrawTexture(new Rect(c.x - rr, c.y - rr, rr * 2f, rr * 2f), ring);
                GUI.color = o;
                return;
            }
            float a = Mathf.Clamp01(endItShown / 0.25f);
            float ready = endItShown >= EndItLock ? 1f : 0.45f;
            // the ring on him: breathing out, two at a time, and a steady one
            for (int i = 0; i < 2; i++)
            {
                float k = Mathf.Repeat(now / 0.9f + i * 0.5f, 1f);
                float rr = 62f * (1f + 0.6f * k);
                GUI.color = new Color(0.9f, 0.08f, 0.08f, 0.75f * (1f - k) * a * ready);
                GUI.DrawTexture(new Rect(c.x - rr, c.y - rr, rr * 2f, rr * 2f), ring);
            }
            float r0 = 58f + 3f * Mathf.Sin(now * 7f);
            GUI.color = new Color(0.9f, 0.08f, 0.08f, 0.95f * a);
            GUI.DrawTexture(new Rect(c.x - r0, c.y - r0, r0 * 2f, r0 * 2f), ring);
            GUI.color = o;
            // the words, over him
            var style = new GUIStyle(big) { fontSize = 64 };
            style.normal.textColor = new Color(1f, 1f, 1f, a);
            float ty = Mathf.Clamp(c.y - r0 - 96f, 70f, h - 200f);
            GUI.Label(new Rect(c.x - 300f, ty, 600f, 70f), Spaced("END IT"), style);
            var how = new GUIStyle(prompt) { fontSize = 24 };
            how.normal.textColor = new Color(1f, 0.85f, 0.85f, a * (0.55f + 0.45f * ready * (0.5f + 0.5f * Mathf.Sin(now * 6f))));
            GUI.Label(new Rect(c.x - 300f, ty + 66f, 600f, 32f), Spaced("TAP"), how);
        }
    }
}
