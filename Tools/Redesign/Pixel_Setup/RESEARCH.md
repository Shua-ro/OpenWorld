# Pixel setup: why the game reads as moving AI pictures

Card 86, step 1, 2027-01-01. Measured from the project files and six real game screenshots. Unity was not opened.

## Answer

**Settings fix part of it, not all of it.** The sprites are real pixel art and mostly share one pixel size. Three things on top of them break the look, and settings can fix those. What stays after that is in the art: too much fine detail, three different drawing styles, and very few movement frames.

## What is already right

| Check | Result |
|---|---|
| Pixel size in the scenes | nearly all placed sprites are 32 pixels per tile once scale is counted (the hero is 48, drawn 1.5 times bigger, so also 32) |
| Uneven scaling or odd rotation in scene files | none |
| Filtering | 542 of 575 pictures are Point. The 33 smooth ones are mostly portraits and light pictures |
| Compression | 545 of 575 have none |
| Base resolution | 640x360, a normal size for a pixel game |

## What settings can fix

1. **The camera is not on the pixel grid.** The Pixel Perfect Camera is there, but Grid Snapping is off. It draws at full screen resolution, and the camera glides with a soft follow (`CameraFollow`). Pictures slide by parts of a pixel, like cut-outs.
2. **Light and filters are drawn finer than the art.** Glow, dark corners, soft lights and cloud shadows make smooth fades across the big pixels. In the town and gate screenshots only about 60 percent of the pixel blocks have one flat colour, and 7 to 14 percent are clearly broken. One screen has 12,000 to 32,000 colours.
3. **Some things have another pixel size.** Skeletons and the Necromancer are 48 per tile next to a hero of 32, so their pixels are smaller than his. The portal and its glow are 24 (some sparks 12), the cracked ground at the gate is 21.3, mana stones are 48, large slimes are enlarged 1.6 times. Skill pictures, arrows and the whirlwind turn and grow freely. This must be fixed before the grid: on an old picture with a 48 hero, the grid wiped out his eye.
4. **Small leftovers.** 30 pictures are still compressed: slimes, old tiles, the health globe, old windows.

## What only new art can fix

1. **Too fine for its size.** Ground, stones and houses carry small painted detail everywhere, so the eye sees an illustration. The Triangle Strategy team said the same about their own work: more resolution makes characters look like illustrations.
2. **Styles do not match.** Leafy olive trees from a bought pack, round dark-outlined trees from Flow, and smooth ground blobs without pixel texture.
3. **Few frames, made from one picture.** The hero has 3 idle and 6 walk frames, and 2 of the 5 walk steps I compared change only 6 to 20 percent of him. A skeleton has 8 per direction for everything. This is the "pictures moving" part.
4. **Too many colours in some pictures**, for example two shop cabinets with about 3,000 each. Card 87 (palette) covers this.
5. **Portraits are painted, not pixels** (up to 79,000 colours, smooth filter). Card 89 covers this.

## How good pixel games do it

- One pixels-per-unit for everything, Point filter, no compression: [Unity manual](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/2d-pixelperfect-prep-sprites.html).
- Unity normally draws at full screen resolution, so turned sprites get smooth diagonals. "Upscale Render Texture" draws small first and then enlarges, which keeps every pixel square: [Unity manual](https://docs.unity3d.com/6000.6/Documentation/Manual/urp/2d-pixelperfect.html).
- 320x180 (Celeste) and 640x360 (Sea of Stars, Owlboy) are usual base sizes. This comes from a forum thread, not from the studios.
- Mixed pixel sizes, near-duplicate colours and over-rendered detail are named as the usual signs of AI pixel art: [Why AI pixel art looks fake](https://dev.to/handsupmin/why-ai-pixel-art-looks-fake-and-how-i-turned-it-into-real-pixel-art-5b1b). We have some of all three.
- Sprites must be tuned so pixels stay visible: [Triangle Strategy producers](https://www.nintendolife.com/news/2022/05/triangle-strategy-producers-talk-hd-2d-and-why-other-devs-havent-used-it).

## Not checked

The game in motion: the camera finding comes from the settings and code. Sizes changed by code during play were only read, not measured.

Lists: `textures.csv` (every picture), `placed.csv` (every sprite in a scene). Scripts: `scan_textures.py`, `scan_scenes.py`, `grid_check.py`.
