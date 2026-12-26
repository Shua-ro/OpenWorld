# Story System: design

## Today
The order of the story is spread over five scene scripts: each works out its own turn from flags (`AshfordScene.Due`, `EldaShopScene.TalkDue/NoticeDue/NightDue/SwordDue`, `GateScene.Due`, `DungeonStory.Due`, `ClearingScene`), and `DayClock` and `Town` know which flags mean "the first evening". The test menu has the flags a third time. To add a part you must read them all.

## The idea
**The list says what comes when. `Story` works out what is due. `StoryFlags` remembers.** Like `Quests`: nothing new is saved, there is no second store.

One small text file per chapter in `Assets/_Project/Story/Resources/Story/` (`Clearing.txt`, `Ashford.txt`), one entry per part:

```
== Ashford_Tea: Tea in Elda's shop, then the lamp goes out
place: EldaShop 10.9 5.0
time: night until Ashford_Day
plays: EldaShopScene
done: Ashford_LampOut
flags: Place_EldaShop, Ashford_InShop
```

| | |
|---|---|
| `== Id: words` | the id starts with the name of the file, so an id says where it stands. The words are for people |
| `after: Id` | what must be over before. Left out: the part above. `after: A, B` = one of them is enough (branches meet again). `after: start` = a new game |
| `when: CONDITION` | the same rule as in talks: `Flag`, `not Flag`, `Elda >= 20`. Several rows: all of them |
| `place: Zone x y` | where it plays; x y is where "Start From" puts the hero |
| `from: Zone x y` | only if the part begins on the way from another zone: "Start From" puts him there instead |
| `time:` | `night`: the story holds the night and the clock stands still. `night until Flag`: only until then. `clock`: the clock decides. Always written: forgotten, it would make day of a night |
| `plays:` | a scene script, or the id of a talk. Left out: the player does it (a fight, points) |
| `near: Target` | only for a talk: begins when he is near this `QuestTarget` |
| `done: Flag` | the story flag that says it is over. Left out: the flag is called like the part |
| `flags:` | other flags set on the way, for "Start From" and the check |

**A part is due** when a part in `after` is done, every `when` holds, and it is not done itself. "What comes next" is not written: it is worked out, so it can never contradict `after`. The index shows it.

## Code
- `Scripts/Story/Story.cs`: reads the files; `Story.IsDue(id)`, `Story.IsDone(id)`, `Story.Night`. Worked out from the flags when asked, so loading, dying and quitting need nothing.
- `StoryParser.cs`: text to parts, with the file and line of every mistake.
- `TalkStarter` (it already plays small talks by themselves) also plays a due part whose `plays` is a talk, and sets its flag at the end. So a part without its own choreography is only text.
- Scene scripts keep their hand-timed code. They ask `Story.IsDue("Ashford_Tea")` where they checked flags, and set their done flag with `StoryFlags.Set` as before.
- `DayClock`, `Town` and `ShopRoom` ask `Story.Night`.
- `StoryScene` gets what all scenes repeat: waiting until the zone is ready, "is the player free now", and giving everything back. Walking stays where it is: her walk in the shop (pot, sword, sounds, a paused game) and in the square (hurried, in game time) only look alike.

## Tools (Tools > OpenWorld > Story)
- **Check Story:** unknown `after`, circles, parts that can never start (nothing sets a flag they need; or they need a flag that only comes later; or `not` a flag that is always set before), unknown flags, places and talks, a script that is not in that scene or never asks for the part, ids in the code that don't exist. Writes `INDEX.md`: one row per part with what comes next.
- **Start From...:** a window with a button for each part. It sets the flags of everything before, in a save of its own (`Library/StoryTestGame`). Replaces the Test Game menu.

## Examples
A talk, no code:
```
== Ashford_Letter: A letter lies on her counter
after: Ashford_Boss
place: EldaShop 12.0 5.0
plays: Ashford_11_Letter
near: Elda
```
A choice in two ways that meet again (the choice in the talk has `set Letter_Burned`):
```
== Ashford_Ash: She smells the smoke
after: Ashford_Letter
when: Letter_Burned
...
== Ashford_Read: She reads it with him
after: Ashford_Letter
when: not Letter_Burned
...
== Ashford_Leave: They leave the town
after: Ashford_Ash, Ashford_Read
```
A sub quest: a file of its own, its first part has `after: Ashford_Gate`. The main story goes on beside it.
A death that belongs to the story: a part `after: Ashford_BossDoor` with its own script in the dungeon, which asks `Story.IsDue` when he falls; the next part names another place.

## Moving over
1. Files, parser, `Story`, check, tests. Nothing uses it yet. 2. Clearing. 3. Ashford and the shop, with the time of day. 4. Gate and dungeon. 5. Talk parts, Start From window; the Test Game menu goes. 6. What the scenes share.

## Proof
- A whole game by script before and after: flags with place, light and clock, quest steps, every line with faces, who has control.
- The old rules written down as they were, asked against the new ones for every combination of flags.
- Allowed to differ only where a saved game from an old version is needed to get there (the user's rule: old saves are not supported).

## Review (one agent, 2026-12-26)
Taken over: `time:` must always be written; a night in a sub quest would darken the whole world (rule: always `clock`); ways that hang on affinity must exclude each other with `not <done flag>`; a talk part counts only when it was heard to its end (`DialogueSystem` sets the flag); a done flag that leads to another zone is set right before the journey; the old and new rules are compared for the states a game can reach.
**For the scene where Old Gulper kills him:** it fits as a part (`after: Ashford_BossDoor`, own script), but `RespawnManager.OnPlayerDied` always shows the normal death screen: that scene needs a way to take over there. Also to decide with it: what if he wins (`after: A, B` lets both go on), and `Boss_OldGulper_Lost` costs him the first-try reward. Nothing of it is built.
Not taken over: leaving out the index (it shows what comes next, which the files don't), and leaving out the shared scene code (asked for; kept to three small helpers).
