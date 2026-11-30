using System.Collections;
using UnityEngine;

namespace ProjectInk
{
    /// <summary>THE LAST ROOF (docs/story/chapter5_fortress.md, the finale): the tower stair in the storm,
    /// the terrace over the great hall, VOSS at the broken parapet holding Maya. He tells him what
    /// happened (the stills: render_finale.py), and he remembers. The duel in three phases (I THE
    /// TEACHER, II THE GUN: slip the shot, get in close, take it off him; III THE EDGE), the fall, her,
    /// the ribbon, the dawn, and the road home.</summary>
    public partial class StoryIntro
    {
        Enemy voss, maya;
        int vossStage, vossFlash, shotsFired;            // vossStage: 1 the teacher, 2 the gun, 3 the edge, 5 down
        bool mayaHere, finaleOver, aiming, disarming;
        float nextAim, aimU = -1f, gunPromptUntil, dawn, theEndAt = -1f, flashCutAt;
        Transform vossGun;
        LineRenderer aimLine;
        Texture2D[] vossStills;

        static Vector3 Roof(float x, float z = 0f) => new Vector3(x, FortressPlan.RoofY, z);
        /// <summary>Maya held up in Voss's arms (hold_victim: his hands out at his chest), her chest at his hands.</summary>
        static readonly Vector3 HeldUp = new Vector3(0f, 0.4f, 0f);
        static string Pick(ClipPlayer b, params string[] names)
        {
            foreach (var n in names) if (b != null && b.Has(n)) return n;
            return "idle";
        }

        IEnumerator LastRoof(int from)
        {
            fZone = 6;
            FortressCheckpoint = 7;
            hero.CinePuppet();
            barsPx = 92f;
            if (from == 10)
            {
                // TEST: the walk-out alone (her ribbon tied, the storm over)
                AttachRibbon();
                maya = SpawnMaya(new Vector3(146.75f, FortressPlan.Up, 0.3f), 1);
                mayaHere = true;
                TieRibbon();
                storm = false;
                yield return WalkOut();
                CineOff();
                cardAt = Time.unscaledTime;
                cardLine = "No. I came home.";
                cardTitle = "THE STORM";
                yield return RealWait(6.0f);
                Sound.MusicStop(4f);
                phase = Phase.End;
                yield break;
            }
            if (from <= 7 || from == -1)
            {
                if (from == 7) yield return FadeIn(0.4f);
                Sound.Music("storm", 0.5f);
                yield return TheStair();
                yield return TheRoof();
            }
            if (from <= 8 || from == -1)
            {
                if (from == 8) { RoofCast(); rainAmount = 1f; yield return FadeIn(0.4f); }
                yield return TheDuel();
                while (vossStage < 5) yield return null;
            }
            if (from == 9)
            {
                RoofCast();
                rainAmount = 1f;
                if (voss != null) { voss.PuppetPose(Roof(FortressPlan.EdgeX - 2.6f, 0f)); voss.PuppetPlay("idle", 0f); }
                // where the duel left her: hidden in the stair door (not held up in the air by nobody)
                MayaHide(true);
                hero.CinePose(Roof(FortressPlan.EdgeX - 4.2f));
                yield return FadeIn(0.4f);
            }
            yield return TheFall();
            yield return Reunion();
            yield return Dawn();
        }

        // ================================================================ the cast on the roof

        /// <summary>Voss at the broken end of the terrace with Maya held in front of him; the hero in the doorway.</summary>
        void RoofCast()
        {
            AttachRibbon();
            mayaHere = true;
            if (director != null && voss == null)
            {
                WaveDirector.BossWeapon = FightStyle.Fists;
                WaveDirector.StoryBoss = true;
                voss = director.SpawnScripted(EnemyType.Brute, SpawnKind.RightDoor);
                if (voss != null)
                {
                    voss.MakeDriver(voss.maxHealth * 1.45f);
                    voss.transform.localScale = Vector3.one * 1.04f;          // a man, not a monster
                    voss.SetBaseColor(new Color(0.07f, 0.07f, 0.08f));
                    Dress(voss.body, Look.Voss);
                    voss.Puppet();
                }
            }
            if (maya == null) maya = SpawnMaya(Roof(159.0f, -0.55f), -1);
            // he holds her before him (his arms out at his chest), her feet off the stones: not a boxing guard beside a
            // child he isn't touching
            if (voss != null) { voss.PuppetPose(Roof(159.6f, -0.4f)); voss.SetFacing(-1); voss.PuppetPlay(Pick(voss.body, "hold_victim", "idle_loose"), 0f); }
            if (maya != null) { maya.PuppetPose(Roof(159.05f, -0.5f) + (voss != null ? HeldUp : Vector3.zero)); maya.SetFacing(-1); maya.PuppetPlay(Pick(maya.body, "struggle", "idle_loose"), 0f); }
            hero.CinePose(Roof(FortressPlan.RoofDoorX - 0.4f, 0f));
            hero.SetFacing(1);
        }

        // ================================================================ the stair, the roof

        /// <summary>The top of the tower in the storm: his shape against the strikes, and the voices. Kessel Hill v3: he has
        /// climbed it already (the tower stair, the observatory: StoryKessel), and the crank has turned the dome's slot to
        /// the roof's door; so it's played on the observatory's floor (KesselPlan), not up the old hall's tower, which has
        /// no stair on it: there he walked on air inside the great hall, his head through its ceiling, and came up
        /// through the roof's stones.</summary>
        IEnumerator TheStair()
        {
            hero.CinePuppet();
            barsPx = 92f;
            var obs = KesselPlan.Levels[10];
            var p0 = new Vector3(KesselPlan.DomeCrank.x - 1.4f, obs.y, 0f);     // back in the lane by the crank, turned to the slot
            hero.CinePose(p0);
            hero.SetFacing(-1);
            hero.body.Play(Pick(hero.body, "idle_alone", "idle_loose"), 0.3f);
            for (int i = 0; i < 3; i++)
            {
                Strike(1f, i == 0 ? 0.4f : 0.15f);
                if (i == 1) Say("HER", "Promise me you'll always come home.", 2.8f);
                if (i == 2) Say("MAYA", "Papa! Look!", 1.8f);
                // low, beside him, up past him at the sky: a silhouette on the lightning. The lens just off the floor's
                // front edge (z -1.6) and under its top, so the stone's edge hides his feet and nothing cuts the frame
                var camAt = p0 + (i == 1 ? new Vector3(2.2f, -0.4f, -2.4f) : new Vector3(-1.6f, -0.4f, -2.2f));
                yield return Cut(i == 1 ? 2.8f : 1.9f, u => Static(camAt, hero.transform.position + new Vector3(0f, 1.6f, 0f), 40f), 0.03f);
            }
            // high, down on him: the drop under the dome's open front, the storm round him
            yield return Cut(2.0f, u => Static(p0 + new Vector3(-1.4f, 4.2f, -2.2f), p0 + new Vector3(0f, 0.6f, 0f), 44f), 0.04f);
        }

