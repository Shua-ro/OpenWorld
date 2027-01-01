# Loot names as a list (card 101): build brief

Design chosen 2027-01-01: **C, loot filter colours**. Pictures: `C.png` (the look), `Colours.png` (every plate), `Board.png` (all options). A, B and Now are not built. `mockup.py` draws them.

The user's words: "when loot is like together or close together, the text box of their name should be organized like list, just like a path of exile filter ofc when those textbox are left clicked then player picks them up. Also if for example there is 3 F grade stones then 3x shows".

Chosen by the user: C; one click on a "3x" line takes all three; in WASD a click on a name out of reach makes him walk there; in WASD, with an enemy close, the click is the sword.
Worked out here, not asked: the numbers below, the colours the board did not show (see `Colours.png`), F taking the whole line.

Nothing changes in: drop odds, where loot lands, picking up by walking over it, plain gear waiting for F, saves.

## 1. Piles

New file `Assets/_Project/Scripts/UI/LootNames.cs`: builds the piles, draws the plates, answers "which line is under the pointer". It replaces the "names" half of `UI/GroundLook.cs` (`PlaceLabels`, `Write`, the plate, frame, key and words). `GroundLook` keeps the shadow, the light rays and `Reveal`, and still knows `below`. The sprites and `Words` move along.

