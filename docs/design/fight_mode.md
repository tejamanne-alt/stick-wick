# Fight mode

Fight action is the core of the game; fight mode is where it's played for its own sake, every day.

## The levels

| Card | Unlocked by | Arenas (the story's own fight zones) | Boss (round 9) |
|---|---|---|---|
| **The Tower** | always | endless floors (the fight game as it was, its own controls) | the Brute |
| **The Warehouse** | Ch 1 | loading bay · racking aisle · mezzanine · crane bay | the Foreman (crowbar, guard) |
| **The Street** | Ch 2 | outside the bank · market street · under the railway · crossroads | the Driver |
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

## A run: each level a game of its own (`ArenaPlan`)

**A campaign of nine designed rounds, then endless.** The chapter's boss is met once, at the end of
round 9, on his own ground (the crane bay, the crossroads, upstairs, the car park, the great hall), at full strength; he
never comes back, not in the endless rounds either. Clearing round 9 marks the level MASTERED (a badge
on its card); after that it's endless, everything of the level's mixed, a little tougher every round.

**It starts gently and climbs slowly:**
- **Round 1:** two men on him at most, one attacking at a time (`AttackTokens.Max`), softer than usual (80% health,
  60% damage), all coming from in front of him.
- **A new kind of man every round or two, never two at once.** The first of each comes alone, from in front, when the
  floor is nearly clear, with a moment of slow motion on him and a line on how to beat him:
  - a runner: meet him as he comes;
  - a grappler: hit him first or break the hold;
  - the doorman: kick low, go round;
  - a pipe: dodge, punish, take it;
  - a knife thrower: swat, close the gap;
  - a blade: never stand in front of it.
- **Weapons come late:** the first armed man in round 4 or 5, blades last.
- **The ways in widen:** in front of him, then both ends in turn, then out of the back too.
- **Men at once (cap) and men attacking together rise round by round:** 2/1 to 4-5/2. Toughness rises from 0.8 to 1.1.

**Every level but the Tower fights in squads (`ArenaSquads`).** About three times the men of the first version (160 to 225
in a campaign, 3 or 4 at once in round 1, 10 in round 8; 6 at most in the House), but only two swing at him together (three
late on, and one more while a leader stands), and an ordinary man goes down in about two good blows. A round is waves, a
wave is squads, the next one coming when this one is nearly down (with a small breath of health):

| Squad | Who | What beats it |
|---|---|---|
| The rush | weak men, together, from one end | one good blow each, and keep moving |
| Runners | quick ones from both ends | meet them as they come |
| The pincer | two groups, both ends at once | CROSSFIRE, or break one side fast |
| The wall | the doorman, a knife thrower behind him | go round him, or kick low |
| The hold | a grappler, and a pipe to use it | the grappler first |
| Pipes, blades | armed men | dodge, punish, take it |
| From above | men down from the beams, or off the mezzanine | don't stand still |
| The leader | something red on his head, and his men | him first: the rest lose their nerve for four seconds |

**Each level has its own idea, and a leader with a trick (`Squads<Level>.cs`).** The trick always starts with him standing
still for about a second: hit him then and it never happens (CUT OFF, a style bonus).

| Level | Its idea | Its leader |
|---|---|---|
| The Warehouse | the basics: rushes, pincers, men from above | THE CREW BOSS, a red hard hat: one more may swing while he stands |
| The Street | everything comes by car: it's full of men at the kerb, it unloads them beside the fight, and at the crossroads it's driven through the fight (swipe to dive clear; it hits his men too). Under the railway the train makes them flinch | THE CALLER, a red cap: phones for two more |
| The House | small rooms: every door at once, down the stairs, big ones who grab | THE SMOKER, a red mask: pale smoke, black shapes walking out of it, going round him |
| The Park | a night hunt: packs of runners, men out of the dark, torches | THE TRACKER, a red headband: his torch stays on the hero, his whistle brings knives from both sides |
| The Fortress | soldiers: shields with a blade behind, swords, the bell; the barrels and the wind go on | THE CAPTAIN, a red crest: SHIELDS UP (high is blocked, go low), CHARGE (the line at once), then they're spent |

**One blow, one man (`HeroOneTarget`, the story too):** a strike, a cut or a thrown weapon takes the man it was meant for, or
the nearest in reach, and nobody else goes down with him. CROSSFIRE takes two, one in front and one behind; so does the
pipe's full turn.

**How ten men read (`EnemySquad`):** on each side the two nearest are the LINE, in the lane, and only they swing. The rest
are the CROWD, a step (0.7 m) back in the set and staggered, stepping up as a place falls free. A lopsided crowd sends one
man at a time round him. On stairs, racks and the mezzanine there's no depth, so they queue in file. Eight fallen bodies
stay on the floor (the older ones sink away), so a phone draws about as many as before.

**Each level teaches its own crowd:**

| Level | Crowd | Its lesson |
|---|---|---|
| The Warehouse | the night crew | the basics, one thing at a time; pipes at round 5, the doorman at 7, a blade at 8 |
| The Street | the Driver's men | out in the open from both ends; knife throwers at round 4 |
| The House | the cleaners | tight rooms, never more than six at once; grapplers from round 2 |
| The Park | the Handler's crew | open ground, runners, men round the back, knives across the grass |
| The Fortress | Voss's guard | blades; the hardest climb, but it still starts with fists |

**A round:** its roster arrives in order. An unarmed man always opens, the new kind is held back to two-fifths of the
way through, and the rest come at random moments while there's room, through the ways in the round's plan allows,
never the one he's standing by.

- **Round clear:**
  - bonus = 400 x the round, plus up to 900 for speed, plus 1,000 untouched;
  - a third of his health back;
  - the cut to the next arena.
- **K.O.:** the card shows the score, the round and arena, and the level's best. A tap fights again.

The chapter's hazards keep running: the train under the railway, the great stair's barrels, the wall walk's gusts,
the courtyard's bell.

## The bosses (`ArenaBoss*.cs`)

Round 9, and only round 9, ends on the boss's own ground, once his men are down, with his story phases.
His last blow is the arena's (no story finale, no question), and each set piece's clear puts the ground back as built.

| Boss | His ground | His entrance | His phases |
|---|---|---|---|
| The Foreman | the crane bay | he rides the hook down out of the dark, lands on a knee and a hand, a laugh | I THE CROWBAR (guard) · II THE CRANE at 66% (he runs for the control box, two of his men come in, the hook swings, loads come down) · III BARE HANDS at 33% |
| The Driver | the crossroads | the black car screeches in, he gets out and walks into the lane | I THE BOXER · II THE TIRE IRON at 60% (from the boot) · III THE CAR at 30% (DIVE CLEAR, the crash) · IV BARE HANDS |
| Silas, the Cleaner | the bedroom upstairs | out of the dark at the back of the room, the knife in his hand | I THE KNIFE · II THE CHOKE at 60% (from behind; the screen narrows) · III ANYTHING at 30% |
| The Handler | the car park | the van's back doors kicked open, he steps down out of the dark | I THE GRIP · II THE KNUCKLES at 60% · III CORNERED at 30% |
| The Warden | the great hall | off his post at the table's head, the chain dragging | I THE CHAIN (it takes the katana) · II THE CHANDELIERS at 60% · III BARE HANDS at 30% |

- **The hero during an entrance:** held only for it (2 to 3 s), and only once he stands free, never caught in a move.
  Where he'd be in the boss's way, the cut moves him clear.
- **On screen:** the boss's bar with his phase.

### His finish (`ArenaFinish`)

The blow that would kill him is caught (`Enemy.FinalBlow`: he staggers at the last of his health, out of reach of any
more blows) and becomes a finish in the story's own moves, chosen by what the hero holds:

| Beat | |
|---|---|
| **The catch** | a frozen frame, the flash, time almost stops; his men see it and run. He reels on his feet in slow motion, the camera easing round him. |
| **The marks** | both put where all of it fits on flat, open floor, from either side (a cut hides any shift); no room to throw him, and he drops where he stands. |
| **The string** | at full speed, each blow landing on its clip's contact frame, his body answering it; over the hero's shoulder, the reverse onto his face, then side on. |
| **The last blow** | the frame freezes on it: ink, the streak, the iron or the knife knocked out of his hand (there to be taken). |
| **The fall** | fists or the pipe: lifted off his feet and thrown down in slow motion, the floor shaking, the lamps swinging. The knife: he folds over the thrust and drops. The katana: the pass, through him, the blade home with a click, and only then does he fall. |
| **The hold** | low beside the body; with empty hands the hero walks up and stands over it; his name in the bar: DOWN. |
| **Out** | he's a body like the others, the score, the bars go, the round clears. |

The strings: three for the hands (a different one each visit), the pipe's, the knife's, the katana's. About eight
seconds in all. Nothing breaks into it (`HeroController.CineGuard`).

## No words

Fight mode has no dialogue anywhere: no lines, no barks, no lessons (`Say` says nothing while `FightMode.Active`).
Banners, phase names and the round's tips stay.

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
- More props per arena once they're checked in the editor: the house's tables, the fortress's beams and chandeliers.
- A weekly ladder, rewards for the streak (outfits, the katana from the start).
