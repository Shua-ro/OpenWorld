# Art rule: the page that goes with every Google Flow prompt (card 99)

**Status: NOT APPROVED YET (2027-01-01).** The six samples wait for the user. Card 100 starts when this line says APPROVED.

Look: card 87, "meet in the middle" (`../Style_Critic/build_M/README.md`). All six samples are pieces from the game as it is now.

- `Art_Rule_Page.png`: samples and rules, to look at.
- `Art_Rule_Samples.png`: the same samples without words. **Attach this one**, so Flow does not draw letters into the picture.

## The samples

| | Sample | File in `Assets/_Project/Art` | Shows |
|---|---|---|---|
| 1 | Elda's shop | `World/Ashford/Elda_Shop.png` | calm walls, door size |
| 2 | Tree | `World/Ashford/Tree_Large.png` | leaves in groups, dark line outside only |
| 3 | Well | `World/Ashford/Well.png` | stone and wood in few tones |
| 4 | Hero | `Character/Hero/Body_Boots.png`, first cell | head and body size |
| 5 | Slime | `Enemy/Slime/Slime_Medium_Blue.png`, first cell | simple monster, strong colour |
| 6 | Potion | `Items/HealthPotion.png` | item picture |

## The rules

- **Line:** one pixel, near black (24,20,26), around the outside. Lines inside are a darker shade of the colour next to them. The ground has no line.
- **Tones:** flat steps, no soft blends. 3 to 4 per material: shadow, middle, light, one small highlight. Light from the upper left, shadows cooler.
- **Detail:** leave things out. Large calm areas, details in small groups. Most on people and monsters, then things he can use, then houses, then plants, least on the ground.
- **Colour:** warm daylight, yellow green leaves, warm brown paving and wood. Strong colour only on small things.
- **Head:** 20 to 21 pixels high with hair or hat, about half of the body. Whole person 38 to 46, without the shadow.
- **Door:** house and shop 28 to 30 pixels high. Large halls and gates about 60. Nothing in between.

## The prompt

Attach `Art_Rule_Samples.png` as the last picture. Put this after the description of the new piece:

> Use the last attached image only for the drawing style and the sizes. Do not copy its objects or its character into the picture. Same pixel art: every drawn pixel is one clean square of the same size. One pixel wide near-black outline around the outside only; lines inside are a darker shade of the colour beside them. 3 to 4 flat tones per material, no gradients, no blur, no glow. Light from the upper left, cooler shadows. Large calm areas, few details, no texture on every surface. People have a head about half as tall as the whole figure. A house door is about three quarters of the height of the person in that image. Flat bright green background, no shadow on the ground, no text, no border.

For a plant or anything else green, ask for a flat bright magenta background.

## Check every result before it goes in

1. Cut off the background and bring the picture to its real size: one drawn pixel = one pixel, Nearest Neighbour. At Flow's large size the numbers mean nothing.
2. Measure it with `measure.py`, from the repo root. This line measures any one file; cut a sheet to one frame first:

```powershell
py -3.14 -B -c "import sys; sys.path.insert(0,'Tools/Redesign/Style_Critic'); import measure as m; m.A=''; r=m.one(sys.argv[1],None); print('size %dx%d, dark outline %.0f%%, single pixels %.0f%%, contrast %.2f, colour strength %.2f, colours %d'%(r[0],r[1],r[2]*100,r[3]*100,*r[4:]))" path/to/picture.png
```

3. Compare with its row:

| Kind | Dark outline | Single pixels | Contrast inside | Colour strength | Colours |
|---|---|---|---|---|---|
| Person | 55% or more | 35% or less | 0.20 to 0.30 | 0.30 or less | 32 or less |
| Monster | 75% or more | 30% or less | 0.15 to 0.26 | 0.50 or less | 24 or less, boss 40 |
| Plant | 95% or more | 10% or less | 0.10 or less | 0.25 to 0.35 | 24 or less |
| House | 90% or more | 20% or less | 0.30 or less | 0.15 or less | 48 or less |
| Thing | 90% or more | 25% or less | 0.20 or less | 0.30 or less | 24 or less |
| Item picture | 95% or more | 35% or less | 0.15 to 0.25 | 0.45 or less | 16 or less |
| Ground (a 96x96 piece) | not counted | 5% or less | 0.08 or less | 0.15 to 0.27 | 40 or less |

4. Count head, body and door in pixels by eye: `measure.py` does not know them.
5. Put it beside the samples at the same pixel size and look.
6. One number outside: fix it or make it again. Keep it anyway only if the user says so, and write that in the piece's brief.

`Colours` counts every shade, also ones too close to see. Too many: reduce the colours of the picture, then look again.

## Good to know

- **The limits were set from pieces in the game.** All six samples pass, except the tree's colours (1,067: soft shades of the bought forest; new plants keep to 24).
- **Older pieces that do not pass, not to be redrawn because of this page:** the inn (257 colours), the guild (237 colours), skeletons and necromancer (over half single pixels), barrels and crates (about 40% single pixels), the leather vest picture (289 colours), some townspeople and guards. Do not add them as a style sample.
- **Talk faces** have their own sample: `Art/Npc/Close`, 48x48 drawn pixels shown twice as large. Interface boxes: card 100.
- Everything here is counted in the game's own pixels, 32 per tile. People sheets say 48 per unit but are drawn 1.5 times as large, so their pixels match.
- Not tested: a real Google Flow prompt with this page.