        IEnumerator TheRoof()
        {
            RoofCast();
            var door = Roof(FortressPlan.RoofDoorX, FortressPlan.RoofDoorZ);
            hero.CinePose(door + new Vector3(0f, 0f, -0.4f));
            // he strides out of it towards us, facing the way he goes (he slid 3.6 m out side on, standing in his guard):
            // the walk covers 1.25 m/s, and it's 3.6 m in the 1.6 s
            hero.LookAtXZ(Roof(FortressPlan.RoofDoorX, 0.4f));
            hero.body.Play("walk", 0.1f, true, 1.8f);
            // (a) the door bursts open onto the terrace
            Sound.Play(Sfx.Door, 1f, door, 0.6f);
            Sound.Play(Sfx.Boom, 0.6f, door);
            if (cam != null) cam.Shake(0.25f, 0.3f);
            if (InkFx.Instance != null) InkFx.Instance.Splash(door + Vector3.up * 1.2f, Vector3.back, 24, new Color(0.85f, 0.85f, 0.85f));
            Strike(1f, 0.1f);
            yield return Cut(1.6f, u => Static(Roof(FortressPlan.RoofDoorX - 2.6f, -1.2f) + Vector3.up * 0.35f, door + Vector3.up * 1.3f, 42f), 0.02f,
                u => hero.CinePose(Vector3.Lerp(door + new Vector3(0f, 0f, -0.4f), Roof(FortressPlan.RoofDoorX, 0.4f), u)));
            hero.CinePose(Roof(FortressPlan.RoofDoorX + 0.4f, 0f));
            hero.SetFacing(1);
            hero.body.Play(Pick(hero.body, "idle_loose"), 0.3f);           // the talk: standing, not in a boxing guard
            // (b) the reverse, down the terrace: a man at the broken end, holding a child, in the rain
            var vh = voss != null ? HeadOf(voss) : null;
            System.Func<Vector3> vHead = () => vh != null ? vh.position : Roof(159.6f) + Vector3.up * 1.7f;
            Strike(0.9f, 0.3f);
            yield return Cut(3.0f, u => CineCam.DollyIn(vHead(), new Vector3(1f, -0.12f, 0.5f), u, 10f, 6.5f, 30f), 0.03f);
            var mh = maya != null ? HeadOf(maya) : null;
            Say("MAYA", "PAPA!", 1.8f, mh);
            yield return Cut(1.8f, u => Static((mh != null ? mh.position : vHead()) + new Vector3(-1.1f, 0.05f, -0.9f), mh != null ? mh.position : vHead(), 30f), 0.015f);
            yield return Cut(1.4f, u => Static(HeroHead() + new Vector3(1.0f, 0.0f, -1.0f), HeroHead(), 30f), 0.01f);
            // (c) VOSS, low: the face from the photo, twelve years older
            if (director != null) director.ShowBanner("VOSS", 2.6f);
            Sound.Play(Sfx.CineMassive, 0.6f);
            Say("VOSS", "Look at you. Six years out, and you still walk like one of mine.", 3.4f, vh);
            yield return Cut(3.4f, u => KLowArc(FortressPlan.RoofY, vHead() + Vector3.down * 0.5f, u, 2.8f, -40f, -20f, 34f), 0.015f);
            Say("YOU", "Let her go.", 1.8f);
            yield return Cut(2.0f, u => CineCam.DollyIn(HeroHead(), new Vector3(-0.5f, -0.05f, 1f), u, 2.2f, 1.4f, 30f), 0.015f);
            // flash 3: three nights... last night, the window, the phone: the order he gave
            Say("VOSS", "You know why we're here. You remember now. That night.", 3.0f, vh);
            yield return Cut(2.4f, u => Static(vHead() + new Vector3(-1.4f, -0.1f, -1.2f), vHead(), 28f), 0.015f);
            yield return VossFlash(2, 3.0f, "VOSS", "Bring them to me. All of them. Alive.");
            Say("VOSS", "Six years I lived on your mercy. One phone call, and I'm finished.", 3.6f, vh);
            yield return Cut(3.6f, u => CineCam.DollyIn(vHead(), new Vector3(1f, -0.1f, 0.6f), u, 2.4f, 1.6f, 28f), 0.015f);
            Say("VOSS", "So I learned your trick. If I fall, Kessel falls with me. Every page of it.", 3.6f, vh);
            yield return Cut(3.6f, u => Static(vHead() + new Vector3(-1.0f, 0.1f, -1.0f), vHead(), 30f), 0.015f);
            Say("VOSS", "Then a detective at your door. What was I meant to do? Wait?", 3.4f, vh);
            yield return Cut(3.4f, u => Static(Roof(154f, -6.5f) + Vector3.up * 1.6f, Roof(154.5f, 0f) + Vector3.up * 1.2f, 40f), 0.025f);
            Say("VOSS", "I told him to bring her. He never listened. Not once in his life.", 3.6f, vh);
            yield return Cut(3.6f, u => Static(vHead() + new Vector3(-0.9f, 0.3f, -0.9f), vHead(), 28f), 0.015f);
            Say("YOU", "Your boy killed Elena.", 2.2f);
            Sound.Play(Sfx.Heartbeat, 0.9f);
            yield return Cut(2.4f, u => CineCam.DollyIn(HeroHead(), new Vector3(0.4f, 0.2f, 1f), u, 1.5f, 1.0f, 28f), 0.01f);
            Say("VOSS", "...I know. And I still loved him. That's what fathers do. You'd know.", 4.0f, vh);
            yield return Cut(4.0f, u => Static(vHead() + new Vector3(-0.8f, -0.2f, -0.8f), vHead(), 26f), 0.01f);
            Say("YOU", "And I killed him.", 2.0f);
            yield return Cut(2.2f, u => Static(HeroHead() + new Vector3(-0.8f, -0.3f, -0.8f), HeroHead(), 30f), 0.01f);
            Say("VOSS", "Yes. So here we are.", 2.2f, vh);
            yield return Cut(2.4f, u => Static(Roof(156f, -7.5f) + Vector3.up * 2.2f, Roof(156.5f, 0f) + Vector3.up * 1.1f, 44f), 0.03f);
            // THE RAIN: it has held off all night. Now, here, with the two of them face to face, it comes.
            yield return TheRain(vHead);
            // THE TRADE: everything he sent has failed; this is his last card, and it's force
            // at the broken end, she held up before him over the edge's stones (she used to be behind him, out of his
            // hands; and when he let her go she ran straight through him where he knelt)
            if (maya != null) { maya.PuppetPose(Roof(FortressPlan.EdgeX - 1.35f, -2.1f) + (voss != null ? HeldUp : Vector3.zero)); maya.PuppetPlay(Pick(maya.body, "struggle", "idle_loose"), 0.1f); }
            if (voss != null) { voss.PuppetPose(Roof(FortressPlan.EdgeX - 0.8f, -2.0f)); voss.SetFacing(-1); }
            Sound.Play(Sfx.Struggle, 0.6f, mh != null ? mh.position : vHead());
            Say("VOSS", "You've killed my whole house to get here. Now: the book. Or she learns to fly.", 4.0f, vh);
            yield return Cut(4.0f, u => Static(Roof(FortressPlan.EdgeX - 3.0f, -5.2f) + Vector3.up * 0.6f, Roof(FortressPlan.EdgeX - 0.8f, -2.2f) + Vector3.up * 0.9f, 36f), 0.03f);
            Say("MAYA", "...Papa?", 1.4f, mh);
            yield return Cut(1.6f, u => Static((mh != null ? mh.position : vHead()) + new Vector3(-0.9f, 0.0f, -0.8f), mh != null ? mh.position : vHead(), 30f), 0.015f);
            // he slides it across the wet stones to him
            bookProp = MakeBook();
            bookProp.position = hero.Chest + Vector3.right * 0.3f;
            var b0 = Roof(hero.transform.position.x + 0.6f, -0.4f) + Vector3.up * 0.04f;
            var b1 = Roof(FortressPlan.EdgeX - 2.3f, -1.7f) + Vector3.up * 0.04f;           // at their feet, before them
            System.Action tradeShot = () => Cine(Static(Roof((b0.x + b1.x) * 0.5f, -5.0f) + Vector3.up * 0.8f, Roof((b0.x + b1.x) * 0.5f, -1.0f) + Vector3.up * 0.3f, 40f));
            StartCoroutine(HoldWhile(() => scAsk != ScAsk.None, tradeShot));
            yield return DragTo("SLIDE THE BOOK TO HIM", Vector2.right, p => { if (bookProp != null) bookProp.position = Vector3.Lerp(b0, b1, p); }, b0);
            Sound.Play(Sfx.Cloth, 0.6f, b1);
            yield return Cut(1.2f, u => Static(b1 + new Vector3(-0.6f, 0.4f, -0.8f), b1, 30f), 0.01f);
            // he lets her go
            Say("VOSS", "Run along, little one.", 2.0f, vh);
            // he sets her down where he stands (on her feet, looking to her father)
            if (voss != null) voss.PuppetPlay(Pick(voss.body, "kneel_hold", "idle_loose"), 0.2f);
            if (maya != null)
            {
                maya.PuppetPose(new Vector3(maya.transform.position.x, FortressPlan.RoofY, maya.transform.position.z));
                maya.SetFacing(-1);
                maya.PuppetPlay(Pick(maya.body, "idle_loose"), 0.2f);
            }
            yield return Cut(2.0f, u => Static(Roof(FortressPlan.EdgeX - 3.0f, -5.2f) + Vector3.up * 0.6f, Roof(FortressPlan.EdgeX - 0.8f, -2.2f) + Vector3.up * 0.9f, 36f), 0.02f);
            // he tells her where to go before Voss can draw: the stair door, out of the fight, and not to watch
            Say("YOU", "Maya. The door. Close your eyes.", 2.4f);
            yield return Cut(2.4f, u => CineCam.DollyIn(HeroHead(), new Vector3(0.5f, -0.05f, 1f), u, 1.9f, 1.3f, 30f), 0.01f);
            // she runs, away from him, past the book, to the stair door
            if (maya != null) maya.PuppetPose(new Vector3(maya.transform.position.x, FortressPlan.RoofY, maya.transform.position.z));
            var m0 = maya != null ? maya.transform.position : Vector3.zero;
            var m1 = MayaPeekSpot;
            // a child's run (the run covers 4.8 m/s, at her 0.58 that's 2.8), at the pace she crosses it: no sliding feet
            if (maya != null) maya.PuppetPlay(Pick(maya.body, "run", "walk"), 0.1f, Vector3.Distance(m0, m1) / 3.0f / (4.8f * 0.58f));
            yield return Cut(3.0f, u => Static(Roof(155.5f, -5.5f) + Vector3.up * 1.4f, Roof(155.0f, 0.8f) + Vector3.up * 0.8f, 44f), 0.02f,
                u => { if (maya != null) { maya.PuppetPose(Vector3.Lerp(m0, m1, u)); maya.LookAtXZ(m1); } });       // the way she runs (into the depth too)
            // in the doorway she gets down, small, her walkie held to her chest, and looks out at them
            MayaHide(true);
            yield return Cut(1.8f, u => { var mp = MayaPeekSpot; return Static(mp + new Vector3(1.5f, 0.45f, -2.3f), mp + new Vector3(0.1f, 0.3f, 0f), 34f); }, 0.01f);
            // he weighs the book, lets it fall, and draws the blade from his cane
            if (bookProp != null) bookProp.position = Roof(FortressPlan.EdgeX - 1.6f, -1.6f) + Vector3.up * 0.04f;     // before his feet, not under his knee
            if (voss != null) voss.PuppetPlay(Pick(voss.body, "idle_loose"), 0.2f);
            Say("VOSS", "...I did teach you better than to trust me.", 2.8f, vh);
            Sound.Play(Sfx.SwordSwing, 0.9f, vHead());
            Sound.Play(Sfx.Glint, 0.8f, vHead());
            yield return Cut(2.8f, u => KLowArc(FortressPlan.RoofY, vHead() + Vector3.down * 0.6f, u, 2.4f, -20f, 10f, 32f), 0.015f);
            Say("YOU", "...I remember. All of it.", 2.4f);
            yield return Cut(2.4f, u => CineCam.DollyIn(HeroHead(), new Vector3(0.4f, 0.2f, 1f), u, 1.5f, 0.9f, 28f), 0.01f);
        }

