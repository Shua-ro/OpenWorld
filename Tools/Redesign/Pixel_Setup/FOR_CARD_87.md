# For card 87: what the combined picture must keep to (setup B)

The user picked setup B on 2027-01-01.

## Size

| | |
|---|---|
| Work size | **480x270**, one pixel per art pixel |
| Show it at | 1920x1080, enlarged 4 times, nearest neighbour, as the very last step |
| Tile | 32 art pixels, so 15 x 8.4 tiles are seen |
| People | paste hero, Elda and guards from their sheets **1 to 1**, never resized: their pixels are art pixels |
| HUD | not part of this grid: 640x360, enlarged 3 times, pasted on last |

**The hero does not need a redraw for his size.** His sheet is 48 per tile, but the game draws him 1.5 times bigger, in Ashford too (`heroSize: 1.5` in `Village.unity`), so he lands on 32. Card 87 checked `Ashford_South/game/gate_day.png`: he is at the right size there, so it can be used for people; his eyes broke in their test because it sampled one pixel off. In `Elda_Shop/game/round1/3b_Cut.png` he is still smaller: do not use that one for people.

## Order of drawing

1. Ground, things and people, flat colours, no light.
2. Light amount at 480x270, **rounded to 3 or 5 steps (the user picks) before it meets the colours**. Round the light, not the finished picture, or the sprites break up too.
3. Steps have hard edges of whole art pixels: no half-transparent rim, no blur.
4. Two lamps that overlap: add first, then round.
5. No smooth glow or dark corners on top. If they stay, in steps too.
6. Then colours, then enlarge, then HUD.

## Pictures to start from

- `base/*_480x270.png`: setup B views from real screenshots. The old smooth light is still baked in, and the edges hold bits of HUD (not in `shop`).
- Better for new light: draw the town without light from `../Ashford_Town/town.py` (32 per tile) and paste the people 1 to 1.
- Check: `grid_check.py` on the finished 1920x1080 picture without HUD. Run `py grid_check.py 4 <picture>`; it should show 100 percent flat blocks.

Not tested in Unity: whether the light can be drawn exactly like this. Step 5 of `BRIEF.md` has the two ways to try.
