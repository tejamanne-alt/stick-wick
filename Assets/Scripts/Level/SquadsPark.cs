using System.Collections;
using UnityEngine;

namespace ProjectInk
{
    public static partial class ArenaSquads
    {
        /// <summary>THE PARK at night, the Handler's men: a hunt. Runners in packs from three sides, men walking out of the dark
        /// behind the lane, torches looking for him. Their leader is THE TRACKER, a red headband: he keeps his torch on the
        /// hero and whistles, and knives come out of the dark from both sides at whoever is in the light.</summary>
        static readonly (int cap, int attackers, float tough, bool boss, string[] waves)[] Park =
        {
            (4, 2, 0.80f, false, new[] { "rush3", "pack3", "dark3", "rush5" }),
            (5, 2, 0.85f, false, new[] { "pack4", "rush4", "dark4", "pack5" }),
            (6, 2, 0.88f, false, new[] { "pincer3", "pack4", "crew5", "dark4" }),
            (6, 2, 0.92f, false, new[] { "knives1 rush3", "pack6", "crew6", "dark5" }),
            (7, 2, 0.95f, false, new[] { "dark4 pack3", "hands1 rush4", "crew6", "pincer4" }),
            (8, 2, 0.98f, false, new[] { "pack6 knives1", "pincer4", "crew6 dark3", "hands2 pack4" }),
            (8, 3, 1.00f, false, new[] { "pipes2 rush4", "pack8", "crew6 pipes1", "dark6 knives1", "hold pack3" }),
            (10, 3, 1.05f, false, new[] { "pack6 dark4", "crew7 pipes2", "pincer5 knives1", "hands2 pack5", "crew6 dark5" }),
            (8, 3, 1.05f, true,  new[] { "pack5 dark3", "crew6 pipes2" }),
        };

        static readonly Style ParkStyle = new Style
        {
            rounds = Park,
            pool = new[] { "pack7", "dark6", "pincer4", "crew6", "knives2 rush4", "hands2 pack4", "pipes3 dark3", "hold pack3" },
            last = "crew7 pack5",
            leader = "THE TRACKER  ·  RED HEADBAND",
            teach = "THE TRACKER  ·  RED HEADBAND: HIS WHISTLE BRINGS THE KNIVES",
            down = "TRACKER DOWN", downBanner = "THE TRACKER IS DOWN  ·  THEY'VE LOST YOU IN THE DARK",
        };
    }

    /// <summary>The park's squads (ArenaSquads.Park): torches, and the whistle.</summary>
    public partial class StoryIntro
    {
        Enemy pkTracker;
        float pkAt;
        int pkRun;

        const int ParkTorches = 3;                                     // (each is a volume of light: a phone draws three with ease)
        const float KnifeFrom = 10.5f;                                 // just out of the shot

        void ParkSquadsStart()
        {
            ParkSquadsClear();
            Enemy.CrowdDepth = 0.7f;                                   // (the lane's clear to 0.8, the footbridge's parapets are at 1.25)
        }

        void ParkSquadsClear()
        {
            pkRun++;
            pkTracker = null;
        }

        /// <summary>One more in: some of them carry torches.</summary>
        void ParkManIn(Enemy e)
        {
            if (e.Leader || Random.value > 0.4f) return;
            int lit = 0;
            foreach (var o in arMen) if (o != null && o.Alive && o.GetComponentInChildren<TorchHold>() != null) lit++;
            if (lit < ParkTorches) GiveTorch(e);
        }

        void ParkSquadsTick(int active)
        {
            var c = SquadLeader();
            if (c == null || arBossIn) { pkTracker = null; return; }
            if (c != pkTracker)
            {
                pkTracker = c;
                pkAt = Time.time + 4.5f;
                var torch = GiveTorch(c);
                if (torch != null) torch.lookAt = () => hero != null ? hero.Chest : c.Chest;     // on him, all the time
                return;
            }
            if (Time.time < pkAt || hero.IsGrabbed || hero.CinematicLock) return;
            if (!c.Order("taunt", 1.2f)) return;
            pkAt = Time.time + 10f;
            StartCoroutine(TrackerWhistles(c, pkRun));
        }

        IEnumerator TrackerWhistles(Enemy c, int run)
        {
            Sound.Play(Sfx.MusicNote, 0.9f, c.Chest, 2.4f);                             // two high notes, through his fingers
            Sound.PlayLater(Sfx.MusicNote, 0.22f, 0.9f, c.Chest);
            if (director != null) director.ShowBanner("HE'S MARKED YOU  ·  KNIVES", 1.6f);
            float t = 0f;
            while (t < 1.1f)
            {
                yield return null;
                t += Time.deltaTime;
                if (run != pkRun) yield break;
                if (c == null || !c.Ordering)
                {
                    if (director != null) director.AddStyle(150, "CUT OFF");
                    yield break;
                }
            }
            int side = Random.value < 0.5f ? -1 : 1, knives = arRound >= 7 ? 4 : 3;
            for (int i = 0; i < knives; i++, side = -side)
            {
                if (run != pkRun || hero.IsDead || c == null || !c.Alive) yield break;             // (he's down: they can't see him any more)
                if (!hero.CinematicLock && !hero.IsGrabbed)
                {
                    float x = hero.transform.position.x + side * KnifeFrom;
                    if (x < hero.arenaMinX - 1f || x > hero.arenaMaxX + 1f) { side = -side; x = hero.transform.position.x + side * KnifeFrom; }
                    var from = new Vector3(x, hero.Chest.y, 0f);
                    Sound.Play(Sfx.Knife, 0.9f, from);
                    EnemyKnife.Throw(c, hero, from, new Vector3(hero.transform.position.x, hero.Chest.y, 0f), director != null ? director.weaponMaterial : null);
                }
                yield return new WaitForSeconds(0.75f);
            }
        }
    }
}
