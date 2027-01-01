# Brief: a living meadow (card 88, second part)

For a Sonnet chat. **The user picked STRONG (2027-01-01) for the meadow and the hits.** His walk stays soft (`BRIEF.md`). Why: `RESEARCH.md`. Goal: `world/World_Strong.gif` (today above, new below).
Build after card 86 (setup B). Today's colours and light stay. All numbers are in `world/scene.py`, set `STRONG`; 1 tick = 0.02 s. One commit per part, no push. Read memory note `unity-automation` first.

| | Soft (not chosen) | **Strong (build this)** |
|---|---|---|
| Slimes breathe | rest, sunk (1 s a breath) | rest, sunk, rest, raised |
| Plants sway | 1 pixel, one gust in 2 s | up to 2 pixels, and back |
| Plants at his feet | give way 1 pixel | 2 pixels |
| Step dust | 3 small bits | 5 bits, higher |
| Hit | small star, 5 drops | bigger star, 10 drops, picture nudged 1 pixel |
| Both | flat, then tall, then sunk; pale flash instead of red | same |

## Parts

1. **Slimes.** `world/Slime_<size>_<colour>_Life.png`: cells of 32, rows as in the game's sheets (Down, Right, Up, Left), columns: 0 rest, 1 sunk, 2 raised, 3 blink, 4 hit, 5 rebound. Made by `slimes.py`, no new colours, feet never move.
   - Import like `Slime_Medium_Blue.png` (32 pixels per unit, Point, no compression, same pivot).
   - The idle clips (`Animations/slime*`) have one picture: add the breath (columns 0, 1, 0, 2), 0.25 s a picture, so one breath a second as in the clip, and a blink now and then. Each slime starts at another moment, or the pack breathes as one.
   - The large slimes use the medium pictures at another scale: nothing extra to draw.
2. **Hit** (`HitFeedback.cs`). Column 4 during the freeze and 0.04 s after, 5 for 0.08 s, 1 for 0.08 s, then the clip goes on. The Animator must not write over it: pause it meanwhile. Enemies without these pictures keep what they have.
   - **Flash:** today red is multiplied with the sprite, which turns a blue slime nearly black. Use `Flash(pale, solid: true)` with (255, 244, 214) for about 0.1 s. Crits stay gold.
   - Star: `BossFx` already makes sparks; on normal enemies there are none. 10 drops: `SlimeSplash.Show` with the slime's own colours (`SlimeColour`).
   - Picture nudge: 1 pixel against the blow and back, 0.08 s. `CameraFollow.Shake` goes in random directions, so add a small directed push there, in whole pixels (1/32 tile).
3. **Plants** (`MapGround.cs`, tilemap `GroundDecor`, kinds Tuft and Flower). Make bent copies of the tiles: one where the top third moves 2 pixels and the middle 1, one where both move 1, and one bent 1 pixel the other way; the foot stays. Order: rest, 1, 2, 1, rest, -1, rest, rest, 0.25 s each. Give them to a `Tile` with its own `GetTileAnimationData`, starting later the further right the cell is, so the gust travels. For his feet: swap the few cells within 0.35 tiles while he stands there. No stretching or turning.
4. **Step dust.** In `PlayerMovement` where the step sound plays. Colour a little lighter than the ground: grass (196, 203, 128), earth and stone need their own (`Zones.StepSound` already knows the ground). Pool it, as `AfterimageTrail` does.

## Check in Play

- Ten slimes and more on Low graphics: speed as before.
- Hit every kind: slimes, skeletons, Old Gulper (he shakes and squashes by himself), two at once, a crit, a killing blow.
- Plants by day and night; on the road; a save loaded in the meadow.
- Before/after film for the user.

## Not in this part

Trees and bushes (bigger pictures, own job), Elda's walk, the body in the sword swing.
