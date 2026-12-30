# The ride to the gate (card 67): staging

**STAGING APPROVED by the user 2026-12-30** (the horses must move; Bram and Tilly ride in front and are not part of the talk). **BUILT 2026-12-30**; the trees are the dark green ones of Ashford (`6_Trees_Compared.png`). The words are `Ride_To_The_Gate_Script.md` (locked). `1_Sketch.png` is a rough layout from art the game already has (`sketch.py`), not the final look.

## Order
1. **Yard:** the meeting ends on "Nobody. Shall we go?" and goes black, as today.
2. **Ride:** a forest road seen from the side. All four ride to the right, each on their own horse. They stay in the middle of the screen and the land rolls past. Bram and Tilly are ahead, Elda and the hero side by side behind them. Hero brown, Elda grey, Tilly tan, Bram black.
   - The talk is clicked through as always; the ride goes on until it ends, about 1 to 2 minutes.
   - "She looks him over, then looks again": Elda's head turns to him twice. "She rides on for a moment": about 2 seconds without words.
   - Body armour equipped or not decides which version plays. It is checked when the ride begins.
   - Day, evening and night light follow the clock.
   - Esc can skip it, with the usual question and a short summary.
3. **Arrival:** black, then the gate place as it is today. The four horses stand beside the road. Three are down; the hero still sits in the saddle. "We're here." He gets down badly (one picture, half off the horse), then walks to his place.
4. **Roles:** the talk before the gate. Bram rolls up his sleeve, Tilly tightens her strap (one picture each). Bram walks into the gate, Tilly follows. Elda stops at the edge for the last three lines.
5. The player has control again, with "Enter the gate". What is behind the gate is not built, so it does not open for him yet; Elda waits at the edge.

## Art to make (Google Flow, Graphics Director)
Everything looks to the RIGHT, 32 pixels per tile, hard pixel edges, transparent, no baked day or night light. Final files in `final/`, pictures for the user here.

| File | What |
|---|---|
| `Trot_Brown`, `_Grey`, `_Tan`, `_Black` | Horse trotting, side view, one loop of 6 frames in a row (4 at the least). Same horses, size and saddle as `../Horses/final` (about 67x59; the grey one is lower). All frames in equal cells, hooves on the same line, the body in the same place, shadow as there. No rider |
| `Ride_Hero`, `Ride_Elda`, `Ride_Tilly`, `Ride_Bram` | Each person sitting, side view, holding the reins, drawn apart from the horse so that it can go up and down with it. Head and body as large as their small figures (`Character/Hero/Body_Boots.png` row 3, `../Rank_Unconfirmed/final/Elda_Armour.png`, `Tilly.png`, `Ashford/People/Guard3_Old.png`). Only the near leg shows. Bram has his spear |
| `Ride_Elda_Look` | Same as `Ride_Elda`, head turned to the hero: he is on her near side, a little behind |
| `Down_Hero` | Hero half off the standing brown horse, clumsy: one leg over the saddle, holding on. Drawn apart from the horse |
| `Bram_Sleeve` | Bram standing, looking left as at the gate, rolls up his sleeve. 96x96 cell like his sheet |
| `Tilly_Strap` | Tilly standing, looking right as at the gate, tightens the strap of her patched shield. 96x96 cell like her sheet |
| `Ride_Road` | Ground without trees: grass and a road running sideways, 640x360 or wider, left and right edge meet without a seam. Colours of `Gate_Place_Ground.png`. Road from about y 130 to 245, straight enough that nobody rides on grass |

- **Really sitting (user, 2026-12-30: "make sure the chibi characters are actually sitting on the horse"):** seat in the saddle, near leg bent down over its side, foot at the stirrup; no gap and not standing on top, in every trot frame. The rider goes up and down with the saddle of that frame. Check every frame by eye, in the art and again in Unity.
- The hero's clothes never show his armour in the game, so one hero is enough.
- Already there: trees, bushes, the gate place, standing horses, walking sheets of Elda, Tilly and Bram.
- To show the user: one picture of the ride at the real size (1920x1080, places as in `1_Sketch.png`), and the trot in motion.

## Missing
- Sound of hooves.