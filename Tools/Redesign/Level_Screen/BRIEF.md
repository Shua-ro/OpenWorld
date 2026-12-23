# Blue level-up screen (tutorial, part 5b)

Status: APPROVED by the user on 2026-12-23 (reported by the orchestrator session), now in the game (see `../Map_Pass/PROGRESS.md`). Words and order: `Clearing_Script.md` part 5b.
`Preview.png`: him facing left, right and up at game zoom, the blue text box, and a close-up below. `Preview.gif`: the timing at twice the game zoom, without the text box.

Import all: Point, no compression, no mipmaps, Full Rect mesh.

## 1. The screen in the world
`Screen_World.png`, 576x384: **96x96 cells, 6 columns, 4 rows**, 48 PPU, pivot (0.5, 0.427): the same grid, row order and pivot as the hero. Row 0 (Down) is EMPTY on purpose, see below.

The user wants it about the size of the hero and turned toward him, not toward the camera. It has only marks on it, no words.

- **Place:** put it at the hero's root position at the moment it opens, row = the way he faces. The distance and height are in the picture. Then it STAYS there while he jumps back; do not parent it to him.
- **Left and right:** seen at an angle. **Up:** seen from the front, past him. **Down:** turn him to the right first, because the screen would show its back and cover him.
- **Sorting:** facing up, it is behind him. Facing left or right, sort by its root like other objects.
- Keep it bright: no night tint. Do not add a soft glow. The flat blue light on the ground is in the picture.

| Column | What | Seconds |
|---|---|---|
| 0 | spark | 0.05 |
| 1 | upright line of light | 0.05 |
| 2 | half open | 0.05 |
| 3 | flash | 0.06 |
| 4, 5 | open; repeat (the scan lines move a little) | 0.30 each |

Close: columns 2, 1, 0, 0.05 s each, then hide it.

## 1b. The words: blue text box (UI)
At the hero's size the words cannot be read, so the locked words show in a blue box in the place of the dialogue box. Hide the normal box while it is up.

| File | Size | Border (L, B, R, T) | Use |
|---|---|---|---|
| `Screen_Box.png` | 64x64 | 24, 24, 24, 24 | Image type **Tiled**, not Sliced (scan lines). Keep the Image white. |
| `Screen_Divider.png` | 24x3 | 8, 0, 8, 0 | Sliced. Under the title, 136 wide. |

- Canvas 640x360, 1 pixel = 1 UI unit. Box **208x96 at (216, 248)** from the top left. Any other size: at least 64x64, height a multiple of 4. The visible edge starts 5 units inside the picture.
- Set the sprites' pixels per unit equal to the canvas' reference pixels per unit, or the borders come out at the wrong size.
- Font: monogram, sizes 16 and 32 only (others get uneven pixels). Centred, 1 px outline #0E287C. Text area: x 14 to 194, y 10 to 86.

| Text | Size | Colour | Capital letters stand at y in the box |
|---|---|---|---|
| LEVEL UP | 32 | #E2F7FF | 13 to 27 |
| divider | | | 35 to 38 |
| You are now level 2. | 16 | #BEE2FF | 46 to 53 |
| Spend your skill point. | 16 | #BEE2FF | 64 to 71 |

LEVEL UP and the divider come together, then each line 0.35 s later. Continue with the normal dialogue key. The box just appears and disappears.

## 2. The jump-back (world)
`Shock_Body.png` (with ground shadow) and `Shock_Sword1.png` (Rusty Sword only), 864x384: **96x96 cells, 9 columns, 4 rows** (Down, Left, Right, Up). Same as `Swordsman_Game`: 48 PPU, pivot (0.5, 0.427), sword drawn just above the body, same cell index.

| Column | Pose | Seconds |
|---|---|---|
| 0 | idle pose, eyes wide | 0.12 |
| 1 | knees bend | 0.06 |
| 2 | leaves the ground | 0.05 |
| 3 | highest point | 0.09 |
| 4 | falling | 0.06 |
| 5 | lands | 0.12 |
| 6, 7 | staring, sword up; repeat while the screen is open | 0.45 each |
| 8 | lowers the sword, calm face; after the screen closed | 0.14 |

Then his normal idle, column 0 of `Body.png`. Column 0 here is that same picture except for the face, so nothing jumps.
- Start column 0 together with the screen's column 0.
- The height of the jump is in the frames. The way back is not: move his root **0.375 units** away from the screen during columns 2 to 4 and leave him there. Stop at walls (normal collision).
- Left is the mirrored Right, like his other sheets.
- Only the Rusty Sword is made. The sword renderer has to look in `Shock_Sword1` while a shock cell is showing.
- Player input off from the start until he is back in idle.

## 3. Portrait
`Swordsman_Game/Portraits_Original.png`, **top row, second cell** (index 1, "shocked", x 400 to 800, y 0 to 400 from the top left). Use it as it is, for both thoughts.

## Order
1. The last slime dies, he reaches level 2.
2. The screen opens and he jumps back at the same time.
3. Thought: (...!) in the normal dialogue box.
4. The blue text box with the locked words.
5. Thought: (A level...? Wait. Don't tell me...) in the normal box. The screen is still open in front of him.
6. The screen closes, column 8, idle. Then the skill point tip.

To redraw: `python screen.py`, `python hero_shock.py`, `python preview.py`. They write only into this folder.
