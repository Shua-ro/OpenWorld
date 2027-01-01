# Elda's close-up portraits in the talks (card 93): build brief

User, 2027-01-01: "create one for elda, ask the story director for her personality too be accurate"; then "we will use close up for dialogues but the old design like in the shop should stay". **All 15 faces are drawn and approved (user, 2027-01-01: "Yes, all right"): build them.** Read the memory note `unity-automation` first. One Unity user at a time. Commit, no push.

## The pictures
- `final/Elda_Close_Faces.png`: 384x384, 4 by 4 cells of 96x96, no gaps, the last cell is empty. One by one in `faces/`.
- 48x48 drawn pixels per face, each 2x2 in the file, like the hero's. Checked: no uneven block, no half-clear pixel.
- How they look in the talk box: `In_The_Box.png`.

| Row | 1 | 2 | 3 | 4 |
|---|---|---|---|---|
| 1 (top) | polite_smile | unimpressed | commanding | determined |
| 2 | sad | cold | anxious | sweet_smile |
| 3 | hidden_shadow | hidden_tears | hidden_back | armour_quiet |
| 4 | armour_dry | armour_smile | armour_glare | (empty) |

## Only in the talk boxes
Her picture in the shop window and on the Bonds page stays as it is, in both portrait settings. They point straight at old sprites (`Scenes/UI.unity`: `Elda_polite_smile`; `Resources/Affinity/Elda.asset`: `Elda_shop_smile`), not at `TalkFaces`. But their builders take them from `EldaArtBuilder.AllFaces()` (`TradeWindowBuilder.cs:66`, `BondsTabBuilder.cs:74`), so **`AllFaces` must keep giving the OLD pictures**, or the next rebuild puts a close-up in the shop. Put the close-ups in a NEW file, keep every old picture with its names and .meta, do not touch `UI.unity`.

## Steps (all in `Assets/_Project/Editor/EldaArtBuilder.cs`)
1. **Constants**, beside the hero's `CloseSource`: source `Tools/Redesign/Elda_Portraits/final/Elda_Close_Faces.png`, target `Art + "Elda_Close_Faces.png"`, and the 15 names in the order of the table.
2. **Cut it** in a new menu item Tools > OpenWorld > Build Elda Close Faces: `File.Copy`, then `Slice` exactly as `BuildHeroFaces` does for `ClosePath`: `"Elda_" + name`, `new Rect(i % 4 * 96, (3 - i / 4) * 96, 96, 96)`, centre, no `smooth` (that gives Point filter). Then `RefreshTalkFaces()`. Do not run Build Elda Art for this.
3. **Leave `AllFaces` as it is** and do not add the new file to it (equal names also make its `ToDictionary` throw).
4. **Only in `RefreshTalkFaces`:** load the 15 close-ups. In `faces`, a close-up takes the place of the old sprite of the same name; her other names (`shop_smile`, `teasing`, `upset`, `hidden_turned` ...) keep their old picture. In `classic`, add the 15 old sprites that were replaced. Then New / Classic in Settings works for her with no other code: `Talks.FaceOf` already does it. If the new file is not there yet, change nothing. Correct the summary above the method.
5. Nothing else: no talk file, no `SpeakerFace`, no `SmallFaces` (it goes by name). Blue behind her with New and the old ground with Classic is already there.

## Done when
- `Talks/Faces/Elda.asset`: as many `faces` as before, 15 of them from the new file; `classic` has 15.
- Check Talks is clean and the edit-mode tests pass.
- New: one talk in the shop, one in armour (Rank Unconfirmed), part 11 (the three hidden faces), one in `@dark`. Classic: the same shop talk shows the old faces. Switching works in the open game.
- The glare of `@listener armour_glare` still changes in one frame.
- The shop window and the Bonds page look as before, in New and in Classic. `AllFaces()["Elda_polite_smile"]` is still the old picture (a small edit-mode test).
- Sharp at 1280x720, 1920x1080 and 2560x1440.

## Open
- Not tested: anything in Unity, the evening look.
- Seven faces look a little to the right and the others to the front, so her head moves between lines. The hero does the same.

