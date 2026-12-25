# DEVLOG

## 2026-11-03: Prototype 0.1 (week 1 goals)

**Goal:** one grey-box room where tapping left and right feels great.

Done:
- Blender pipeline, fully scripted: stickman mesh (1,222 vertices), a 12-bone rig and 13 clips (idle, run, jab, cross, front kick, roundhouse, back kick, flying kick, dodge, hit front, hit back, knockdown, windup). Poses are authored as side-on angles; the script grounds the feet automatically. Preview sheets are in `docs/previews/`.
- Unity runtime:
    - clip player built on Playables, so no Animator Controller asset is needed
    - gesture input with a 0.25 s input buffer
    - hero targeting, auto-dash and combo
    - context moves: back kick, flying kick at enemies above, finisher
    - counter and perfect dodge, both into bullet time
    - enemy AI with 2 attack tokens and red telegraphs
    - five spawn kinds
    - hit-stop and slow-mo controller
    - camera director with framing, shake and the orbit kill cam
    - ink splashes, trails, impact flash, synthesized hit sounds
    - IMGUI HUD with grade and restart
- Editor: FBX import rules; the whole scene (room, staircase, landing, doors, spawns, hero, systems) is built from code; Android build method.
- CI: GameCI workflow builds an APK on push.
- Verified: all scripts compile against Unity 6.3.27f2 assemblies.

Not verified yet (needs a Unity license):
- the in-editor run
- the FBX import facing (it is auto-calibrated at runtime from the front-kick clip)
- the device build

Next:
1. Unity license, then the first APK.
2. Tune dash speed, hit timings and the kill cam from the playtest video.
3. Style test: 3 moves in the final ink look.

## 2026-11-04: Look matched to the reference video, landscape only

The reference video set the look: solid black stickmen with thick limbs and big round heads, side-on on a soft grey backdrop. The ground is black and the fallen pile up on it. Hits flash with white slash arcs and light bursts, with black spatter.

- Stickman regenerated: limbs and torso about 60% thicker, head 0.13 → 0.165 m radius.
- Scene restyled: everything is unlit black silhouette. A grey gradient backdrop follows the camera. The lights are removed (cheaper on phones). Camera is lower and more side-on (FOV 32).
- FX:
    - white limb trails, which read as slash arcs
    - additive light bursts behind heavy hits and kills
    - round ink blots instead of square particles
- Defeated enemies stay on the ground; at most 30 bodies, oldest removed first.
- Landscape only: player settings are applied on editor open and on every build; the game also locks orientation at runtime.
- The scene is versioned (`SceneVersion = 2`), so an open editor rebuilds it automatically after a pull.
- Swords: later, as planned.

## 2026-11-04: Real martial arts from motion capture

Twelve of the 15 moves are now real human motion from the CMU motion-capture database, which is free for commercial use; the credit is in `tools/mocap/README.md`.

| Moves | Source |
| --- | --- |
| idle (boxing guard), jab, cross | boxing sessions |
| front kick, roundhouse, back kick, knee | kicking sessions |
| flying kick, spin kick | acrobatic jump kicks |
| dodge | a real backflip |
| knockdown | a real fall |
| run | a real run |

- `tools/blender/retarget.py` maps the actor onto the 12-bone stickman:
    - the hips and chest take full orientation, so twist and turns come through
    - the limbs follow the actor's limb directions
    - the hips height keeps the feet on the ground
    - each move is aimed along the screen, or backwards for the back kick
- Punches are straightened to full extension at impact, so they read side-on.
- Impact frames are set to each strike's maximum reach.
- New attacks:
    - knee (in the combo: jab, cross, knee, front kick, jab, cross, roundhouse)
    - spin kick, which alternates with the roundhouse as the cinematic finisher
- Dodge is a backflip, carried in the swiped direction; ceiling enemies flip down.
- Still hand-keyed: hit reactions and the enemy wind-up.

## 2026-11-04: Sword and Gun-Fu styles

You switch styles with a swipe down (Fists → Sword → Gun-Fu). Controls stay the same; the moves change.

- **Rig:** hand bones added. A hand's angle is its weapon's direction, so each pose aims the blade or barrel exactly. Motion-captured clips carry the hand rigidly with the forearm.
- **Sword (hand-keyed, reference style):**
    - idle; rising cut, overhead cut, lunging thrust as the finisher
    - back slash behind without turning; leaping overhead slam on swipe up
    - cuts cleave everyone in reach; a wide white tip trail draws the crescent slash arcs
- **Gun-Fu (hand-keyed):**
    - idle at a compressed ready position; shoot forward with recoil; shoot behind without turning
    - pistol-whip, then grapple and throw, followed automatically by a slow-mo finishing shot on the downed enemy
    - 12-round magazine with an automatic reload
    - each shot draws a white tracer, a muzzle flash and a generated gunshot sound
- **Enemies:** from wave 2, 30–45% carry swords and attack with telegraphed overhead cuts.
- **Mocap note:** CMU's swordplay (02_07–09) and shooting (79_96, 80_03) recordings were tried. They are slow demonstrations, so the weapon moves are hand-animated for big readable arcs instead. Their joint caches are kept in `tools/mocap/cache` for later use.
- Scene version 4.

## 2026-11-04: Gameplay redesign (0.2)

Your feedback was that the gameplay wasn't good, along with a second reference: the early-2000s Flash stickman fights. I took the qualities of that reference rather than its content: vertical play in a building cut-away, colourful crowds, improvised weapons, acrobatics.

- **Arena:** a two-floor cut-away:
    - light interior back wall, black floors and outer walls
    - an open ledge on the upper floor
    - a staircase in a lane behind the fight lane, so ground fights pass in front of it
    - doors on both floors, a back door, a ceiling vent
- **Enemies** rewritten, with four colour-coded types: brawler, swordsman, gunner (laser sight, then a shot), and brute (every 5th wave).
    - Up to 3 attack at once (attack tokens).
    - They path between floors: up the stairs lane, or a flip off the ledge.
    - They get up after knockdowns and taunt while waiting.
    - Wall splats and drops off the ledge are kills.
    - The fallen leave colour stains on the floors and walls.
- **Weapons are earned:** swordsmen and gunners drop their weapons, and the hero grabs them on the run. A spent weapon is thrown as a homing, spinning kill; swipe down throws it early.
- **Vault:** a dodge into an attacker's red flash is a slow-mo front flip over them, landing at their back.
- **Floors:** the hero leaps up to the upper floor, or dives down from it, by striking at an enemy there.
- **Rampage:** the Flow meter fills with action. When it's full, a two-finger tap gives 5 s of slowed time where each tap blinks to an enemy for a one-hit finisher.
- **Hooks:**
    - a live style rank (D–SSS) that multiplies your score; variety counts
    - endless floors of 5 waves with rising difficulty
    - saved best score and floor
- **HUD:** health, Flow and Rampage prompt, weapon uses, rank letter, floor and wave, letterbox bars in slow-mo, results with bests.
- **New animations:** front-flip vault, weapon throw, get-up, taunt, gunner aim.
- Scene version 6.

## 2026-11-04: Abilities from the reference, chapters, premium building (0.3)

I re-studied the Xiao Xiao 3 reference frame by frame and built the abilities it shows, as original mechanics:
- **Ledge hang and climb:** fighters jump, hang by their hands under the upper floor's edge and pull up. Enemies use it too, and can be knocked off while hanging.
- **Grab and throw:** up close with fists. The thrown enemy becomes a projectile that knocks down others (human bowling).
- **On-floor finishers:** stomp an enemy lying on the floor, or giant-swing it by the legs, sweeping others before letting go.
- **Knife throwers:** knives in flight. Duck them, or tap as one arrives to catch it and throw it back.
- **Grappling:** brawlers can grab and hold the hero. Tap 4 times to break free with a reversal throw.
- **Wall flip and slide kick:** two more meanings for the dodge swipe.
- **Weapon progression:** knives and pipes join the sword and gun; each chapter's waves introduce them in turn.
- **Boss entrance:** a camera close-up and slow motion.

New hand-keyed clips: hang, climb_up, stomp, swing_hold, duck, slide_kick, grab_attack, hold_victim, struggle.

**Premium building:** `EnvironmentBuilder` generates and places everything in code:
- textures: architectural concrete (formwork seams, tie holes, drips, grime) and a night skyline with a moon and lit windows
- high clerestory windows, so fighters always stand against lit concrete
- swaying, flickering lamps with additive light cones
- pipes, balusters, trims, an exit sign, crates, haze and dust
- a vignette and film grain over the HUD

A design mock-up is in `docs/previews/building_mockup.png`. The first version of the mock-up showed the black hero disappearing against dark windows and the black back doorway. That led to raising the windows above head height and lighting the corridor.

Scene version 7.

## 2026-11-04: Chibi proportions and smoother animation

- **New body:** about 1.45 m tall instead of 1.85 m.
    - head radius 0.21 m
    - a round belly and chest
    - short, thick limbs
    - little round feet
    - two small white eyes that blink, and close when a fighter is down
- **What adapted to it:**
    - Poses are angles, so they carry over unchanged; explicit hip offsets in the hand-keyed poses are scaled.
    - Motion-capture hip height is scaled to the shorter legs.
    - In the game: melee reach, chest height, ledge hang height, swing and grab spacing, weapon size (80%), and camera framing.
- **Smoothness:**
    - The clip player blends up to 6 clips at once with eased crossfades, so rapid combos and interruptions never pop.
    - Turning around eases through the motion instead of snapping.
    - Motion capture gets a light 1-2-1 temporal filter to remove capture jitter.
- Scene version 8.

## 2026-11-04: Black-and-white premium look, free movement, ropes, bars, wall corkscrew, crates (0.4)

- **Look:** every environment colour is now monochrome:
    - neutral grey concrete and a silver skyline (white windows and moon)
    - white lamplight, glow, dust, haze and exit sign
    - brighter white edge trims and pipe rim-lights
    - moonlight shafts through the tall window

    Fighters and their ink keep their colour, so they pop.
- **Controls** (GestureInput rewritten):
    - the left 40% of the screen is a floating run stick; flick up to jump
    - right side: tap to strike toward the tapped side of the hero, swipes for jump, dodge and duck/throw, two fingers for Rampage
    - keyboard: A/D run, J strike, Space jump, L dodge, F/S throw or duck, E rampage

    The HUD draws the stick.
- **Hero:**
    - running with speed set by the stick
    - a plain jump (new clip) with air control and air kicks
    - **ropes:** a pendulum you pump; your feet sweep enemies; let go into a flying kick
    - **bars:** giant circles (new pike clip); feet sweep enemies; timed dismount into a flying kick
    - **wall corkscrew:** run up the wall, then a backflip with a full twist
    - **crate kicks:** crates fly, bowl enemies over and smash
- **Props** (`EnvironmentBuilder.Props`):
    - 3 bars hung from the ceiling, end-on to the camera
    - 2 ropes (LineRenderer)
    - 3 crates in the fight lane; they reset each chapter
- Scene version 9.

## 2026-11-04: 0.4.1 cinematic opening

- `OpeningCinematic` (added at runtime by WaveDirector, so the scene doesn't need rebuilding):
    - a scripted three-shot opening timed in real seconds: establishing crane, skylight crash and slow-mo landing, push-in with the chapter card
    - opening letterbox bars: from full black to 92 px, then away at the hand-off
    - tap to skip; restarts get a short version
- CameraDirector: `Scripted(pos, look, weight, fov)` blends cutscene shots over the gameplay camera, so the hand-off back to gameplay is a smooth move, not a cut.
- HeroController: cinematic lock (`CineHold`, `CineDrop`, `CineLock`, `CineRelease`). Input is ignored and flushed on release.
- HUD: bars take the larger of the slow-mo bars and the opening's bars. Title, tagline, lower-third chapter card and skip hint. The gameplay HUD is hidden until the opening ends.
- The first wave's banner is now "FIGHT!".

## 2026-11-04: 0.4.2 classic controls back as default

- `GestureInput.scheme`: **Classic** (default) or **TwoThumb**. C toggles; the choice is saved in PlayerPrefs (`controls`).
- Classic is the 0.1–0.3 scheme:
    - tap a screen half = strike that way
    - swipe up = jump kick, sideways = dodge, down = throw
    - two fingers = Rampage
    - keys A/D strike, W jump, Q/E dodge, Space Rampage
- New in Classic: a still press held for 0.22 s (or holding A/D) runs that way, so ropes, bars and walls are still reachable.
- HUD: the movement stick is drawn only in two-thumb mode; the hint line shows the active scheme.

## 2026-11-04: 0.4.3 real sound

- Replaced the synthesised blips with a bank of 143 recorded takes in 48 categories (6.3 MB of Ogg Vorbis). Sources:
    - Oculus Audio Pack 01 (CC BY 4.0, via facebookincubator/meta-open-sound)
    - SFX Kit (CC0, wyzowl/sfx-kit)
- `tools/audio/build_audio.py` builds the bank:
    - trims leading silence (hits play on the frame they land)
    - folds to mono and peak-normalises
    - layers sounds: punch + body thump, finisher + bone crack + sub boom, sword + flesh, pipe + metal
- `Sound` mixer:
    - creates itself and survives restarts
    - 24 voices; takes never repeat back to back
    - pitch and level variation, per-sound gaps, stereo pan by screen position
    - slow-mo treatment: pitch bend (on sounds already playing too), a low-pass on everything including the ambience, a reverse whoosh in and a breath out
    - ambience: room tone and city rain; a drone during the boss
- Sound by event:
    - hits by weapon and limb
    - voices for hurt, death and effort; the brute's roar and laugh
    - doors and the ceiling hatch on spawns
    - footsteps synced to run speed, and landings
    - gunshot: crack + body + tail, and a delayed shell casing
    - crates, glass, wall splats, pickups, knife catch
    - rank up, wave clear, floor clear and defeat stingers
    - cues for the opening cinematic
- `AudioImport` postprocessor: one-shots are Vorbis, decompressed on load, mono; loops stream.


## 2026-11-04: renamed to Stick Wick

- The title card, the app name on the phone, the Unity menu (**Stick Wick → …**), the APK file (`StickWick.apk`) and the Android package id (`com.stickwick.game`) all use the new name.
- The code namespace stays `ProjectInk` (internal only).

## 2026-11-04: 0.5 the sword, rebuilt

- **Look:**
    - `SwordFx` replaces the box blade with a mesh katana: a curved, tapered diamond-section blade with a white cutting edge, a round guard, a gold collar and a banded grip.
    - The thin trail is replaced by a solid swept ribbon from mid-blade to tip, Catmull-Rom smoothed, bright at the tip and fading inwards. It lingers in slow motion.
- **Hit effects:**
    - `StreakFx` draws the white slice line across the body along the blade's path, with a glow echo, plus steel sparks. Clashes with a winding-up swordsman throw a big spark spray with a "CLASH!" sound.
    - Ink sprays the way the blade travelled.
- **Speed:**
    - Every sword clip is re-keyed shorter: the hit lands 3–5 frames in (was 4–6), and the follow-through is held.
    - Sword clips play at 1.2× with tighter crossfades.
    - The dash-in is 35% faster and leaves white afterimages (`Afterimage`, baked from the skinned mesh).
- **New moves:**
    - **Rising cut** (`sword_rise`), 4th hit of the combo: launches enemies into the air.
    - **Iai draw-cut** (`sword_iai`): the hero blurs through everyone in line in a trail of ghosts. Time nearly stops (×0.1) and the camera closes in. The hero holds the follow-through; 0.38 s later the cuts land on every victim at once. Then the blade clicks home.
    - The iai triggers on a counter, on 2+ enemies in a line, or as the kill finisher.
- **Slow motion, kept rare:** the iai, cutting two or more at once, and heavy killing blows. Never more often than every 2.5 s.
- `SceneVersion` → 10 (the move set must pick up the two new clips).

## 2026-11-04: 0.5.1 punch and kick combos

- Taps split by height (`GestureInput.kickLine` = 45% of the screen): **high = punch**, **low = kick**. The side still picks the direction.
    - Keys: A/D punch, Z/X kick (classic); J punch, K kick (two-thumb).
    - HUD: faint PUNCH / KICK guides at the screen edges.
- **Punch string:** jab → cross → jab → **hook** → **uppercut** (launches). After a full string, the next tap grabs and throws.
- **Kick string:** front kick → roundhouse → knee → spinning kick (knockdown). Kicks work with any weapon in hand, gun included.
- Each string continues while taps keep coming and resets after a 0.9 s pause; switching limbs starts the other string.
- A killing blow always becomes the string's finisher.
- When a finisher lands: "PUNCH COMBO!" / "KICK COMBO!". If it kills, there's a short slow-mo (shares the 2.5 s slow-mo budget).
- Jab, cross and hook play at 1.15× with tighter blends, for fast chains.
- New hand-keyed clips `hook` and `uppercut`. `SceneVersion` → 11.


## 2026-11-04: 0.5.2 premium HUD, no more text marks

- **Hero:** the white "v" over the head is gone. `HeroSpot` puts a soft pool of light on the floor under him, like a following spotlight: it breathes gently, brightens when enemies crowd in, shrinks while he's airborne and fades when he dies.
- **Incoming enemies:** the text arrows (<, >, v, o) are gone. A soft red glow breathes on the edge they'll come through (left, right, upper left, top, bottom).
- **Style rank:**
    - hidden at D
    - from C up: a white letter with a soft glow, its word in spaced capitals (CLEAN, BRUTAL, ARTFUL, SAVAGE, SUPREME, STICK WICK) and a hairline progress bar
    - a new rank scales in
- **Type:** all HUD text is white with a soft drop shadow; the dark text was unreadable on the noir building.
    - hairline health bar (red pulse when low) and Flow line
    - letter-spaced weapon label, banners and style callouts
    - combo count shown as a big number with "H I T S"
- **Results:** a black panel with hairline rules, the best grade and its word, and a pulsing "tap to fight again".
- **PUNCH / KICK guides:** only during the first wave of the first floor; they fade out after 10 s.

## 2026-11-04: 0.5.3 everyone in frame; upper-floor enemies with a plan

- **Camera** (`CameraDirector.Frame`):
    - Builds the smallest shot holding the hero, always, plus every living enemy on both floors, nearest first, with margins for heads, feet and the HUD.
    - Slides to keep the side walls at the frame edge, then pulls back if that would cut anyone off.
    - `maxDistance` raised to 22, enough for the whole hall on a 19.5:9 phone.
    - Checked numerically on five layouts (both corners, both floors, a full-room spread, a close fight): everyone fits.
    - Anyone still out of shot gets a small red glow on that screen edge at their height.
- **Enemies track the hero's floor, not his height:** `HeroController.Floor` changes only when he lands. Jumps, ropes and bars no longer send everyone running for the stairs and flipping back down.
- **Upper floor, hero below** (replaces the "run off the edge and flip" loop):
    - **Shooters and knife throwers** take a spot by the rail and fire down at him.
    - **Fighters** queue along the rail, taunting, and take turns (attack tokens) to **pounce**: a red-flashing crouch at the edge (counterable), then a diving kick that lands beside him. It hits only if he's still there.
    - The rest, and anyone when the hero is under the upper floor or far away, **walk down the stairs**.

## 2026-11-04: 0.5.4 type

- Three open-licence faces in `Assets/Resources/Fonts/` (licences in `FONT_LICENSES.txt`):
    - **Bebas Neue** (OFL): tall condensed capitals, the film-poster face. Used for the title, banners, chapter card, score, rank letter, hit counter and results grade.
    - **Barlow Condensed SemiBold** (OFL): small HUD text, tagline, labels, hints.
    - **Permanent Marker** (Apache 2.0): ink-brush shouts for the style callouts (DOUBLE CUT!, KICK COMBO!, IAI!), matching the ink theme.
- Sizes retuned for the new faces; the chapter card is re-laid out so its two lines no longer overlap.
- Mock-ups: `docs/previews/hud_fonts.png`, `docs/previews/title_fonts.png`.

## 2026-11-04: 0.5.5 classic controls locked in

- Removed the C-key scheme toggle. It sat next to the new Z/X kick keys, so a stray press switched to the two-thumb stick and saved that choice.
- The game now always starts in classic controls and deletes any saved `controls` preference.

## 2026-11-04: 0.6 the hall, redesigned for movement

Feedback (video): enemies couldn't reach the upper floor (they jammed at the stair top and the ledge), and moving up and down was a struggle. The old layout had the upper floor reachable only by a stair lane behind the fight (enemies only) or a ledge climb.

New layout: **one continuous walking surface**. Every x has exactly one floor height, so going up or down is just running left or right, for the player and the AI alike.
- `ground (x -13..-7) | stairs up (-7..-3) | raised deck 2.6 m (-3..3) on a solid base | stairs down (3..7) | ground (7..13)`.
- Stairs are smooth ramp colliders under visible steps, with white nosings and handrails along the back.
- Ramp endpoints verified numerically: they meet the deck edge exactly and run under the ground.
- Doors:
    - side doors at both ends
    - the back door moved to the right ground (x 11)
    - a new **deck doorway** at the back of the deck; `UpperDoor` spawns step out of it like the back door
- Props:
    - bars over each ground area and over the deck
    - **ropes over each flight of stairs**, to swing between the ground and the deck
    - crates on both grounds and on the deck
- Removed: the upper floor slab, the stair lane, the ledge climb triggers (jump/strike near the old ledge), the drop-through dive (it could sink a fighter into the deck's base), the old low lamps, pipes and balusters.
- Enemy brain: always "same level", just walk to the hero. Gunners fire up and down the stairs.
- The hero starts at x 9. `SceneVersion` → 12, so the scene rebuilds on pull.
- Layout diagram: `docs/previews/hall_layout.png`.

## 2026-11-04: 0.6.1 nobody on the roof

- The floor probe started above high-flying fighters and found the roof slab's top, so a big launch (a rope or bar dismount, the wall corkscrew) or a ceiling spawn could leave someone standing on the roof with no way down.
- `Fighter.GroundY` now never starts above y 6.5 (under the roof), and airborne fighters bump their heads at feet height 5.2.
- The roof has no collider. `SceneVersion` → 13.
- Anyone already up there falls back into the hall.

## 2026-11-04: 0.7 the tower

The hall still felt basic. The new main building is **the tower**, a three-level cut-away high-rise lobby built around movement. The single-path hall is kept as a backup: branch `backup/classic-hall`, plus the menu **Stick Wick → Build Classic Hall (backup)**, which builds `Assets/Scenes/ClassicHall.unity`.

**Layout** (`TowerPlan`, shared by the builder and the AI, so they always agree):
- Level 01: the lobby (ground).
- Level 02: two mezzanines (x ≤ −4 and x ≥ 3, y 3.0), with an open atrium between them.
- Level 03: a steel catwalk (x −7.5..7.5, y 6.0) across the atrium, with a **glass panel** in the middle. Roof at 9.4.
- Ledges, marked with hazard stripes: the inner edge of each mezzanine and each end of the catwalk.

**Movement:**
- **Climb:** swipe up near a striped ledge. The hero runs to it, jumps, hangs by the hands and pulls up.
- **Drop:** swipe down on a mezzanine or the catwalk to drop through it.
- **Fall:** walk or get knocked off an edge. Falls of more than 2.3 m finish enemies (FLOOR DROP).
- **Ropes:** hang from the catwalk truss into the atrium, to swing from one mezzanine to the other.
- **Bars:** under and over each mezzanine, and high over the catwalk.
- **Glass:** anyone landing hard on it (thrown, knocked down from above, the Brute, a long fall) smashes through, 6 m to the lobby ("THROUGH THE GLASS!"). It is repaired each floor.
- **Flying kicks** leap up a level at enemies above, and dive through the floor at enemies below.
- The opening cinematic drops the hero from the roof **through the glass catwalk** into the lobby.

**Physics:**
- One-way platforms: an airborne fighter only lands on surfaces below where their feet were, so you jump up through floors and land on them from above.
- Ledges are per fighter (any ledge, either direction).
- The roof height comes from `LevelLayout`.

**Enemy AI** (`LevelNav`): breadth-first route-finding over platforms (walk, climb a ledge, drop through), tested on 10 cases including the broken-glass detour.
- Fighters with an attack token **pounce** off a level onto the hero below.
- Shooters and throwers fire across levels.

**Look:**
- concrete back wall with lobby clerestories and a **tall atrium window** with mullions onto the city skyline
- **lit offices behind venetian blinds** on the mezzanines, with back doors and corridors
- a **skylight band** and a **giant ventilation fan** turning in the top wall (it slows in slow motion)
- **searchlights sweeping** through the skylight, moonlight shafts
- I-beam columns, a steel truss under the catwalk with hangers, slabs with bright lips and dark beams, handrails
- big stencilled level numbers 01/02/03, pendant lamps, haze on every level, drifting dust

**HUD:** incoming-enemy glows now sit around the actual doorway when it's in shot, or on the nearest screen edge.

`SceneVersion` → 14. Diagram: `docs/previews/tower_layout.png`.

## 2026-11-04: 0.7.1 the hero never leaves the shot

- `CameraDirector.KeepHeroInShot`: after every camera move (follow, boss close-up, kill-cam orbit, shake excluded), the hero's feet and head are measured on screen.
    - If either is outside a safe frame (14% from the sides, clear of the HUD at the top), the camera slides in its own right/up axes to bring him back.
    - If he is too tall for the frame, or behind the camera, it backs away instead.
    - Simulated on six cases (far side, high on the catwalk, mid-orbit, behind the camera, very close, below the frame): all end in frame.
- The boss close-up and the last-kill orbit now frame the subject **and** the hero together (centred between them, pulled back by their separation) whenever he is within ~8 m.
- The opening cinematic is exempt: it frames the hero itself.

## 2026-11-04: 0.7.2 fighters always readable

Feedback: the hero and enemies were hard to see in the tower. The cause was contrast and scale, not framing:
- the black hero stood in front of the tower's dark atrium window and skylight
- wide shots of the tall building made everyone small
- a heavy vignette darkened the screen edges

Fixes:
- **Outline on every fighter** (`InkOutline` + `Resources/Shaders/InkOutline.shader`): an inverted-hull rim, inflated along averaged normals, sharing the body's bones.
    - Near-white for the hero (3.4 cm), light grey for enemies (2.6 cm).
    - Its own colour property, so hit tints don't touch it.
    - Built at runtime in Awake, so the opening cinematic hides it with the body. The model is now imported read/write for this.
    - Before/after render of the real model: `docs/previews/outline_before_after.png`.
- **The atrium window is backlit:** pale moonlit fog with the city in light grey and a soft moon, instead of black glass.
- The **skylight band** was raised above head height on the catwalk.
- **Door corridors** are lit (0.62).
- **Camera** `maxDistance` 22 → 17: fighters stay big; anyone outside the shot gets the red edge marker.
- **Vignette** softened (starts further out, 105 alpha at the corners instead of 170).
- `SceneVersion` → 15 (re-imports the model, rebuilds the tower).

## 2026-11-04: 0.7.3 everyone in shot, always

Feedback: the hero and enemies still left the screen; the camera should zoom out more and show everyone. (The 0.7.2 cap of 17 m traded visibility for size, the wrong way round.)

- `Frame` now includes the hero and **every living enemy, with no exclusions**. It sizes the shot to the safe part of the screen (sides ±0.84; top 0.70 below the HUD; bottom −0.86) and aims slightly above the group so the HUD never covers heads.
- `maxDistance` is 30 (the whole tower fits on any aspect ratio). `minDistance` rises to 10.5 for a slightly wider standard shot.
- New last-word pass `KeepEveryoneInShot`: after every camera move (follow, close-ups, orbits), if any fighter's feet or head would fall outside the safe frame, the camera pulls straight back along its view until they're all inside. It pulls back instantly and eases in gently.
- Zooms out fast (0.16 s) and in slowly (0.5 s); the follow is a little quicker (0.14 s).
- Simulated six tower fights on 19.5:9, 16:9 and a 1.5 Game view: everyone visible in all 18. The hero is ~237 px tall on 1080p in close fights and ~80–100 px in full-tower spreads.

## 2026-11-04: 0.7.4 a calmer camera that stays in the building

Feedback: zoomed out, enemies were too small; the camera showed past the building; transitions were rough.

- **The building is the frame.** The shot never shows past the side walls. At most it shows a strip of floor below and roof above, and it can pull back at most to the full building, wall to wall. That caps fighter size at ≈135–155 px tall on a 1080p phone (≈240 px in close fights), against ≈80 px before.
- **Who's framed:** the hero always (he's clamped inside the safe area), then enemies nearest first, with other levels counting 1.8× further, while they fit within that limit. Simulated six tower fights on a 19.5:9 phone: everyone in shot in four; one or two left out only in extreme spreads (opposite lobby corners while the hero is on the catwalk).
- **Off-screen enemies** get an arrow in their own colour with a white rim and a soft glow. It slides along the screen edge pointing at them (it replaces the red edge glow).
- **Transitions:**
    - zoom hysteresis (the target only changes when the spread grows more than 0.4 m or shrinks more than 1.2 m), so no breathing
    - smoother follow (0.22 s); zoom out 0.45 s, in 0.9 s, with speed caps
    - the instant pull-back pass is removed; the hero slide is only an emergency net at the screen edge
- **Close-ups** (the boss entrance, the iai) now ease in over 0.35 s as well as out.
- **Kill-cam orbits** are clamped to ±38°: big swings showed the cut-away building's open side.

## 2026-11-04: 0.7.5 outline removed

- Removed the fighter outline at the user's request: `InkOutline`, its shader, the read/write model import and the preview image.
- The other readability fixes stay: the backlit atrium window, the skylight above head height, lit door corridors and the softer vignette.
- `SceneVersion` → 16, so the scene rebuilds without it.

## 2026-11-04: 0.7.6 stairs on the right side of the tower

Feedback: instead of climbing on both sides, use steps on one side.
- **Left side:** climbing, as before (lobby → left mezzanine edge, left mezzanine → catwalk end).
- **Right side:** two flights of open steel stairs.
    - A grand flight from the lobby (x 1.5) up to the right mezzanine's inner edge (x 4.5, y 3). It rises in front of the backlit atrium window; the mezzanine's inner edge moved from 3.0 to 4.5 to meet it.
    - A flight from the right mezzanine (x 11.5) up to the catwalk's right end (x 7.5, y 6).
    - Each flight is a thin one-way slope collider with open treads, white nosings, two stringers, a handrail and posts.
- **Walking under stairs:** while walking, fighters now step up at most 0.35 m (in the tower), so they pass under the stairs and slabs instead of being lifted onto them. Walking right in the left lobby takes you up the grand stairs; from under them you can walk out to the left.
- **Route-finding:** new `Stairs` steps. Enemies walk to the foot (or head) of a flight and keep going until they're off it. The lobby is split in two for routing, with a walk-under link. Ten routes checked.
- The right mezzanine door moved to x 5.4–7.0, the right office window to x 8.4–11.8 (behind the upper flight), and the crate to x 12.4.
- `SceneVersion` → 17. Diagram updated: `docs/previews/tower_layout.png`.

## 2026-11-04: 0.7.7 trapezes

- New prop **trapeze**: a steel rod (bright top edge, grip tape) hung from a roof fixing by two thin threads. It swings rigidly like a swing seat; the threads stay parallel and the rod tilts with the swing.
- It uses the rope's pendulum: jump to grab the rod, hold a direction to pump, feet sweep enemies ("TRAPEZE KICK!"), any tap or swipe lets go into a flying kick. Grabbing makes a light metal clink and shows "TRAPEZE!".
- Swings now have their own angle limits (`minAngle`/`maxAngle`), set at build time so the body never passes the walls. Hitting a limit bounces gently.
- In the tower:
    - a long trapeze from the roof over the **left mezzanine** (x −10.4, rod 2.1 m above the floor; replaces the bar there; swings −28°…+80°)
    - a short one over the **catwalk** (x 4.6, rod 1.35 m above the grating)
- `SceneVersion` → 18.

## 2026-11-04: 0.7.8 crates where they matter

Feedback: keep the boxes in useful places. A kicked crate flies on until it hits someone or lands, so a crate kicked off an edge drops onto whoever is below. The six tower crates are now:
- **lobby, by the left door** (x −10.6) and **by the right door** (x 10.8): bowl them into enemies walking in
- **left mezzanine, by its door** (x −8.0) and **right mezzanine, by its door** (x 8.4): into enemies stepping out
- **left mezzanine, at the climbing edge** (x −4.9): kick it off onto climbers or the crowd below
- **catwalk, near its left end** (x −6.3): kick it off to drop 3 m onto the left mezzanine

The two corner crates that did nothing are gone. All positions were checked against the bars' giant circles, the trapeze's swing and the ledge climb landings.

Walking fighters can **step up onto crates** again in the tower (a crate-only step-up on top of the 0.35 m stair step), so they stand on them instead of walking through them. `SceneVersion` → 19.

## 2026-11-04: 0.7.9 victory cinematic

Clearing a floor (the fifth wave, after the Brute) now plays `VictoryCinematic` (real-time, ~6 s):
1. The final blow's slow-motion kill-cam plays out while letterbox bars slide in; the gameplay HUD steps aside.
2. **Hero shot:** once he's on his feet, the hero is locked and gives his beckoning taunt. A low, close camera looks up at him and arcs ~30° round him, rising slightly (2.6 s), from the side with more room in the building.
3. **Title card:** FLOOR n CLEAR in Bebas Neue with a hairline, landing with a white flash, a small shake and a cinematic hit. Beneath it: style grade, score and kills. The victory sting is timed to the shot.
4. **Crane:** the camera rises and pulls back over the floor (1.5 s).
5. The bars slide away, the camera blends back to gameplay (1 s), control returns and the next chapter starts. The director waits for it, with a 12 s safety timeout.

## 2026-11-04: 0.8 head scissors takedown

A new signature move, chosen by situation (never on every hit):
- **Choreography** (scripted like the giant swing, 0.88 s of game time):
    1. the hero leaps onto the enemy's shoulders, legs locked round his head
    2. a beat leaning back
    3. the whip: he throws himself into a back-flip, rolling about the camera axis, while the enemy is dragged over in a forward somersault along an arc
    4. the slam, 2.1 m behind the start: 34 damage, knockdown, a bounce, bone crack, body fall, cinematic hit, ink splash, flash, hit-stop and shake. Anyone standing there is bowled over ("COLLATERAL!")
    5. the hero rolls out onto his feet
    - Over the top of the somersault: a short slow-mo and zoom, sharing the 2.5 s slow-mo budget.
    - "HEAD SCISSORS!" (+220 style).
- **When it happens** (all need: not the Brute, same level, close, solid floor 2.1 m behind, 4 s cooldown):
    - **counter** to a close wind-up: 60%
    - **another enemy right behind you**, who the victim is thrown onto: 45%
    - **end of the kick string**, in place of the spinning kick: 50%
    - **finishing blow** on an enemy with ≤ 34 HP: 30%
    - **from the air**, striking near an enemy at head height: 65%
- The hero is invulnerable during the move. If the victim vanishes mid-move, the hero drops him and recovers.
- Motion check: `docs/previews/head_scissors.png` (sampled from the real timings); both bodies stay above the floor.

## 2026-11-04: 0.9 the building's moves

Situational cinematic moves built on the level and its objects. Nothing new to learn: they're chosen when you strike, drop or run in the right place.
- **DEATH FROM ABOVE:** drop through a floor, run off an edge, strike at an enemy ≥ 1.8 m below, or strike in mid-air above one.
    - The hero hops into a spinning front-flip and falls on him, homing in. Slow-mo is ×0.25 for 0.8 s, with the camera framing both. The dive passes through any floors in between and lands on the target's.
    - The last part of the fall is a stamp, or a downward plunge with a sword or pipe.
    - Impact: 45 damage (55 with a blade) to him, 22 to anyone within 1.9 m, all knocked down. A dust shockwave rolls both ways, with a boom, cinematic hit, flash, hit-stop, shake and zoom punch, and the lamps swing. "DEATH FROM ABOVE!" (×n for several).
    - Diving onto the catwalk glass smashes straight through and carries on down.
- **HERO LANDING:** a fall of ≥ 3.2 m with nobody to land on: a crouched landing with dust, a thud and a shake; anyone right beside him is knocked off his feet.
- **OVER THE EDGE:** strike an enemy (not the Brute) within 1.8 m of a mezzanine or catwalk edge with a real drop (≥ 2.2 m) beyond. The hero grabs him and heaves him up and out into the drop in slow motion, with a scream, the camera watching him fall. FLOOR DROP finishes him.
- **HAND STOMP:** strike toward an enemy hanging from a ledge below you: a stamp on his hands, a bone crack, and he falls with a scream. Enemies now hang 0.45–0.9 s on climbs, so it's catchable.
- **SPRINGBOARD:** a crate 0.3–1.6 m ahead and an enemy 0.6–4.5 m beyond it: the hero runs up the crate, flips off it and goes straight into a flying kick.
- Strike decision order: hand stomp, over the edge, springboard, death from above, head scissors, then the normal strings.

## 2026-11-04: 1.0 the guide

Three layers, learning by doing.

**1. The Training Reel** (`TutorialDirector`). On the first launch, after the opening, eight lessons in the lobby against pale-grey **stunt doubles** (`Enemy.Passive`: they walk up and take hits but never attack).
- A **ghost finger** performs each gesture where it's made: taps ripple, holds fill a ring with a direction arrow, swipes leave a trail and an arrowhead, two fingers pair up.
- A lesson completes when the player does it for real (via `HeroController.Did` events): "NICE." with a chime, then the next.
- The lessons:
    1. TAP HIGH, punch ×3
    2. TAP LOW, kick ×2
    3. KEEP TAPPING, a full combo
    4. HOLD, run to the striped ledge (a pulsing "HERE" ring on the floor)
    5. SWIPE UP, climb
    6. SWIPE DOWN, drop through
    7. SWIPE SIDEWAYS, dodge
    8. TWO FINGERS, rampage (the Flow bar is filled for it, three doubles to wreck)
- Finale: "THE BUILDING IS YOUR WEAPON / look for the chalk marks". Then the stunt doubles vanish and FIGHT! starts wave 1 (the director holds the first wave until then).
- SKIP TRAINING at any time. Completion is saved (`tutorial_done`).

**2. Chalk marks** (`HintDirector`). Hand-chalked words (Permanent Marker) with drawn arrows appear in the world, by the thing, when it's useful:
- CLIMB by a reachable striped ledge
- GRAB under a rope, trapeze or bar
- TAP - KICK IT by a crate with an enemy beyond
- DIVE ON HIM when standing above an enemy
- DODGE over an enemy flashing red beside you
- TAKE IT by a weapon on the floor

At most two show at once, most urgent first. Each retires for good after the move has been done three times (saved).

**3. The ? button** (top centre, or **H**) **pauses** the game (`TimeController.Paused`) and opens the **MOVES** card: every gesture and what it does, plus a note on the moves that happen by themselves. Its buttons:
- **REPLAY TRAINING**: resets the tutorial and chalk marks, then restarts.
- **BACK TO THE FIGHT** (or Esc).

On-screen buttons own their touches (`GestureInput.Blocked`), so pressing them never throws a punch, and a paused game ignores fight input. The old one-line hint is hidden during training.

Mock-ups: `docs/previews/guide_mockups.png`.

## 2026-11-04: 1.0.1 pause

- A **pause button** (II) beside the ? at the top centre; on the keyboard, **P** or **Esc**.
- The **PAUSED** screen: floor, wave and score, then RESUME, MOVES (opens the help card; closing it returns here), SOUND ON/OFF (saved) and RESTART.
- The world stops (`TimeController.Paused`) and so does all sound (`AudioListener.pause`).
- On phones the game pauses by itself when the app loses focus (a call, a notification, the home button).
- Touches on the pause screen never reach the fight.

## 2026-11-04: 1.0.2 weapons in the guide

- The Training Reel has three new lessons after the combo (11 in all):
    - **TAKE HIS WEAPON**: a sword lands on the floor, marked HERE; walk over it.
    - **TAP TO SWING**: two swings.
    - **SWIPE DOWN, THROW IT**: at the stunt double.
- New chalk mark **THROW IT** (weapon in hand, an enemy 3–10 m away on your level). It retires after three throws. "TAKE IT" by dropped weapons was already there.
- **Fix:** on a mezzanine or the catwalk, swipe down used to always drop you through the floor, so you couldn't throw from up there. Now, with a weapon in hand and an enemy on your level, swipe down throws; otherwise it drops.
- The MOVES card wording is updated for both.

## 2026-11-04: 1.0.3 bigger text and buttons

- The whole interface is drawn larger than the 720-line design: **×1.35 on phones**, ×1.2 on desktop (`HudGUI.UiBoost`). Layouts now use the real height instead of a fixed 720, and letterbox bars keep their share of the screen.
- Buttons:
    - pause and ? are 62×48 (II icon 7×24, ? at 32 pt)
    - SKIP TRAINING is 230×48 at 21 pt
    - the pause screen is a 2×2 grid of 300×58 buttons at 24–28 pt
    - the MOVES card buttons are 270×52 at 21 pt
- Small text raised: weapon, floor/wave, hits, rank word, lesson header, chalk marks (27 pt), training lines (22 pt), punch/kick guides.
- The MOVES card is re-fitted to the shorter layout space (rows size to fit).
- Checked at 2340×1080 (19.5:9): HUD, pause screen and MOVES card all fit with no overlap (`docs/previews/ui_sizes_phone.png`).

## 2026-11-04: 1.1 Rampage, made special

**Knowing it's ready:**
- A big round **RAMPAGE button** in the upper left, under the Flow bar it belongs to: dark disc, white rim, blood-red title, two rings rippling out, a red glow. One tap triggers it; two fingers and Space still work. It sits clear of the hero (the camera keeps him mid-screen) and of the usual thumb area.
- The **Flow bar burns** red-white with "R A M P A G E   R E A D Y" beneath it.
- The moment it fills: a "RAMPAGE READY" call-out, a cinematic hit, and three low heartbeats.
- **On the hero:** white sparks rise off him, and his light pool brightens and pulses.

**Activation, a 1.1 s cinematic** (the hero is untouchable and holds still):
- time drops to ×0.04
- the screen flashes; ink explodes, red splash included; 20 white speed lines burst outward
- the camera pushes in low and close (fov 32 → 26)
- black bars snap in, and **RAMPAGE** slams onto the screen in blood-red brush letters (scale 2.2 → 1 with a shudder), a white swipe drawn under it
- reverse whoosh, massive cinematic hit, boom, a shout
- the hero crouches, then rises in an uppercut
- at 72%, a **shockwave**: everyone within 3.8 m is interrupted and thrown back (those within 2.2 m off their feet), with a dust ring, a flash, a heavy shake, a boom, and every lamp swinging
- then the camera hands back and the rampage runs (×0.4 time, 5 s)

**While it runs:** a red frame breathes at the screen's edge, and a big draining RAMPAGE bar sits at the top centre.

The training lesson is now "RAMPAGE: tap the RAMPAGE button", with the ghost finger on the button. The MOVES card is updated. Storyboard: `docs/previews/rampage_storyboard.png`.

## 2026-11-04: 1.1.1 Rampage as a rare power for when it matters

Feedback: the RAMPAGE prompt appeared too often and distracted. Redesigned:
- **Rare:** the bar fills about 1–2 times per floor (≈180 points over a first floor's ~30 enemies, against a 100-point bar):
    - hit +0.5, kill +2.5, special kill +4, environment kill +3.5, perfect dodge +4
    - **damage taken ×0.45** (it used to drain 25): pain feeds the rage, a comeback mechanic
- **Quiet when charged:** the bar turns solid red with a small "R A G E   C H A R G E D". No button, no sparks, no heartbeat, no call-out.
- **Appears in trouble** (`HeroController.InTrouble`): health ≤ 35%, three or more enemies within 3.2 m, or the Brute within 7 m. Then the round RAMPAGE button appears with one hit and one heartbeat, the sparks and the pulsing light pool return, and the bar pulses. The button lingers 3 s after the danger so it never flickers. Space and two fingers still work any time it's charged.
- **Bonuses for using it at the right moment:**
    - **SECOND WIND:** used at ≤ 35% health, it restores a third of max health.
    - **Surrounded:** a 5.2 m shockwave (was 3.8) that knocks everyone down for 12 damage.
- Training lesson and MOVES card text updated (the training lesson still always shows the button).

## 2026-11-04: The boss fight, shot like the end of a film

The Brute felt like a big enemy dropped into the middle of a wave. Now the last wave of every floor is his, and it plays as a duel with an entrance and a finale (`BossDirector`).

- **Arrival:** the wave opens with his men. Once half are down (or the room is nearly empty, or 18 s pass), the lights stutter, the floor shakes and he walks in through the ground-floor door nearer the hero.
- **His men flee:** they flinch and run for the exits, then vanish. This is not a kill. Hitting one on the way out scores **COWARD!** The fight is one on one.
- **Entrance cinematic** (tap to skip):
    - letterbox bars
    - a low tracking shot as he walks in, each step shaking the room
    - a hard cut to his face as he roars, and the name card slams in: THE BRUTE / HE OWNS THIS BUILDING
    - an over-the-shoulder two-shot as the hero beckons and he beckons back
    - FIGHT!
- **Boss health bar,** top centre: a white "damage taken" segment that drains after a beat, a phase mark at half, and ENRAGED pulsing in phase two.
- **Special moves,** all telegraphed in red:
    - **Bull charge:** he paws the floor, then thunders across. Dodge through him (MATADOR!) and he hits the wall and is **stunned**: stars round his head, 1.5× damage, light-hit armour gone. If he charges off a gallery he lands hard and is stunned too. He skids to a stop at the foot of a stair.
    - **Ground slam:** he crouches, leaps, and a red ring shows where he will land. The shockwave runs along the floor, so be in the air (JUMPED IT!). Afterwards he is slow to rise, which is your opening. He breaks the catwalk glass if he lands on it.
    - **Bear hug:** he uses the grab; tap to break it.
    - Super-armour while charging, slamming and stunned.
- **Phase two** at half health: a roar that blows the hero back, blood red, faster, more charges, double slams, and he powers through half of all counters.
- **No cheap kills:**
    - Rampage strikes take 12% instead of killing.
    - The gun-fu execution does 35.
    - Falling off a floor takes 12%.
- **Finale:** the killing blow is caught; he staggers at 1 HP in slow motion, and the scene takes both fighters:
    1. a three-hit flurry, each hit a hard cut: over the shoulder, reverse angle, profile
    2. an uppercut launch, shot from the floor looking up
    3. the hero leaps after him, in slow motion, with the camera circling them in the air
    4. a freeze-frame spinning kick, or a leaping cut if he has a blade
    5. driven into the floor: a shockwave ring, his colour across the floor, the lamps swinging
    6. the hero lands crouched beside him and rises, under the card BRUTE DEFEATED / FLOOR n IS YOURS
    7. a hard cut into the floor-clear victory
  The sequence keeps both fighters on their platform and under the floor above. It uses the hero's weapon: fists, sword or pipe.
- Brute health 220 → 300 (×floor scale), size 1.35 → 1.45.
- Verified:
    - Compiles (input system and legacy).
    - Finale framing checked numerically: both fighters stay in every shot, apart from the intended close-up crops.
    - HUD cards mocked at screen size: `docs/previews/boss_cards.png`.
- Not playtested in Unity yet. Timings to tune on device:
    - charge speed
    - slam radius
    - the arrival threshold

## 2026-11-04: A cinematic title sequence

The STICK WICK title used to fade in over the crane shot. It is now its own beat on black, about 3.4 s long, drawn by `HudGUI.Logo` and cued by `OpeningCinematic`:
1. **0.2 s:** a blade's glint, a hairline drawn across the middle of the black.
2. **0.58 s:** a slash of light. A dry-brush red ink stroke is painted left to right. The stroke is a procedural texture: ragged edges and bristle streaks that run out of ink.
3. **0.72 s:** STICK slams in letter by letter, each letter dropping from 2.4× with a motion trail. A white flash, a red chromatic split that settles, and an impact shake.
4. **1.02 s:** WICK lands the same way, a beat later.
5. Ash drifts up behind the title. A light sweep passes across the letters (1.45 s). The title leans in slowly.
6. **1.7 s:** the tagline lands in three beats: ONE MAN. / ONE BUILDING. / NO WAY DOWN.
7. **3.0 s:** a sword cut flashes along the same middle line. The title is sliced in two and the halves slide apart and fade. The black splits open from that line into the letterbox, onto the crane shot over the building.
- Sound design on every beat: glint whoosh, sword swing, a massive hit on STICK, a hit on WICK, three soft hits for the tagline, and sword swing plus hit for the cut.
- The establishing shot is now 6.0 s, so the crane still plays after the title. Skip still works. Restarts play the short opening without the title.
- Storyboard: `docs/previews/title_sequence.png`.

## 2026-11-04: A cinematic floor-clear victory

The victory was one camera arc with a text fade. `VictoryCinematic` is now an edited sequence of about 8 s, played after the kill-cam or the boss finale:
1. **The walk.** The victory sting starts. The hero turns his back on the bodies and walks away at a slow, heavy stride (the run cycle slowed right down), easing to a stop. The camera stays low in front of him, dollying back at his pace and pulling away from walls if it has to. He walks towards the side of his floor with more room. In the classic hall, whose floor is not flat, he does not walk.
2. **Hard cut to the hero shot.** He turns and beckons as the low camera arcs round him.
3. **The card,** drawn by `HudGUI.VictoryCards` and timed from `CardT`:
    - FLOOR n, then CLEAR slamming in letter by letter over the red ink stroke, with the same trail, red split and shake as the title
    - **the tally** along the bottom: kills, score and time count up one after another, with a thud as each lands and ticks while it counts (this floor's kills and time)
    - the style grade **stamped** in brush lettering on a red ink splat, landing big and tilted with a heavy thud and a shake
    - **NEW HIGH SCORE** in a red tag, if it is one
4. **The crane** up and back over the floor while the card fades.
5. The bars slide away. Tap to skip once the card is up.
- The floor-clear sting moved from a fixed delay to the start of the walk.
- The boss finale now hands the camera over when the walk starts.
- The floor-clear timeout went from 12 s to 16 s.
- Storyboard of the card: `docs/previews/victory_card.png`.

## 2026-11-04: No controls line along the bottom

The one-line controls cheat-sheet at the bottom of the screen during the start of floor 1 has been removed. It repeated the training reel and the ? card.

## 2026-11-04: HINTS option (AUTO / ALWAYS)

The pause menu has a third row: **HINTS AUTO / HINTS ALWAYS** (saved).
- **AUTO** (the default) is the existing behaviour: each chalk mark retires once its move has been done three times.
- **ALWAYS** shows every chalk mark whenever it applies and never retires them.

Switching back to AUTO resumes the counts where they were. Set in `HintDirector.AlwaysShow`, which uses the PlayerPrefs key `hints_always`. The pause buttons shrink a little on short screens so all three rows fit.

## 2026-11-04: Chapter card rule

The rule under CHAPTER n on the opening's lower third was a 50 px dash, which read as cut off. It now spans the wider of CHAPTER n and the chapter name, and draws out from the left as the card fades in. It is led by a short red stroke in the same ink red as the title and victory cards.

## 2026-11-04: Training reel fixes and SKIP THIS MOVE

Reported: after three stunt doubles died, the training gave no way forward. Each lesson was reviewed against the events it waits for.

**Why it stalled**
- Doubles were spawned only when a lesson started. Once one died mid-lesson (sword cuts, a thrown sword, wall splats, falls, throws, rampage hits), a punch, kick, combo or swing lesson had nobody left to land a hit on.
- A double launched across the room or off a floor stayed there.
- The throw lesson needs a weapon in hand. If the sword had been used up or thrown during the swing lesson, a swipe down just ducked.
- The pickup lesson waited forever if the hero already held a weapon.
- The run, climb and drop lessons could never finish in the classic hall, which has no ledges.

**Fixes**
- **Stunt doubles cannot die.** Every damage path (hits, kills, executions, wall splats, falls) stops at 1 health. They go down and get up again. Their "kills" are not counted, so there is no kill-cam and no WAVE CLEAR.
- **Every lesson starts clean.** The doubles are put back on fresh marks on the hero's own floor (never past its ends), on their feet and healed, with a puff:
    - one double in front for punch, kick, combo, the pickup/swing pair and dodge
    - one double 5 m away for the throw
    - three doubles round him for rampage
    - none for run, climb and drop
- **Doubles are tended during a lesson.** One more than 8 m away, on another floor, or lying down too long is put back on his mark. A missing one is respawned.
- **Throw lesson:** if he has nothing to throw, he is handed a sword.
- **Pickup lesson:** skipped if he is already armed. The sword is placed on his own floor.
- **Climb lesson:** now also shows the marker at the ledge.
- **Classic hall:** the run, climb and drop lessons are skipped.
- **SKIP THIS MOVE** button under SKIP TRAINING skips just the current lesson. If a lesson runs past 20 s, its outline pulses.

## 2026-11-04: Training: taps on the right side, skip buttons at the top

- **Bug:** in the first lesson the stunt double stood on the hero's left, but the ghost finger showed a tap on the upper right. In the classic scheme the screen half picks the direction, so the hero struck the empty air.
    - The ghost finger now taps on the side the nearest double is on (classic: that half of the screen; stick scheme: just beside the hero, clear of the stick zone).
    - Doubles are placed to the hero's right when there is room.
    - The hero turns to face the double at the start of each lesson.
    - The lesson lines now say "on the side of the screen he is on".
- **SKIP THIS MOVE** and **SKIP TRAINING** moved from the right edge, where they covered the tap zone, to the top middle under the pause and ? buttons.

## 2026-11-04: No chalk marks during training

Chalk-mark hints are hidden while the training reel runs (and while it is waiting to start), even with HINTS set to ALWAYS. The reel teaches one move at a time, and hints for other moves on top of it were confusing. They come back when the fight starts.

## 2026-11-05: Fewer at once, and pick your fight

Reported: fights felt overwhelming with many enemies arriving together, and there was no way to go after a chosen enemy (the armed one first, say).

**Never more than five on screen**
- A wave is now a queue at the doors. Only as many get their door warning as there are free places (`ActiveCap`); the rest wait outside.
    - Floor 1 starts at 3 (wave 1), then 4, then 5.
    - Later floors: 5.
- If the room drops below 3, the next man comes straight in.
- Arrivals are at least 0.45 s apart. Runners and stunt doubles do not count.
- At most 2 attack at once (`AttackTokens.Max` 3 → 2).
- Simulated (`spawn_sim.py`): never above the cap, about 3–4 on screen on average, waves of 14–34 s.

**Target lock**
- **Tap (or click) an enemy** to make him the target (`HeroController.Locked`). Red corner brackets go round him, with his health bar above.
- Every strike or kick on his side goes to him (`PickTarget` prefers him within reach). Tapping the other side still fights there.
- **T** on the keyboard cycles targets, the most dangerous first (`Enemy.Threat`: gun > sword > pipe > knives > fists).
- The lock clears when he dies, runs or is far away.

**The duel**
- While you have a target, he may always come at you, but only one other may cut in (`AttackTokens`).
- The other melee enemies circle 1.7 m wider and wait their turn. Ranged enemies keep their distance as before.
- The fight plays as one-on-one with interruptions, like a film fight.

**Reading the threats**
- A small drawn weapon icon sits over every armed enemy: sword, pistol, knives or pipe. It turns red while he winds up.
- New chalk hint: **TAP HIM: TARGET** over the most dangerous enemy while nobody is targeted. It retires after 3 locks.
- The help card has a new row: TAP AN ENEMY.
- New training lesson after the combo lesson: **TAP HIM**. There are two stunt doubles; the ghost finger taps the one behind you.

## 2026-11-05: The hero's look: steel shades and a red scarf

The hero was a plain black stickman, the same ink as the building's shadows, and could blend into the fight. He now has a signature silhouette that reads at any size:
- **Mirrored steel shades** (`FighterFactory.BuildShades`) replace his cartoon eyes. He is the only one without eyes, which reads as cool rather than cute.
    - a flat, wide steel-silver lens on each side of the face (whichever way he faces, one is towards the camera)
    - a white glint on each lens
    - a thin temple arm back to the ear and a bridge across the front
- **An ink-red scarf:** the wrap and knot are built at the neck, and two tails are simulated as light cloth at runtime (`HeroScarf`, a verlet chain drawn as camera-facing ribbons just behind the body).
    - They hang and sway when he stands, stream out behind him when he runs, whip round on a dodge and lift in a fall, so his direction of travel always reads.
    - They float in slow motion (scaled time), reset on cuts and teleports, and never pass through the floor.
    - They are hidden while the opening holds him out of sight.
    - It is the same ink red as the title, the victory card and the chapter rule. He is the only fighter with a single bright accent, so he is found at a glance among the coloured enemies.
- **A glint runs across his shades** whenever he beckons (taunt): in the opening, in the victory hero shot, and before the boss.
- Scene version 19 → 20 (the scene rebuilds on open).
- Preview: `docs/previews/hero_look.png`, made by `tools/blender/preview_hero_look.py` with the same geometry as the game.

## 2026-11-05: Scene build fix after a clean checkout

Reported: after switching to `story-mode` with "discard local changes", the game would not run. The scene was "Untitled", holding only an empty Building and SpawnPoints, and the camera showed "No cameras rendering".
- **Cause:** discarding also removed the untracked generated files (`Assets/Generated/…`, `Assets/Scenes/Prototype.unity`). The tower writes its textures to `Assets/Generated/Textures` but never created that folder; it only existed because an older classic-hall build had made it. The automatic rebuild threw at the first texture and stopped.
- **Fix:**
    - `SaveTex` creates its folder itself.
    - The scene build creates `Assets/Generated`, its `Textures` folder and `Assets/Scenes` up front, and refreshes the asset database.
    - A failed texture import gives a clear error instead of a null reference.
- `HeroScarf.Reset(Vector3)` renamed to `ResetChain`, so it is not confused with Unity's `Reset()` message.
- Also: `FirstOpenSetup` treated a missing scene as up to date once it had run in an editor session, so after the failed attempt it never retried. A missing scene or version file now always triggers a rebuild.
- **Stick Wick → Build Prototype Scene** pressed during Play mode threw "This cannot be used during play mode". It now stops Play mode first and builds as soon as the editor is back in edit mode.

## 2026-11-05: Hero look reverted

The steel shades and red scarf were not liked and are removed. The hero is back to the plain black stickman with his eyes. Scene version 21, so the scene rebuilds without the accessories. The build fixes from the same day stay.

## 2026-11-06: Story mode, the prologue (the warehouse awakening)

The story begins. He wakes in a warehouse with no memory; across five chapters he recovers one memory each. The tower stays as **Fight Mode**.

- **Main menu** (`MainMenu`, scene `Menu`): STICK WICK over a stormy night. The choices are **STORY MODE** (the prologue) and **FIGHT MODE** (the tower, unchanged). The pause menu has **MAIN MENU**.
- **The set** (`StoryBuilder`, scene `Story_Warehouse`).
    - **Inside:** a 28 m corrugated-iron shed, cut away to the camera.
        - Roof and walls: a cracked roof with a seam of storm light over the spot where he lies; girders, two long beams, columns, hanging chains with hooks.
        - Props: a dead press and lathe, a bench, a scrap pile, barrels.
        - Floor: puddles, and long fake shadows.
        - The way out: a rusted roll-up shutter with moonlight spilling under it.
    - **Outside**, seen only in the opening wide shot: a labyrinth of stacked containers in five dark colours, piles of crushed cars, sodium lamps with pools of light, neon puddles. Far off, a city in two skyline layers under an amber and purple haze.
    - Props are visual only (no colliders).
- **The intro** (`StoryIntro`): seven shots, then the play hand-off, as written in `docs/story/prologue.md`.
    - The revised script fixes three things for a stickman:
        - the reflection shot is now his view down into the puddle on hands and knees
        - the scarred knuckles become fists and a knuckle crack
        - a location card, the thugs' line and the first memory flash ("YOU'VE DONE THIS BEFORE.") are added
    - The walk to the door is played. The breach has crossing shadows, two latch clanks, the shutter flying up and slow motion, then three brawlers and the fight.
    - It ends with the memory flash and a PROLOGUE COMPLETE card (PLAY AGAIN / MAIN MENU).
    - SKIP jumps to the walk. A defeat retries at the door.
    - Lightning means two white frames and a blue afterglow, the roof crack flaring, and phone vibration on mobile.
- **New lens effects** (`StoryCameraFX`), with no custom shaders: a downsample blur for waking eyes and slice glitches for the fractured memory. Also a Dutch-angle roll for scripted shots (`CameraDirector.ScriptRoll`).
- **New animations** in the Blender pipeline: `lie`, `allfours`, `rise`, `idle_loose`, `look_hands`, `touch_temple`, `walk`. `Stickman.fbx` and the clip data were re-exported; the 48 existing clips are unchanged.
- **New sounds**, synthesised by `tools/audio/make_story_sfx.py`: thunder, drip, splat, tinnitus, heartbeat, static, reversed whispers, a cello drone, latch, water footsteps, breath, wind. There are also storm ambience controls (`Sound.Ambience`): the storm is loud outside and muffled inside.
- **The hero in the story:** narrowed eye slits (`Fighter.eyeOpenY`) and a white scar at the temple.
- `WaveDirector.scripted`: no waves, floor or score, and no opening, tutorial, victory or boss; the story spawns its own (`SpawnScripted`).
- Scene version 22: **Build All Scenes** (also the old Build Prototype Scene menu item) builds the menu, the story and the tower, sets the build list, and opens the menu.
- Not playtested in Unity yet. Timings, camera positions and the puddle art will want tuning on device.

## 2026-11-06: The warehouse, modelled and lit like a film set

The prologue's set was Unity boxes. It is now modelled in detail in Blender (`tools/blender/build_story_set.py`), lit for night, and **baked**: the light is painted into textures. The unlit game shows a lit film set at no runtime cost.

**Inside the shed**
- The building:
    - a concrete-block plinth with mortar joints, corrugated iron above (ribs, lap seams, rust bleeding from the bolts)
    - four steel-framed clerestory windows with broken panes
    - side walls with rails
    - a corrugated roof torn open at the crack, with flaps hanging
- The structure: Warren roof trusses every 3.4 m with purlins, I-beam columns with base plates and bolts, a yellow crane rail with a trolley and a chain of real links down to a hook block.
- On the walls:
    - pipes with flanges, brackets and a red valve wheel
    - a fuse box with conduit and a DANGER HIGH VOLTAGE plate
    - painted BAY 7 and NO SMOKING stencils
    - a wall fan (it turns)
- Lamps: four enamel shades on cords; one still burns.
- Machinery: a green hydraulic press (control box with lit buttons, sagging hydraulic hose, warning stripes) and a blue lathe (chuck and jaws, carriage, tailstock, motor).
- The workbench: a vise, a toolbox, a pegboard of tools.
- On the floor:
    - a forklift parked crooked (cage, mast, forks)
    - scrap and pipes, oil drums with rims (one lying, one stacked), a pallet stack
    - crates with battens, a tyre stack, a leaning ladder
    - the slab: joints, a yellow walkway line, hazard stripes at the door, a drain, oil stains
- The shutter: real slats, a bottom bar, guide rails, the drum housing, a chain hoist, NO ENTRY.

**Outside** (the opening shot)
- Six rows of containers, stacked 1 to 4 high, with corrugated sides, corner posts and door lock bars. A road through the stacks leads the eye to the shed.
- Two gantry cranes with lit cabs and red aviation lights.
- Stacks of crushed cars, sodium light poles, a chain-link fence with barbed wire.
- The shed's exterior: gutters, downpipes, the painted bay letters under their lamp.
- A city skyline with lit windows, neon signs and aviation lights, under the night sky.

**The light** (baked with Cycles)
- Cold moonlight through the windows and the open front.
- A storm seam through the roof crack onto where he lies.
- Moonlight under the shutter.
- One warm sodium spot inside (a single warm pool in a cold blue room).
- The bay lamp and the pole lamps outside.
- A cold fill tuned so black fighters always read against the back wall.

**In Unity** (`StoryBuilder`)
- The set FBX goes in with one baked texture per part.
- Its axes are aligned from marker empties exported with it.
- Unity adds:
    - moonbeam shafts (additive)
    - the flaring crack seam and the light under the door
    - puddle sheen, droplets, the night sky
    - rain outside (seen through the windows, the door and in the wide shot), dust drifting in the moonlight
    - the turning fan
- Import rules: `StorySetImport`. The shutter disappears into its drum after the breach.
- The opening wide shot was re-framed down the road to the shed. Scene version 23.
- Previews:
    - `docs/previews/story_set_baked.png`: the exported set re-imported and rendered through its baked textures only, as Unity shows it
    - `docs/previews/story_set.png`: the lit preview

## 2026-11-06: Richer, slower, immersive opening shots

Feedback: the shots should be richer and premium, mixing emotion, thriller and action. These are the beginning scenes, so they should be slower, making the player feel he is there.

- **Slower.** The whole opening plays at 1.5× its written length (`StoryIntro.Pace`): about 46 s instead of 31. The written beat times stay as they were; the cinematic clock runs slower. Blinks are heavier, the drop hangs before it falls, and camera moves are slower. His rise, look at his hands, scar touch and walk are slowed to match.
- **Alive between the beats.**
    - Every few seconds: distant thunder, iron creaking, a chain chinking, drips in the dark (`Ambient`).
    - Every shot breathes with a slow handheld drift (`Sway`).
- **Real lightning.**
    - The set is baked a second time, lit by a strike: windows, roof crack and door blazing, the sky white-blue (`*_Lightning.png`).
    - `LightningSwap` flickers the set's materials to that bake (on, off, on, gone) with every strike.
    - In the opening a forked bolt (three jagged lines) splits the sky over the city.
- **Shot 0:** a slow crane down the road to the shed. A helicopter searches the yard: its beam combs the stacks, its pool of light slides over the containers, its red light blinks, and the rotor thumps far off. Someone is hunting him.
- **Each shot moves.**
    - Shot 1 turns slowly as it looks up into the crack.
    - Shot 2's eyes drift as he breathes.
    - Shot 4 creeps in on the Dutch angle.
    - Shot 5 cranes down out of the rafters and drifts round him as he turns.
- **Emotion.** A sparse piano motif in A minor plays when he sees his own face in the puddle, and again at the memory (`Sfx.Piano`, synthesised).
- **The walk.** Water splashes at his feet (cinematic and play).
- **The breach.**
    - A low camera over his shoulder.
    - Sparks fly from the latch at each clank; rust and dust shake off the drum while it rattles.
    - The breach itself is a full lightning strike with a beam of moonlight through the doorway. The three men stand **black against it** and only get their colours as they step into the room.
- **The memory flash** (about 5 s). White, then split-second inserts, each with a stab of static:
    1. **through a rifle scope** onto a man, at 450 m
    2. **a muzzle flash** with a gunshot
    3. **a target photo**: a red cross through the face, TARGET stamped on it

  Then the piano and **YOU'VE DONE THIS BEFORE.**
- Moonbeams halved, so they never wash a fighter out. Scene version 24.
- Storyboard on the real baked set: `docs/previews/story_storyboard.png`.

### Puddle reveal, redone (story-mode)
- Shot 3 is now a simulated puddle (`PuddleShot.cs`), not stacked 2D shapes. Detailed wet concrete with a darker wet halo, an irregular puddle with a meniscus, and a reflection at 2x resolution: the roof crack, the trusses, his head, eye slits and scar.
- **One drop, one ripple.** The drop falls into the centre, with a crown of beads and a rebound column. A single wave packet spreads in slow motion, refracting the reflection and catching highlights, then dies away.
- **The face surfaces as the water calms**, unreadable before the drop and fully clear by about 3.4. Then lightning at 3.8 blows the reflection white, with the thunder close behind. The push-up follows at 4.4.
- Sound re-timed: breath, groan, a slowed plop as the drop lands, piano as the face emerges, then lightning and thunder.

### Story sound pass, clean walk, a real drop (story-mode)
- **Walking no longer splashes.** The ink splash particles and the splash sound on every step through a puddle are gone, both in the walk to the shutter and in the shot-6 hand-off. Plain footsteps only.
- **Story SFX rebuilt from real recordings** (`tools/audio/make_story_sfx.py`, now taking the same two libraries as `build_audio.py`):
  - real male breathing, real whispers, a recorded drone under the cello, real metal for the latch, recorded thunder, drips and a splash
  - all of it in one consistent warehouse convolution reverb
  - **no broadband hiss anywhere:** noisy material is band-limited and darkened, and the electrical "static" is a buzz and glitch held below 6 kHz instead of white noise
  - the wind uses a smooth time-varying filter, so the old block clicks are gone
- **The drop in shot 1** is now a clear water lens instead of an opaque ball, turned to the camera: almost transparent, a thin bright rim, the dark inner ring, a glint, and the roof crack refracted upside down inside it. It wobbles as it gathers and rings as it lets go. Scene version 25.

### Floating eyes and scar fixed
- The eyes and scar were floating off the head in story close-ups. Cause: they, the weapon mounts and the limb trails are placed by measuring the bones when the fighter is built, assuming the model is in its rest pose. But the model's default pose is whatever frame it was exported on. Since the story clips were added, that frame is a crouched story pose: the head sits 0.27 m forward and 0.29 m low.
- `FighterFactory.ToBindPose` now puts the model into its true bind pose (from the skinned mesh's bind poses) for those measurements, then puts it back. Forward is measured the way `ClipPlayer.CalibrateFacing` does at runtime, instead of being assumed to be +X. The story scar uses the same rules. Scene version 26.

### One wound, not two scars
- The two mirrored white zigzag "scars" are replaced by a single fresh head wound on his **right temple**: the side his right hand touches in `touch_temple`, and the side the camera sees in the prologue. It's a short, slightly curved, tapered gash (a dark lip round a wet red cut) with a thin trickle of dried blood running down past the eye, ending in a bead.
- It's built as ribbon meshes laid on the head sphere, parented to the head bone and measured in the bind pose like the eyes.
- The puddle reflection shows the same single red gash and trickle instead of the white zigzag. Scene version 27.

### Fix: running on the spot at the shutter
- Walking up to the shutter starts the break-in, which locks the hero with `CineLock`. The lock left his run state and run animation on, so he kept running on the spot after the arrow was released, sliding to a stop.
- `CineLock` now stops a run: horizontal velocity is zeroed and he settles into his stance (`IdleClip`). This also covers every other cinematic that locks a standing hero.

### The escape (prologue, between the breach and the fight)
- Story beats:
  - The men walk in and he runs.
  - A chain across the floor trips him into the puddle, in slow motion.
  - He lies dazed while they come, laughing.
  - Lightning shows his knife glinting on the floor ahead, and he crawls to it.
  - He grips it, and 4.5 s of past fights flash in.
  - He rises with the knife, turns to face them, and they step back: *"...My hands remember."* Then the knife fight.
- `StoryEscape.cs` (a partial of `StoryIntro`):
  - the timeline, with hand-cut camera shots
  - the men walked up as puppets (`Enemy.PuppetRelease` added)
  - the chain jumping and dragging where his foot caught it
  - the knife glint
  - the montage: stills pushed in and shaken, split at the edges, torn, grained, with white and black frames and cuts back to him bled red, in a new random order each time
- New clips `trip`, `prone`, `crawl`, `reach_grab`, `prone_knife` and `rise_knife` in `build_stickman.py`. The export now resets the rig to rest before writing.
- Set: `Chain` (30 real ring links in an S across the lane at x 3.3) and `FloorKnife` (steel blade, glint sprite) in `StoryBuilder`.
- Flashback stills: `tools/blender/render_flashbacks.py` renders 8 noir frames with the real rig and clip poses into `Resources/Story/Flash`. Preview: `docs/previews/flashbacks.png`.
- New recorded SFX: chain, body splash, crawl, glint, knife grab (a real knife scrape) and flash cuts.
- A retry skips the escape, with the knife already in hand. Scene version 29.

### Flashbacks redone in the fight mode's look, black and white
- The stills used shaded, glossy mannequins and colour, so they read as other characters.
- They are now rendered flat and unlit, exactly as the game draws its fighters:
  - the hero ink-black with his two white eyes (narrowed, as in story mode, and no wound: this is before)
  - the men in flat greys taken from their fight-mode colours, darkened so they separate from the walls as their colours do in fight mode
  - the game's white slash trails on the strikes
- The world is the fight mode's grayscale: concrete panels with seams, dark steel, white trims, hanging lamps with soft cones, black windows with white city lights, a white moon.
- Every frame is finished in pure greyscale, and the montage's colour split is now a grey double image. The cuts back to the present stay in colour.

### INSTINCT: the first fight, directed (replaces the training-reel version)
- `StoryDuel.cs` (a partial of `StoryIntro`): the prologue's first fight is choreographed. The three men are puppets on their marks, and every attack, hit, fall and camera cut is scripted. The player only gives the input at each beat's moment of decision.
- **The prompt:**
  - Time crawls (`TimeController.CineScale`, a new story-held scale under everything else) to about 3%.
  - The edges darken and a heartbeat plays.
  - The move appears: its name, how to make it, the key on desktop, and combo pips.
  - A ghost finger makes the gesture at the right place: a high or low tap on the target's half of the screen (with the high/low line), a tap on the man, or a swipe.
  - A red ring pulses on the man it's for.
  - It accepts only the real `GestureInput` command. A wrong one shakes the prompt. You can't lose.
- **Beats:**
  1. PUNCH (tap high)
  2. KICK (tap low, under his guard)
  3. COMBO (three taps: jab, cross, uppercut)
  4. SLIDE (swipe toward him, under the haymaker)
  5. The knife comes out of his belt
  6. STAB (tap high on the left, the man behind him)
  7. THROW (swipe down, a flying knife that stays in him)
  8. TAP HIM (a tap on the man picks him; `Enemy.PuppetPickable` lets a puppet be picked)
- Hit weight: reaction clips, ink burst and splash in the man's colour, hit-stop, shake, slow-motion beats, cinematic kill shots and lightning.
- After the last falls, the existing memory ("YOU'VE DONE THIS BEFORE.") follows.

### Shot 5 rethought: THE LIGHT
- The overhead crane with the hero turning 360° on the spot didn't belong in the scene. Replaced:
  - The helicopter from shot 0 returns, rotor rising.
  - Its searchlight drops through the roof crack as a hard white curtain: two slanted additive sheets, rain flicker, the crack blazing.
  - The curtain's strip sweeps across the floor towards him. He crouches (`duck`) and it stops at his feet for three heartbeats.
  - It slides away and fades. He rises, and the camera turns with his eyes to the shutter, leading into shot 6.
- `StoryIntro.SearchCurtain` builds the light at runtime from the searchlight's own material, with its floor strip a clone of the search pool.

### The drop, realistic
- The drop's texture had the roof crack drawn inside it as a sharp zigzag ("refracted"), so the drop itself looked cracked. It's rebuilt as a ball lens seen from below against the light, with nothing in it a hard line:
  - nearly clear water
  - the light above as a soft, straight, inverted band low across it
  - an edge darkening where the water bends the dark room in
  - a hairline crescent of light on the lit side only
  - one small sharp highlight
  - a soft caustic at the bottom
- Scene version 30.

### The drop comes from the crack
- The drop used to form at the head's position under the roof, which could be up to about 18 cm off the crack's jagged line, so it seemed to appear out of the dark.
- It now hangs from the crack itself. `CrackPoint(z)` reads the crack's own mesh for its centre line at that depth, and both drops (shot 1's and the one that lands between his eyes in shot 2) form exactly on it, at its underside.
- Water on the seam:
  - five small beads cling along the crack (they stay through shot 2, while the camera still looks up)
  - one bead runs down the seam to where the drop gathers as it begins to swell, feeding it

### The roof crack, one and real
- Looking up in shot 1 there were two different "cracks" that didn't line up:
  - the Blender set's rectangular hole in the roof sheet, with seven flat rusty "flaps" at random angles inside it (a dark box of tilted orange cards)
  - beside it, the game's glowing jagged seam (the one the drop falls from)
- The set's roof is now whole (`build_story_set.py`): no hole, no flaps, no ribs across the seam. The storm light that came through the hole is now a narrow light just under the roof, so the pool on the floor where he lies stays.
- The glowing seam is the only crack. `StoryBuilder.TornLips` gives it torn metal, built on the seam's own jagged outline so it follows it exactly:
  - a ragged lip of iron bent down into the room on each side, with a pale worn edge where it tore
  - rust bled out round it
  - all children of the crack, so they move with it
- Scene version 31.

### The drop falls on you
- In shot 1 the camera now sits exactly beneath the drop's point on the crack (`CrackPoint`) and looks straight up the line it falls. Before, it sat under his head, a few centimetres off, and looked slightly off vertical, so the drop slid sideways out of frame as it came.
- Now it stays dead centre and only grows.
- It lets go with a tiny tick (`DropRelease`, timed so it arrives just before the cut), and its air is heard close.
- At 45 cm it hits the lens (`LensHit`), forced just before the cut if the timing runs short:
  - a wet tap and a jolt, the picture blurring
  - on the glass: the burst blob with its bright edge, beads thrown round it, runs sliding down, fading as his eyes start to open in shot 2

### Shot 5: WHERE AM I (replaces THE LIGHT)
- After the wound and the static he doesn't know who or where he is, so the shot is him looking round, cut between his face and what he sees:
  1. close on his face as he lifts his head and turns past us
  2. his POV, the hall to the left, drifting and soft
  3. under his chin as he tips his head back against the rafters
  4. his POV, up: the rafters, the fan, the crack, the room rolling over a heartbeat
  5. a chain clinks behind him; his POV whips round in a blur to nothing
  6. a wide low shot from far across the floor as he turns to the moonlight under the shutter, into shot 6
- His facing follows a keyed path (`GazeYaw`). His head tips back via the head bone after the animator (`GazePitch`, `LateUpdate`).
- The searchlight curtain is removed.

### The second drop is real; the drop is visible
- After the blinks a second drop lands between his eyes. It was drawn as a cartoon burst: a white disc and twelve dots flying out like a firework. Removed.
- Now his eyes, drifting, find the drop gathering on the crack and hold on it, straight up its fall line. He comes into focus on it, and it falls into his eye: the same lens hit as shot 1 (`LensSplash`). His lids snap shut and reopen on water on the glass.
- The drop was nearly invisible against the dark roof. It now has more body, a brighter lit edge, a stronger highlight, a clearer refracted band, and a little more size, so it can be followed all the way down.
- Scene version 32.

### No second drop
- Shot 2 is just his eyes: heavy blinks, then they open steadily and the picture clears into focus (the blur goes to nothing by 10.5), with a breath as he comes to. Then the cut to the face in the puddle.
- The second drop, its lens hit and the snap-shut blink are gone. The eyelid keys now end fully open at 10.45.

### Chapter 1: the warehouse fight, the Foreman, the ending (first pass)
- **The hall** (`tools/blender/story_hall.py`): a complete building through the inner shutter, 48 × 22 m, 12 m to the ridge.
  - Brick walls with high steel windows (some broken or boarded), a truss roof with skylights (one torn), columns, pipes, graffiti.
  - Outside: the yard face with its lettering, docks and floodlights, and the open main door.
  - Four zones:
    1. the loading bay: dock doors, trailer, pallets, roll cages, the forklift with its forks raised over the lane
    2. the racking aisle: two racks across the lane, more receding, the monorail hoist
    3. the mezzanine: steel deck, stairs, the lit site office, the workshop under it
    4. the crane bay: gantry crane, presses, coils, drums, the puddle under the torn skylight
  - Lit for fighting: a lane fill and a wall wash per zone. Baked with a lightning version.
  - The store got its missing front wall. Front walls (`HallFront`) are cut away by `CutawayWall` whenever the camera is outside them.
- **Navigation** (`LevelNav.WarehousePlan`):
  - the forks (1.62 m), both racks (2.2 m) and the mezzanine (3.4 m)
  - stairs up at 37.6, a climb ledge at the mezzanine's far end
  - the hoist chain as a rope swing, the swing bar over the mezzanine, crates in every zone
- **Zones** (`StoryHall`):
  - The arena, the enemies' walls and the camera lock to the zone (`CameraDirector.SetBounds`: asymmetric bounds), and the doors move for each zone.
  - Seven waves with caps. **GO →** when a zone is clear; the next zone closes behind him.
  - A death restarts at the zone (`HallCheckpoint`).
  - The way in is a cinematic: voices beyond the shutter, he heaves it up, the hall opens and the first of them come.
- **New enemies:**
  - **Runner:** small and fast, one jab and he darts out.
  - **Grabber:** big, mostly grabs; tap to break free.
  - **Door-man:** a corrugated sheet that blocks high strikes from the front. Kicks, slides, hits from behind and heavy blows get through; four blocks or one heavy blow tear it away.
  - Hero hits carry `low` for kicks.
- **The Foreman** (`StoryForeman`):
  - Rides the crane hook down out of the dark and lands with a crash; roar and name card.
  - The brute's specials with a crowbar, flung away when enraged.
  - The hook swings across the floor every so often, telegraphed in red.
  - His own health bar.
  - His last blow goes to the ending (`Enemy.StoryFinale`). A defeat by him restarts at him.
- **The ending** (`StoryEnding`): the 15 shots of the design, with new clips `kneel_hold`, `kneel_grip`, `lie_up`, `lie_gun`. His head shakes "no" via a head-bone override. The photo is drawn at runtime.
  - Then CHAPTER 1 COMPLETE · THE HITMAN · MEMORY RESTORED: "You kill people. You are good at it."
  - The end card now says CHAPTER 2 · THE WIFE · COMING SOON.
- The menu starts a fresh run (`StoryIntro.NewRun`). Scene version 34.

### The hall's lighting and kit

- **Lighting fix:** the hall was dark because the cut-away front walls were shading the lane in the bake. They now stay out of the lighting bake and only switch on for their own bake.
- **Oil drums** (`OilDrum`):
  - There are four: one in the loading bay, one under the mezzanine and two in the crane bay.
  - Any strike with no one in the way kicks a drum over. It rolls along the floor, knocking down everyone in its path (DRUM ROLL!).
  - It slows with each man it hits, slams off the zone's walls, then lies still until it is kicked again.
  - A Foreman bull charge into a standing drum stuns him and sends the drum rolling on. His swinging hook knocks drums rolling too.
- **Rack spills** (`RackSpill`, one per pallet rack):
  - A man knocked flying low through a rack bay rattles the frame (RACK SLAM!). A moment later, 4–6 boxes tumble off its decks into the lane.
  - Any man underneath is knocked flat (INCOMING!).
  - Three spills per rack, with a settle time between them.
- **Crate fix:** kicked crates no longer smash at once in the hall. They used the old room's ±12.6 m walls; they now use the arena they were kicked in.
- Scene version 35.
- **Office glass** (`OfficeWindow`):
  - Knock a man down hard on the mezzanine in front of the site office, and he is thrown back over the sill and through the window (THROUGH THE GLASS!).
  - 34 shards blow out over the deck and down to the floor; he lands among the desks inside, dead.
  - Jagged teeth stay in the frame. The baked glass was removed from the set: the pane is the game's own.
- **Fix: the raised floors were not solid.** The forks, rack decks and mezzanine are now collider slabs; the mezzanine's runs back over the office. The stairs are a walkable slope. Before this, anyone stepping or climbing onto them dropped to the ground.
- Scene version 36.

### The Foreman in three phases; the ending redone with the phone call

- **The Foreman** (`StoryForeman`, `Enemy` Foreman habits): 1.4× health, three phases marked at 66% and 33% on his bar.
  - **I · The crowbar:** a guard (plain front punches bounce off when he isn't attacking) and three-swing crowbar combos. The third swing is red and floors you; if it misses he is open for 1.15 s.
  - **II · The crane:** he runs for the crane's hanging control box and can't be hurt there. Two men come in, the hook swings every 3–5 s, and the crane drops loads of crates on red rings. Reach him and he lets go.
  - **III · Bare hands:** enraged, no guard, 1.2× damage: headbutts and double slams. He is winded for 1.8 s after a slam, limps below 40% health and breathes hard.
  - **Throughout:** he catches the fifth strike of the same kind in a row and throws you ("HE READ YOU: MIX IT UP").
- **The ending** (`StoryEnding`):
  - From the kneel on it is side on, in silhouette, against a lit curtain of rain under the torn skylight (`BuildBacklight`, `Rain`).
  - The pistol is posed in world space (`PoseGun`), so in the struggle its barrel visibly turns from the hero to the Foreman.
  - Removed: the photo of the girl, "his son" and "say hello to her". The Foreman's line is now "Five million reasons, friend."
  - **New: the phone call.** The dead man's phone buzzes in the water. Its screen (`PhoneGUI`) shows a surveillance still of the hero: THE FERRYMAN · $5,000,000 · OPEN · CONFIRM KILL. The voice: "Is it done?" … "Ferryman. You were supposed to stay dead." … "The contract is open. Every gun in this city is coming for you."
  - The memory line is now "Someone put you in the ground. You climbed out."
- **New sounds:** `phone_buzz` (motor in bursts, case rattling on concrete) and `phone_click` (pick-up, and the hang-up tones).
- **Vibration setting:** the pause menu now has a VIBRATION ON/OFF button next to SOUND, saved like sound (`Haptics`). Every phone buzz goes through `Haptics.Vibrate()`, and turning it back on gives one buzz to confirm. The pause menu is now four rows: RESUME | MOVES, SOUND | VIBRATION, RESTART | HINTS, MAIN MENU.
- **Temporary test shortcut:** the main menu has a TEST · SKIP TO THE BOSS button under the two modes. It starts story mode straight in the crane bay with the Foreman arriving (knife in hand), using the same checkpoint path as a defeat by him. It is controlled by `MainMenu.DevShortcuts`; set that false before release.
- **The gun scene, shot by shot.** Ten beats now:
  - the draw (an insert on his hand going under the jacket)
  - the hero's face, unaware
  - the gun rising in slow motion
  - an extreme close-up of the hammer in profile ("Nothing personal")
  - the hero's eyes, as the world goes muffled
  - the grab, with a whip pan
  - the struggle in fast cuts: two-shot, gun, the Foreman's teeth, the hero (`TurnCurve`: the barrel swings away, back at the hero, then over)
  - the turn: his heart stops, total silence
  - the shot: muzzle flash and smoke (`MuzzleFlash`)
  - a slow death in the smoke: his last breath, the gun into the water, the ink spreading
  - A heartbeat (`Heart`) climbs from 62 to 175 bpm and then stops.
- **New sounds, from real recordings where they exist:**
  - `gunshot_indoor`: a synthesised crack, real impact and boom layers, slap-back echoes and a 3.4 s warehouse tail
  - `gun_draw`, `gun_cock`, `struggle`, `death_breath`
  - `shell_casing`: real brass on concrete
  - `gun_drop_water`
  - `phone_buzz` now uses a real phone vibrating on a table

### Who is speaking

- **One subtitle system for the whole story** (`StoryDialogue`, `docs/story/dialogue.md`):
  - plain names from the player's side: YOU (was "HIM"), THUG, THE FOREMAN, VOICE ON THE PHONE, VOICE BEYOND THE SHUTTER
  - one colour per kind of speaker: YOU is white with the red bar, enemies amber, a boss blood orange, off-screen voices cold blue with a signal mark
  - a marker over the speaker's head, in his colour
  - the subtitle panel slides towards the speaker
  - every line sits on a dark panel with a coloured edge
- The speaker is found automatically (the hero, the boss, or the nearest enemy) unless a line passes one.
- **Subtitles moved into the black.** The bottom letterbox bar grows to hold each line; in gameplay a dark fade rises from the bottom instead. The name and line are centred in two rows, leaning towards the speaker, and drawn last so nothing covers them.
  - The phone screen now fits between the top bar and the words, laid out as fractions of its own height. Before, it covered the call's lines.
  - The fight's controls hint moves above a line of dialogue.
  - A layout mock is in `docs/previews/subtitles_layout.png`.

### The story set in the fight-mode tower's look

- **Palette** (`build_story_set.py`: `TOWER`, `tone`, `TONE`): the warehouse and the yard now use the tower's black-and-white world, and only the fighters carry colour.
  - The hall's brick is pale cast concrete in formwork panels.
  - The safety paint and the rack beams are the tower's white edges; the rack uprights and the steel are near-black.
  - Containers, cars, drums, cardboard and stock are greys at their own brightness.
  - Lamp shades are black.
  - Every light is neutral white at the same strength (`NEUTRAL`), and the night sky is neutral.
- **Light like the tower** (`story_hall.TOWER`): all six hall lamps are lit and stronger, so each zone has a pool of light. The fills stay at full strength (the hall's baked brightness is back to before: 90th percentile 13, previously 14), and the white light no longer loses half its energy to the old blue tints.
- **Reflections:** the floor really reflects.
  - `PlanarReflection` renders the scene mirrored in the floor's plane into a half-resolution texture.
  - The `ProjectInk/WetFloor` shader lays it over the floor: faint on damp concrete, strong in the puddles (`StoryWetMask`), strongest at grazing angles, shivering with the rain.
  - One plane covers the store, the hall and the yard.
- **The tower's light effects** (`StoryBuilder.TowerFeel`): its additive cones of light and glows under every working lamp, a low haze over the hall, the mezzanine and the store, and dust drifting in the light.
- **Props in greys:**
  - crates use the tower's crate colours
  - drums are dark grey with pale hoops
  - fallen boxes, crane loads, the hook, the pendant and the chain are grey
  - moonbeams, searchlight, crack light, puddles and office glass are neutral
  - red stays only for warnings (telegraphs) and the helicopter's light
- Scene version 37.
- **Rain only outside.** The one 70 m rain emitter predated the hall, which now stood under it. Rain now falls only in open yard, in three patches at the same density:
  - behind the store (what the shutter opens onto)
  - past the hall's far end (the walk-out)
  - behind the hall
  - The lit rain in the ending's backlight is gone; the light stays, as the floodlight through the torn skylight in the haze.
  - Indoors the puddles stay, with only a faint stir on the water (`_Ripple` 0.0007).
  - The drip from the roof crack in the prologue stays.
  - Scene version 38.

## Chapter 1's new last beat, and Chapter 2: The Bank

- **Story arc** (`docs/story/story_arc.md`): the seven levels and what each reveals. **Shot list** (`docs/story/chapter2_bank.md`).
- **Chapter 1 now ends on his coat** (`StoryEnding`, `StoryKey`).
  - In a lightning flash he sees his long black coat over the drums. He lifts it; a flash cut tells him it's his.
  - In the inside pocket is a key on a leather tag, shown full screen: MERIDIAN TRUST · SAFE DEPOSIT · Nº 417. He says "Meridian Trust...".
  - The coat goes over his arm and he walks out.
  - The card's memory line is back to "You kill people. You are good at it.", with **CONTINUE → CHAPTER 2**.
  - The phone call is kept (`PhoneGUI`) for a later chapter.
- **Chapter 2: The Bank** (scene `Story_Bank`, `LayoutKind.Bank`, `BankBuilder`, `StoryBank.cs` as StoryIntro's chapter 2):
  - **The set** (`tools/blender/build_bank_set.py`, in the tower palette): a wet morning street with shops, the black car at the far curb, and the bank.
    - The front: a stone portico with MERIDIAN TRUST cut in the entablature and the bank's mark (a keyhole in a shield) over the doors.
    - Inside: a marble lobby (clock at nine, pendant globes, teller windows behind glass, a velvet rope, benches), a corridor through a barred gate, the round vault door standing open, and the wall of numbered boxes.
    - The front wall is cut away while the camera is outside it. The marble and the wet sidewalk reflect, sharing one mirror render (`PlanarReflection.shareWith`). Lamp cones, morning shafts, haze and dust as in the tower.
  - **B1–B22:**
    - the title over the street
    - a match cut from the key to the mark in stone
    - the clock strikes nine
    - you walk to the doors, then to the counter
    - "Box four-seventeen", and the clerk's screen flags the box
    - Harrow leads him through the gate and the round door
    - two keys turn and the box comes out
    - the clerk's call ("He's here.")
    - you open the box: three passports (three names, his face), the ring ("E. — always"), the memory, "...Elena.", the ring put on
    - the envelope in her hand ("For when you need to come home. — E. · 14 ALDER LANE"), "...Home."
    - you walk out, and across the road the black car's door opens
    - CHAPTER 2 COMPLETE · THE RING
  - The bank's people are grey figures (puppets): the clerk, Harrow, the guard and two waiting customers.
- **Memory stills** (`tools/blender/render_memories.py`, in `Resources/Story/Memories`): the altar, the first dance, the kitchen, the sea, her face. They're soft high-key black and white, made with the game's own figures (Elena a white figure with dark eyes, hair, a dress and a veil).
- **Subtitles:** HER · A MEMORY is an off-screen voice.
- **Menu:** a test button for CHAPTER 2 · THE BANK, next to SKIP TO THE BOSS.
- Scene version 39.
- **Elena, and her memories, in detail** (`render_memories.py`):
  - **Elena is built as her own character** on the game's rig: slimmer limbs, big dark eyes with catchlights, lashes, blush, a smile (or a laugh, or an "oh"), and dark hair with bangs plus long waves, a bun with a ribbon, or a ponytail. Outfits: a dress with a bowed belt, a gown with a lace hem, sash, crown of flowers and veil, a polka-dot sundress with a sun hat, and a jumper and apron with a heart pocket. His wedding suit gets a shirt front, bow tie and flower.
  - **Eight memories** (24 s): the rainy cafe where they met, the proposal on a bridge, the altar, the first dance, moving day at 14 Alder Lane, the floury kitchen, the sea at sundown, her face.
  - **Her lines** run across the montage (`MemoryLines`).
  - **Its own sound** (`memory_elena`): a piano waltz with a chord per memory and a string pad, over each memory's real sounds (rain, river, applause and bell, chimes, birds and keys and a door, the kitchen, the beach, her breath).
- **The coat and the key, as a scene with his thoughts out loud** (`StoryEnding` beats 9–15, `MatchGUI`):
  - "Who am I?"; he searches the hall.
  - Lightning shows the coat. "...What's that?"
  - He walks to it. "A coat... Blood on the collar. Mine." He lifts it: "It looks like mine." A flash cut: "It IS mine. They took it off me."
  - "Let me check what I can find." The pockets: "Empty...", then a CAFE NOIR matchbook (the cafe on the bank's street), then "something in the lining".
  - The key: "What is this...? A key. Too small for a door... It's a locker key. Meridian Trust. A bank."
  - The decision: "Whoever I was... I locked something away there... Maybe the reason they want me dead. Then that's where I'm going."
- **More of his lines through chapter 2:** at the mark, the street, Harrow ("Eleven years, sir. Paid in cash."), the passports, the ring ("Who is E...?"), the envelope, and walking out ("Elena... I'm coming home.").
- **The bank, fixed after a look in the editor:**
  - **The clerk was hidden.** The counter's glass had been baked as an opaque dark pane. It's now real clear glass (`CounterGlass`) with glints, and the bank's people are darker greys so they read against the pale stone.
  - **The front doors:** the baked revolving door (an opaque block) is gone. Two glass leaves in bronze frames are locked overnight. The guard walks to them, turns the key, drops the floor bolt, pushes both leaves open and holds one. "Morning, sir." He follows the hero in to his post.
  - **Box 417, by dual control, as a real bank does it:** Harrow's guard key in first, then the hero's key, "Together"; both keys are shown turning. Harrow draws the box out (the slot left empty), carries it in both hands to the viewing table and sets it down beside a bell. "Ring the bell when you're finished." Then he leaves him alone.
  - The bank set was rebaked without the counter glass and the revolving door.
- **The key is found on the Foreman's body** (`StoryEnding` beats 9–14, `NoteGUI`). The crew searched him when they dumped him, and the Foreman kept the key for his boss.
  - He kneels and goes through the dead man's pockets: cigarettes, then the CAFE NOIR matchbook, then (in a lightning flash) the inside pocket.
  - His key: "No... that's MY key. They searched me when they dumped me here."
  - The boss's note, torn and handwritten: "Get what's in 417 before the contract closes. Then finish him."
  - The deduction: "So that's why I'm still breathing... They wanted what's in that box." The decision: "Whoever sent you is going after it. Then I'll get there first."
  - Chapter 2 opens on the race ("I have to get to that box before they do.").
  - The coat beat is gone.
- **Test checkpoints** (`docs/story/test_checkpoints.md`): the menu's single test button now opens a list of checkpoints.
  - Chapter 1: opening, the shutter, each hall zone, the Foreman fight, the ending with the boss already beaten (no fight), and the ending from the search of the body.
  - Chapter 2: start, counter, vault, box, walk out.
  - The pieces: `StoryTest.JumpToEnding`, `StoryEnding.EndingFrom`, and the bank's `BankFrom`/`TestState` (the bank's sequence is now in blocks that can be entered mid-way).

## Fight move library (CONTACT kit, part 1)
- 14 new mocap clips from the CMU database. Karate: oi-zuki, gyaku-zuki, mae-geri, mawashi-geri, side kick, gedan-barai. Boxing: lead hook, jab-hook, one-two-three. Also a slip, a fall on the face, and get-ups from face down, side and back.
- 38 hand-keyed clips: strikes (elbow, back fist, palm heel, low kick, hammer fist, headbutt, clinch knee, clothesline), parries and blocks, the clinch, judo throws (hip throw, shoulder throw, sweep), pro-wrestling slams (suplex, body slam, DDT, spear), and new hit reactions. Paired moves come as attacker + `_v` victim clips; `endShift` tells the game where the thrown man lands.
- No rain after the warehouse: chapter 2's rain sound is now silent (the puddles stay), and the docs record the rule.
- See docs/design/move_library.md.

## CONTACT combat (story mode), part 2: the hero
- Grounded story movement: a 3.3 m/s jog, a short hop, a quick step-in instead of a dash, a step back instead of flips, no wall runs, no springboard or death-from-above dives, no giant swing.
- Named strings from the new clips (boxing, karate, muay thai), each finisher labelled. A dazed man or one bent double gets a context finisher, and a man behind you gets a back kick.
- Parry: a tap into a bare-handed swing knocks it aside and leaves him dazed for the follow-up. The head scissors now happen only on a dazed man (no more dice roll).
- Clinch: swipe at a man or walk into him. From there, knees and a headbutt, a leg sweep, hip and shoulder throws, a suplex or body slam, a DDT, a shove; brutes are too heavy until worn down. Spear and clothesline work from range. Paired clips put the thrown man where he lands (endShift), and he gets up the way he fell.
- Hit reactions match the blow: body shots fold him, low kicks buckle the leg, chin shots snap the head back, heavy ones stagger him back.
- ContactHints teach each move at the moment it's possible, until it's learned.

## CONTACT combat, part 3: enemies that fight (story mode)
- Closer rings (1.4–2.2 m) and up to three attackers at once.
- Strings, not single swings: jab-cross, low kick-hook, front kick, jab-jab-cross, lunge-hook; the doorman throws a three-piece, the grabber mixes a bear hug with a haymaker and an elbow. Every strike of a string gets a short red beat, so it can be parried.
- Guard: a man standing ready may block (block_hit, 20% damage) and then counter at once. A move used twice in a row is read ("HE READ IT: MIX IT UP"). Two blocks in a row and the guard opens; finishers and dazed men never block.
- Runners slip light punches and come straight back. Feints: some pull the wind-up halfway and come again.
- Flanking: two on the same side and one walks round (a step out of line) to the hero's other side.
- Fear: below 30% health a man stands further off and waits longer.
- The hero's hit reactions match the blow too. The Foreman's bare-handed phase can be parried (a shorter daze for him); his headbutt uses the real headbutt clip.

## Chapter 2, part two: the street
- A new set (`tools/blender/build_street_set.py`, baked): about 140 m of the morning-after street in the tower palette. MERIDIAN TRUST's columns and steps, Cafe Noir's terrace, a bus shelter, the market with its stalls and a scaffold, the elevated railway on its pillars, and the crossroads with a hotel, a side street, a phone box, a newsstand and a stalled bus. The Driver's car and a four-carriage train are separate objects the story moves. No rain: wet, reflective pavement and road, puddles, haze.
- `StreetBuilder` builds `Story_Street` (wet sidewalk and road sharing one reflection, lamp cones under the railway, haze, dust, fruit crates and bins to kick). Added to Build All and the build settings; SceneVersion 41.
- `StoryStreet`: the bank's last shot now fades straight into the street (the chapter goes on, with no card). The opening is "The box. Hand it over." / "It's empty... Come and look.", and the first swing slows down to teach the parry. Four zones of waves, a walking line, GO between zones. The train overhead strobes the light and startles every enemy (so they're dazed for context finishers) every 22–28 s.
- THE DRIVER, the street's boss, in four phases: a boxer (guard, combinations, all parryable), a tire iron from the boot (three-swing strings, open after the third), the car (he drives along the pavement at you; swipe to DIVE CLEAR; it ends in the railway pillar), then bare hands and furious. His health bar marks the phase changes at 60% and 30%.
- Finale: a fist in his collar, "Who sent you?" / "You'll find out at home. We got there first." / "...Elena.", then he runs north up the side street. CHAPTER 2 COMPLETE · THE RING; next, CHAPTER 3 · HOME.
- New sounds: a train pass-by, car revs, car doors (from the Oculus audio pack).
- Test checkpoints: the box, the market, the railway, the crossroads, the Driver, after the Driver. The test panel's rows now shrink to fit.

## Chapter 3: HOME
- A camera language for the cutscenes (`CineCam`): fifteen moves (orbit, arc, pull-away, truck, roll, pan, crane, dolly zoom, tilt, dolly in and out, overhead rotation, pedestal, low arc, lateral reveal), each chosen for what its beat means, with held frames where stillness is better (docs/story/camera_language.md). The camera director gained a scripted up direction for true overheads.
- The house (`build_home_set.py`, baked): Alder Lane at dusk, No. 14 cut away side-on over two floors (the hall and stairs, study, living room, kitchen; the landing, Maya's room, the bedroom), the garden and the play area. It has its chalk drawing, the black car, a small raincoat, Maya's fairy lights and drawings, and a low sun through the back windows.
- Maya's memories (`render_maya.py`): a child figure in Elena's figure language (her bob and pigtails, the ribbon). Six soft stills and three broken ones of how Elena died. Her own music-box theme, and new sounds: creaks, a buzz, a fridge hum, a swing.
- `StoryHome`, H1–H22: the arrival, the car, the chalk ("...Three."), the photo ("...I have a daughter."), the memory, Elena in the kitchen, the broken flash, the voice upstairs, RAGE (red edges, heavier blows, enemies hang back), four rooms of fighting right to left and up the stairs, Maya's room, THE CLEANER (knife / choke / anything, with a disarm), the kitchen chair (restrained: light, sound, silhouette), the small footprints, the moving swing. CHAPTER 3 COMPLETE · THE DAUGHTER.
- New props: the glass coffee table a man goes through, the kitchen chair, the bulb, the footprints. New rig poses: seated and bound, the shock, the slump, holding the cord, kneeling to hold her hand.
- The street's end card now continues to chapter 3. Test checkpoints for every beat. SceneVersion 42.

## Chapter 4: THE BACKYARD
- The night set (`build_park_set.py`, baked): the back of No. 14 with the kitchen window lit, the garden and Maya's play area (slide, swings, sandpit), the broken back gate, the park's playground, the pond and its footbridge, the car park and the white van. On the horizon, Kessel Hill and the fortress on it, its windows lit. Moonlight, park lamps with cones, mist, the pond reflecting.
- Stills (`render_backyard.py`): her ribbon in the grass, the game's one red, the rest black and white; four broken stills of how she was taken (under the slide, the hand, carried off reaching back, a small hand on the van's glass). A crickets night sound.
- `StoryBackyard`, Y1–Y15: her footprints (a low truck beside him), the swing stopping, the ribbon (a crane down), "PAPA!", the vow with the ribbon tied round his wrist (a slow arc), torches at the fence (a pan), four stretches of fighting with torch-carrying men, THE HANDLER (the grip, the knuckles, cornered), the address ("Kessel Hill. The old fort... He knows you. He said you'd come."), a tilt from the ribbon on his wrist up to the fortress, a drone pull-away as he walks towards it. CHAPTER 4 COMPLETE · THE PROMISE.
- From here on the hero wears the red ribbon on his wrist. Home's end card continues to chapter 4. Test checkpoints for every beat. SceneVersion 43.

## Chapter 5: THE FORTRESS (the storm)
- A detail kit for the sets (`tools/blender/detail.py`): procedural surfaces that bake (weathered cut stone in courses with mortar and grime, cobbles, layered rock with cracks, planks, wet ground), bevelled edges, noise terrain, rocks, storm-bent pines, round towers with arrow slits and battlements, arches.
- The fortress (`build_fortress_set.py`): the cliff road (a rock face, pines, the drop to the valley's lights, the gang's truck, a floodlight), the rock stair, the gate (the drawbridge on chains, twin towers, the arched gatehouse with its portcullis, braziers, banners), the courtyard (cobbles, the well, carts, barrels, the generator shed and floodlights, the keep's windows) and the great hall (pillars, the long table, the fireplace, chandeliers, tall windows); the observatory tower above. Two bakes: the storm night, and lit by a strike, flickered between by LightningSwap.
- The storm: rain that follows the camera outdoors, wind and rain sound (muffled inside), strikes every 6–12 s with forked bolts and thunder, rain on the lens, rippling wet stone and road.
- `StoryFortress`, T1–T16, cut as coverage: the title on a flash; the fortress from the air; a boot in a puddle, him walking into the lens, his profile, the soaked ribbon; the reverse from the battlements and the guards; the cliff road fight; the stair climb with a lightning silhouette; the gate fight; the trap (the portcullis slams down in slow motion); the courtyard; the blackout (a strike on the floodlight pole, the generator bursts, then the fight lit only by lightning); the great hall reveal and THE WARDEN (the chain, the chandeliers cut loose and crashing down, bare hands); "PAPA!" from above; the man and the child on the tower's gallery, "Come up, old friend. She's been asking for you."; a drone pull-away. CHAPTER 5 COMPLETE · THE STORM.
- Big hits in this chapter sometimes get a strike, slow motion and a kill-cam arc. Test checkpoints for every beat. SceneVersion 44.
- The finale, on the same night in the same level (`StoryFinale`): up the outside of the tower in the strikes; the last roof, a terrace over the great hall with gargoyles, lightning rods, a broken end over the drop, and the observatory's open dome and telescope above; VOSS at the edge holding Maya. He tells him over three broken stills (`render_finale.py`: "I'm out, Voss.", the phone at the window, the pipe in the warehouse), and he remembers. The duel: I the teacher, II the gun (a red aim line; slip the shot or get in close for a slow-motion disarm that sends it off the roof), III the edge in constant lightning. The fall from the broken parapet, Maya, the ribbon back in her hair, the storm passing into dawn, the road home, THE END. The end card offers to play from chapter 1.
- A score (`tools/audio/make_score.py`): six synthesised cues (storm, fight, dark, boss, duel, finale) and a music channel in `Sound` that crossfades them and bends them in slow motion.
- Test checkpoints for the last roof, the duel and the end.

## Story v2: the dots connected (docs/story/story_v2.md)
- The story was rebuilt around one object and one man. THE BOOK: his record of 41 killings ordered by "V.", locked in box 417, opened only by his living hand, sent to the police if he dies. That dead-man's switch kept his family safe for six years. VOSS, who raised him: when Detective Harrow came asking, Voss struck first. SILAS, Voss's real son and the Cleaner, killed Elena against his father's order. Every chapter now answers one question and asks the next.
- Seven chapters: 1 The Warehouse, 2 The Bank and the Street, 3 Home, 4 The Backyard, 5 THE ROAD (new), 6 The Fortress, 7 HOME (new epilogue). Then THE WHOLE STORY: a timeline recap with its own score.
- Story controls (StoryControls): tap, hold, mash, swipe, choose, drag, one look all game, never a fail screen. Used for opening his eyes, breaking the zip ties, the search, unfolding the note, the palm scanner, turning the book's page, turning the photo over, closing Elena's eyes, three questions for Silas, answering V's call, the reflex, pulling the ribbon free, talking on the walkie, the chase, counting the thunder, humming, the trade, reaching for Voss or letting go, tying the ribbon, the stone, the swing and the drawer.
- One silhouette per character (Dress): the Foreman's hard hat, the clerk's glasses, the Driver's cap, Silas's apron and gloves, the Handler's tracksuit and knuckles, the Warden's chain, Voss's long coat, silver hair, gloves and cane, Harrow's hat, Maya's pigtails.
- Maya's walkie-talkie: missing from her shelf (ch3), her voice from the van (ch4), the whole drive (ch5), "I see you!" from the tower (ch6), left on Elena's stone (ch7).
- New stills: the old photo of V with the young hero and the boy Silas; the blow redrawn with Voss walking away into the light. New rig poses for driving, the walkie, the grave, the swing.

## Chapter 6: the walk-out ("Over and out", docs/story/walkout.md)

The game's highlight: one long take of the father and daughter walking out of Kessel Hill at dawn while it blows up behind them, with slow motion on the bridge at the end. It follows the camera work and timing of a famous TV walk-out; nothing else is taken from it.

- **The set.** `tools/blender/build_fortress_front.py`, imported by `build_fortress_set.py`, builds the fortress's front: facade, porch, forecourt, gate, bridge, gorge and moor.
  - The front exists only in this scene. FortressBuilder gives it to LightningSwap as `dawnOnly` renderers.
  - Every part seen from it gets a third bake, `Story_<part>_Dawn.png`. `LightningSwap.Dawn` swaps the whole set to that bake; the roof's dawn uses it too.
  - The script has three modes:
    - `--walkout-preview`: the set's shots;
    - `--walkout-board`: the take's key frames with stand-ins;
    - `--dawn [--parts=A,B] [--export]`: the dawn bakes only. UV unwraps are deterministic (checked against the old FBX), so the night and lightning bakes stay valid.
- **The scene.** `StoryWalkout.cs` keeps a clock for the take and an event list. The camera is a reverse dolly that waits at the porch, backs away in front of them, creeps in while they talk, and pulls out, up and wide in the slow motion.
- **PuppetRig** (Core) adds hand business on top of any clip: a two-bone reach with a pole and blend weights, and head nod and turn. The hands are joined, the walkies raised, a hand put on her head, she hugs his leg, the man grips the plunger.
- **BlastFx**: flash, fireball, black smoke burst and column, stone blocks thrown out that bounce on a ground plane, sparks, a dust ring, a fire that stays, and ash drifting round the lens. It runs on scaled time, so the slow motion floats it.
- **Sound:** explosion, debris, fire roar, walkie click, plunger, birds and embers, plus the `walkout` score cut to the take. `Sound.PlayTake` picks a take; `Sound.KeepClear` keeps a directed slow motion's sound unmuffled and at true pitch.
- **Setups:**
  - ch5: two clicks means you're okay;
  - the Warden: "Boss falls... hill burns.";
  - Voss: "If I fall, Kessel falls with me.";
  - ch7, Harrow: "Kessel Hill's still burning."
- **Checkpoint:** chapter 6, "The walk-out" (`FortressFrom = 10`).

### The walk-out, the blast rebuilt (whole fortress in frame, realistic)
- **Timing.** The blast now comes when they are near the far end of the bridge (t 47.2 of a 69 s take). The camera falls back, widens to 42° and tilts up down the bridge, so the whole of Kessel Hill is behind them when it goes.
- **The chain.** It runs over ~5 s: the door, the balcony, every window low and high, the turrets, the roof, the stables, the courtyard, the towers, the keep, the dome.
- **Pieces that fall:** the dome (`FortDome`, split off `FortRoof`; its night, lightning, dawn and burn bakes are redone), the two spirelets and four chimney stacks.
- **Burning bake.** Every part seen in the walk-out gets a `_Burn` bake (`--bake=burn`): windows full of fire, the morning dimmed. `build_fortress_set.py --bake=night,lightning,dawn,burn --parts=...` bakes any mix.
- **ProjectInk/FireLit** (Assets/Shaders/FireLit.shader) draws the dawn set. It fades into the burn bake (`_FortBurn`), takes up to eight flickering fire lights from the blasts, and lifts with the flash.
- **BlastFx v2.** Flipbooks from `tools/fx/make_fx_textures.py`: fireball, smoke, flame, dust, a shockwave ring. Stone blocks trail smoke (a sub-emitter), burning fragments leave fiery trails, there's a dust wall along the ground, pillars and smoke caps for the biggest blasts, and haze drifting past the bridge.
- **Sound.** Five explosion takes, ExplosionBig, Collapse, GlassRain, Shockwave, Rumble and new debris; each blast is heard late by its distance. The score is re-timed to the 69 s take.

## Combat 3.0, step 1: the experiment in chapter 1 (docs/design/combat_v3.md)

The old controls are kept on the branch `backup/combat-v2`. Chapter 1 now runs on a new body, and its pause card has **COMBAT NEW / CLASSIC** (saved; NEW by default). Both modes use the new body; every other chapter is unchanged.

- **The V3 body and moves** (`tools/blender/build_stickman_v3.py`, `v3_rig.py`, `v3_clips.py` → `Assets/Art/StickmanV3/`).
  - The strike lab's body: arms 25% longer, fists, shoulders and hips wider. Every old clip (story, mocap, throws) is carried over onto it.
  - A new pose engine: absolute side-plane angles, plus **torso twist** (the hips and shoulders turn through a cross or a hook) and **limb yaw** (a hook's forearm comes across the face, a roundhouse's shin swings round from the side).
  - Legs posed by **foot targets** with IK solved on every frame (planted feet never slide; a step lifts a foot through an arc). Fists posed by **fist targets** at the impact key, so each blow lands on the target man's chin, body or thigh at its own reach (`--report` prints the error: within a few centimetres for all of them).
  - Baked on every frame with per-key easing: accelerating into the impact, a hard stop, one frame of penetration, a return faster than the way out, a small settle.
  - 38 hand-keyed clips: the live guard (breathing, weight rocking, hands alive), jab, cross, lead hook, rear hook, uppercut, liver hook, low kick, roundhouse, push kick, knee, elbow, hammer fist, the coil and the power right, guard up/hold/hit, parry, duck, step out, step in, hop, the counters (trap and elbow, liver shot, counter right), the reactions (jabbed, rocked, uppercut, folded, leg buckled, shoved, launched, elbowed down, parried, overreaching) and the boxer's step forward and back.
  - Contact sheets: `docs/previews/v3/<clip>.png`, all on one sheet in `docs/previews/v3_moves.png` (`--preview`).
- **The touch grammar** (`GestureInputV3.cs`): where the finger starts (on a man, on the hero, on the ground) and how it moves (tap, hold, swipe, pull and release). Every touch is also read the classic way, so the prologue's directed duel still works.
- **The hero** (`HeroV3.cs`):
  - strikes by the height touched, taps in rhythm making strings;
  - swipes for the big shots; the pull and release scrubs the coil live with the finger;
  - hold on yourself to guard; swipe from yourself to duck, hop, step out or step in.
  - **Perfect defence** (the last 0.2 s) slows time and opens a 0.6 s **counter** window.
  - The clinch, rope, bar and air states read the new touches as their old gestures.
- **The enemies** (`EnemyV3.cs`): the wind-up is the blow's own clip played slowly to its loaded pose, flashing **white** (block it) or **red** (evade it); `V3Defend` judges every blow as it lands. Hand-keyed clips carry their reach, so fighters stand at the distance the blow was keyed for.
- **Feel:** `LimbStretch` (the striking limb stretches through the impact, in real time, so it shows in the freeze); `Haptics` patterns (block thud, parry tick, counter double knock, heavy jolt, hurt buzz; Android amplitude control).
- **Shading option C:** `ProjectInk/InkDepth` draws the far limbs a charcoal by depth behind the hips, in fights only; it fades to pure ink in cutscenes (`CombatV3.Shade`).
- **Teaching:** a card at the first fight, GUARD and RED · EVADE calls at the first telegraphs, and a MOVES page for the new grammar.

### Combat 3.0's touch grammar: dropped, the body kept
Playing it on the phone: touching the man to hit him puts your thumb over the man, so you can't see his wind-up, the flash or his reaction. The controls go back to classic everywhere. Chapter 1 keeps:
- the V3 body and its hand-keyed clips, which the classic strings now play;
- each clip's keyed reach;
- the impact stretch (`LimbStretch`);
- the far-limb shade in fights (`ProjectInk/InkDepth`).

Removed:
- `GestureInputV3`, `HeroV3`, `EnemyV3`;
- the COMBAT NEW / CLASSIC button;
- the V3 hint cards and MOVES page;
- the new haptic patterns.

The classic controls are the base for the next improvements.

## The V4 body: 29 bones, chapter 1's moves re-keyed, the clinch rebuilt

- **Skeleton** (`v4_rig.py`, `docs/previews/skeleton_lab.png`):
  - New bones: spine in three, neck, collarbones, wrists and fingers (mitten hands with a thumb), feet and toes. Every old bone keeps its name.
  - Every old clip is carried over by `build_stickman_v4.py`, which fills in the new bones on every frame: a curved spine, shoulders that shrug and reach with the arms, feet that roll heel to ball, fists in fights and relaxed hands in the story.
- **Pose engine** (`v4_pose.py`):
  - What a pose can set: torso twist per segment, collarbone protraction and shrug, the fist turning over, finger curl, planted feet given by the ball of the foot with the heel pitch, feet in the air, and arm and leg IK.
  - Detail layers baked on every frame:
    - real steps: heel peel, swing, heel strike, roll flat;
    - head, neck and off-arm overlap on damped springs;
    - an impact recoil, with the fist squeezing and the shoulder popping;
    - breathing on loops;
    - a floor guard for kicks.
- **Chapter 1's moves** (`v4_clips.py`): 33 clips keyed through the whole chain of events. They are the guard, every punch and kick, the knee, elbow and hammer fist, parry, slip, block, the enemies' wind-up, and every reaction. `v4_lab.py --report` checks each blow lands at its reach and every foot stays on the floor.
- **The clinch** (`v4_clinch.py` + `HeroClinchV4.cs`): 24 moves, each keyed as a pair, the hero and the held man together.
  - New: knee to the thigh, the plum, the headbutt, a sweep, o-soto-gari, the guillotine (hold high), the body lock (hold low, then swipe where he lands), and a belly-to-belly suplex. The hip and shoulder throws now correctly land him behind you.
  - Combos: plum, dead leg, knee + headbutt, bent-over DDT, knees to suplex, knee into guillotine, off balance, shove + push kick. Inputs made in the second half of a knee are buffered.
  - `GestureInput` now reports a swipe's height and a held press's height.
  - The old clinch stays for chapters 2–6, which keep the old body.
- Contact sheets: `docs/previews/v4_moves.png` (every move), `docs/previews/v4_clinch.png`.

## Moving on his own (chapter 1, the V4 body)

- **Gaits** (`v4_moves.py`): walk, jog and run cycles plus a sneak, generated from gait physics.
  - Each foot's stance slides back at exactly the body's speed; the landing is heel first (walking) or midfoot (running), rolling flat and peeling up to push off.
  - The swing arcs forward.
  - The hips bob on the gait's rhythm, the pelvis turns against the chest, and the arms swing against the legs.
- **Hand-keyed moves:**
  - stopping from a run (the heel plants, he leans back, takes a braking step and settles);
  - the running turn (plant, pivot, push off);
  - the running jump;
  - vaulting a drum (both hands stay planted on the lid while he goes over);
  - picking up (a squat, the hand closes);
  - pushing a drum over;
  - a relaxed idle when alone (weight shifting, looking around) and a crouched idle.
- **Controls** (`HeroMovesV4.cs`, `GestureInput`):
  - Holding builds walk → jog → run (near men, no faster than a jog). Letting go from speed plays the stop; holding the other way while running plays the turn.
  - Swipe down and hold: crouch; slide that finger to creep (no footsteps). Keyboard: hold C.
  - Swipe up at a drum: vault it. While running: the running jump. Up-left / up-right: jump that way (keyboard: W with A/D).
  - One swipe down throws the weapon in hand (bare hands: duck); two drop through the floor (keyboard: S twice).
  - A tap with nobody within 6 m takes a step instead of punching the air. A tap on a weapon or a drum walks to it and uses it, and walking over a weapon bends down to pick it up.
  - Relaxed when alone, the guard when a man comes within 6 m.

### Hanging from an edge (chapter 1, V4 body)
Walking (not sprinting) off the forklift, a rack or the mezzanine, he lowers himself down by the hands and hangs (`v4_hang.py`, `HeroHangV4.cs`). While hanging:
- **Swipe down** (or do nothing for about 1.6 s): let go. The knees soak a short drop; from high, he lands on a knee and a hand.
- **Swipe up:** pull back up (a dip, the pull, chest to the edge, a knee on top, stand).
- **Hold left or right:** swing the legs, and let go on the outward swing to land further out. This replaced the planned shimmy: in the side view the edge is a single point, so there's nowhere to shimmy along.
- **Tap a man below:** drop onto him feet first; he goes down.
- **Tap a man at the edge above:** grab his ankle and pull him off past you.
- **Hit while hanging:** torn off the edge.

Every fall of a metre or more on the new body now lands with the soft or the heavy landing.

## When the men are far (chapter 1's V4 body; props in every chapter)

**Detail on every action** (`tools/blender/v4_pose.py`, `build_stickman_v4.py`):
- **Torso wave:** the waist and chest twist trail the hips by a beat.
- **Follow-through:** the off hand's wrist and fingers spring on after the arm stops.
- **Shoulders:** a raised arm lifts its shoulder.
- **Impacts:** the knees give a little at every hit.
- **Loops:** a small drift in the head and forearms, so he never holds perfectly still.
- **Carried-over clips:** the old clips get the same lag on the neck, head, wrists and fingers.

**New clips** (`tools/blender/v4_far.py`): advance, rush_in, flying_knee, slide_tackle, shoulder_barge, throw_object, sidestep, swat, chain_lash, chain_drag (+_v), takedown_choke (+_v), unaware. Contact sheets are in docs/previews/v4/.

**Controls** (`HeroFarV4.cs`):

| Input | What he does |
|---|---|
| Tap a man 2.2–6.5 m off | Closes in behind his guard (a boxer's step-drag), then strikes. |
| Swipe towards a man 3–8 m off | The rush: step-drag bursts until he's in front of him. |
| Running, tap | Any tap counts as forward, with height picking high or low. A tap within 0.35 s of letting go cuts the stop short. High = the flying knee (the clothesline when closer), low = the baseball slide. |
| Sprinting into a man | The shoulder barge. Jogging into him still takes hold. |
| Swipe as a charge comes | The sidestep, with a hammer on his head as he passes. |
| Crouched, tap a man's back | The silent choke. Others don't hear it. |
| A prop in hand, tap a man | Throws it at him, wherever he is on screen. Within arm's reach he smashes it on him instead. |
| Something thrown at you, tap | The swat. |
| Chain in hand, tap | The lash, out to 2.6 m. |
| Chain in hand, hold on a man | Hauls him in, into the clinch. |

**Stealth** (`EnemyFar.cs`):
- A man on watch smokes and looks about.
- He sees you in front within 7 m; crouched, you can get within 4 m.
- He hears you standing behind him within 1.6 m, running within 5 m, or a fight within 9 m.
- Chapter 1's mezzanine starts with two men on watch, backs to the stair. The waves wait until they know.

**Props by chapter** (`Props/Throwable.cs`): chosen from the place and the story.

| Chapter | Props |
|---|---|
| Warehouse | The night crew's bottles, the forklift wrench, the crane's hoist chain. |
| Street | Café and market bottles, bricks loose from the railway arches. |
| Home | The Cleaner's bleach bottle (it blinds), a wine bottle. Nothing of Elena's or Maya's. |
| Backyard | Flower pots, pond stones. |
| Fortress | Battlement rubble, the guards' torches (in the blackout the beam spins and blinds). |

The men pick props up and throw them at you too, so the swat has a job.

## Near range: reading the man, and CROSSFIRE (chapter 1's V4 body)

**Distance decides what a tap throws** (`HeroNearV4.cs`):

| How close | Tap high | Tap low |
|---|---|---|
| Inside 0.9 m | elbows, hooks, the uppercut | to the body: liver hook, body cross |
| Further out | jab, cross | kicks |

**Strings:**
- Boxer's Four (now ends on the uppercut)
- Dutch Two-and-Low
- One-Two-Liver
- Up-Down-Up
- Liver and Lights
- Dig and Lift
- Close Quarters
- Kick String (calf, body, head)
- Karate
- Off-book taps throw the natural next shot instead of a dead end.

**Read the man** (`EnemyRead.cs`): every opening is a pose held long enough to read, and it is spelled out over him (`OpeningCue`).

| What his body shows | Answer |
|---|---|
| High shell (`cover_high`) | tap low: UNDER THE GUARD |
| Low guard (`cover_low`) | tap high: OVER THE TOP |
| Folded (`fold`) | tap high: KNEE TO THE FACE |
| Head back (`head_back`) | tap low: HE FORGOT HIS BODY |
| Stumbling | tap low: SENT OVER |
| His punch missed after your slip (`overreach`) | tap high: COUNTER (overhand) |
| Leg gone after two calf kicks (`leg_buckle`) | tap high: TIMBER (head kick) |
| Back to the wall | everything lands 25% harder; a finisher slams him down it (`wall_slump`) |

Men waiting their turn now hold a visible high or low guard, changed every few seconds. It blocks that level and leaves the other open.

**CROSSFIRE:** one man close in front and one close behind, and a tap does this:
1. He drops under their swings, and their punches land on each other.
2. He comes up between them: a palm in front, an elbow behind.
3. A push kick sends the front man flying.
4. A back kick sends the other.

It runs as a three-body paired clip with slow motion, camera focus, shakes and the banner. It recharges in 16 s.

## Backlog step 1: the new body in every story chapter but the fortress
- **What now builds on the 29-bone body:** the bank and the street, home, the backyard, the road and the
  epilogue, as chapter 1 already did. Enemies, Maya and Voss get it too, since every chapter builds its
  figures from one model.
- **Not the fortress:** it is rebuilt on the new body from scratch (step 7).
- **Not the tower and the classic hall:** they are fight mode.
- **Every old clip carries over:** all 130 of the classic clips are in the V4 set (checked by name).
- **Props still attach:** props on the bones (hand.R, hand.L, head, forearm) keep their bone names.
- **Build check:** `BuildScenes.CheckCombatV3` now fails the build if any of those scenes isn't on the new body.
- **What comes with it in each chapter:**
  - the walk, jog and run speeds, the relaxed idle
  - the near and far moves, the clinch, the hanging moves (where the level has raised floors)
  - the chapter's props
- **To check in Unity (Build All Scenes):** every cutscene's poses, props in the hands and on the heads
  (Maya's ribbon, the Cleaner's apron, Voss's cane), the Driver's car, the Home chair scene, the backyard swing.

## The katana (backlog steps 2–6)

**Step 2, the controls change with the weapon** (`GestureInput`):
- `Grammar` is Fists or Katana, set by the hero every frame.
- With the katana, every swipe is `Command.Cut` along its own line (`CutStart`, `CutEnd`, `CutVector`, `CutSpeed`).
- A press on the hero himself held for 0.22 s is `IaiHold`. Dragging out and letting go is `IaiDraw`; letting go without a drag is `IaiCancel`.
- The crouch swipe is off while the katana is out.
- Keys for testing: U ↘, I ↓, O ↗, J →, K ↑, L retreat, hold SPACE for the draw.

**Step 3, the ink stroke and the red line** (`Core/InkStroke.cs`):
- The swipe is drawn into the fighting plane as one tapered, bowed brushstroke, pale so it reads on the dark sets.
- A killing cut's stroke lingers; a kata holds all its strokes together.
- `RedLine` is a swordsman's coming cut, through the hero, firming up as the wind-up ends. A thrust shows as a red ring.

**Step 4, the clips** (`tools/blender/v4_katana.py`, 24 clips):
- **The hold:** both hands on the hilt; the blade lies along the right hand, so a pose sets the blade by its angle.
- **The hero's clips:**
  - katana_guard (chūdan), katana_walk (suri-ashi), katana_retreat
  - the cuts: kesa, gyaku, oroshi, kiriage, yoko, ushiro; the thrusts: tsuki, tsuki_low
  - three parries
  - chiburi, iai_sheathe (nōtō), iai_hold, iai_draw (nukitsuke), katana_pass
  - katana_discard
- **The swordsman's clips:** the two wind-up tells, k_parried, cut_down.
- **The lab:** `v4_lab` now draws the blade on the hero.

**Step 5, katana play** (`HeroKatanaV4.cs`):

| Gesture | What it does |
|---|---|
| A swipe's angle, relative to the man faced | the cut: ↘ kesa, ↗ gyaku, ↓ oroshi, ↑ kiriage, → yoko |
| ← away | the retreat; with a man behind, the turning cut |
| A tap | the thrust |
| A man out of reach | the cut becomes a stepping cut that slides in |
| The same line as a swordsman's red line | the mirror parry: within 20° PERFECT (slow motion, zoom), within 45° a parry; then a free KAESHI. A thrust is answered by a rising swipe. |
| Line sequences | the kata: TSUBAME-GAESHI, JŪJI, KATA OF THREE |
| The iai draw | NUKITSUKE |
| Two or three men in a line along the drag | THE PASS: frozen, he goes through them, flick, sheathe; on the click they fall in order |

- **A killing cut:** he stands a beat, then falls on his face (`cut_down`).
- **A katana doesn't wear out.**

**Voss's lessons:** remembered lines (`VOSS · A MEMORY`), each the first time it's needed.
- *"The line comes before the blade."*
- *"Point first. The edge is for after."*
- *"Don't meet his sword. Meet his line."*
- *"Draw only once. Make it enough."*

**Step 6, swordsmen who fence** (`EnemyKatana.cs`):
- **His tell:** up to jōdan or down to waki-gamae, with the red line, for about 0.6 s.
- **His attacks:** cuts, and the thrust from further off.
- **Feints:** 18% of the time.
- **Reading you:** the same line three times running and he parries it.
- **Parried,** he's knocked wide and open.
- **He drops his katana** when he falls.

**Test checkpoint:** chapter 1, TEST · the katana (the crane bay: a katana on the floor, every wave swordsmen).

## Chapter 6 rebuilt: Kessel Hill v3 (backlog steps 7–11)

**One layout, one source of truth** (`tools/blender/kessel_plan.py`):
- It holds the floors, stairs, ledges, levels and set-piece marks.
- It checks itself (stairs meet their floors, no overlapping floors, every mark stands on a floor).
- It generates `Assets/Scripts/Level/KesselPlan.cs`, which `LevelNav` uses for the fortress.

**The set** (`tools/blender/build_kessel_v3.py` → `Assets/Art/FortressV3/KesselSet.fbx`):
- **Built on the plan:** eleven spaces up to 33 m, baked twice (night and lightning) like every story set.
- **The rule:** only floors and steps are in the lane. Walls, pillars, statues and furniture stand behind it, or low in front. Interiors have no front wall.
- **The moving parts:** the truck, the two portcullises, the chandeliers and the telescope are separate parts the game moves.

**In Unity** (`Editor/KesselBuilder.cs`):
- The set goes on the LightningSwap.
- The floors and stairs become solid colliders from the plan.
- **A self-test:** every floor, probed every 0.5 m, must be solid where the plan says, or the build fails.
- **Each level's acoustic** is an AudioReverbZone: open air, the passage's stone corridor, the tower's cave, the gallery's room, the hall's auditorium, the dome's hangar.
- **The fortress is on the V4 body now.**

**The ascent** (`Level/StoryKessel.cs`): the old opening is kept; then the levels.

| # | Level | What happens |
|---|---|---|
| 1 | The switchback road | Two on watch by the truck: the stealth start, or tap the cab and the handbrake rolls the truck through them. Men on the upper road throw stones down. |
| 2 | The great stair | The crane-back reveal. Barrels down the flights: jump them, or shelter by a lion. |
| 3 | The barbican | Stones through the murder holes, pale circles first. Then hold to climb the drawbridge chain. |
| 4 | The gate passage | Down through the murder hole. Both portcullises slam: the killing ground. Mash the windlass to get out. |
| 5 | The wall walk | Gusts of wind push everyone. The first swordsman: take his katana; the drums come in. |
| 6 | The wall tower | The passage down: "Take the high step. Always." One ambush. |
| 7 | The courtyard | Two on watch. Cut the bell rope, or they wake the bailey. The hay hoist. The blackout, then swordsmen in the dark (the pass). |
| 8 | Voss's gallery | Paper screens men are shadows behind; they tear under a cut. The photograph: the Kata of Three remembered, its three lines drawn in ink before him. |
| 9 | The great hall | THE WARDEN, his three phases kept. His chain takes your katana: fists, TIMBER. He drops his chain. |
| 10 | The tower stair | (After the tower cutscene.) Two swordsmen. The broken stair: tap in a lightning flash to jump it, or catch the edge and pull up. The walkie. |
| 11 | The observatory | Two of Voss's best (masters: faster lines, more feints). The telescope sweeps them. Hold the crank. |

Then the roof, as built.

**Checkpoints:** `FortressFrom = 20 + level`.

**The duel** (`StoryFinale`, `EnemyKatana`), step 10:
- **Phase I:** Voss fences with the cane's hidden blade: red lines, feints, two taps of the cane before a thrust.
- **At 75%, the Kata of Three:** three red lines on a slow clock. Mirror them all (PERFECT, "...Well taught.").
- **Then the hero throws the katana aside:** "...What are you doing?" / "Not yours."
- **The bare-handed close:** a wrist, a twist, and the cane's blade rings off the stones.
- **Then the gun and the edge,** as built.

**Sound** (step 11):
- The wind rises with height.
- The thunder comes sooner after each flash as he climbs.
- Each room has its own reverb.
- The drums (the duel cue) arrive with the first katana.

## Backlog steps 12 and 15
- **Step 12, each chapter's named combo** (`HeroController.ChapterCombo`):
  - It is taught once, by a banner at the chapter's first fight.
  - It lands 50% harder on that chapter's boss, marked ★.

  | Chapter | Combo |
  |---|---|
  | Warehouse | BOXER'S FOUR |
  | Street | DUTCH TWO-AND-LOW (the Driver is a boxer: chop his legs) |
  | Home | CLOSE QUARTERS (the narrow rooms) |
  | Backyard | COUNTER (make the Handler miss, then the overhand) |
  | Fortress | TIMBER (the Warden) |

- **Step 15, tuning that needs no phone:**
  - The read words fade to a mark after three uses of that read.
  - PINNED counts an oil drum behind him.
  - A prop in hand is put down when he walks onto a weapon.
- **Parked:** step 13 (knife and rod controls) and step 14 (the book / evidence story, which needs your brief).

## Backlog step 13: the rod and the knife on the weapon grammar
- **The rod (the pipe):**
  - Held two-handed like the katana, it gets its guard, its walk and its swipe-along-the-line swings, blunt.
  - The level sweep catches everyone in reach (CLEARING THE ROOM); the overhead floors a man.
  - It wears out (PipeUses). No scabbard, so no iai.
- **The knife:**
  - A swipe is a one-handed slash along its line: level = across, down = the hammer stab, up = the rising slash, away = the retreat.
  - A tap still stabs, or throws at a man far off.
  - A killing slash cuts him down like the katana's.

## The katana: bright, shiny, cinematic
- **The blade:**
  - polished steel from spine to edge (`SwordFx`)
  - a soft additive halo along it, brighter as it moves
  - a glint that runs from the guard to the tip and flares there as a star: when it's taken, drawn, kills, parries perfectly, at the pass's sheathing click, and now and then on its own
- **The ribbon of light** behind the blade now shows on every katana cut, parry and pass (a traversal had been putting the trails out).
- **The cuts, staged for the screen** (`v4_katana.cut`):
  - a small dip before, up to the peak and held a beat
  - the stamp and the cut
  - the follow-through carrying on past
  - the body settling low and still (zanshin), then back into the guard
- **The flow:** once a cut has landed, a new line cancels the follow-through, so kata still flow at speed.
- **After a killing cut:** zanshin, then the chiburi flick (with a glint), and a small push-in of the camera on the kill.

## Review fixes (an independent read of the katana, duel and fortress code)
1. **Pickups:** knife, pipe and gun pickups were never used up (my katana hook had captured the `else return`). They are consumed again.
2. **Men placed on stairs:** `FloorAt` now reads the stairs' heights too. Men placed on a flight (the wall tower, the tower stair) had dropped through the world, and the level could never be cleared. The hero's start at the tower stair is on the hall's floor.
3. **The red line:** it can't outlive a wind-up (1.6 s), and it is hidden when the man is taken hold of (a killing cut, the pass, the clinch, a takedown).
4. **The Kata of Three:**
   - Voss and the hero are put a blade's length apart before the lines, so each line can be met.
   - It stops if the hero falls.
   - A met line moves straight on to the next.
5. **The sheath:** walking off unsheathes the katana. Before, after the pass he couldn't walk until he swiped.
6. **The photograph:** it can only be looked at once the gallery is clear (no cutscene mid-fight).
7. **The pass:** an interrupted pass lets go of its men.
8. **Headroom:** the fortress's headroom is raised over the observatory (jumps there were clamped).
- **The Warden:** if he fails to spawn, the hero is released.

## Fix: no controls after picking up the katana
- **The bug:** picking the katana up runs the pick-up clip, and the "katana taken" hook replaced it mid-way with the looping guard. A loop never finishes, so he stayed in the pick-up for good and every input was ignored.
- **The fix:** the guard now plays only if he's idle.
- **The safety net:** a one-clip move (a traversal) whose clip has become a loop, or that runs 1.5 s past its clip's length, ends by itself. Nothing can hold him like that again.

## The rod, its own moves (it's a club, not a sword)
**The clips** (`tools/blender/v4_rod.py`):
- `rod_guard`: cocked on the rear shoulder, side-on, the weight back.
- `rod_walk`: the guard while stepping.
- `rod_swing`: the big level swing, hips then chest then arms, round over the lead shoulder.
- `rod_overhead`: up, held, down with the whole back, ringing off the floor.
- `rod_rising`: from low behind, up under the jaw.
- `rod_shin`: low through the shins (his leg goes).
- `rod_jab`: the butt end into his belly (he folds).
- `rod_spin`: the full turn, everyone in reach.

**The controls:**

| Gesture | Swing |
|---|---|
| → or ↘ | the big swing |
| ↓ | the overhead |
| ↑ ↗ | the rising swing |
| ↙ ↖ | the shins |
| ← | the retreat |
| Tap high | the jab |
| Tap low | the shins |
| Hold on yourself, let go | the full turn |

**How it lands:**
- The swing and the turn catch everyone in their arc (two or more: CLEARING THE ROOM). Hits are heavy, with hit-stop and shake.
- A landed swing can be cut short into the next.
- It still wears out (14 swings).
- The reads chain off it: the jab folds a man (then the overhead), the shins buckle his leg.

## Chapter 6 glitch pass
- **The barbican:** the level now stops at the moat's edge; men knocked into the moat had made the fight unfinishable.
- **The tower stair:** the fight stays this side of the broken steps until the jump.
- **Falls:** anyone who falls out of a level is dealt with. A man is finished off; the hero is put back on the floor with a small hit.
- **Between levels:** walks replace the pops (wall walk → wall tower → courtyard, gallery → hall).
- **The chandeliers:** each one that falls takes the nearest hanging one with it (no twin left hanging).
- **The set:**
  - The hall's table, benches and the Warden's chair are behind the lane (the table is no longer a floor).
  - The gallery stair and the stable roof are open treads over the floor below.
  - The telescope is behind the lane; the retaining wall's end is out of the road; the hay bale is above head height.

## The training ground (chapter 1, the three men at the shutter)
INSTINCT is now played, not directed. The three men are sparring partners, and every bare-handed move is a lesson.

**The lessons (20, in seven groups):**
- Basics: walk and run, jump, pick your man.
- Strikes: punch, kick, to the body.
- Strings: BOXER'S FOUR, KICK STRING, your own string.
- Read him: under the guard.
- Defence: parry, slip and counter.
- Clinch: grab him, throw him.
- From far: rush in, running attacks, sidestep the bull.
- Tricks: crossfire, silent takedown, throw something.

**How it teaches:**
- A card at the top: the group and lesson number, the move's name, the gesture in plain words, a tip (and the keys on a desktop), rep dots, and a progress bar for the whole set.
- A ghost finger makes the gesture where the game reads it (the high/low line is marked). It shows for the first seconds, then again whenever he goes five seconds without landing anything.
- A rep pops a dot. A finished lesson stamps GOT IT, then the next card slides in.
- Lessons that need the men somewhere (a man far off, one behind him, one with his back turned) dip the picture for a breath while everyone takes their marks.
- SKIP and FREE PLAY sit beside the card.

**The men:**
- New Enemy flags: `Sparring` (can't die, can still be held and thrown), `HoldFire` (no swings), `Keep` (stands his mark).
- Training cues: `ChargeAt()` for the sidestep and `ForceGuard()` for the read.
- The hero can't die here either (`HeroController.Sparring`). Both sides heal when worn down.

**Free play:**
- All three come at him.
- A checklist down the right lights each move as he lands it; a row tapped replays that lesson.
- CONTINUE STORY makes it real: the knife comes out of his belt, the men fight to the finish, then the memory as before.
- Once seen, later visits open straight in free play. A defeat in the real fight retries straight back into it.

**Detection:** new hooks `HeroController.Landed` (clip, string name, low tap), `WaveDirector.Styled` (every style label), and `Tell("far_<move>")` for every far move. The old directed duel (StoryDuel) is no longer in the flow.


## The rush, rebuilt (the blitz)
The old rush was up to four separate 1.1 m hops, each restarting its clip (choppy and slow), and it never struck when it arrived.

Now a swipe at a man 3–8 m off is one unbroken burst:
- **The launch:** from his stance to full speed (5.4 m/s) in a tenth of a second.
- **The burst:** `rush_burst`, a looped pair of explosive bounds behind a tight guard, chin down, feet never crossing; the root is carried at the clip's pace, with a footstep on every bound and motion trails.
- **The strike:** a stride out, the last bound becomes `rush_strike`, a cross with the whole run behind it. It lands on him wherever he stands (16 damage, he stumbles back, RUSH IN!).
- **Chaining:** after the blow, a swipe at the next man far off rushes again.

## The training ground, redesigned: watch, then your turn
Reading a card, understanding it and copying it was too hard. Each move is now two beats with almost no text.

**WATCH**
- The men take their marks and the game plays the move itself.
- A finger appears and makes the gesture, and that finger is the input. `GestureInput.Demo` turns off real touches; two virtual fingers (`GestureInput.Sim`) go through the very same gesture code.
- So what you see the finger do (tap high, swipe at him, hold to run, swipe down and keep holding, a second finger tapping his back) is exactly what moves the hero.
- Along the bottom, each step is a little landscape phone screen showing where the thumb goes, with the current step lit and a 2–4 word caption.

**YOUR TURN**
- Back on the marks. The demo's finger, recorded, replays as a faint ghost at the start and whenever you're stuck (long waits shrink in the replay).
- The steps stay along the bottom and dots count the reps. GOT IT, then the next move.
- WATCH AGAIN (it pulses if you're stuck) replays the demonstration; TRY IT NOW cuts a demo short.

**Robustness:** if a demonstration doesn't come off (a man moved), it plays once more.

**Options weighed:**
- Picture-in-picture clips: need a second camera rig, and show a stock situation rather than yours.
- Text plus a decorative ghost (the first version): too much reading.
- The live scene played by a real virtual finger: **chosen**.

The lessons are now 21: flying knee and slide tackle are separate.


## Training ground: PREV / NEXT, and a readable swipe
- **PREV / NEXT:** beside the lesson (under WATCH AGAIN), to go back and practise the previous move or move on. FREE PLAY sits under them.
- **The swipe, made readable:**
  - **The path first:** before the finger moves, a rail appears from where the swipe starts to where it ends, with chevrons marching along it and a red arrowhead at the end. In slip and sidestep, the path shows while waiting for his swing or charge, so you see what's coming.
  - **The sweep:** the finger presses and sweeps fast off the mark, easing at the end, over 0.3 s instead of 0.2.
  - **The streak:** behind the finger, a thick white streak with a red core, thinning and fading back to where it began. A ripple marks the release.
  - **The ghost:** your turn's ghost replays the same path and streak.

## Spear and head scissors: rebuilt, deliberate, taught
**Controls (story mode, bare hands):**
- **SPEAR:** swipe *flat* at a man two steps off (1.5–3 m). You go low, through his waist.
- **HEAD SCISSORS:** swipe *up and across* at a man close by (0.6–2.3 m). You go high, onto his head.
- **Unchanged:** a straight-up swipe is still the jump, and a diagonal swipe with no man close is still the jump that way.

**Animations:** both are hand-keyed pairs for the V4 body (hero and victim on the same timing), in `tools/blender/v4_far.py`.
- **spear / spear_v:** the level change, the shoulder through his middle with the arms round his thighs, driven off his feet, both slammed down; up onto a knee over him.
- **head_scissors / head_scissors_v:** the load and leap, sat on his shoulders with the legs locked round his head, thrown back into a walkover with the hands planted. His head is whipped down and he somersaults forward over the hero onto his back, 1.3 m behind. The hero rolls over onto his feet and turns to face him. The torso angles climb past 360°, so it's one full turn.

**Runtime:**
- Both run on the grapple system (`GrappleMove`, from range). A new `closeAt` field closes the gap by the moment of contact, not the slam.
- The old code-driven scissors and its dice rolls are now arcade-only: in story mode the air tap is always the flying kick, and a low tap on a dazed man is always the side kick.

**Training:** SPEAR and HEAD SCISSORS lessons sit after THROW HIM (23 lessons; the saved progress key was renamed). The HUD's MOVES card is updated.

## Training ground: glitch review and fixes
I traced every lesson against the systems it uses, then had an independent review.

**First pass:**
- **Swipes went to the wrong man:** the idle men stood within rush range (3–8 m), so a swipe away (the slip, a mistimed sidestep) rushed one of them. They now stand far off on the right, beyond 8 m.
- **PICK YOUR MAN:** any tap on a man now counts (tapping the same man twice used to count once). The target is no longer behind another man.
- **THROW HIM:** a swipe toward him in the clinch is the O-SOTO-GARI reap; it now counts (any throw from the hold counts).
- **Strings broken at random:** the man's guard is held down during strike and string lessons, so random read counters no longer cut a string. Sparring men are kept at full health, so damage never piles up into finishers or knockdowns.
- **Timing:**
  - The demo finger only takes time to move when it actually has to (it always spent 0.32 s), so parry and slip are no longer late.
  - String taps are spaced to the input buffer.
  - The sidestep starts as the charge begins.
  - The takedown man starts closer, so the creep takes about 2.5 s instead of up to 5 s.
- **TO THE BODY:** one rep per setup, since the first body shot pushes him out of close range.
- **Stray input:** TRY IT NOW took the demo fingers away cleanly, without leaving a stray tap or swipe.

**From the review:**
- **Button areas flipped (the worst bug):** the areas that keep a tap on a button from also counting as a gesture were stored upside down (GUI space, not screen space). They ate the demo's low taps (KICK, TO THE BODY, the strings, UNDER THE GUARD, SLIDE TACKLE), and real taps on the buttons also punched. Story buttons now use `GestureInput.BlockGui` (flipped to screen space, in their own list the story clears, so the HUD can't race it). The chapters' choice buttons and the recap's SKIP had the same bug and are fixed too.
- **CROSSFIRE:** its 16 s cooldown is off while sparring; the demo used to spend it before your turn.
- **Props:**
  - Each setup clears bottles left on the floor and empties everyone's hands.
  - Men told not to swing no longer throw props.
- **SIDESTEP:** a charge that ends without the sidestep puts everyone back on their marks (no more getting stuck).
- **Pause:** the training ground waits while the game is paused (timers, demo).
- **Small fixes:**
  - A tap made earlier in the story no longer ticks PICK YOUR MAN.
  - WATCH AGAIN gets a fresh retry.
- **Game-wide, the string rule:** a step-in stops at 92% of the punch's reach (a jab: 0.87 m), which was inside the 0.9 m "inside" line. So the second tap of a string turned into an inside shot, and BOXER'S FOUR (this chapter's combo) broke. The inside line is now 0.8 m: elbows and liver hooks stay inside, step-ins stay outside.

## Training ground: only the men the lesson needs; tap pads
**The men:**
- Each lesson lists its cast:
  - one man for most lessons;
  - two for PICK YOUR MAN and CROSSFIRE;
  - none for RUN and JUMP;
  - the one on watch for the takedown.
- The others step back into the dark during the dip. They are switched off, so no tap, auto-target or lock can go to them.
- Every dip also clears the hero's target. The old lock from PICK YOUR MAN had been pulling later lessons' strikes, and the demos, toward another man.
- FREE PLAY brings all three back onto their marks, swinging.

**Tap pads:**
- Two big pads on the man's side, on the arc a thumb sweeps from the bottom corner:
  - LOW: 20% up, 0.32 × the screen height in from the edge.
  - HIGH: 60% up, 0.14 × the screen height in from the edge.
- One rock of the thumb mixes high and low. Both are clear of the high/low line, the edge and the buttons.
- The pad the step wants is lit: a pulsing red core, rings breathing out, and its quarter of the screen faintly tinted (the whole quarter works; the pad is the sweet spot). The other pad is quieter.
- A dashed line marks high and low on that half.
- A real tap pops the pad it hit.
- The demo finger taps exactly on the pads.

**Game-wide rule, simplified:** high or low is decided by the same line for every tap, including a tap on a man. Tapping him also targets him; there is no aiming at head, body or legs. Before, any tap on a man punched, so a low pad over his legs broke high/low combos. (A first version of this fix used his hips as the line; it was replaced, since two rules for one tap confused things.) With a bottle or a knife, the tap on him is still the throw.

## Whole-game review: gameplay fixes
Two independent passes (story, gameplay flow), each finding checked against the code. The story corrections are in docs/story/story_v2.md. Gameplay:
1. **Chapter 6 could not be finished.** The fall safety ignored the stairs. The Wall Walk is entered at the foot of its stair, 7 m below the walk, so the hero was hurt and teleported every frame until he died, and the retry looped. The Wall Tower's swordsman died as he spawned. The cutoff now counts the level's stairs too, and a fall that kills no longer revives him at 0 HP.
2. **Chapter 1's ending:** the Foreman's crane men, if still up, could beat the frozen hero through the ending (and a K.O. there restarted at the shutter). They now drop as it starts.
3. **PLAY AGAIN** started chapters 3, 4 and 6 at their bosses (checkpoints left over). It's now a new run from the top.
4. **The HUD was hidden** in the last two Kessel fights (after the Warden). Health and K.O. show again.
5. **Chapter 4's question** ("did you find Mama?") could come up over the next fight, its buttons eating attack taps. It now waits until nobody's up, and he stands still to answer.
6. **Voss's Kata** replayed over the K.O. if he killed the hero mid-Kata. Fixed.
7. **The walk-out's clear-sound flag** leaked into later scenes (no slow-motion pitch drop). It's reset at every story start and at the menu.
8. **The Driver's car** could hit a hero standing behind its start with no dodge prompt. It only hits after its prompt now.

## The training ground, rebuilt: watching vs playing, freeze frames, big swipes
**Telling them apart without reading:**
- **A finger only appears when the game is playing.** Your turn has no ghost finger at all.
- **WATCH looks like a cutscene:** cinema bars, darkened edges, a pulsing red WATCH mark in the bottom bar. A real touch during it pulses the bars red: "watching · your turn is next (or TRY IT NOW)".
- **YOUR TURN is handed over:** the bars snap away, a big YOUR TURN stamp, a red flash round the edges, a sound and a buzz. Red corner brackets then stay on screen for as long as you're in control.

**Your turn, guided (the first rep):**
- One control at a time, big, where it's made.
- When you make it, the move plays. When the next input is due, the world freezes (time scale 0.005) and shows the next control. Your gesture is held while frozen (`GestureInput.Capture`) and checked. If it's right, time resumes and it goes in (`Inject`) as if made then. A wrong one shakes the guide and buzzes.
- Timing moves freeze at the moment: the parry and the slip at his swing, the sidestep at the charge, the knee and slide two steps out, the takedown when you're behind him, the throw once the bottle is in your hand, strings between taps, the throw sequence between grab, knee and throw. A timing step shows "WAIT FOR IT..." quietly until its moment.
- Later reps are "again · on your own": the guide still shows, but no freezes.
- If all the controls were made and the move didn't come off, they reset and you go again.

**The guides:**
- **Swipes:** a wide track from start to end, a big red arrowhead past the end, chevrons marching inside, a glowing comet sweeping along it with a long tail, and rings at the start calling the thumb. A made swipe flares along its track, and your own finger draws a bright streak.
- **Holds:** a HOLD disc with a filling ring and chevrons streaming the way he'll go. The crouch: a down track ending in a hold ring.
- **A man to tap:** a pulsing reticle.
- **Taps:** the HIGH/LOW pads.
- The demo and your turn use the same positions, so they look identical.

**Gone:** the ghost replay on your turn (it looked like playing while you were watching).

## ARM BREAKER and TAKE HIS BACK
These two lessons replace SLIP AND COUNTER in the training ground. The slip itself still works in fights.

**ARM BREAKER:** as he swings, **hold on him**. His punch is caught at the wrist, his arm pulled across, and he folds over it. Then:
- **flick down:** ARM BAR. The weight goes onto his locked elbow and drives him face-first into the floor, a knee on his back.
- **swipe:** ARM THROW. Over the shoulder with the arm locked, landing behind you.
- **tap:** ARM BREAK. A forearm driven up through his locked elbow, and he reels away clutching it, dazed.
- Hold too long without a move and he twists free.

**TAKE HIS BACK:** as he swings, **swipe at him**. This replaces the old slide under his swing. You duck under his hook, pass his armpit and come out behind him, pivoting into a rear waist lock. Then:
- **swipe up:** GERMAN SUPLEX. Lifted, the bridge, and he goes over the top onto his neck behind you.
- **tap:** a kidney shot, keeping the hold.
- **swipe:** shoved away.

**Animations:** all hand-keyed V4 pairs, in `tools/blender/v4_far.py`. That covers arm_catch, arm_hold (a loop), armbar_drop and arm_break. It also covers duck_behind, back_hold (a loop), back_kidney and german_suplex. The arm throw reuses the shoulder throw.

**Runtime:**
- The clinch gains hold kinds: Neck, Wrist and Back. In the back hold, the man is pinned half a step in front, **facing away**.
- A press held 0.12 s on a man who is swinging sends HoldOn, and the hero catches if he can.
- While holding a man, a slow swipe down never becomes a crouch (`GestureInput.HeroHolding`).

**Training:** both lessons freeze at his swing for the first control, then again for the finish.

## SKIP, across the whole story
While a scene plays by itself (the hero locked, no prompt waiting), two buttons sit bottom right:
- **SKIP ›** skips this scene only. The shot in progress jumps to its end, so everyone lands where it leaves them, the line being spoken is cut, and the story goes on to its next scene. **A tap on the right half of the screen does the same.**
- **TO PLAY »** runs to the next moment the player has the controls (a prompt to make, or the hero free). The scenes run through behind a black SKIPPING card, silent (audio muted, lines not spoken). In the opening it goes straight to the walk, as the old SKIP did.

**How it works:**
- The shared timing helpers end their wait when `SkipNow` is true: Hold, RealWait, Cut, Move, HoldFor, PuppetWalk, the fades and WoLerp.
- The clock-driven sequences jump to the next beat their `At()` checks are waiting for: the opening, the breach, the escape, the memory, the walk to the hall, and the walk-out's event list.
- Nothing that waits for the player is skipped: the HOLD/MASH/SWIPE/choice prompts, the bank's tap beats, the Kessel broken-stair jump, the Driver's car dodge.
- Skip never shows during fights, the training ground, the end card or the recap (which keeps its own SKIP).
- The old chapter 1-only SKIP is replaced.

## Standing still: relaxed unless there's a real threat, and a calm guard
- **The guard only under a real threat.** That means someone attacking, winding up or charging within 6 m; a man up and fighting within about 3 m; or he has just struck or been hit (1.6 s). Otherwise he stands easy (`idle_alone`: loose hands, weight shifting, looking about).
- **Who doesn't count:** men who are down, unaware, held, standing off or sparring with orders not to swing. Before, any enemy within 6 m, whatever he was doing, kept the hero in a boxing guard.
- **The guard idle no longer looks like stepping in place.** The rear heel's rise and fall and the weight rock are gone. Both feet stay planted; only the breathing and the hands settle.

## SKIP in the intro, and from beginning to end
- **The intro had no visible SKIP.** The buttons were drawn early, and the opening's cinema bars and fades were drawn over them. They're now drawn last, over everything, in every chapter.
- **Scene phases always count as scenes,** whatever the hero's lock says: the opening, the breach until the men are let go, the memory, the walk to the hall and chapter 1's ending. So SKIP ›, TO PLAY » and the right-half tap work from the first frame of the game to the last. They still step aside for every prompt the player has to make.

## SKIP takes the whole scene; story walking
- **SKIP took only the dialogue.** The scenes are built from several short shots, plus chapters' own timing loops (the bank alone has a dozen). SKIP ended one shot and cut the line, so the animation carried on. Now:
  - Every story timer runs on one story clock, `StoryDt`; the training ground, the recap and the subtitles stay on real time.
  - **SKIP ›** (or a right-half tap) races the story at 30× behind a quick black dip, silent, until the **next line of dialogue** starts (or the player gets the controls). That line then plays normally. One tap, one scene.
  - **TO PLAY »** races the same way to the controls.
- **Running on the spot.** A tap with nobody near steps the hero toward it. In a story walk with tight bounds (the bank) the step's goal could sit past where he can go, so he ran into the limit forever. A step now stops when it's blocked.
- **Story walking.** With nobody fighting within 12 m (and outside the training ground), holding makes him walk calmly, never a jog or a run with the arms up. He's never faster than the story's own pace for that walk.
- **Walking on the spot (bank street, the walk to the doors).** Holding a direction while something stops him (the edge of where the story lets him go, anything in the way) used to keep the walk cycle playing in place. Now, once he's been held still for a moment, he stands in his idle and walks on as soon as the way clears. A story walk that's held short of its mark finishes there and the scene goes on ("Morning, sir."), so it never waits for ever.
- **Story puppets aren't fighters.** The bank guard, the clerk and anyone else a scene moves by hand no longer count as a threat: they don't put the hero in his guard, turn a calm walk into a jog, or stop him relaxing.
- **Pause, always.** The pause button is now on screen for the whole game: through every scene that plays by itself, the opening, the boss's entrance and finale, the rampage's start and the victory. It's drawn above everything else (the story's bars, blacks, cards and SKIP buttons), so nothing can cover it. Pausing a scene really stops it: the story's clock stands still (`StoryDt` is 0 while paused), the line being spoken waits on screen, and the opening, boss and victory cinematics hold too. P or Esc pauses on a keyboard; leaving the app on a phone pauses as before.
- **Standing still means still.** Let go of the walk and the hero stands: `idle_alone` (his stand when no one's fighting) used to shift his weight foot to foot with the heels lifting, sway the hips, roll a shoulder and flex a hand. On a phone that read as hands and legs still moving after he'd stopped. It's now a quiet stand: feet planted, hands hanging still, only the breath and an occasional small turn of the head (under 1 cm of travel anywhere in the loop). The FBX is rebuilt.
- **Never a walk on the spot (the hard rule).** Last thing every frame, the hero's real movement is checked. If a walk or run cycle is playing but he hasn't moved (under 0.15 m/s) for 0.12 s, he's put into his standing clip. That holds whatever started the cycle: the input let go, a wall, the edge of a story walk, or a scene that began a walk and stopped moving him. It works alongside the walk loop's own blocked check.
- **Footwork on guard.** In a fight (his guard up), the first steps either way used the street walk: the arms dropped out of the guard into a loose swing and snapped back, which read as him being hit. Now, for the first 0.9 s of a press, he moves like a boxer at 1.5 m/s, always facing the nearest man within 4.5 m:
  - **Toward him:** `advance`, a step-drag with the guard up. Stepping into him still takes hold.
  - **Away from him:** the new `retreat`. The rear foot reaches back on its ball, the lead draws after it, he never turns his back, and the guard never drops.
  - Held longer, he breaks into the run as before, turning away if he's leaving. Both clips are covered by the "never a walk on the spot" rule. The FBX is rebuilt (283 clips).
- **Walking with the pipe.** It looked bad for three reasons:
  - **A shuffle for every distance.** The old `rod_walk` was the boxer's step-drag shuffle.
  - **A jolt on every start and stop.** It used the fist-guard stance, so he twisted out of the pipe stance each time.
  - **Sliding feet.** He moved at 1.4 m/s while the clip stepped at most 1.05 m/s (its playback speed was capped), so the feet slid and the steps looked frantic.

  Now:
  - **`rod_walk`** is a real heel-toe walk at 1.4 m/s. The pipe rests back on the right shoulder in both hands, riding each step, and the clip plays at the speed he moves, so the feet don't slide.
  - **In a fight** (for the first 0.9 s of a press), he uses step-drags in the pipe's own stance, facing his man: new `rod_step` in and `rod_back` out, at 1.2 m/s. The stance matches `rod_guard`, so starting and stopping don't jolt.
  - **Easing.** The walk eases out of the stance (0.25 s).
- **Stopping with a weapon.** Every stop in the walk loop played the fist idle, so with the pipe (or katana, sword or gun) he dropped into the boxing guard and later snapped into his weapon stance. Now it's always the idle that matches what's in his hands. The FBX is rebuilt (285 clips).
- **Moving with the katana, its own way** (not the pipe's, not the boxer's):
  - **Travelling: the swordsman's walk** (`katana_walk`, 1.3 m/s, played at the speed he moves).
    - He stays upright and level: the head never bobs, the hips glide, and the feet skim the floor.
    - The drawn blade is carried low in the right hand along the thigh, its point trailing down and back above the floor and drifting a little with the stride.
    - The left hand rests at the left hip where the scabbard would be.
    - The old version was the boxer's shuffle in the fist stance, played too slowly, so the feet slid.
  - **In a fight: okuri-ashi in chudan** (new `katana_step` in, `katana_back` out, 1.3 m/s, for the first 0.9 s of a press).
    - The front foot slides first going in, the rear foot first going back, and the other follows to the same gap.
    - The feet never cross, the hips stay level, and the point never leaves his man's eyes.
    - The point presses forward a finger's width as the front foot lands going in (seme), and lifts a touch going back.
  - **Stopping:** the blade comes up from the low carry into the guard over 0.3 s. The FBX is rebuilt (287 clips).
- **The pipe, v2** (`HeroPipeV4.cs`, `docs/design/pipe.md`). Rebuilt around three ideas:
  - **The swipe is the pipe's path.**
    - **Where:** a swipe started in the lower part of the screen goes for the legs, the game's one high/low line. This replaces the old "low and away".
    - **How fast:** swipe speed sets power, from ×0.85 to ×1.2.
    - **New swings:** the chop (↘, drops his guard) and the backhand (← straight after a swing).
    - **Ground smash:** the overhead finds a man on the floor (PUT DOWN).
  - **Keep it swinging.**
    - **Flowing:** a swipe made as the pipe comes through flows, cutting the follow-through short, up to four deep. Each step adds +15% damage and +7% speed, a hotter whoosh and splash, and a heavier hit-stop and shake.
    - **Buffered:** early swipes are held, not lost.
    - **Combos:** chains that follow the pipe's momentum pay: FIGURE EIGHT, WINDMILL, SWEEP AND SMASH, UP AND UNDER, FOLD AND DROP, STEP AND SWING.
    - **Missing costs:** a big miss outside the flow slows the recovery.
  - **Hit the hand that hits you.** Landing on a man mid wind-up or mid-swing INTERCEPTS him: his blow is gone, he reels for 1.4 s, and it does ×1.3 damage, with a crack and slow motion. This is the pipe's defence against ordinary men.
  - **Also:**
    - **Blunt after-effects:** the chop, sweep and butt-end leave him staggered (`Enemy.Stagger`).
    - **The full turn:** the hold winds up for real (`rod_coil`). Charge builds over 1 s (22 → 37 damage, a spark and creak when full). Letting go, dragged or not, is the turn (`rod_unwind`).
    - **The back-hop:** swipe away plays `rod_evade`, not the katana's clip.
    - **Wear:** 14 HITS, and misses don't count. THE PIPE IS BENDING at 4. The last blow is LAST SWING (×1.5, knocks down, slow motion), then THE PIPE GIVES OUT.
    - **Pickup:** picking one up shows a one-line banner explaining it.
  - **Clips:** five new (`rod_backhand`, which starts exactly where the forehand leaves the pipe; `rod_chop`; `rod_evade`; `rod_coil`; `rod_unwind`). The FBX is rebuilt (292 clips).
  - **Test checkpoint:** TEST · the pipe.
- **The katana, v2** (`HeroSwordV4.cs`, `docs/design/sword.md`). The sword is precision and lethality, where the pipe is momentum.
  - **Hasuji (the edge).** The swipe's straightness (`GestureInput.CutWobble`) is the edge's alignment.
    - **Straight and fast:** CLEAN, ×1.25. A kill reads CLEAN CUT.
    - **Wobbly:** THE EDGE TURNED. It glances (×0.6) and never kills.
    - **Slow:** ×0.85.
  - **Debana.** A cut in the first 45% of his wind-up cuts an ordinary man down outright (a boss: ×2). Later, or mid-swing: CUT HIM OFF (×1.3, he reels). This gives the sword a real skill against ordinary men.
  - **Saya no uchi.** Drawing from the sheath as he winds up or swings cuts him down (a boss: ×3). The draw becomes a counter-stance.
  - **In one breath.** Cut-downs within 1.3 s of each other chain: TWO / THREE IN ONE BREATH, more points, deeper slow motion.
  - **Also:**
    - The Kata of Three needs three different lines; repeating a line is what swordsmen punish.
    - Early swipes are held until the blade lands, never lost.
    - Rising-line kills fall on their back (new `cut_down_back`).
    - Voss memory lines teach the edge, debana and saya no uchi the first time.
  - **Build and test:** the FBX is rebuilt (293 clips). New test checkpoint: TEST · the katana vs ordinary men.
- **Skip takes the sound with it.** While a skip ran, everything was muted, but nothing moved the score on. When the sound came back, the music was still in the skipped scene: mid-crossfade, or a scored cue (like the walk-out's) playing from where it was. One-shots started during the skip (risers, drones, delayed hits) also rang on afterwards. Now:
  - **During a skip:** `Sound.Skipping` starts no one-shots, and the score's crossfades land at once.
  - **When it ends:** `Sound.SkipEnd` stops every sound still ringing and cancels queued `PlayLater` sounds. The score jumps forward by the story time skipped: loops wrap, and a cue that would have ended has ended. Volumes snap to where the fades would be.
  - **The opening's own jump to the walk** also stops the opening's sounds.
- **Every trained move has somewhere to happen.**
  - **Lookouts** (`StoryLookouts.cs`): a man on watch with his back to the hero, posted at the start of three fight zones. While he's unaware, the zone's other men wait. Take him quietly (crouch, creep, tap his back) or he turns and the fight starts.
    - **The Street**, under the railway: when the train passes overhead, its roar covers footsteps (`Enemy.CoverUntil`), and the train's flinch no longer breaks a man's watch.
    - **The Home**: a man searching the living room.
    - **The Park**: a man watching the van in the car park.
  - **The Home** gets a pipe man on the landing (he drops it) and four more things to throw: a kitchen bottle, a houseplant, a wrench under the stairs, a plant on the landing.
  - **The silent takedown** can now happen in five of the six fight chapters, and the pipe in all of them.
- **Letting go of a picked man.** There was no way to drop a target once tapped, short of him going down, fleeing or being left 16 m behind. Now the pick lets go when the hero turns away from him:
  - a strike (tap) to the other side;
  - walking away from him for over 1.2 s. The first steps of a back-step while still facing him don't count, so a tactical retreat keeps the pick.

  His red brackets open out and fade (0.35 s), so it's seen to go. Tapping another man still switches straight to him.
- **Weapon training (chapter 1's ground, for testing)** (`TrainingWeapons.cs`).
  - **Lessons:** 9 new, in the same WATCH / YOUR TURN form, after the 24 bare-hand ones.
    - **Pipe:** THE SWINGS, FIGURE EIGHT, INTERCEPT, THE FULL TURN.
    - **Sword:** ONE LINE, THE SWALLOW, DEBANA, SAYA NO UCHI, THE PARRY. For the parry, partner 0 fences: a blade in hand, his cuts as red lines.
    - **Gestures and demos:** new gesture kinds for weapon swipes (at, away, down, up, diagonal, drawn low, along his line), holding on yourself and drawing out. Each has its phone icon, big guide, match and demo.
  - **Free play:** FISTS · PIPE · SWORD chips put the weapon in his hands (`HeroController.TrainWith`). The MOVES list and LESSONS button follow what he holds.
  - **Training rules:** the pipe doesn't wear while sparring. CONTINUE STORY returns him to bare hands.
  - **Saved progress:** a second slot (`training_mask_v3b`) for lessons past 31. Bare-hand progress is untouched.
  - **Debana fix:** debana is now judged when the cut is begun, not when it lands. The blade takes a quarter of a second to arrive, longer than the first half of most wind-ups, so the old rule was nearly impossible in the chapters too.
- **Chapter 1: never seeing outside the shed.**
  - **The cause:** the camera's rule for keeping the frame inside the building measured it at the fight lane. The back wall is 2.6 m further away, where the view is wider and taller, so at full zoom-out the shot poked past the end walls and over the roof, and the lit yard showed through. A minimum-distance floor could also override the walls in a tight room.
  - **The camera** (`CameraDirector.Frame`): the frame is now measured at the back wall (`backZ`, 2.6 m), and at most 0.3 m of the roof's underside shows instead of 1.1 m. The walls win over `minDistance`: in a tight room the camera comes in. In the shed its widest pull-back is about 12 m (was about 16). Men left out of frame get the HUD's edge arrows as before. This applies to every chapter's buildings, since they share the camera.
  - **The outside** (`StoryOutside.cs`): the yard and the city (`SetYard`, `SetCity`) now exist only during the opening's wide shot (SHOT 0), the only shot that looks at them. After that they're switched off, so any glimpse past a wall (a scripted shot, an unusual screen shape) is dark, not a lit set.
- **The rope (chapter 1, the chair), rebuilt to break like rope** (`StoryRope.cs`).
  - **Why it looked like glass:** the rope was hundreds of tiny separate cylinders. When the chair went over, every piece got its own random velocity and flew off alone. The rock that was meant to come with each pull was never kicked either.
  - **The rope now:**
    - **One continuous line per run:** the chest wrap, the wrists' figure-eight, each ankle lashing, the coil and its lead.
    - **Bound:** it holds its shape on the chair, pinned in the chair's own space, so it rocks and tips with it.
    - **Freed:** it's a Verlet chain, with gravity and fixed segment lengths solved 14 times per step. It slides round his chest, hips, the seat and the chair back, and lies on the floor with friction. Steps are fixed in game time, so slow motion slows it too.
    - **The look:** a twisted three-strand line from a procedural texture: round strands, dark grooves, fibre grain, a lay every three diameters.
  - **How it fails, strand by strand:**
    - Each tap of BREAK FREE is a pull. The chair rocks the other way, harder as he gets closer, and the rope creaks louder. The camera leans in on the point that will fail: where the chest wrap bites, nearest the camera.
    - At 40% a strand pops: a tick, a twang, the rope necks there (width curve), and a tuft of fibres springs out. At 75% a second goes and it thins further.
    - At 100% it parts. Slow motion and a close insert. Both ends whip back along themselves at about 7 m/s with splayed frayed tufts, and a puff of matte fibre dust drifts down, tumbling and fading.
    - Then the turns go slack and slide off him as the chair goes over. The ankle lashings stay on the chair legs; his feet slip out.
  - **A skip** past the scene lays the ropes where they'd have fallen.
- **No tap-anywhere skip.** A tap on the right half of the screen no longer skips a scene; only the SKIP › and TO PLAY » buttons do. The last taps of a mash (breaking free of the rope) were skipping the very animation they set off. The buttons also wait 1 s after the player last had the controls before they appear, so a tap still on its way down can't land on one.
- **Walk and run, rethought.**
  - **Controls:**
    - **HOLD** left or right: he walks.
    - **TAP, THEN HOLD** the same side: he runs.
    - The press after a tap counts as a run only if it's held 0.14 s, so quick taps on one side stay a punch string.
    - Keyboard: hold D walks; tap D then hold D runs.
  - **Movement states:** three, each readable at a glance.
    - **The Wick walk** (1.25 m/s, about 138 steps a minute): composed and purposeful. The heel is planted, there's a visible rise over each foot, the chest leads a touch, the chin is a little down, the hands are loose with soft elbows and a natural swing. It's made for the speed it plays at; the old walk was played 45% fast.
    - **Guard footwork** near a man, as before.
    - **One run** instead of the jog and sprint. It starts at 3.4 m/s (quicker than an ordinary man's 2.6) and builds to 4.6 over 0.9 s. It's made at 4 m/s, so playback stays within about ±15%: leaning in, midfoot under the hips, the arms driving at chest height instead of up at the chin.
    - The momentum moves still work: knee and slide above 2.6 m/s, the barge above 4.0 after about half a second of run-up.
  - **Directed story walks** (`ScriptedPace`) move at the scene's own pace: the walk to the bank doors walks, the chase after the van runs.
  - **Camera:** it leads a run by up to 1.8 m, so what he runs into is on screen in time, and settles back when he stops.
  - **Training ground:** RUN, FLYING KNEE and SLIDE TACKLE now teach tap-then-hold. Their demos show it, and the hold guide reads TAP, THEN HOLD.
  - **Preview tool:** the blade shows only for sword and pipe moves. The FBX is rebuilt.
- **Running armed.** With a pipe or sword, tap-then-hold used to only walk: there was no armed run at all. Now:
  - **The pipe run** (`rod_run`, 3.2 → 4.0 m/s; the pipe is heavy): the pipe stays cocked back on the right shoulder in that hand, where every forehand starts, so a swipe mid-run goes straight into the swing. The left arm pumps, the body leans in, and there's a flight phase.
  - **The katana run** (`katana_run`, 3.4 → 4.4 m/s; it's light): the blade trails low behind in the right hand, its point a hand above the floor, and the left arm pumps. A rising cut comes straight out of it.
  - **Momentum:** a swing made running (over 2.6 m/s) carries the run into him, ×1.2. The pipe's is CHARGING SWING, the sword's RUNNING CUT.
  - **Stops and turns:** armed runs don't use the bare-handed run_stop or run_turn, so the grip never jumps.
  - **Build:** the FBX is rebuilt (295 clips).
- **Landing bug fixed.** `land_soft` and `land_heavy` (landing from a drop over 1 m) ended on the ledge-top standing pose, with the hips 1.6 m up. Every such landing finished with the body shooting up 1.6 m before snapping back to idle. Both now stand up on the floor. The FBX is rebuilt.
- **Jumping, rebuilt for the game.**
  - **The standing jump** (`jump`, new on the V4 body): it replaces the first stick figure's clip, which had arms flung overhead and knees to the chest. Now there's a quick dip, a drive with the arms up to the chest, a compact tuck at the top, and the legs reaching for the floor. It's timed to the physics: 15 frames for the 0.51 s in the air.
  - **The running jump** (`jump_run`): retimed from 20 frames to 13, the real 0.43 s, so he no longer lands still in the hang. The arms are opposed as the legs reach.
  - **Landings:** every ordinary jump now lands with weight.
    - **`land_light`:** a short knee soak, then up.
    - **`land_run`:** still holding the run, the lead foot takes it and he runs straight on.
    - **Armed:** the bare-hand landing is skipped so the grip holds.
    - Drops over 1 m keep `land_soft` / `land_heavy` (fixed earlier).
  - **Build:** the FBX is rebuilt.
- **Jumping armed** (`HeroArmedAir.cs`).
  - **The problem:** with a pipe or sword every swipe is a strike, so on a phone there was no armed jump at all. A keyboard jump played the bare-hand clips, so the weapon hand flailed and the other let go.
  - **The leap:** swipe up while running (standing still, swipe up stays the rising strike, so the swallow combo is safe). Both hands stay on the weapon through it: `rod_jump` / `rod_jump_run` with the pipe cocked on the shoulder, `katana_jump` / `katana_jump_run` with the blade raised to jodan.
  - **The air strike:** in the air, swipe down or tap.
    - **FROM ABOVE** (`rod_air_smash`): the pipe overhead and down with the fall. 34 damage, always a knockdown, it rings off the floor, and it wears the pipe.
    - **THE FALLING CUT** (`katana_air_cut`): the blade down through him with the fall. 30 damage, and it cuts an ordinary man down if that finishes him.
    - Either way he's driven down into it and the hit lands with him.
  - **Landings:** `rod_land` / `katana_land`, the knees taking it with the weapon kept in hand. Drops over 1 m use them too.
  - **Keyboard:** W jumps standing or running with the same weapon jumps.
  - **Build:** the FBX is rebuilt (305 clips).
- **Crouch, sneak, silent takedown, reviewed.**
  - **Crouch:** the hands were held out flat in front. Now one hand is low for balance and the other close to the chest: ready, and reads as stealth.
  - **Sneak:** it was 0.55 m/s, which made creeping up on a man tedious on a phone. Now 0.8 m/s, a real crouch-walk: low and level with almost no bob, each foot set down toes first, the hands low and close.
  - **The silent takedown:** the hero's head no longer sits level with the man's. He works lower with his head tucked behind the man's shoulder, and the man's head isn't yanked so far back. The man is also held 16 cm further back in depth, so the two heads never flicker through each other as one half-black, half-white head.
  - **Build:** the FBX is rebuilt.
- **Stealth, armed.**
  - **The problem:** with a pipe or sword there was no crouch on a phone (every swipe is a strike). The keyboard crouch played bare-hand clips, and the silent takedown refused weapons.
  - **The crouch:** a swipe down whose finger then rests a moment (0.2 s) is the crouch; a swipe down that lifts stays the overhead. Slide to creep, as bare-handed.
  - **The pipe:** crouched and creeping with it low at the hip, pointing back (`rod_crouch`, `rod_sneak`). Tap his back: **LIGHTS OUT** (`rod_takedown`), up from the crouch and one short chop to the back of the head. He drops on his face. It counts as a pipe hit.
  - **The sword:** crouched and creeping in gedan, the point at the knees (`katana_crouch`, `katana_sneak`). Tap his back: the **SILENT CUT** (`katana_takedown`), up from the crouch and one rising cut. He's cut down.
  - **Both:** from behind only, a hand's depth back so the heads never merge, a touch of slow motion. The training ground's SILENT TAKEDOWN counts them.
  - **Build:** the FBX is rebuilt.
- **Picking up the pipe and the sword, reviewed and rebuilt.**
  - **The problems:**
    - Weapons hovered 35 cm up, bobbing and spinning like arcade items, while his hand went to the floor under them.
    - At the grab the floor copy vanished and the held one appeared, lined up with his forearm, which pointed into the floor.
    - The clip's second half held the pipe or sword out in one hand, then snapped into the guard.
    - At a run he braked dead to squat.
    - Every weapon vanished after 14 s, including the pipe test's pipes.
  - **On the floor** (`WeaponPickup`):
    - They lie flat and still, with a glint along them every couple of seconds.
    - A dropped one (from a man, or the bent pipe tossed aside) falls from hand height, clangs, bounces once and settles.
    - Placed ones never go; dropped ones fade after 20 s.
  - **The grab:**
    - His hand goes to the grip end: either end of a pipe, always the hilt of a sword.
    - He settles into place during the clip's step.
    - From the grab the held copy starts exactly where the floor one lay and comes up into his grip, turning over the top (`WeaponLift`).
  - **The new clips:**
    - `rod_pick_up`: the squat, the near end up with the far end scraping, both hands, the heave onto the shoulder, ending in `rod_guard` exactly.
    - `katana_pick_up`: one knee, the hilt, the blade rising edge up with a glint, into `katana_guard`.
    - `rod_scoop` / `katana_scoop`: on the run, a dip on the stride without stopping, into the weapon's run.
  - **The swap:** with a bent pipe (4 or fewer left), walking over a fresh one tosses the bent one aside. A different kind is never taken on top of the one he holds.
  - **The test:** a new chapter 1 checkpoint, TEST · picking up the pipe and the sword.
  - **Build:** the FBX is rebuilt (315 clips).
- **Moving on guard near a man (bare hands), reviewed and rebuilt.**
  - **The problems:**
    - The step-drag loops (`advance` / `retreat`, made for 0.7 m/s) were played at 1.5 m/s, more than 2× speed: seven twitchy shuffles a second.
    - The hips surged 12 cm and dipped inside every step; backing off, with the rear foot reaching far, it read as being knocked back by a hit.
    - After 0.9 s of holding he dropped into the casual walk mid-approach, so the hands fell.
    - The fists were frozen against the face, which looked like flinching.
  - **The stalk** (`guard_stalk`, towards him, 1.0 m/s):
    - He walks his man down: a real walk, shortened, knees soft, no bounce, the head level, chin down, the chest leading a touch.
    - The guard is held on the line: the lead fist out at chin height a forearm ahead of the face, the rear fist at the jaw, elbows in.
    - The shoulders turn a little with the stride; every second step the lead hand paws out for the range.
    - It lasts as long as it's held: the guard never drops on the way in.
  - **Giving ground** (`guard_back`, away, still facing him, 0.8 m/s):
    - The body glides back evenly (no lurch, knees kept bent); only the feet work.
    - The rear foot goes back low and short on its ball, and the lead follows as it lands: one flowing step.
    - The lead hand is further out to keep him off.
    - After 1.2 s he turns and walks away.
  - **Smoothing:** both clips play near 1× with eased acceleration and 0.2 s blends. The old `advance` / `retreat` remain for the far-range advance.
  - **Build:** the FBX is rebuilt (317 clips).
- **Moving on guard near a man with the pipe and the katana, reviewed the same way.**
  - **The problems:** the step-drags played at 1.8× (pipe) and 1.6× (katana), and the hips lurched inside every step. With the katana, holding on near a man switched to the walk with the blade trailing low, so the guard dropped mid-approach.
  - **The shared fix** (`v4_far.glide_drag`): the body glides at an even speed and only the feet step; the second foot starts as the first lands, so each step is one movement.
  - **The pipe:**
    - Towards him (`rod_step`, 0.9 m/s): he walks his man down, low and heavy, the pipe cocked on the right shoulder in both hands riding the stride a little, the chest side-on, the head level.
    - Away (`rod_back`, 0.75 m/s): the gliding back-step, the pipe held still.
  - **The katana:** okuri-ashi both ways (`katana_step` 0.9 m/s, `katana_back` 0.8 m/s), gliding and level.
    - Going in, the point presses a finger's width as the front foot lands (seme); going back it lifts a touch.
    - The point never leaves his eyes.
  - **Both:** walking him down the guard holds as long as it's held. Backing off, after 1.2 s he turns and goes. Clips play near 1×, eased in, with 0.2 s blends.
  - **Build:** the FBX is rebuilt.
- **Chapter 1's hall is fought bare-handed.**
  - At the inner shutter he needs both hands to heave it up, so the knife goes into his belt (`PutAwayKnife`).
  - Hall checkpoints, a retry after a defeat in the hall, and the boss test no longer hand him 3 knives.
  - Knives dropped by throwers in the hall can still be picked up.
- **CROSSFIRE redesigned: a two-thumb tap and four moves** (docs/design/crossfire.md).
  - **The control:**
    - Two men on him (one in front, one behind): both thumbs at once, one each side, each HIGH (head) or LOW (legs / body). One tap, not a double.
    - A lone tap is never delayed: the first thumb is held only while the second, already down, lifts.
    - Single taps are plain strikes now (before, any tap with two men near fired the cinematic).
    - Keys: A/D/Z/X pairs.
    - The cooldown is 16 → 10 s.
  - **The four moves:**
    - **HIGH + HIGH, THE CROSSING** (kept).
    - **LOW + LOW, BOTH KNEES** (new): stamp and mule kick to the knees, then the knee to one face and the heel to the other.
    - **front HIGH + back LOW, BOTH AT ONCE** (new): the cross and the back kick on the same frozen frame; one falls like a tree, the other folds onto his face.
    - **front LOW + back HIGH, ONE INTO THE OTHER** (new): back elbow, liver hook, o-goshi throw into the other man.
  - **Debated and dropped:** a 360° floor sweep (kung fu, not Wick, a blur at phone size); banging their heads together (impossible with him between them).
  - **The training ground:** four CROSSFIRE lessons with two-finger demos. Saved lesson progress is reset (new key) because the lesson list changed.
  - **The test:** a new chapter 1 checkpoint, TEST · CROSSFIRE: pairs of men, no cooldown.
  - **Build:** the FBX is rebuilt (326 clips).
- **CROSSFIRE in every chapter.**
  - **The move:** it already worked in every chapter's fights (every chapter runs on the V4 body and the story combat), bare-handed or with the knife.
  - **The pincer** (`StoryCrossfire.cs`): men mostly come from one side, so in any fight, in any chapter, they now box him in deliberately. With two or more on him, one is told to go round (`Enemy.PincerNext`), and his mates call it ("Get behind him!", "Box him in!"...). The first time is about 5 s into a fight, then every ~25 s of fighting, and only while CROSSFIRE is his to use.
  - **Armed:** with a pipe or sword there is still no CROSSFIRE; the four moves need both hands.
- **Armed CROSSFIRE: the pipe's four and the katana's four** (docs/design/crossfire.md, `v4_cf_armed.py`).
  - **The control:** the same two-thumb tap, each thumb high or low; the weapon in hand picks the set.
  - **The pipe:** BOTH ENDS, THE SCYTHE, THE WIND-UP, OVER THE SHOULDER. One hit of wear per sequence; everyone goes down.
  - **The katana:** ONE LINE, TWO MEN, THE KNEELING CIRCLE, THE THRUST BEHIND, RISE AND FALL. Ordinary men are cut down (they stand a beat, then fall); each ends with chiburi.
  - **The pincer** now fires when he's armed too, so armed CROSSFIRE comes up in every chapter.
  - **Training:** 8 lessons (4 pipe, 4 sword) with two-finger demonstrations. Saved lesson progress is reset (new key).
  - **Tests:** chapter 1 checkpoints TEST · CROSSFIRE with the pipe / with the katana.
  - **Build:** the FBX is rebuilt (350 clips).
- **Dodging with the pipe and the katana, reviewed.**
  - **The sword retreat** (`katana_retreat`, now hiki): the hands stayed where they started while he slid back, so both arms went dead straight. Now they travel with the body, the point on his eyes.
  - **Timed evasion, rewarded:**
    - **Pipe:** back-hop as his swing starts and it's SLIPPED (slow motion); the next swing within 1.2 s is MAKE HIM PAY (×1.5).
    - **Katana:** retreat as he swings: OUT OF DISTANCE; the next cut within 1.1 s is NUKI-WAZA (×1.5, an ordinary man it would finish is cut down).
  - **Keys:** Q / E with a weapon is now the weapon's evasion, still facing him, instead of the bare-hand dodge.
  - **Build:** the FBX is rebuilt.
- **The block with the pipe and the katana** (there was none).
  - **Before:** a blow passed through the weapon as if it weren't there, and the hit reaction broke the two-handed grip.
  - **The block:** on guard, a blow from the front lands on the weapon.
    - **Pipe:** high, the pipe stood up before his face (`rod_block_high`); low, dropped before his shins (`rod_block_low`).
    - **Katana:** jodan uke (`katana_block_high`); gedan barai (`katana_block_low`).
  - **The man who hit steel:** a fist or shin into steel hurts him (HE HIT THE PIPE / THE BLADE; `hand_shake`, `shin_hurt`).
  - **Steel on steel:** a clang, sparks, both pushed apart; the pipe wears.
  - **Limits:** three blocks inside 2 s is GUARD BROKEN; a Brute drives 40% through.
  - **When hit anyway:** `rod_hit` / `katana_hit`, both hands kept on the weapon.
  - **Training:** PIPE · THE BLOCK and SWORD · THE BLOCK lessons. Lesson progress reset (new key).
  - **Build:** the FBX is rebuilt.
- **Every move in every chapter** (docs/design/moves_by_chapter.md).
  - **Audit:** nothing in the combat code is per chapter. Every chapter runs the V4 body and the story's combat, so every move works in every chapter's fights.
  - **What differed was the weapons on offer.** The pipe came only from one pipe man late in chapters 2–4. Now a pipe lies in the set early in each:
    - a scaffold pipe in the street market;
    - a pipe from under the kitchen sink at home;
    - a railing bar in the park.
  - **The katana stays in the fortress,** where the story gives it.
- **Fix: CROSSFIRE never fired on a phone, not even in the training demo.**
  - **The cause:** an old arcade gesture. Two fingers landing within 0.15 s were swallowed on the way down as RAMPAGE (which does nothing in the story), so the two-thumb tap never reached the CROSSFIRE detection. The demo's virtual fingers go through the same code, so watch mode failed too.
  - **The fix:** that gesture is now arcade-only; in the story, two thumbs at once are CROSSFIRE.
  - **Also:**
    - the pairing now judges each thumb's side by the same rule as the tap itself (the screen's halves, in the controls the game uses);
    - a CROSSFIRE lesson's step now ticks on the two-thumb tap.
- **Story staging glitches fixed across every chapter.** People and props went through walls, tables and set pieces; non-fighters stood in a boxing guard; people faced sideways across counters; props were misplaced. Each chapter was audited against its set's own geometry (Blender x/y/z = Unity x/z/y).
  - **Shared tools:**
    - `Fighter.LookAtXZ`: face a point in depth, not only left or right.
    - New clips: `sentry` (a guard on his post), `unlock` (a key in a lock), `carry_walk` / `carry_stand` (a box in both hands).
  - **Bank:**
    - The guard walks back in through the doorway (not the stone beside it), stands as a guard (`sentry`) and turns the key (`unlock`, not a punch).
    - The clerk faces the man at her window.
    - Mr. Pell carries the box in both hands round the table (not through it), sets it down from its end, and leaves through the round door at its widest.
  - **Street:**
    - The lookout under the arches works again: a misplaced `else` had cleared him.
    - The lane stops short of the stalled bus.
    - Spawns are out of the dumpster and the bus.
    - The Driver's car drives nose-first, mounts the kerb, crashes against the pillar, and is kept out of.
    - Walk speeds match their clips; the men talk in a relaxed stand.
  - **Home:**
    - The living-room lookout works again.
    - Back spawns are out of the island, the coffee table and the stairwell.
    - Men come down the stairs on the treads.
    - The hero climbs the stairs on the treads, round the newel.
    - The porch steps are stood on.
    - The phone exists and goes to his ear.
    - The lamp flex is in his hand.
  - **Backyard:**
    - Torches are held in the hand with a beam from the lens, the arm raised.
    - The men come through the gate gap.
    - Spawns are out of the slide, the railing and the pond.
    - The ribbon is in reach.
    - The van drives nose-first up the hill road.
    - Maya's silhouette is in the van window.
  - **Road:** one walkie, not two; he walks off instead of walking on the spot.
  - **Epilogue:**
    - Harrow faces them.
    - Hands are held.
    - The swing is caught and pushed safely.
    - The hall walk is clear of the banister.
  - **Chapter 1:**
    - The tipped chair rests on its feet, out of the lane.
    - The shutter is lifted from beside it.
    - Spawns are clear of the forklift, racks, column, drums and office.
    - The Foreman's hook, landing and crane box are fixed.
    - The thrown Foreman is clear of props and the hero.
    - The walk-out goes round the body.
    - The pistol is in the palm.
    - The set: no braces across the lane, and the fork pallet is the platform's width. Re-baked.
  - **Fortress:**
    - Climbs, the windlass, the dome crank and the gap jump are done at the real geometry.
    - The Warden walks round his table.
    - The old tower scenes are restaged on Kessel.
    - Voss's pistol is in his hand.
    - The trade and the fall are fixed.
    - The set: stairs, roof boards, the bell rope and gallery treads are out of the lane; the gatehouse ceiling is under its floor; the murder hole is open; the drawbridge is shorter. Re-baked.
  - **Everywhere:**
    - Men from the back face their walk and turn to the hero (no crab walk, no drift into set pieces).
    - No random step for back and top spawns.
    - Low-angle lenses follow the subject's floor.
    - Enemies hang on the V4 body's own offsets.
    - Throwable props are out of crates and drums.
- **The character model split into four files** (it had reached 66 MB, over GitHub's recommended 50 MB, and grew with every clip).
  - **The files:**
    - `StickmanV4.fbx` (19 MB): the body, the rig and the core clips.
    - `StickmanV4_story.fbx` (17 MB): the carried-over story clips.
    - `StickmanV4_far.fbx` (12 MB): far and near range.
    - `StickmanV4_weapons.fbx` (17 MB): the pipe, the katana, armed CROSSFIRE and the block.
  - **The export:** a clip's file follows the Blender module that makes it, so new clips land in the right one. Each part is exported from a fresh copy of the built scene, since the FBX exporter takes every action that fits the rig. The clip JSON notes each clip's file.
  - **Unity:** the import rules cover every V4 file (`StickmanImport.IsV4File`), and the move set gathers its clips from all of them (`ModelPathsV4`). The clips bind to the body by bone path, whichever file they come from. Nothing changes in the game.
  - **Why not Git LFS:** GitHub's free LFS quota (1 GB) would fill in about 18 rebuilds of a 55 MB file.
- **Fix: the split model froze every clip outside the body's own file** (seen in the street video: men and hero sliding in one pose, thrown men upright, the thugs' "idle_loose" with an arm in the air).
  - **The cause:** the three part files hold the rig alone, a single root (`Stickman`), and Unity reuses a lone root as the prefab root. Their curves started at `hips/...`, while the body's file (two roots: the rig and the mesh) binds `Stickman/hips/...`. So 252 of the 362 clips moved nothing: walk, idle_loose, getup, talk_walkie, every far and near move, CROSSFIRE, everything armed. The note above ("nothing changes in the game") was wrong.
  - **The fix:** `StickmanImport` keeps every root on the V4 files (`preserveHierarchy`). On load it re-imports any part file still imported the old way (only those, once).
  - **The guard:** the scene build fails if any clip's curves miss the body's bones, naming the clips.
- **The line:** men on the same side of the hero stand one behind another, a body's width apart (`QueueRing`), never inside each other. A man with a mate between him and the hero waits his turn (or is sent round) rather than swinging through him.
- **The street opening:** the "You want it?" reverse is turned in towards the bank, so its front and doors are behind him (it looked past the bank's corner into nothing).
- **Checked after the fix:** `tools/check_v4_fbx.py`, run after any export.
  - Against the pre-split file: all 362 clips are in exactly one file each, and all 81,450 key channels are identical. The skeleton is identical in all four files. The JSON timings are unchanged.
  - Every clip the game code plays exists (209 are named directly; composed names like `rod_scoop` and `cf_*_v` exist too).
  - Not checked here: playback in Unity.
- **The enemies' eyes off the head (and the tipped bodies):** every clip also keys the rig's own node (a constant -90° axis turn). In a part file imported without its root, that key landed on the model's root.
  - Every clip from a part file tipped the whole body over: the round blobs with an "arm up" in the street intro, and the hero as a dark column. The core clips stood it back up.
  - An enemy's eyes are measured at spawn, after a front-kick sample to find his facing. That clip is in the story file, so the eyes were measured on the tipped body and ended up at chest height. The hero's eyes are measured in the editor and were fine.
  - Fixed by the import rule above. As well: the facing sample (`FighterFactory.Forward` and `ClipPlayer.CalibrateFacing`) now puts back every transform it touched (`ClipPlayer.Snapshot`), so no sample can leave the body displaced before the eyes or weapons are measured.
  - `check_v4_fbx.py` also checks that the rig's node holds one value in every clip.
- **Everyone facing the screen, "hands raised":** a fighter learns which way his body faces at spawn (`ClipPlayer.CalibrateFacing`): it played the front kick and measured hips to knee. `front_kick` is in the story file, so it didn't play. The knee stayed where it stands, 9 cm to the side of the hips, and that sideways offset was taken for "forward". Every body was turned 90° to face the camera.
  - Seen from the front, the boxing guard's two fists beside the face read as raised hands.
  - The intro's one-arm-up thugs were the tipped bodies (above).
  - Now facing is read from the feet in the rest pose (foot to toes, from the mesh's bind poses), so no clip has to play.
  - Bodies without toes (the older ones) still use the kick, but a kick that doesn't move the knee 20 cm forward is rejected with a warning instead of turning the body.
  - `FighterFactory.Forward` (eyes, scar, weapons) reads the feet the same way.
- **The everyday walk rebuilt.** Every scene's walking (58 uses: the men from the car, the guard, Pell, the Driver, the hero in cutscenes) played `walk`: the first body's four-pose walk, carried over unchanged. It had short (0.41 m), flat-footed steps, a stiff trunk with almost no rise, and one arm swinging bent.
  - It's now made by the V4 gait engine like the hero's own walk (`v4_moves.py` `walk`): heel first, rolling through to a push off the toes, a 3.6 cm rise over each foot, 0.46 m steps, upright with the head level, open relaxed hands, an even 40 cm arm swing, and the shoulders turning against the hips.
  - It's made at the old walk's measured ground speed (1.18 m/s), so every scene's hand-tuned playback rate still keeps the feet planted.
  - `walk` moved from the story file into the body's file. The other 361 clips are unchanged (`check_v4_fbx.py`).
  - **The hero walks his own walk in the scenes:** `ClipPlayer.Substitute` plays `walk_alone` wherever a scene asks him to `walk`, at 1.18/1.25 of the rate, so his feet stay planted at the scene's pace.
- **The guard on the move, fixed (it shook).**
  - **The shake:** the shared step-drag (`v4_far.glide_drag`) and the bare-hand back-step moved each foot in about 3 frames on a plain smoothstep. The foot's pitch jumped to its in-air angle in one frame.
  - **The bigger snap:** a lifted foot was given the ball's x as its ankle's x, at floor height. A planted foot is (ball x, pitch); a lifted one is (ankle x, ankle z, pitch). So at every lift and landing the foot jumped about 10 cm and dipped through the floor for a frame: foot jerks of 16–18 cm/frame², about three a second.
  - **The stalk forward** was a crouched walk whose feet crossed.
  - **Now a boxer's step-drag both ways** (`guard_stalk`, `guard_back`). The lead slides out and the rear follows, or the rear reaches back and the lead follows. The stance stays 33 cm or wider, the feet never cross, and the guard stays tight; the lead hand paws as the lead foot lands.
  - **The step-drag helper:** each foot slides over most of its half of the cycle on a quintic ease, skims 1–2 cm with its ankle carried from where it really is, and eases its pitch with the lift. The hips glide evenly with a 1 cm weight shift.
  - **Measured:** the worst foot jerk is 3.6–4.5 (the walk's is 5.8). The pipe's and the katana's back and forward steps get the same fix.
  - **Paces:** 0.79 m/s pressing, 0.71 giving ground. The hero plays them near 1x (`StalkSpeed`, `GiveSpeed`).
  - **The guard no longer flickers:** `Threatened` comes up at once (a man within 3.2 m). It goes down only once nobody has threatened for 0.8 s and the men are past 4 m.
  - **Enemies near the hero** find their range with the same step-drag at the same pace, instead of a run cycle for half a metre. Running stays for closing from afar, lunging in and going round. Going back from waiting to approaching no longer starts a run for one frame when close.
- **The walk no longer turns into the guard's shuffle ("walking like dancing")**, in every chapter (the movement code is shared).
  - **The cause:** the guard's footwork followed `Threatened`, which stays on for 1.6 s after any blow given or taken (plus the guard's new 0.8 s). A man counted as standing (getting up, waiting at the back) also kept it on. So walking on after a fight, the walk and the step-drag took turns.
  - **Now the footwork needs an able man actually there:** within 3 m, kept to 4 m once on, so it doesn't flick at the edge.
    - Walking him down, he walks until he's close, then the guard comes up and he steps in (one switch).
    - Backing off from him, he steps back on guard for 1.2 s, then turns and walks for the rest of that hold.
    - With nobody near it's always the walk.
  - The pipe and the katana follow the same rule.
  - **Enemies** take their guard steps inside 3.4 m and keep them to 4 m, so a man at the edge doesn't flick between the step and the run.
- **The walks are taken from life.** "Walking when nobody is there is not good": the hand-keyed walks (the gait engine) never read as a person.
  - **Sources:** `walk_alone` (the hero) is now a real person's walk, CMU motion capture 16_15. `walk` (everyone in the scenes) is a different person, CMU 02_01, so the men don't walk like him. Built by `tools/blender/v4_walk_mocap.py`.
  - **Averaging:** the recording's clean cycles (heel strike to heel strike) are averaged into one, which removes the capture's jitter and leaves a seamless loop.
  - **Scaling:** lengths are scaled by his leg (0.64 m against the actor's 0.89 m). Time is scaled by the square root of that, the way a shorter body walks, so the rhythm and weight are the actor's.
  - **Feet:** they follow the actor's own paths, held out of the floor. A foot is set on the floor exactly only while it's still over the ground, from the actor's ground speed. A foot swinging low before it lands keeps a small clearance that fades in, so no heel drag.
  - **Hips, trunk, arms:** the hips keep the actor's rise and fall and the surge inside each step, against a root moving at the average speed. The trunk keeps its pitch about his standing posture, and the pelvis and shoulders their counter-turn. The arms swing a little wider than the actor's for the stickman's short arms; the elbows are relaxed (at most 30–45°) and the hands half open.
  - **Measured on the keys:** the ball of each planted foot holds within 0.3–1.6 cm over its 11–12 frames on the floor, and the heel lands within 0.7 cm. No foot goes through the floor.
  - **Paces:** the hero walks at the clip's own 0.99 m/s (`WalkSpeed`); the everyday walk covers 1.06 m/s.
  - **Scenes keep their pace:** every scene's walk rate was tuned to 1.18 m/s, so `walk` plays at 1.18/1.06 of the rate asked (`Fighter.Awake`). On the hero, `walk_alone` plays at 1.18/0.99. `ClipPlayer.SetSpeed` keeps a substituted clip's rate.
- **FIGHT MODE: the story's places.** See `docs/design/fight_mode.md`.
  - **The level select:** the menu's FIGHT MODE opens six cards: the Tower (the fight game as it was) plus the Warehouse, the Street, the House, the Park and the Fortress. Each card has a picture of the place cut from the sets' renders, its arenas, best score and round, and LOCKED, NEW or CONTRACT badges. A banner shows today's contract and the streak.
  - **Unlocking:** a level opens when its chapter's story is done; for testing all are open (`FightMode.UnlockAllForTesting`).
  - **`StoryArena`:** each level runs in the story's own scene with the story's combat unchanged: V4 moves, contact controls, CROSSFIRE, weapons, the men's story brain. It runs endless rounds through the chapter's own fight zones.
    - **Men:** 6 + 2 x round, 3 to 5 on him at once, arriving at random through the zone's own ways in. The mix is each chapter's own crowd, armed more often as the rounds climb.
    - **Bosses:** every third round ends with the chapter's boss (the Foreman, the Driver, Silas, the Handler, the Warden).
    - **Between rounds:** a bonus, some health back, and a fade to the next arena.
    - **K.O.:** the run's records are kept per level.
    - **Hazards keep running:** the train, the barrels, the gusts, the bell.
  - **`ArenaCine` (slow motion, fight mode only):**
    - Always: the boss's entrance and end, and the round's last man.
    - Multi-kills, kills by the room, now and then a special finisher, and LAST STAND.
    - The smaller moments are kept 3 to 4 s apart.
  - **`ArenaKit` (more to fight with):**
    - Chains to swing on under the railway and monkey bars in the playground.
    - Breakable, standable tables (`BreakTable`, THROUGH THE TABLE).
    - Each is placed where the plans say it's clear and checked at runtime, or left out.
  - **The daily contract:** a level, a twist and a round to reach, the same for everyone each day. Fulfilled on consecutive days, it builds a streak.
- **Fight mode's camera: every man in the fight in the shot, big enough to read** (`CameraDirector.FightFraming`, switched on by `StoryArena`).
  - **Who is framed:** every man within 13 m of him, nearest first. A man still coming in from a far door gets the HUD's edge arrow until he's closer.
  - **How far back:** at most 14.5 m, so a body stays about a sixth of the screen's height. Before, it pulled back to about 20 m in the street and the park to take in the doorways.
  - **Past the zone's limits:** the camera may look up to 3 m past them. Every set continues there (the next room, more hall, more street), so the house's rooms and the warehouse's bays can hold a man at either end. They were held to 6–8 m by the zone's walls.
  - **Lookouts:** a lookout at his post doesn't pull the shot.
  - The story and the Tower keep their framing.
- **Fight mode: each level a game of its own** (`ArenaPlan`).
  - **The campaign:** nine designed rounds with the chapter's boss at 3, 6 and 9; MASTERED at round 9 (a badge on the card), then endless.
  - **A gentle start:** two men at most, one attacking at a time (`AttackTokens.Max`), softer than usual (80% health, 60% damage), all from in front.
  - **One new kind of man every round or two:** the first of each comes alone, from in front, on a near-clear floor, with a moment of slow motion and a line on how to beat him.
  - **Weapons come late:** the first armed man in round 4 or 5, blades last.
  - **The ways in widen:** in front, then both ends in turn, then out of the back.
  - **Pressure rises round by round:** men at once and men attacking together.
  - **Each level teaches its own crowd:** the warehouse the basics; the street knife throwers in the open; the house grapplers in tight rooms (at most four at once); the park runners flanking on open ground; the fortress blades.
  - **The boss:** gentle the first time (x0.85), stronger at 6 (x1.0) and 9 (x1.15).
  - **The contract's twists** reshape a round's roster: more men, half of them armed, or none armed.
- **Fight mode: the bosses' set pieces** (`ArenaBoss*.cs`). Every third round ends on the boss's own ground, with the story's own phases. His last blow is always the arena's (`Enemy.StoryFinale` stays `ArenaBossFinale`), so none of the story's finales or questions play. Each set piece's clear puts everything back (props, flags, the camera, the hero's hands), so rounds 3, 6 and 9 all start clean.
  - **The Foreman (the crane bay):**
    - he rides the hook down out of the dark, lands on a knee and a hand, laughs, and says a line;
    - THE CROWBAR, with his guard;
    - THE CRANE at 66%: he runs for the control box, two of his men come in, the hook swings and loads come down;
    - BARE HANDS at 33%.
  - **The Driver (the crossroads):**
    - the black car screeches in along the kerb in the entrance's slow motion; he gets out on the pavement side and walks into the lane with a line;
    - THE TIRE IRON from the boot at 60%;
    - THE CAR at 30%: DIVE CLEAR and the crash into the railway's last pier;
    - BARE HANDS.
    - Bodies in the car's path are thrown aside. The dive is caught whichever script reads the swipe first.
  - **Silas, the Cleaner (the bedroom upstairs):**
    - he steps out of the dark at the back of the room, the knife in his hand ("They always come home.");
    - THE KNIFE;
    - THE CHOKE at 60%: from behind, and the screen narrows while he has him;
    - ANYTHING at 30%.
  - **The Handler (the car park):**
    - the van's back doors are kicked open from inside; he steps down out of the dark of the load space under the story's low-angle arc, with a line;
    - THE GRIP, then THE KNUCKLES at 60%, then CORNERED at 30%.
  - **The Warden (the great hall):**
    - he comes off his post at the table's head, the chain dragging;
    - THE CHAIN: it wraps the katana and throws it by the fire, to be taken back;
    - THE CHANDELIERS at 60%: the one over the hero comes down, only those still hanging;
    - BARE HANDS at 30%.
  - **The hero during entrances:** he's held only for each entrance (2–3 s), never while he's caught in a move or in the air, and moved clear of the boss's way out when needed (a cut hides it).
  - **On screen:**
    - every boss has his health bar with the story's phase marks; the arena draws it for the Handler, the Warden and any stand-in;
    - every line said in fight mode showed (`StoryArena.ArenaGUI` drew the story's subtitles once); fight mode then went to no words at all (below).
  - **Between arenas:** the last arena's bodies and ink stains are cleared.
  - **Not yet seen in play:** compiles only; none of this has been run in Unity.
- **Fight mode: the boss never went down** (reported: "after winning the boss nothing is happening, boss standing like dead").
  - **Why:** the killing blow is caught by `Enemy.FinalBlow`, which leaves him at 1 health in `State.Stagger`. Stagger is
    `Untouchable`, so the arena's `Kill` 0.45 s later was ignored. He stood there at 1 health, still counted as standing,
    and the round never cleared.
  - **Now: a cinematic finish for every boss** (`ArenaFinish`, replacing `BossDown`):
    - **The catch:** a frozen frame, near-stopped time; his men flee. He reels in slow motion with the camera easing round him.
    - **The marks:** both are placed where everything fits on flat, open floor, probed for crates and tables, from
      either side, with a cut hiding any shift.
    - **The string:** each blow lands on its clip's own contact frame (`hitTime`), at its reach, with his answering
      reaction and push. The shots are over the shoulder, the reverse, then profile.
    - **The last blow:** a freeze frame, and the boss's iron or knife flies out as a pickup.
    - **The fall:** with fists or the pipe, thrown 2.2 m in slow motion, the arc capped by the headroom over him. With the
      knife, or with no room, he drops in place. With the katana: the pass, the click, then he falls face down.
    - **The hold:** low beside the body. With empty hands the hero walks up at the walk clip's own pace and stands over him.
    - **Out:** his name in the bar (DOWN), `PuppetDie` (he settles as a body), the score, the camera eased back, the round cleared.
  - **The strings:** three for the hands (rounds 3, 6 and 9 differ), one each for the pipe, the knife and the katana.
    All are V4 clips, checked to exist before use.
  - **Around it:** the HUD and the boss bars hide for it (`HideHud`); fleeing men don't hold the round up;
    `HeroController.CineGuard` keeps hazards from breaking into it.
- **Fight mode has no dialogue, in every level:** `Say` returns while `FightMode.Active`. That covers the bosses' lines,
  the men's barks, CROSSFIRE, the katana's lessons and the walkie. The arena no longer draws subtitles. Banners, phase names and tips stay.
- **Not yet seen in play:** compiles only.
- **The hero "reset" to the zone's start, every level, story and fight mode** (reported with a video: the street's
  UNDER THE RAILWAY in story mode; he walked a few metres, was snapped back to the zone's left wall, crouched, and
  "TAP A MAN TO THROW" came up).
  - **Why:** he had walked over a bottle. With empty hands that's an automatic pick-up (`PickProp`): the
    `pick_up` crouch. Since the pick-ups' rework (11-26), every pick-up crouch runs `PickUpdate`, which slides him
    from `pickFrom` to `pickTo` so the hand meets the grip. Only the weapon pick-up (`PickUpV4`) set them. The
    bottle's used whatever the last weapon had left, or 0 if none had been taken, and the zone's wall caught him
    there. Props lie in every chapter and in every fight-mode arena, so it happened everywhere.
  - **Fix:** `BeginTraverse` starts every traverse with no settle (`pickFrom = pickTo =` where he stands,
    `pickHitAt` default) and nothing reserved (`pickingUp`, `pickingProp`). Each pick-up sets its own after it.
    The bottle's is now its own short settle: the hand to the bottle, 0.45 m at most, inside the zone.
  - **Checked:** every other move that writes his position from stored values (the vault, far slides, the rush, the
    iai dash, ledges) sets its values when it starts. The camera's fast slide as he walks into a new zone (the start
    of the video) is the framing catching up, not a move: the set slides by the same amount.
  - **Not yet seen in play:** compiles only.
- **The pipe: a swipe down always throws it** (reported: sometimes it didn't).
  - **Why:** with the pipe in hand (story and fight mode) every swipe is a line, `Command.Cut`, the katana's grammar.
    Straight down was the pipe's overhead swing, so a swipe down on the phone never threw it; only the keyboard's
    S always did. A throw asked for mid-swing could also be replaced in the swing's buffer by a later swipe, and one
    made while he staggered (0.35 s) ran out of the input buffer (0.25 s).
  - **Now:**
    - The input reads a swipe within 35° of straight down, with the pipe in hand, as the down swipe (`DownSwipe`):
      the throw, and a second within 0.45 s drops through the floor, as with any weapon. In the air too; the air
      smash is a tap.
    - The pipe's swings keep the rest. The overhead moves to the steep down-forward line (to 55° below level), the
      chop keeps the shallow one; PUT DOWN, SWEEP AND SMASH and FOLD AND DROP come with the overhead.
    - Mid-swing, a throw asked for stands (nothing replaces it) and goes as soon as that swing has landed.
    - An armed throw waits up to 0.6 s in the queue (`Pending.keep`), so a stagger, a landing or a dodge doesn't
      eat it.
    - The katana's and the knife's lines are unchanged.
  - **Not yet seen in play:** compiles only.
- **A swipe down throws the katana and the knife too** (asked for, after the pipe).
  - **The input:** with any weapon in hand (pipe, katana, knife), a swipe within 35° of straight down is the down
    swipe: the throw (a second within 0.45 s drops through the floor). An armed throw waits up to 0.6 s in the queue.
  - **The parry comes first:** if the swipe would mirror-parry a swordsman's coming line (his line within 45°), it
    parries (`HeroController.WouldParry`, the same match as `TryMirrorParry`). Before this, the pipe's throw had taken
    that swipe from the parry.
  - **Moved strikes:**
    - katana: oroshi (the cut straight down through him) is now the steep down-forward line, kesa the shallow one;
      tsubame-gaeshi is oroshi then up;
    - knife: the stab down (hammer-fist) is the steep down-forward line;
    - pipe: the overhead, as before.
    - The keys keep their own: S throws, I is the straight-down line.
  - **In the air:** the falling cut and the pipe's smash are a tap; a swipe down throws.
  - **The thrown katana isn't spent:** it comes down where it struck (or where the zone's wall stopped it, with a
    clang) as a pickup that never fades, to be taken back. The pipe and the knife are spent as before. The story
    already copes with him without it (Voss hands him one; Kessel's levels say where it is).
  - **The prologue's THROW beat** ("SWIPE DOWN: throw the knife") expects `ThrowWeapon`. With the knife's lines a
    swipe down used to come as a cut, so now it reads as asked.
  - **Not yet seen in play:** compiles only.
- **The floor clips, written for the V4 body: nothing goes through the floor any more** (reported: chapter 1's escape, the
  fall into the puddle and the crawl put his head into the floor; premium game).
  - **Why:** the escape's clips (trip, prone, crawl, reach_grab, prone_knife, rise_knife) and the other floor clips
    (lie, lie_up, lie_gun, getup, allfours, rise, kneel_hurt) were made for the first body with hand-tuned hip drops
    and carried onto the V4 body frame by frame. The V4 body is thicker (the belly ball 0.165 deep, the head 0.21 round
    on a longer neck, the arms 25% longer), so lying down it sank. Measured on the carried-over clips (lowest point of
    each part, z = 0 the floor): prone head -0.14, shoulders -0.25, forearms -0.25, belly -0.10; trip head -0.14,
    shoulders -0.24; crawl forearms -0.18, knees -0.12; reach_grab -0.22; lie head -0.17; getup head -0.14; lie_up /
    lie_gun hands -0.33; allfours hands -0.12; rise knees -0.13; kneel_hurt knee -0.01.
  - **Now:** `tools/blender/v4_escape.py` writes them for the V4 body (same names, lengths, loop flags; they replace the
    carried-over ones and go in StickmanV4_story.fbx). Each frame's contacts are solved against the body's real shapes:
    the trunk lowered onto the floor, forearms and palms laid flat on it, knees set on it, the head rested on it.
    Every lying or kneeling contact sits 2-6 mm above the floor on every frame; the only values under it are planted
    standing feet, the same 3-10 mm every standing V4 clip has (the rig's ankle and toe balls). `python3
    tools/blender/v4_escape.py --every=1` prints the per-frame table.
    - trip: the reaching right toe hooks the chain and is dragged 0.22 m with it; the hips keep the run's speed until the
      hands land, then brake to a stop exactly where StoryEscape's root slide stops, so chest and face hit the water at
      the impact frame (12, TripFall x TripSlow); the hands skid, the legs slap down, the head bounces onto its cheek.
    - crawl: each forearm stays planted in the world through the root's surge (measured slide 3.6-4.6 mm, for a crawl of
      0.98 m: 0.25 m a pull); the chest heaves over the pulling elbow; the head is up.
    - New: prone_katana, rise_katana (ends exactly on katana_guard's first frame), disarm_kick (a spinning hook kick, hit
      10, reach 1.295, endShift 0.36), disarmed (hit 1, endShift -0.35, ends on idle's first frame). The katana as the
      game mounts it never goes under the floor (its tip rests on it) or into his own body.
  - **Not changed:** the mocap clips (knockdown, fall_face, getup_face, getup_back) still sink 8-16 cm; the native
    throw-victim clips in the other FBX files end on v4_clinch's PRONE / LIE, which sit 9 cm under (their arms 24 cm).
  - **Not yet seen in play:** checked in Blender only (per-frame numbers, previews in docs/previews/v4).
- **The escape, fitted to its new clips** (StoryEscape; chapter 1, the katana and the disarm).
  - **The trip lands on the chain:** the trip starts with his root 0.44 m past the chain (TripToe: the reaching toe is
    on it), and the run's stride is timed into it (eased up to a quarter quicker or slower over the last strides) so the
    right foot is reaching forward as the toe meets the chain, which is trip's first frame (run frame 7). The run is
    stopped on the mark rather than a frame past it, because the crawl's length depends on where he lands.
  - **The katana is placed for the crawl:** its hilt lies where his right hand closes at the grip, from where the trip
    puts him down (the chain, plus TripToe, less TripSlide), the crawl's length on (0.25 m a pull, as the clip's forearms
    are planted: 0.98 m), then 0.795 m ahead of his root and 0.2 m to his right. The crawl's surge now ends exactly on
    the mark (it overshot by 1.8%).
  - **The grip:** over reach_grab's four frames before the grip, the hilt comes up off the floor into the closing fist,
    to where the sword sits in his hand, so swapping in his own sword doesn't show. The grip clip then plays out (its
    last frame is prone_katana's first) instead of being cut short by a 0.3 s blend. `HeroController.CineArm` puts the
    weapon in his hands (or takes it out) without the equip clip or the style call-out.
  - **The disarm:** the man walks in to kicking distance (the clip's reach, root to root, with a bigger man's leg
    reaching further) and kicks from there; the clip carries him in, so he no longer slides. The hero's `disarmed` starts
    one frame before the heel lands, so its hit frame is on the kick's. The katana flies from exactly where it was in
    his hands (the held blade's middle, its line). Each man's clip plays out, then he's moved by its end shift and cut
    straight to idle, whose first frame both clips end on. `ClipPlayer.Play(..., cut: true)` makes that change
    with no blend: a blend would show the old last frame at the new root, a jump of the shift and then a slide back.
  - **Elena** (chapter 3) holds prone's first frame: prone breathes now, and she is dead.
  - **Not yet seen in play:** compiles; numbers from the clips' own data (the agent's report).

## Training ground: the screen laid out, both thumbs' pads (first pass)
From a phone screenshot of ARM BREAKER (19.5:9), every item fixed:
- **The white bars under the title** were the HOLD guide's chevrons (and a step icon's arrowhead), drawn far from where
  they belong. The training's `Line()` gave `GUIUtility.RotateAroundPivot` its pivot in GUI units; Unity wants screen
  pixels. Under the story's GUI scale (2.0 on a 1080p phone), every bar that wasn't flat and pointing right was rotated
  about the wrong point: one arm of each chevron landed under the title's "AK", the other off the top of the screen.
  The pivot now goes through `GUI.matrix` (as everywhere else in the game); the YOUR TURN and GOT IT pops had the same
  slip with `ScaleAroundPivot`. Every swipe track, arrowhead, streak and chevron in the training is in place again.
- **The pause button on the title:** in the training ground the HUD's pause and ? go top left (where the story's scenes
  keep their pause; `TopLayer` redraws the ? too). The sparring health, the weapon line, the style rank and the
  PUNCH/KICK edge guides step aside there: they sat where the pause goes, or on the buttons.
- **The lesson's name** is a small kicker line (number and group: `12 / 46 · CROSSFIRE`) over the spaced name, which steps
  down from 34 to fit between the pause and ? and the buttons (the longest, SWORD · CROSSFIRE: THE KNEELING CIRCLE, ran
  off both sides before).
- **THE CLINCH card over PREV / NEXT / FREE PLAY:** ContactHints never shows in the training ground (its lessons teach
  these moves). In fights the card is as wide as its longest row (its rows ran off the screen) and stays inside the safe
  area, the type stepping down if it must. During a lesson the read cue over the man and the chalk marks step aside too
  (the chalk said DODGE as he swung in ARM BREAKER).
- **The doubled caption and the steps on the man's ring:** the steps (little phone screens) moved from the bottom, where
  the camera puts the fighters in the shed, to under the name; each step's words get a column of their own (they were
  156 wide on 118 apart, so neighbours ran together), at most two lines. The words by the control are placed clear of
  everything else: below or above it, else the nearest free spot.
- **The layout** (`Assets/Scripts/UI/TrainingLayout.cs`, pure geometry): a top bar (pause and ?, the name, the buttons,
  which no longer drop under WATCH's bar onto the pads), a fixed-height stack (dots, steps, status), a band for YOUR TURN
  / GOT IT and the HUD's banners and callouts (sized to it, waiting while a stamp is up), and the action zone; the big
  guides are fitted inside it (a swipe up no longer reaches the steps, a swipe down no longer runs off the bottom). All
  of it keeps to `Screen.safeArea`.
- **HIGH and LOW on the left:** a tap is high or low by one line and goes the way of its half of the screen
  (`GestureInput.Classify`); while the run is held, a tap on either half is the running attack (`HeroFarV4.FarStrike`
  goes by his speed, not the tap's side). So each tap step now says which pad each half lights: the CROSSFIRE lessons
  (bare hands, pipe, sword) show both halves, each thumb's pad lit (the demo's two fingers tap exactly those); FLYING
  KNEE and SLIDE TACKLE show the pads on the other half (KEEP RUNNING: TAP HIGH / LOW), the run's hold faintly still on
  its side (KEEP HOLDING), and the demo's second thumb taps there. One-man lessons keep the pads on his side only (a tap
  on the other half turns him away). The step icons show a dot on each half a thumb taps, and the held thumb; each
  demo finger has its own ripple. Pads only show while the step is a tap (no pads under THROW HIM's swipes).
- **PICK YOUR MAN:** the ring was on the man 4 m behind; it's on the man the demo taps.
- **Checked:** `tools/ui_audit/run.sh` compiles TrainingLayout.cs against Unity's CoreModule and lays out all 46
  lessons, every lit step, WATCH / guided / frozen / on your own, at 16:9, 20:9 and 4:3, phone and desktop scale, with no
  notch or one either side, the fighters at three spots (24,840 screens): no overlaps, nothing outside the safe area,
  every title, step and stamp fits (text measured with the fonts' own advance widths). Compiles; not yet seen on a device.
- **Next pass:** the full audit (every aspect, free play, the band's dialogue, the arcade's training reel).
- **The floor, first pass: thrown men, the men who go down with them, and the old mocap rest on it** (asked for: no floor
  clipping anywhere).
  - **Why:** every man thrown, slammed, choked out, cut down or kicked away (42 clips: the clinch's `_v` clips, the
    far and near moves', CROSSFIRE's men, `cut_down`, `cut_down_back`) landed on v4_clinch's LIE / PRONE, made with
    the first body's hip heights, so he ended 15-43 cm under the floor (the head 15 cm, the arms 24 cm) and then rose
    9 cm while blending into the new `lie` / `prone`. The mocap carried over from the first body sank too: knockdown
    belly -0.108, fall_face -0.082, getup_face head -0.138, getup_back hands -0.164 (a dead man lay with his head 9 cm
    in the floor). Some throwers went through it where they land, kneel or post a hand (suplex and DDT hands -0.195,
    spear knees -0.112, head_scissors head -0.128).
  - **Now:** `tools/blender/v4_floor.py`, run last by v4_clips, re-makes those clips' frames from the engine's own:
    - **Landings:** nothing moves while he's held or flying, except what would go through the floor. From the slam,
      over the bounce (6 frames), he settles onto `lie`'s or `prone`'s first frame, keeping the clip's own slam,
      bounce and arms. His last frame IS that frame at his endShift (0.0 mm on every joint), so the hand-over can
      be a cut.
    - **Settle (every frame, lift only):** the trunk, the head and a kneeling knee are raised onto the floor (feet
      and hands keyed to a place stay there). An arm or a lying leg still under is laid on it. Contacts sit 3 mm up.
    - **The four mocap clips:** settled the same way inside the carry-over (`build_stickman_v4.transfer`,
      `v4_floor.guard_frame`). A hand or a foot already on the floor stays where it is; a hand hitting the floor
      stops on it.
    - 63 clips change (main 16, far 21, weapons 20, story 6); names, lengths, loops, hit frames, reach and endShift
      are unchanged, as is every other clip. Lowest body point in each of them is now +0.002 to +0.003 m.
      `check_v4_fbx.py` passes. Previews: `docs/previews/v4/floor_mocap.png` (before / after) and
      `floor_victims_last.png` (each man's last frame beside his partner's).
  - **The throws keep their grips** (hands and forearms on him while held: unchanged, 0.0 cm). Not yet right:
    - **Held through the landing:** the grips move 4-15 cm (german_suplex 4 cm off him at f18; ddt,
      takedown_choke and head_scissors 9-12 cm deeper).
    - **Raised beside the thrower:** now at his true height, a man meets the thrower's legs or head where the sunk
      body used to pass under them (suplex and lock_suplex head to head -0.30; reap, sweep, body_slam, spear knees
      in his shins -0.08 to -0.13; the katana CROSSFIRE men's hands under the hero's shins at the end).
    - **Feet:** the heel dip of every step (2-3 cm, `v4_pose._foot_step`) and air-foot keys keyed too low (up to
      9 cm: advance, retreat, jump, rush_*, the pipe's swings) are untouched in this pass.
  - **Game side (not changed):** `LandThrown` blends 0.12 s after moving the root by endShift, which shows the old
    last frame a shift further on, then slides it back; it should cut when the landing clip has played out.
  - **Not yet seen in play:** checked in Blender only (per-frame floor numbers from the exported FBX, the contact
    check, the two sheets).
- **The landings, handed over cleanly** (the code side of the floor pass).
  - `EnemyContact.LandThrown`: a V4 landing that has played out now cuts straight to lie or prone, whose first frame it
    ends on exactly (at its end shift). A landing cut short still blends. Before, the 0.12 s blend after the root moved
    showed the last frame a shift further on, then slid it back.
  - The katana's cut-downs (`HeroKatanaV4.LayDown`) wait for the fall to play out instead of a fixed 1.5 s (the clips
    are 1.533 s). `cut_down_back` now lands him on his back; it used to flip him into prone in 0.15 s.
  - The boss's finish (ArenaFinish) cuts from cut_down into prone the same way.
  - **Left for the second pass:**
    - EndClinch landing a man mid-throw: wait for his clip, then land him.
    - A man killed while held (ReleaseHeld/At) blends into lie.
    - The hero's own end shifts into idle (EndTraverse) jump and slide back.
- **The running attacks, made with the running finger** (reported: the flying knee and slide tackle were hard to do,
  because a thumb holding the run can't lift to tap).
  - **The slide:** while a half of the screen is held to run, a quick slide of that same finger, without lifting it, is
    the shot. The slide must cover 7% of the screen's height within 0.25 s, so a thumb drifting while it holds isn't
    one. Its angle is the shot's height:
    - up, more than 25° above level: **FLYING KNEE**;
    - across, within 25° of level either way: **SUPERMAN PUNCH**, new (springs off one foot, flies flat, a straight
      punch at the head; 20 damage, sends him reeling, a slow-mo beat);
    - down: **SLIDE TACKLE**.
  - **Nobody in range:** up is the running jump (or the head scissors), down still slides, and across throws the
    punch at the air.
  - **Keys,** while A / D is held: W, S, and the dodge key the way he runs (Q or E).
  - **Kept:** a tap with another finger still works as before.
  - `GestureInput.RunSlide` / `Command.RunUp / RunAcross / RunDown`, `HeroController.RunShot`.
  - The superman punch plays `rush_strike` until its own clip (`superman_punch`, far FBX) is built.
  - The MOVES help has a RUNNING row, and the design doc is updated.
  - **Still to do:** the training ground's FLYING KNEE / SLIDE TACKLE lessons still teach the tap; they move to the
    slide, and a SUPERMAN PUNCH lesson follows.
- **The training ground teaches the running finger's slide** (`StoryTraining`, `TrainingLayout`).
  - **FLYING KNEE, SUPERMAN PUNCH (new, after the knee), SLIDE TACKLE:** TAP, HOLD: RUN AT HIM, then NOW: SLIDE UP /
    ACROSS / DOWN, DON'T LIFT, frozen at the distance each shot needs (under 2.3 m, 2.8 m and 2.2 m: inside RunShot's
    1.05-2.6, 1.0-3.2 and 0.9+). They count `far_knee`, `far_superman` and `far_slide`. The other-thumb pads and the
    KEEP RUNNING: TAP HIGH / LOW words are gone. 47 lessons.
  - **The demo:** the virtual finger taps, holds (he runs), and at the distance slides its way still pressed (its length,
    at least 9% of the height, in 0.12 s: well over RunSlide's 7% in 0.25 s), then lifts. It goes through the same
    gesture code, so what it shows is what moves him.
  - **On screen:** new gestures SlideUp / SlideAcross / SlideDown. The run's hold is placed for the slide that follows
    (low for up, mid for across, high for down), so the slide's track starts under the held thumb (marked with a faint
    hold disc) and fits between the band and the bottom. Step icons show the held thumb with an arrow up, across or
    down from it. The guided freeze takes RunUp / RunAcross / RunDown.
  - **Saved progress:** the lessons after the new one moved along; v6 progress is carried into the new v7 slots once.
  - **Checked:** `tools/ui_audit/run.sh "16:9,18:9,19.5:9,20:9,21:9,16:10,4:3"`: 59,472 screens, no overlaps, nothing
    off the safe area, every title, step and stamp fits; every slide starts at the held finger, is long enough for
    RunSlide and reads at its angle. Compiles; not yet played.
- **The SUPERMAN PUNCH, a running attack** (the running finger slides across; the code is separate).
  - **The clip:** `superman_punch` (v4_far, StickmanV4_far.fbx), 26 frames.
    - **Out of the run:** from the same run frame as the flying knee (run frame 4: the left foot leaving the floor
      behind, the right knee driving through), at the run's own 0.13 m a frame.
    - **The take-off:** the left foot skips through and plants under him. The right knee comes up (the feint),
      folds back and kicks back hard as he springs off the left foot.
    - **The flight and the hit:** he flies leaning in, low and flat. The rear hand goes straight through the chin of
      a man in guard at full extension on frame 10, the left arm and the kicking leg flung back.
    - **The landing:** long on the left foot, the right foot down behind, into the guard (GUARD at endShift 1.5).
  - **The numbers:** hit 10, reach 2.364 (root to root at the hit, the fist on the chin of a man in GUARD, as
    v4_lab's report measures it), endShift 1.5.
  - **The floor:** nothing goes under it. Planted feet sit at the rig's usual 3-8 mm; the flight is clear.
  - **Preview:** `docs/previews/v4/superman_punch.png`, beside a man in guard at the reach.
  - **Not yet seen in play:** checked in Blender only.
- **The superman punch, on its own clip** (`superman_punch`, far FBX: 26 frames, hit on frame 10, reach 2.36,
  endShift 1.5).
  - **Range:** he flies at a man 1.9 to 3.2 m away; the clip looks right from 2.15 to 2.65 m, and the root slides the
    rest. Closer than 1.9 m there's no room to fly, so the same slide makes the short rushing punch (`rush_strike`).
  - The blow is measured from the reach the move started with (`farReach`).
- **Running into a man takes nothing: he runs on past** (reported: running into a man grabbed him, as a swipe does).
  - **Gone:** `WalkIntoClinch` (walking or running into a man took hold, in three places) and the automatic shoulder
    barge from a full-speed run (`TryBarge`).
  - **The grab** is only a swipe at a man close by, as the GRAB HIM lesson teaches.
  - **The guard's step-in** towards a man now stops at arm's length (0.75 m), on guard, instead of grabbing him.
  - **The shoulder barge** isn't lost: the running finger's slide across at a man too close to fly at (under 1.9 m)
    is the barge, in place of the short rushing punch.
- **CROSSFIRE: STEPPING STONE replaces ONE INTO THE OTHER** (front LOW + back HIGH; the user's design).
  - **The move:** the stamp through the front man's knee drops him onto the other knee, slumped back, his thigh
    flat. The hero steps up onto that thigh as a stair and drives off it into the air, spinning. Three quarters of
    a turn in, the stepping leg comes round: the instep goes through the head of the man behind, held at the top
    for the slow motion, the hero facing the camera. Round to face front, down on the kicking foot, then the other,
    into the guard.
  - **The men:** the man behind is spun round by the kick and goes over backwards onto `lie`. The one in front,
    rocked back under the step, folds forward onto his face (`prone`). Both end exactly on those clips' first
    frames at their endShift (-0.6 front, -0.8 behind; v4_floor's landings).
  - **The clips:** `cf_stepup`, `cf_stepup_a_v`, `cf_stepup_b_v` (v4_near, StickmanV4_far.fbx), 56 frames. The
    `cf_into` clips are gone.
  - **Checked:**
    - Contacts: at the stamp (f5) the foot is 1.2 cm off his knee; the stepping sole sits 0-1 cm on his thigh
      (f13-15); at the kick (f19) the instep is 0.8 cm from the head behind, the shin brushing 1.8 cm in.
    - No limb goes more than 1.3 cm into either man after the opening frames. (The opening guards at 0.6 m overlap
      10 cm, as in every CROSSFIRE.)
    - The floor: nothing under it, feet at the rig's usual 6-8 mm.
  - **Preview:** `docs/previews/v4/cf_stepup.png`, all three together.
  - **Not yet seen in play:** the game still plays `cf_into` (it falls back to the crossing until the code is
    changed).
- **STEPPING STONE in the game** (`HeroNearV4`): front LOW + back HIGH now plays `cf_stepup`.
  - **Hits:** the stamp on the front man (f5), the foot landing on his thigh (f13, light), then the spinning kick on
    the man behind (f19), held under deep slow motion (0.2× for 1 s) with the STEPPING STONE banner.
  - **Landings:** the front man ends on his face, the man behind on his back.
  - **Renamed** in the lesson (CROSSFIRE: STEPPING STONE, the same thumbs), the MOVES help, docs/design/crossfire.md
    and the test checkpoints.
  - **Checks:** layout audit clean.
- **Training ground: the user's latest round** (a phone screenshot of TAKE HIS BACK in WATCH).
  - **The red corners** (the viewfinder's capture corners) now show while WATCHing and never in YOUR TURN; the handover
    keeps its red flash round the edges.
  - **The red arrowhead** on every swipe guide (up, down, across, the running slides, the cuts) read as two bars
    joined: two thick lines crossed at the tip (a seam, the alpha doubled there) over a thin base line. It's now one
    shape, a mitred chevron drawn from a texture made once per proportion (antialiased, `StoryTraining.Chevron`); the
    guides' marching chevrons, the hold's chevrons and the step icons' arrowheads use it too, and an icon arrow's shaft
    stops inside its head.
  - **Pause and ? did nothing during WATCH.** The HUD reads a button press from `GestureInput.LastButtonTap`, which
    only `TouchBegan` wrote, and while a demonstration has the hands (`GestureInput.Demo`) real touches never reach
    it. A press on a button is now recorded during the demonstration too (anywhere else it still only pulses WATCH's
    bars), so pause and ? (and the pause card's buttons) work in every state.
  - **SILENT TAKEDOWN didn't work** (in the lesson and on the lookouts). The takedown (`HeroFarV4.TryTakedown`) needs
    him crouched when the tap arrives, but the crouch ended the moment its finger lifted (`HeroMovesV4.UpdateIdleV4`),
    and a tap counts when it lifts. So the tap made with the crouching thumb itself, the natural way with one thumb
    and the only way with a mouse (one pointer), always found him standing: it was an ordinary strike, which makes
    noise (`Enemy.Noise`), and the lookout turned (HEY!). Only a second finger tapping while the first stayed down
    worked. Now he stays crouched, still, for 0.8 s after the crouch is let go (until he walks, or the moment passes;
    game time, so the training's freeze holds him down while it waits), and the tap within it takes the man down.
    The armed takedowns (pipe, sword) get the same grace. (Checked: the running finger's slide, the walk-into-clinch
    removal and the arm's-length stop don't touch the crouch, the clips are present, the lookout is unchanged.)
  - **The words a touch brings up in WATCH** ("watching · your turn is next") moved from the bottom bar, where they lay
    on the man and the pads, into the band under the steps; the guides keep above WATCH's bottom bar (a track too short
    for a sure swipe starts further back instead of running into it).
  - **Checked:** `tools/ui_audit/run.sh` on 16:9, 18:9, 19.5:9, 20:9, 21:9, 16:10 and 4:3 (now with the WATCH corners,
    mark and words): clean. Compiles; not yet played.
- **END IT: every boss's last moment is the player's** (story and fight mode; `Level/EndIt.cs`).
  - **The moment:** when a boss's health runs out (`Enemy.FinalBlow` holds him at the last of it, staggering), time
    drops to 0.08×, the edges darken and a heartbeat plays. A red ring pulses on him with **END IT · TAP**.
  - **The tap:** for 0.4 s nothing counts, so the punch being mashed when he broke doesn't fire it. Then one tap
    anywhere plays his finish; with no tap for 3 s it plays by itself.
  - **Meanwhile:** nothing else the player does lands, and nothing touches the hero. A tap on pause or ? is a button,
    not the tap, and the clock stops while paused.
  - **Wiring:** every `Enemy.StoryFinale` is wrapped in `EndIt(...)`, so the moment comes first in fight mode's
    finish (ArenaFinish) and in each chapter's own boss ending: the Foreman, the Driver, the Cleaner, the Handler,
    the Warden (fortress and Kessel) and Voss.
  - **Next:** each boss gets his own signature finisher behind it, starting with the Foreman's.
- **The Foreman's finisher** (`fin_foreman` for the hero, `fin_foreman_v` for him; the story FBX; the user's design).
  - **The move:** reeling from the last hit, he throws a huge overhand haymaker. The hero slips inside and traps the
    wrist (A, f16). A stomp to the side of his lead knee (B, f24) drops him onto that knee. The hero takes the plum and
    drives two rising knees into his face (C1 f38, C2 f47, the second bigger). Then the hero lets go, steps back and
    spins: a back kick into his chest as he rises (D, f63, the launch).
  - **Holds:** A f16-19, B f24-25, C1 f38-39, C2 f47-49, D f63-65.
  - **The clips:**
    - The hero's clip has 84 frames, hitFrame 63, no endShift. He spins round to his guard (idle frame 0), still and
      watchful.
    - The Foreman's clip has 67 frames (no hitFrame) and is played on his own body at 1.45 scale. His root is 1.35 m
      in front of the hero's at frame 0.
    - He ends lifted back off his feet, matching `knockdown` near its frame 6. The game then flies him to the skylight.
  - **The module:** a new `tools/blender/v4_finishers.py`, one finisher per boss. Its helpers are shared:
    - placing a scaled boss (`Place`)
    - measuring the gap between two bodies (`gap`, `check`)
    - the preview sheet of the pair (`preview`)
    - `--check` and `--preview` from the command line
  - **Checked:**
    - Contacts at the hits:
      - trap hands -2.6 / +0.6 cm on his forearm
      - stomp sole -1.1 cm on his knee
      - plum hands 0 to ±0.9 cm on his head
      - knees -0.8 / -1.4 cm into his face
      - heel +1.9 cm off his chest
    - The worst other overlap is the gripping forearm, 4 cm into the side of his head as the snap-back starts
      (f40, f43).
    - The floor:
      - nothing of either body is under it
      - his kneeling knee rests at +3 mm
      - the feet are at the rig's usual 6-9 mm
    - Only the story FBX and the JSON changed: two new clips, every other clip identical. `check_v4_fbx` passes.
  - **Preview:** `docs/previews/v4/fin_foreman.png`, both together, side view, every 2nd frame.
  - **Not yet in the game:** the code side (placing him, playing the pair, the launch) is separate.
- **TIMBER, the Foreman's finisher, in the game** (`Level/Finishers.cs`), behind END IT in chapter 1 and his fight-mode
  round.
  - **The player:** `PlayFinisher` does the same for every boss:
    - anything in the hero's hands goes down at his feet (the finishers are bare-handed);
    - both are put on their marks (the cut to the first shot hides it), and both clips play at once;
    - each blow lands on its frame with its sound, hit-stop, shake, slow-mo or flash;
    - three shots: over his shoulder, in close on the two, then wide side on.
  - **Chapter 1:** at the spinning back kick the existing ending takes over (`BeginEnding(b, launched: true)`): his
    knockdown starts six frames in, where `fin_foreman_v` leaves him tipping back, and he flies under the skylight as
    before.
  - **Fight mode:** `BossFinish` plays the boss's own pair when it has one, in place of the string, then the same
    fall, hold and out. ArenaFinish's E and F + G became their own steps (`FnFall`, `FnHoldOut`) so both paths share
    them, and a new end, `FnEnd.Down`, is for a finisher that leaves him down already.
  - `ClipPlayer.Seek` starts a clip partway through.
- **THE BELL: the Warden's finisher** (`fin_warden` + `fin_warden_v`, `tools/blender/v4_fin_warden.py`, StickmanV4_story.fbx;
  112 frames each, keyed to the same frames). Not wired into the game yet.
  - **The pair:** the hero's root at 0 facing +x, the Warden's 1.45 m away facing him, on his 1.22 body. Every contact is
    measured on both bodies as the game shows them (his shapes scaled about his root).
  - **The beats:** the Warden, rocked (hit_front's frame), throws his last wild haymaker. The hero ducks in under it
    (7 mm under his arm) and spins on the ball of his lead foot. The back of his right elbow lands on the jaw at f18.
    The Warden's head snaps round and he staggers away, half turned. The teep goes into his belly at f40 and doubles
    him over. The hero leaps, elbow up, and drives it down on the crown of the bowed head at f66 (held 7 frames). The
    Warden's legs go; he sags and topples back onto his back, landing exactly on `lie`'s first frame. The hero lands,
    steps in and stands at his feet.
  - **Contacts:** 3.4-4.4 mm at each hit frame, sinking to 6-9 mm through the hold. Nothing else touches: 7 mm is the
    closest the bodies come outside the blows.
  - **The floor:** planted feet at the rig's usual 3-7 mm. The Warden lying rests 3 mm above it (3.7 mm scaled).
  - **Where they end:** the Warden's hips 0.68 m past where they started (endShift -0.56 in his own frame). The back
    of his head is 0.90 m past his hips. The hero ends at +0.87 (endShift), at the Warden's soles.
  - **The measuring kit** (also for the next finishers): the bodies' exact shapes, a signed-distance gap between any
    parts of two men at any scale, and a pair report (`python tools/blender/v4_fin_warden.py`).
  - `v4_lab --preview` now draws a partner at his own scale. Preview: `docs/previews/v4/fin_warden.png`.
  - The JSON's hitFrame is the big beat (66, THE BELL); its reach is the pair's distance (1.45).
- **THE STUDENT: Voss's finisher** (`fin_voss` + `fin_voss_v`, `tools/blender/v4_fin_voss.py`, StickmanV4_story.fbx;
  84 frames each). Not wired into the game yet.
  - **The pair:** Voss 1.15 m away on his 1.04 body, both bare-handed.
  - **The beats:** from hit_front's rocked frame, Voss settles into the kata's stance, open-handed, and the hero opens
    his hands into the same stance. The three strikes: the chop from his right ear (f19), the left palm (f27), the
    right spear-hand at the throat (f35). The hero meets each with its mirror (left, right, left), hand against hand,
    each held 2 frames. On the third his left hand turns over Voss's wrist and grips it: the trap. He pulls Voss onto
    his front foot, steps in, and lands his right palm on the centre of the chest at f46 (held 6 frames). Voss is
    driven back, reeling on his feet, arms out, his eyes on his student. The hero holds the finished strike, then
    lets it down and stands.
  - **Contacts:** the parries 2 mm, sinking to 4 mm, forearm and hand against forearm and hand (this body's wrist
    ball is thicker than the hand, so palm-to-palm meets at the wrists). The grip is 3 mm. The palm is 4 mm, sinking
    to 8 mm. Elsewhere the bodies stay 8 cm or more apart.
  - **The floor:** planted feet at the rig's usual 3-6 mm.
  - **Where they end:** Voss's hips 0.70 m back from where they started (endShift -0.72 in his own frame), mid-stagger
    with his weight past his back foot, ready to go into a backward stagger. There is no `stagger` clip yet, so
    StoryFinale falls back to hit_front; stumble_back is the nearest. The hero ends at +0.21 (endShift), standing.
- **THE BELL and THE STUDENT in the game** (`Finishers.cs`).
  - **The Warden:** END IT, then THE BELL, in chapter 6's great hall and in his fight-mode round.
    - When the clips end, both men are moved on by their end shifts (his scaled ×1.22), so his root sits under his
      hips on `lie`. `ShiftInto` holds the body still through the blend with a rig offset that eases out.
    - The story then carries on: he talks, propped up (`lie_up`), keeping the facing the finisher gave him.
    - The chain is now spawned 1.25 m past him; it used to land inside his head.
  - **Voss:** END IT, then THE STUDENT on the last roof.
    - He's kept where he stands, on the broken edge's side (`bossSide`), and the hero is placed.
    - After the palm he reels back (`stumble_back`), then steps back (`retreat`) to the edge as the story drives him.
    - The fall no longer teleports the hero, and nothing else happens on the roof while the finisher plays.
  - **Fight mode:** a finisher that leaves him down settles the same way before the DOWN title.
- **The Driver's finisher, THE LAST FARE** (`fin_driver` for the hero, `fin_driver_v` for him, and `fin_driver_hold`;
  the story FBX; the user's design).
  - **The move:**
    - His last desperate overhand right misses over the ducking hero (A, f12) and spins him round, his back to the
      hero. Both men's trunks stay at depth 0, so stepping round behind him would go through him; the miss turns
      him instead.
    - The hero takes the rear waist lock (B, f22).
    - The release German suplex: the hero's hips pop under his, the arch, and he lets go at the top. The Driver
      lands back over the hero's head, on his neck on the asphalt (C, f39, the big beat). The hero holds the
      bridge.
    - The hero rolls on through backwards and comes up spinning past the camera. He drops onto one knee on the
      Driver's thigh as the Driver props himself on his elbows, and closes a fist in his collar, the other fist
      cocked (D, f62).
  - **Holds:** A f12-13, B f22-24, C f39-42, D f62-76 (the fist riding his chest as he heaves).
  - **The clips:**
    - Both pair clips are 76 frames. His root starts 1.2 m in front of the hero's, at 1.12 scale.
    - JSON hitFrame: 39 for the hero.
    - endShift: -0.645 for the hero, +1.889 for the Driver (in his own units; 2.11 m at his size).
    - The Driver ends exactly on lie_up's first frame and the hero on fin_driver_hold's, both turned round from
      their roots. The hand-over moves each root by its endShift and turns each to face the way the body does (the
      Driver +1, the hero -1). Checked: no joint moves at the cut (0.00 mm).
    - The hero's root then stands 0.27 m on the Driver's +x side. This mirrors DriverFinale's old layout: there,
      kneel_hold's fist was 0.57 m short of lie_up's collar and 0.3 m too high, wherever he knelt.
  - **fin_driver_hold:** an 80-frame loop of the end pose.
    - It breathes, and the cocked fist trembles slightly.
    - The gripping fist follows lie_up's heave (one every 16 frames), so the two loops stay in step when they
      start together.
  - **The module:** `v4_finishers` gains these shared helpers:
    - `turn180` and `unwrapped`: the same pose turned half round; angles that take the short way round
    - `shrug_kept`: an arm unwrapped past 100 degrees still gets the right collarbone lift
    - `Pair` options for the preview's framing and for the loops after the pair (`hold`, checked frame by frame)
  - **Checked:**
    - The miss clears the hero's head by 6 cm.
    - The lock's hands sit 1.5 cm into his waist (the grip).
    - His prying hands grip the hero's forearms, his fingers 1.6 cm round them at most.
    - The knee rests on his thigh (-0.2 cm).
    - The fist is on his shirt (+0.3 cm) through the pair and the whole hold loop.
    - No other overlap is worse than 0.4 cm.
    - The floor:
      - nothing of either body is under it
      - his upper back lands on it at the slam (+3 mm)
      - the feet are at the rig's usual 3-10 mm (the slam's recoil dips the bridged hero's shins 1 cm)
    - Only the story FBX and the JSON changed: three new clips, every other clip identical. `check_v4_fbx` passes.
  - **Preview:** `docs/previews/v4/fin_driver.png`.
  - **Not yet in the game:** DriverFinale is to be mirrored and to play fin_driver_hold in place of kneel_hold
    (code, separate).
- **THE LAST FARE in the game** (the Driver: chapter 2's street and his fight-mode round).
  - **The finisher:** END IT, then the duck under his overhand, which spins him round; the rear waist lock; the release
    German suplex onto the asphalt (held in slow motion); the roll through, up onto a knee on his thigh, a fist really in
    his collar.
  - **The hand-over is a cut:** both are moved on by their end shifts (his scaled ×1.12), turned round at once
    (`Fighter.SetFacingNow`, `ClipPlayer.StopTurn`, never an eased spin), and cut into `lie_up` and `fin_driver_hold`, a
    breathing loop of the grip in step with his heave.
  - **The interrogation (DriverFinale)** now plays from there, the other way round: the hero at his feet's side, and
    every shot mirrored with it.
    - The close shot is on the real grip at his collar. It used to look at the old `kneel_hold` fist, which hung in the
      air over his knees.
    - After the interrogation the hero runs off past his feet.
  - The finisher player gained an ordered shot list (`shots`) and cut-and-flip endings (`cutAtEnd`, `flips`), and a miss
    or a duck doesn't flash.
- **SLEEPER: Silas's finisher** (chapter 3; `tools/blender/v4_fin_silas.py`, StickmanV4_story.fbx).
  - **The clips:** `fin_silas` (the hero) and `fin_silas_v` (Silas, played on his body scaled 1.05), 156 frames each.
    At frame 0 his root is 1.3 m in front of the hero's, facing him, on hit_front's frame 4; the hero is on idle's
    frame 0.
  - **What happens:** he twists round and dives for the knife behind him onto his hands and knees, the right hand
    clawing for it. The hero closes in three steps and takes him from behind as he rises. They sink together: the hero
    sits back on his heels, Silas is pulled onto the floor between his knees. The squeeze. He claws at the forearm with
    one hand and reaches for the floor ahead with the other, three times, weaker. LIMP: the reaching hand drops onto
    the floor. The hero lets go, knee-walks back lowering him, and lets him roll onto his face. He comes up onto one knee
    at his head.
  - **Beats (hit-stops):** LOCK f30 (the JSON's hitFrame), SQUEEZE f48, LIMP f100.
  - **Ends:**
    - Silas on `prone`'s frame 0 at endShift -0.238 (his own space: his hips 0.25 m further from the hero than his
      root), playing prone's last 6 frames into it.
    - The hero on one knee at Silas's head, facing +x, endShift 0.4375.
  - **Why the hold looks as it does:** the heads are 0.42-0.44 m round and both bodies move in one plane, so they can't
    sit cheek to cheek. With both sitting, the hero's arm (0.26 m upper arm) can't reach round to the throat. So the
    hero sits up on his heels above him:
    - the choking arm wraps the near side of his jaw, the fist at the front of his throat;
    - the left palm is on the back of his head, on the far side;
    - the hero's head is tipped back beside his.
  - **Checked** (every frame; `python3 tools/blender/v4_fin_silas.py [--every]`, the bodies' own shapes, Silas at
    his scale):
    - In the hold, the choking forearm is -1.2 to +2.7 cm from his jaw and head on most frames. The arm stays round him
      throughout, but the forearm opens to 6 cm on f43 and f69 as he lunges.
    - The palm is -0.5 to +0.2 cm from the back of his head; his clawing hand is +0.2 to +2.2 cm from the forearm.
    - The hero's chest is 0.1-7 cm from his back (mostly 1-2 cm).
    - The deepest any part goes into the other body is 3.4 cm: the hero's shoulder ball against Silas's head as he
      arches on the squeeze (f49-50). Elsewhere it is under 2.7 cm.
    - The floor: lying and kneeling contacts are 2-3 mm above it; standing feet are within 9 mm.
  - **The kit** (used by the other finishers): two bodies in the world at any scale and facing, the gap between any of
    their bones, feet and knees for a man turned round. `v4_lab --preview` now draws a partner at his scale
    (`partner[5]`).
  - **Build note:** the build's temp .blend is shared between worktrees; build with TMPDIR set to a folder of your own.
  - **Not yet seen in play:** checked in Blender only (preview `docs/previews/v4/fin_silas.png`).
- **SLEEPER in the game** (Silas: chapter 3's bedroom and his fight-mode round).
  - **The finisher:** END IT; he dives for his knife and is taken from behind as he rises; the rear naked choke, down
    onto the floor together; he claws at the arm and reaches for the blade; he goes limp (slow motion, a heartbeat); he's
    laid face down (`prone`), and the hero comes up on a knee.
  - **Story:** the fade to black and the chair follow as before.
- **BROKEN GRIP: the Handler's finisher** (chapter 4; `tools/blender/v4_fin_handler.py`, StickmanV4_story.fbx).
  - **The clips:**
    - `fin_handler` (the hero) and `fin_handler_v` (the Handler, on his body scaled 1.25), 128 frames each.
    - `fin_handler_hold` and `fin_handler_hold_v`: the interrogation's loops, 72 frames each. Start both together.
      Frame 0 of each is exactly its pair clip's last frame, and the loops close exactly.
    - At frame 0 his root is 1.3 m in front of the hero's, facing him, on hit_front's frame 4; the hero is on idle's
      frame 0.
  - **What happens:**
    - He lunges and locks his arms round the hero's hips, lifting him off the floor; the hero is arched back, his feet
      kicking.
    - The hero's headbutt, then both palms clapped onto his ears. The grip breaks.
    - The hero turns in, hip under his belt, and throws him over his back. He turns over in front of the hero and lands
      flat on his back.
    - He rolls over, onto hands and knees, up onto his knees facing the hero. The hero pulls his head down onto the
      rising knee.
    - He sags onto one knee, passing through kneel_hurt's own first frame. As he looks up, the hero drops to his
      right knee, takes him by the collar with his left fist and cocks the right.
  - **Beats (hit-stops):** HUG f10 (the JSON's hitFrame), HEADBUTT f24, PALMS f30, SLAM f54, KNEE f90, GRAB f114.
  - **The ending is turned round:**
    - A hip throw lands the thrown man on the far side of the thrower, and both bodies move in one plane. So to end
      face to face, both have turned half round: the Handler (hips at x -0.86) faces +x, and the hero (hips at
      x +0.04) faces -x.
    - Keep both roots where the finisher left them (the hero at his, the Handler 1.3 m in front of it facing -1) and
      play the two holds. Hips to hips they are 0.90 m apart.
  - **Not kneel_hurt at the end:**
    - A real grab can't be made on kneel_hurt's first frame: his 0.52 m head hangs over his collar.
    - Measured at 0.9-1.2 m spacings: from in front, a kneeling hero's arm goes 6-10 cm through that head, or the
      two heads meet.
    - So he ends held up by the collar in a kneel of his own: kneel_hurt's legs, the trunk pulled up, the head lolling.
  - **Checked** (every frame; `python3 tools/blender/v4_fin_handler.py [--every]`, his scale counted):
    - The headbutt is -0.4 cm. Both palms are 0.0 cm on his ears. The knee is 1.4 cm from his face.
    - The collar fist is -0.2 to +0.8 cm through the holds. His hands at the small of the hero's back are 0-7 cm.
    - The deepest any part goes into the other body:
      - 7.3 cm, as his forearms close round the hero (f10-12);
      - 6 cm, his forearm against the hero's thigh while lifted (f25, f31-32);
      - 4.8 cm, the hero's forearm on his head pulling it onto the knee (f90);
      - 4.7 cm, the hero's hand on his arm at the load (f46);
      - under 3.4 cm everywhere else.
    - The floor: lying and kneeling contacts are 1.5-3 mm above it; standing feet are -3 to -7.5 mm. The hero's toes
      go 2 cm under on landing (f34).
  - **Not yet seen in play:** checked in Blender only (previews `docs/previews/v4/fin_handler.png`,
    `fin_handler_hold.png`).
- **BROKEN GRIP in the game** (the Handler: chapter 4's car park and his fight-mode round). Every boss now has his own
  finisher.
  - **The finisher:** END IT; his bear hug lifts the hero off the floor; a headbutt and both palms on his ears break it;
    a hip throw flat onto the concrete; the knee as he comes up; on his knees, held up by a fist really in his collar,
    the other cocked.
  - **The holds:** the pair cuts straight into the interrogation's loops (`fin_handler_hold`, `fin_handler_hold_v`),
    with the roots kept where the pair has them (`keepRoots`).
  - **TheAddress:** the hard cut to the van places the two in line in that layout (his body on the old spot), with
    every shot mirrored. When the hero lets go, `FinRelease` puts each root under his body, turns it, and cuts: him to
    `lie_up`, the hero to `idle_loose`, on the cut to the hero's close shot.
  - **Fight mode:** the grip holds 1.2 s, then the same release before the DOWN title.
  - **Why not `kneel_hold`:** at the old spacing its fist was 16 cm from his collar and inside his hanging head, and no
    kneel could reach it there (the agent measured spacings of 0.9–1.2 m).

## Chapter 5, THE ROAD, rebuilt: the car nose first, every shot re-blocked, the walkie as a real model
- **Why the car went sideways:** `StoryRoad` set `RoadCar.rotation = RoadPlan.CarRotation(dir)` on the imported mesh.
  That rotation is right only for an object whose own frame is the car's (+x its nose). The FBX import keeps
  Blender's axis conversion in the object's rotation (its mesh is Blender's frame with x mirrored), so overwriting
  it threw the conversion away: the car went up the hill lying on its side, nose back, and its headlights rode
  along wrong. The wipers had the same fault: their pivots' `localRotation` was reset to identity under the
  cabin's import rotation, which stood them up off the scuttle.
- **The fix, robust to any import axes:** `RoadBuilder` gives the car clean pivots, set up at rest at the stop,
  facing +x. `RoadCar` sits on the road. Under it, `RoadCarBody` rides on its springs and carries the body mesh,
  the cabin and the headlights. Each wheel hangs off `RoadCar` as `RoadCarWheelXX`, which the front pair steer about
  y, with `RoadCarWheelXX_Spin` under it rolling about z. The cabin's own pivot puts it inside the body, with the
  wipers on pivots of their own. Only pivots are ever turned.
- **The drive** (`StoryRoad.Drive`, `RoadDrive` in `RoadShots.cs`):
  - The car follows a Catmull-Rom curve through `RoadPlan.Path`, so it turns smoothly through the hairpins instead
    of snapping from one 5 m chord to the next.
  - Speed follows the road: 5.2 m/s on the straights, 3 m/s round a hairpin, braking for the tightest bend 14 m
    ahead and into a real stop in the floodlight.
  - The body rolls out of the bends (1.2° per m/s² sideways), dives under braking and squats pulling away, and has
    a little road in it.
  - The wheels roll at the car's speed, and the front pair steer `atan(wheelbase × curvature)`: about 20° in the
    tight left-hand hairpins.
  - The drive is told in ellipses. Each part of the chapter starts on a cut at its own stretch of road, and each
    outside cut puts the car at a fixed spot, so the outside shots fall where the story is, whatever the player's
    pace: the first leg, the first hairpin, the strike on the second leg, the third hairpin, the last one.
- **The cabin rides in the car**, so the hill, the barriers' reflectors and the cat's eyes pass the windows, and the
  fortress first appears in the windscreen at 5.8. Before, the cabin stood parked at the top of the hill facing the
  fortress, so it was in view from the first minute. He is posed in the body's frame every frame, and the walkie
  stands on the passenger cushion leaning on the backrest, facing the dash, riding in the cabin.
- **Every shot re-blocked:**
  - **Rigs:** the shots are data in `RoadShots.cs`. Inside, they sit in the car body's frame, and the camera leans
    with the car.
  - **The face and the two-shot are filmed from the bonnet, through the windscreen.** Inside, his 40 cm head was a
    black disc filling the frame. The car's glass is now its own object, `RoadCarGlass`: dark and half see-through
    from outside, culled from inside.
  - **The two-shot of nobody:** him on one side, the empty seat on the other with the walkie stood on it.
  - **The other interior shots:**
    - his hand on the ivory rim, against the windscreen;
    - the insert on the walkie, its screen lighting while her voice comes through;
    - the battery close-up;
    - his POV down the road;
    - over his shoulder from between the seats, with a lifted version at 5.8 so the fortress shows between the
      mirror and his head.
  - **New outside shots:**
    - 5.1: a wide from the south-west, all the hairpins and the fortress on top, with a slow push;
    - 5.1b: low outside the first hairpin, the car coming round nose first, its lamps into the lens;
    - 5.4: the strike right over them, the hill lit, the car small on it;
    - 5.6: a breath, the car round the third hairpin from above;
    - 5.8: the last hairpin from above.
  - **The 5.8 POV** lifts to the fortress up the last straight, the lens closing from 44° to 20° on the strike.
  - **5.9:** he takes the walkie off the seat before he gets out.
- **The last shot** ("from distance nothing is properly visible"):
  - **Before:** 10 m off with a 40° lens. The cliff filled half the frame, the fortress was a speck behind a pine,
    the floodlight cone showed as a white card, and the car was out of frame.
  - **Now:** a long lens from 60 m down the road, 1.7 m up, closing from 15° to 11° as he walks past the parked car
    into its headlights. The compression stands the fortress's gate, keep and floodlit wall right over the small
    car and the small black man in the light. A strike lights it all at 3.4 s, and the card fades in over the
    move's end.
- **The set** (`build_road_set.py`, re-baked):
  - **The car:**
    - its wheels are separate objects with a block tread;
    - its glass is split out;
    - its cabin is opened: the closed lofts had a flat face across the car at the belt line, a black floor through
      the cabin once it rode inside;
    - its chrome is night-dull and its tail lamps dim, because baked bright they made its back read as its front.
  - **The cabin:** toned so the ink figure reads against it: pale cloth seats and headliner, an ivory wheel rim, and
    night light through the side windows.
  - **New `RoadSide`:** cat's eyes down the centre line, kilometre stones, rockfall warnings, and a roadside shrine
    with two candles on the outside of the second hairpin.
  - **Road and sky:** brighter road lines, and a lighter skyline so the ridges and the fortress stand against it.
  - **Pines:** a dense band up the slope over the last leg and the top road, which was a bare pale slab beside
    every view of the fortress.
  - **`RoadBuilder`:**
    - the headlights are three-plane beams that read from any side, with a long pool up the road;
    - the stop's floodlight cones are beams, not flat cards;
    - a beam runs down the wall from each of the fortress's floodlights;
    - two searchlights comb the cloud;
    - the storm glows behind the fortress.
  - **Partial re-bakes:** `--only=` re-bakes some parts and keeps the rest. The unwraps are deterministic (checked
    by UV checksums), and the new geometry uses random streams of its own.
  - **The storm stays dry**, as the fortress doc rules: the first drop falls in the finale. The story rows'
    "rain" became the wind.
- **The walkie-talkie** (`tools/blender/build_walkie.py` → `Resources/Story/Props/Walkie.fbx` + its 1024 bake;
  `MakeWalkie`):
  - **Size:** about 9,700 faces against the old four primitives.
  - **The shell:** a chamfered moulded front housing, and a battery pack on its own seam with a latch.
  - **The front:**
    - a speaker grille with 37 real holes over dark cloth, in a recess with a raised lip;
    - an LCD in its bezel showing channel 07, signal bars and a battery icon;
    - three keys, a status LED bezel and lens, mic slots, two screws and a model plate.
  - **The sides:** ribbed rubber grips, a ribbed push-to-talk bar with two keys under it, and the jack's rubber flap.
  - **The top:** fluted volume and channel knobs with index marks, and a segmented antenna: a ringed boot, three
    tapering segments with collars and a ball tip.
  - **The back:** a belt clip on its hinge pin with ribs, four screws, and the battery label.
  - **The base:** charging contacts, and a lanyard eyelet on the side.
  - **The same frame as before** (root at the base's middle, +y up, front −z, antenna at +x, 60 × 130 × 35 mm), so
    every hold still lines up. `AlignProp` reads the FBX's axis marks, as the sets do.
  - **The battery pip** (`WalkiePip`) now sits in the LED's bezel, in the road and in the walk-out.
  - **Her voice lights the screen** (`WalkieBacklight`, `walkieRxUntil`).
- **Shot previews without Unity:** `tools/blender/road_shots.py` rebuilds every shot at 19.5:9 with the game's
  letterbox and lines (`docs/previews/road/`):
  - the set as the game shows it: the bakes unlit, back faces culled, the lightning bake on the strikes;
  - `RoadBuilder`'s additive extras;
  - the car's pivots driven by a port of `Drive`;
  - the V4 body in `sit_drive` / `sit_drive_talk` / `walk`, with the ribbon;
  - the walkie on the seat or in the hand;
  - the code's cameras, read from `RoadShots.cs` and `RoadPlan.cs`.
  - **Its modes:** `--before` renders the old chapter, `--filmstrip` the car along the road, `--walkie` every place
    the walkie is used (old and new side by side).
- SceneVersion 58.
- **Seen while previewing, not changed here:** `FighterFactory.BuildEyes` puts the V4 body's eyes 0.19 m over the head
  bone and 0.2 m out. The V4 head mesh's centre is about 8 cm further forward, so both eyes sit inside the head and
  his face is a plain black disc. The road's face shots are composed for that silhouette.
- **His eyes are back** (every chapter, every fighter). `FighterFactory.BuildEyes` put them on a ball 0.19 m straight
  up from the head bone. On the V4 body the stance tips the head forward, so the real ball sits about 8 cm ahead of
  that, and the eyes ended up inside it: every face was a plain black disc (found during the chapter 5 rebuild).
  `HeadBall` now measures the ball on the skinned mesh as it stands: its width gives the radius, and the centre is that
  far under its top. The eyes go on its surface. If the mesh can't be read, the old guess is kept.

## THE WHOLE STORY, rebuilt to the story as it now plays (docs/story/story_v2.md §9)

The recap was written before most of the story's current shape (the katana and the memories in chapter 1, INSTINCT,
the finishers, the Driver's and the Handler's interrogations, the chair and the call, the road, Kessel Hill v3, the
roof's duel and choice, the walk-out). It is now a narrated recap, made to be understood by someone who skipped half
the game.

- **Its structure:** the title; WHO'S WHO (ten portraits, a line each); three acts on the timeline, I · WHO HE WAS
  (6 cards), II · ONE NIGHT (3), III · THE WAY HOME (12); WHY IT HAPPENED (eleven links); HE CAME HOME. 21 cards
  (was 17): Ch1, Ch2 and Ch3 have two cards each now, Ch6 four (Kessel Hill, the last roof, the duel and the fall,
  the walk-out); "THE ORDER" is folded into SILAS (his father's order and Silas's line side by side).
- **A card:** a picture with a slow push-in towards its subject and a dissolve into the next; when, its name, two or
  three plain sentences that come in one by one at a reading pace, then the game's own line, word for word. Backstory
  cards say in which chapter he learned it and draw an arc on the timeline to it; chapter cards name the boss's
  finisher (TIMBER, THE LAST FARE, SLEEPER, BROKEN GRIP, THE BELL, THE STUDENT). The threads are chips in their own
  colours, lit when a thread enters, and lanes in the same colours along the timeline, woven up to the card on screen.
- **Fixed against the code:** the Foreman's line ("The old man wants the book", not "his book back"); V.'s call ("A
  detective at your door... you know what that looks like to me", not "...son. You know..."); Maya's question ("Are
  you a bad man?" is its own line); "It was never a trade." (no ellipsis); "Every order signed V." and "Forty-one names"
  were joined in the wrong order; chapter 5's card is THE ROAD ("OVER AND OUT" is the walk-out's); "No. I came home." is
  the card line, not what he says. Dates the game never gives are gone (TWENTY YEARS AGO, EIGHT YEARS AGO, LAST WEEK,
  11 PM) for what it does show (at nineteen, six years ago, recently, that night).
- **Timing from the words:** a card lasts as long as its words take to read (3.6 words a second, `RcReveal`); one
  clock, stopped while the game is paused (the old cards ran on behind the pause card). About 5:15 in all.
- **Controls:** tap / left third / keys as before, and a tap on the timeline jumps to that card; SKIP goes to HE CAME
  HOME. Taps on the pause button and SKIP no longer also turn the card.
- **Its score**, `music_recap`, is re-cut to the new timeline: `make_score.py` reads `StoryRecap.cs` (its numbers and
  words) and works the timeline out by the same rule, five movements on the acts, 316 s (was 150 s, against cards that
  already ran 219 s). `Sound.MusicSeek` carries the score with a jump (a crossfade on the other music source).
- **The stills on the current body:** `render_flashbacks.figure` builds V4 (`v4_rig`: the old side-plane poses carried
  over by `transfer_frame`, as the game's own old clips are; `STILLS_RIG=v1` for the first body), so every memory
  still the chapters flash and the recap shows was re-rendered: flash_1–8, wed_1–8, maya_1–4, elena_1/3, taken_2/3,
  voss_1–3, vphoto (the rest have no ink figure in them and came out byte for byte the same). Elena and Maya stay the
  memories' own drawn figures.
- **New pictures** (`tools/blender/render_recap.py` → `Resources/Story/Recap`): the WHO'S WHO portraits in each
  character's look (StoryControls.Dress, re-made on the V4 body); the street after THE LAST FARE, the last roof, Voss
  hanging from the edge, the walk-out, Elena's grave with her walkie; the road and the hill rendered by `road_shots.py`
  at 16:9 (the real set and body). Drawn in code: the key and V.'s note, the open box, the phone on the floor (the old
  @road and @grave are replaced by real pictures).
- **Preview without Unity:** `tools/ui_audit/recap_preview.py` mocks the screens from the code's own data and numbers
  (`docs/previews/recap_cards.png`, `recap_layout.png` at 20:9, 16:9 and 4:3, `recap_all_43.png`); every card's words
  fit at all three.
- Not verified: the recap in Unity (IMGUI can't run here: the mock uses Pillow's text measuring, not Unity's), the
  score's seek on a device, the re-rendered flashes in their scenes.

## 2026-11-30: Chapter 7, the hall: the drawer scene re-staged

The video from the phone showed three problems in the drawer scene: the hero wasn't visible, the drawer wasn't visible,
and nothing moved. The causes:
- The cabinet stood where the hall is 72 cm wide, between it and the solid staircase. Every camera ended up inside the
  stairs (the black frames under "Papa, I'm hungry!") or right behind his head (the black shape over the drawer).
  The wide hall shot was blocked by the stairs, so he wasn't in it.
- He only stood there in idle: no hand on the drawer, no book in his hand. The drawer slid by itself, behind him.

The fix:
- **The set (`build_epilogue_set.py`):** the cabinet moves to where the hall is its full 2 m wide (`CAB_Y` 14.72,
  between the living room's door and the foot of the stairs). Its photo, the pendant lamp and the lamp's light move
  with it. The picture that would have landed in the living room's doorway moves up the corridor. Rebaked;
  `EpiloguePlan.HallSpot` is now his stand at the cabinet (`STAND`: the drawer's front 0.56 m ahead, its middle 0.08 m
  to his left). SceneVersion 59.
- **His clip, `ep_drawer` (`tools/blender/v4_ep_home.py`, 430 frames):**
  - he looks up at her photo, looks down, steps in and pulls the drawer open by its knob;
  - he takes the book from inside his coat and holds it up before his chest ("Forty-one names.");
  - he leans in, lays it in the drawer and rests his hand on it ("Somebody should remember them. It'll be me.");
  - his hand goes to the drawer's front, ready, pushes it shut stepping in, lets go, and he looks up at her again.

  His left hand does the work (the camera's side, with Maya's ribbon on it). Every frame it touches the knob, the
  book or the front, the arm is solved onto it (worst miss 0.6 cm), so the drawer moves under his hand.
- **The scene (`StoryEpilogue.EpHall`):**
  - **Coming in:** they come in by the back door; Maya runs ahead into the kitchen; he walks up the hall to the
    cabinet (a wide shot from the front door's end) and turns to it.
  - **At the cabinet:** the clip plays and the shots cut on its clock: over his head to her photo, a low two-shot of
    him looking up at her, him and the drawer head to foot, the book in his hand against the light wall, down into
    the drawer, then him with his hand on it.
  - **The drag:** it now scrubs the push (**DRAG LEFT**: the drawer goes in towards the wall). His hand pushes the
    drawer shut under the player's finger, and he breathes while it waits.
  - **Leaving:** a crane-and-tilt up to her photo. "Papa, I'm hungry!" turns his head to the kitchen; "...Coming.",
    and he walks down the hall and in at the kitchen's door. A door closes, and the camera goes slowly to her photo
    over the shut drawer.
  - **In sync:** the drawer's travel and the book follow the clip's frame (`EpDrawerOpen`, the same curve as the
    module's). The book rides his wrist from his coat until it's laid, then lies in the drawer and goes in with it.
- **The camera numbers:** in `HallShots.cs`, read by both the game and the preview.
- **The book (`MakeBook`):** two dark boards and a spine round a pale block of pages. A black book was invisible in
  his black hand and in the dark drawer. Its size is unchanged, and the roof scene gets the same book.
- **Shot previews without Unity:** `tools/blender/hall_shots.py` renders all 18 shots in the rebaked set
  (`docs/previews/hall/`, `_sheet.png`):
  - the bakes, unlit;
  - the drawer by the clip's clock;
  - her photo;
  - the V4 body in `ep_drawer` / `walk`, with the ribbon;
  - the book where the code puts it;
  - `HallShots.cs`'s cameras.
- **Not drawn in the preview:** Maya, and the head turn to the kitchen (a `PuppetRig` turn in the game).

## 2026-11-30: The walk-out and the grave: no sword, the walkie in hand and seen

- **The sword:** after the Voss fight his weapon style was still the sword, so the walk-out had him carrying it.
  `CineArm(Fists)` now runs at the dawn on the roof (he picks up the book empty-handed) and again at the start of
  the walk-out. Whatever he fought with stays on the roof.
- **His walkie:** in his left hand the whole way, hers in her right (she walks on his right, hand in his; the arms
  are named, not found by distance, because the bones are where the last scene left them). Before, his was hidden
  except during HOLD to talk. It disappeared again before "Over and out." (an empty hand raised to his mouth) and
  for the two clicks ("from his coat").
- **`HandProp` (new):** a prop in a hand, placed after the clip and the arm IK every frame. Its grip sits in the
  palm, and it is turned by where the hand is, not by the hand bone's twist (an arm lifted by IK keeps the clip's
  wrist, so a prop riding the bone pointed wherever the forearm did). The walkie's three holds:
  - **at the side:** tipped forward out of the fist, screen out (upright, it ran up inside the forearm);
  - **before the chest:** tipped up to his face (Maya: its screen turned out);
  - **at the mouth:** speaker to the lips, antenna up.

  `StoryControls.WalkieInHand` puts any walkie in any hand this way.
- **Talking is seen:** the old mouth point was 16 cm out from the head bone. On a head ball of 21 cm radius whose
  centre sits forward of the bone, that point is inside the head, so a walkie raised to talk vanished into it.
  `FighterFactory.BuildEyes` now leaves a "Mouth" marker on the measured ball's front, below the eyes
  (`StoryControls.MouthOf`). `WalkieTalkHand` puts the hand under it, so the walkie stands in front of the face,
  its front 1 cm off it. Checked in Blender (the walk clip, PuppetRig's reach ported, the walkie placed as
  `HandProp` places it): visible at the side, at the chest and at the mouth, from the side and the front.
- **The grave:** Maya carries her walkie (the redesigned model) up the hill in her right hand. She walks to the
  stone's left corner, clear of where his hand will go, and reaches up with it (she is small: her arm as high as
  it goes). Then it stands on the stone's flat top, on it rather than 2 cm above it.

## 2026-11-30: THE WHOLE STORY after review: its words, its score, its controls

A review of the rebuilt recap found places where it said things the game does not, and ways its clock, its score
and its controls could come apart.

**The words.** The chapter 5 card showed Maya's "Are you a bad man?" and then his "It was never a trade." as if he
had answered her with it. He never did: his answer is the player's choice, and the trade line comes minutes later,
to himself. The card now quotes that line alone, as the chapter's end card does. WHY IT HAPPENED drew arrows the game
contradicts: losing his memory did not make Silas kill Elena, and Elena's death did not get Maya taken. Those were
three results of one strike, so the chain is now nine links in one straight line ("SO VOSS STRUCK FIRST, AT HIM AND
AT HIS HOME", "IT TOOK HIS MEMORY, HIS WIFE AND HIS DAUGHTER", "NOT KNOWING WHY, HE TOOK THE BOOK OUT", and so on),
and its labels step down in size if one would not fit its box. The roof card now says Voss had learned his trick (if
he fell, the hill would burn with him), so the charges on the dawn card are no longer a surprise. The dawn card has
him pick the book up out of the rain, so it is not given to Voss on one card and found in a drawer on the next.
Chapter 7's card was headed SIX WEEKS LATER over "That morning, Detective Harrow let them go."; it is now AFTER THE
STORM. The drawn book's right-hand page had four names that are in no page of the game's book; it now has the
game's five (GRAY, FINCH, STROM, LOWE, NASH).

**The skip.** A SKIP or TO PLAY pressed in the hall's last shots had no line or control left to stop at, so it ran on
through THE END and into the recap. The recap's opening then played behind black, silent, and when the skip timed
out the score was pushed minutes ahead, or stopped. The skip now ends before THE END card and again as the recap
starts, and never runs inside it.

**The score.** Leaving the recap from the pause card left its score playing over the menu, and opening it again
went on from wherever the music was (Sound.Music ignores the cue already playing). The recap now always starts its
score from the top, the story stops it when the scene goes, and the menu stops any score on arrival. The 316 s cue
was decompressed whole on the frame the recap began (about 28 MB, on the main thread), and that frame was counted
into the recap's clock, so every card ran ahead of its music. The clip is now imported compressed in memory, the
pictures and the score load before the clock starts, and the clock follows the music if they drift apart. Stepping
quickly through the cards restarted a music source that was still fading out, which clicks; the score now has three
sources, always starts on a silent one, and if none is silent it fades the quietest out in 40 ms and starts there,
from where the music would have been by then. The score was re-cut to the new card lengths (5:20).

**The controls and the screen.** On the title, a tap on the bottom strip, where TAP · NEXT is written, was read as
a tap on the hidden timeline and jumped to a card mid-story. The timeline now takes taps only while it is on screen.
Pausing showed the hall's 3D set behind the pause card; the recap's dark page now stays under it, and the set is not
rendered while the recap runs. RESTART from the pause card during THE WHOLE STORY from the menu played chapter 7 from
the start; the flag now lasts until a new run, so RESTART replays the recap. On the timeline, labels of cards next to
the current one were cut to fragments ("6 YRS AG", "D") by the current label's backing; they now give way to it. The
arcs to "learned in chapter N" ran through the act names; they now pass under them. On wide phones WHO'S WHO cropped
the portraits from the top and cut Maya's face off; the crop is now centred on the heads. The recap's SKIP was faint
text over the brightest pictures; it now has the story's own SKIP backing.

**The preview.** `tools/ui_audit/recap_preview.py` drew every faded text fully opaque (Pillow writes the alpha
instead of blending on an RGBA image) and gave SKIP a box the game did not have. It now composites text, matches
every change above, and the previews in `docs/previews/recap_*.png` were made again from it.


## 2026-11-30: Stills fixed after the recap review (docs/previews/recap_stills_fix.png)

Ten stills from the recap review re-staged and re-rendered (before on the left, after on the right in the sheet).
Most of the problems came from the V4 body: arms posed for the old body now came out through the new, bigger
head. Fixes are in the render scripts; road_shots.py and the C# are unchanged.

- **edge (THE STUDENT):** Voss now hangs off the terrace's front edge by both hands, with his back to us and
  his hands on the lip by the broken end. Snapped stones stand up along the lip, a crack runs down the face, and
  chips fall away. The hero kneels above him and leans out over the lip, his ribbon wrist reaching down to
  Voss's hand. Before, Voss floated beside the stone holding air. The new stones use their own random seed, so
  walkout's blast and debris come out the same as before. The camera is a little tighter, and the storm glow
  moved to sit behind the hero.
- **roof:** Maya has no bow (`maya(bow=False)` deletes it), so the only red is the ribbon on his wrist. He ties
  it back in her hair later.
- **walkout:** hand in hand reads now. He is turned a little to her and she to him, her pale arm runs up into
  his black hand between them, and the black bar across her dress is gone.
- **maya_3:** his hands hold her feet in front of his face (her shins are angled forward a little so they show).
  Before, an arm came out of the top of his head and covered her face.
- **wed_1:** the umbrella's shaft now runs from his fist, held out in front of his face, up to the canopy. Before,
  an arm came out of his head and the pole floated beside it.
- **taken_2:** his reach is lower, so the arm passes under his face and his white eye looks down at her again.
- **voss_1 ("I'm out, Voss."):** the desk top is pale (0.42) with a dark front, and a pistol (slide, grip,
  trigger guard) lies on it, black on grey, clear of his hand. The camera is raised a little so the desk top
  shows through the harsh grade.
- **voss_2:** the phone hand is folded up at his face, so the lump on his crown is gone. voss_3 came out
  byte-identical.
- **maya_1:** he stands on the floor in front of the hospital bed, leaning in, not inside it.
- **maya_4:** he sits on a stool now, not on air.


## 2026-11-30: The walkie, held and seen wherever someone talks into it

- **Chapter 4 (`StoryBackyardV2.HoldWalkie`):** one walkie, made once, held with `WalkieInHand` (real size; it
  used to ride hand.R at x1.1). `WalkieUp` reaches his right arm with `PuppetRig` so the speaker is at his lips
  (`WalkieTalkHand(MouthOf(...))`) over whatever clip plays. Its screen lights while her voice comes through. A
  weapon in that hand is put away for the beat and comes back after (ch6's tower, the L10 climb).
  - 4.3-4.7: raised the whole exchange.
  - Between the fights: raised to answer her, but only when nobody is fighting and he is free.
  - LoseHer: up to his face as her signal dies (its screen flickers out), let down for "...Maya.", put away.
  - The van silhouette: her walkie in ink beside her head, the real model pressed flat.
- **Chapter 5 (`StoryRoad`):** one walkie, the seat one. It stays on the seat while he listens. In his hand at his
  mouth while he talks (HandProp `turnRate` 0 in the moving car), with its pip and backlight. Back on the seat
  after. At the end he takes it and walks into the headlights with it in his hand.
- **Chapter 6 tower:** Maya (0.58) holds hers, screen out, its pip lit. She lifts it to her mouth for her two
  lines. It is destroyed with her.
- **Previews (`tools/blender/road_shots.py`):**
  - `load_walkie(name)` is module-level, so other stills can import it.
  - HandProp's placement is ported (palm, `WalkieAim`, grip, scale 1), and so is PuppetRig's two-bone reach
    (`walkie_up`).
  - The head ball and the Mouth marker are measured as FighterFactory does. This also puts his eyes on the ball:
    they used to sit inside it.
  - `--clip-hand` renders the clip's hand alone.
- **Checked:** the talk shots (5.2d, 5.3c, 5.4b, 5.9c) show the walkie at his mouth, in front of the face below the
  eyes. Before, it was at the wheel. With the clip's hand alone it sits about 11 cm off the mouth at the side of
  the chin. Measured: no corner of the walkie is inside the head ball, with or without the reach.
- **Left:** in the over-the-shoulder shots (5.4c, 5.7e) his head hides the walkie, as it did before.
  - Carried at the side in the walk clip, the walkie barely shows: his hand is at the hip and it sits against the
    thigh.


## 2026-11-30: Maya's shelf: the real walkie, and he takes it

- **The set:** the old primitive toy walkie (a box, a grille, a 6-sided aerial) is gone from `build_home_set.py`.
  The prop group is now `ShelfWalkieDust`: two clean outlines in the dust, 66 x 48 mm (the 60 x 35 body and its
  belt clip, a few mm spare). One is under the walkie, the other where its twin stood, beside it and a little
  askew. The spot moved to the shelf's right end (`SHELF_WALKIE`, Unity (16.22, 4.463, 4.06), yaw +8). The shelf
  is at 1.26 m, over the toy chest, and his shoulder is at about 1 m, so at the old spot (over the chest) no arm
  could reach it. The rabbit swapped places with it. Rebaked (`Story_ShelfWalkieDust.png` replaces
  `Story_ShelfWalkie.png`); `SceneVersion` 60.
- **The game:** `StoryIntro.PlaceShelfWalkie` puts `MakeWalkie("ShelfWalkie")` (the redesigned model) standing on
  its outline, its screen to the room. It runs in the story's house set-up and in fight mode's THE HOUSE
  (`BeginArena`, chapter 4). If a scene was built before the rebake, it hides the stale baked mesh of the same name.
  Past the H13 checkpoint, the walkie is hidden.
- **ch3 H13 (`StoryHomeV2.ShelfWalkie`):** the close-up and the lines as before, then:
  - he walks round the rocking horse to stand right of the toy chest, square to the wall;
  - his left arm reaches up (`PuppetRig`; he leans in, his head on it). The walkie goes into his palm
    (`WalkieInHand`), turned from how it stood over half a second;
  - he holds it before his chest and turns to the room: "Then I'll keep the other.", a medium shot with the walkie
    in frame;
  - his hand goes in under his lapel, the cloth sound plays, and it's gone;
  - a beat on the shelf: two outlines;
  - he walks back to the middle of the room for the arc ("...Where are you, sweetheart?").
- **Verified:** the `--preview` props sheet imports the game's `Walkie.fbx` where the game spawns it, with the game's
  three shelf shots (the dolly close-up, the take from the left over the chest, the outlines). The hero isn't in the
  preview. His reach was worked out from the rig's sizes, not rendered. Compile check OK.

## 2026-11-30: Chapter 6, the gate passage to the wall walk

- **The glitch after the windlass:** the fall safety (`UpdateKessel`) took a level's lowest point from its
  platforms only. The wall walk's level starts at the foot of the stair up from the passage, 7 m under the walk,
  so as it began he counted as fallen. He was put back at the stair's foot with 10 damage every frame (the red
  flashing), and the wall-walk men coming down the stair to him were killed on the spot (the dead men in the
  corridor). The lowest point now includes the level's stairs.
- **The gate:** during HEAVE THE WINDLASS the play camera kept him at the screen's right edge, with the
  portcullis he lifts cut off beyond it. A fixed shot now frames him at the wheel and the whole gate rising, and
  the play camera comes back as he steps back to the lane.


## 2026-11-30: Maya's walkie in the stills

- **Shared prop:** `render_maya.walkie()` loads the redesigned `Walkie.fbx` and its bake through
  `road_shots.load_walkie`. It stands the walkie along an up direction, with its screen to the camera. It can put
  the grip in a hand and hang it on a bone. `lit` adds the LCD backlight wash and a soft glow.
  `render_maya.hand_ball()` finds Maya's hand.
- **grave** (card 21): the old box-and-stick walkie on Elena's stone is replaced by the model. It stands on the
  stone's top at 1.2x, screen to us.
- **walkout** (card 20): his walkie is in his left fist, brought a little forward so it isn't hidden behind his
  leg. Hers is in her right hand, before her. Their joined hands are unchanged.
- **cast_maya** (WHO'S WHO): she holds it up in her right hand, screen to the camera. Her small hand is at its edge,
  so it doesn't vanish inside the body.
- **elena_2** (ch3 H10, ch4, card 08): she runs out with it in her right hand, at 1.2x.
- **taken_1** (ch4): she crouches under the slide, holding it to her chest. Her arms are lowered from her face. Its
  screen is lit. Recap card 09 ("Maya hid under the slide, until her walkie crackled") now shows taken_1 instead of
  taken_3.
- **THE WALKIE thread icon** (`RcIcon` case 4): redrawn in the redesign's shape. A tall body, a knob, the antenna on
  the right with a ball tip, the LCD and a round grille.
- **Re-renders:** each still matched its committed image before the change (walkout only when rendered after
  street/roof/edge, which share its dice; elena_2 only from a full `render_maya.py` run). Only the five stills
  above were replaced. Before/after: `docs/previews/walkie_stills.png`. Compile check OK.

## 2026-11-30: Chapter 6, tap-then-hold runs on every level

Each of the eleven Kessel Hill levels was traced for what can stop the run.
- **The walks between levels only walked.** Each level ends with a "HOLD TO GO ..." walk (`PlayerWalk`). Its
  `ScriptedPace` capped a hold at the walk, so tap-then-hold only walked too. On the switchback road (about 40 m
  to the great stair), the wall walk, the courtyard and the great hall, that meant up to half a minute at 1 m/s.
  On Kessel Hill a tap-then-hold now runs these walks, armed or not (`ScriptedRunOK`, set only while a Kessel level
  runs). A plain hold still walks at the scene's pace, and every other chapter's story walk is unchanged.
- **A tap on a thing didn't count as the run's tap.** A tap near a lying weapon, a stone, the chain or a set piece
  becomes an interact, and only strikes armed the run, so the hold after it only walked. On these levels that
  means the telescope (always usable, mid-room on the observatory), the bell rope and hay hoist, the handbrake,
  the photograph, and every swordsman's dropped katana (20 s). Those include katanas the hero, already armed,
  can't take: the tap walked him to one and nothing happened. An interact tap now arms the run like a strike.
  A plain step no longer uses a thing tapped earlier and then walked away from, a stale target that this change
  would have made easier to hit.
- **Armed, a press over the hero took the iai.** With the katana, a press on the hero is the iai stance, even
  when it was a run's hold straight after a tap. A press that follows a tap on its half is now the run's.
- Compile check OK. Not run in Unity here.

## 2026-11-30: Chapter 6, fighting on the stairs and the camera at a stair's foot

From a phone video of L10 THE TOWER STAIR: two swordsmen on the flight up from the great hall, the hero with the hall's
chain. The camera held him at the far left with the empty flank of the stair filling the screen. Men at the stair's
foot were cut off at the left edge, a swordsman stood inside the hero going "BLOCKED", and the chain snapped on misses.
- **Men on the treads never fought.** With the platform map on (Kessel Hill, the tower, the warehouse), "same level"
  meant both on platforms of one region. A stair's treads are not a platform. So a man on a stair, or a man with the
  hero on one, was on "another level". Each frame he released his attack token and travelled with `NavTravel`, whose
  "on a flight: keep going" walked him the way he was going, into and through the hero, guard up. Now
  `LevelNav.SameFlight` makes one walk up a flight the same level: one of them on its treads, the other there too or on
  the floor at either end. He keeps his place in the line and attacks.
- **Every reach and target check measured the slope as height.** Two men 1.5 m apart on the tower stair are 0.75 m
  apart in height, and 1.3 m on the wall walk's flight. Checks of 0.4 to 1.0 m threw out hits. The chain's lash
  (1.0) missed and still used up a link. The hero's tap took a target two steps up as "another floor" (no target,
  or a flying kick or sword leap). `Fighter.FloorDy` takes the flight's own rise off (`LevelNav.StairRise`), and the
  hero's, the enemies' and the far moves' 50 same-floor checks use it. On flat floors it is the plain height
  difference, as before.
- **The camera at a stair's foot.** A zone's limits were applied at the back wall, where the view is widest, so the
  lane's own view ended about 1.6 m inside the limit. The hero, put 0.4 m inside it at a stair's foot (tower stair,
  wall walk, great stair), stood half off the left edge. Where a Kessel level ends at a flight's foot or head, the
  shot may now see the lane 1.6 m past the end (`CameraDirector.SetLaneSlack`, from `KesselCamera`). Other ends and
  other chapters are unchanged.
- **Wall splats on the air.** A man knocked down a flight against that open limit took 18 damage and left a splash and
  a wall stain hanging in mid-air at the foot. On Kessel Hill he now stops there (`Enemy.OpenLimit`).
- Compile check OK. Not run in Unity here.

## 2026-11-30: Chapter 6, the roof duel with Voss: Maya at the door, the duel's camera, the combo banner

From a phone video (20:9) of the start of the duel: Maya on one knee by the door, the hero and Voss tiny at the
right edge of a wide shot full of rain, and "LOW (HIS LEG GOES), THEN HIGH:" in huge letters across and off the
screen.
- **Maya hides in the stair door.** After "Run along, little one." the hero tells her **YOU:** "Maya. The door.
  Close your eyes." before Voss draws. She runs to the stair door at the back of the terrace and gets down in its
  doorway (`crouch_idle`), on the side towards the fight, with her walkie (`MakeWalkie`, `WalkieInHand`, its red pip)
  held to her chest in both hands (PuppetRig arm IK). She looks out at the two of them. At the big moments she ducks
  back into the doorway, head down over the walkie, then looks out again: a heavy blow either way, the gun raised, the
  disarm, each Kata line, the thunder. She is never in a hurt pose. The duel's checkpoint and the fall's test start put
  her there too, and the reunion's run starts from the doorway (her walkie put away there; the walk-out gives her one
  again).
- **The duel's camera.** The gameplay framing counted every live `Enemy`. The story's puppets (Maya at the door)
  count, so it could pull wide. Its minimum distance is 10.5 m, and the zone's limit was applied as a building wall
  at the broken end, which held the frame back from the fight there. `CameraDirector.DuelFraming` now frames the hero
  and Voss only, centred, between 7 and 11 m (a body about a third of the screen's height). Maya is added only when she
  fits at her depth without moving the centre (up to 1.5 m further back). The camera's limits on the roof are open air
  past both ends. This holds at every aspect, 16:9 to 21:9. It is cleared when the fall's cutscene starts.
- **The combo banner.** `HeroFarV4.FarTick` showed the chapter's combo at the first fight in the scene, and
  Story_Fortress is the Warden's scene and Voss's. Started from the duel, the roof got "TIMBER! · LOW, LOW (HIS LEG
  GOES), THEN HIGH: THE WARDEN FALLS LIKE A TREE". It is no longer shown on the last roof (`StoryIntro.NoChapterCombo`).
  The duel clears `ChapterCombo`, so TIMBER gets no bonus on Voss. Every chapter's tip is shorter ("TIMBER! · LOW,
  LOW, THEN HIGH"). The HUD's big banner now always fits (`HudGUI.BannerLine`). It is spaced and shrunk to the screen's
  width less 48 px a side. If it still does not fit, the letters close up, and longer text wraps. The style callout
  shrinks to fit too.
- Compile check OK. Not run in Unity here.

## 2026-12-01: Chapter 6, the storm roof's clips: the race for the gun, the shot, the lip, the blade lock

New module `tools/blender/v4_roof_race.py` (story group). It has 14 clips for the rebuilt last fight with Voss, all at
30 fps and facing +x. Each clip is made frame by frame: design keys run through a smooth spline, then the contacts are
solved on the frame's own body (the escape's floor and limb IK, the finishers' measuring kit), then the clip is baked.
`python v4_roof_race.py` prints the numbers the game places things by.

- **race_kneel** (60, loop): on the right knee, fingertips on the stone, two hard breaths. **race_rise** (14, shift
  1.30): out of the kneel, accelerating, onto the run's own frame 0 moved by its endShift.
- **race_dive_grab** (36, shift 2.51): the right palm lands flat at f14. The wrist is at (1.865, -0.082, 0.096), about
  1.9 m out, not the contract's 1.25: from a 4 m/s run the dive can't land that close. Then the head tucks, a rolling
  forward roll (the contact point moves on by the turn, so nothing slides), and up on the knee aiming by f32. Its last
  frame is **race_kneel_aim**'s first.
- **race_kneel_aim** (60, loop) and **race_fire** (10, shot at f1): the barrel is level along +x, 5 degrees up. The
  muzzle is at (0.68, -0.03, 0.77) from the root. On this body's chest kneeling that is 0.75 m, not the contract's
  1.0 m.
- **race_dive_miss** (30, shift 1.71): Voss's version. His right hand slaps the stone at f15, 4 cm short of the grab
  in his own frame. He skids on his chest and comes up on his knees and the right hand, his head up.
- **race_dodge** (18, shift 1.69): a forward roll along +x. A clip's travel is along its facing only, and the hips
  can't leave the side plane, so a roll towards the camera would turn over on the spot.
- **vs_shoulder_hit** (44, shift -1.60): Voss is shot in the shoulder. He snaps back, turns a quarter, and the left
  hand goes to the wound. Three steps back. The last foot lands past the lip (1.45 m behind his start) and he tips
  over backwards.
- **vs_hang_one** / **hero_edge_reach** (90, loops, a pair): the lip is at x 0, its top at z 0. Voss's root is at
  (+0.229, -0.32, -1.664), facing -x, at 1.04 scale. The hero reaches with his RIGHT hand, so the game takes the gun
  out of it. Voss's dead right arm comes up, and the hands touch at f30 (-4 mm) and hold until f60. Then they slide
  apart.
- **vs_let_go** (40): the fingers slide off at f6. He falls freely and turns onto his back, arms open, looking up. His
  hips are 2.3 m down by f30.
- **katana_bind** / **katana_bind_v** (40, loops): Voss's root is 1.062 m away. The blades cross 0.23 m up from the
  hero's wrist at chest height, edge on edge, 1 mm pressed, through the whole sway.
- **katana_discard_big** (30): looked at, turned over, and flung backhand to his right. Release is at f18, at about
  17.6 m/s, up and back. Ends in the fists' guard.
- `v4_lab --preview`: the pistol is drawn in the hand. A partner can be placed below or to the side. A roof's lip is
  drawn (no floor past it).

## 2026-11-30: Chapter 6, the last roof rebuilt: the blade-lock, the gun goes down, the race, the shot, the fall

The end of the Voss fight is rebuilt (`StoryRoofRace.cs`; `StoryFinale.cs` keeps the talk, the trade, the kata and the
dawn). The old stage II (aim lines, slip the shot, disarm) and III (the edge, END IT, THE STUDENT) are gone from the
story. THE STUDENT stays in fight mode's table (`Finishers.Fins["voss"]`). The fall was the user's main complaint
("at present going to fall is very bad"), so it is new from the shot onwards.
- **I · THE TEACHER.** Voss talks through the duel about the years he trained him: the yard, his feet, Silas and the
  hero's old blade, the book. After a blow gets through: "Your guard drops when you're angry." One line every 9 to 13
  s, never over a prompt. A clean parry gets the storm: the white of a strike, its thunder 0.65 s later (at most one
  every 4.5 s; a perfect parry always, a plain one half the time).
- **The blade-lock**, once, at 88% of his health, when the two of them are within 3.2 m of each other. The blades
  are crossed (`katana_bind` / `katana_bind_v`, a pair 1.05 m apart). MASH: PUSH, with the story's mash bar as the
  balance. It starts at the middle and he leans in harder the longer it goes. Win it inside 5.5 s: a shove
  (`shove` / `shoved_v`), and he's thrown off balance and open (`KatanaParried(true)`). Lose it: his shove, his cut,
  12 damage (never the last of the hero's health). His line during it: "You still lead with your heart. I taught you
  better."
- **"Not yours."** `katana_discard_big` (stand-in `katana_discard`). At its release frame time drops to 0.22. A copy
  of the katana flies off, turning over and over, out past the front edge into the rain. The camera follows it, and a
  strike lights it. Voss's head turns after it (PuppetRig), then back to him: "...What are you doing?" "Not yours."
- **II · THE GUN GOES DOWN**, at 35% (or on a blow that would end him first). It is staged at x 160, the lane's
  end by the broken corner:
  - he draws (over the hero's shoulder);
  - the hero goes in under it; locked up, the gun arm forced up between them (arm IK), and it goes off into the sky;
  - the wrist is smashed;
  - one blow each throws them 3.6 m apart across the wet stone, at 0.35 time;
  - the pistol (a free `FighterFactory` model) arcs, lands, skids and stops dead centre, still turning slowly.
- **The standoff, about 7 s.** Both are on one knee (`race_kneel`). The score is out; there is a heartbeat and the
  rain. The shots:
  - a symmetrical wide, set high enough that the battlements never cut their knees: "Like the yard at Kessel. First
    hand on it.";
  - his eyes: "...I remember.";
  - Voss's fingers;
  - a raindrop onto the pistol;
  - Maya in the doorway after a far flash, whispering "One..." "two..." (the road's thunder count);
  - the wide again. The storm's own strikes are held off through it.

  The strike right over them is GO. A tap before it is a false start: he stumbles, loses 0.42 s, and Voss goes at
  once ("Too early. You always were.").
- **The race.** TAP FAST at 0.45 time. Each tap adds speed, and the speed dies away between taps. Voss runs at
  4.3 m/s, faster when he is behind and slower when he is ahead (±22%). The camera is low and between them, coming in as
  they close; there is a track with the gun in the middle. `race_rise` is played, then its end shift, then the run.
- **The dive, at 0.15 time.** Each root slides in so the hand meets the gun on its frame. A ring closes on the gun:
  a tap counts after the first 0.3 s, and the window is the last 38% of the ring plus two frames. Then an insert on
  the hands, and the winner rolls up onto one knee aiming (`race_dive_grab`'s end; its shift is applied once it has
  played out).
- **The dive lost.** Voss has it. SWIPE to roll (`race_dodge`); his shot sparks off the stone. The tackle
  (`spear` / `spear_v`); the gun skids away; "Again."; a second, shorter race that can't be lost (if it goes wrong
  anyway, Voss slips).
- **The shot.** His place is worked out on the line from the hero to the broken lip (x 162.5, past the last
  battlement), so the clip's spin back (`vs_shoulder_hit`, 1.6 m) ends with his heels at the edge. He gets up and
  backs there, hands open: "Go on. I taught you that too." HOLD to aim: the sight on his left shoulder steadies over
  1.5 s, and letting go early only says "steady it". RELEASE to fire. He is seen side on as he goes back. The cracked
  slabs at the lip go, and he goes over. He catches the lip one-handed: the hand pinned by IK, the body dropping the
  last 0.3 m onto the arm.
- **The fall.**
  - him hanging by his right hand along the wall (`vs_hang_one`, stand-in `hang`; the dead left arm hangs by IK);
  - the pistol slipping from the hero's fingers;
  - the hero flat on his front at the lip (`hero_edge_reach`, stand-in `prone`, his right hand on the edge by IK);
  - the two of them: "We're the same...";
  - from under Voss: "Give me your hand, son."

  Then the choice. REACH: his hand down to the meeting point, Voss's dead arm coming up shaking; the fingers touch
  and slide apart: "...Good boy." LET GO: "No. We're not." "I came home." Either way the lightning takes the slab
  under his hand. Then the camera looks straight down from the lip at 0.5 time, the hero's reaching hand in the
  foreground (in LET GO it shoots out too late), as Voss drops away into the storm-lit dark (`vs_let_go`, stand-in
  `hang_fall`). Then the hero alone at the edge, and on to her and the dawn as before.
- Every number that depends on the clips is in `StoryIntro.RoofClips`. Each V4 clip is guarded with `Has()` and has
  a stand-in. Shot distances are worked out (`FitDist`) to hold everyone head to foot at 16:9 inside the bars.
  Cameras below the roof's level are always outside the facade.
- Test starts: 8 the duel, 11 (new, in the menu) the gun goes down, 9 the fall. Maya stays hidden in the doorway
  throughout.
- Compile check OK. Not run in Unity here.

## 2026-12-01: Chapter 6, the roof fight fitted to its real clips

The roof sequence (`StoryRoofRace.cs`) was written against guessed clip numbers. It now uses the measured ones
(`tools/blender/v4_roof_race.py` prints them). They all live in `StoryIntro.RoofClips`, as points in a body's own clip
frame (x his facing, y his left, z up; `ClipPt` puts them in the world at his scale).

- **Blade-lock.** The roots are 1.062 m apart, and the sparks are at the measured crossing (0.545, -0.02, 0.997).
  The sparks follow the push.
- **"Not yours."** The katana copy leaves the hand on the clip's own frame 18, from the hand. It flies at the wrist's
  measured velocity (x0.8), spinning end over end around the axis square to the blade and its flight. The clip throws
  out to his right, so for the throw he faces +x and the blade goes over the front edge; the two men swap places at
  the cut if needed. The chase camera follows the blade's real flight.
- **The race.** The gun is at x 160.4, in a lane 2 m in from the front edge (z 2). Each man kneels 5.1 m from it:
  the rise (1.30 m endShift), about 1.9 m of run, then a launch point placed so the grab's palm lands on the gun.
  In the last strides the run's playback is phase-locked so its frame 0 (where both dives start) arrives exactly at
  the launch: the dive goes in on a cut.
- **The dive.** `race_dive_grab` rolls the winner 0.64 m past the gun before he comes up aiming. A loser diving at the
  same spot would go through him. So the man behind dives short: he lands on his knees 1.35 m (root to root) in front
  of the winner, up the barrel (0.30 m clear at the closest, measured on the clips). When the leader's fingers close
  wrong (ring missed, or the rematch slip), his palm knocks the gun skidding into the other man's hand, and that man
  comes up aiming from his knees. The loser settles onto one knee.
- **The lost dive.** Voss fires (`race_fire`). The hero's `race_dodge` is a forward roll, turned about 25 degrees off
  the line so it goes under the barrel and past Voss's side, ending in a crouch. Then the tackle as before.
- **The shot.** Voss is hit in the right shoulder (the clip's). He stands facing the hero, at most 20 degrees off the
  edge's normal. The lip is exactly 1.45 x 1.04 m behind him, so the third step goes over it. Along the edge, his
  last-frame left hand (reaching up) comes down on the lip pair's grip point (lip origin x 163.0: clear of the
  gargoyle's wing at x 162.26 and of the rubble at x 163.17 and beyond). He falls about that hand, with the last of
  his turn square to the wall, then cuts to the hang.
- **The lip.** `hero_edge_reach` and `vs_hang_one` are placed exactly as measured: Voss 0.32 m to the hero's right,
  1.664 m down, facing the wall. They run on one clock. Before the choice, Voss breathes on frames 0 to 6 (before his
  arm stirs) and the hero holds frame 0. REACH plays the pair at 0.75: the hands meet on f30 under "Take it." and
  hold, and the grip slides at f60 under "...Good boy." LET GO never leaves the first frames, so the hands never meet.
  The pistol slips from his right hand first. All the IK is gone.
- **The fall.** `vs_let_go` falls by itself from f6, with no code gravity under it. After f40 the root carries on
  from the clip's last speed (11.4 m/s down, 1.15 m/s out). The camera looks straight down from the lip, and the shot
  ends before the ground comes up.
- Fight mode's Voss finisher is untouched. Compile check OK. Not run in Unity here.

## 2026-12-23: The dead keep their eyes shut

The Foreman kept blinking after the shot in the warehouse. The eyes only closed for good at 0 health, and a boss is held
at 1 for his finale, so a man who dies in a scene still counted as alive.
- `Fighter.EyesShut`: shut for good, whatever his health.
- Set on the Foreman at his last breath (and at the checkpoint that starts at the search), on Silas when he slumps in
  the chair, on Elena on the kitchen floor, and on every fight mode boss once he's down under the DOWN title.
- The Driver, the Handler and the Warden still blink: they're beaten, not dead, and they talk.
- Compile check OK. Not run in Unity here.

## 2026-12-23: Torchlight and headlights: wide, soft, and lying on the ground

The torches (the backyard's men, the fortress's guards) and the car's headlamps on the hill road looked like sharp
blades. Each beam was two or three crossed flat cards with a triangle painted on them, narrowed twice over (a torch came
out about 20 degrees wide), with the cards' edges and creases showing from most angles.
- `Resources/Fx/Light/LightBeam.shader`: the beam is now a true soft volume, worked out per pixel: a bright middle melting
  into a wide spill, falling off with distance, the same from every side and with the camera inside it. It stops at the
  ground. A torch is about 60 degrees wide and reaches 9 m; a headlamp about 80 across, shallow, 42 m.
- `LightPool.shader`: where the light lands. It brightens the baked ground's own picture, so stones and road markings
  come up in it. Torches had nothing on the ground before; the car had one oval glow.
- `LightBeam.cs` holds the numbers, hulls and materials for both. A lens glares more when it looks into the camera.
- The wall walk's sentries point down past their feet, so their light ignores the ground they stand on.
- `node tools/light_preview.js OUT_DIR` draws old against new without Unity, from the game's own light maths and numbers.
- SceneVersion 61 (the road scene must rebuild). Compile check OK, the shaders' HLSL checked. Not run in Unity here: how
  bright it sits on the real baked sets wants an eye on the phone.

## 2026-12-23: Searchlights and floodlights get the same soft light

Every searchlight and floodlight still built from flat painted cards now uses the volume from the torches
(`LightBeam.Lamp` holds the numbers; `RoadBuilder.BeamKit`/`Beam` put them up):
- chapter 5: the fortress's nine wall floods, its two sweeping searchlights, the floodlights at the stop and on the road;
- the fortress road's and courtyard's poles (same names, so the blackout still puts them out);
- chapter 1's helicopter, its light on the yard now following its beam and showing the ground in it;
- the two that sweep past the tower's skylight.
Searchlights are wider than they were but still shafts, as real ones are. The poles have no light pool added: theirs is
in the bakes. `_Level` in LightBeam.shader keeps a turning beam above level ground. SceneVersion 62. Compile check OK.
Not run in Unity here.

## 2026-12-23: Brighter torches

Seen in Unity on the park's footbridge (chapter 4): the torches' light was the right shape but weak on the dark planks.
The beam is about twice as strong, its light on the ground about two and a half times (`TorchPower`, `TorchLift`,
`TorchSheen` in LightBeam.cs). No scene rebuild needed: the torches are made at run time. Compile check OK.

## 2026-12-23: The letter in box 417 explains itself

A player could ask why he wrote himself his own address. The letter now says: "They hit hard. If they've knocked it out
of you, start here." He speaks it, and it's on the paper (six lines, laid out again to fit). Compile check OK. Not run in
Unity here.

## 2026-12-23: One reveal a chapter: him, his wife, his daughter

The bank gave Maya away (her passport, "E. and M."), so chapter 3 had nothing left to tell. And he had written his own
address to himself, which nobody believed.
- **The bank** gives him Elena and a home, no more. Two passports (hers no longer shows her real name before the ring asks
  who E. is; her photo is cut to her face, it used to miss it). The letter is to his **lawyer**, to be read once he's
  dead: "Get them out." "Them? Who else is there?" The address is on the **deed** to the house (new screen), and the
  moving-day memory comes back with the number on the door's plate, blank until now: 14.
- **Home** gives him Maya by clues: the chalk game, the small raincoat, the photo ("...And a little girl."), Elena's words
  on it, the memory, "I have a daughter." "...Them." The photo with Voss now comes after, and he understands why he left
  him six years ago: she was on the way. The kitchen follows.
- The recap's cards match, with the same number of words, so its music still fits.
- Story docs and the checkpoint list updated. Compile check OK. Not run in Unity here.

## 2026-12-23: No passports in box 417

They showed a woman's face before the ring could ask who E. is, and nothing later used them. The box is now the ring, the
book, the letter with the cash, and the deed: who he loved, what he did, who's in danger, where to go. The black book is
modelled in the box where they lay (it never was). The recap's picture of the box matches. Compile check OK. Not run in
Unity here.

## 2026-12-23: The hero walks faster

Every hold-to-walk, in the story and between fights, was capped at the walk clip's own ground speed, 0.99 m/s, whatever
pace the scene asked for. It's now 1.35 m/s (`HoldWalkSpeed`), 36% faster, the clip played faster to match so his feet
stay planted (about 160 steps a minute). With the pipe or the katana he walks at their own clips' speeds (1.35 and 1.3).
The footsteps' sound follows his pace. Runs, and the walks a scene makes for him, are unchanged. Compile check OK. Not
run in Unity here.

## 2026-12-23: Fight mode, the Warehouse: squads

Reported: fight mode has too few people; it should stand as a fight game of its own. The Warehouse first, to be tried on
the phone before the other four levels follow.
- **179 men in the nine rounds (59 before), 4 to 10 at once (2 to 4).** Waves of squads with jobs: the rush, the pincer,
  the wall, the hold, runners, pipes, blades, men from above, and the CREW BOSS in a red hard hat, whose fall shakes the
  rest (`ArenaSquads`). Endless rounds draw from the same squads.
- **A crowd, not a queue** (`EnemySquad`): two a side in the lane fight, the rest stand a step behind them. Two or three
  swing together. An ordinary man takes about two good blows and blocks half as often.
- **DOMINO:** a man knocked flying by a heavy blow takes those behind him down.
- **For the phone:** 8 fallen bodies kept instead of 40, the older ones sinking away; men come in a third of a second apart;
  slow motion for multiple kills comes less often in a crowd.
- **Found:** every man who spawned reset `AttackTokens.Max` to 3, so the round plans' "one attacking at a time" never held.
  Fixed for squads; the other levels are left as they play now until they get theirs.
- Compile check OK. Not run in Unity here: the feel, the balance and the frame rate want the phone.

## 2026-12-23: Fight mode: the boss once, at the end; one blow, one man

From the first go at the Warehouse's squads:
- **The boss comes only in round 9**, in every level, at full strength; never in rounds 3 and 6 or in the endless ones.
  The Warehouse's round 3 ends with a crew boss and his men, round 6 with two of them, one from each end (196 men in its
  campaign now). The other levels' rounds 3 and 6 are full rounds of their own men.
- **One blow, one man** (`HeroOneTarget`), the story as well as fight mode. Heavy kicks, the katana's and the pipe's level
  cuts, dives and landings used to take everyone in reach: now the man it was for, or the nearest. CROSSFIRE takes one in
  front and one behind, as before, and so does the pipe's full turn. The Tower keeps its own rules.
- **A thrown rod takes the first man it meets and nobody else.** It always stopped at him; it was his body, knocked flying,
  that took the rest down (yesterday's DOMINO, gone). A man thrown by hand no longer bowls the others over either.
- The set's own dangers (rolling drums, a swing on the chain, the train) still take whoever is in their way.
- Compile check OK. Not run in Unity here.

## 2026-12-23: Head scissors: a real walkover, and no spin at the end

Reported with a video: after the man goes down, the hero "rotates back to his position", not naturally. Four causes:
- **The landing was a ball.** From f18 his legs turned back over him instead of carrying on over. The second half is now one
  continuous turn, worked out frame by frame (`v4_far._scissors_hero`): hands down, the legs over in a split, the near foot
  down, then the far one, the hands pushing off, the trunk rising last into the guard. 42 frames (34 before), the slam at 18.
- **The jump at the end.** His root moved by the clip's end shift while the old clip was still blending out, so he showed
  0.6 m further back and slid into place. A throw that carries him more than 0.15 m now ends in a cut on the guard (its last
  frame is that guard, to 3 mm), then eases into his stance. The spear and the DDT had the same slide.
- **The spin.** He was turned to face the man behind him, then straight back to the next one. Now only with nobody
  standing in front of him (every throw that lands a man behind).
- **The man popped.** Thrown at a crate, he landed inside it, then rose on top. He now comes down onto it. He also lands 0.5 m
  further off, clear of the hero's feet.
SceneVersion 63 (the clip's timing). Compile check OK, the FBX checked: no other clip changed. Not run in Unity here.

## 2026-12-23: Fight mode, the Street: squads, and the car

Second level to fight in squads: 220 men in its nine rounds (61 before). `ArenaSquads` is now a base every level plugs into
(`Style`: its rounds, its endless mix, its leader; `Squads<Level>.cs`: what only it does). In every level the leader wears
something red.
- **Everything comes by car.** Outside the bank the car at the kerb is full of them; at the market it pulls up beside the
  fight and they pile out; under the railway they flinch when the train is overhead; at the crossroads it is driven straight
  through the fight ("THE CAR!"): a swipe dives clear, about half his men see it coming, the rest are hit (HIT AND RUN).
- **The Caller** (red cap, phone): every eleven seconds, three times at most, he stands still and phones for two more. Hit
  him while he's at it and nobody comes (CUT OFF).
- In a long arena they come in just out of the shot, not from its far end, and at a run.
- Compile check OK. Not run in Unity here.

## 2026-12-23: Fight mode, the House: squads, and the smoke

Third level to fight in squads: 161 men (never more than six up: the rooms are small).
- **The Smoker** (red breathing mask): he pulls a pin and throws; the room fills with pale smoke. The set goes, the men in
  the lane stand out black against it, the ones behind walk out of it, and they go round him one after another ("WATCH YOUR
  BACK"); one fewer of them may swing at once while it hangs. Hit him before he throws and there's none; drop him and the air
  clears. `SmokeBank`: soft clouds behind the lane and thin wisps in front, so the fight stays readable.
- **Every door** at the same moment, and down the stairs in the hall. **The big ones** grab from both sides.
- The crowd's depth now works on the landing and in the bedroom too.
- Compile check OK. Not run in Unity here.

## 2026-12-23: Fight mode, the Park and the Fortress: squads; and thrown knives that never flew

All five story levels now fight in squads.
- **The Park (224 men), a night hunt:** packs of runners from three sides, men walking out of the dark, up to three torches
  among them. **The Tracker** (red headband) keeps his torch on the hero; his whistle brings three or four knives, one at a
  time, from both sides. Drop him and they stop.
- **The Fortress (223 men), soldiers:** shields with a blade behind them, swords, the bell in the courtyard. **The Captain**
  (red crest) gives orders: SHIELDS UP (a pace back, high is blocked, go low), CHARGE (the whole line), then THEY'RE SPENT
  (two seconds open). The crowd's depth follows the hero's floor up the stair and along the wall.
- **Old bug, story too: enemy knives vanished as they were thrown** anywhere more than 14 m from x 0, which is most of the
  street, the house, the park and the fortress (the limit was the Tower's walls). They fly now, so throwers in the story's
  chapters are a real danger for the first time.
- Compile check OK. Not run in Unity here.

## 2026-12-23: A tap is a punch or a kick, never a walk

The player's note: a tap with the man far off walked the hero all the way to him, then hit. Getting there is now the
player's (hold to walk or run, swipe to rush in). Story and fight mode; the Tower keeps its own controls.
- The advance (tap a man 2.2 to 6.5 m off) is gone, and so is the run of up to two thirds of a second into every strike.
  Out of reach, the blow is thrown at the air. Within half a pace (0.6 m) of its reach he still steps into it.
- The same for a tap with the katana, the pipe and the chain.
- A tap with nobody near used to take a small step; with men about, or anywhere in fight mode, it's a punch or a kick.
- Unchanged: a knife or a carried thing is still thrown at a far man; a tap on a weapon, a drum or a prop still walks to it.
- Compile check OK. Not run in Unity here.

## 2026-12-23: The Warehouse, fight mode and story: the chain is gone

The player didn't like the long chain he picks up and whips with (it lay under the crane). In fight mode a bottle to throw
lies there instead. Then the same in chapter 1's story. Compile check OK. Not run in Unity here.

## 2026-12-23: Chapter 6, the roof: Voss's pistol, a real one

It was two black boxes, in close-up too. Now (`tools/blender/build_pistol.py`, `VossPistol.cs`, `Pistol.shader`):
- **The model:** a blued officer's automatic. The slide with its serrations, sights, ejection port, silver inlaid scrolls,
  KESSEL ARSENAL on one side and No. 0001 on the other; the barrel and its bore; hammer, trigger and guard, slide stop,
  safety, magazine and its catch; walnut grips cut in diamonds with a silver V, their screws; a lanyard ring. 250 beads of
  rain standing on it. About 43,000 triangles, one 2048 texture, one material.
- **Its light:** the sets are baked and nothing lights a thing that moves, so its shader carries the storm: a key, a rim, the
  sky's reflection sliding along it as it spins, and the lightning.
- **It works:** he racks it as he draws (a new close shot, 1.15 s); each shot sends the slide back, throws a case that bounces
  on the stone, flashes, and leaves smoke. The hero's is the last round: the slide stays back, and it's still back when the
  pistol drops from his fingers.
- The hero now holds the same pistol when he wins it (it used to change into his own plain one).
- Compile check OK. Not run in Unity here.

## 2026-12-24: Chapter 6, the switchback road: you couldn't see it

From the player's video: eight seconds of near-black hillside, the hero pinned to the edge of the screen or off it.
- **The camera** flew after him from the title's place (x 2) to the road (x 302) at 40 m/s. It now follows him behind any
  cutscene's shot, and is simply there when he's put somewhere else (every chapter).
- **It pulled back 28 m** to hold the two men by the truck, 25 m off, and he was a dot at the bottom of the screen. On Kessel
  Hill only men within 13 m are framed (the arrows point at the rest), it goes back 14.5 m at most, and the ground may show
  below his feet.
- **The hill was upside down:** ground sheets were turned to face down as they were made, so their bake was black and Unity
  (which doesn't draw backs) showed no hill, only its pines in the air. `detail.terrain` keeps them facing up.
- **The light:** the fill was the same wattage for an 80 m road as for a 28 m room, an eighth as bright. Each outdoor level has
  its own now. The truck was black on black: a canvas back, a cab with a door, glass and lamps, and a work lamp over it.
- The hill goes on behind the start and under the upper road (they were holes). Rebaked: the road, the truck, the great
  stair, the wall walk, the tower stair, the far skyline. The indoor rooms are untouched.
- `tools/blender/kessel_view.py`: every level as the game's camera shows it, from the shipped files.
- The same upside-down ground is in the older fortress set (its far hills and gorge) and Chapter 5's hill: to do.
- Compile check OK. Not run in Unity here. SceneVersion 64.

## 2026-12-24: The other upside-down hills, and what stood behind the fortress

- **The fortress set** (Chapter 6's opening, the roof, the walk-out): its hills and the walk-out's gorge face up now, so
  they're drawn, and rebaked. Its "far hills" were thirty boxes (the dark rectangles in the player's video of the road): a
  ridge now, and a lower one before it.
- **A cliff under the fortress at night** (`FortCliff`): the opening's flight round it showed it hanging over nothing, the
  gorge being the walk-out's, there only at dawn. `LightningSwap.nightOnly` puts it away then.
- **Chapter 5:** the fortress above the road has the same hill; the road's rock cuttings have their top ledge.
- Compile check OK. Not run in Unity here. SceneVersion 65.

## 2026-12-24: The camera stays on the hero, every chapter

The player saw it at the start of Voss's fight. The follow camera keeps to the place's limits, and with none set it used the
first hall's, 13 m either side of x 0: the frame stopped there with him at x 152. Every walk handed to the player cleared the
limits, so the same waited after each of them until the next zone set its own.
- Limits he's standing outside of don't hold any more (across, and the roof's height).
- At a zone's ends he was at the very edge of the screen, or half off it (1.05 of the half-width); he's at 0.80 now.
- With the last entry's fix (it no longer flies after him from where it last was), checked by its own arithmetic at both ends
  and the middle of every zone of the Warehouse, Street, House, Park, Fortress and the last roof, at 20:9 and 16:9.
- Compile check OK. Not run in Unity here.

## 2026-12-24: Chapter 6's opening: the road he walks up

Nearly black, and its slope looked paved: its own moonlight now, and plain rock. The guards' view down at him was through the
battlements' stones: 2.6 m higher, over them. Compile check OK. Not run in Unity here.

## 2026-12-24: Kessel Hill: HOLD TO GO UP, with nothing up in sight

- The prompt came as the fight ended, up to 40 m of empty road from the stair it meant. `KWalkOn`: when the next place is more
  than 9 m off the ground between is cut (a dip to black) and he's put 5.5 m short of it, so what the prompt names is on
  the screen. All eleven of the hill's walk-ons use it, not over a weapon lying on the way. The vague ones say where:
  CLIMB THE STAIR, GO OUT TO THE YARD, GO INSIDE, GO INTO THE HALL.
- Blood splashes hung in the air wherever there's no wall 2 m behind the lane (the street, the park, the hill): not made there
  now; in the house they land on its own wall.
- Compile check OK. Not run in Unity here.

## 2026-12-24: Kessel Hill: the stair up to the wall, and the room over again

From the player's video: at the foot of the stair up from the gate passage he turned round, hung inside it by his hands, fell,
and stood at the passage's start again.
- **He took the stair for a cliff.** `TryLowerDown` (walking off a raised floor's edge: he lowers himself) looks for ground
  0.45 m past the edge from 0.3 m up; the two stairs to the wall walk rise 0.39 there, so it looked from under them. A flight
  that starts at the edge (`LevelNav.StairFrom`) is walked on to, whatever its slope.
- **A fall puts him back where he last stood**, not at the level's start.
- Compile check OK. Not run in Unity here.

## 2026-12-24: The courtyard: the men stuck at the loft's stair, no climbing with the katana

- **The stair stands beside the lane, but its ramp was across it** (the hay loft's here, the minstrels' in the great hall):
  whoever walked past the foot was lifted onto it. Half on it, a man was on no floor, then on one, then on none: he never
  fought and never got by, and the rest queued behind him. `LevelNav.AsideFlight` + `Fighter.Probe`: people pass by it on the
  floor; a man climbs it only when he's going up after him, the hero when he swipes up at its foot (then holds). A man knocked
  up onto it comes down it. One starting up no longer turns back for the foot he'd just left.
- **A swipe up at a ladder, a ledge or a stair's foot climbs, whatever's in his hands** (nobody within 2.6 m): with the katana
  or the pipe it was always a cut. SWIPE UP: CLIMB shows by a ladder when it's quiet.
- **Seen in the dark:** the blackout's veil 0.82 to 0.6. A strike's flash was a blank white screen: a pale wash over the play
  (0.3), 0.7 in a cutscene.
- Compile check OK. Not run in Unity here.

## 2026-12-24: Voss's gallery: "what is this cream cloth?"

- **The paper screens** were bare rectangles. They stand in dark wooden frames now, two leaves with a lattice, on feet, of
  fibrous paper (`MakeShoji`); it thins when he's behind it, and a cut still tears it out of the frame.
- **The way on waited, saying nothing:** for a tap on a small blank board, or twenty seconds. After the fight he's walked to the
  photograph (HOLD TO GO TO THE PHOTOGRAPH), the memory plays, and the hall opens.
- **The photograph is one:** Voss, and him at twenty on one knee with a wooden sword (`tools/art_student_photo.py`).
- Compile check OK. Not run in Unity here.

## 2026-12-24: Tap then hold runs, without a punch first

The run's tap threw a punch or a kick (since a tap became always a blow). With a man within 2.4 m a tap still hits at once;
with nobody there it waits 0.2 s (while a second press is down, until it's a hold or a tap): held, he runs and no blow is
thrown; let go, the string goes on. A blow at the air already begun gives over to the run. Story and fight mode, bare hands
and weapons. Compile check OK. Not run in Unity here.

## 2026-12-24: The falling dodge

With something about to land on him, any sideways swipe is a roll out from under it (`HeroFallDodge.cs`): bare hands, pipe, knife
or katana, men in the way or not, even out of a punch or a swing. Everything that falls says so (`FallingThings.Warn`): the
passage's stones, the chandeliers (story and fight mode), the Foreman's crane loads. The roll goes as far as it takes to be
clear; at a wall or an edge with no way clear he goes out by the other side. A hint shows until he's done it once (3 times
at most). Otherwise swipes are as they were. Compile check OK. Not run in Unity here.

## 2026-12-24: The last roof, THE SHOT: Voss in plain sight

The aiming camera was behind the hero's head: his own head was half the picture, and over Voss; Voss was black on a black sky.
The camera is beside his head now, Voss whole under the words and the sight on his shoulder; a pale storm glow stands behind
him in all four shots (`Glow`); the close-up before it no longer cuts his head off. Previewed offline with the real figure and
set, before and after. Compile check OK. Not run in Unity here.

## 2026-12-24: The last roof, the hand

- The choice said REACH FOR HIM / LET GO, with the hero already over him and holding nothing: GIVE HIM YOUR HAND / REFUSE.
- The shots of the hands were from Voss's left: his head filled them. All from his right now, where the arm comes up; the choice
  has the two of them clear of its buttons; the grip giving and the fall are clear of the hero's head; the storm glow behind.
- Every subtitle keeps clear of the SKIP and TO PLAY buttons. Previewed offline. Compile check OK. Not run in Unity here.

## 2026-12-24: Maya's eyes

- **In the game:** everyone had the same off-white eyes; hers were lost on her white face. A pale figure (Maya in every chapter,
  the girl on the tower, Elena) has dark eyes, a little larger (`Fighter.PaleEyes`). They blink as before.
- **In the stills:** her dark eyes were inside the ball of her head, only the sparkles out (render_maya.py). On its surface now;
  the thirteen pictures she's seen in are redrawn (memories, flashes, the recap). Compile check OK. Not run in Unity here.

## 2026-12-24: The Road: the walkie in his hand

It was at his mouth for each of his lines and back on the seat for each of hers, changing on the cut (and for one version, on the seat
throughout: nobody talks into a radio that way). Now: her voice comes from it on the seat; he's seen to lean over and take it with
his left hand; through the call it's in that hand, before him while he listens, up at his mouth to talk; when she's gone he
stands it on the empty seat; at the top he takes it again and gets out with it. Two eased values (`seatLean`, `walkieUp`) drive the arm and the
walkie: nothing jumps. Her close shots are from the passenger seat, on the walkie in his hand. Staged and checked with
tools/blender/road_shots.py (updated to match): his hand meets it on the seat within 2 cm. The lightning's prompt said TAP over
SWIPE, and only a swipe counted: THE FLASH! / TAP, and a tap does it. Compile check OK. Not run in Unity here.

## 2026-12-24: "When will you come to me?": the thunder on her walkie

The count from flash to thunder is replaced by the user's idea. The storm is over Maya: her walkie sends him the thunder at once, the
sound itself reaches the car seconds later, and the wait shrinks as he climbs (5 s shown, then 4.2, 2.5, 1.0 with her counting it
out loud: the last roof's count still has its root). The player taps on the real one; too soon says NOT YET, none at all and it goes on.
For a phone with its sound low: the walkie's screen lights, the car shakes, the phone buzzes, and a line from MAYA to YOU, as long as
the wait, carries a dot across (`ThunderLine`). Paid off at the foot of the tower: both at once, "We heard it together!" The
radio's thunder is the same recording through a small speaker (`thunder_walkie`, make_story_sfx.py); the storm's own strikes hold off meanwhile.
The one outside is `thunder_open`: the built thunder is 93% below 300 Hz, all but silent on a phone's speaker.
Compile check OK. Not run in Unity here.

## 2026-12-24: The whole game's cameras reviewed

Every chapter's story was played to its end outside Unity (all the game's own scripts, on a stand-in for the engine, each shot drawn and
looked at). About thirty shots were at fault. The shared causes, in the new StoryShots.cs:
- **Heads cut off:** a close shot looked at the head's bone, which is at the neck. `HeadMid`, the true middle of the head, is what
  `HeroHead()`, `HeadOf()` and the subtitles go by now (SceneVersion 67: the scenes rebuild).
- **A face behind something:** `FaceOf` tries the sides a face can be seen from and takes the clearest.
- **The last fight's dead lying through the next scene:** `ClearStage` takes away the bodies, drums and crates where one is to play
  (the Foreman, the Driver, the Handler).

Then shot by shot. Ch1: the struggle for the gun was black, the lens inside a head; the katana's landing showed bare floor. Bank: the clerk on the
phone sunk behind her counter. Street: the Driver's last words behind an oil drum. Home: Silas behind the hero's head; the blank eight
seconds over the footprints (the camera was above the ceiling); closing Elena's eyes. Park: the hero talking with his head out of the
picture; the Handler's back. Fortress: the drop into the passage, the generator, the Warden, the tower call, the stair, Voss's speech, the
duel's opening, the race for the pistol, the refusal, "Let's go home". Walk-out: they sank out of the foot of the picture as Maya asked to
go home; the camera stays further back. Epilogue: the swing and the drawer.

Also: on a computer, holding E could never finish a drag prompt (it slipped back faster than it filled).
Compile check OK. The stand-in has no particles, rain, glows or wet floors, and one screen shape. Not run in Unity here.

## 2026-12-24: Her ribbon: cloth, at the back of her head, tied by his hands; the thing in the air on the roof

**The ribbon** (Ribbon.cs, Resources/Shaders/Ribbon.shader). It was made of little boxes, and in her hair it was placed by the neck bone:
inside her head. Now thin satin sheets with their own soft light: two pleated loops, a band drawn tight for a knot, two tails that hang,
swing, blow in the wind and part like a V upside down (`RibbonFlutter`, a small cloth chain). It sits at the back of her head, nothing over
the top (the user's choice, from pictures). Everywhere: in the grass, on his wrist, in her hair from the last roof to the end.
- **He ties it** (StoryRibbon.cs, `TieHerRibbon`): off his wrist, out between his hands, over to the back of her head, the bow pulled tight.
  The drag moves his hands, at the pace of hands. It used to appear at the end of the prompt.
- **The drawn pictures** have the same one (tools/blender/ribbon.py, the C# sheet for sheet): five memories, three "taken" flashes, Elena's,
  the ribbon in the grass, and the recap's six. Red in all of them, the rest black and white. In passing: the birthday girl stood inside
  the table behind her cake; the "taken" pictures' black hair was lost on a black wall.

**The roof** (build_fortress_set.py). The thing in the air beside Voss was a gargoyle: boxes, 0.6 m above the battlements. Carved ones now, on
piers; none on the broken corner. The hug after the ribbon was seen from outside, through the battlements: from on the roof now, the
sky behind them. Started from a late checkpoint there was no book for him to pick up: there is.

Compile check OK. Played and looked at outside Unity; the shader itself has only been seen through its copy there. Not run in Unity here.

## 2026-12-24: Voss one-on-one: three rounds, and a harder gun game

It was ordinary fighting between big moments the player only watched. Now three rounds, each played its own way (StoryRoofRounds.cs);
beaten, a round starts again, not the fight (`RoofRound`; test checkpoints for each).
- **I, the teacher:** the same cut twice running and he meets it and answers ("You showed me that one already."). He names his cuts aloud,
  truly three times, then he lies; the red line never does. The blade-lock and the Kata of Three stay.
- **II, the storm:** SWIPE to throw the katana away; TAP as the ring closes on his wrist; SWIPE to twist the blade out (all three were a
  cutscene). Then the lamps go: a veil (`RoofVeil`, about half dark), his eyes over it, two taps of the cane and a ripple before each blow, a
  strike every three seconds or so. He walks round behind the hero in it.
- **III, the edge:** a clean blow drives him back along the roof, his drive the hero; a small track shows how far. Once Maya calls the cane:
  SWIPE DOWN, and an uppercut. At the lip he turns the hero onto it: TAP to stay on, SWIPE to turn him.
- **The gun:** the dark comes down, perhaps a silent flicker as bait, then the strike right overhead: the screen white, GO, the roof lit as day for a
  second, a thick bolt down the middle. The run is longer and a little slower, with a block of the parapet down in each lane (SWIPE UP; late, he
  trips). The ring is tighter. When he has it so does Voss: TAP to tear it free. The race is run at x 156.8; the shot's own marks haven't moved.
- **Mended on the way:** the hero's eyes in the stand-off were a black picture; the wide shot of it showed the wall under the roof.

Compile check OK. Played outside Unity from round one to the fall, well and badly, no errors. The bolt, the white flash, the prompts and the track
are not drawn there. Not run in Unity here.

## The bank: real keys for box 417, and running

- **The keys** (`tools/blender/build_key.py`, `BankKeys.cs`): they were two boxes each, and the left one sat on the number plate, not in a lock. Now his is a brass key with a clover bow stamped 417 on a stitched leather tag, the bank's a nickel guard key on a steel disc. Box 417 has a brass plate and two real locks. A hand brings each key, slides it home and lets go; both turn a quarter round with the locks' barrels while the tags hang straight.
- **The key full screen** (chapter 1's end, chapter 2's start, the recap): a render of the same key and tag (`KeyTag.png`) in place of the one drawn in code.
- **Running**: `PlayerWalk(..., run: true)` on the bank's four walks (up the street, to the counter, both ways out): tap, then hold, runs. A run comes down to a walk over the last metres (`HeroController.ScriptedMark`), so the scene doesn't stop him dead. The prompt says so.
- **Their cameras**: the street's dolly now rides with him (it trailed a runner to the picture's edge); the lobby has its own (`SideDolly`): the fight camera had him tiny at the bottom edge.
- Checked: compile check; the bank played in the off-engine simulator walking and running. Not run in Unity.

## Chapter 3, the house: running

- All six of the chapter's walks run now (tap, then hold), as in the bank: to the gate, into the hall, to the study, to the kitchen, into Maya's room and on to the bedroom.
- Their camera is the bank lobby's, side on (`SideDolly`): these walks are too short for the fight camera to come down to him, and he began them with his legs out of the picture. Out of the fight it eases over instead of cutting.
- **Mended:** the walk into Maya's room could be skipped, and her shelf played with him stuck in the doorway behind the wall: pushing at the edge of the landing as the last man fell counted as "blocked" for the next walk (`HeroController.NewWalk` clears it, for every directed walk).
- Checked: compile check; the walks played in the off-engine simulator. Not run in Unity.

## Running everywhere

- Every directed walk (`PlayerWalk`) runs now with tap, then hold, not just the ones that asked for it: chapter 4's footprints and van chase and chapter 6's ways on joined the bank and the house. The prompt says so. The road and the epilogue have no walk of the player's.
- The run eases to a walk before each scene with a weapon in hand too (the katana's and the pipe's own runs ignored it). A chase (pace 2.8 or more) doesn't ease.
- **Mended:** "HOLD TO RUN" after the van walked at 1.4 m/s with the pipe or the katana in hand; a plain hold runs there now.
- Chapter 1's walk to the shutter: it could already run, but nothing said so and the scene stopped him dead. It eases, and the prompt tells.
- The side camera (`SideDolly`) on chapter 1's walk and chapter 4's two: he was at the picture's bottom edge, and in chapter 1 lost in the dark. Chapter 6's fight camera frames its walks well and stays.
- Checked: compile check; chapters 1 to 4 and 6 played running in the off-engine simulator. Not run in Unity.

## The kitchen, and the Foreman's gun

- **Chapter 1's shutter shot:** began inside the front wall, behind a crate, and came out through the wall as it vanished. One move now, outside it all the way, into the player's own camera.
- **Elena** (`v4_ep_wife.py`, `StoryHome` H8 to H11): she was face down with him kneeling out of reach. She lies on her back, one arm out to the door, dark eyes open. He comes round to her far side, so both are seen; his knees go; his hands shake over her; her cheek, her hand. PRESS AND HOLD draws his palm down over her eyes and her lids go with it (`Fighter.Lids`). He bows over her hand, lays it back at the voice upstairs, and stands. The crane shot no longer starts inside the ceiling.
- **The gun** (`v4_ep_gun.py`, `StoryGunFight.cs`): the two heads made one black shape and a box for a pistol moved by itself. They are face to face now with the light between them, and Voss's pistol model, black, in that gap. Both bodies and the gun run on one clock: hands on it throughout, it goes up, back at his face, over, and round. Same backlight and silhouettes.
- Eleven new clips; SceneVersion 68. Checked in the off-engine simulator; not run in Unity.

## Shields, and a ghost in the park

- **Shields:** the door-man's iron now drops however he goes down (it stood over anyone killed by a low kick, a finish, a throw or a scene), tips over like a door, clangs and lies flat, on stairs and upper floors too (`Enemy.WatchShield`, `ShieldFall`). Dropped knives, crowbars and pistols land on their side.
- **Park:** a man whose last health went through his own guard fought on as an untouchable ghost; a guarded blow no longer kills, and anyone at 0 health falls. A hit taken while a scene holds the hero no longer slides him away in a frozen pose: enemies hold off, and their blows don't land. Maya's question waits until nobody is left, and GO hides during it.
- Checked in the off-engine simulator (shield: every way down, house, park, fortress floor and steps). Not run in Unity.

## Silas, the swipes, the hotel and the front walls

- **Silas** no longer rides up and down in the kitchen chair: the sitting clip's middle key was 8 cm lower than its ends. `SeatHold` keeps the hips on the seat and the feet on the floor; he only breathes, strains and slumps. His apron (and every man's kit: masks, bands) was fixed to the old body's front; it is on his front now and lies over his lap (`FrontOf`, `ApronSkirt`).
- **Prompts wait:** BEHIND YOU ran on by itself after 1.6 s; it waits for the swipe now, Silas coming in with the scalpel in near-frozen time. So do the swing, the thunder, the walk-out, the wrist catch, the aim and END IT, and only a press made after a prompt appeared counts. Fight challenges where being late costs something stay timed.
- **The street:** the Hotel Arcadia's upper windows were built with width and height swapped and hung across the side street, so he ran through them. Fixed in the set script (also the houses across the road, and a tower in the side street), StreetC and StreetCity re-baked. He runs on up the street until the picture goes.
- **Cut-away front walls** go at their real inner face, and decide after the camera has moved: no wall-filled frame on a glide out (Maya's room) and no one-frame flash on a cut. The chapter 1 shot on the floor after the trip stays outside.
- Checked in the off-engine simulator, all chapters. Not run in Unity.

## After a review of all of it

- SKIP into the gun scene: both men are already settled, and the pistol already down. The pistol lands on the floor beside the Foreman, not inside his thighs.
- The shutter scene starts from the walk's own camera (it jumped far out and back).
- A guided walk ends on "blocked" only when he pushes the way it goes: a second of holding the wrong side used to finish it where it began.
- A throw or clinch blow can't take a boss's last breath before his ending (Silas could die in one, and the chapter stopped there).
- Maya's question is dropped if he has already run on into the next fight. Door-men keep their iron while climbing. The run hint stays clear of a line of dialogue.

## The roll: one stroke, down then sideways
- `GestureInput.Corner` reads a finger's whole path: a quick corner (under 0.6 s) is `RollLeft` / `RollRight`, before any throw, cut, dodge or crouch. Rounded, small and slanted ones count; straight swipes, diagonals and the crouch-and-creep don't (17 strokes tried bare-handed and with the katana).
- `HeroRoll`: past the men to the first clear spot, up facing them, weapon kept; safe in the middle only; ROLLED CLEAR slow moment; two, then a rest; bosses follow with a slower blow.
- Lesson ROLL OUT with a cornered guide, the MOVES card, a hint when surrounded. Training progress carried over (`training_mask_v8`).
- Checked in the viewer, not in Unity. The feel of the stroke needs a real thumb.

## Collecting: a tap, and only a tap
- Nothing is taken by walking over it. A tap on the thing (or on its arrow) sends him to it; tapped on the run, he takes it on the stride. G on a keyboard. A tap on something he can't take is an ordinary blow.
- `CollectMark`: a glow, an opening ring and a gold arrow on everything he could take at that moment, nothing on what he can't.
- The first of each kind (katana, pipe, bottle, wrench...): a finger taps it, with its name, until he has taken one (`HintDirector.Pick`, `HudGUI.PickFinger`).
- The katana on the floor is the hand's own blade (it was the old black boxes): white while it can be taken, dull steel while it can't.
- A dead man's weapon falls from his hand and lies flat. It used to stay up in his fist as well as dropping.
- Lesson THROW A BOTTLE, the MOVES card and the banners say tap.
- Checked in the viewer over 20 checkpoints, not in Unity. The finger itself is screen drawing, which the viewer doesn't show.

## Maya in the van
- The figure at the van's window was flat black discs on a lit panel, the van being solid. The van now has a real load space (`build_park_set.py`: back open, lined and lit, the left door's window an opening) and Maya herself stands in it: the same white figure with dark eyes as everywhere, a hand on the glass, her walkie at her mouth, riding with the van up the hill road.
- Only Van and VanDoorL changed in the set (compared mesh by mesh); `--bake=Van,VanDoorL,VanDoorR` bakes just those. SceneVersion 69.

## The first thing to fall on him
- `FallLesson`: once ever, in the story only. The crane's load, a stone or a chandelier stops just over his head, the screen dims and a finger shows the swipe to the open side (`HudGUI.FallLessonGUI`). It waits for the player's own swipe; a wrong gesture only shakes the words. Then time runs, the thing hangs back a moment (`FallingThings.Rate`) and lands where he was. REPLAY TRAINING brings it back; it isn't on the training list.
- Any move that carries him (a roll, a retreat) ends without the body jumping ahead and sliding back: `ClipPlayer.HandOver`.
- Rolling on a stair: the body follows the steps, and he comes up on the one he's reached (he came out under it and fell through).
- Checked in the viewer with all three falling things and 19 checkpoints, not in Unity.

## After a review of the day's work (12 faults, all fixed)
- The roll: safe until he's up (a late blow hit him back at the spot he'd left); hit out of it, it's over at once; it forgets a thing he was walking to; it answers the car's DIVE CLEAR (street, the Driver's arena).
- A move that carries him past a stair beside the lane never lifts him onto it (`Fighter.FloorAlong`).
- Collecting: a tap then a hold still takes the thing on the way; a tap in a blow's follow-through counts; nothing through a floor.
- The falling lesson: rolls the way the finger went; a blade in hand reads the same; nobody can hit him while it's shown; no other hint over it.

## The story teaches as it goes
- `StoryLessons`: 55 lessons, each once, in the fight, at the moment its move is sure to come off (docs/design/story_lessons.md). The training ground is as it was.
- The story's clocks and its lines wait while a lesson has the world stopped (`LessonHold`). Banners, chalk marks and cards stand aside for it, and only remind him of what he has been shown.
- **Creeping while crouched didn't move him** (the standing brake was stronger than the creep), so a guard could never be reached: fixed, in the training ground too.
- A thrown bottle could break on its own collider in its first frame.
- Checked in the viewer: a test thumb that makes exactly what's drawn; every lesson staged, the first fight and long stretches played; the layout audit. Not in Unity.
- After a review (fifteen faults, all fixed): a man's wind-up waits while a lesson has the world stopped (the red line could run out and leave only SKIP); a thumb already down can make the swipe asked for, or the next step's flick; two swipes down however slow or far apart; a slow press on a man counts as the tap; TOUCH TO GO ON takes any touch; letting go between two steps doesn't leave him wound up, and there's a SKIP there too; subtitles, barks, banners and boss bars wait for the lesson; fight mode's reminders and HINTS ALWAYS show as before; crouching out of a run stops him instead of skidding.
- Slow thumbs: with the world stopped, a tap or a two-thumb tap held over 0.2 s and a slow swipe count for what they look like (they were read as "start walking" and ignored without a word). Checked with a thumb already down, and with a slow one.

## Every line is spoken
- 421 lines, 21 voices, 35 moods: `Assets/Resources/Voice`, made by `tools/voice` (its README says how; run it again after changing a line). Voss was recast: deeper, hushed, a shadow an octave under him and a breath of whisper over him.
- Heard through what they come from: phone, walkie-talkie, a memory, a wall, a loudhailer.
- `Core/Voice.cs`: one speaker at a time, the score and the weather step back, pause / lessons / SKIP respected. Scenes hold their shot till a line is done (`LineHolds`); the ones cut to a clock were given room.
- VOICES ON / OFF on the pause screen (saved): the spoken lines alone.
- THE WHOLE STORY's quotes are spoken too.
- After a review: a line stops with its scene (RESTART, MAIN MENU), a pause no longer uses up a held line, the score comes back at its own level after a SKIP, the blade-lock and the gun struggle don't wait for Voss's sentence, and he doesn't call a cut over his own line.
- Checked: every finished file read back by a transcriber against the script; every checkpoint played in the viewer with the real lengths, listing any line cut short. Not heard in Unity.

## The white cylinder in the street
- A phone build leaves out the round colliders nothing else uses, so a bottle's parts have none; switching it off (added with the swat lesson) stopped the bottle half built: a white cylinder a metre wide at the scene's zero, and no bottle. `Throwable.Part` asks first now. Checked with those colliders taken away in the viewer: it came up there too, and is gone at all 71 checkpoints.

## The cracked ceiling in the first shot
- The zigzag strip and its torn lips are gone. The ceiling over him is now a sculpted, rendered sheet (`tools/blender/build_roof_crack.py`): a fracture that finds its own way through weak and strong concrete, hairlines off it, concrete fallen away from its rusted bars, damp, tide marks and lime. It is laid over the baked roof as shade and light, so it takes the storm's flash with it; where it is open right through, the storm shows and flares (`RoofCrackLight`).
- The drop and the beads run on the same line (`RoofCrackPath.cs`, written by the tool).
- The blur (the drop on the lens, his waking eyes) is halved step by step: soft, where it was blocky. The water on the lens is drawn as water, not rings.
- Seen in the viewer, chapter 1 played through; the blur and the lens water can't be seen there. Scene version 70: the scenes rebuild on the next open.

## The ring in box 417
- `RingGUI` drew a circle with a smudge on it. It is now a real band (`tools/blender/build_ring.py`): modelled, "E. — always" and a hallmark engraved inside it, lying on the velvet of its pouch, rendered under a soft light in eight places (`Resources/Story/Props/Ring_1..8`); each picture fades into the next, so the light goes slowly round the gold as we lean in. The words are read off the ring: the caption under it is gone.
- The open box is seen from above, into it (from lower its near wall hid everything, and one grey inside and out it looked like a solid block); the pouch is a drawstring bag, not a cube.
- PUT IT ON: his left hand comes up and he looks at it (it was down behind his hip); the ring is a band round a finger (it was a disc through the hand).
- THE WHOLE STORY's picture of the box shows the same ring.
- The lettering's font (Great Vibes, OFL) is only used to render the pictures; it isn't in the game.
- `Resources/Shaders/Painted.shader`: small solid things with their light painted on.

## 2026-12-25: Nobody glides: the first scene's walk, and every walk in the scenes
- **The report:** after he gets up, in the first scene, he slides to the right with the camera, his legs still. True: 4.4 m of it.
- **Why:** the hero has a rule, "never a walk on the spot": a walk clip on a man who hasn't moved for 0.12 s is put back to
  standing. That shot asked for the walk 0.13 s before it began to move him; the rule took it off, and nothing asked again.
- **Fixed in the rule** (`HeroController.LateUpdate`): in a scene, the walk it took off is given back the moment he is
  on his way, unless something else has been asked of his body since (`ClipPlayer.Asked`). And in the shot: he sets off with the walk.
- **Then every scene was searched** (the simulator, all 71 checkpoints: anyone who travels while his feet don't hold the floor). Many
  walks were given a step rate by hand that wasn't the pace they were moved at: he and Mr. Pell glided the 22 m to the vault at 2.5 m/s.
  - `Fighter.MatchStride`: in a scene a walk steps at the pace he is really going (each clip's own ground speed measured), and his body
    turns the way he's going if a scene that only faces him left or right moves him across it (a scene that turns him itself is left alone).
  - The bank's walks go at one steady pace (`Going`, `WalkPath`) instead of easing from end to end (half as fast again in the middle).
    The corridor is cut to when they're already well down it.
- **He walks faster:** a hold is 1.5 m/s (it was 1.35), and the first scene's walk is the same 1.5 (it was 0.87), so the player takes over with
  no change of pace.
- With a pipe or a katana in his hand he walks as fast (it was 1.4 and 1.3), and the walk to the kitchen is no slower than the others.

## 2026-12-25: Box 417, all of it real
- What he sees on the viewing table is now a set of photographs (`tools/blender/build_box.py`, modelled and rendered; `Resources/Story/Box`,
  20:9): the painted steel box, its lid swinging up (31 pictures), the leather book with its elastic and marker, the velvet pouch, the letter in its envelope,
  the folded deed under it. What he lifts out is gone from the box after (`Taken_1..3`). The old blocks are still there under it, for the shots of the room.
- **The book:** forty-one jobs in his own hand, a number, a date, a name, a place, a sum and "V." each; the leaf bends over after the finger (47 pictures,
  one whole one at a time), and under the last line, in red, "41. I'm out."
- **The letter** and **the deed:** folds, fibres, ink that runs heavier and lighter, the registry's stamp, his scrawl and Elena's name.
- `BoxScene` draws them, the bars over their spare edges, and a soft dark behind a prompt; under the pause card too. `BoxLoad` brings them in while he stands
  over the shut box, `BoxUnload` lets them go after. A cut to his face is a cut (`BoxAway`).
- A shot of him and the box on the table before we lean over it.
- THE WHOLE STORY: THE BOOK shows his ledger, THE RING the open box with the ring on the letter.
- The fade behind the dialogue is one smooth gradient (`DrawFade`); in strips, their overlaps showed as lines.
- The writing's and the print's faces (Nothing You Could Do, Dawning of a New Day, IM Fell English: OFL) are only used to make the pictures.
- Seen as the game draws it: the simulator now records what `OnGUI` draws and paints it. Not seen in Unity.
