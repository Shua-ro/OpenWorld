# How to add a part of the story

Files: `Assets/_Project/Story/Resources/Story/`, one per chapter (`Ashford.txt`). What happens when, in one row per part: `INDEX.md` beside this page. Read that, not the scene scripts.

```
# a note, ignored
== Ashford_Letter: A letter lies on her counter     the id begins with the name of the file; words for people
after: Ashford_Boss                                 what must be over. Left out: the part above
when: not Letter_Burned                             more conditions, one per row, all must hold
place: EldaShop 12.0 5.0                            the zone, and where "Start From" puts the hero
from: Village 14 12                                 only if he comes in from another zone: "Start From" begins there
time: clock                                         clock | night | night until Flag
plays: Ashford_11_Letter                            the id of a talk, or a scene script. Left out: the player does it
near: Elda                                          only for a talk: it begins within 2.5 tiles of this QuestTarget
done: Ashford_ReadLetter                            the flag that says it is over. Left out: a flag called like the part
flags: Letter_Found                                 other flags set on the way (for "Start From" and the check)
```

It is a part's turn when something in `after` is over, every `when` holds, and it isn't over itself. CONDITION is the same as in talks: `Flag`, `not Flag`, `Elda >= 20`, `date >= Jan 29`.

- **Only a talk:** the entry and the talk (`Tools/Dialogue_System/RULES.md`). No code. The flag is set when the talk was heard to its end.
- **With its own choreography:** a `StoryScene` in that zone. In `Awake`: `if (!Story.IsDue("Ashford_Letter")) return;`. At the very end `StoryFlags.Set("Ashford_ReadLetter")`; if it leads to another zone, right before `Zones.Travel`. Closed before that, the part starts again.
- **Something the player does** (a fight, reading): no `plays:`; `done:` is the flag that the fight or the thing sets.
- **A new game** begins at the part with `after: start`. The first part of every file needs an `after:`.
- **Two ways:** two parts with the same `after:` and opposite `when:`, from a flag the choice sets. They meet again with `after: A, B` (one is enough). If the ways hang on affinity, which can still change, give each `when: not <done flag of the other>` too.
- **A sub quest:** a file of its own; its first part comes `after:` any part. The main story goes on beside it. Always `time: clock`: a due part with `night` makes it night everywhere.
- **On a date:** `when: date >= Jan 29` (from that day on), `when: date < Feb 2` (until the day before); both rows together are a time window. From year 2 on: `Jan 29 2`. A scene script asks in `Awake`, so it begins when he next comes into the zone, not at midnight. A part that can be missed must not be the only way on.
- **Night:** `night` holds as long as the part is due. The town looks when he comes in, so begin a new night on the way into a zone.

**Then:** Tools > OpenWorld > Story > **Check Story** (parts that can never start, unknown flags, places, talks and scripts), and **Start From...** to play it. Unity checks the form of a changed file by itself.