## The 15 faces the talks use (Story Director, 2027-01-01)
She is calm and polite and controls her face: feelings show in lids, brows and mouth corners. Head upright, chin level or slightly raised, eyes on the person. She hides fear, guilt, relief and care.
**Wrong for her:** shouting, gritted teeth, big grin, wink, pout, heavy blush, sparkly eyes, sobbing, cute or slumped poses.

| Name after `Elda_` | Lines | Look | What shows |
|---|---|---|---|
| unimpressed | 24 | hat | lids half down with a flat line, brows low and level, short straight mouth, head straight |
| polite_smile | 17 | hat | small closed smile, eyes open and watching; the smile never reaches the eyes |
| armour_quiet | 12 | armour | neutral: open eyes, level brows, small closed mouth |
| armour_dry | 11 | armour | amused, hides it: ONE brow up, one mouth corner up very slightly, lids a bit lower |
| determined | 8 | hat | eyes open and fixed forward, brows slightly down to the middle, firm mouth, chin slightly down |
| sad | 7 | hat | guilt: eyes lowered to the side, inner brows slightly up, head a little down, no tears |
| commanding | 6 | hat | chin raised, looks down at you, level brows, mouth slightly open |
| hidden_back | 3 | hat | turned away, three quarters from behind, no eyes |
| armour_smile | 3 | armour | neat closed smile, eyes may close in a calm arc |
| cold | 2 | hat | narrow eyes without a highlight, flat brows, thin mouth, shadow on the upper face |
| sweet_smile | 1 | hat | a lie: wider closed smile, eyes closed in curves, head slightly tilted |
| hidden_tears | 1 | hat | eyes hidden by brim or hair, one tear line, steady mouth |
| hidden_shadow | 1 | hat | eyes lost in the brim's shadow, flat mouth |
| armour_glare | 1 | armour | the smile stays, dark shadow over the upper face, sharp slit eyes with a hard glint; comic |
| anxious | 1 | hat | wide eyes with small irises, brows up and together, lips slightly parted |

Hat = black hat and teal jacket. Armour = ponytail with teal bow, steel collar.

**Each needs its own mark at 48x48:** unimpressed = flat half-lids, symmetrical; armour_dry = one side up; armour_quiet = neutral, round eyes; cold = dark narrow eyes and shadow; commanding = raised chin and open mouth.

## How it was made
Google Flow, Nano Banana 3, nothing bought. Six sheets in `source/`, read from the screen at 1344x756, where 7 screen pixels are one drawn pixel. `cut.py` takes one colour per drawn pixel out of one fixed set of 44 (`colours.json`); nothing was repainted by hand. `SHEETS` in it says which sheet each face comes from. `commanding`, `armour_dry` and `hidden_tears` were drawn twice. `preview.py all` makes the two pictures, `guides.py` the references. All with `py -3.14 -B`. First prompt:

```
Make one image, 16:9, exactly in the format of the second attached picture: pixel art close-up portraits, four of them in a 2x2 grid on plain flat green (#00ff00), the same size, the same tight framing and the same large square pixels (each portrait is about 50 drawn pixels wide), few flat colours, no blur, no text, no frames. Instead of the young man, all four show the woman of the first attached picture, and she must look exactly like her: adult woman of about 26, long wavy pink hair parted over the forehead, teal eyes, pale skin, slim face, black brimmed hat worn tilted with a teal ribbon and bow, white high collar with black cravat, dark teal jacket. Framing: her face fills the portrait, the crown of the hat is cut off by the straight top edge, the brim and part of the teal bow are visible, hair falls down both sides, only the collar shows below. She is a calm, polite, controlled noblewoman; feelings show only in small changes of eyelids, eyebrows and mouth corners. No blush, no open grin, no sparkles. Top left, polite smile: small closed smile, eyes open and watching, relaxed level eyebrows, the smile does not reach the eyes, head turned slightly to the right. Top right, unimpressed: eyelids half down with a flat upper line, low level eyebrows, mouth a short straight line, head straight. Bottom left, sad: head tipped a little down, eyes lowered and looking to the side, inner eyebrows slightly raised, small closed mouth, no tears. Bottom right, commanding: chin raised, head tilted back, looking down at the viewer, eyes open and direct, level eyebrows, mouth slightly open as if speaking an order.
```
