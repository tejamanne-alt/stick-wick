using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using SKey = UnityEngine.InputSystem.Key;
#endif

namespace ProjectInk
{
    /// <summary>THE WHOLE STORY (docs/story/story_v2.md §9): the recap after THE END, and from the main menu. The game
    /// tells the story through his lost memory; this tells the truth in the order it happened, so that someone who
    /// skipped half of it understands all of it.
    ///
    ///   the title       THE WHOLE STORY, and the three acts it is told in
    ///   WHO'S WHO       the ten people, a portrait and one line each
    ///   I   WHO HE WAS  the years before: Voss, the book, Elena, Maya, box 417, the detective
    ///   II  ONE NIGHT   the night before chapter 1: the trap, the house, the playground
    ///   III THE WAY HOME the seven chapters
    ///   WHY IT HAPPENED the chain of cause and effect, link by link; then HE CAME HOME
    ///
    /// Each moment is a card: a picture on the right (a slow push-in towards its subject, a dissolve between cards), and on
    /// the left when it was, what it is called, two or three plain sentences one after another at a reading pace, then
    /// the line someone says in the game, word for word. Backstory cards say in which chapter he learned it; the story's
    /// cards name the boss's finisher. The threads it carries (THE BOOK, V., THE PROMISE, THE RIBBON, THE WALKIE, SILAS,
    /// HARROW) are chips in their colours, and lines in the same colours run along the timeline at the bottom, woven as
    /// the story goes; a backstory card draws an arc from itself to the chapter where he found it out.
    ///
    /// One clock (rcT), stopped while the game is paused, started once its pictures and its score are loaded, and kept
    /// in step with the score. A card lasts as long as its words take to read (RcReveal); its own score, music_recap
    /// (tools/audio/make_score.py), is cut to the same timeline (it reads this file) and follows a jump. Tap (or D / → /
    /// Space) for the next moment, the left third of the screen (or A / ←) for the one before, a point on the timeline
    /// to go there; SKIP goes to the end.</summary>
    public partial class StoryIntro
    {
        /// <summary>Set by the main menu: open the epilogue's scene straight on the recap. It stays set until NewRun (every
        /// menu entry and end-card button calls it), so the pause card's RESTART, which reloads the scene, replays the recap.</summary>
        public static bool RecapOnly;

        // ================================================================ the words

        struct RecapCard
        {
            public int act;                 // 0 WHO HE WAS, 1 ONE NIGHT, 2 THE WAY HOME
            public string when, axis, title, still;
            public Vector2 focus;           // the picture's subject (0..1 across, 0..1 down): the push-in closes on it
            public string[] narr;           // the narration, one sentence at a time
            public string[] quotes;         // "SPEAKER|line": the words as the game says them
            public string[] threads;
            public int[] learned;           // the backstory: the chapters he learned it in
            public int chapter;             // the story: its chapter
            public string fin;              // the boss's finisher in it
        }

        static RecapCard Card(int act, string when, string axis, string title, string still, float fx, float fy,
                              string[] narr, string[] quotes, string[] threads, int[] learned = null, int chapter = 0, string fin = null)
            => new RecapCard { act = act, when = when, axis = axis, title = title, still = still, focus = new Vector2(fx, fy), narr = narr,
                               quotes = quotes, threads = threads, learned = learned ?? new int[0], chapter = chapter, fin = fin };
        static string[] N(params string[] s) => s;
        static string[] Q(params string[] s) => s;
        static string[] T(params string[] s) => s;
        static int[] L(params int[] c) => c;

        static readonly string[] RecapActs = { "WHO HE WAS", "ONE NIGHT", "THE WAY HOME" };
        static readonly string[] RecapActNum = { "I", "II", "III" };
        static readonly string[] ChapterName = { "", "THE WAREHOUSE", "THE BANK", "HOME", "THE BACKYARD", "THE ROAD", "THE FORTRESS", "HOME" };

        static readonly RecapCard[] Recap =
        {
            // ---------------------------------------------------------------- I · WHO HE WAS
            Card(0, "YEARS AGO  ·  AT NINETEEN", "YEARS AGO", "THE STUDENT", "Story/Memories/vphoto", 0.5f, 0.42f,
                N("Voss took a boy of nineteen off the street, and raised him to kill.",
                  "His own son, Silas, grew up in that boy's shadow."),
                Q("V.  ·  ON THE PHOTO|To my best student."),
                T("V", "SILAS"), learned: L(3, 4)),
            Card(0, "THE YEARS WITH VOSS", "", "THE BOOK", "@book", 0.5f, 0.5f,
                N("For years he did Voss's killing, and he wrote every job down in a book.",
                  "Every order was signed \"V.\""),
                Q("YOU|I didn't keep this to remember them. I kept it so he'd leave us alone."),
                T("BOOK", "V"), learned: L(2)),
            Card(0, "BEFORE MAYA", "", "ELENA", "Story/Memories/wed_3", 0.56f, 0.42f,
                N("Then he met Elena, and married her.",
                  "She asked him for one thing."),
                Q("HER|Promise me you'll always come home."),
                T("PROMISE"), learned: L(2)),
            Card(0, "SIX YEARS AGO", "6 YRS AGO", "\"I'M OUT, VOSS.\"", "Story/Flash/voss_1", 0.4f, 0.45f,
                N("Elena was expecting a child.",
                  "He laid his gun on Voss's desk, and walked away from that life."),
                Q("YOU|I'm out, Voss."),
                T("V", "PROMISE"), learned: L(2, 3)),
            Card(0, "SIX YEARS AGO", "", "BOX 417", "@box", 0.5f, 0.45f,
                N("He locked the book in box 417 at a bank. Only his living hand opens it.",
                  "If he died, the book went to the police."),
                Q("VOSS|Six years I lived on your mercy. One phone call, and I'm finished."),
                T("BOOK"), learned: L(1, 2, 6)),
            Card(0, "RECENTLY", "RECENTLY", "THE DETECTIVE", "@card", 0.5f, 0.5f,
                N("A detective named Harrow came to the house, asking for him.",
                  "Elena left him a note: call him back."),
                Q("V.  ·  ON THE PHONE|A detective at your door... you know what that looks like to me."),
                T("HARROW", "V"), learned: L(3)),

            // ---------------------------------------------------------------- II · ONE NIGHT
            Card(1, "THAT NIGHT  ·  THE WAREHOUSE", "THAT NIGHT", "THE TRAP", "Story/Flash/voss_3", 0.62f, 0.42f,
                N("So Voss struck first: in a warehouse, a pipe from behind.",
                  "The blow took his memory."),
                Q("V.  ·  THE NOTE|Only his hand opens four-one-seven. Keep him alive till nine. Get the book. Then finish him."),
                T("V", "BOOK"), learned: L(1, 6)),
            Card(1, "THAT NIGHT  ·  14 ALDER LANE", "", "SILAS", "Story/Flash/elena_2", 0.42f, 0.45f,
                N("Voss sent his son Silas to the house for Elena and Maya.",
                  "Elena sent Maya out of the back door to hide, with a toy walkie-talkie.",
                  "Then Silas shot Elena."),
                Q("VOSS|Bring them to me. All of them. Alive.",
                  "SILAS|He said bring her. ...I didn't feel like it."),
                T("SILAS", "WALKIE"), learned: L(3, 4, 6)),
            Card(1, "THAT NIGHT  ·  THE PLAYGROUND", "", "SHE LEFT A TRAIL", "Story/Flash/taken_1", 0.4f, 0.5f,
                N("Maya hid under the slide, until her walkie crackled.",
                  "Voss's men carried her off to a van."),
                Q("MAYA  ·  ON THE WALKIE|I dropped my ribbon so you'd find the way. Mama said leave a trail if you're lost."),
                T("RIBBON", "WALKIE"), learned: L(4)),

            // ---------------------------------------------------------------- III · THE WAY HOME
            Card(2, "CHAPTER 1  ·  3:12 AM", "3:12 AM", "THE HITMAN", "@note", 0.5f, 0.5f,
                N("He woke with no memory and no name. But his hands knew how to fight.",
                  "On the Foreman he found his own key to box 417, and a note signed \"V.\""),
                Q("YOU|If my hand opens it... then I'll open it first."),
                T("BOOK", "V"), chapter: 1, fin: "TIMBER"),
            Card(2, "CHAPTER 2  ·  9:00 AM", "9 AM", "THE RING", "@open", 0.5f, 0.5f,
                N("At nine, he opened box 417, and took the book.",
                  "A ring gave him back his wife, Elena. A deed, the way home."),
                Q("HIS LETTER|If you're reading this, I'm dead. They'll come for E. Get them out."),
                T("BOOK", "PROMISE"), chapter: 2),
            Card(2, "CHAPTER 2  ·  THE STREET", "", "\"WE GOT THERE FIRST.\"", "Story/Recap/street", 0.32f, 0.55f,
                N("A clerk phoned V., and Voss's men came for the book.",
                  "Last came the Driver, who drove him to every job for eleven years."),
                Q("THE DRIVER|We got there first."),
                T("V", "BOOK"), chapter: 2, fin: "THE LAST FARE"),
            Card(2, "CHAPTER 3  ·  DUSK", "DUSK", "HOME", "Story/Memories/maya_3", 0.42f, 0.4f,
                N("A photo gave him back his daughter, Maya. Elena lay dead; Maya was gone.",
                  "Behind the family photo was an old one: himself at twenty, beside Voss.",
                  "Maya's walkie-talkie was gone. He kept its twin."),
                Q("YOU|...I'm home."),
                T("PROMISE", "V", "HARROW", "WALKIE"), chapter: 3),
            Card(2, "CHAPTER 3  ·  THE KITCHEN", "", "\"HELLO, SON.\"", "@phone", 0.5f, 0.5f,
                N("Silas was still there. He lost, and woke tied to a kitchen chair.",
                  "Then V. called. Silas reached for a hidden scalpel; one blow, and Voss heard his son die."),
                Q("V.  ·  ON THE PHONE|...Bring me the book. Then we're even."),
                T("SILAS", "V"), chapter: 3, fin: "SLEEPER"),
            Card(2, "CHAPTER 4  ·  NIGHT", "NIGHT", "THE PROMISE", "Story/Memories/ribbon", 0.38f, 0.5f,
                N("By the swings lay her ribbon. Then his walkie crackled: Maya, in a van across the park.",
                  "The van got away. The Handler told him where: Kessel Hill, Voss's fortress."),
                Q("MAYA  ·  ON THE WALKIE|I knew you'd answer. Mama said you always answer."),
                T("RIBBON", "WALKIE"), chapter: 4, fin: "BROKEN GRIP"),
            Card(2, "CHAPTER 5  ·  THE ROAD", "", "THE ROAD", "Story/Recap/road", 0.45f, 0.5f,
                N("He drove up the hill with Maya on the walkie, counting the thunder.",
                  "At the top he understood: with the book out of the box, Voss didn't need him alive."),
                Q("YOU|It was never a trade."),
                T("WALKIE", "BOOK"), chapter: 5),
            Card(2, "CHAPTER 6  ·  THE STORM", "STORM", "KESSEL HILL", "Story/Recap/hill", 0.62f, 0.35f,
                N("Voss promised his son's place to whoever brought him the book. Every man on the hill came for it.",
                  "He beat them all, and the Warden, who kept Voss's door."),
                Q("MAYA  ·  ON THE WALKIE|Papa! I see you! You're tiny!"),
                T("V", "WALKIE"), chapter: 6, fin: "THE BELL"),
            Card(2, "CHAPTER 6  ·  THE LAST ROOF", "", "THE LAST ROOF", "Story/Recap/roof", 0.66f, 0.45f,
                N("On the roof, Voss held Maya over the edge. He remembered everything now.",
                  "Voss told him the truth, and that he had learned his trick: if Voss fell, the hill would burn with him."),
                Q("YOU|Your boy killed Elena.",
                  "VOSS|...I know. And I still loved him. That's what fathers do. You'd know."),
                T("V", "SILAS"), chapter: 6),
            Card(2, "CHAPTER 6  ·  THE LAST ROOF", "", "THE STUDENT", "Story/Recap/edge", 0.4f, 0.4f,
                N("He gave up the book. Voss let Maya go, and drew a sword from his cane.",
                  "Teacher fought student, until Voss hung from the broken edge, and the stone gave way."),
                Q("VOSS|Give me your hand, son."),
                T("V", "BOOK"), chapter: 6, fin: "THE STUDENT"),
            Card(2, "CHAPTER 6  ·  DAWN", "DAWN", "OVER AND OUT", "Story/Recap/walkout", 0.5f, 0.55f,
                N("He tied her ribbon back in her hair. At dawn he picked the book up out of the rain.",
                  "As they walked out hand in hand, Voss's last man set off the charges, and the hill burned behind them."),
                Q("YOU|Over and out."),
                T("RIBBON", "WALKIE", "BOOK"), chapter: 6),
            Card(2, "CHAPTER 7  ·  AFTER THE STORM", "6 WKS LATER", "HOME", "Story/Recap/grave", 0.42f, 0.5f,
                N("That morning, Detective Harrow let them go.",
                  "Six weeks later, Maya left her walkie on Elena's grave, so Mama could hear them.",
                  "The book went in a drawer, under Elena's photo."),
                Q("YOU|I came home."),
                T("HARROW", "WALKIE", "PROMISE", "BOOK"), chapter: 7),
        };

