using UnityEngine;

namespace ProjectInk
{
    /// <summary>The first time in the story that something is about to land on him: the world stops with it over his head, a finger
    /// shows the swipe out from under it (HudGUI.FallLessonGUI), and the player's own swipe starts time again and is the roll.
    /// Once, ever (REPLAY TRAINING brings it back). It isn't one of the training ground's lessons.</summary>
    public class FallLesson : MonoBehaviour
    {
        const string Pref = "fall_lesson";
        /// <summary>It stops with this long to go before it lands; the swipe is listened for a moment after that (a stroke already
        /// under way isn't the answer to a question not yet seen). It waits as long as he takes: the thing hangs there.</summary>
        const float Before = 0.17f, Settle = 0.35f;

        public static FallLesson On { get; private set; }
        /// <summary>The way with room for it: the way the finger goes (a swipe either way will do).</summary>
        public int Dir { get; private set; }
        /// <summary>Since when (unscaled), and when a wrong gesture was last made.</summary>
        public float Since { get; private set; }
        public float WrongAt { get; private set; } = -9f;

        HeroController hero;

        public static bool Learned => PlayerPrefs.GetInt(Pref, 0) == 1;
        public static void Forget() => PlayerPrefs.DeleteKey(Pref);

        /// <summary>It's still to be taught here: the story (not fight mode, not the training ground).</summary>
        public static bool Wanted =>
            StoryIntro.Instance != null && FightMode.Current == null && !StoryIntro.Instance.InTrainingLesson && !Learned;

        /// <summary>Something is coming down on him, `left` seconds off, and he could roll `dir`: stop here?</summary>
        public static bool Begin(HeroController hero, float left, int dir)
        {
            if (On != null) return true;
            if (left > Before || left < 0.05f || dir == 0 || !Wanted || GestureInput.Capture || StoryIntro.LessonOn || TimeController.Instance == null || GestureInput.Instance == null) return false;
            var l = hero.GetComponent<FallLesson>();
            if (l == null) l = hero.gameObject.AddComponent<FallLesson>();
            l.hero = hero;
            l.Dir = dir;
            l.Since = Time.unscaledTime;
            l.WrongAt = -9f;
            On = l;
            l.enabled = true;
            GestureInput.Instance.Flush();
            GestureInput.Captured = Command.None;
            GestureInput.Capture = true;
            TimeController.Instance.CineScale = 0.005f;
            FallingThings.Rate = 0f;
            hero.KeepSafe(0.15f);
            Sound.Play(Sfx.SlowmoIn, 0.8f);
            Haptics.Vibrate();
            return true;
        }

        /// <summary>He's away: it still hangs back while he gets out from under it, then comes down where he was.</summary>
        const float Slow = 0.2f, SlowFor = 0.5f;
        float slowLeft;

        void Update()
        {
            if (FallingThings.Rate < 1f) FallingThings.Delay(Time.deltaTime * (1f - FallingThings.Rate));
            if (On == null && slowLeft > 0f)
            {
                slowLeft -= Time.deltaTime;
                if (slowLeft <= 0f) FallingThings.Rate = 1f;
            }
            if (On != this) return;
            if (TimeController.Paused) return;
            if (hero == null || hero.IsDead || hero.CinematicLock) { Let(); return; }
            hero.KeepSafe(0.15f);                                                 // (time creeps on while he's shown it: a fist already on its way)
            float t = Time.unscaledTime - Since;
            var c = GestureInput.Captured;
            if (c == Command.None) return;
            GestureInput.Captured = Command.None;
            if (t < Settle || c == Command.IaiHold) return;                       // (a press on himself, a blade in hand: the swipe's still to come)
            if (!hero.IsFallSwipe(c)) { WrongAt = Time.unscaledTime; Sound.Play(Sfx.PhoneClick, 0.6f); return; }
            PlayerPrefs.SetInt(Pref, 1);
            PlayerPrefs.Save();
            Let();
            FallingThings.Rate = Slow;
            slowLeft = SlowFor;
            GestureInput.Instance.Inject(c);
            Sound.Play(Sfx.SlowmoOut, 0.6f);
        }

        /// <summary>Time goes on.</summary>
        void Let()
        {
            if (On != this) return;
            On = null;
            FallingThings.Rate = 1f;
            slowLeft = 0f;
            GestureInput.Capture = false;
            GestureInput.Captured = Command.None;
            if (TimeController.Instance != null) TimeController.Instance.CineScale = 1f;
        }

        void OnDisable() { Let(); FallingThings.Rate = 1f; slowLeft = 0f; }
    }
}