- Only items that have landed and are not taken count. 1 game pixel = 1/32 tile.
- **Own place** of a name: as today, its middle at `Home.y - below`, 13 px high.
- Two items are in one pile when their names at their own places, each grown by 2 px on every side, overlap. This chains, but a pile never gets wider than 5 tiles or higher than 4 (measured between the items' `Home`): a link that would do that is skipped, the nearest links go first.
- Use all landed items for this, also those whose name is not shown, so walking never reshuffles a pile.
- Build the piles again at once when an item lands or appears, and 0.6 s after the last one was taken. In between the list keeps its place and only closes the gap, so the next line can be clicked calmly.

## 2. Lines

- Same line: same `itemName`, both `Common`, no `Title`, same `Element`. Magic, Rare and Unique always have a line of their own. Number = the sum of their `count`.
- Words: `3x F Rank Mana Stone`; for one only the name. This form is used everywhere on the ground, also for a stack lying alone (today "x3" at the end).
- Order: from top to bottom as in the table in part 3, then by name.
- Shown: the coloured ones that show from any distance today (rarity above Common, stones D and better) still do. Other lines show when the hero is within 5.5 tiles of any item of the pile, and go away at 6.
- At most 10 lines. More: the tenth is a plain plate `+4 more`, which can't be clicked.
- No names while the game is paused or he is dying, as today.

## 3. Look

Plate 13 px high, own width (words + 5 px each side, rounded up to even), 1 px edge, lines 14 px apart (1 px between), all centred on the same x. Font, size and sorting orders as today (203 plate, 204 edge and key, 205 words).

| Order | What | Plate | Words | Edge |
|---|---|---|---|---|
| 1 | Unique | 196 72 36 | 255 240 226 | 255 214 190 |
| 2 | Stone S | 236 226 196 | 52 40 30 | 255 255 255 |
| 3 | Stone A | 150 40 62 | 255 228 228 | 244 128 140 |
| 4 | Stone B | 104 56 150 | 240 226 255 | 190 138 240 |
| 5 | Stone C | 38 78 156 | 222 234 255 | 120 170 255 |
| 6 | Rare | 126 92 20 | 255 236 168 | 255 214 84 |
| 7 | Stone D | 36 104 62 | 218 250 220 | 122 214 134 |
| 8 | Magic | 36 50 92 | 176 206 255 | 120 170 255 |
| 9 | Skill tome (`isTome`) | 92 66 42 | 250 232 206 | 206 164 112 |
| 10 | Stone E | 52 92 84 | 214 246 234 | 128 206 184 |
| 11 | Stone F | 44 58 66 | 206 224 230 | 104 132 144 |
| 12 | `SlimeCore`, `SwallowedIron` | 66 50 84 | 232 216 246 | 150 118 184 |
| 13 | Everything else | 28 30 38 | 226 222 214 | none |

Plate alpha 245, for row 13 it is 235. Put this table in one place, `UI/RarityLook.cs`, as `RarityLook.Plate(Item)` returning order, plate, words and edge. Leave its other colours alone. A name lying alone uses the same colours.

**Under the pointer** (only when a click would work, see part 5):
- the plate gets 34 brighter in each of r, g, b (at most 255), the edge 245 236 226, also on row 13;
- every item of that line on the ground gets a 1 px light edge (245 236 226): four copies of its picture, one pixel left, right, up and down, behind it, with the `OpenWorld/Silhouette` shader. `Player/LevelUpEffect.cs` does the same for the hero. They follow the item's bobbing and its animation frame.

**F:** the line that holds `PlayerInteractor.KeyTarget` shows the key in front of its words, as today (same size and colours). The line does not move for it. Only a name lying alone still jumps above the item.

## 4. Place

- One item: its own place, as today.
- A pile: x = the middle between its leftmost and rightmost item; the first line sits at the lowest own place in the pile (the smallest `Home.y - below`), the others under it. So the list never covers its own items.
- If the last line would be lower than 1.1 tiles above the bottom of the camera picture, the whole list goes above the pile: last line 1 tile above the highest item. It goes back under only when there is 1 tile more room than needed, or it would flicker.
- Left and right: push it in so that it stays 4 px inside the picture.
- Two lists, or a list and a single name, that overlap: the one whose best line is lower in the table moves down (up, if it is above its pile) until it is free. Same rank: the one further from the hero moves. Nothing is hidden any more.
- All on whole pixels, as `Write` does now.

## 5. Clicking

**Which line.** `Clickables.At(point)` first asks `LootNames`: on a line it returns the item of that line nearest to the hero. So a name always wins over what is behind it. After that as today; the 0.55 tile circle round the item stays, and a click on the picture counts as a click on its line. `ItemPickup.IsUnder` no longer needs the label.

**Mouse mode.** Left click walks to that item, as now.

**WASD mode.** A new click on a name:
- `MouseWalk.Way` today returns zero outside Mouse mode. New: in WASD it also listens for `GameInput.ClickPressed` on the world (not `PointerOnUI`, not `GamePause.JustEnded`), and only when `LootNames.TakesClick`. Then it does `Click`, with `held` false. Following the pointer, the ring on the ground, `running` and clicks on anything else stay off in WASD.
- Any walking key that is down ends it at once (`Stop`), and that frame gives no mouse direction. A strike and a dash end it as they do in Mouse mode (`Struck`, `Dashed`).
- The click must not strike too: in `PlayerMovement`, `strikes` also needs `!LootNames.TakesClick`, in the same place as `Waypoint.TakesClick` and only if `AttackIsClick`.
- `Waypoint` (the click on an altar in WASD) also asks `!LootNames.TakesClick`.

**`LootNames.TakesClick`**: the pointer is on a clickable line, and
- in Mouse mode: always;
- in WASD: no living enemy within 5 tiles of the hero. Use `Physics2D.OverlapCircleAll` and `PlayerSkills.EnemyBody`, with `IsDead` false. Look only when the pointer is on a line.
- never in a story scene, a talk, pause, death or journey (`MouseWalk.Taken`, `StoryScene.HandsOff`).

Work it out once per frame and keep the answer for the whole frame. Otherwise an item in reach is taken first, its line is gone, and the same click strikes as well.

**Taking the whole line.** At the click `MouseWalk` remembers all items of the line. This matters: walking up to the first stone picks it up by itself, and today that ends the walk, so the other two would stay.
- When the target is in reach, or was just taken, take all the others of that line: new `PlayerInteractor.TakeLine(list)`. It uses `PickUp` for each.
- Skip those that are gone and those with a wall between them and the hero (make `ItemDropper.IsBlocked` internal and use it).
- Bag full or too many potions: stop at the first refusal, one message and one sound only. What is left stays, and the line shows the new number. If walking up already gave that message, don't give it again (`picksItself` in `Reached` does this today).
- One pickup sound for the whole line.

**F** on a line takes the `KeyTarget` and every other item of its line that he reaches (`PlayerInteractor.Reaches`).

## 6. Files

New: `UI/LootNames.cs` (starts with a `<summary>` line). Changed: `UI/GroundLook.cs`, `UI/RarityLook.cs`, `Items/ItemPickup.cs`, `Items/ItemDropper.cs` (only `internal`), `World/IClickable.cs`, `World/Waypoint.cs`, `Player/MouseWalk.cs`, `Player/PlayerMovement.cs`, `Player/PlayerInteractor.cs`. No scene, no prefab. Static fields need a `ResetOnPlay`, as in `GroundLook`.
Make no new objects each frame: keep the plates and use them again, and write a text only when it changes.
Then: `ARCHITECTURE.md` (the `GroundLook` line under "On the ground", the `PlayerInteractor` row), and `Tools/Where/guide.txt` if it names `GroundLook`.

## 7. Check

Tests without Play (`Editor/Tests/LootNamesTests.cs`), so keep grouping apart from drawing, as plain functions:
- three F stones close together: one line, `3x F Rank Mana Stone`; a stack of 2 and a single: `3x`
- two Magic caps: two lines; two plain caps: one line `2x`
- two items 6 tiles apart: two piles; a long chain: no pile wider than 5 tiles
- order of a mixed pile as in the table

Once in Play, on a test save, never a real one:
1. Use Give Item or `ItemDropper.Scatter` to drop the pile from `C.png`. Compare with the picture.
2. Mouse mode: click `3x`: he walks there and all three are in the bag.
3. WASD: the same from 5 tiles away; then again and press a walking key halfway: he stops. No strike in either.
4. WASD with a slime near: a click on a name strikes, and the name does not light up.
5. Bag with one free slot and two different lines: one message, the rest stays.
6. A pile at the bottom edge of the picture: the list is above it.

For the Temper checklist: a big pile after many kills, the boss's loot (Old Gulper, Necromancer), items thrown out of the bag, loot on both sides of a wall, a list partly behind the hotbar, a left button bound to something else in WASD (then a click on a name does both), night, other window sizes.
