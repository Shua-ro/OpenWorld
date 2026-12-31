# OpenWorld

2D top-down action RPG in Unity 6 (C#, URP). The game is in `Assets/_Project`; `Tools/` holds plans, drafts and helper scripts.

## Find things first

- **`python Tools/Where/where.py <words>`** says which files are about something, what each one is and which lines to look at. Use it before searching by hand, and when a file is not where you expected.
- `python Tools/Where/where.py --outline <file>` lists a file's parts with line numbers.
- Then read only those lines. A hook stops whole reads over 300 lines and cuts very long output; it tells you the way past it when a job really needs everything.
- A new file: start it with one line that says what it is (`<summary>` in C#, the heading in `.md`). That line is what the finder shows. Something moved or replaced: update `Tools/Where/guide.txt`.

## Where to look

| For | Open |
|---|---|
| Adding an item, enemy, place, skill, talk or story part | `ARCHITECTURE.md`, "How to add" (lines 5 to 20) |
| How systems work together | `ARCHITECTURE.md`, only the section you need |
| Spoken lines | `Assets/_Project/Dialogue/Resources/Talks`, rules in `Tools/Dialogue_System/RULES.md` |
| Story order and flags | `Assets/_Project/Story/Resources/Story`, rules in `Tools/Story_System/RULES.md` |
| Locked story | `Clearing_Script.md`, `Ashford_Script.md` |
| Unity: compile, menus, play-test | memory note `unity-automation.md`, before the first Unity step |

`OLD` or `Draft` in a file name means: do not build from it.

## Rules

- Never revert or overwrite changed talk files in git status: they are the user's own edits.
- Only one chat at a time uses Unity or edits a scene. Never while the user plays.
- Tests never touch the real saves.
- `.unity`, `.prefab` and `.asset` files: change them through Unity, don't read them whole.
- Move or rename assets only inside Unity, so their `.meta` goes along.
- Commits: one short plain line, no co-author, on `main`. Push only when the user says so.
- Say what was not tested.
- When the user has to pick (layouts, pictures, voice takes), also write the choice for the dashboard: `Tools/Dashboard/README.md`.
