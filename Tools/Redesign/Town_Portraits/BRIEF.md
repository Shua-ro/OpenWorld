# Close-up portraits for Bertram, Bram, Tilly and the innkeeper in the talks (card 97): build brief

User, 2027-01-01: "also do for other portraits, like blacksmith since we can talk to him, bram, tilly, shopinkeeper". Bertram is the blacksmith. **All 15 faces are drawn and approved (user, 2027-01-01: "Yes, all right"): build them.** Build after card 93 (Elda), it uses her code. Read the memory note `unity-automation` first. One Unity user at a time. Commit, no push.

## The pictures
One file per person in `final/`, cells of 96x96, 4 columns, no gaps, 48x48 drawn pixels per face (2x2 each). One by one in `faces/`. In the talk box: `In_The_Box.png`.

| File | Size | Faces, left to right, top row first |
|---|---|---|
| `Bertram_Close_Faces.png` | 384x96 | calm, appraising*, approving* |
| `Bram_Close_Faces.png` | 384x96 | calm, firm, puzzled, fond* |
| `Tilly_Close_Faces.png` | 384x192 | calm, surprised, proud, flat*; second row: happy* |
| `Innkeeper_Close_Faces.png` | 384x96 | calm, curious, smile |

\* = new, has no old picture and no line uses it yet. `appraising` and `approving` are for the smith (card 92); `fond`, `flat` and `happy` for the scene after the gate (card 95).

## Only in the talk boxes
The shop window keeps Bertram's old picture: `TradeWindowBuilder.cs` takes `ArmourShopBuilder.Portrait()`, which loads `Bertram_Portrait.png` itself. So change neither that file nor its name, and keep `AllFaces()` giving the OLD pictures. Keep every old picture with its .meta.

## Steps (all in `Assets/_Project/Editor/EldaArtBuilder.cs`)
1. Copy the four files to `Art/Npc/Close/` and cut each like Elda's in `BuildEldaCloseFaces`: names `<Person>_<face>`, `new Rect(i % 4 * 96, height - 96 - i / 4 * 96, 96, 96)`, centre, no `smooth`. Make one menu item for all five people.
2. In `RefreshTalkFaces`, read `close` from all five files, not only Elda's. The swap by name and the `classic` set then work for the others with no more code.
3. **Trap:** the swap only replaces faces that already exist, so the five faces with * would be lost. Also add to `file.faces` each close-up of that person whose name is not in `AllFaces`. They get no `classic` entry, so they show the close-up in Classic too; that is fine until somebody draws old ones.
4. Nothing else: no talk file, no `People`, no `AllFaces`, no scene. `BramGuard` uses the faces of Bram, so it follows by itself.

## Done when
- `Talks/Faces/`: Bertram 3 faces and 1 classic, Bram 4 and 3, Tilly 5 and 3, Innkeeper 3 and 3, all `faces` from the new files. Elda and the Swordsman as before.
- Check Talks is clean, the edit-mode tests pass.
- New: a talk with each of the four, also Bram as gate guard. Classic: the same talks show the old faces. Switching works in the open game.
- Bertram's shop window looks as before in New and in Classic.
- Sharp at 1280x720, 1920x1080 and 2560x1440.

## Open
- Not tested: anything in Unity, the evening look.
- `puzzled` is mild: one brow is only a little higher.
- Some faces look to the side and some to the front, like the hero's and Elda's.

## What each face shows (Story Director, 2027-01-01)
- **Bertram:** old soldier, honest, few words, judges your gear first. Never a salesman's grin, a wink or rage. calm = sizing you up; appraising = one eye narrowed, mouth to one side; approving = rare small smile.
- **Bram:** retired knight, gruff, dry, warm underneath. Never clowning, tears or feeble. calm = waiting; firm = no argument; puzzled = honestly lost; fond = remembers Pell.
- **Tilly:** talkative, honest, acts confident, hides fear. Never cold, sly, elegant or childish. calm = open; surprised = also nervous; proud = brave face; flat = after his joke; happy = rent money, goodbye.
- **Innkeeper:** about 50, motherly, practical, knows all gossip. Never flirting, suspicious or glamorous. calm = tired and kind; curious = recognises him; smile = shares gossip.

## How it was made
Google Flow, Nano Banana 3, nothing bought, nothing repainted. References: the hero's `Flow_6_Close_Chunky.png` and today's faces (`guides.py`). Six sheets in `source/`, read from the screen at 1344x756; `SHEETS` in `cut.py` says which face comes from which sheet. `cut.py` gives each person one fixed set of 44 colours (`colours.json`). In `Flow_6_Redraw_Tilly.png` a browser button shows over the top left face, which is not used. All with `py -3.14 -B`.
