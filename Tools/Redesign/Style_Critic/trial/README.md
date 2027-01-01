# Trial of direction B, "Quiet world, drawn people" (card 87, 2027-01-01)

Direction B was picked on 2027-01-01, with one trial screen first. This is it: the south gate of Ashford, today against quiet, in two strengths. **Stopped by the user on 2027-01-01: "Not better than today: stop". Do not build from this.** The reason was the blurriness of the pictures, not the idea. The judgement below was the critic's, before that answer.

Look at `All_gate.png` and `All_houses.png`. Made by `quiet.py` from the town's own sprites at pixel setup B. It is a picture, not the game: Unity was not opened, nothing in `Assets/` changed.

## The rules tried
1. **People are untouched.** They keep the dark line and all their drawing.
2. **Things lose the black rim.** It becomes a dark tone of the thing itself (brown on a barrel, green on a tree).
3. **Paving:** joints fade; clear stones stay only in patches and along the edge of the road.
4. **Large walls:** most joints fade, some patches stay.
5. **Grass:** fewer and weaker dark blobs.
6. Same colours and same day light as today.

## Busyness (average step between neighbouring pixels, today > soft > strong)
| | Today | Soft | Strong |
|---|---|---|---|
| Paving at the gate | 11.9 | 8.4 | 4.7 |
| Castle wall | 19.3 | 14.6 | 10.5 |
| Guild | 32.7 | 26.8 | 23.7 |
| Inn | 39.3 | 33.6 | 30.7 |
| Box around the hero, for comparison | 29 to 34 | 27 to 33 | 26 to 32 |

## Judgement
- **It beats today's screen.** People are found at once, most clearly in strong.
- **The houses are not solved.** The inn is still as busy as the hero. Code smears windows and beams when it takes more, so in strong the houses get only the soft amount of smoothing. They need a real redraw.
- The strong castle wall shows small smudges from the code. Redraw it too, do not use these pictures as final art.
- Ground, props and trees look good enough to be made by these rules.
- Suggested: strong.

## Not shown
Evening, the forest, rooms, monsters, motion. The colours are close to the game's day light, not the real filter.
