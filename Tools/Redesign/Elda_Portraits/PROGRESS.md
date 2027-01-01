# Elda's close-up portraits (card 93): progress and what her faces show

**State 2027-01-01, 16:50: the first four are drawn** (`First_Four.png`, sheet `source/Flow_1_...`), with the user's second Google account in Flow (project "Jan 01 - 16:45"), because the first one's daily quota was used up. The user was asked whether to draw the other 11. Redraw `commanding`: firmer brows, smaller mouth. Her eyes need a little more teal (`colours.json`).

User: "create one for elda, ask the story director for her personality too be accurate". Design only: no Unity, no `Assets`.

## Next steps
1. Flow (user's Chrome), project "Jan 01 - 16:39". Both reference pictures are uploaded: `source/Guide_Elda_Face.png` (her face) and the hero's `Flow_6_Close_Chunky.png` (format and pixel size). Attach both, send the prompt below. `source/Guide_Elda_Armour.png` is there for the armour faces.
2. Measure the grid: 7 screen pixels per drawn pixel in a 1344x756 picture. Cut like `../Hero_Portraits/Backup_Portraits/cut.py` and `cut12.py`, but with her own colours, from `Art/Npc/Elda/Elda_Expressions.png`. No repainting by hand: ask Flow again.
3. Show the user the first four (polite_smile, unimpressed, sad, commanding) next to the hero, with a file in `Tools/Dashboard/choices/`. Wait for the answer.
4. Draw the other 11, show all 15, wait for the yes.
5. Game files: 96x96 each, every drawn pixel doubled, one sheet, names as below. Then the build brief.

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

## For the build brief
- **Close-ups are for the talk boxes only** (user, 2027-01-01: "we will use close up for dialogues but the old design like in the shop should stay"). Her picture in the shop window and on the Bonds page stays as it is, in both portrait settings. Both point straight at the old sprites (`Scenes/UI.unity`, `Resources/Affinity/Elda.asset`), not at `TalkFaces`: keep the old pictures, their names and their .meta, put the close-ups in a NEW file, never over an old one.
- The Classic/New switch of card 90 already works per person: `TalkFaces.faces` is the new set, `classic` the old one, same names. `RefreshTalkFaces` in `Editor/EldaArtBuilder.cs` fills `classic` only from the hero's pictures, so hers must be added there and in `AllFaces`.
- `Talks.FaceOf` only finds a name that is in the NEW set. Her 13 names that no line uses (`teasing`, `upset`, `shop_smile` ...) must stay in `faces` with their old picture, or they are lost in both settings.
- The armour faces are cut by `Editor/RankBuilder.cs`, one file each.

## Prompt for the first four (sent, failed on the quota)
```
Make one image, 16:9, exactly in the format of the second attached picture: pixel art close-up portraits, four of them in a 2x2 grid on plain flat green (#00ff00), the same size, the same tight framing and the same large square pixels (each portrait is about 50 drawn pixels wide), few flat colours, no blur, no text, no frames. Instead of the young man, all four show the woman of the first attached picture, and she must look exactly like her: adult woman of about 26, long wavy pink hair parted over the forehead, teal eyes, pale skin, slim face, black brimmed hat worn tilted with a teal ribbon and bow, white high collar with black cravat, dark teal jacket. Framing: her face fills the portrait, the crown of the hat is cut off by the straight top edge, the brim and part of the teal bow are visible, hair falls down both sides, only the collar shows below. She is a calm, polite, controlled noblewoman; feelings show only in small changes of eyelids, eyebrows and mouth corners. No blush, no open grin, no sparkles. Top left, polite smile: small closed smile, eyes open and watching, relaxed level eyebrows, the smile does not reach the eyes, head turned slightly to the right. Top right, unimpressed: eyelids half down with a flat upper line, low level eyebrows, mouth a short straight line, head straight. Bottom left, sad: head tipped a little down, eyes lowered and looking to the side, inner eyebrows slightly raised, small closed mouth, no tears. Bottom right, commanding: chin raised, head tilted back, looking down at the viewer, eyes open and direct, level eyebrows, mouth slightly open as if speaking an order.
```
