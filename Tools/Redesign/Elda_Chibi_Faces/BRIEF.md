# Elda's small faces: build brief

**Approved by the user 2026-12-27**, with one fix: the mouth of "upset", redrawn the same day (`Upset_Old_New.png`). In the game since 2026-12-27 (`Scripts/Dialogue/SmallFaces.cs`, Tools > OpenWorld > Build Elda Small Faces). Where a story scene turns her, `hidden_back` leaves her turned as she is.
Goal: while a portrait shows, the small Elda standing in the world wears the matching face.

## File
`Elda_Faces.png`, 432x288, transparent, cells of 48x48. Made by `faces.py` from the game's `Elda.png`: only face pixels change, in her own colours; outline, hair, hat, clothes and feet are identical, so she does not jump. All faces: `Faces_Preview.png`.

The sheet is 3x3 blocks of 144x96 (left to right, top to bottom):

| | | |
|---|---|---|
| smile | happy | cold |
| shocked | sad | shy |
| upset | shadow | tears |

Each block is laid out like the first two rows of `Elda.png`: upper row front, lower row side; columns 0 idle, 1 breathe (she sits 1 pixel lower), 2 blink. So it fits `NpcSprite.front` and `.side`.
**Blink:** `happy`, `shadow` and `tears` have no blink; their column 2 is the same picture as column 0.

## Import, same as `Elda.png`
Sprite, Multiple, 48 PPU, Point, no mipmaps, no compression, alpha is transparency. **Feet line:** pivot custom (0.5, 22/48 = 0.4583), as in `EldaArtBuilder.cs`.
Suggested names: `Elda_<face>_front_0` to `_2`, `Elda_<face>_side_0` to `_2`. Unity counts y from below: block row r, front: y = (2 - r) * 96 + 48; side: y = (2 - r) * 96.

## Walking with her eyes in shadow
`Elda_Walk_Shadow.png`, 864x384: same size, cells (9x4 of 96x96, rows down, left, right, up), slicing, pivot (0.5, 20/96) and import as `Elda_Walk.png`. Every front and side picture has the approved `shadow` face, standing cells too; the back row is identical. No blink. Made by `walk_shadow.py`, picture: `Walk_Shadow_Preview.png`.
For part 11 (user: her eyes stay behind the shadow "all the way to end" after the tears): in `AfterBossScene`, `steps` are cells 3 to 8 of the top row; use the same cells of this sheet for her walk after the tears. When she stops, `shadow` stays on; it must not go back to normal between lines or while she walks off.
Part 11 does not use `Elda_Walk_Sword.png`, so there is no shadow version of it.

## Portrait to small face
| Portrait | Small face |
|---|---|
| polite_smile, teasing | smile |
| sweet_smile | happy |
| cold, unimpressed, commanding, determined | cold |
| stunned | shocked |
| sad, anxious | sad |
| embarrassed | shy |
| upset | upset |
| hidden_turned, hidden_shadow | shadow |
| hidden_tears | tears |
| hidden_back | shadow, whenever her front or side is visible. The portrait never turns her round; if the scene already shows her from behind, the normal back view stays |
| no portrait, or the talk is over | normal, `Elda.png` |

Not shown to the user, only my suggestion for the older portraits in `Elda_Portraits.png`: shop_smile and reluctant_smile = smile; scared and shocked = shocked; furious, suspicious and doubtful = cold; worried = sad.

## Rules
- `Elda_Faces.png` is only for standing. Walking has its own sheet, only for `shadow` (above). Sword, door, slam, sit, reach, raise and every other action picture keeps its own face, `Elda_Smile.png` too.
- Seen from behind there is no face to change.
- At real size sad and shy look close to normal, and tears close to shadow. The user was told.
