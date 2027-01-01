# The hero's portraits in real pixel art (card 89): build brief

**Replaced by card 90 (2027-01-01): the user picked the close-ups (style B), not C. Built.** The faces in the game are `final_B/`, shown in talk boxes under Settings > Portraits: New; `proud` and `scared` were redrawn on the way. The New game card and the shops keep the classic art. Everything below is about style C, which is not in the game.

**Style C, like his small figure: picked by the user on 2027-01-01.** All 16 faces the talks use are drawn. **The user said yes to all of them on 2027-01-01: build them.** Goal pictures: `C_All_16.png`, `C_In_The_Box.png`. Why: `RESEARCH.md`. Read the memory note `unity-automation` first. One commit per step, no push.

Styles A and B are kept in `Backup_Portraits/` (not in git; its README says how to switch).

## The pictures
- `final/Swordsman_Pixel_Faces.png`: 384x384, 4 by 4 cells of 96x96, no gaps. The same faces also lie there one by one.
- 32x32 drawn pixels per face, each 3x3 in the file, so 9 screen pixels at 1080p. Checked: no uneven block, no half-clear pixel.
- Colours: those of his small figure. `scared` also has three ice blues, `frozen_smile` one pale skin.
- The body stays in the same place from face to face; only the head and shoulders move.

| Row | 1 | 2 | 3 | 4 |
|---|---|---|---|---|
| 1 (top) | serious | deadpan | half_smile | resolute |
| 2 | puzzled | wonder | uneasy | sorrow |
| 3 | shocked | awkward | tired | stunned |
| 4 | confused | scared | proud | frozen_smile |

## Steps
1. **Import.** In `Editor/EldaArtBuilder.cs`, `BuildHeroFaces`: copy the sheet to `Art/Character/Portraits/Swordsman_Pixel_Faces.png` and cut it with `Slice`, names `Swordsman_<face>`, cells of 96, `smooth: false`. That gives Point filter and no mipmaps; the old faces use `smooth: true`, do not copy that. Unity counts rows from the bottom: the top row has y = 288.
2. **Use only the new sheet.** In `AllFaces` replace the old hero pictures (`HeroPath`, `Hero12`, the two `HeroOne`) with the new one. Two sprites of the same name would clash. Take the hero out of `BuildStoryFaces` too, or a rerun cuts the old sheet again. Keep the stars' part. Then Refresh Talk Faces.
3. **The main menu** (`Art/UI/Title/HeroClasses.asset`) also points at `Swordsman_Faces`. Point it at the new `serious`, look at the card at its real size, and show it to the user.
4. **Background behind him:** 2f497b in the pictures. Today's is darker and hides his hair. It is shared with the other people's faces, so show the user both.
5. **Stars of `proud`:** the places in `FaceStars.cs` were made for the old picture. He is smaller now; look that none lies on his face. They matter more than before: without them `proud` looks much like `half_smile`.
6. Leave the old pictures in Assets until the user has played it. Then ask before removing them.

`SpeakerFace` needs no change: it takes pictures 96 high. No talk file changes; they are the user's.

## Six old names have no new face
`awkward_laugh`, `soft_smile`, `afraid`, `disgust`, `focus`, `smile`. No line uses them. After step 2 they are gone, and Check Talks should report a line that asks for one. Check that it does. Draw one only when a line needs it.

## Done when
- Check Talks is clean, and every face was seen once in the real box.
- Pixels are even and sharp at 1280x720, 1920x1080 and 2560x1440.
- One talk by day, one in `@dark`, one with Elda opposite, and the change from face to face (fades in 0.2 s) were looked at.

## Open
- Elda, Bertram, the innkeeper, Bram and Tilly keep the old style, so he looks different beside them until they get their own card.
- Not tested: anything in Unity, the evening, two faces in one talk.

## How it was made
Google Flow, Nano Banana 3, nothing bought. The picked sheet (`source/Flow_3_Sprite_a.png`) was attached and Flow drew four new moods per picture, two tries each. `cut.py` takes one colour per drawn pixel and gives it the nearest colour of the small figure; nothing was repainted by hand. `FACES` in it says which try each face comes from. Flow_7 to Flow_9 were read from the screen at half size, so 7 screen pixels are one drawn pixel; Flow_3 and Flow_4 have 14. `preview.py` makes the two goal pictures. All with `py -3.14 -B`.
