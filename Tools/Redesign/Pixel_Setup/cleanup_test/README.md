# Pixel cleanup test: proper-pixel-art on the dungeon gate (2027-01-01)

**Result: it does not help here. Nothing from this folder goes into the game.** Picture: `before_after.png`.

- Tried: `proper-pixel-art` 2.0.0 on one standing frame of `Portal_E`, colours limited to the frame's own 5.
- `Portal_E` is already clean pixel art, only drawn at 24 pixels per tile while the grid is 32. The tool finds a picture's own pixel grid; it cannot redraw it on another one.
- Asked for the finer grid, it gave about 68x66 instead of 80x76 (the gate comes out about 15% smaller), whatever the settings. Left on automatic with the small frame it gave a 4x3 picture.
- The gate needs a redraw at 32 (waits for card 87's colours, see `../BRIEF.md`). The tool may still fit big AI pictures with fake pixels; not tested.

Files: `before_on_grid.png` (today, nearest x4/3), `raw_soft.png` (`ppa -w 12 -u 1 -t`), `raw_strong.png` (same with `-c 5`, ends up with 4 colours), both run on the frame padded to 144x114 and enlarged x16. `sheet.py` makes the sheet.

## Trees (same day)

`trees_before_after.png`, made by `trees.py`. The Ashford tree and the forest tree already sit on the grid (32 per tile). Soft looks the same as today; strong (5 colours) breaks them (brown leaves on the Ashford tree, flat holes in the forest tree). Does not help.