        Transform bookProp;

        /// <summary>The first rain of the night, at the peak of the face-off: silence; one fat drop on the
        /// stone between them; a second on the ribbon at his wrist; a look up as the sky splits with the
        /// biggest strike yet; then the downpour sweeps across the terrace onto them, wide.</summary>
        IEnumerator TheRain(System.Func<Vector3> vHead)
        {
            var mid = Roof((hero.transform.position.x + (voss != null ? voss.transform.position.x : 159f)) * 0.5f, -0.2f);
            Sound.Ambience(0.1f, 0.25f, 22000f);                                // the wind drops: a held breath
            Sound.MusicStop(1.2f);
            yield return Cut(1.4f, u => Static(HeroHead() + new Vector3(0.9f, -0.05f, -1.0f), HeroHead(), 28f), 0.006f);
            // (1) one fat drop on the stone between them: a low close insert, a ring spreading
            var drop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(drop.GetComponent<Collider>());
            drop.transform.localScale = new Vector3(0.035f, 0.05f, 0.035f);
            drop.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.85f, 0.88f, 0.92f) };
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(ring.GetComponent<Collider>());
            ring.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.7f, 0.72f, 0.76f) };
            ring.SetActive(false);
            yield return Cut(1.2f, u => Static(mid + new Vector3(-0.5f, 0.12f, -0.6f), mid + Vector3.up * 0.15f, 30f), 0.002f,
                u => drop.transform.position = mid + Vector3.up * Mathf.Lerp(1.6f, 0.02f, u * u));
            Sound.Play(Sfx.Drip, 1f, mid, 0.8f);
            drop.SetActive(false);
            ring.SetActive(true);
            ring.transform.position = mid + Vector3.up * 0.005f;
            yield return Cut(1.0f, u => Static(mid + new Vector3(-0.5f, 0.12f, -0.6f), mid + Vector3.up * 0.15f, 30f), 0.002f,
                u => ring.transform.localScale = new Vector3(0.05f + u * 0.5f, 0.001f, 0.05f + u * 0.5f));
            ring.SetActive(false);
            // (2) the second, on the ribbon at his wrist
            var wrist = wristBand != null ? wristBand.position : hero.Chest;
            Sound.Play(Sfx.Drip, 0.8f, wrist, 1.1f);
            yield return Cut(1.0f, u => Static(wrist + new Vector3(0.12f, 0.2f, -0.45f), wrist, 24f), 0.002f);
            // (3) he looks up; Voss looks up; the sky splits
            yield return Cut(1.2f, u => Static(vHead() + new Vector3(-0.9f, -0.4f, -0.8f), vHead() + Vector3.up * 0.4f, 30f), 0.005f);
            Strike(1f, 0f);
            Sound.Play(Sfx.Thunder, 1f);
            if (cam != null) cam.Shake(0.3f, 0.6f);
            Sound.Music("duel", 0.55f, true, 2f);
            // (4) the downpour sweeps across the terrace onto them: wide, as it arrives
            yield return Cut(3.2f, u => Static(Roof(156f, -8.5f) + Vector3.up * 3.2f, Roof(156.5f, 0f) + Vector3.up * 1.0f, Mathf.Lerp(40f, 46f, u)), 0.03f,
                u => rainAmount = Mathf.SmoothStep(0f, 1f, u));
            rainAmount = 1f;
            Destroy(drop); Destroy(ring);
            // the rain running off him
            yield return Cut(1.8f, u => Static(HeroHead() + new Vector3(0.7f, 0.0f, -0.9f), HeroHead(), 28f), 0.008f);
        }

        /// <summary>The black book (20 x 14 cm, 3.5 thick): two dark boards and a spine round a pale block of pages, whose
        /// edges show on three sides: it reads in his black hand, in a dark drawer, on a wet roof.</summary>
        static Transform MakeBook()
        {
            var root = new GameObject("TheBook").transform;
            var ink = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.07f, 0.07f, 0.075f) };
            var paper = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.86f, 0.85f, 0.8f) };
            void Part(Vector3 at, Vector3 size, Material m)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(c.GetComponent<Collider>());
                c.transform.SetParent(root, false);
                c.transform.localPosition = at;
                c.transform.localScale = size;
                c.GetComponent<Renderer>().sharedMaterial = m;
            }
            Part(new Vector3(0f, 0.0145f, 0f), new Vector3(0.2f, 0.006f, 0.14f), ink);       // the boards
            Part(new Vector3(0f, -0.0145f, 0f), new Vector3(0.2f, 0.006f, 0.14f), ink);
            Part(new Vector3(-0.097f, 0f, 0f), new Vector3(0.006f, 0.035f, 0.14f), ink);     // the spine
            Part(new Vector3(0.003f, 0f, 0f), new Vector3(0.19f, 0.023f, 0.132f), paper);    // the pages
            return root;
        }

        /// <summary>A memory, broken: one of Voss's stills, flickering, a line over it.</summary>
        IEnumerator VossFlash(int which, float secs, string who, string line)
        {
            Sound.Play(Sfx.FlashCut, 0.9f);
            Sound.Play(Sfx.Tinnitus, 0.4f);
            if (which == 3) { Sound.Play(Sfx.PipeHit, 1f); Sound.Play(Sfx.Bone, 0.8f); }
            vossFlash = which;
            flashCutAt = Time.unscaledTime;
            if (who != null) Say(who, line, secs);
            yield return RealWait(secs);
            vossFlash = 0;
            Sound.Play(Sfx.FlashCut, 0.6f);
        }

        // ================================================================ the duel

        IEnumerator TheDuel()
        {
            if (voss == null) RoofCast();
            if (voss == null) { vossStage = 5; yield break; }
            MayaHide(true);                                                    // (from the checkpoint too: in the doorway, not held up by nobody)
            HeroController.ChapterCombo = null;                                 // the Warden's TIMBER is not this fight's (no ★ on Voss)
            voss.PuppetPose(Roof(157.5f));
            voss.SetFacing(-1);
            hero.CinePose(Roof(152.5f));
            hero.SetFacing(1);
            Enemy.StoryFinale = EndIt((e, hit) => StartCoroutine(VossFinish(e)));                         // END IT, THE STUDENT (Finishers.cs)
            // the cane's blade comes out: the stance he taught him
            voss.KatanaBoss = true;
            voss.ShowCaneBlade(true);
            kataStarted = false;
            voss.PuppetPlay(Pick(voss.body, "katana_guard", "idle"), 0.2f);
            Sound.Play(Sfx.SwordSwing, 0.8f, voss.Chest, 1.3f);
            Sound.Music("duel", 0.7f, true, 1.2f);
            Strike(1f, 0.1f);
            if (hero.Style != FightStyle.Sword)
            {
                Say("VOSS", "Pick it up. I won't cut down an unarmed student.", 2.6f, HeadOf(voss));
                hero.GiveWeapon(FightStyle.Sword, 999);
                yield return RealWait(1.2f);
            }
            Say("VOSS", "Show me what's left of my best student.", 2.6f, HeadOf(voss));
            yield return Cut(2.6f, u => KLowArc(FortressPlan.RoofY, new Vector3(155f, FortressPlan.RoofY + 1.2f, 0f), u, 5.0f, -70f, -110f, 40f), 0.02f);
            SetArena(138f, FortressPlan.RoofX1);
            // the duel's shot: the two of them, centred and big, at every phone's width (16:9 to 21:9); the child in the
            // doorway when she fits. Open air at both ends of the terrace (the broken end is the drop, the storm): the
            // building's-walls limit held the frame back from the fight there and left the men tiny at its edge
            if (cam != null)
            {
                cam.SetBounds(FortressPlan.RoofX0 - 4f, FortressPlan.EdgeX + 8f);
                cam.DuelFraming(voss.transform, 7f, 11f, maya != null ? maya.transform : null);
            }
            FortressCheckpoint = 7;
            CineOff();
            barsPx = 0f;
            voss.PuppetRelease();
            voss.Passive = false;
            hero.CineRelease();
            hero.runSpeed = runSpeed;
            vossStage = 1;
            shotsFired = 0;
            ShowStreetBanner("I  ·  THE TEACHER");
            Sound.Music("duel", 0.7f, true, 1.0f);
            Sound.Tension(true);
        }

        bool kataStarted, kataDone;

        /// <summary>The climax of the teacher: the Kata of Three, the lines the hero learned in his gallery. Mirror all
        /// three. Then he throws the katana aside ("Not yours.") and takes the cane's blade from Voss bare-handed.</summary>
        IEnumerator VossKata()
        {
            voss.Puppet();
            voss.KataParries = 0;
            // face to face at a blade's distance, so every line can be met
            hero.CinePose(new Vector3(voss.transform.position.x - voss.Facing * -2.0f, voss.transform.position.y, 0f));
            hero.FaceTowards(voss.transform.position.x);
            voss.FaceTowards(hero.transform.position.x);
            Sound.Music("duel", 0.8f, true, 0.4f);
            Say("VOSS", "Do you remember this?", 2.0f, HeadOf(voss));
            if (TimeController.Instance != null) TimeController.Instance.SlowMo(0.5f, 1.0f);
            yield return RealWait(1.4f);
            foreach (var cut in new[] { "kesa", "gyaku", "yoko" })
            {
                voss.ShowKataLine(cut);
                MayaFlinch(0.8f);                                         // (blade on blade: she ducks back)
                Sound.Play(Sfx.SwordSwing, 0.5f, voss.Chest, 1.5f);
                float t = 0f;
                while (t < 1.1f && voss.KataLine && voss.KataParries < 4)
                {
                    t += StoryDt;
                    if (!voss.KataLineOpen) break;                       // met: on to the next line
                    yield return null;
                }
                bool met = voss.EndKataLine();
                if (!met)
                {
                    hero.TakeHit(new HitInfo { damage = 10f, direction = -1, knockback = 2f, heavy = true, react = "hit_chin", attacker = voss });
                    Sound.Play(Sfx.SwordHit, 1f, hero.Chest);
                }
                if (hero.IsDead) { voss.PuppetRelease(); kataStarted = false; yield break; }   // the retry handles it
                yield return RealWait(0.5f);
            }
            if (voss.KataParries >= 3)
            {
                if (TimeController.Instance != null) TimeController.Instance.SlowMo(0.25f, 1.2f);
                if (director != null) director.ShowBanner("THE KATA OF THREE  ·  MIRRORED", 2.2f);
                Say("VOSS", "...Well taught.", 2.0f, HeadOf(voss));
                yield return RealWait(2.0f);
            }
            // he throws it aside
            hero.CinePuppet();
            barsPx = 92f;
            hero.body.Play(hero.body.Has("katana_discard") ? "katana_discard" : "idle", 0.08f);
            yield return Cut(0.9f, u => Static(HeroHead() + new Vector3(1.2f, -0.2f, -2.2f), HeroHead() + Vector3.down * 0.4f, 34f), 0.01f);
            hero.DiscardKatana();
            Say("VOSS", "...What are you doing?", 2.0f, HeadOf(voss));
            yield return Cut(2.0f, u => Static(HeadOf(voss).position + new Vector3(-0.9f, 0.05f, -1.2f), HeadOf(voss).position, 28f), 0.01f);
            Say("YOU", "Not yours.", 1.8f);
            yield return Cut(1.8f, u => CineCam.DollyIn(HeroHead(), new Vector3(0.4f, 0.1f, 1f), u, 1.6f, 1.0f, 28f), 0.01f);
            // bare hands: inside his blade, the wrist, the twist; the cane's blade rings off the stones
            var vp = voss.transform.position;
            int hs = hero.transform.position.x <= vp.x ? -1 : 1;           // on the side he's on (not always the left: through him)
            hero.CinePose(new Vector3(vp.x + hs * 0.62f, vp.y, 0f));
            hero.FaceTowards(vp.x);
            voss.FaceTowards(hero.transform.position.x);
            hero.body.Play(hero.body.Has("clinch_enter") ? "clinch_enter" : "idle", 0.05f);
            voss.PuppetPlay(voss.body.Has("clinch_enter_v") ? "clinch_enter_v" : "hit_front", 0.05f);
            yield return Cut(0.8f, u => Static(vp + new Vector3(hs * 0.3f, 1.2f, -2.4f), vp + Vector3.up * 1.0f, 34f), 0.02f);
            voss.ShowCaneBlade(false);
            voss.KatanaBoss = false;
            Sound.Play(Sfx.SwordClash, 1f, vp, 0.7f);
            Sound.Play(Sfx.Bone, 0.8f, vp);
            if (cam != null) cam.Shake(0.12f, 0.2f);
            voss.HeldDamage(voss.maxHealth * 0.12f);
            yield return Cut(1.2f, u => Static(vp + new Vector3(0.8f, 0.4f, -2.0f), vp + Vector3.up * 0.4f, 36f), 0.02f);
            CineOff();
            barsPx = 0f;
            voss.PuppetRelease();
            voss.Passive = false;
            hero.CineRelease();
            kataDone = true;
        }

        // ================================================================ her, in the doorway
        // Through the duel she is out of the fight lane, in the stair door's dark opening at the back of the terrace (the
        // door is 1.4 m wide, its face at z 4.65: tools/blender/build_fortress_set.py), crouched small on the side towards
        // the fight, her walkie held to her chest in both hands, looking out at them; at the big moments (a heavy blow
        // either way, the gun up, a shot, the thunder) she ducks back into the doorway, head down, and looks out again.

        bool mayaHiding;
        Transform mayaWalkie;
        PuppetRig mayaRig;
        float mayaDuck, mayaFlinchUntil, mayaVossHp = -1f, mayaHeroHp = -1f;

        /// <summary>Crouched at the doorway's edge on the fight's side, looking out.</summary>
        static Vector3 MayaPeekSpot => Roof(FortressPlan.RoofDoorX + 0.5f, FortressPlan.RoofDoorZ - 0.08f);
        /// <summary>Pulled back into the middle of the doorway.</summary>
        static Vector3 MayaHideSpot => Roof(FortressPlan.RoofDoorX + 0.15f, FortressPlan.RoofDoorZ - 0.04f);

        void MayaHide(bool on)
        {
            if (maya == null || maya.body == null) { mayaHiding = false; return; }
            if (on)
            {
                mayaRig = PuppetRig.On(maya.body);
                maya.PuppetPose(MayaPeekSpot);
                maya.LookAtXZ(Roof(157f, 0f));                                     // three-quarters out: to the fight, and to us
                maya.PuppetPlay(Pick(maya.body, "crouch_idle", "duck", "idle_loose"), mayaHiding ? 0f : 0.25f);
                if (mayaWalkie == null)
                {
                    var hand = maya.body.Bone("hand.R");
                    if (hand != null)
                    {
                        mayaWalkie = MakeWalkie("RoofMayaWalkie");
                        WalkieInHand(mayaWalkie, maya.body, hand, maya.transform.localScale.y, true);
                        WalkiePip(mayaWalkie, 0.011f);
                    }
                }
                // both hands at her chest round the walkie, elbows down and in
                if (mayaRig != null)
                {
                    mayaRig.R.To(() => MayaChest(0.11f, -0.1f, -0.02f), () => Vector3.down + MayaSide() * 0.5f, 5f);
                    mayaRig.L.To(() => MayaChest(0.1f, -0.16f, 0.03f), () => Vector3.down - MayaSide() * 0.5f, 5f);
                    mayaRig.headRate = 5f;
                }
                mayaDuck = 0f;
                mayaVossHp = mayaHeroHp = -1f;
                mayaHiding = true;
            }
            else
            {
                mayaHiding = false;
                if (mayaRig != null) { mayaRig.L.Off(); mayaRig.R.Off(); mayaRig.nod = mayaRig.turn = mayaRig.chestNod = 0f; mayaRig.headRate = 3f; }
                if (mayaWalkie != null) { Destroy(mayaWalkie.gameObject); mayaWalkie = null; }
            }
        }

        /// <summary>Her right (the body's right on the ground).</summary>
        Vector3 MayaFwd() => mayaRig != null ? mayaRig.Forward : maya != null ? maya.transform.right : Vector3.right;
        Vector3 MayaSide() => Vector3.Cross(Vector3.up, MayaFwd());

        /// <summary>A point before her chest, in her own frame (forward, up, to her right), at her scale.</summary>
        Vector3 MayaChest(float fwd, float up, float right)
        {
            float s = maya.transform.localScale.y;
            var c = maya.body.Bone("chest");
            var at = c != null ? c.position : maya.transform.position + Vector3.up * 0.6f * s;
            return at + (MayaFwd() * fwd + Vector3.up * up + MayaSide() * right) * s;
        }

        /// <summary>She ducks back into the doorway for a moment.</summary>
        void MayaFlinch(float secs) { if (mayaHiding) mayaFlinchUntil = Mathf.Max(mayaFlinchUntil, Time.unscaledTime + secs); }

        void UpdateMayaHide()
        {
            if (!mayaHiding) return;
            if (maya == null || maya.body == null) { mayaHiding = false; return; }
            float dt = StoryDt;
            // a big blow, either way
            if (voss != null && voss.Alive)
            {
                float vh = voss.HealthFraction;
                if (mayaVossHp >= 0f && mayaVossHp - vh > 0.035f) MayaFlinch(0.9f);
                mayaVossHp = vh;
            }
            float hh = hero.maxHealth > 0f ? hero.Health / hero.maxHealth : 1f;
            if (mayaHeroHp >= 0f && mayaHeroHp - hh > 0.06f) MayaFlinch(1.1f);
            mayaHeroHp = hh;
            bool duck = Time.unscaledTime < mayaFlinchUntil || aiming || disarming;
            mayaDuck = Mathf.MoveTowards(mayaDuck, duck ? 1f : 0f, dt * (duck ? 5f : 1.4f));
            float d = Mathf.SmoothStep(0f, 1f, mayaDuck);
            maya.PuppetPose(Vector3.Lerp(MayaPeekSpot, MayaHideSpot, d));
            if (mayaRig == null) return;
            // looking out at the two of them; ducked, her head down over the walkie
            var mid = voss != null && voss.gameObject.activeInHierarchy ? (hero.transform.position + voss.transform.position) * 0.5f : hero.transform.position;
            mayaRig.LookTowards(mid, 60f);
            mayaRig.turn *= 1f - d;
            mayaRig.nod = Mathf.Lerp(-8f, 40f, d);
            mayaRig.chestNod = Mathf.Lerp(0f, 22f, d);
        }

        void UpdateVoss()
        {
            UpdateMayaHide();
            if (!mayaHere) return;
            if (vossStage >= 5) { UpdateDawn(); return; }
            if (finOn) return;                              // THE STUDENT playing: nothing else happens on the roof
            if (hero.IsDead) return;                        // the K.O. is on screen: no Kata over it
            if (vossStage == 0 || voss == null) return;
            if (!voss.Alive) { vossStage = 5; return; }
            float hp = voss.HealthFraction;
            if (vossStage == 1 && hp <= 0.75f && !kataStarted) { kataStarted = true; StartCoroutine(VossKata()); }
            if (vossStage == 1 && kataDone)
            {
                kataDone = false;
                vossStage = 2;
                nextAim = Time.time + 0.8f;
                ShowStreetBanner("II  ·  THE GUN");
                Say("VOSS", "Every one of them down there, you taught. I taught you.", 3.0f, HeadOf(voss));
                ShowGun(true);
                Sound.Play(Sfx.GunDraw, 0.9f, voss.Chest);
            }
            if (vossStage == 2 && !aiming && !disarming)
            {
                if (hp <= 0.3f) StartCoroutine(Disarm());
                else if (Time.time >= nextAim && !hero.IsDead && !hero.CinematicLock) StartCoroutine(VossAim());
            }
            if (vossStage == 3 && nextStrike > Time.unscaledTime + 4f) nextStrike = Time.unscaledTime + Random.Range(1.6f, 3.6f);   // the storm on top of them
        }

        void ShowGun(bool on)
        {
            if (vossGun == null && on && voss != null && voss.body != null)
            {
                var hand = voss.body.Bone("hand.R");
                if (hand == null) return;
                // the pistol (FighterFactory's: its barrel along +z, the grip down -y) with its barrel along the hand,
                // wrist to knuckles (measured: the hand bone to its fingers), its top on the thumb's side (the V4 hand's
                // +x, tools/blender/v4_rig.py), at its real size. (It hung off the bone unturned: the barrel stuck out of
                // his palm, square to his arm, and the aim line started beside it.)
                var fing = voss.body.Bone("fingers.R");
                var along = fing != null ? hand.InverseTransformDirection(fing.position - hand.position) : Vector3.up;
                along = along.sqrMagnitude > 1e-8f ? along.normalized : Vector3.up;
                var top = Vector3.right - along * Vector3.Dot(Vector3.right, along);
                float s = Mathf.Max(0.01f, hand.lossyScale.x);
                vossGun = new GameObject("VossGun").transform;
                vossGun.SetParent(hand, false);
                vossGun.localRotation = Quaternion.LookRotation(along, top.sqrMagnitude > 1e-6f ? top.normalized : Vector3.forward);
                vossGun.localScale = Vector3.one / s;
                vossGun.localPosition = along * (0.03f / s);
                FighterFactory.Model(vossGun, FightStyle.Gun, new Material(Shader.Find("Unlit/Color")) { color = new Color(0.02f, 0.02f, 0.02f) });
            }
            if (vossGun != null) vossGun.gameObject.SetActive(on);
        }

        /// <summary>The muzzle: the end of the barrel (FighterFactory's pistol: z 0.17, 0.02 up).</summary>
        Vector3 VossMuzzle => vossGun != null ? vossGun.TransformPoint(new Vector3(0f, 0.02f, 0.17f)) : voss != null ? voss.Chest + Vector3.up * 0.25f : Vector3.zero;

        void AimLine(bool on, float u = 0f)
        {
            if (aimLine == null)
            {
                var go = new GameObject("VossAim");
                aimLine = go.AddComponent<LineRenderer>();
                aimLine.positionCount = 2;
                aimLine.useWorldSpace = true;
                aimLine.sharedMaterial = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.85f, 0.05f, 0.06f) };
                aimLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            aimLine.enabled = on && (u < 0.75f || Mathf.Repeat(Time.unscaledTime * 18f, 1f) > 0.35f);
            if (!on) return;
            float wdt = Mathf.Lerp(0.008f, 0.022f, u);
            aimLine.startWidth = wdt;
            aimLine.endWidth = wdt * 0.6f;
            aimLine.SetPosition(0, VossMuzzle);
            aimLine.SetPosition(1, hero.Chest + Vector3.up * 0.25f);
        }

        /// <summary>Phase II: he steps off, raises the gun, the red line finds him, and he fires. Slip it
        /// (dodge as it goes off) or get in close while he aims and take it off him.</summary>
        IEnumerator VossAim()
        {
            aiming = true;
            voss.Puppet();
            int d = hero.transform.position.x > voss.transform.position.x ? 1 : -1;
            voss.SetFacing(d);
            // a step off him first, if he's too close to aim
            float gap = Mathf.Abs(hero.transform.position.x - voss.transform.position.x);
            if (gap < 3.6f)
            {
                var v0 = voss.transform.position;
                float tx = Mathf.Clamp(v0.x - d * (3.8f - gap), 139f, FortressPlan.RoofX1 - 0.4f);
                // backing off, still facing him (there's no "dodge_back": it fell to "walk", forward steps while he slid
                // up to 3.3 m backwards in 0.32 s). A quick back-pedal, 2.2 m/s; the retreat covers 0.7 m/s
                float back = Mathf.Abs(tx - v0.x), dur = Mathf.Max(0.32f, back / 2.2f);
                voss.PuppetPlay(Pick(voss.body, "dodge_back", "retreat", "walk"), 0.05f, Mathf.Max(1f, back / dur / 0.7f));
                for (float t = 0f; t < dur; t += Time.deltaTime)
                {
                    voss.PuppetPose(Vector3.Lerp(v0, new Vector3(tx, v0.y, v0.z), t / dur));
                    yield return null;
                }
            }
            voss.PuppetPlay(Pick(voss.body, "gun_aim", "gun_idle", "idle"), 0.08f);
            Sound.Play(Sfx.GunCock, 1f, voss.Chest);
            gunPromptUntil = Time.unscaledTime + 1.8f;
            float aimFor = shotsFired == 0 ? 1.7f : Random.Range(1.2f, 1.5f), t0 = 0f;
            bool closed = false;
            while (t0 < aimFor)
            {
                t0 += Time.deltaTime;
                aimU = t0 / aimFor;
                voss.SetFacing(hero.transform.position.x > voss.transform.position.x ? 1 : -1);
                AimLine(true, aimU);
                if (Mathf.Abs(hero.transform.position.x - voss.transform.position.x) < 1.5f && !hero.IsDead) { closed = true; break; }
                yield return null;
            }
            AimLine(false);
            aimU = -1f;
            if (closed) { yield return Disarm(); aiming = false; yield break; }
            // the shot
            Sound.Play(Sfx.GunshotIndoor, 1f, VossMuzzle);
            Sound.Play(Sfx.ShellCasing, 0.6f, VossMuzzle);
            if (InkFx.Instance != null) { InkFx.Instance.ImpactFlash(0.05f); InkFx.Instance.Splash(VossMuzzle, Vector3.right * voss.Facing, 8, Color.white); }
            if (cam != null) cam.Shake(0.12f, 0.15f);
            shotsFired++;
            if (hero.Invulnerable || hero.Ducking)
            {
                if (WaveDirector.Instance != null) WaveDirector.Instance.AddStyle(200, "SLIPPED THE SHOT");
                if (TimeController.Instance != null) TimeController.Instance.SlowMo(0.3f, 0.35f, 0.02f, 0.2f);
                if (InkFx.Instance != null) InkFx.Instance.Splash(hero.Chest + new Vector3(voss.Facing * 2.5f, 0.2f, 1.5f), Vector3.up, 12, new Color(0.9f, 0.9f, 0.9f));
            }
            else if (!hero.IsDead)
                hero.TakeHit(new HitInfo { damage = 14f, direction = voss.Facing, knockback = 3.5f, heavy = true });
            yield return new WaitForSeconds(0.4f);
            if (voss != null && voss.Alive && vossStage == 2)
            {
                voss.PuppetRelease();
                voss.Passive = false;
            }
            nextAim = Time.time + Random.Range(3.4f, 5.2f);
            aiming = false;
        }

        /// <summary>In close: he turns the wrist, the shot goes into the sky, the gun goes off the roof.</summary>
        IEnumerator Disarm()
        {
            disarming = true;
            AimLine(false);
            aimU = -1f;
            hero.CinePuppet();
            voss.Puppet();
            int d = voss.transform.position.x > hero.transform.position.x ? 1 : -1;
            hero.SetFacing(d);
            voss.SetFacing(-d);
            var vp = voss.transform.position;
            hero.CinePose(new Vector3(vp.x - d * 0.85f, FortressPlan.RoofY, 0f));
            hero.body.Play(Pick(hero.body, "gedan_barai", "parry", "block_high"), 0.04f);
            voss.PuppetPlay(Pick(voss.body, "gun_aim", "gun_idle", "idle"), 0.04f);
            if (TimeController.Instance != null) TimeController.Instance.SlowMo(0.2f, 1.6f, 0.02f, 0.3f);
            Sound.Play(Sfx.SlowmoIn, 0.8f);
            var mid = (hero.transform.position + vp) * 0.5f + Vector3.up * 1.2f;
            // low and close on the two of them and the gun between them
            yield return Cut(0.8f, u => Static(mid + new Vector3(-d * 0.4f, -0.7f, -1.6f), mid, 34f), 0.01f);
            Sound.Play(Sfx.GunshotIndoor, 1f, mid + Vector3.up * 0.4f);
            Strike(1f, 0f);
            if (InkFx.Instance != null) InkFx.Instance.ImpactFlash(0.06f);
            hero.body.Play(Pick(hero.body, "gyaku_zuki", "oi_zuki", "punch"), 0.03f);
            voss.PuppetPlay(Pick(voss.body, "hit_front", "idle"), 0.03f, 0.7f);
            Sound.Play(Sfx.PunchHeavy, 1f, mid);
            Sound.Play(Sfx.Bone, 0.7f, mid);
            // the gun: out of his hand, over the parapet, into the storm
            Vector3 g0 = vossGun != null ? vossGun.position : mid;
            if (vossGun != null) vossGun.SetParent(null, true);
            var gv = new Vector3(d * 2.2f, 4.5f, -3.4f);
            yield return Cut(1.6f, u => Static(g0 + new Vector3(-d * 2.4f, 0.6f, -1.2f), vossGun != null ? vossGun.position : g0, 40f), 0.02f,
                u =>
                {
                    if (vossGun == null) return;
                    float tt = u * 1.6f;
                    vossGun.position = g0 + gv * tt + Vector3.down * 4.9f * tt * tt;
                    vossGun.Rotate(0f, 0f, 900f * StoryDt);
                });
            if (vossGun != null) { Destroy(vossGun.gameObject); vossGun = null; }
            Sound.Play(Sfx.SlowmoOut, 0.6f);
            if (WaveDirector.Instance != null) WaveDirector.Instance.AddStyle(400, "DISARMED");
            // him: furious now
            Say("VOSS", "...Then let's finish what I started.", 2.4f, HeadOf(voss));
            Strike(0.9f, 0.2f);
            yield return Cut(2.2f, u => CineCam.DollyIn(HeadOf(voss).position, new Vector3(-d * 1f, -0.15f, 0.6f), u, 2.4f, 1.5f, 30f), 0.015f);
            vossStage = 3;
            voss.DriverPhase = 3;
            voss.QueueEnrage();
            ShowStreetBanner("III  ·  THE EDGE");
            CineOff();
            barsPx = 0f;
            hero.CineRelease();
            hero.runSpeed = runSpeed;
            voss.PuppetRelease();
            voss.Passive = false;
            disarming = false;
        }

        // ================================================================ the fall

        IEnumerator TheFall()
        {
            Sound.Tension(false);
            AimLine(false);
            vossStage = 5;
            if (cam != null) cam.DuelFraming(null);                         // the cutscenes from here
            if (voss == null) yield break;
            voss.Puppet();
            yield return RealWait(0.4f);
            hero.CinePuppet();
            barsPx = 92f;
            var edge = Roof(FortressPlan.EdgeX + 0.2f, -2.9f);
            // the last blow drives him back to the broken end
            var v0 = voss.transform.position;
            if (!vossFinished) hero.CinePose(Roof(Mathf.Min(v0.x - 1.2f, FortressPlan.EdgeX - 2.2f)));      // (after THE STUDENT he stands where it left him)
            hero.SetFacing(1);
            voss.SetFacing(-1);
            if (vossFinished) voss.PuppetPlay(Pick(voss.body, "retreat", "stumble_back", "idle"), 0.35f, 0.8f);   // reeling on, step by step
            else voss.PuppetPlay(Pick(voss.body, "stagger", "hit_front", "idle"), 0.05f, 0.6f);
            if (TimeController.Instance != null) TimeController.Instance.SlowMo(0.3f, 1.4f, 0.02f, 0.3f);
            Strike(1f, 0.1f);
            Sound.Music("storm", 0.45f, true, 2f);
            yield return Cut(1.8f, u => Static(Roof(FortressPlan.EdgeX - 3.4f, -5.2f) + Vector3.up * 0.4f, Roof(FortressPlan.EdgeX - 0.6f, -1.6f) + Vector3.up * 1.2f, 40f), 0.02f,
                u => voss.PuppetPose(Vector3.Lerp(v0, edge, Mathf.SmoothStep(0f, 1f, u))));
            // over: one hand on the broken stone
            Sound.Play(Sfx.BodyFall, 0.9f, edge);
            Sound.Play(Sfx.Crate, 0.6f, edge);
            // hanging off the terrace's front edge (z -3.2), facing in at the stone, his hands on its lip: the V4 hang
            // puts the root 0.22 out from an edge and 1.6 under its top (tools/blender/v4_hang.py), x his 1.04. (He hung
            // side on, facing along the roof, his hands in the air off the edge.)
            var hang = new Vector3(edge.x + 0.1f, FortressPlan.RoofY - 1.6f * 1.04f, -3.2f - 0.22f * 1.04f);
            voss.PuppetPose(hang);
            voss.LookAtXZ(hang + Vector3.forward);
            voss.PuppetPlay(Pick(voss.body, "hang", "idle"), 0.05f);
            hero.CinePose(Roof(FortressPlan.EdgeX - 0.4f, -2.0f));
            hero.LookAtXZ(hang);                                            // on his knee at the edge, turned to him below
            hero.body.Play(Pick(hero.body, "kneel_hand", "kneel_hold", "idle"), 0.2f);
            var vh = HeadOf(voss);
            // high, over the edge, down at him: the drop under him, the valley's lights
            yield return Cut(2.4f, u => Static(edge + new Vector3(-0.8f, 2.6f, 1.2f), vh.position + Vector3.down * 0.6f, 44f), 0.03f);
            Say("VOSS", "We're the same, you and me. You know we are.", 3.2f, vh);
            yield return Cut(3.2f, u => Static(vh.position + new Vector3(0.7f, -1.2f, -1.6f), vh.position + Vector3.up * 0.4f, 30f), 0.02f);
            Say("VOSS", "Give me your hand, son.", 2.2f, vh);
            StartCoroutine(HoldWhile(() => scAsk != ScAsk.None, () => Cine(Static(edge + new Vector3(-0.8f, 2.6f, 1.2f), vh.position + Vector3.down * 0.6f, 44f))));
            yield return ChooseFrom("REACH FOR HIM", "LET GO");
            reached = chosen == 0;
            if (reached)
            {
                // he reaches; Voss's glove comes off in his hand, empty
                hero.body.Play(Pick(hero.body, "kneel_hand", "kneel_hold", "idle"), 0.1f);
                Sound.Play(Sfx.Cloth, 0.8f, vh.position);
                Say("YOU", "Take it.", 1.4f);
                yield return Cut(1.6f, u => Static(edge + new Vector3(-0.3f, 0.9f, 0.6f), edge + Vector3.down * 0.6f, 32f), 0.02f);
                Sound.Play(Sfx.Crate, 0.7f, edge, 0.8f);
                Say("VOSS", "...Good boy.", 1.8f, vh);
                yield return Cut(2.0f, u => Static(vh.position + new Vector3(0.7f, -1.2f, -1.6f), vh.position + Vector3.up * 0.4f, 30f), 0.02f);
            }
            else
            {
                Say("YOU", "No. We're not.", 1.8f);
                yield return Cut(2.0f, u => Static(HeroHead() + new Vector3(0.6f, -0.6f, -1.0f), HeroHead(), 30f), 0.01f);
                Say("YOU", "I came home.", 2.4f);
                yield return Cut(2.6f, u => CineCam.DollyIn(HeroHead(), new Vector3(-0.3f, 0.2f, 1f), u, 1.5f, 1.0f, 28f), 0.01f);
            }
            // the lightning finds the broken parapet; the stone gives
            Lightning(1f, 1f, 0f);
            if (LightningSwap.Instance != null) LightningSwap.Instance.Bolt(edge + new Vector3(2f, 40f, 4f), edge + Vector3.up * 0.2f, 0.9f);
            nextStrike = Time.unscaledTime + 4f;
            Sound.Play(Sfx.Boom, 1f, edge);
            Sound.Play(Sfx.Thunder, 1f, edge);
            if (cam != null) cam.Shake(0.4f, 0.6f);
            if (InkFx.Instance != null) { InkFx.Instance.ImpactFlash(0.1f); InkFx.Instance.Splash(edge, Vector3.up, 40, new Color(0.85f, 0.85f, 0.85f)); }
            yield return Cut(0.9f, u => Static(Roof(FortressPlan.EdgeX - 4f, -6f) + Vector3.up * 1.0f, edge, 40f), 0.08f);
            // he falls into the storm
            Sound.Play(Sfx.FallScream, 1f, hang);
            var lookFrom = edge + new Vector3(-0.4f, 2.0f, 0.6f);
            yield return Cut(2.6f, u => Static(lookFrom, voss.transform.position, 46f), 0.03f,
                u => { float tt = u * 2.6f; voss.PuppetPose(hang + new Vector3(0.3f * tt, -4.9f * tt * tt, -0.9f * tt)); });
            voss.gameObject.SetActive(false);
            // on him, in the rain, on his knees at the edge
            hero.body.Play(Pick(hero.body, "kneel_hurt", "kneel_hand", "idle"), 0.3f);
            yield return Cut(2.4f, u => CineCam.DronePullAway(hero.transform.position + Vector3.up * 0.7f, u, 2.2f, 7f, 0.6f, 5f, 40f), 0.03f);
        }

        // ================================================================ her

        IEnumerator Reunion()
        {
            Sound.Music("finale", 0.75f, false, 2.5f);
            hero.CinePose(Roof(FortressPlan.EdgeX - 2.4f));
            hero.SetFacing(-1);
            hero.body.Play(Pick(hero.body, "idle_loose"), 0.3f);           // it's over: standing, not in his guard
            if (maya == null) yield break;
            // she comes out of the doorway and runs to him across the wet stones (her walkie back in her pocket: the walk-out
            // gives it to her again)
            var m0 = MayaPeekSpot;
            MayaHide(false);
            var m1 = Roof(FortressPlan.EdgeX - 3.0f, 0f);
            maya.PuppetPose(m0);
            maya.SetFacing(1);
            maya.PuppetPlay(Pick(maya.body, "run", "walk"), 0.1f, Vector3.Distance(m0, m1) / 3.2f / (4.8f * 0.58f));   // her run at the pace she covers (it slid at 1.3)
            Sound.Play(Sfx.Splash, 0.5f, m0);
            yield return Cut(3.2f, u => Static(Roof(FortressPlan.EdgeX - 6f, -5.5f) + Vector3.up * 1.0f, Vector3.Lerp(m0, m1, u) + Vector3.up * 0.6f, 38f), 0.025f,
                u => maya.PuppetPose(Vector3.Lerp(m0, m1, u)));
            // he goes down to her; she's in his arms
            hero.body.Play(Pick(hero.body, "kneel_hold", "kneel_hand", "idle"), 0.25f);
            maya.PuppetPose(Roof(FortressPlan.EdgeX - 2.85f, -0.1f));
            maya.PuppetPlay(Pick(maya.body, "idle_loose"), 0.2f);          // a child in her father's arms, not in a boxing guard
            var mh = HeadOf(maya);
            Sound.Play(Sfx.Cloth, 0.8f, m1);
            yield return Cut(2.4f, u => CineCam.DollyIn((mh.position + HeroHead()) * 0.5f, new Vector3(0.2f, -0.1f, 1f), u, 3.0f, 2.0f, 34f), 0.015f);
            Say("MAYA", "Papa... you came.", 2.4f, mh);
            yield return Cut(2.6f, u => Static(mh.position + new Vector3(0.7f, 0.0f, -0.9f), mh.position, 28f), 0.01f);
            Say("YOU", "I promised, sweetheart.", 2.4f);
            yield return Cut(2.6f, u => Static(HeroHead() + new Vector3(-0.7f, -0.05f, -0.9f), HeroHead(), 28f), 0.01f);
            Say("MAYA", "Mama said you'd always come home.", 3.0f, mh);
            yield return Cut(3.0f, u => CineCam.DollyIn(mh.position, new Vector3(-0.4f, 0.05f, 1f), u, 1.6f, 1.0f, 28f), 0.01f);
            Say("YOU", "...Always.", 2.2f);
            Sound.Play(Sfx.MemoryMaya, 0.5f);
            yield return Cut(2.6f, u => Static(HeroHead() + new Vector3(0.5f, 0.1f, -0.9f), HeroHead(), 26f), 0.01f);
            // the ribbon, off his wrist, back in her hair: the player ties it
            {
                var hairAt = mh.position + Vector3.up * 0.09f;
                StartCoroutine(HoldWhile(() => scAsk != ScAsk.None, () => Cine(CineCam.DollyIn(hairAt, new Vector3(0.3f, -0.4f, 1f), 1f, 0.9f, 0.6f, 26f))));
                yield return DragTo("TIE HER RIBBON", Vector2.up, null, hairAt);
            }
            TieRibbon();
            Sound.Play(Sfx.Cloth, 0.7f, mh.position);
            Sound.Play(Sfx.MusicNote, 0.5f);
            yield return Cut(3.0f, u => CineCam.DollyIn(mh.position + Vector3.up * 0.08f, new Vector3(0.3f, -0.4f, 1f), u, 0.9f, 0.6f, 26f), 0.01f);
        }

        /// <summary>The red ribbon he wore all the way here: a bow in her hair again.</summary>
        void TieRibbon()
        {
            if (maya == null) return;
            var hd = HeadOf(maya);
            if (wristBand != null) { Destroy(wristBand.gameObject); wristBand = null; }
            var bow = Ribbon.Bow(hd, 0.08f, true);
            // the bow is built in world metres: undo the head's scale (she is small), then sit it on top, facing out
            float ls = Mathf.Max(0.01f, hd.lossyScale.x);
            bow.localScale = Vector3.one / ls;
            bow.position = hd.position + Vector3.up * 0.13f - hd.right * 0.0f;
            bow.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
        }

        // ================================================================ the dawn

        void UpdateDawn()
        {
            if (storm) return;
            lensRain = Mathf.MoveTowards(lensRain, 0f, StoryDt * 0.15f);
        }

        bool reached;

        IEnumerator Dawn()
        {
            // the storm goes over: the rain thins and stops, the sky comes up. The sword is put down: he picks up the
            // book, takes her hand and walks out with nothing in his but his walkie
            hero.CineArm(FightStyle.Fists);
            storm = false;
            if (rainPs != null) rainPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Sound.Ambience(0.25f, 0.25f, 22000f);
            Sound.Play(Sfx.Wind, 0.35f);
            LightningSwap.Dawn = true;                                   // the morning bake (docs/story/walkout.md)
            yield return Cut(5.0f, u => Static(Roof(FortressPlan.EdgeX + 4f, -8f) + Vector3.up * 2.6f, Roof(FortressPlan.EdgeX - 3f) + Vector3.up * 0.8f, Mathf.Lerp(30f, 46f, u)), 0.01f,
                u => dawn = u);
            // 6.10 the book lies open in the rain where he dropped it: he picks it up, and puts it inside his coat
            var bp = bookProp != null ? bookProp.position : Roof(FortressPlan.EdgeX - 1.9f, -1.5f);
            hero.CinePose(new Vector3(bp.x - 0.7f, FortressPlan.RoofY, bp.z + 0.2f));
            hero.SetFacing(1);
            hero.body.Play(Pick(hero.body, "kneel_hand", "idle"), 0.3f);
            if (maya != null) { maya.PuppetPose(new Vector3(bp.x - 1.3f, FortressPlan.RoofY, bp.z + 0.4f)); maya.SetFacing(1); maya.PuppetPlay(Pick(maya.body, "idle_loose"), 0.2f); }
            yield return Cut(3.0f, u => Static(bp + new Vector3(-0.5f, 0.6f, -0.9f), bp, 30f), 0.01f);
            if (bookProp != null) bookProp.gameObject.SetActive(false);
            Sound.Play(Sfx.Cloth, 0.7f, hero.Chest);
            Say("YOU", "...Forty-one names.", 2.2f);
            yield return Cut(2.4f, u => Static(HeroHead() + new Vector3(0.7f, -0.1f, -1.0f), HeroHead(), 30f), 0.01f);
            hero.body.Play(Pick(hero.body, "idle_loose"), 0.3f);
            // she comes to him; her hand finds his: at his side, on the camera's side of him (0.25 behind him and 0.1
            // off, she stood inside his body)
            if (maya != null) { maya.PuppetPose(new Vector3(bp.x - 0.75f, FortressPlan.RoofY, bp.z + 0.2f - 0.46f)); maya.PuppetPlay(Pick(maya.body, "idle_loose"), 0.2f); }
            Say("MAYA", "Papa?", 1.4f, maya != null ? HeadOf(maya) : null);
            yield return Cut(1.8f, u => Static(Roof(bp.x - 1.0f, -3.5f) + Vector3.up * 1.0f, Roof(bp.x - 1.0f, bp.z) + Vector3.up * 0.8f, 36f), 0.01f);
            Say("YOU", "...Let's go home.", 2.2f);
            yield return Cut(2.6f, u => Static(Roof(bp.x - 1.0f, -3.2f) + Vector3.up * 0.9f, Roof(bp.x - 1.0f, bp.z) + Vector3.up * 0.75f, Mathf.Lerp(36f, 33f, u)), 0.01f);
            Sound.MusicStop(2.0f);
            for (float t0 = 0f; t0 < 1.4f; t0 += StoryDt) { blackout = t0 / 1.4f; yield return null; }
            blackout = 1f;
            dawn = 0f;
            yield return RealWait(0.6f);
            // the walk-out: the highlight (docs/story/walkout.md)
            yield return WalkOut();
            CineOff();
            cardAt = Time.unscaledTime;
            cardLine = reached ? "He reached for him anyway." : "No. I came home.";
            cardTitle = "THE STORM";
            yield return RealWait(6.0f);
            CineOff();
            Sound.MusicStop(4f);
            phase = Phase.End;
        }

        // ================================================================ on screen

        void FinaleGUI(float w, float h)
        {
            if (dawn > 0f && cardAt < 0f && blackout < 0.99f)
            {
                Fill(new Rect(0, 0, w, h), new Color(1f, 0.96f, 0.9f, 0.1f * dawn));
                for (int i = 0; i < 8; i++) Fill(new Rect(0, h * i / 16f, w, h / 16f), new Color(1f, 0.95f, 0.88f, 0.05f * dawn * (1f - i / 8f)));
            }
            if (vossFlash > 0)
            {
                if (vossStills == null)
                {
                    vossStills = new Texture2D[4];
                    for (int i = 1; i <= 3; i++) vossStills[i] = Resources.Load<Texture2D>($"Story/Flash/voss_{i}");
                }
                float t0 = Time.unscaledTime - flashCutAt;
                Fill(new Rect(0, 0, w, h), Color.black);
                var tex = vossStills[vossFlash];
                if (tex != null && Mathf.Repeat(t0 * 6f, 1f) > 0.06f && t0 > 0.05f)
                {
                    float zoom = 1.06f + 0.04f * t0;
                    float jx = (Mathf.PerlinNoise(t0 * 9f, 0.2f) - 0.5f) * 14f, jy = (Mathf.PerlinNoise(0.6f, t0 * 9f) - 0.5f) * 10f;
                    float iw = w * zoom, ih = iw * 9f / 16f;
                    if (ih < h * zoom) { ih = h * zoom; iw = ih * 16f / 9f; }
                    GUI.DrawTexture(new Rect((w - iw) * 0.5f + jx, (h - ih) * 0.5f + jy, iw, ih), tex);
                }
            }
            if (voss != null && vossStage >= 1 && vossStage < 5 && voss.Alive)
            {
                float bw = Mathf.Min(560f, w - 80f), x = (w - bw) * 0.5f, y = 96f;           // below the pause and ? buttons (top centre)
                Fill(new Rect(x - 2, y - 2, bw + 4, 14), new Color(0f, 0f, 0f, 0.6f));
                Fill(new Rect(x, y, bw * voss.HealthFraction, 10), new Color(0.85f, 0.85f, 0.85f));
                foreach (float mk in new[] { 0.62f, 0.3f }) Fill(new Rect(x + bw * mk - 1, y - 3, 2, 16), new Color(0.8f, 0.06f, 0.07f));
                cap.alignment = TextAnchor.MiddleCenter;
                cap.normal.textColor = new Color(1f, 1f, 1f, 0.9f);
                string ph = vossStage >= 3 ? "III  ·  THE EDGE" : vossStage == 2 ? "II  ·  THE GUN" : "I  ·  THE TEACHER";
                GUI.Label(new Rect(x, y - 30, bw, 26), Spaced("VOSS") + "     " + ph, cap);
                cap.alignment = TextAnchor.MiddleLeft;
            }
            if (aimU >= 0f && Time.unscaledTime < gunPromptUntil + 1f)
            {
                float a = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 12f);
                cap.alignment = TextAnchor.MiddleCenter;
                cap.normal.textColor = new Color(1f, 0.25f, 0.25f, a);
                GUI.Label(new Rect(0, h * 0.24f, w, 30), Application.isMobilePlatform ? "SWIPE TO SLIP THE SHOT   ·   OR GET IN CLOSE" : "DODGE TO SLIP THE SHOT   ·   OR GET IN CLOSE", cap);
                cap.alignment = TextAnchor.MiddleLeft;
            }
            if (false && theEndAt > 0f && phase != Phase.End)
            {
                float t0 = Time.unscaledTime - theEndAt;
                float a = Mathf.Clamp01(t0 / 1.6f);
                Fill(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, a));
                float ta = Mathf.Clamp01((t0 - 1.4f) / 1.2f);
                int bs = big.fontSize;
                big.fontSize = 96;
                big.normal.textColor = new Color(1f, 1f, 1f, ta);
                GUI.Label(new Rect(0, h * 0.36f, w, 110), Spaced("THE END"), big);
                big.fontSize = bs;
                Fill(new Rect(w * 0.5f - 150 * ta, h * 0.36f + 112, 300 * ta, 3), new Color(0.8f, 0.06f, 0.07f, ta));
                cap.alignment = TextAnchor.MiddleCenter;
                cap.normal.textColor = new Color(1f, 1f, 1f, 0.75f * Mathf.Clamp01((t0 - 2.8f) / 1f));
                GUI.Label(new Rect(0, h * 0.36f + 128, w, 30), Spaced("HE CAME HOME"), cap);
                cap.alignment = TextAnchor.MiddleLeft;
            }
        }
    }
}
