# Art of the ride to the gate (card 67): files and how to use them

**APPROVED by the user 2026-12-30.** Order: `BRIEF.md`. Pictures: `2_Ride.png` (real size), `3_Ride_Moving.gif` (in motion), `4_Poses.png`, `5_In_The_Saddle.png` (close up). Nothing is in Unity.

## Files in `final/`
Point filter, no compression, no mipmaps, 32 pixels per tile. Everything looks right unless noted.

| File | Size | What |
|---|---|---|
| `Trot_Brown`, `_Grey`, `_Tan`, `_Black` | 576x80 | 6 cells of 96x80, frames 0 to 5 from left to right, shadow included |
| `Ride_Hero`, `Ride_Elda`, `Ride_Elda_Look`, `Ride_Tilly`, `Ride_Bram` | 96x80 | One rider each, no reins (the horse has them) |
| `Stand_Brown`, `_Grey`, `_Tan`, `_Black` | 96x80 | The approved standing horses in the same cell, all looking right |
| `Down_Hero` | 96x80 | Hero half off the horse, goes over `Stand_Brown` |
| `Bram_Sleeve` (looks left), `Tilly_Strap` | 96x96 | Same cell, feet and shadow as their sheets: 48 PPU at 1.5 size, pivot (0.5, 41/96) |
| `Ride_Road` | 640x360 | Ground, repeats sideways every 640 pixels |

- **One shared cell:** horse, rider and `Down_Hero` drawn at the same position fit. Pivot for all 96x80 cells: x 54, y 1 from the bottom (0.5625, 0.0125), the lower edge of the shadow, as in the places below.
- **Pairs:** Hero brown, Elda grey, Tilly tan, Bram black. Each rider only fits the saddle of their own horse.
- **Speed:** 80 ms per frame (12.5 a second). The land moves 6 pixels per frame, 75 pixels or 2.3 tiles a second; then the hooves don't slide. Change both together.
- **Up and down:** horse and rider TOGETHER go 1 pixel up in frames 0 and 3. Never move the rider alone: he must stay in the saddle (user, 2026-12-30: "make sure the chibi characters are actually sitting on the horse"). The rider's picture has gaps where the raised back and front of the saddle cover him.
- Start each horse on another frame: Hero 0, Tilly 2, Elda 4, Bram 5.
- Places in the pictures (pivot, pixels from the upper left of 640x360): Tilly 500,186; Elda 250,186; Bram 420,222; Hero 170,222.

## Different from the brief
- Four extra files, `Stand_*`, so the hero can sit and climb down without measuring.
- Files are named and sized as ordered; cells are 96x80 because tails and riders need room.

## How it was made
Google Flow, Nano Banana 3, 9 pictures, no download; the credits still showed 50 afterwards. `trot_guide.py`, `rider_guide.py`, `road_guide.py` (guides) -> `source/` -> `sprites.py` (cuts, sets the approved colours, lays the approved head, saddle and back over every trot frame) -> `ride.py` (pictures).