        /// <summary>WHO'S WHO: the portrait (Resources/Story/Recap/cast_*, tools/blender/render_recap.py), the name, one line.</summary>
        static readonly string[,] Cast =
        {
            { "him", "HIM", "No name of his own: the game calls him YOU." },
            { "elena", "ELENA", "His wife. She asked him for one promise." },
            { "maya", "MAYA", "Their daughter. A red ribbon, a toy walkie." },
            { "voss", "VOSS  ·  \"V.\"", "He raised him. Signs his orders \"V.\"" },
            { "silas", "SILAS", "Voss's son. Always second to the student." },
            { "foreman", "THE FOREMAN", "Voss's man at the warehouse." },
            { "driver", "THE DRIVER", "Drove him to every job for eleven years." },
            { "handler", "THE HANDLER", "Set up his jobs for ten years." },
            { "warden", "THE WARDEN", "Kept Voss's door for twenty years." },
            { "harrow", "HARROW", "A detective. He came asking questions." },
        };

        /// <summary>WHY IT HAPPENED: each link the cause of the next, in one straight line (Voss's one strike took all three:
        /// his memory, his wife, his daughter; the game shows them as three results of it, not one of the other).</summary>
        static readonly string[] Chain =
        {
            "HE KEPT A BOOK OF VOSS'S ORDERS", "LOCKED IN BOX 417, IT KEPT HIS FAMILY SAFE", "UNTIL A DETECTIVE CAME ASKING",
            "SO VOSS STRUCK FIRST, AT HIM AND AT HIS HOME", "IT TOOK HIS MEMORY, HIS WIFE AND HIS DAUGHTER",
            "NOT KNOWING WHY, HE TOOK THE BOOK OUT", "NOW VOSS NEEDED HIM DEAD", "VOSS FELL, AND THE HILL BURNED", "HE CAME HOME",
        };

        // the threads: their names, their colours (the game's own where it has one: the ribbon's red, V.'s blood orange,
        // her voice on the walkie in cold blue), and the cards they enter on
        static readonly string[] ThreadCode = { "BOOK", "V", "PROMISE", "RIBBON", "WALKIE", "SILAS", "HARROW" };
        static readonly string[] ThreadName = { "THE BOOK", "V.", "THE PROMISE", "THE RIBBON", "THE WALKIE", "SILAS", "HARROW" };
        static readonly Color[] ThreadCol =
        {
            new Color(0.93f, 0.89f, 0.78f), new Color(1f, 0.42f, 0.25f), new Color(1f, 0.8f, 0.4f), new Color(0.88f, 0.1f, 0.1f),
            new Color(0.58f, 0.8f, 1f), new Color(0.74f, 0.64f, 0.95f), new Color(0.55f, 0.86f, 0.74f),
        };

        // ================================================================ the timing

        // reading pace (words a second) and the beats around the words: shared with tools/audio/make_score.py, which
        // reads these numbers and the cards' words from this file to cut music_recap to the same timeline
        const float RcWps = 3.6f, RcFadeIn = 0.8f, RcSentGap = 0.35f, RcQuoteGap = 0.3f, RcQuotePad = 0.45f, RcHold = 1.2f;
        const float RcTitleSecs = 5.5f, RcCastSecs = 13f, RcChainLead = 1.4f, RcChainStep = 1.05f, RcChainHold = 4f, RcEndSecs = 6f;
        const float RcDissolve = 0.7f, RcBandH = 86f;

        static int RcWords(string s)
        {
            int n = 0;
            bool inWord = false;
            foreach (char ch in s)
            {
                bool w = char.IsLetterOrDigit(ch) || ch == '\'' || ch == '’';
                if (w && !inWord) n++;
                inWord = w;
            }
            return n;
        }

        static string QuoteLine(string q) { int k = q.IndexOf('|'); return k >= 0 ? q.Substring(k + 1) : q; }
        static string QuoteWho(string q) { int k = q.IndexOf('|'); return k >= 0 ? q.Substring(0, k) : ""; }

        /// <summary>When each sentence and then each line of a card comes in (seconds into it), and how long the card lasts.</summary>
        static float RcReveal(RecapCard c, List<float> at)
        {
            float t = RcFadeIn;
            foreach (var n in c.narr) { at.Add(t); t += RcSentGap + RcWords(n) / RcWps; }
            t += RcQuoteGap;
            foreach (var q in c.quotes) { at.Add(t); t += RcQuotePad + RcWords(QuoteLine(q)) / RcWps; }
            return t + RcHold;
        }

        // the moments: 0 the title, 1 WHO'S WHO, 2.. the cards, then the chain, then the end; rcStart has one more, the total
        static float[] rcStart;
        static float[][] rcAt;
        static int[] rcFirst;            // each thread: the card it enters on (-1 none)
        static int[] rcLast;
        static int[] rcChapterCard;      // each chapter: its first card
        int SegCards => 2;
        int SegChain => 2 + Recap.Length;
        int SegEnd => 3 + Recap.Length;

        static void RcTimeline()
        {
            if (rcStart != null) return;
            int n = Recap.Length;
            rcStart = new float[n + 5];
            rcAt = new float[n][];
            float t = 0f;
            rcStart[0] = t; t += RcTitleSecs;
            rcStart[1] = t; t += RcCastSecs;
            var at = new List<float>();
            for (int i = 0; i < n; i++)
            {
                at.Clear();
                rcStart[2 + i] = t;
                t += RcReveal(Recap[i], at);
                rcAt[i] = at.ToArray();
            }
            rcStart[n + 2] = t; t += RcChainLead + Chain.Length * RcChainStep + RcChainHold;
            rcStart[n + 3] = t; t += RcEndSecs;
            rcStart[n + 4] = t;
            rcFirst = new int[ThreadCode.Length];
            rcLast = new int[ThreadCode.Length];
            for (int k = 0; k < ThreadCode.Length; k++) { rcFirst[k] = -1; rcLast[k] = -1; }
            for (int i = 0; i < n; i++)
                foreach (var th in Recap[i].threads)
                {
                    int k = System.Array.IndexOf(ThreadCode, th);
                    if (k < 0) continue;
                    if (rcFirst[k] < 0) rcFirst[k] = i;
                    rcLast[k] = i;
                }
            rcChapterCard = new int[8];
            for (int c = 0; c < 8; c++) rcChapterCard[c] = -1;
            for (int i = n - 1; i >= 0; i--) if (Recap[i].chapter > 0) rcChapterCard[Recap[i].chapter] = i;
        }

        static int RcSegAt(float t)
        {
            int s = 0;
            while (s + 1 < rcStart.Length - 1 && t >= rcStart[s + 1]) s++;
            return s;
        }

        // ================================================================ playing it

        int rcSeg = -1, rcPrevSeg = -1;
        float rcT, rcSwitchAt = -10f, rcDriftFor;
        bool recapOn, recapSkip;
        Rect rcBand, rcSkipR;
        Texture2D[] recapTex, castTex;
        Texture2D rcGradH, rcGradV, rcKeyTex, rcMarkTex;
        GUIStyle rcBody, rcCap, rcHead, rcHand;

