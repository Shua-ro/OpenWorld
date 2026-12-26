# Dialogue System: design

State read 2026-12-25 (Phase 1). Numbers and line places must be checked again before building.

## Today
- 44 story talks (36 Ashford, 8 clearing) as assets, made by C# in two builders, wired by hand into about 40 scene fields. 5 old Elda talks and 1 sample are not used by the story.
- Other spoken words sit in C# only: `DungeonStory.Entrance` and `FightLine`, `ClearingScene.ThoughtAloud`, 5 skip summaries.
- Hidden rules: "???" gets Elda's voice if the asset's name contains "Elda"; poses hang on line numbers; a recording is found by line number, so a new line in the middle silently moves the recordings.
- `NpcDialogue` and `DialogueTrigger` are in no scene or prefab.

## The idea
A talk is plain text, read by the game while it runs. There are no generated talk assets and no wiring.
**The id tells the file:** cut the id at the last `_`. `Ashford_5_Tea` is talk `Tea` in `Ashford_5.txt`. All 44 ids already have this shape, so ids, recordings and flags keep their names. Finding a talk needs no index and no search, in the game or for a chat.

```
Assets/_Project/Dialogue/
  Resources/Talks/
    People.txt                who can speak: name, letter sound, subtitle colour
    Faces/Elda.asset ...      the pictures of one person, filled by the face builder
    Clearing/Clearing.txt
    Ashford/Ashford_1.txt ... Ashford_5.txt, Ashford_5b.txt ... Ashford_10.txt
    Start/Start_Village.txt   talks that start by themselves in that zone (none yet)
```
`Tools/Dialogue_System/RULES.md` is the format on at most 60 lines, `INDEX.md` beside it is written by Unity: one row per talk. Both stay outside `Assets`, so writing them never starts an import.

Folder = the part before the first `_`. One file = one story part, about 10 to 60 lines.

## The format
```
# free note, ignored
place: Elda's shop            two head lines, for the index
time: First evening

== Tea                        a talk
Elda polite_smile: Words.     person, face, words. No face = none
You serious: (Words.)         in brackets = a thought
Elda? polite_smile: Words.    ? = still unknown: "???", dark shape, but her own voice
Narrator: Words.              no name shown. An indented next line = a new line in the same box
@...                          an instruction. Nothing else ever starts with @
```
At the top of a talk:

