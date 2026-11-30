# Fight mode

Fight action is the core of the game; fight mode is where it's played for its own sake, every day.

## The levels

| Card | Unlocked by | Arenas (the story's own fight zones) | Boss (every 3rd round) |
|---|---|---|---|
| **The Tower** | always | endless floors (the fight game as it was, its own controls) | the Brute |
| **The Warehouse** | Ch 1 | loading bay · racking aisle · mezzanine · crane bay | the Foreman (crowbar, guard) |
| **The Street** | Ch 2 | outside the bank · market street · under the railway · crossroads | the Driver (the tire iron from round 6) |
| **The House** | Ch 3 | kitchen · living room · hall · landing | Silas, the Cleaner (knife) |
| **The Park** | Ch 4 | garden · playground · pond · car park | the Handler |
| **The Fortress** | Ch 6 | switchback road · great stair · wall walk · courtyard | the Warden (iron) |

Left out: the bank interior (no fighting there), the road (the drive), the epilogue.

A level opens when its chapter's story is done (`FightMode.MarkStoryDone`, marked as the next chapter begins). For
testing every level is open (`FightMode.UnlockAllForTesting`).

The level select shows a card per level: a picture of the place (`Resources/FightMode/<id>.jpg`, cut from the sets'
Blender renders), its arenas, best score and round, LOCKED / NEW / CONTRACT badges.

## The combat: the story's

The story's levels are fought in the story's own scenes with the story's combat, unchanged: the V4 body and every move
and animation, the contact controls, the clinch, CROSSFIRE, the weapons and pick-ups, the story's men and their brain
(guard, combos, feints, flanking, the pincer), the lookouts to take quietly. Only the story is gone (`StoryArena`).

## A run

Endless rounds, the Tower's pattern:

- **A round** is fought in one arena; the arenas come round in turn. It brings `6 + 2 x round` men (22 at most).
- **On him at once:** 3, then 4 from round 2, 5 from round 4 (the house's small rooms: 4). Never a crowd: a scene.
- **They arrive at random:** when there's room, after a random 0.9 to 2.4 s (sooner when he's alone), through a
  random one of the zone's own ways in (the far end, the near end, out of the back, the warehouse's rack tops and
  office door), never the one he's standing by.
- **Who:** the chapter's crowd. Brawlers, runners, grapplers, the doorman with his sheet of iron. More of them are
  armed as the rounds climb (12% plus 6% a round, at most 55%):
  - the warehouse's pipes, and from round 4 a sword;
  - knife throwers on the street and in the park;
  - swordsmen at the fortress.

  Each round they're 7% tougher.
- **The boss** ends every third round, 30% stronger each time round.
- **Round clear:**
  - bonus = 400 x the round, plus up to 900 for speed, plus 1,000 untouched;
  - a third of his health back;
  - the cut to the next arena.
- **K.O.:** the card shows the score, the round and arena, and the level's best. A tap fights again.

The chapter's hazards keep running: the train under the railway, the great stair's barrels, the wall walk's gusts,
the courtyard's bell.

## More to fight with (`ArenaKit`)

Placed only where the set's plan says it's clear, checked at runtime against what's there, on flat floor, or left out:

- **The street, under the railway:** two chains from the deck's underside. Grab, pump, kick in passing, let go into a
  flying kick.
- **The park's playground:** monkey bars. Giant circles, the swing kick.
- **A wooden table in the lane** (`BreakTable`) in the warehouse's bays, the street, the park, and Kessel's road and
  courtyard. It can be stood on; a man knocked onto or against it goes through it (THROUGH THE TABLE: damage, and a
  kill by the room).
- **Already in the sets:** the warehouse's hoist chain and mezzanine bar, crates, drums, throwables, the house's glass
  table.

## Slow motion (`ArenaCine`, fight mode only)

Only where it's earned, so it stays an event:

| Moment | |
|---|---|
| The boss's entrance and end, the round's last man | always, the kill cam round him |
| DOUBLE / TRIPLE / MASSACRE (men down inside a second) | the kill cam on the last |
| A kill by the room (wall, drum, train, fall, table) | the kill cam |
| A special finisher (throw, CROSSFIRE, thrown weapon) | a beat, now and then |
| LAST STAND (a kill under a quarter of his health) | once in a while |

The smaller moments keep 3 s apart (4 s for the specials).

## Every day: the contract

One contract a day, the same for everyone that day (seeded by the date):

- a level that's open;
- a twist: DOUBLE TROUBLE (five on him from the start, 40% more men), ARMED TO THE TEETH, BARE KNUCKLE (no weapons on
  either side), GLASS JAW (twice the damage, twice the bonus), or NO MERCY (no healing between rounds);
- a round to reach (4 to 6).

Started from its card, the twist applies. Reaching the round fulfils it. Fulfilled on consecutive days, the STREAK grows
(shown on the level select). Records per level: best score, best round.

## Next

- Locks on: set `UnlockAllForTesting` false.
- Each boss's story phases in fight mode: the Foreman's crane, the Driver's car, the Handler's van.
- More props per arena once they're checked in the editor: the house's tables, the fortress's beams and chandeliers.
- A weekly ladder, rewards for the streak (outfits, the katana from the start).
