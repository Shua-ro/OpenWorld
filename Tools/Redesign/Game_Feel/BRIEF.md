# Brief: the hero's new walk (card 88, first part)

For a Sonnet chat. **Wait for the user's pick: soft, strong, or today's.** Why: `RESEARCH.md`. Goal: `walk/Soft.gif`, `walk/Strong.gif` (today above, new below).
Also wait for card 86 (pixel setup) and card 87 (palette): the clips assume setup B and keep his present colours.

## What is ready

`walk/` holds finished sheets in the game's own grid (96x96 cells, 17 columns, rows Down, Left, Right, Up). Only the walk, columns 3 to 8, is different; `check.py` proves it. `<pick>` is `soft` or `strong`.

| New file | Replaces in `Assets/_Project/Art/Character/Hero` |
|---|---|
| `Body_<pick>.png` | `Body.png` |
| `Body_Boots_<pick>.png` | `Body_Boots.png` |
| `Sword1/2/3_<pick>.png`, `GulpersTooth_<pick>.png` | the sword of that name; body and swords only fit together |

## Steps

1. Did the sheets in `Assets` change since 2027-01-01? Then run `python walk.py` and `python check.py` again first.
2. Read memory note `unity-automation`. Copy the new files over the old ones **with the old names, and leave every `.meta` alone**, so the cells and all links stay.
3. Let Unity import. No clip, code or speed changes: same number of pictures, same times.
4. Card 87 decided on a palette: `python walk.py palette` paints the new sheets with `Palette/openworld-64.hex`. **Tried once: his navy hair turned brown.** Do not use it until the palette has navy tones for him. The pictures outside the walk need the same colours too.

## Check in Play

- All four directions, with each sword and with empty hands, before and after he gets the boots.
- Starting, stopping, a swing and a dash out of the walk: no jump of the head. In the walk his head sinks up to 2 pixels; standing, up to 1.
- Hero size 1 (Ashford, until card 86 changes it) and 1.5.
- A film of him walking, shown to the user.

## Not in this part

Elda's walk, breathing slimes, swaying grass, step dust, hit squash, the body in the sword swing: the next clips of card 88.
