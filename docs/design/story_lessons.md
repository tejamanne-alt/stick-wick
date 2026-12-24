# The story teaches as it goes

The training ground (chapter 1, the shutter) is one place where every move can be practised. This is the other half: **each move
is taught once in the story itself, the first time its situation really arises.** Code: `StoryLessons.cs` (all the lessons are the
list in `BuildLives`), `FallLesson.cs` (the first thing to fall on him), `HintDirector.Pick` (the first of each thing to collect).

**A lesson:** the world stops at the one moment the move is sure to work. The screen dims; the move's name, one line of *why*, the
gesture drawn where it's made (the training ground's own drawing). It waits as long as he takes. His own gesture starts time again
and is the move. A wrong one shakes the words. SKIP appears after three seconds.

**Pace:** one at a time, 16 s of plain fighting between them; what is happening to him (a swing, a grab, a charge, a bottle in the
air) after 4 s. Each place teaches two or three things that can wait; the rest come later. The basics first (`needs`). A move he
has landed three times by himself isn't taught. One that doesn't come off is shown again the next time (three times at most).

| Where it starts | What it teaches |
|---|---|
| The first real fight | punch, kick, parry, break free, grab, knee and throw, roll out |
| Hall 1, the loading bay | run, pick your man, swat, throw, step back, four in a row, kick the crate |
| Hall 2, the racking aisle | the pipe, under his guard, crossfire, stomp, climb |
| Hall 3, the mezzanine | the silent takedown, the shield, the pipe's block, drop on them |
| The crane bay, the Foreman | the first falling load, the charge, the pipe low, throwing the pipe |
| The street | rush, take his back + suplex, flying knee, three kicks, crossfire low, the drum, the pipe overhead |
| Home | catch his arm + arm bar, spear, superman punch, figure eight, hit him first, head scissors |
| The park | slide tackle, crossfire one of each, the full turn, the pipe's crossfires |
| The fortress | jump the barrel, stepping stone, the katana, his red line, the swallow, before he starts, from the sheath, one line two men, the kneeling circle, the chain |

Never on the last roof (Voss's rounds are their own teaching), in fight mode, in a scene, or while the story asks for something.
Told apart from the training ground's memory; REPLAY TRAINING, or the TEST entries in the menu, teach everything again.

**Checking:** `tools/ui_audit/run.sh` lays out every step of every lesson on phone and desktop shapes.
