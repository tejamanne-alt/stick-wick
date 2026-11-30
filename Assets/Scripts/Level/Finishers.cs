using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>THE FINISHERS: each boss's own, after END IT (EndIt.cs). A matched pair of clips made for the two of them
    /// (tools/blender/v4_finishers.py): the hero's `fin_<boss>` and the boss's `fin_<boss>_v`, the boss's at his own
    /// scale. Played the same way everywhere (PlayFinisher):
    ///   anything in the hero's hands goes down at his feet (the finishers are bare-handed); both put on their marks
    ///   (the cut to the first shot hides it); both clips at once; each blow on its frame (the sound, the frozen
    ///   frames, the shake, a flash on the big ones); three shots (over his shoulder, in on the two of them, wide side
    ///   on); then the scene's own ending carries on from where the clips leave them.</summary>
    public partial class StoryIntro
    {
        /// <summary>A blow of a finisher: its frame in the hero's clip (30 fps) and how it lands.</summary>
        struct FinHit
        {
            public int f, stop;
            public Sfx sfx;
            public Sfx? sfx2;
            public float shake, slow, slowFor;
            public bool flash;
            public FinHit(int f, Sfx sfx, int stop, float shake = 0.1f, Sfx? sfx2 = null, float slow = 0f, float slowFor = 0f, bool flash = false)
            { this.f = f; this.sfx = sfx; this.stop = stop; this.shake = shake; this.sfx2 = sfx2; this.slow = slow; this.slowFor = slowFor; this.flash = flash; }
        }

        /// <summary>A boss's finisher: its clips, where he stands at its first frame (root to root, metres, world), its
        /// blows, the frames its shots change on (shoulder, then in close, then wide), and the frame it hands over at.</summary>
        class FinSpec
        {
            public string name, clip, vclip;
            public float dist;
            public FinHit[] hits;
            public int closeAt, wideAt, handOver;
            public bool launches;                  // its last blow sends him off his feet (the fall follows); else he ends down
        }

        static readonly Dictionary<string, FinSpec> Fins = new Dictionary<string, FinSpec>
        {
            // TIMBER: the wrist caught under his haymaker, a stomp through the knee (down on the other), two knees in the
            // plum, a spinning back kick into his chest as he rises: off his feet (fin_foreman_v ends tipping back)
            { "foreman", new FinSpec { name = "TIMBER", clip = "fin_foreman", vclip = "fin_foreman_v", dist = 1.35f, closeAt = 20, wideAt = 52, handOver = 66, launches = true,
                hits = new[] { new FinHit(16, Sfx.Cloth, 4, 0.05f, Sfx.Bone),
                               new FinHit(24, Sfx.Bone, 7, 0.14f, Sfx.BodyFall),
                               new FinHit(38, Sfx.PunchHeavy, 6, 0.12f, Sfx.Bone),
                               new FinHit(47, Sfx.Kick, 10, 0.18f, Sfx.Bone, 0.35f, 0.5f),
                               new FinHit(63, Sfx.CineHit, 14, 0.3f, Sfx.Kick, 0f, 0f, true) } } },
        };

        bool finOn;

        /// <summary>The boss's finisher, if its clips are on both bodies.</summary>
        FinSpec FinFor(string boss, Enemy b)
        {
            if (!Fins.TryGetValue(boss, out var s) || hero == null || b == null) return null;
            return hero.body.Has(s.clip) && b.body.Has(s.vclip) ? s : null;
        }

        /// <summary>Play a finisher up to its hand-over frame (the caller's ending takes it from there). Both men are left
        /// puppeted, where their clips have them.</summary>
        IEnumerator PlayFinisher(Enemy b, FinSpec s)
        {
            finOn = true;
            var tc = TimeController.Instance;
            var fx = InkFx.Instance;
            hero.CinePuppet();
            bool guard = hero.CineGuard;
            hero.CineGuard = true;
            b.Puppet();
            // bare hands: whatever he holds goes down at his feet
            if (hero.Style != FightStyle.Fists)
            {
                var st = hero.Style;
                int uses = st == FightStyle.Sword ? hero.SwordUses : st == FightStyle.Pipe ? hero.PipeUses : st == FightStyle.Knife ? hero.Knives : 0;
                if (st != FightStyle.Gun) WeaponPickup.Spawn(st, Mathf.Max(1, uses), hero.transform.position + Vector3.right * -hero.Facing * 0.5f, hero.weaponMaterial);
                hero.CineArm(FightStyle.Fists);
            }
            // the marks: he stays where he is; the boss at the clip's distance, the pair kept inside the walls
            int side = b.transform.position.x >= hero.transform.position.x ? 1 : -1;
            float y = hero.transform.position.y;
            float lo = hero.arenaMinX + 0.6f, hi = hero.arenaMaxX - 0.6f;
            float hx = hero.transform.position.x;
            float bx = hx + side * s.dist;
            if (bx < lo) { hx += lo - bx; bx = lo; }
            if (bx > hi) { hx -= bx - hi; bx = hi; }
            hero.CinePose(new Vector3(hx, y, 0f));
            hero.SetFacing(side);
            b.PuppetPose(new Vector3(bx, y, 0f));
            b.SetFacing(-side);
            hero.body.Play(s.clip, 0.08f, true, 1f);
            b.PuppetPlay(s.vclip, 0.08f);
            int next = 0;
            float safety = hero.body.Current != null ? hero.body.Current.Length + 3f : 6f;
            for (float t = 0f; t < safety; t += Time.unscaledDeltaTime)
            {
                if (b == null) break;
                float frame = hero.body.Time * 30f;
                while (next < s.hits.Length && frame >= s.hits[next].f)
                {
                    var h = s.hits[next++];
                    var at = b.Chest;
                    Sound.Play(h.sfx, 1.1f, at);
                    if (h.sfx2.HasValue) Sound.Play(h.sfx2.Value, 0.8f, at, 0.9f);
                    b.PuppetFlash();
                    if (tc != null) { tc.HitStop(h.stop); if (h.slow > 0f) tc.SlowMo(h.slow, h.slowFor); }
                    if (cam != null && h.shake > 0f) cam.Shake(h.shake, 0.2f);
                    if (h.flash && fx != null) fx.ImpactFlash(0.08f);
                    if (h.flash) StreakFx.Sparks(at, new Vector3(side, 0.3f, 0f), 14, 7f);
                    Haptics.Vibrate();
                }
                FinShot(b, side, frame, s);
                if (frame >= s.handOver) break;
                yield return null;
            }
            hero.CineGuard = guard;
            finOn = false;
        }

        /// <summary>The finisher's three shots: over the hero's shoulder at the boss, in close on the two of them, wide side on.</summary>
        void FinShot(Enemy b, int side, float frame, FinSpec s)
        {
            if (cam == null || b == null) return;
            var hp = hero.transform.position;
            var bp = b.transform.position;
            var mid = (hp + bp) * 0.5f;
            float sc = b.transform.localScale.y;
            Vector3 pos, look; float fov;
            if (frame < s.closeAt) { pos = hp + new Vector3(-side * 1.2f, 1.35f, -1.7f); look = bp + Vector3.up * 1.15f * sc; fov = 36f; }
            else if (frame < s.wideAt) { pos = mid + new Vector3(-side * 0.25f, 0.85f, -2.5f); look = mid + new Vector3(side * 0.2f, 0.95f * sc, 0f); fov = 38f; }
            else { pos = mid + new Vector3(0f, 1.15f, -4.4f); look = mid + new Vector3(0f, 1.0f, 0f); fov = 40f; }
            cam.Scripted(pos, look, 1f, fov);
        }

        /// <summary>Chapter 1: END IT, TIMBER, then the ending (he flies under the skylight from the spinning back kick).
        /// Without the clips: straight to the ending as before.</summary>
        IEnumerator ForemanFinish(Enemy b)
        {
            var s = FinFor("foreman", b);
            if (s == null) { BeginEnding(b); yield break; }
            foreach (var e in Enemy.All.ToArray()) if (e != null && e != b && e.Alive) e.PuppetDie();      // his crane men
            yield return PlayFinisher(b, s);
            BeginEnding(b, true);
        }
    }
}