| | |
|---|---|
| `@dark` | dark shapes instead of the faces |
| `@auto 1.7` | goes on by itself after 1.7 s, the game doesn't stop |
| `@subtitle` | small words at the bottom, no box. `@subtitle alone` = no name, and brackets not shown |
| `@canleave` | Esc closes it (story talks can't be closed) |
| `@summary` | the text of the skip question, not spoken |
| `@voiced` | every line needs a recording: the check says which is missing |
| `@when CONDITION` | only then. Several = all of them |
| `@once` | one time only: flag `Played_<id>`, set when it was played to its end or closed with Esc under `@canleave`. Not after a skip, death or travel |

Between lines:

| | |
|---|---|
| `@mark turn` | tells the scene "turn" together with the next line that is shown |
| `@set Flag` | sets the flag when the talk gets there. After the last line: only when the player goes on past it, never when it is broken off |
| `@askname` | the player types his name after the line above |
| `- Words. -> Label` | a choice, 2 to 4 under one line. Then optional `; set Flag` `; when CONDITION`. `-> end` closes |
| `@label Yes`, `@goto Yes`, `@goto Yes when CONDITION`, `@end` | jumps inside the talk |

CONDITION is `Flag`, `not Flag` or `Elda >= 20` (affinity points). It is the same everywhere. Points come from flags as today (`AffinityData` rewards), so a choice gives affinity by setting a flag.

**Exact rules**
- Instructions run in order when the talk reaches them; a jump passes over those in between. A mark with no line after it is an error. `Say` counts lines shown, not line numbers, so a jump back to a line fires its mark again.
- The first colon ends the name part. The longest name from `People.txt` wins and the rest is the face, so `Old Gulper angry: ...` works. Colons in the words are fine.
- A thought is a line whose words start with `(`; without a closing `)` it is an error. Words are kept raw; only the box adds the italics, subtitles don't.
- A choice is cut at its last ` -> `. An indented line is only words, whatever it starts with, and belongs to the line above. Empty lines mean nothing.
- Talk names are letters and digits; `-` only starts a version.
- `Say` of a talk whose conditions all fail logs an error and goes on; for an NPC or `Start_` file it just means nothing to say.
- **Recordings** count spoken lines from 1 in the order of the file (not choices or instructions), under the version's own id.

**Changing with progress:** talks `Baker`, `Baker-Gate`, `Baker-Night` are versions of one talk. Whoever plays `Baker` gets the LAST version in the file whose conditions hold; a used-up `@once` is passed over.

### Example 1: a normal talk (`Ashford_5.txt`)
```
== Tea
Elda polite_smile: You look cold. Drink.
You serious: (In the game, her tea restores your health.)
```
### Example 2: voiced lines at the gate (`Ashford_9.txt`)
```
== Entrance
@subtitle
@voiced
You: (...It's cold.)
Elda: It looks like an E.
You: It always does.
Elda: Then lead the way. You claim to know this place.
```
Recordings stay `Resources/Voice/Ashford_9_Entrance_1.mp3` and so on.
### Example 3: a choice with a condition (invented, only a sample)
```
== Baker
Baker: Good morning.

== Baker-Bread
@when Ashford_AtTheGate
@canleave
Baker: Will you take the eight loaves?
- I'll take them. -> Yes; set Sample_TookBread
- Elda sent me. -> Elda; when Elda >= 50
- Not today. -> end
@label Yes
Baker: Thank you.
@end
@label Elda
@mark smile
Baker: Then they are free.
```

`People.txt`, one row each: `Elda | shows Elda | sound Elda | colour F6A0B0`. `You` shows the hero's name. `Narrator` shows nothing and is silent; `Stone` is silent. A new person without pictures is one row of text.

## How scenes play it
```csharp
yield return Say("Ashford_5_Tea");
yield return Say("Ashford_3_Guard", mark => { if (mark == "turn") ... }, guard.transform);
yield return Skippable(PartFive(), "Ashford_5_Skip", costs: Affinity.Elda);
Subtitle.Say(Talks.Get("Ashford_9_Entrance"), line: 0);   // the scene keeps its own waits
```
- Ids are written out in the call or stand in a field marked `[TalkId]` (the three spots in the square, NPCs). The night talks in `EldaShopScene` become three written ids. So search and the check find them all.
- Marks: line 0 of `3_Guard` and line 1 of `7_Leave` get one each. They fire in the same frame as `onLine` today.
- An NPC (`NpcDialogue`) holds one id and gets the right version by itself.
- `Start_<Zone>.txt`: a talk there plays by itself when its `@when` holds, while no scene, talk, menu, travel or death is going on: always as if `@once`, and at most one try per visit to the zone, so a broken-off talk never starts again at once. This is the way for a new small talk without C# or a scene. It replaces `DialogueTrigger`. It does not order the story: that stays open for the "story system" proposal, which can call `Talks` by id.
- An unknown id or broken talk logs an error and the scene goes on. It never hangs.

## Code
| File | Job |
|---|---|
| `Scripts/Dialogue/TalkParser.cs` | text to `Talk`, errors with file and line. No Unity scene needed; game and check use the same one |
| `Scripts/Dialogue/Talks.cs` | `Get`, `Pick` (version), `Prepare`; loads one file when first asked and keeps it. Emptied when Play starts (domain reload is off) and when a talk file is imported |
| `Scripts/Dialogue/Condition.cs` | the one condition rule |
| `Scripts/Dialogue/TalkStarter.cs` | the `Start_` files |
| `DialogueSystem.cs` | plays a `Talk` instead of `DialogueData`. Look, timing and sounds unchanged |
| `Editor/TalkCheck.cs`, `Editor/TalkIndex.cs` | check tool and index |

Speed: a file of 60 lines is read in well under a millisecond, once. Faces are one asset per person, so a new person costs memory only where they speak. Scenes call `Talks.Prepare("Ashford_5", ...)` while the screen is still dark, so the pictures don't load in the middle of a scene.

## The check: Tools > OpenWorld > Check Talks
Each problem as `Ashford_5.txt:12: no face "happpy" for Elda`; a click opens the line.
- **Errors:** unreadable line, double talk or label, unknown person, face, label, instruction, condition or affinity person; an id asked for in C#, a scene or a prefab that doesn't exist; more than 4 choices, or all choices with a condition; empty talk; `@voiced` line without recording; recording without a line; a talk in `Start_` for a zone that doesn't exist.
- **Ids in use** are read only from `Say`, `Get`, `Skippable`, `Prepare` and `[TalkId]` fields, because some ids are also flag names (`Clearing_Screen`).
- **Flags:** computed ones (`Affinity_<id>_<step>`, `_Skipped`, `_Listened`, `Played_<id>`) are known. Otherwise `@when` or `when` on a flag that no talk sets and that stands nowhere as text in `Scripts`, scenes or data assets = error. A flag set by a talk that nobody asks for = warning.
- **Warnings:** talk never used; mark no scene script knows; line too long for the box.
- **Moved recordings:** `Tools/Voice/recorded.txt` keeps, per recording, the words and a fingerprint of the sound file. Other words with the same sound file = error, naming the line where those words are now; the fingerprint is looked up across all recordings, so a wrongly renamed file is found too. A sound file never seen before is accepted with the words it has. `Rename Moved Recordings` in the same menu puts them right after a line was put in between.
- When a talk file changes, Unity checks that file at once and writes `INDEX.md` again. The full check (scenes too) runs from the menu.

`INDEX.md` has a head per file (place, time) and one row per talk: id, who speaks, number of lines, conditions, flags it sets. A chat greps it, then reads one small file.

## Why not a package
From knowledge, not tried here. **Ink** is strong at branching prose, but face, voice and marks would be loose tags, and it keeps its own variables beside `StoryFlags`. **Yarn Spinner** is closer (speaker names, commands, line ids), but brings its own variable storage, line views and compiled project, and our box, thoughts, skipping and saves would all need bridges. Both are good for large branching stories; ours is mostly straight talks timed with scenes. Our parser is a few hundred lines with one flag store. The files are regular enough to convert later if that ever changes.

## Moving over: one commit per step, the game works after each
1. **Before.** `Tools/Dialogue_System/before.txt`: every talk as the game has it (id, line, speaker, face, words, flags, name, choices, options, recording), from the assets, plus the words in C# read from the code itself. And `before_shown.txt`: a script plays each talk in the running game and notes what the box really shows per line: name, words, picture and tint left and right, bubble, thought or box, letter sound, recording, going on by itself. The scene fields give the list "field = id".
2. **Text files,** written by a one-time script from `before.txt`, not by hand. Parser, `Talks`, check. Nothing uses them yet. Export again from the text: `after.txt` must equal `before.txt`.
3. **Switch.** `DialogueSystem`, `Say` and all scene scripts to ids; `Spot.thought` becomes an id (moved inside the scenes by script). Marks instead of line numbers.
4. **The rest:** subtitles, thoughts aloud, skip summaries.
5. **Remove the old way:** both `Talk` helpers and all words in the builders, the fields, all `DialogueData` assets (the empty class `DialogueData.cs` is still there and can go), `DialogueTrigger`, the sample. Also its other users: the sample in `DialogueUIBuilder`, the old talks in `EldaArtBuilder`, `fallbackDialogue` in the box and in `UI.unity`. Builders place people and scenes only, so they can't bring old words back. The 5 unused Elda talks stay in git history and in `before.txt`.
6. **Around it:** check with voices and flags, index, `RULES.md`, `Start_` files, `Tools/Voice/lines.py` reads the text files (its list must come out the same, without the old Elda talks), `ARCHITECTURE.md`.

## Proof that nothing changed
- `before.txt` = `after.txt`, and `before_shown.txt` = `after_shown.txt`, byte for byte. Pictures are compared by file and id, not by name, because some face names exist twice. The unused old talks are listed apart as removed.
- `shown` is taken twice: each talk alone, and all in story order one after the other, because faces stay for 10 seconds between talks.
- Line ends: the parser, the check and `lines.py` accept both kinds.
- Every scene call against the "field = id" list from step 1: the same id at the same place.
- Order of talks, flags set and marks in a full run from the clearing to the boss door, in the Temper.
- `LINES.csv` before and after are the same, apart from the removed old Elda talks.
- Saves hold flags, not talks. No flag gets a new name.

## New text from the Story Director
`Ashford_Script.md` stays the locked script. A new part becomes one new file: `> **Elda:** words` turns into `Elda face: words`, `[Name]` into `You`, and stage directions stay in the script or become `@mark`. `lines.py` still says which spoken lines are in no locked script.

## Review (one Opus agent, 2026-12-25)
Verdict: sound, build after fixes. All its rule, cache, check and proof points are worked in above. Not followed: it wanted to cut `INDEX.md` (asked for in the brief; moved out of `Assets` instead) and the `Start_` files (without them a new small talk would need C#; kept, with the strict start rule). Not tested yet: anything in Unity, builds, picture loading.
