using UnityEngine;

namespace ProjectInk
{
    /// <summary>The spoken lines (Resources/Voice, made by tools/voice). One person speaks at a time: a new line takes over
    /// from the one before it, faded, never cut mid-wave. The score and the weather step back while someone speaks. A voice
    /// isn't bent by slow motion. A line's clip is found by who says it and the words, so a line that is changed has no voice
    /// until the tools are run again (tools/voice/README.md): its subtitle shows as ever.</summary>
    public class Voice : MonoBehaviour
    {
        static Voice me;
        readonly AudioSource[] src = new AudioSource[2];
        readonly float[] fade = new float[2];            // how fast each is going out (0: it isn't)
        int cur;
        float left = -9f;                                // of the line being spoken, seconds (it runs on below 0)
        bool held;
        float duck = 1f;

        const float Level = 1f, FadeOut = 0.09f;

        /// <summary>The pause menu's VOICES switch (saved): off, the lines are read, not heard, and the scenes keep to their own time.</summary>
        public static bool On
        {
            get => PlayerPrefs.GetInt("voices_off", 0) == 0;
            set { PlayerPrefs.SetInt("voices_off", value ? 0 : 1); PlayerPrefs.Save(); if (!value) Cut(); }
        }

        /// <summary>Silent at once (switched off with the game paused, when no fade runs).</summary>
        static void Cut()
        {
            if (me == null) return;
            foreach (var a in me.src) if (a != null) a.Stop();
            me.left = -9f;
        }

        /// <summary>Somebody is speaking.</summary>
        public static bool Speaking => me != null && me.left > 0f;
        /// <summary>Speaking, or only just done (the breath after a line).</summary>
        public static bool Breath => me != null && me.left > -0.18f;
        /// <summary>How far the score and the weather step back (1: not at all).</summary>
        public static float Duck => me != null ? me.duck : 1f;

        /// <summary>The name a line's clip goes by: FNV-1a of WHO|line (tools/voice/lines.py works out the same).</summary>
        public static string Key(string who, string line)
        {
            uint h = 0x811C9DC5;
            foreach (byte b in System.Text.Encoding.UTF8.GetBytes(who.ToUpperInvariant() + "|" + line)) h = unchecked((h ^ b) * 0x01000193);
            return h.ToString("x8");
        }

        /// <summary>Speak it, from `at` on the screen if he can be seen. Gives how long it takes, or 0 if it has no voice (then
        /// whoever was speaking is stopped all the same: his line is gone from the screen).</summary>
        public static float Say(string who, string line, Transform at = null)
        {
            if (!On) return 0f;
            if (me == null)
            {
                if (Sound.Instance == null) return 0f;
                me = Sound.Instance.gameObject.AddComponent<Voice>();
            }
            return me.Speak(Resources.Load<AudioClip>("Voice/" + Key(who, line)), at);
        }

        /// <summary>Whoever is speaking stops.</summary>
        public static void Hush()
        {
            if (me == null) return;
            me.fade[me.cur] = 1f / FadeOut;
            me.left = -9f;
        }

        void Awake()
        {
            // a new scene (RESTART, MAIN MENU, a retry): whoever was speaking belonged to the old one
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => Cut();
            for (int i = 0; i < 2; i++)
            {
                var g = new GameObject("Speech" + i);
                g.transform.SetParent(transform, false);
                src[i] = g.AddComponent<AudioSource>();
                src[i].playOnAwake = false;
                src[i].spatialBlend = 0f;
                src[i].priority = 0;                     // (never the one dropped when many sounds play)
            }
        }

        float Speak(AudioClip clip, Transform at)
        {
            Hush();
            if (clip == null) return 0f;
            cur = 1 - cur;
            var a = src[cur];
            a.Stop();
            a.clip = clip;
            a.volume = Level * Sound.Master;
            a.panStereo = 0f;
            var cam = Camera.main;
            if (at != null && cam != null)
            {
                var p = cam.WorldToViewportPoint(at.position);
                if (p.z > 0f) a.panStereo = Mathf.Clamp((p.x - 0.5f) * 0.8f, -0.35f, 0.35f);
            }
            fade[cur] = 0f;
            held = false;
            a.Play();
            left = clip.length;
            return clip.length;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            // stopped for a lesson: he waits with the world, mid-word, and goes on after (a pause of the game holds every sound)
            bool hold = StoryIntro.LessonHold;
            if (hold != held)
            {
                held = hold;
                foreach (var a in src) { if (hold) a.Pause(); else a.UnPause(); }
            }
            if (!hold && !AudioListener.pause)
            {
                if (left > -9f) left -= dt;
                for (int i = 0; i < 2; i++)
                {
                    if (fade[i] <= 0f) { src[i].volume = Level * Sound.Master; continue; }
                    src[i].volume = Mathf.MoveTowards(src[i].volume, 0f, dt * fade[i]);
                    if (src[i].volume <= 0f && src[i].isPlaying) src[i].Stop();
                }
            }
            duck = Mathf.MoveTowards(duck, left > 0f && !hold ? 0.5f : 1f, dt * (left > 0f ? 4f : 1.2f));
        }
    }
}
