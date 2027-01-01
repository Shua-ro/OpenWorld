# Direction B again, crisp (card 87, 2027-01-01)

Asked for by the user after the first B trial was stopped for its blurriness. **Waiting for the answer.** Look at `Today_And_B_gate.png` and `Today_And_B_houses.png`. Pictures only: Unity was not opened, nothing in `Assets/` changed.

## What is different from the first trial
- A stone, tile or line is drawn or left out, never faded. Checked: 0 uneven pixel blocks in both pictures.
- The houses are calmed too: flat roof, flat wall stone and plaster, a few tiles and stones as corners (`crisp.py`, places set by hand for the inn and the guild).
- Paving: whole stones only along the edges and in a few groups.
- People are untouched. Things keep their own colours and lose only the black rim.

## Measured (average step between neighbouring pixels)
| | Today | Crisp B |
|---|---|---|
| Paving at the gate | 11.9 | 5.7 |
| Castle wall | 19.3 | 9.3 |
| Inn | 39.3 | 38.1 |
| Guild | 32.7 | 32.9 |

**The houses look calmer but the number did not fall:** beams, windows and door are still drawn fully, and crisp B is a little brighter than today's picture, which has cloud shade on it. To go further, windows and beams need a new, simpler drawing.

## Judgement
- Clearly better than the first B trial, and the closest to today's game: same colours, same people.
- Ground and wall are good enough to build by these rules. Every other house needs its places set by hand or a redraw.
- It looks less like a game with its own face than C does.

## Not shown
Evening, lit windows, forest, rooms, monsters, motion, cloud shadows. Not the game's real light filter.