        IEnumerator RecapSequence()
        {
            // a SKIP or TO PLAY still racing on from the scene before (it found no line or control to stop at) ends
            // here: the recap is never run through behind its black, silent, with its score thrown ahead
            StopFastForward();
            RcTimeline();
            // everything it shows and plays is loaded before its clock starts, so the frame the loads take is never
            // counted into the clock (which would run ahead of the score cut to it, and skip the title's fade-in)
            if (recapTex == null)
            {
                recapTex = new Texture2D[Recap.Length];
                for (int i = 0; i < Recap.Length; i++)
                    if (!Recap[i].still.StartsWith("@")) recapTex[i] = Resources.Load<Texture2D>(Recap[i].still);
                castTex = new Texture2D[Cast.GetLength(0)];
                for (int i = 0; i < castTex.Length; i++) castTex[i] = Resources.Load<Texture2D>("Story/Recap/cast_" + Cast[i, 0]);
            }
            Resources.LoadAll<AudioClip>("Audio/music_recap");                 // (Sound.Music finds it loaded)
            RcCamera(true);
            yield return null;
            recapOn = true;
            recapSkip = false;
            rcT = -Time.unscaledDeltaTime;                                      // the loop's first step (the loads' long frame) brings it to 0
            rcDriftFor = 0f;
            rcSeg = 0;
            rcPrevSeg = -1;
            rcSwitchAt = Time.unscaledTime;
            Sound.MusicStop(0.3f);                                              // the score from its top, always (not on from a recap left half-way)
            Sound.Music("recap", 0.75f, false, 2.0f);
            barsPx = 0f;
            pointerWasDown = PointerDown();
            float total = rcStart[rcStart.Length - 1];
            while (rcT < total)
            {
                if (TimeController.Paused) { pointerWasDown = PointerDown(); yield return null; continue; }      // the clock waits with the score
                rcT += Time.unscaledDeltaTime;
                // the clock follows the score it is cut to: if they come apart (a stall in a frame, the music held up
                // while the app was away) and stay apart, the clock goes to where the music is
                if (Sound.MusicTime("recap", out float mt) && Mathf.Abs(mt - rcT) > 0.25f)
                {
                    rcDriftFor += Time.unscaledDeltaTime;
                    if (rcDriftFor > 0.4f) { rcT = mt; rcDriftFor = 0f; }
                }
                else rcDriftFor = 0f;
                bool down = PointerDown();
                bool tap = down && !pointerWasDown;
                pointerWasDown = down;
                var p = PointerPos();
                if (tap && GestureInput.IsBlocked(p)) tap = false;                                                // the pause button, SKIP
                int seg = RcSegAt(rcT);
                var g = new Vector2(p.x / scale, (Screen.height - p.y) / scale);                                  // the tap in GUI units
                if (recapSkip) { recapSkip = false; if (seg < SegEnd) RcJump(SegEnd); }
                else if (seg < SegEnd)
                {
                    // the timeline takes a tap only where it is on screen (not on the title, nor while it fades in)
                    if (tap && RcBandAlpha(seg, rcT - rcStart[seg]) >= 0.5f && rcBand.Contains(g))
                    {
                        int c = RcCardNear(g.x);
                        if (c >= 0) { RcJump(SegCards + c); Sound.Play(Sfx.Cloth, 0.4f, null, 1.4f); }
                    }
                    else
                    {
                        bool back = KeyTapped(SKey.A, SKey.LeftArrow) || (tap && p.x < Screen.width * 0.3f);
                        bool next = KeyTapped(SKey.D, SKey.RightArrow, SKey.Space, SKey.Enter) || (tap && p.x >= Screen.width * 0.3f);
                        if (back && seg > 0) { RcJump(seg - 1); Sound.Play(Sfx.Cloth, 0.4f, null, 1.3f); }
                        else if (next) { RcJump(seg + 1); Sound.Play(Sfx.Cloth, 0.4f, null, 1.5f); }
                    }
                }
                RcTrack();
                yield return null;
            }
            recapOn = false;
            rcSeg = -1;
            Sound.MusicStop(3f);
            RcCamera(false);
        }

        Camera rcCam;
        int rcCamMask;
        CameraClearFlags rcCamClear;
        Color rcCamBg;

        /// <summary>The recap covers the whole screen: the set behind it isn't rendered while it runs (the camera
        /// clears to black and draws nothing), and is put back after.</summary>
        void RcCamera(bool off)
        {
            if (off)
            {
                if (rcCam != null) return;
                rcCam = Camera.main;
                if (rcCam == null) return;
                rcCamMask = rcCam.cullingMask;
                rcCamClear = rcCam.clearFlags;
                rcCamBg = rcCam.backgroundColor;
                rcCam.cullingMask = 0;
                rcCam.clearFlags = CameraClearFlags.SolidColor;
                rcCam.backgroundColor = Color.black;
            }
            else if (rcCam != null)
            {
                rcCam.cullingMask = rcCamMask;
                rcCam.clearFlags = rcCamClear;
                rcCam.backgroundColor = rcCamBg;
                rcCam = null;
            }
        }

        /// <summary>Go to the start of a moment; the score goes with it (Sound.MusicSeek: on a silent source, crossfaded,
        /// however fast the player steps).</summary>
        void RcJump(int seg)
        {
            seg = Mathf.Clamp(seg, 0, rcStart.Length - 2);
            rcT = rcStart[seg] + 0.001f;
            Sound.MusicSeek(rcT, 0.8f);
            RcTrack();
        }

        void RcTrack()
        {
            int s = RcSegAt(rcT);
            if (s == rcSeg) return;
            rcPrevSeg = rcSeg;
            rcSeg = s;
            rcSwitchAt = Time.unscaledTime;
        }

        // ================================================================ on screen

        void RcStyles()
        {
            if (rcBody != null) return;
            rcBody = new GUIStyle(sub) { wordWrap = true, alignment = TextAnchor.UpperLeft, fontSize = 20 };
            rcCap = new GUIStyle(cap) { wordWrap = false, alignment = TextAnchor.MiddleLeft, fontSize = 14 };
            rcHead = new GUIStyle(big) { wordWrap = false, alignment = TextAnchor.UpperLeft, fontSize = 40 };
            if (markerFont == null) markerFont = Resources.Load<Font>("Fonts/PermanentMarker-Regular");
            rcHand = new GUIStyle(sub) { font = markerFont != null ? markerFont : sub.font, wordWrap = true, alignment = TextAnchor.UpperLeft };
            rcGradH = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            rcGradV = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < 64; i++)
            {
                float u = i / 63f, a = 1f - Mathf.SmoothStep(0f, 1f, u);
                rcGradH.SetPixel(i, 0, new Color(1f, 1f, 1f, a));           // opaque on the left, clear on the right
                rcGradV.SetPixel(0, i, new Color(1f, 1f, 1f, a));           // opaque at the bottom (row 0 is drawn at the bottom), clear at the top
            }
            rcGradH.Apply();
            rcGradV.Apply();
        }

        static Color Ac(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);

