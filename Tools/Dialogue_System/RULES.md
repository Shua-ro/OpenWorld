# How to write a talk

Files: `Assets/_Project/Dialogue/Resources/Talks/`. The id says where: `Ashford_5_Tea` is talk `Tea` in `Ashford/Ashford_5.txt`. All ids: `INDEX.md` beside this page (grep it, then read the one small file).

```
place: Elda's shop            head of the file, for the index
time: First evening

# a note, ignored
== Tea                        a talk: letters and digits
Elda polite_smile: Words.     person, face, words. Faces and people: Talks/People.txt, Talks/Faces/
You serious: (Words.)         starts with ( = a thought
Elda? polite_smile: Words.    ? = still unknown: "???" and a dark shape
Narrator: Words.              no name shown
   More words.                indented = a new line in the same box
```
Write `{name}` for the hero's name. The first colon ends the name part; colons in the words are fine.

**At the top of a talk**

| | |
|---|---|
| `@dark` | dark shapes instead of faces |
| `@auto 1.7` | goes on by itself after 1.7 s, the game doesn't stop |
| `@subtitle` / `@subtitle alone` | small words at the bottom / also without name and brackets |
| `@canleave` | Esc closes it |
| `@summary` | the text of a skip question |
| `@voiced` | every line must have a recording |
| `@when CONDITION` | only then. Several: all of them |
| `@once` | one time only |

**Between lines** (done in order when the talk gets there)

| | |
|---|---|
| `@mark turn` | tells the scene "turn" together with the next line |
| `@set Flag` | sets a story flag |
| `@lit` | under a line of the hero in a `@dark` talk: his face is clearly seen for that one line |
| `@askname` | under a line: the player types his name |
| `@before hidden_turned 1.4` | under a line: first this face of the speaker, without words, for 1.4 s |
| `@listener armour_glare 1` | under a line of the hero: while he says it, the other one wears this face, changed in one frame. With seconds: not dimmed, and the line stays at least that long |
| `@emote sweat`, `@emote Elda glare` | under a line: a small speech bubble with a symbol over the head of the speaker, or of the one named, while the line comes on. `question` `surprise` `glare` `sweat` `dots` `annoyed` `happy` `heart` `sleep`. Sparingly: one for a strong or funny moment, none in sad or serious scenes |
| `- Words. -> Label; set Flag; when CONDITION` | a choice, 1 to 4 right under a line. `set` and `when` only if needed. `-> end` closes |
| `@label Yes`, `@goto Yes`, `@goto Yes when CONDITION`, `@end` | jumps inside the talk |

CONDITION: `Flag`, `not Flag`, `Elda >= 20` or `Elda < 20` (affinity), `date >= Jan 29` or `date < Feb 2` (the day in the game; from year 2 on `Jan 29 2`). A choice gives affinity by setting a flag that stands in her `AffinityData` rewards.

**Who plays it**
- A scene: `yield return Say("Ashford_5_Tea");`, with marks: `Say("Ashford_3_Guard", mark => { if (mark == "turn") ... })`.
- An NPC: `NpcDialogue` with the id. `== Baker`, `== Baker-Gate`, `== Baker-Night` are versions: the LAST one whose `@when` and `@once` fit is played.
- By itself, without code or scene: a file `Start/Start_Village.txt`. Each talk there plays one time in that zone as soon as its `@when` holds and nothing else is going on.

**Recordings:** `Resources/Voice/Ashford_5_Tea_2.mp3` is the second spoken line. After putting a line in between, run Rename Moved Recordings.

**Then:** Unity checks a changed file by itself. Tools > OpenWorld > Check Talks looks at everything, also scenes, flags and recordings. A new person: a row in `People.txt`. New faces: Refresh Talk Faces.
