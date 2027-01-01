# What still looks uneven on the grid (card 86, not redrawn yet)

Setup B draws the world once per art pixel (32 per tile). A picture that is not 32 pixels per tile on screen loses or doubles pixels. None of these was stretched or redrawn: the redraw is its own job. Picture: `uneven.png`.

| What | Pixels per tile on screen now | Where |
|---|---|---|
| Portal E, its aura (stones, mist, rim light) | 24 | Ashford, both gates, D grade |
| Aura sparks | 12 and 24 | the same |
| Gate ground and its crack light | 21.3 | Ashford gate (`RankBuilder`) |
| His rim light at the gate | 48 | Ashford gate |
| Large slimes (scale 1.6) | 20 | forest and dungeon |
| Mana stones, their shadows and the S beam | 48 | drops |
| Healing moss, slime core, slime gel, swallowed iron, and their shadows | 48 | drops |
| Skill tomes, worn leather cap, vest and trousers | 48 | drops |
| Amethyst ring | 56 | drop |
| Clearing: ground words, magic circle, rocks, shadows | 48 | clearing |

The light stays smooth on purpose (user: keep today's colours and light).

Source: `placed.csv` (where `eff_x` is not 32), plus the sizes set in code.

## Seen at other screen sizes

| Screen | Enlarged | Tiles seen |
|---|---|---|
| 1280x720 | 2 times | 20 x 11.25 (as before card 86) |
| 1920x1080 | 4 times | 15 x 8.4 |
| 2560x1440 | 5 times | 16 x 9 |