        /// <summary>A line of text with a soft dark shadow under it (white words over a picture).</summary>
        static void RcLabel(Rect r, string s, GUIStyle st, Color c)
        {
            var o = st.normal.textColor;
            st.normal.textColor = new Color(0f, 0f, 0f, 0.65f * c.a);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), s, st);
            st.normal.textColor = c;
            GUI.Label(r, s, st);
            st.normal.textColor = o;
        }

        void RecapGUI(float w, float h)
        {
            if (!recapOn || rcStart == null || rcSeg < 0) return;
            RcStyles();
            var v = TrainingLayout.View.Of(Screen.width, Screen.height, Screen.safeArea, scale);
            Fill(new Rect(0, 0, w, h), new Color(0.012f, 0.012f, 0.016f, 1f));
            int seg = rcSeg;
            float t0 = rcT - rcStart[seg];
            rcBand = new Rect(0f, h - v.b - RcBandH, w, RcBandH + v.b);
            if (seg == 0) RcTitleGUI(w, h, v, t0);
            else if (seg == 1) RcCastGUI(w, h, v, t0);
            else if (seg < SegChain) RcCardGUI(w, h, v, seg - SegCards, t0);
            else if (seg == SegChain) RcChainGUI(w, h, v, t0);
            else RcEndGUI(w, h, t0);
            // between moments that aren't two cards (those dissolve, picture into picture): up out of black
            float k = Mathf.Clamp01((Time.unscaledTime - rcSwitchAt) / RcDissolve);
            bool cardToCard = rcPrevSeg >= SegCards && rcPrevSeg < SegChain && seg >= SegCards && seg < SegChain;
            if (k < 1f && !cardToCard) Fill(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.9f * (1f - k)));
            if (seg >= 1 && seg <= SegChain) RcBandGUI(w, h, v, seg, t0);
            RcTopGUI(w, h, v, seg);
        }

        // ---------------------------------------------------------------- the top: where we are, SKIP

        void RcTopGUI(float w, float h, TrainingLayout.View v, int seg)
        {
            float x = Mathf.Max(88f, v.l + 84f), y = v.t + 14f;
            rcCap.fontSize = 14;
            rcCap.alignment = TextAnchor.MiddleLeft;
            string where = Spaced("THE WHOLE STORY");
            if (seg >= SegCards && seg < SegChain)
            {
                int act = Recap[seg - SegCards].act;
                where += "     " + Spaced(RecapActNum[act] + "  ·  " + RecapActs[act]);
            }
            else if (seg == 1) where += "     " + Spaced("WHO'S WHO");
            else if (seg == SegChain) where += "     " + Spaced("WHY IT HAPPENED");
            if (seg > 0 && seg < SegEnd) RcLabel(new Rect(x, y, w - x - 200f, 26f), where, rcCap, new Color(1f, 1f, 1f, 0.6f));
            rcSkipR = new Rect(w - v.r - 20f - 138f, v.t + 12f, 138f, 40f);
            if (seg < SegEnd)
            {
                // as the story's own SKIP (SkipButton): a dark backing, a line above and below, the word nearly white,
                // so it reads over the brightest picture
                Fill(rcSkipR, new Color(0f, 0f, 0f, 0.55f));
                Fill(new Rect(rcSkipR.x, rcSkipR.y, rcSkipR.width, 1f), new Color(1f, 1f, 1f, 0.4f));
                Fill(new Rect(rcSkipR.x, rcSkipR.yMax - 1f, rcSkipR.width, 1f), new Color(1f, 1f, 1f, 0.4f));
                btn.fontSize = 18;
                btn.normal.textColor = new Color(1f, 1f, 1f, 0.9f);
                if (GUI.Button(rcSkipR, Spaced("SKIP"), btn)) recapSkip = true;
                if (Event.current.type == EventType.Repaint) GestureInput.BlockGui(rcSkipR, scale);
                btn.fontSize = 30;
                btn.normal.textColor = Color.white;
            }
        }

        // ---------------------------------------------------------------- the title

        void RcTitleGUI(float w, float h, TrainingLayout.View v, float t0)
        {
            var red = new Color(0.8f, 0.06f, 0.07f);
            float a = Mathf.Clamp01(t0 / 1.0f) * Mathf.Clamp01((RcTitleSecs - t0) / 0.6f);
            float cy = v.t + (h - v.t - v.b) * 0.38f;
            rcCap.alignment = TextAnchor.MiddleCenter;
            rcCap.fontSize = 16;
            RcLabel(new Rect(0, cy - 70f, w, 26f), Spaced("STICK WICK"), rcCap, new Color(1f, 1f, 1f, 0.5f * a));
            rcHead.alignment = TextAnchor.MiddleCenter;
            rcHead.fontSize = 72;
            float tw = rcHead.CalcSize(new GUIContent(Spaced("THE WHOLE STORY"))).x;
            if (tw > w - v.l - v.r - 60f) rcHead.fontSize = Mathf.FloorToInt(72f * (w - v.l - v.r - 60f) / tw);
            RcLabel(new Rect(0, cy - 44f, w, 90f), Spaced("THE WHOLE STORY"), rcHead, new Color(1f, 1f, 1f, a));
            Fill(new Rect(w * 0.5f - 130f * a, cy + 46f, 260f * a, 3f), Ac(red, a));
            rcBody.alignment = TextAnchor.UpperCenter;
            rcBody.fontSize = 22;
            RcLabel(new Rect(v.l + 30f, cy + 62f, w - v.l - v.r - 60f, 34f), "Everything that happened, in the order it happened.", rcBody,
                    new Color(1f, 1f, 1f, 0.85f * a * Mathf.Clamp01((t0 - 0.6f) / 0.8f)));
            float a2 = a * Mathf.Clamp01((t0 - 1.4f) / 0.8f);
            rcCap.fontSize = 15;
            RcLabel(new Rect(0, cy + 108f, w, 26f), Spaced("I  ·  WHO HE WAS") + "        " + Spaced("II  ·  ONE NIGHT") + "        " + Spaced("III  ·  THE WAY HOME"),
                    rcCap, new Color(1f, 1f, 1f, 0.7f * a2));
            float a3 = a * Mathf.Clamp01((t0 - 2.4f) / 0.8f);
            rcCap.fontSize = 13;
            RcLabel(new Rect(0, h - v.b - 60f, w, 24f), Spaced("TAP  ·  NEXT") + "      " + Spaced("LEFT SIDE  ·  BACK") + "      " + Spaced("TIMELINE  ·  JUMP"),
                    rcCap, new Color(1f, 1f, 1f, 0.45f * a3));
            rcCap.alignment = TextAnchor.MiddleLeft;
            rcBody.alignment = TextAnchor.UpperLeft;
            rcHead.alignment = TextAnchor.UpperLeft;
        }

        // ---------------------------------------------------------------- WHO'S WHO

        void RcCastGUI(float w, float h, TrainingLayout.View v, float t0)
        {
            var red = new Color(0.8f, 0.06f, 0.07f);
            float x0 = v.l + 30f, x1 = w - v.r - 30f;
            float top = v.t + 56f, bottom = h - v.b - RcBandH - 10f;
            float a = Mathf.Clamp01(t0 / 0.6f);
            rcHead.fontSize = 34;
            rcHead.alignment = TextAnchor.UpperLeft;
            RcLabel(new Rect(x0, top - 6f, 400f, 40f), Spaced("WHO'S WHO"), rcHead, new Color(1f, 1f, 1f, a));
            Fill(new Rect(x0, top + 34f, 70f * a, 3f), Ac(red, a));
            int n = Cast.GetLength(0), cols = 5, rows = 2;
            float gap = 12f, cw = (x1 - x0 - gap * (cols - 1)) / cols;
            float gridTop = top + 48f;
            rcBody.fontSize = 14;
            float textH = 0f;
            for (int i = 0; i < n; i++) textH = Mathf.Max(textH, rcBody.CalcHeight(new GUIContent(Cast[i, 2]), cw));
            textH += 28f;
            float ph = Mathf.Min(cw * 1.2f, (bottom - gridTop - rows * textH - gap) / rows);
            for (int i = 0; i < n; i++)
            {
                float ai = Mathf.Clamp01((t0 - 0.4f - i * 0.6f) / 0.5f);
                if (ai <= 0f) continue;
                int c = i % cols, r = i / cols;
                float x = x0 + c * (cw + gap), y = gridTop + r * (ph + textH + gap) + (1f - ai) * 8f;
                var pr = new Rect(x, y, cw, ph);
                Fill(new Rect(pr.x - 1, pr.y - 1, pr.width + 2, pr.height + 2), new Color(1f, 1f, 1f, 0.1f * ai));
                var tex = castTex != null ? castTex[i] : null;
                if (tex != null)
                {
                    // a cell wider than the portrait: a band of it round the heads (they sit about 0.2 to 0.5 down; Maya,
                    // the smallest, lowest), so on a wide phone, where the cells are short, no face is cut
                    float ta = 400f / 480f, ca = pr.width / pr.height;            // as rendered (the import may round it to a power of two)
                    Rect uv;
                    if (ca >= ta)
                    {
                        float hu = ta / ca, topU = Mathf.Clamp(0.36f - hu * 0.5f, 0f, 1f - hu);    // (down from the top; v runs up)
                        uv = new Rect(0f, 1f - topU - hu, 1f, hu);
                    }
                    else { float wu = ca / ta; uv = new Rect((1f - wu) * 0.5f, 0f, wu, 1f); }
                    var o = GUI.color;
                    GUI.color = new Color(1f, 1f, 1f, ai);
                    GUI.DrawTextureWithTexCoords(pr, tex, uv);
                    GUI.color = o;
                }
                else Fill(pr, new Color(0.3f, 0.3f, 0.32f, ai));
                rcHead.fontSize = 20;
                float nw = rcHead.CalcSize(new GUIContent(Cast[i, 1])).x;
                if (nw > cw) rcHead.fontSize = Mathf.Max(14, Mathf.FloorToInt(20f * cw / nw));
                RcLabel(new Rect(x, pr.yMax + 4f, cw, 24f), Cast[i, 1], rcHead, new Color(1f, 1f, 1f, ai));
                rcBody.fontSize = 14;
                RcLabel(new Rect(x, pr.yMax + 26f, cw, textH - 24f), Cast[i, 2], rcBody, new Color(1f, 1f, 1f, 0.78f * ai));
            }
            rcHead.fontSize = 40;
        }

        // ---------------------------------------------------------------- a card

        /// <summary>Where a card's picture goes: right of the words, from the top of the screen down to the timeline.</summary>
        Rect RcImageRect(float w, float h, TrainingLayout.View v, out float x0, out float tw)
        {
            x0 = v.l + 30f;
            tw = Mathf.Clamp(w * 0.4f, 300f, 470f);
            float ix = x0 + tw * (w < 820f ? 0.9f : 0.75f);
            return new Rect(ix, 0f, w - ix, h - v.b - RcBandH);
        }

        void RcCardGUI(float w, float h, TrainingLayout.View v, int i, float t0)
        {
            var c = Recap[i];
            float secs = rcStart[SegCards + i + 1] - rcStart[SegCards + i];
            var ir = RcImageRect(w, h, v, out float x0, out float tw);
            // the picture: a slow push-in (or pull-out, every other card) towards its subject
            RcPicture(i, ir, t0 / secs, 1f);
            float k = Mathf.Clamp01((Time.unscaledTime - rcSwitchAt) / RcDissolve);
            int pc = rcPrevSeg - SegCards;
            if (k < 1f && pc >= 0 && pc < Recap.Length && pc != i) RcPicture(pc, ir, 1f, 1f - Mathf.SmoothStep(0f, 1f, k));   // the last one dissolving
            // the dark it sits in: from the words (opaque) into the picture, and soft at the top and the bottom
            var o = GUI.color;
            float gw = Mathf.Clamp(ir.width * 0.32f, 90f, 240f);
            Fill(new Rect(0, 0, ir.x, ir.height), new Color(0.012f, 0.012f, 0.016f, 1f));
            GUI.color = new Color(0.012f, 0.012f, 0.016f, 1f);
            GUI.DrawTexture(new Rect(ir.x - 1f, 0f, gw, ir.height), rcGradH);
            GUI.color = new Color(0.012f, 0.012f, 0.016f, 0.85f);
            GUI.DrawTexture(new Rect(ir.x, ir.yMax - 70f, ir.width, 71f), rcGradV);
            var m0 = GUI.matrix;
            GUIUtility.RotateAroundPivot(180f, (Vector2)GUI.matrix.MultiplyPoint3x4(new Vector2(ir.center.x, 30f)));   // the same, turned over: the top
            GUI.color = new Color(0.012f, 0.012f, 0.016f, 0.6f);
            GUI.DrawTexture(new Rect(ir.x, 0f, ir.width, 60f), rcGradV);
            GUI.matrix = m0;
            GUI.color = o;
            Fill(new Rect(0f, ir.yMax, w, h - ir.yMax), new Color(0.012f, 0.012f, 0.016f, 1f));     // the timeline's ground (a drawn picture runs over it)
            RcText(c, i, t0, x0, v.t + 58f, tw, h - v.b - RcBandH - 8f - (v.t + 58f));
        }

        /// <summary>A card's picture in its rect: cover-cropped round its subject, `u` (0..1) through its push-in.</summary>
        void RcPicture(int i, Rect ir, float u, float alpha)
        {
            var c = Recap[i];
            float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u));
            bool pushIn = i % 2 == 0;
            float z = pushIn ? Mathf.Lerp(1.02f, 1.11f, e) : Mathf.Lerp(1.11f, 1.02f, e);
            float s = Mathf.Max(ir.width / 16f, ir.height / 9f) * z;
            float iw = 16f * s, ih = 9f * s;
            // the window's centre drifts from the middle of the picture to its subject (the other way on a pull-out)
            var f = Vector2.Lerp(new Vector2(0.5f, 0.5f), c.focus, pushIn ? e : 1f - e * 0.5f);
            float x = Mathf.Clamp(ir.width * 0.5f - f.x * iw, ir.width - iw, 0f);
            float y = Mathf.Clamp(ir.height * 0.5f - f.y * ih, ir.height - ih, 0f);
            var o = GUI.color;
            var tex = recapTex != null ? recapTex[i] : null;
            if (tex != null)
            {
                // just the part of it that falls in the rect (its v runs up from the bottom)
                float uw = ir.width / iw, vh = ir.height / ih;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTextureWithTexCoords(ir, tex, new Rect(-x / iw, 1f - (-y / ih) - vh, uw, vh));
            }
            else
            {
                // drawn in code: the whole of it, fitted inside the rect (on a narrow screen a crop would cut the note or the
                // card in half), on its own ground; the same slow push-in
                float sd = Mathf.Min(ir.width / 16f, ir.height / 9f) * Mathf.Lerp(1f, 1.06f, pushIn ? e : 1f - e);
                float dw = 16f * sd, dh = 9f * sd;
                RecapDrawn(c.still, new Rect(ir.x + (ir.width - dw) * 0.5f, ir.y + (ir.height - dh) * 0.5f, dw, dh), alpha, ir);
            }
            GUI.color = o;
        }

        /// <summary>The words of a card: when, its name, the narration (each sentence as its time comes), the lines, then
        /// in which chapter he learned it (or the boss's finisher) and the threads. The size steps down until it fits.</summary>
        void RcText(RecapCard c, int i, float t0, float x0, float y0, float tw, float avail)
        {
            var red = new Color(0.8f, 0.06f, 0.07f);
            var at = rcAt[i];
            float a = Mathf.Clamp01(t0 / 0.6f);
            int size = RcFit(i, tw, avail, out float chipsH);
            float y = y0;
            rcCap.alignment = TextAnchor.MiddleLeft;
            rcCap.fontSize = 15;
            RcLabel(new Rect(x0, y, tw, 22f), Spaced(c.when), rcCap, new Color(red.r + 0.15f, red.g + 0.15f, red.b + 0.15f, a));
            y += 24f;
            rcHead.alignment = TextAnchor.UpperLeft;
            rcHead.fontSize = RcTitleSize(c.title, tw);
            RcLabel(new Rect(x0, y, tw, 48f), c.title, rcHead, new Color(1f, 1f, 1f, a));
            y += 46f;
            Fill(new Rect(x0, y, 80f * a, 3f), red);
            y += 13f;
            rcBody.alignment = TextAnchor.UpperLeft;
            rcBody.fontSize = size;
            for (int k = 0; k < c.narr.Length; k++)
            {
                float hh = rcBody.CalcHeight(new GUIContent(c.narr[k]), tw);
                float ak = Mathf.Clamp01((t0 - at[k]) / 0.5f);
                if (ak > 0f) RcLabel(new Rect(x0, y + (1f - ak) * 4f, tw, hh), c.narr[k], rcBody, new Color(1f, 1f, 1f, 0.92f * ak));
                y += hh + 5f;
            }
            y += 6f;
            for (int q = 0; q < c.quotes.Length; q++)
            {
                string who = QuoteWho(c.quotes[q]), line = "“" + QuoteLine(c.quotes[q]) + "”";
                var col = who.StartsWith("YOU") || who.StartsWith("HIS") ? new Color(1f, 0.35f, 0.33f) : who.StartsWith("HER") || who.StartsWith("MAYA") ? OffColor : BossColor;
                rcBody.fontSize = size - 1;
                float qh = rcBody.CalcHeight(new GUIContent(line), tw - 14f);
                float aq = Mathf.Clamp01((t0 - at[c.narr.Length + q]) / 0.5f);
                if (aq > 0f)
                {
                    Fill(new Rect(x0, y + 3f, 3f, 18f + qh), Ac(col, aq));
                    rcCap.fontSize = 13;
                    RcLabel(new Rect(x0 + 12f, y, tw - 12f, 18f), Spaced(who), rcCap, Ac(col, aq));
                    RcLabel(new Rect(x0 + 12f, y + 18f, tw - 14f, qh), line, rcBody, new Color(1f, 1f, 1f, aq));
                }
                y += 18f + qh + 8f;
            }
            // what it is in the whole: when he found it out, or the finisher; then the threads
            float last = at.Length > 0 ? at[at.Length - 1] : 0f;
            float af = Mathf.Clamp01((t0 - Mathf.Min(last, 2.4f)) / 0.6f);
            string foot = RcFoot(c);
            float yb = y + 2f;
            if (foot != null && af > 0f)
            {
                Fill(new Rect(x0, yb + 8f, 6f, 6f), Ac(c.fin != null ? Color.white : red, af));
                rcCap.fontSize = 13;
                RcLabel(new Rect(x0 + 14f, yb, tw - 14f, 22f), Spaced(foot), rcCap, new Color(1f, 1f, 1f, 0.75f * af));
            }
            RcChips(c, i, x0, yb + (foot != null ? 26f : 4f), tw, af);
            rcBody.fontSize = 20;
        }

        static string RcFoot(RecapCard c)
        {
            if (c.fin != null) return "FINISHER  ·  " + c.fin;
            if (c.learned.Length == 0) return null;
            var s = new System.Text.StringBuilder(c.learned.Length == 1 ? "HE LEARNED THIS IN CHAPTER " : "HE LEARNED THIS IN CHAPTERS ");
            for (int k = 0; k < c.learned.Length; k++)
            {
                if (k > 0) s.Append(k == c.learned.Length - 1 ? " AND " : ", ");
                s.Append(c.learned[k]);
            }
            return s.ToString();
        }

        int RcTitleSize(string title, float tw)
        {
            rcHead.fontSize = 40;
            float tw0 = rcHead.CalcSize(new GUIContent(title)).x;
            return tw0 > tw ? Mathf.Max(26, Mathf.FloorToInt(40f * tw / tw0)) : 40;
        }

        // the last fit (it's only worked out again when the card or the column changes)
        int rcFitCard = -1, rcFitSize;
        float rcFitTw, rcFitAvail, rcFitChips;

        /// <summary>The body size (21 down to 15) at which all of a card's words fit the column.</summary>
        int RcFit(int idx, float tw, float avail, out float chipsH)
        {
            var c = Recap[idx];
            if (idx == rcFitCard && Mathf.Abs(tw - rcFitTw) < 0.5f && Mathf.Abs(avail - rcFitAvail) < 0.5f) { chipsH = rcFitChips; return rcFitSize; }
            int size = RcFitNow(c, tw, avail, out chipsH);
            rcFitCard = idx; rcFitTw = tw; rcFitAvail = avail; rcFitChips = chipsH; rcFitSize = size;
            return size;
        }

        int RcFitNow(RecapCard c, float tw, float avail, out float chipsH)
        {
            chipsH = RcChipRows(c, tw) * 28f;
            float fixedH = 24f + 46f + 13f + 6f + 2f + chipsH + (RcFoot(c) != null ? 26f : 4f);      // (as RcText lays it out)
            for (int s = 21; s > 15; s--)
            {
                float hh = fixedH;
                rcBody.fontSize = s;
                foreach (var n in c.narr) hh += rcBody.CalcHeight(new GUIContent(n), tw) + 5f;
                rcBody.fontSize = s - 1;
                foreach (var q in c.quotes) hh += 18f + rcBody.CalcHeight(new GUIContent("“" + QuoteLine(q) + "”"), tw - 14f) + 8f;
                if (hh <= avail) return s;
            }
            return 15;
        }

        // ---------------------------------------------------------------- the threads: chips, icons

        float RcChipW(string th)
        {
            int k = System.Array.IndexOf(ThreadCode, th);
            rcCap.fontSize = 12;
            return 30f + rcCap.CalcSize(new GUIContent(k >= 0 ? ThreadName[k] : th)).x;
        }

        int RcChipRows(RecapCard c, float tw)
        {
            int rows = c.threads.Length > 0 ? 1 : 0;
            float x = 0f;
            foreach (var th in c.threads)
            {
                float cw = RcChipW(th);
                if (x > 0f && x + cw > tw) { rows++; x = 0f; }
                x += cw + 6f;
            }
            return rows;
        }

        void RcChips(RecapCard c, int i, float x0, float y0, float tw, float a)
        {
            float x = x0, y = y0;
            foreach (var th in c.threads)
            {
                int k = System.Array.IndexOf(ThreadCode, th);
                if (k < 0) continue;
                float cw = RcChipW(th);
                if (x > x0 && x + cw > x0 + tw) { x = x0; y += 28f; }
                var r = new Rect(x, y, cw, 24f);
                bool fresh = rcFirst[k] == i;                         // it enters here: lit, and a beat of pulse
                float pulse = fresh ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f) : 0f;
                Fill(r, Ac(ThreadCol[k], (fresh ? 0.32f + 0.12f * pulse : 0.16f) * a));
                Fill(new Rect(r.x, r.y, 3f, r.height), Ac(ThreadCol[k], a));
                RcIcon(k, new Rect(r.x + 7f, r.y + 5f, 14f, 14f), a);
                rcCap.fontSize = 12;
                rcCap.alignment = TextAnchor.MiddleLeft;
                RcLabel(new Rect(r.x + 25f, r.y, cw - 25f, r.height), ThreadName[k], rcCap, new Color(1f, 1f, 1f, 0.92f * a));
                x += cw + 6f;
            }
        }

        /// <summary>A thread's little sign, in its colour: the book, V., a ring, a bow, the walkie, a blade, a card.</summary>
        void RcIcon(int k, Rect r, float a)
        {
            var col = Ac(ThreadCol[k], a);
            var o = GUI.color;
            switch (k)
            {
                case 0:                                                           // the book: a cover and its spine
                    Fill(new Rect(r.x + 2f, r.y, r.width - 3f, r.height), col);
                    Fill(new Rect(r.x + 2f, r.y, 3f, r.height), new Color(0f, 0f, 0f, 0.45f * a));
                    break;
                case 1:                                                           // V.
                    rcCap.fontSize = 13;
                    rcCap.alignment = TextAnchor.MiddleCenter;
                    rcCap.normal.textColor = col;
                    GUI.Label(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), "V.", rcCap);
                    rcCap.alignment = TextAnchor.MiddleLeft;
                    break;
                case 2:                                                           // the ring
                    if (ring != null) { GUI.color = col; GUI.DrawTexture(r, ring); }
                    break;
                case 3:                                                           // the bow: two loops and the knot
                    if (disc != null)
                    {
                        GUI.color = col;
                        GUI.DrawTexture(new Rect(r.x, r.y + 2f, r.width * 0.5f, r.height * 0.6f), disc);
                        GUI.DrawTexture(new Rect(r.center.x, r.y + 2f, r.width * 0.5f, r.height * 0.6f), disc);
                    }
                    Fill(new Rect(r.center.x - 2f, r.y + 4f, 4f, r.height - 4f), col);
                    break;
                case 4:                                                           // the walkie (Walkie.fbx from the front): its tall body,
                    {                                                             // a knob on top, the antenna at its right with the ball
                        var dark = new Color(0f, 0f, 0f, 0.5f * a);               // tip, the LCD and the round grille
                        Fill(new Rect(r.x + 4f, r.y + 4f, 6f, r.height - 4f), col);
                        Fill(new Rect(r.x + 8.5f, r.y + 1.5f, 1.5f, 3f), col);
                        Fill(new Rect(r.x + 5f, r.y + 3f, 1.5f, 1f), col);
                        Fill(new Rect(r.x + 5f, r.y + 5.5f, 4f, 2f), dark);
                        if (circle != null)
                        {
                            GUI.color = col;
                            GUI.DrawTexture(new Rect(r.x + 8f, r.y, 2.5f, 2.5f), circle);
                            GUI.color = dark;
                            GUI.DrawTexture(new Rect(r.x + 5.5f, r.y + 9f, 3f, 3f), circle);
                        }
                        break;
                    }
                case 5:                                                           // a blade
                    {
                        var m0 = GUI.matrix;
                        GUIUtility.RotateAroundPivot(40f, (Vector2)GUI.matrix.MultiplyPoint3x4(r.center));
                        Fill(new Rect(r.center.x - 1.5f, r.y - 1f, 3f, r.height + 2f), col);
                        Fill(new Rect(r.center.x - 2.5f, r.y + r.height * 0.62f, 5f, 2f), col);
                        GUI.matrix = m0;
                        break;
                    }
                case 6:                                                           // his card
                    Fill(new Rect(r.x, r.y + 3f, r.width, r.height - 6f), col);
                    Fill(new Rect(r.x + 2f, r.y + 6f, r.width - 4f, 1.5f), new Color(0f, 0f, 0f, 0.5f * a));
                    break;
            }
            GUI.color = o;
        }

        // ---------------------------------------------------------------- the timeline

        float RcCardX(int i, float x0, float x1)
        {
            int n = Recap.Length;
            const float gap = 22f;
            float cell = (x1 - x0 - 2f * gap) / n;
            return x0 + Recap[i].act * gap + (i + 0.5f) * cell;
        }

        int RcCardNear(float gx)
        {
            var v = TrainingLayout.View.Of(Screen.width, Screen.height, Screen.safeArea, scale);
            float w = Screen.width / scale, x0 = v.l + 36f, x1 = w - v.r - 36f;
            int best = -1;
            float bd = 1e9f;
            for (int i = 0; i < Recap.Length; i++)
            {
                float d = Mathf.Abs(RcCardX(i, x0, x1) - gx);
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        /// <summary>How much of the timeline is on screen: none on the title, fading in on WHO'S WHO's second second.</summary>
        float RcBandAlpha(int seg, float t0) => seg < 1 || seg > SegChain ? 0f : seg == 1 ? Mathf.Clamp01((t0 - 1f) / 1f) : 1f;

        /// <summary>The bar along the bottom: the three acts, a dot for each card (the one on screen red), the threads woven
        /// so far in their colours, when each part happened, and from a backstory card, an arc to the chapter he learned it in.</summary>
        void RcBandGUI(float w, float h, TrainingLayout.View v, int seg, float t0)
        {
            int n = Recap.Length;
            int cur = seg >= SegCards && seg < SegChain ? seg - SegCards : seg == SegChain ? n : -1;
            float x0 = v.l + 36f, x1 = w - v.r - 36f, ty = h - v.b - RcBandH;
            float ba = RcBandAlpha(seg, t0);
            var red = new Color(0.8f, 0.06f, 0.07f);
            float lineY = ty + 62f;
            int curAct = cur >= 0 && cur < n ? Recap[cur].act : -1;
            // the acts
            for (int act = 0; act < 3; act++)
            {
                int first = -1, lastI = -1;
                for (int i = 0; i < n; i++) if (Recap[i].act == act) { if (first < 0) first = i; lastI = i; }
                if (first < 0) continue;
                float cell = (x1 - x0 - 44f) / n;
                float ax0 = RcCardX(first, x0, x1) - cell * 0.5f, ax1 = RcCardX(lastI, x0, x1) + cell * 0.5f;
                bool on = act == curAct;
                Fill(new Rect(ax0, lineY, ax1 - ax0, 2f), new Color(1f, 1f, 1f, (on ? 0.5f : 0.25f) * ba));
                rcCap.fontSize = 12;
                rcCap.alignment = TextAnchor.MiddleCenter;
                string label = Spaced(RecapActNum[act] + "  ·  " + RecapActs[act]);
                if (rcCap.CalcSize(new GUIContent(label)).x > ax1 - ax0 + 10f) label = Spaced(RecapActNum[act]);
                RcLabel(new Rect(ax0 - 20f, ty + 2f, ax1 - ax0 + 40f, 18f), label, rcCap, new Color(1f, 1f, 1f, (on ? 0.9f : 0.4f) * ba));
            }
            // the threads, woven up to the card on screen
            for (int k = 0; k < ThreadCode.Length; k++)
            {
                if (rcFirst[k] < 0 || cur < rcFirst[k]) continue;
                float ly = ty + 24f + k * 5f;
                float xa = RcCardX(rcFirst[k], x0, x1), xb = RcCardX(Mathf.Min(rcLast[k], cur), x0, x1);
                Fill(new Rect(xa, ly, Mathf.Max(2f, xb - xa), 2f), Ac(ThreadCol[k], 0.7f * ba));
                for (int i = rcFirst[k]; i <= Mathf.Min(rcLast[k], cur); i++)
                    if (System.Array.IndexOf(Recap[i].threads, ThreadCode[k]) >= 0)
                        Fill(new Rect(RcCardX(i, x0, x1) - 2f, ly - 1f, 4f, 4f), Ac(ThreadCol[k], 0.95f * ba));
            }
            // the dots, and when
            float labelEdge = -1e9f;
            int shown = -1;                                                       // the card whose label the one on screen shows
            if (cur >= 0 && cur < n) for (int j = cur; j >= 0 && shown < 0; j--) if (!string.IsNullOrEmpty(Recap[j].axis)) shown = j;
            rcCap.fontSize = 11;
            rcCap.alignment = TextAnchor.MiddleLeft;
            // the room the card on screen's label takes (drawn after, centred on its dot): no other label goes in it,
            // where its backing would cut it to a fragment
            float curL = 1e9f, curR = -1e9f;
            if (cur >= 0 && cur < n)
            {
                string cw = !string.IsNullOrEmpty(Recap[cur].axis) ? Recap[cur].axis : RcAxisOf(cur);
                float clw = rcCap.CalcSize(new GUIContent(cw)).x;
                curL = Mathf.Clamp(RcCardX(cur, x0, x1) - clw * 0.5f, v.l + 6f, w - v.r - clw - 6f) - 8f;
                curR = curL + clw + 16f;
            }
            for (int i = 0; i < n; i++)
            {
                float x = RcCardX(i, x0, x1);
                bool isCur = i == cur, done = i < cur;
                float s = isCur ? 11f : 6f;
                Fill(new Rect(x - s * 0.5f, lineY + 1f - s * 0.5f, s, s), isCur ? Ac(red, ba) : new Color(1f, 1f, 1f, (done ? 0.75f : 0.3f) * ba));
                if (string.IsNullOrEmpty(Recap[i].axis) || isCur || i == shown) continue;
                float lw = rcCap.CalcSize(new GUIContent(Recap[i].axis)).x;
                if (x - 3f < labelEdge + 6f || x - 3f + lw > x1 + 30f || (x - 3f < curR && x - 3f + lw > curL)) continue;
                RcLabel(new Rect(x - 3f, lineY + 7f, lw + 4f, 16f), Recap[i].axis, rcCap, new Color(1f, 1f, 1f, 0.42f * ba));
                labelEdge = x - 3f + lw;
            }
            if (cur >= 0 && cur < n)
            {
                // the card on screen: when (in front of the others), and where he learned it
                var c = Recap[cur];
                string when = !string.IsNullOrEmpty(c.axis) ? c.axis : RcAxisOf(cur);
                float lw = rcCap.CalcSize(new GUIContent(when)).x;
                float lx = Mathf.Clamp(RcCardX(cur, x0, x1) - lw * 0.5f, v.l + 6f, w - v.r - lw - 6f);
                Fill(new Rect(lx - 4f, lineY + 7f, lw + 8f, 16f), new Color(0.012f, 0.012f, 0.016f, 0.95f));
                RcLabel(new Rect(lx, lineY + 7f, lw + 4f, 16f), when, rcCap, new Color(1f, 0.55f, 0.5f, ba));
                float aa = Mathf.Clamp01((t0 - 2.4f) / 0.8f);
                if (aa > 0f)
                    foreach (int ch in c.learned)
                        if (ch > 0 && ch < rcChapterCard.Length && rcChapterCard[ch] >= 0) RcArc(RcCardX(cur, x0, x1), RcCardX(rcChapterCard[ch], x0, x1), lineY - 2f, ty + 21f, aa);
            }
            rcCap.alignment = TextAnchor.MiddleLeft;
        }

        /// <summary>The time label a card goes under (the last one given before it).</summary>
        static string RcAxisOf(int i)
        {
            for (int j = i; j >= 0; j--) if (!string.IsNullOrEmpty(Recap[j].axis)) return Recap[j].axis;
            return "";
        }

        /// <summary>A dotted arc over the timeline, from a moment to the chapter where he found it out. Its top (`top`)
        /// runs under the act names, not through them.</summary>
        void RcArc(float xa, float xb, float y, float top, float a)
        {
            var col = new Color(1f, 0.55f, 0.5f, 0.85f * a);
            float len = Mathf.Abs(xb - xa);
            int dots = Mathf.Max(6, Mathf.RoundToInt(len / 5f));
            float grow = Mathf.Clamp01(a * 1.2f);
            for (int d = 0; d <= dots * grow; d++)
            {
                float u = d / (float)dots;
                float x = Mathf.Lerp(xa, xb, u), yy = y - (y - top) * 4f * u * (1f - u);
                Fill(new Rect(x - 1f, yy - 1f, 2f, 2f), col);
            }
            if (grow >= 1f && ring != null)
            {
                var o = GUI.color;
                GUI.color = col;
                GUI.DrawTexture(new Rect(xb - 8f, y - 6f, 16f, 16f), ring);
                GUI.color = o;
            }
        }

        // ---------------------------------------------------------------- WHY IT HAPPENED, and the end

        void RcChainGUI(float w, float h, TrainingLayout.View v, float t0)
        {
            var red = new Color(0.8f, 0.06f, 0.07f);
            float a0 = Mathf.Clamp01(t0 / 0.8f);
            float x0 = v.l + 30f, x1 = w - v.r - 30f;
            float top = v.t + 58f;
            rcHead.fontSize = 40;
            rcHead.alignment = TextAnchor.UpperCenter;
            RcLabel(new Rect(0, top - 8f, w, 50f), Spaced("WHY IT HAPPENED"), rcHead, new Color(1f, 1f, 1f, a0));
            rcHead.alignment = TextAnchor.UpperLeft;
            Fill(new Rect(w * 0.5f - 80f * a0, top + 40f, 160f * a0, 3f), Ac(red, a0));
            int n = Chain.Length;
            int perRow = w >= 1050f ? 6 : w >= 850f ? 5 : 4;
            int rows = (n + perRow - 1) / perRow;
            float gap = 30f, bw = (x1 - x0 - gap * (perRow - 1)) / perRow, bh = 56f;
            float avail = h - v.b - RcBandH - 10f - (top + 56f);
            float rowGap = Mathf.Clamp((avail - rows * bh) / Mathf.Max(1, rows - 1), 22f, 46f);
            float gridTop = top + 56f + Mathf.Max(0f, (avail - rows * bh - (rows - 1) * rowGap) * 0.4f);
            rcCap.wordWrap = true;
            rcCap.fontSize = RcChainSize(bw - 12f, bh - 8f);
            rcCap.alignment = TextAnchor.MiddleCenter;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Clamp01((t0 - RcChainLead - i * RcChainStep) / 0.5f);
                if (a <= 0f) break;
                int row = i / perRow, col = i % perRow;
                if (row % 2 == 1) col = perRow - 1 - col;                           // snake-wise: the eye follows the arrows
                var r = new Rect(x0 + col * (bw + gap), gridTop + row * (bh + rowGap), bw, bh);
                bool last = i == n - 1;
                Fill(r, last ? Ac(red, a) : new Color(1f, 1f, 1f, 0.09f * a));
                Fill(new Rect(r.x, r.y, 3f, r.height), Ac(red, a));
                RcLabel(new Rect(r.x + 8f, r.y, r.width - 12f, r.height), Chain[i], rcCap, new Color(1f, 1f, 1f, a));
                // the arrow to the next
                if (i < n - 1 && t0 > RcChainLead + (i + 1) * RcChainStep)
                {
                    int nr = (i + 1) / perRow;
                    var ac = new Color(1f, 1f, 1f, 0.6f);
                    if (nr == row)
                    {
                        bool right = row % 2 == 0;
                        float ax = right ? r.xMax + 5f : r.x - gap + 5f, ay = r.center.y;
                        Fill(new Rect(ax, ay - 1f, gap - 10f, 2f), ac);
                        RcHead(new Vector2(right ? ax + gap - 10f : ax, ay), right ? 0f : 180f, ac);
                    }
                    else
                    {
                        Fill(new Rect(r.center.x - 1f, r.yMax + 4f, 2f, rowGap - 8f), ac);
                        RcHead(new Vector2(r.center.x, r.yMax + rowGap - 4f), 90f, ac);
                    }
                }
            }
            rcCap.wordWrap = false;
            rcCap.alignment = TextAnchor.MiddleLeft;
        }

        float rcChainFitW = -1f;
        int rcChainFitSize = 14;

        /// <summary>The size (14 down to 11) at which every link's words fit inside its box (`tw` wide, `th` tall), wrapped.</summary>
        int RcChainSize(float tw, float th)
        {
            if (Mathf.Abs(tw - rcChainFitW) < 0.5f) return rcChainFitSize;
            int size = 14;
            for (; size > 11; size--)
            {
                rcCap.fontSize = size;
                bool fits = true;
                foreach (var c in Chain) if (rcCap.CalcHeight(new GUIContent(c), tw) > th) { fits = false; break; }
                if (fits) break;
            }
            rcChainFitW = tw;
            rcChainFitSize = size;
            return size;
        }

        /// <summary>An arrowhead at p, pointing at `deg` (0 right, 90 down, 180 left).</summary>
        void RcHead(Vector2 p, float deg, Color col)
        {
            var m0 = GUI.matrix;
            GUIUtility.RotateAroundPivot(deg, (Vector2)GUI.matrix.MultiplyPoint3x4(p));
            GUIUtility.RotateAroundPivot(45f, (Vector2)GUI.matrix.MultiplyPoint3x4(p));
            Fill(new Rect(p.x - 6f, p.y - 6f, 7f, 2f), col);
            Fill(new Rect(p.x - 1f, p.y - 6f, 2f, 7f), col);
            GUI.matrix = m0;
        }

        void RcEndGUI(float w, float h, float t0)
        {
            var red = new Color(0.8f, 0.06f, 0.07f);
            float a = Mathf.Clamp01(t0 / 1.2f) * Mathf.Clamp01((RcEndSecs - t0) / 1.0f);
            rcHead.fontSize = 84;
            rcHead.alignment = TextAnchor.MiddleCenter;
            float tw = rcHead.CalcSize(new GUIContent(Spaced("HE CAME HOME"))).x;
            if (tw > w - 60f) rcHead.fontSize = Mathf.FloorToInt(84f * (w - 60f) / tw);
            RcLabel(new Rect(0, h * 0.38f, w, 100), Spaced("HE CAME HOME"), rcHead, new Color(1f, 1f, 1f, a));
            rcHead.alignment = TextAnchor.UpperLeft;
            rcHead.fontSize = 40;
            Fill(new Rect(w * 0.5f - 140 * a, h * 0.38f + 104, 280 * a, 3), Ac(red, a));
        }

        // ---------------------------------------------------------------- the pictures drawn here

        /// <summary>The cards with no still, drawn: the book's page, the vault, Harrow's card and Elena's note, the key and
        /// V.'s note, the open box, the phone on the kitchen floor. `r` is a 16:9 picture (cropped by its card's rect).</summary>
        void RecapDrawn(string what, Rect r, float a, Rect bg)
        {
            Fill(bg, new Color(0.08f, 0.08f, 0.09f, a));
            var st = rcHand;
            st.wordWrap = false;
            st.alignment = TextAnchor.MiddleLeft;
            switch (what)
            {
                case "@book":
                    {
                        var pg = new Rect(r.x + r.width * 0.12f, r.y + r.height * 0.1f, r.width * 0.76f, r.height * 0.8f);
                        Fill(new Rect(pg.x - 8, pg.y - 6, pg.width + 16, pg.height + 12), new Color(0.02f, 0.02f, 0.025f, a));
                        Fill(pg, new Color(0.84f, 0.83f, 0.79f, a));
                        Fill(new Rect(pg.center.x - 1, pg.y, 2, pg.height), new Color(0f, 0f, 0f, 0.4f * a));
                        st.fontSize = Mathf.RoundToInt(pg.height * 0.055f);
                        st.normal.textColor = new Color(0.1f, 0.1f, 0.12f, a);
                        string[] rows = { "K. ADLER  ·  40  ·  V.", "R. MOSS  ·  25  ·  V.", "T. VANCE  ·  30  ·  V.", "S. ORLOV  ·  50  ·  V.", "P. KANE  ·  35  ·  V.", "M. HOLT  ·  20  ·  V." };
                        for (int i = 0; i < rows.Length; i++) GUI.Label(new Rect(pg.x + pg.width * 0.04f, pg.y + pg.height * (0.08f + i * 0.14f), pg.width * 0.46f, pg.height * 0.1f), rows[i], st);
                        string[] rows2 = { "D. GRAY  ·  45  ·  V.", "L. FINCH  ·  60  ·  V.", "A. STROM  ·  30  ·  V.", "J. LOWE  ·  40  ·  V.", "E. NASH  ·  25  ·  V." };
                        for (int i = 0; i < rows2.Length; i++) GUI.Label(new Rect(pg.center.x + pg.width * 0.04f, pg.y + pg.height * (0.08f + i * 0.14f), pg.width * 0.46f, pg.height * 0.1f), rows2[i], st);
                        st.normal.textColor = new Color(0.62f, 0.05f, 0.06f, a);
                        GUI.Label(new Rect(pg.center.x + pg.width * 0.04f, pg.y + pg.height * 0.78f, pg.width * 0.46f, pg.height * 0.1f), "41 — I'M OUT.", st);
                        break;
                    }
                case "@box":
                    {
                        rcCap.alignment = TextAnchor.MiddleCenter;
                        for (int i = 0; i < 5; i++) for (int j = 0; j < 4; j++)
                        {
                            var cell = new Rect(r.x + r.width * (0.06f + i * 0.18f), r.y + r.height * (0.08f + j * 0.22f), r.width * 0.16f, r.height * 0.19f);
                            Fill(cell, new Color(0.3f, 0.3f, 0.31f, a));
                            Fill(new Rect(cell.center.x - cell.width * 0.04f, cell.y + cell.height * 0.66f, cell.width * 0.08f, cell.height * 0.12f), new Color(0.12f, 0.12f, 0.13f, a));
                            bool it = i == 2 && j == 1;
                            rcCap.fontSize = Mathf.RoundToInt(r.height * 0.06f);
                            rcCap.normal.textColor = it ? new Color(1f, 1f, 1f, a) : new Color(0.6f, 0.6f, 0.6f, a);
                            GUI.Label(new Rect(cell.x, cell.y, cell.width, cell.height * 0.6f), (415 + i + j * 5 - 5).ToString(), rcCap);
                            if (it) Fill(new Rect(cell.x, cell.yMax - 3, cell.width, 3), new Color(0.8f, 0.06f, 0.07f, a));
                        }
                        rcCap.alignment = TextAnchor.MiddleLeft;
                        break;
                    }
                case "@card":
                    {
                        var c = new Rect(r.x + r.width * 0.2f, r.y + r.height * 0.3f, r.width * 0.36f, r.height * 0.36f);
                        Fill(c, new Color(0.93f, 0.93f, 0.91f, a));
                        rcCap.alignment = TextAnchor.MiddleCenter;
                        rcCap.fontSize = Mathf.RoundToInt(c.height * 0.14f);
                        rcCap.normal.textColor = new Color(0.05f, 0.05f, 0.06f, a);
                        GUI.Label(new Rect(c.x, c.y + c.height * 0.28f, c.width, c.height * 0.2f), "DET. J. HARROW", rcCap);
                        rcCap.fontSize = Mathf.RoundToInt(c.height * 0.08f);
                        GUI.Label(new Rect(c.x, c.y + c.height * 0.55f, c.width, c.height * 0.15f), Spaced("ORGANISED CRIME"), rcCap);
                        rcCap.alignment = TextAnchor.MiddleLeft;
                        var m0 = GUI.matrix;
                        var nr = new Rect(r.x + r.width * 0.59f, r.y + r.height * 0.2f, r.width * 0.34f, r.height * 0.56f);
                        GUIUtility.RotateAroundPivot(3f, (Vector2)GUI.matrix.MultiplyPoint3x4(nr.center));
                        Fill(nr, new Color(0.86f, 0.85f, 0.8f, a));
                        st.fontSize = Mathf.RoundToInt(nr.height * 0.085f);
                        st.wordWrap = true;
                        st.alignment = TextAnchor.UpperLeft;
                        st.normal.textColor = new Color(0.1f, 0.1f, 0.13f, a);
                        GUI.Label(new Rect(nr.x + 12, nr.y + 10, nr.width - 24, nr.height - 20), "He came again.\nSays you'd be safe\nif you talk.\nCall him?\n        — E.", st);
                        GUI.matrix = m0;
                        break;
                    }
                case "@note":
                    {
                        // his key on its tag (as chapter 1 shows it), and V.'s orders beside it
                        if (rcKeyTex == null) rcKeyTex = KeyTagTexture(256, 384);
                        if (rcMarkTex == null) rcMarkTex = BankMark(128, new Color(0.74f, 0.74f, 0.74f));
                        float kh = r.height * 0.82f, kw = kh * 256f / 384f;
                        var kr = new Rect(r.x + r.width * 0.2f, r.y + (r.height - kh) * 0.5f, kw, kh);
                        var o = GUI.color;
                        GUI.color = new Color(1f, 1f, 1f, a);
                        GUI.DrawTexture(kr, rcKeyTex);
                        float ms = kw * 0.34f;
                        GUI.DrawTexture(new Rect(kr.center.x - ms * 0.5f, kr.y + kh * 0.44f, ms, ms), rcMarkTex);
                        GUI.color = o;
                        rcCap.alignment = TextAnchor.MiddleCenter;
                        rcCap.fontSize = Mathf.Max(6, Mathf.RoundToInt(kh * 0.04f));
                        rcCap.normal.textColor = new Color(0.82f, 0.82f, 0.8f, a);
                        GUI.Label(new Rect(kr.x, kr.y + kh * 0.715f, kw, kh * 0.05f), Spaced("MERIDIAN TRUST"), rcCap);
                        rcHead.alignment = TextAnchor.MiddleCenter;
                        rcHead.fontSize = Mathf.Max(8, Mathf.RoundToInt(kh * 0.075f));
                        rcHead.normal.textColor = new Color(0.86f, 0.86f, 0.84f, a);
                        GUI.Label(new Rect(kr.x, kr.y + kh * 0.8f, kw, kh * 0.09f), "Nº 417", rcHead);
                        rcHead.alignment = TextAnchor.UpperLeft;
                        rcHead.normal.textColor = Color.white;
                        rcCap.alignment = TextAnchor.MiddleLeft;
                        float nh = r.height * 0.56f, nw = nh * 1.55f;
                        var nr = new Rect(r.x + r.width * 0.5f, r.y + (r.height - nh) * 0.5f, nw, nh);
                        var m0 = GUI.matrix;
                        GUIUtility.RotateAroundPivot(-2.5f, (Vector2)GUI.matrix.MultiplyPoint3x4(nr.center));
                        Fill(new Rect(nr.x - 3, nr.y - 3, nr.width + 6, nr.height + 6), new Color(0f, 0f, 0f, 0.7f * a));
                        Fill(nr, new Color(0.84f, 0.83f, 0.8f, a));
                        Fill(new Rect(nr.x, nr.y + nh * 0.5f, nw, 1.5f), new Color(0.6f, 0.6f, 0.58f, a));
                        for (int i = 0; i < 4; i++)
                            Fill(new Rect(nr.x + nw * 0.06f, nr.y + nh * (0.3f + i * 0.17f), nw * 0.88f, 1f), new Color(0.7f, 0.7f, 0.72f, 0.6f * a));
                        st.fontSize = Mathf.RoundToInt(nh * 0.095f);
                        st.wordWrap = true;
                        st.normal.textColor = new Color(0.1f, 0.1f, 0.12f, a);
                        GUI.Label(new Rect(nr.x + nw * 0.08f, nr.y + nh * 0.08f, nw * 0.86f, nh * 0.84f), "Only his hand opens 417.\nKeep him alive till nine.\nGet the book.\nThen finish him.\n\n                    — V.", st);
                        GUI.matrix = m0;
                        break;
                    }
                case "@open":
                    {
                        // box 417 open, from above: the book, two passports, the ring, the deed and the letter on it
                        Fill(bg, new Color(0.05f, 0.05f, 0.055f, a));
                        var bx = new Rect(r.x + r.width * 0.22f, r.y + r.height * 0.08f, r.width * 0.7f, r.height * 0.84f);
                        Fill(bx, new Color(0.2f, 0.2f, 0.21f, a));
                        var inner = new Rect(bx.x + bx.width * 0.03f, bx.y + bx.height * 0.05f, bx.width * 0.94f, bx.height * 0.9f);
                        Fill(inner, new Color(0.1f, 0.1f, 0.11f, a));
                        var book = new Rect(inner.x + inner.width * 0.06f, inner.y + inner.height * 0.12f, inner.width * 0.3f, inner.height * 0.76f);
                        Fill(new Rect(book.x + 4, book.y + 5, book.width, book.height), new Color(0f, 0f, 0f, 0.6f * a));
                        Fill(book, new Color(0.03f, 0.03f, 0.035f, a));
                        Fill(new Rect(book.xMax - 4f, book.y + 3f, 3f, book.height - 6f), new Color(0.7f, 0.69f, 0.65f, a));
                        Fill(new Rect(book.x + 5f, book.y, 3f, book.height), new Color(0.12f, 0.12f, 0.13f, a));
                        var m0 = GUI.matrix;
                        for (int i = 0; i < 2; i++)
                        {
                            var pp = new Rect(inner.x + inner.width * (0.42f + i * 0.12f), inner.y + inner.height * (0.1f + i * 0.04f), inner.width * 0.2f, inner.height * 0.42f);
                            GUIUtility.RotateAroundPivot(-8f + i * 7f, (Vector2)GUI.matrix.MultiplyPoint3x4(pp.center));
                            Fill(pp, new Color(0.26f, 0.26f, 0.28f, a));
                            Fill(new Rect(pp.x + 3, pp.y + 3, pp.width - 6, pp.height - 6), new Color(0.32f, 0.32f, 0.34f, a));
                            if (disc != null) { var o = GUI.color; GUI.color = new Color(0.75f, 0.75f, 0.72f, 0.8f * a); float d = pp.width * 0.42f; GUI.DrawTexture(new Rect(pp.center.x - d * 0.5f, pp.y + pp.height * 0.22f, d, d), disc); GUI.color = o; }
                            rcCap.alignment = TextAnchor.MiddleCenter;
                            rcCap.fontSize = Mathf.Max(6, Mathf.RoundToInt(pp.height * 0.08f));
                            rcCap.normal.textColor = new Color(0.8f, 0.8f, 0.78f, a);
                            GUI.Label(new Rect(pp.x, pp.y + pp.height * 0.68f, pp.width, pp.height * 0.14f), Spaced("PASSPORT"), rcCap);
                            GUI.matrix = m0;
                        }
                        rcCap.alignment = TextAnchor.MiddleLeft;
                        var env = new Rect(inner.x + inner.width * 0.45f, inner.y + inner.height * 0.6f, inner.width * 0.34f, inner.height * 0.3f);
                        var deed = new Rect(env.x + env.width * 0.32f, env.y - env.height * 0.16f, env.width * 1.12f, env.height * 1.3f);
                        GUIUtility.RotateAroundPivot(-5f, (Vector2)GUI.matrix.MultiplyPoint3x4(deed.center));
                        Fill(deed, new Color(0.68f, 0.67f, 0.62f, a));
                        rcCap.alignment = TextAnchor.UpperRight;
                        rcCap.fontSize = Mathf.Max(6, Mathf.RoundToInt(deed.height * 0.09f));
                        rcCap.normal.textColor = new Color(0.15f, 0.15f, 0.16f, a);
                        GUI.Label(new Rect(deed.x, deed.y + deed.height * 0.03f, deed.width * 0.95f, deed.height * 0.16f), "14 ALDER LANE", rcCap);
                        rcCap.alignment = TextAnchor.MiddleLeft;
                        GUI.matrix = m0;
                        GUIUtility.RotateAroundPivot(4f, (Vector2)GUI.matrix.MultiplyPoint3x4(env.center));
                        Fill(env, new Color(0.86f, 0.85f, 0.8f, a));
                        Fill(new Rect(env.x, env.y + env.height * 0.42f, env.width, 1.5f), new Color(0.65f, 0.64f, 0.6f, a));
                        st.fontSize = Mathf.Max(6, Mathf.RoundToInt(env.height * 0.2f));
                        st.normal.textColor = new Color(0.1f, 0.1f, 0.13f, a);
                        GUI.Label(new Rect(env.x + env.width * 0.1f, env.y + env.height * 0.5f, env.width * 0.8f, env.height * 0.4f), "to my lawyer", st);
                        GUI.matrix = m0;
                        if (ring != null)
                        {
                            var o = GUI.color;
                            GUI.color = new Color(0.95f, 0.92f, 0.82f, a);
                            float rs = inner.height * 0.17f;
                            GUI.DrawTexture(new Rect(inner.x + inner.width * 0.84f, inner.y + inner.height * 0.2f, rs, rs), ring);
                            GUI.color = o;
                        }
                        break;
                    }
                case "@phone":
                    {
                        // the phone on the kitchen floor, the line still open
                        Fill(bg, new Color(0.2f, 0.2f, 0.21f, a));
                        float tile = r.width / 8f;                                       // the tiles run on over the whole ground
                        for (float tx = r.x - tile * Mathf.Ceil((r.x - bg.x) / tile); tx < bg.xMax; tx += tile) Fill(new Rect(tx, bg.y, 1.5f, bg.height), new Color(0.12f, 0.12f, 0.13f, a));
                        for (float ty = r.y - tile * Mathf.Ceil((r.y - bg.y) / tile); ty < bg.yMax; ty += tile) Fill(new Rect(bg.x, ty, bg.width, 1.5f), new Color(0.12f, 0.12f, 0.13f, a));
                        float ph = r.height * 0.7f, pw = ph * 0.5f;
                        var pr = new Rect(r.center.x - pw * 0.5f, r.center.y - ph * 0.5f, pw, ph);
                        var m0 = GUI.matrix;
                        GUIUtility.RotateAroundPivot(-14f, (Vector2)GUI.matrix.MultiplyPoint3x4(pr.center));
                        Fill(new Rect(pr.x + 6, pr.y + 8, pr.width, pr.height), new Color(0f, 0f, 0f, 0.5f * a));
                        Fill(pr, new Color(0.03f, 0.03f, 0.035f, a));
                        var sc = new Rect(pr.x + pw * 0.06f, pr.y + ph * 0.05f, pw * 0.88f, ph * 0.9f);
                        Fill(sc, new Color(0.09f, 0.1f, 0.11f, a));
                        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f);
                        DrawRing(new Vector2(sc.center.x, sc.y + sc.height * 0.3f), pw * 0.22f + pulse * 3f, new Color(1f, 1f, 1f, 0.35f * a));
                        rcHead.alignment = TextAnchor.MiddleCenter;
                        rcHead.fontSize = Mathf.RoundToInt(ph * 0.12f);
                        rcHead.normal.textColor = new Color(1f, 1f, 1f, a);
                        GUI.Label(new Rect(sc.x, sc.y + sc.height * 0.22f, sc.width, sc.height * 0.16f), "V.", rcHead);
                        rcHead.alignment = TextAnchor.UpperLeft;
                        rcCap.alignment = TextAnchor.MiddleCenter;
                        rcCap.fontSize = Mathf.Max(6, Mathf.RoundToInt(ph * 0.045f));
                        rcCap.normal.textColor = new Color(1f, 1f, 1f, 0.7f * a);
                        GUI.Label(new Rect(sc.x, sc.y + sc.height * 0.5f, sc.width, sc.height * 0.08f), Spaced("CALL CONNECTED"), rcCap);
                        rcCap.alignment = TextAnchor.MiddleLeft;
                        GUI.matrix = m0;
                        break;
                    }
            }
            rcCap.normal.textColor = Color.white;
        }
    }
}
