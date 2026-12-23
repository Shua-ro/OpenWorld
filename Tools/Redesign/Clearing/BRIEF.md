# Clearing art (tutorial scene)

Status: APPROVED by the user on 2026-12-23. The build in Unity is next. Script: `Clearing_Script.md` (repo root).
`Preview.png` is 1920x1080 at the real game zoom. Its night colour is only an approximation; the files have day colours.

Import all: Point, no compression, no mipmaps.

| File | Size | PPU | Pivot | Notes |
|---|---|---|---|---|
| `MagicCircle.png` | 170x128 | 48 | 0.5, 0.5 | Flat on the ground, below the hero. Glow included. Lavender. Do not darken it with the night tint. |
| `WarpStone.png` | 60x84 | 32 | 0.5, 0.095 | Normal. |
| `WarpStone_Glow.png` | 60x84 | 32 | 0.5, 0.095 | Same size and position: fade it in over the normal one. |
| `Rock_Sword.png` | 72x72 | 48 | 0.5, 0.11 | The sword in it uses the shape and colours of the Rusty Sword (`Sword1`), blade a little longer. |
| `Rock_Empty.png` | 72x72 | 48 | 0.5, 0.11 | After pickup. Swap the sprite in place. |
| `Ground_Text.png` | 284x76 | 48 | 0.5, 0.5 | ANSWERS WAIT / AT THE END. Flat on the ground, below the hero. |
| `Hero_WakeUp.png` | 864x96 | 48 | 0.5, 0.427 | 9 cells of 96x96, same grid and pivot as `Body.png`. |

## Hero frames
0 asleep, 1 lying with eyes open, 2 rising, 3 sitting and looking right, 4 blink, 5 looking left, 6 crouching up, 7 standing to the side, 8 standing to the front.
- Frames 7 and 8 are the same pictures as his idle Right and Down in `Body.png`, so play can continue from there without a jump.
- Suggested order: 0 (hold), 1 (0.8 s), 0 (0.12 s), 1 (0.6 s), 2 (0.15 s), 3 (0.6 s), 5 (0.8 s, looks left), 3 (0.8 s, looks right), 4 (0.12 s), 3, then 6 (0.18 s), 7 (0.2 s), 8.
- To put the lying hero in the middle of the circle, place his root 0.15 right and 0.31 up from the circle's centre.
- No sword: hide `HeldSword`.

## Notes
- The warp stone has only worn marks, no readable words (user's rule: that text is dialogue only). Its light is the cyan of the existing waypoints, so it reads as travel; lavender is only for the summoning circle.
- The rock is the boulder from `TX Props.png` with a slit cut into it.
- Mist, night look and sword slashes are made in Unity, not here.
- To redraw everything: `python build.py` (needs `../rig` and `../Swordsman_Game/Body.png`).
- `WakeUp_Preview.gif` shows the wake-up with the suggested timing.
