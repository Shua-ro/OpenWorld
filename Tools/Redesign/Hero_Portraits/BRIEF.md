# The hero's portraits in real pixel art (card 89): brief

**Wait for the user's pick: A, B (recommended) or C.** Goal pictures: `A_Bust.png`, `B_Close.png`, `C_Sprite.png`. Why: `RESEARCH.md`. The choice is on the dashboard: `Tools/Dashboard/choices/hero-portraits.json`.

| | A: head and shoulders | B: close-up | C: like his small figure |
|---|---|---|---|
| Drawn pixels | 48x48 | 48x48 | 32x32 |
| Screen pixels each at 1080p | 6 | 6 | 9 |
| Colours per face | 11-12 | 11-13 | 12 |
| Good | closest to today | moods are easiest to read, most personality | matches the small figure best |
| Less good | eyes are only a few pixels | hoodie hardly shows | looks younger, little room for quiet moods |

His look is unchanged: tired eyes, navy hair, gray hoodie. New: pale skin like the small figure, and his head and shoulders move with the mood. Every colour is one of his small figure's own (`Body_Boots.png`), because the user answered card 87 with "keep today's colours and light"; the new palette is not used. The pixels are larger than the world's 4 (pixel setup B) but whole steps of the interface's 3.

## How his personality shows (no new lines)
- **Calm** is his normal face: half-closed eyes, flat mouth.
- **Unimpressed:** head back, one eyebrow up, looks down his nose. For dry remarks.
- **Half smile:** looks away when he smiles; he does not want to be caught at it.
- **Determined:** chin down, straight at the player. Rare, so that it counts.
- Strong comedic faces stay rare and in the quieter version.

## Step 1: draw the missing faces (no Unity)
Four exist in `faces/`. The talks use 16 names, so 12 are missing. Install nothing before all 16 are there, or two styles mix.

| Have | Name in the talks |
|---|---|
| calm / unimpressed / half_smile / determined | `serious` / `deadpan` / `half_smile` / `resolute` |

Missing and used: `puzzled`, `wonder`, `uneasy`, `sorrow`, `shocked`, `awkward`, `tired`, `stunned`, `confused`, `scared`, `proud`, `frozen_smile`. Not used by any line today: `awkward_laugh`, `soft_smile`, `afraid`, `disgust`, `focus`, `smile`; draw them last.

1. Google Flow, Nano Banana 3, 16:9, own project and tab. Nothing bought; if the credits are gone, tell the user at once.
2. Attach `source/Guide_Face_And_Sprite.png` and the chosen sheet: A `Flow_1_Bust_Chunky`, B `Flow_6_Close_Chunky`, C `Flow_3_Sprite_a`. Four faces per picture, 2x2, flat green. Ask for the same pixel size, framing and pale skin, one short line per mood with the head's tilt. No sweat drops, no big grins.
3. Show the picture at its real 1344x756 and read it from the screen. Measure the grid: it must be 7 screen pixels per drawn pixel (C: 14). Throw away any with a mixed grid; two of six had one.
4. Add the sheet to `SETS` in `cut.py`, run it, then `preview.py`. Never repaint a face by hand; ask Flow again.
5. Show all faces beside each other to the user and wait for the yes.

## Step 2: install (Unity, after the yes)
- Export each face at exactly 96x96 (A and B doubled, C tripled, nearest neighbour). `SpeakerFace.Fits` accepts 96 high or at least 256.
- Import: **Point filter**, no compression, no mipmaps. Today's faces are Bilinear; do not copy that setting.
- Keep every sprite name (`Swordsman_...`), so no talk file changes. The talk files are the user's.
- `Build Hero Faces` copies `../Swordsman_Game/Portraits_Original.png` into Assets and would bring the old faces back: change its source first. Then Refresh Talk Faces.
- Background behind him: 2f497b in the pictures. On today's darker blue his hair is harder to see; show the user both in the game.
- The stars of `proud` have places made for the old framing: check them again.
- Keep the old sheets outside Assets, so one step brings them back.

## Done when
Every line of his shows a new face, edges are sharp at 1280x720, 1920x1080 and 2560x1440, and one talk each in light and in `@dark` was played.

## Open
- Elda, Bertram, the innkeeper, Bram and Tilly keep the old style until they get their own card. Beside him they will look different.
- Not tested: anything in Unity; the evening look; two faces in one talk.
- In B and C he sometimes turns the other way, so his parting changes sides. Ask Flow to keep one side if the user minds.

## How it was made
Flow drew six sheets. Two were dropped (`Flow_5` has pixels of 3.5; `Flow_2` had a mixed grid and was deleted). `Flow_4` gives only C's unimpressed face. `guides.py` makes the guide, `cut.py` takes one colour per drawn pixel and gives it the nearest colour of his small figure, `preview.py` puts the faces into the real box on card 86's picture of setup B. All with `py -3.14 -B`.
