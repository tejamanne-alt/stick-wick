using System.Collections;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>The Foreman's gun (chapter 1's ending, StoryEnding 3 to 8), side on against the light: two profiles face to face and the pistol
    /// in the light between them. Both bodies play one pair of clips (tools/blender/v4_ep_gun.py) on one clock, and the pistol goes by the same
    /// clock, so the hands are on it all through and it turns over with them.</summary>
    public partial class StoryIntro
    {
        /// <summary>Where the hero kneels from the Foreman's root (v4_ep_gun.H), and the clip's beats (frames at 30 a second).</summary>
        const float GunHeroX = 0.77f, GunHeroZ = 0.30f;
        const float GfOut = 34f, GfLevel = 58f, GfFace = 80f, GfCock = 98f, GfGrab = 172f, GfHeld = 184f, GfTurned = 332f, GfShot = 376f, GfSlip = 408f,
                    GfSunk = 486f, GfNoEnd = 596f, GfEnd = 680f;

        /// <summary>frame, the grip's middle from the Foreman's root (along, up, away from us), the barrel's angle (0 at the hero, 90 up, 180 at
        /// the Foreman): v4_ep_gun.GUN.</summary>
        static readonly float[] GunKeys =
        {
            0, -0.10f, 0.24f, -0.33f, -70f,   16, -0.16f, 0.24f, -0.33f, -80f,   34, 0.06f, 0.30f, -0.30f, -52f,   58, 0.16f, 0.50f, -0.16f, 8f,
            80, 0.17f, 0.76f, -0.02f, 20f,   98, 0.17f, 0.765f, -0.02f, 21f,   172, 0.17f, 0.765f, -0.02f, 20f,   180, 0.21f, 0.83f, 0f, 66f,
            202, 0.17f, 0.80f, 0f, 44f,   222, 0.15f, 0.76f, 0f, 22f,   236, 0.17f, 0.77f, 0f, 30f,   256, 0.21f, 0.83f, 0f, 78f,
            270, 0.19f, 0.82f, 0f, 68f,   292, 0.21f, 0.84f, 0f, 112f,   304, 0.20f, 0.83f, 0f, 106f,   332, 0.17f, 0.78f, 0f, 178f,
            374, 0.12f, 0.76f, 0f, 206f,   376, 0.12f, 0.76f, 0f, 206f,   379, 0.20f, 0.81f, 0f, 186f,   390, 0.17f, 0.74f, 0f, 200f,
            408, 0.18f, 0.60f, -0.02f, 218f,
        };

        float gunF;                          // the clock
        Enemy gunBoss;
        VossPistol gunWorks;
        Material gunBlack, gunTrim;

        /// <summary>The pistol at frame f: its place and the barrel's direction.</summary>
        (Vector3 at, Vector3 aim) GunSpot(float f)
        {
            int n = GunKeys.Length / 5;
            int i = 1;
            while (i < n - 1 && f > GunKeys[i * 5]) i++;
            int a = (i - 1) * 5, b = i * 5;
            float u = Mathf.Clamp01((f - GunKeys[a]) / Mathf.Max(1f, GunKeys[b] - GunKeys[a]));
            if (GunKeys[b] != 379f) u = u * u * (3f - 2f * u);
            float V(int k) => Mathf.Lerp(GunKeys[a + k], GunKeys[b + k], u);
            float s = f < GfGrab || f > GfShot ? 0f : 0.5f + 0.8f * Mathf.SmoothStep(0f, 1f, (f - GfGrab) / (GfShot - GfGrab));   // the strain in it
            float ang = (V(4) + 2.4f * s * Mathf.Sin(f * 2f + 0.5f)) * Mathf.Deg2Rad;
            var root = gunBoss != null ? gunBoss.transform.position : Vector3.zero;
            return (root + new Vector3(V(1) + 0.0045f * s * Mathf.Sin(f * 1.7f), V(2) + 0.005f * s * Mathf.Sin(f * 2.3f + 1f), V(3)),
                    new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f));
        }

        /// <summary>Both bodies and the pistol at frame f.</summary>
        void GunPose(float f)
        {
            gunF = f;
            if (hero.body.CurrentName == "gun_fight_h") hero.body.Seek(f / 30f);
            if (gunBoss != null && gunBoss.body.CurrentName == "gun_fight_b") gunBoss.body.Seek(f / 30f);
            if (gun == null) return;
            var (at, aim) = GunSpot(f);
            gun.gameObject.SetActive(f > 14f);                          // (behind him till then)
            // drawn across his own black shape it would not be seen: a dull steel there, black once it's up in the light
            if (gunBlack != null) gunBlack.color = Color.Lerp(new Color(0.36f, 0.38f, 0.43f), new Color(0.02f, 0.02f, 0.025f), Mathf.SmoothStep(0f, 1f, (f - 42f) / 14f));
            // its top: the side the slide is on, carried over with the turn (never flipped halfway)
            var up = new Vector3(-aim.y, aim.x, 0f);
            float over = Mathf.SmoothStep(0f, 1f, (Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg + (aim.y < 0f && aim.x < 0f ? 360f : 0f) - 70f) / 80f);
            gun.position = at;
            gun.rotation = Quaternion.LookRotation(aim, up) * Quaternion.Euler(0f, 0f, 180f * over);
        }

        void BuildSilhouetteGun()
        {
            if (gun != null) return;
            gun = new GameObject("ForemanPistol").transform;
            gun.localScale = Vector3.one * 1.35f;
            gunWorks = VossPistol.On(gun);
            if (gunWorks == null) FighterFactory.Model(gun, FightStyle.Gun, hero.weaponMaterial);
            if (gunBlack == null) gunBlack = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.02f, 0.02f, 0.025f) };
            foreach (var r in gun.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = gunBlack;     // the light takes its colour too
        }

        /// <summary>His buttons and the like in the light's black too (not his eyes). What they were, to put back.</summary>
        System.Collections.Generic.List<(Renderer r, Material m)> DarkenTrim(Enemy boss)
        {
            var was = new System.Collections.Generic.List<(Renderer, Material)>();
            if (boss == null) return was;
            if (gunTrim == null) gunTrim = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.02f, 0.02f, 0.025f) };
            foreach (var r in boss.GetComponentsInChildren<Renderer>(true))
            {
                if (r is SkinnedMeshRenderer || (boss.eyes != null && System.Array.IndexOf(boss.eyes, r.transform) >= 0)) continue;
                was.Add((r, r.sharedMaterial));
                r.sharedMaterial = gunTrim;
            }
            return was;
        }

        /// <summary>The clock from f0 to f1 in `secs`, a shot held on it.</summary>
        IEnumerator GunRun(float f0, float f1, float secs, System.Action<float> shot, System.Action<float> each = null)
        {
            for (float t0 = 0f; t0 < secs; )
            {
                t0 = Mathf.Min(secs, t0 + StoryDt);
                float u = t0 / secs;
                GunPose(Mathf.Lerp(f0, f1, u));
                each?.Invoke(u);
                Heart(); Rain();
                shot(u);
                yield return null;
            }
        }

        /// <summary>A hand on the camera: slow, small, never a jitter.</summary>
        static Vector3 Breathe(float a, float rate = 1f)
        {
            float t = Time.unscaledTime * rate;
            return new Vector3(Mathf.Sin(t * 1.7f) + 0.5f * Mathf.Sin(t * 3.1f + 1f), Mathf.Sin(t * 2.1f + 2f) + 0.5f * Mathf.Sin(t * 3.7f), 0f) * a;
        }

        /// <summary>3 to 8: what he says, the draw, the fight for it, the shot, his hands. `landX`: the Foreman's root.</summary>
        IEnumerator TheGun(Enemy boss, float landX)
        {
            gunBoss = boss;
            float mx = landX + 0.18f;                                    // the middle of the light between them
            BuildBacklight(mx);
            var trim = DarkenTrim(boss);
            if (boss != null) boss.SetBaseColor(new Color(0.02f, 0.02f, 0.025f));       // the light takes his colour away
            System.Action<Vector3, Vector3, float> at = (p, l, f) => EndShot(p, l, f);
            System.Action two = () => { Rain(); at(new Vector3(mx, 0.56f, -3.4f), new Vector3(mx, 0.6f, 0f), 30f); };
            System.Action near = () => { Rain(); at(new Vector3(mx + 0.03f, 0.70f, -2.5f) + Breathe(0.004f), new Vector3(mx + 0.03f, 0.74f, 0f), 27f); };
            yield return Hold(1.4f, two);
            // skipped to here: both already down and settled, not still blending into it
            if (Skipping) { hero.body.Play("gun_talk_h", 0f); if (boss != null) boss.PuppetPlay("gun_talk_b", 0f); }

            Say("YOU", "What do you want from me?", 2.4f);
            Sound.Play(Sfx.Heartbeat, 0.6f);
            yield return Hold(2.4f, two);
            if (boss != null) Sound.Play(Sfx.BruteLaugh, 0.55f, boss.Chest, 0.8f);
            Say("THE FOREMAN", "You... really don't remember.", 2.4f);
            yield return Hold(2.4f, near);
            Say("YOU", "Tell me who I am. WHO SENT YOU?", 2.4f);
            Sound.Play(Sfx.Tinnitus, 0.25f);
            yield return Hold(2.4f, near);
            Say("THE FOREMAN", "The old man wants the book. Nine o'clock, you open a box for him.", 3.4f);
            Sound.Play(Sfx.Heartbeat, 0.8f);
            yield return Hold(3.4f, near);
            Say("YOU", "What book? What old man?", 2.0f);
            yield return Hold(2.0f, two);
            Say("THE FOREMAN", "...You really are empty.", 2.2f);
            yield return Hold(2.4f, near);

            // ---------------------------------------------------------------- 4a the draw: his hand, going behind his hip (only we see it)
            heartBpm = 62f; nextBeat = Time.unscaledTime;
            BuildSilhouetteGun();
            hero.body.Play("gun_fight_h", 0.3f, true, 0f);
            if (boss != null) boss.PuppetPlay("gun_fight_b", 0.3f, 0f);
            Sound.Play(Sfx.GunDraw, 1f);
            yield return GunRun(0f, GfOut + 6f, 1.9f, u => at(new Vector3(landX + 0.02f, 0.40f, -1.75f), new Vector3(landX + 0.0f + 0.05f * u, 0.32f, -0.2f), 31f));

            // ---------------------------------------------------------------- 4b it comes up between them; he sees it when it's in his face
            Sound.Play(Sfx.Breath, 0.5f, null, 0.95f);
            yield return GunRun(GfOut + 6f, GfLevel, 0.9f, u => at(new Vector3(mx, 0.62f, -2.9f + 0.2f * u), new Vector3(mx, 0.64f, 0f), 29f));
            if (TimeController.Instance != null) TimeController.Instance.SlowMo(0.45f, 1.6f, 0.2f, 0.3f);
            heartBpm = 95f;
            yield return GunRun(GfLevel, GfCock, 1.5f, u => at(new Vector3(mx + 0.05f * u, 0.62f + 0.09f * u, -2.7f + 0.15f * u), new Vector3(mx + 0.05f * u, 0.64f + 0.1f * u, 0f), 29f - 2f * u));

            // ---------------------------------------------------------------- 4c the hammer: the gun in profile against the light, his face at the end of it
            Sound.Play(Sfx.GunCock, 1f);
            Say("THE FOREMAN", "He needs your hand breathing till nine. Not the rest of you.", 2.8f);
            heartBpm = 120f;
            yield return GunRun(GfCock, 132f, 1.7f, u => at(new Vector3(landX + 0.42f, 0.84f, -1.75f + 0.12f * u), new Vector3(landX + 0.42f, 0.83f, 0f), 27f));
            Sound.Ambience(0.3f, 0.04f, 900f);
            heartBpm = 150f;
            yield return GunRun(132f, GfGrab - 10f, 1.3f, u => at(new Vector3(landX + 0.60f, 0.88f, -1.45f + 0.1f * u), new Vector3(landX + 0.62f, 0.87f, 0f), 27f));

            // ---------------------------------------------------------------- 5a instinct: he has the wrist and the slide
            Sound.Play(Sfx.PunchLight, 1f);
            Sound.Play(Sfx.Cloth, 1f, null, 1.2f);
            Sound.Play(Sfx.HeroEffort, 1f);
            Sound.Play(Sfx.Struggle, 1f);
            heartBpm = 175f;
            yield return GunRun(GfGrab - 10f, GfHeld, 0.65f, u =>
            {
                float k = Mathf.SmoothStep(0f, 1f, u * 1.4f);
                at(Vector3.Lerp(new Vector3(landX + 0.60f, 0.88f, -1.35f), new Vector3(mx + 0.02f, 0.72f, -2.45f), k), Vector3.Lerp(new Vector3(landX + 0.62f, 0.87f, 0f), new Vector3(mx + 0.02f, 0.76f, 0f), k), 27f);
            });

            // ---------------------------------------------------------------- 5b the fight for it: up, back at his face, up, and over
            float gruntAt = GfHeld + 12f;
            System.Action<float> strain = u =>
            {
                backGlow = 1f + Mathf.Sin(gunF * 0.35f) * 0.06f;
                if (gunF < gruntAt) return;
                gruntAt = gunF + Random.Range(16f, 26f);
                Sound.Play(Random.value < 0.5f ? Sfx.HeroEffort : Sfx.EnemyEffort, 0.8f, null, Random.Range(0.85f, 1f));
            };
            yield return GunRun(GfHeld, 228f, 1.5f, u => at(new Vector3(mx + 0.02f, 0.72f, -2.45f + 0.2f * u) + Breathe(0.007f, 1.6f), new Vector3(mx + 0.02f, 0.76f, 0f) + Breathe(0.004f, 1.6f), 27f), strain);
            Sound.Play(Sfx.Cloth, 0.7f, null, 1.1f);
            yield return GunRun(228f, 272f, 1.45f, u => at(new Vector3(landX + 0.25f, 0.86f, -1.75f) + Breathe(0.006f, 1.8f), new Vector3(landX + 0.25f, 0.86f, 0f), 28f), strain);   // the gun between their faces
            Sound.Play(Sfx.Struggle, 0.9f);
            yield return GunRun(272f, GfTurned, 2.1f, u => at(new Vector3(mx - 0.02f, 0.70f, -2.4f + 0.35f * u) + Breathe(0.006f, 1.6f), new Vector3(mx - 0.02f, 0.76f, 0f), 27f), strain);

            // ---------------------------------------------------------------- 5c round: the barrel on him; the heart stops; no sound
            heartBpm = 0f;
            Sound.Ambience(0.05f, 0.0f, 400f);
            Sound.Play(Sfx.Breath, 0.35f, null, 0.8f);
            yield return GunRun(GfTurned, GfShot, 1.9f, u => at(new Vector3(landX + 0.02f, 0.80f, -1.8f + 0.2f * u), new Vector3(landX + 0.0f, 0.78f, 0f), 28f));

            // ---------------------------------------------------------------- 6 BANG
            flashFrames = 3; flashWhite = 1f;
            backGlow = 2.5f;
            MuzzleFlash();
            Sound.Play(Sfx.GunshotIndoor, 1f);
            Sound.Play(Sfx.GunBody, 0.5f);
            Buzz();
            if (cam != null) cam.Shake(0.25f, 0.3f);
            Sound.Ambience(0.15f, 0.03f, 500f);                            // the world goes away
            Sound.Play(Sfx.Tinnitus, 1f);
            Sound.PlayLater(Sfx.ShellCasing, 0.7f, 0.8f);                  // the brass, ringing on the concrete, through the ringing
            if (InkFx.Instance != null && boss != null) InkFx.Instance.Splash(boss.Chest, new Vector3(-1f, 0.4f, 0f), 30, boss.InkColor);

            // ---------------------------------------------------------------- 7 he dies: slowly, in the smoke
            if (TimeController.Instance != null) TimeController.Instance.SlowMo(0.35f, 1.6f, 0.02f, 0.6f);
            System.Action settle = () => backGlow = Mathf.MoveTowards(backGlow, 1f, StoryDt * 1.5f);
            yield return GunRun(GfShot, GfSlip, 1.6f, u => two(), u => settle());
            Sound.Play(Sfx.DeathBreath, 0.9f);
            DropGun();
            Sound.PlayLater(Sfx.GunDropWater, 0.25f, 0.9f);
            bool stirred = false;
            yield return GunRun(GfSlip, GfSunk, 3.2f, u => at(new Vector3(mx + 0.06f * u, 0.56f, -3.4f + 0.25f * u), new Vector3(mx + 0.06f * u, 0.58f, 0f), 30f), u =>
            {
                settle();
                if (boss != null && gunF > 462f) boss.EyesShut = true;     // his last breath: they close, and stay closed
                if (boss != null && InkFx.Instance != null && Random.value < 0.08f)
                    InkFx.Instance.Stain(boss.transform.position + Vector3.right * Random.Range(-0.5f, 0.2f), boss.InkColor, 0.6f + u, false);
                if (!stirred && u > 0.6f) { stirred = true; Sound.Ambience(0.7f, 0.12f, 2500f); }   // the rain comes back, slowly
            });

            // ---------------------------------------------------------------- 8 no... no... no...
            Sound.Ambience(1.2f, 0.25f, 22000f);
            if (Skipping && droppedGun != null) droppedGun.Settle();
            Say("YOU", "No... no... no...", 2.4f);
            Sound.Play(Sfx.Breath, 0.9f, null, 0.9f);
            bool said = false;
            yield return GunRun(GfSunk, GfNoEnd, 4.4f, u => at(new Vector3(landX + 0.62f, 0.72f, -2.1f + 0.35f * u), new Vector3(landX + 0.6f, 0.68f, 0.2f), 29f), u =>
            {
                if (!said && u > 0.6f) { said = true; Say("YOU", "That wasn't... I didn't...", 1.8f); }
            });
            Sound.Play(Sfx.Cloth, 0.7f);
            yield return GunRun(GfNoEnd, GfEnd, 2.8f, u => at(new Vector3(mx + 0.2f, 0.6f + 0.15f * u, -3.2f), new Vector3(mx + 0.25f, 0.62f + 0.12f * u, 0f), 32f));
            foreach (var (r, m) in trim) if (r != null) r.sharedMaterial = m;
            if (boss != null) boss.PuppetPlay("lie", 0.05f);
            if (hero.body.Has("idle_loose")) hero.body.Play("idle_loose", 0.5f);
        }
    }
}
