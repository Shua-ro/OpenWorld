# Brief: the combined new look (cards 86 and 87)

**Wait for the user's pick (A soft, B strong, C strong by day and soft in the evening).** Setup B is already picked and has its own build chat; this pick is only about colours, light and calm ground. Goal pictures: `A_soft.png`, `B_strong.png`, `C_day_strong_night_soft.png` (left now, right new). Why: `RESEARCH.md`. Read `graphics-method` and `unity-automation` first. One commit per step, no push.

The pictures are made by code from real screenshots (`look.py`), not by Unity. Day and evening shots of the same spot gave the light. The interface was left as it is.

## What the look is
| | Soft | Strong |
|---|---|---|
| Camera | Pixel setup B: 15 x 8.4 tiles seen, today 20 x 11.25 | same |
| Lamp light | 5 hard steps | 3 hard steps |
| Paving | joints 1 row darker, some stones 1 row lighter | only the joints |
| Walls | nearly all texture | about half the contrast between stones |
| Figures | a little brighter | brighter |

Palette: `openworld-64.hex` (also `.gpl`, `palette.png`, made by `make_palette.py`). **Each material keeps its own row**: snapping everything to the nearest of the 64 colours makes speckled walls (tried, rejected).

| Material | Row by day | Row in the evening |
|---|---|---|
| Paving, roads | Paving and dirt, colours 3-5 | Cool grey 3-5; in lamp light Warm stone 2-3, then Paving 5-6 |
| Walls | Warm stone | Cool grey |
| Grass / leaves | Grass / Leaves | the same row, 1 darker |
| Hero, people, enemies, usable things | any row, strongest contrast | same |

**How the light was made:** the light amount is rounded to 5 (soft) or 3 (strong) steps first, then it picks the colour; overlapping lamps were already added together. Hard edges, no glow, no dark corners. Same order as in `../Pixel_Setup/FOR_CARD_87.md`. Exception: in the magic gate picture the light is drawn in the art, so there only the colours were reduced.

**People are at true size:** hero and Elda match their sheets 1 to 1 on the 32 grid (`check_people.py`), also in the older town screenshots.

## Steps
1. **Pixel setup first:** `../Pixel_Setup/BRIEF.md`, setup B.
2. **Test the light in one place** (Ashford, south gate, evening) before any art: 2D lights as Sprite lights with a banded picture (3 or 5 flat rings on the pixel grid, slightly uneven edge) instead of a smooth falloff. Glow and dark corners off in `Look_Day` and `Look_Night`. Compare with the goal picture and **show the user**. Not proven in Unity: a 2D light multiplies colours, it does not change rows, so the evening paving may come out browner than in the goal picture. If so, try a bluer global light before anything else.
3. **Recolour, material by material,** with a script that reads the palette: ground and paving, walls and houses, trees, props, then figures. Keep the originals. Start with the outliers in `RESEARCH.md`. Never recolour the hero's or Elda's large portraits here (card 89).
4. **Calm the ground** as in the table. Cloud shadows: hard edge, one row darker.
5. Other places (clearing, forest road, dungeons, shops, inn): the same rules, one place per commit, before/after each. No goal picture exists for them.

## Check
- Screenshot in grey: hero, enemies and usable things are found first.
- World colours without interface about 50 to 150, not thousands.
- Boss fight and danger marks still easy to see with the nearer camera.

## Not shown, not tested
Movement, fights, dungeons, indoors, the clearing, portraits and the interface in the palette.
