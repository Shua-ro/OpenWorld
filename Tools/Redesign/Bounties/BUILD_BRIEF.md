# Card 81: bounties and the ranks above C, brief for the build

State 2027-01-02: the system is FINAL, the board and the coloured posters are picked by the user. Not built. The rules in words are in `SYSTEM.md`; where this brief and `SYSTEM.md` differ, `SYSTEM.md` wins.

**Numbers, names and places below are proposals: the user has not seen them one by one.** They all go into one file, so they are easy to change.

## Before this can be built

1. **Card 105** (the Guild map) must be committed. This card adds to its code in `Assets/_Project/Scripts/Guild`. Names below are from its uncommitted state of 2027-01-02: check them first.
2. **Card 103** (registration) makes the Guild hall. The board hangs in it. Until the hall is there, the logic and the screen can be built and opened from a test menu.

## What exists and is used

| Need | Use |
|---|---|
| His rank, points, pay at the desk | `GuildGates` (`HisRank`, `CollectPay`), `GuildBook` in the save, `GuildRules` for numbers |
| Time until a new poster | `GuildGates.Now` and the way `opensAt` works |
| The screen | `GuildMapScreen` and `GuildMapBuilder` as the pattern: 640x360 canvas, `GamePause`, keys, mouse |
| Places to put the monster | the packs under `FarmPacks` in scene `WorldMap` (made in `ClearingBuilder`) |
| Special powers and their look | `Enemy.MakeElite`, `Elites.Twist` |
| Damage | `Enemy.TouchDamage`: touch, dash, spit, puddle and explosion all come from it |
| Quest list | `Quests`, `QuestTracker`, `QuestLogScreen` |

## New files

- `Scripts/Guild/BountyRules.cs`: every number, name and place of this card.
- `Scripts/Guild/Bounties.cs`: which posters hang, taking, slaying, paying. Like `GuildGates`, with its own `BountyBook` in the save beside `guild`.
- `Scripts/Guild/BountyMonster.cs`: on the monster, makes it the named one.
- `Scripts/Guild/BountyBoardScreen.cs` and `Editor/BountyBoardBuilder.cs`: the board's screen.
- `Scripts/World/BountyBoard.cs`: the board in the hall, `IClickable` like `Chest`.
- `Editor/Tests/BountyTests.cs`.

## The posters

- Three hang at a time. After one is paid, a new one comes 18 to 30 hours later in its place (as for gates). When the board first opens all three are there.
- Rank: half of his own, half one lower. At least one of the three is always one lower. Locked one: 25% each time a new poster comes, never two, gone after 3 days. It takes one of the three places, so at least two can always be taken.
- Two posters never have the same kind and colour or the same place.
- A poster keeps in the save: id, kind, colour, name, power, place, rank, when it is gone, and its state (hangs, taken, slain).
- At most one is taken. While one is taken, the others can be read, but their button is off: "You are on a hunt".
- Hang back: it hangs as before, the same monster. Its quest is gone. Not possible once slain.

### Made monsters (the endless ones)

Kind x colour x power. Five kinds, three colours, three powers: 45 different ones before names and places.

| Kind | Prefab | Names |
|---|---|---|
| Plain | `slime_farm` | Old Lump, Mudbelly, The Dumpling, Wobbling Will, Fat Agnes, Puddlejack |
| Dasher | `slime_dasher` | Quickfin, Skipstone, Dartwick, The Late Coach, Nettle, Hurry Meg |
| Spitter | `slime_spitter` | Gobbet, Rude Martin, Spitting Nell, Drizzle, The Fountain, Old Cough |
| Splitter | `slime_splitter` | Mother Split, Two-of-Him, The Twins, Halfway Hob, Double Dora, Seam |
| Sticky | `slime_sticky` | Tar Annie, Gluefoot, The Doormat, Slow Simon, Paste, Lowly Jack |

Colours are the prefabs with `_green` and `_red`, blue has no ending. The colour is its element, as for every slime. A name is not used again until the others of its kind were.

| Power | How | "Known for" |
|---|---|---|
| Fast | `Twist.Fast` | Very fast |
| Burst | `Twist.Burst` | Blows up |
| Shield | `Twist.Shield`, 10 hits instead of 5 | Thick shield |
| Calls others, on top of the one above, only on posters of D Rank and up | once, at half life: three ordinary ones of its kind and colour jump out around it. They drop nothing and give no EXP | the line stays that of its first power |

The pictures show a few other lines ("Splits in two", "Breaks shields"): examples only.

### Handmade monsters (once each)

None exist. Each needs its own look, fight and name, and that is a design of its own. The build makes the place for them: a list in `BountyRules`, empty for now, and the rule (each new poster: 10%, if one of a fitting rank is left and was not slain yet; slain ones are in the save). They pay double. **Tell the user the list is empty.**

## The monster

- It is there only while its poster is taken. It stands in the middle of its place among that pack's ordinary slimes, and is made when the zone is built, before `FarmPacks` starts.
- **The pack at that place is always on**, also when he arrives close to it. If he would arrive closer than 7 tiles, that place is not given to a poster (check the spawn points and the altar).
- 1.5 times as large as its kind. Body, shadow, hit area and elite look grow together. Check that it cannot get stuck between trees.
- Its name over its head, in the rank's colour, and a life bar that is always shown.
- It comes after him only when he is near, like the others, and goes back when he runs away.
- Life and touch damage by the poster's rank. They take the place of its kind's numbers. The elite's extra life and the night's extras do not come on top.

| Poster | Life | Touch | Money | Mana stones | Level for EXP | EXP |
|---|---|---|---|---|---|---|
| F | 2000 | 18 | 20 bronze | 3 F | 4 | 60 |
| E | 4000 | 25 | 40 bronze | 1 E | 6 | 150 |
| D | 8000 | 40 | 1 silver | 3 E | 9 | 400 |
| C | 16000 | 65 | 3 silver | 1 D | 12 | 1000 |
| B | 30000 | 100 | 8 silver | 2 D | 16 | 2500 |
| A | 55000 | 150 | 20 silver | 4 D | 20 | 6000 |

For comparison: an ordinary slime there has 100 life and touches for 15; the Necromancer has 18000 life, Old Gulper 15000. A gate pays 1 silver (E), 3 (D) and 8 (C), so a bounty pays about a third of a gate of its rank. A D stone sells for 2 silver. F is in the table only for safety: he is never offered F.

- Loot: what its kind drops, and the elite's stones on top (1 E, 5% D). Nothing else.
- A splitter's halves: a quarter of its life each, ordinary size, no name. The bounty counts as done when the large one is dead.
- He dies or leaves: full life again when he comes back.
- Slain: the poster's state changes at once and the game saves. A line on screen: "Mother Split is slain. Collect at the desk."
- His own town portal: a slain one does not come back, a living one is there.

## Places

All are in the zone Forest Road, today the only land outside with monsters. Each is one pack.

| "Last seen" | Pack |
|---|---|
| West Field | `Pack_FieldWest` |
| East Field | `Pack_FieldEast` |
| South Field | `Pack_FieldSouth` |
| The Glade | `Pack_Glade` |
| Old Camp | `Pack_Camp` |
| Road Bend | `Pack_Bend` |
| The Bridge | `Pack_Bridge` |
| Castle Road | `Pack_Road` |
| Side Path | `Pack_Branch` |
| North End | `Pack_Top` |

Look at each one in the game: the name must fit what he sees there. A new outdoor zone adds rows.

## The quest list

- Taking a poster adds one quest, hanging it back or being paid takes it away. Title: the monster's name. Two steps: "Hunt it down. Last seen: Old Camp" and "Collect at the Guild desk".
- No yellow arrow for the first step: he searches. The second points at the clerk.
- `Quests` today knows only files in `Resources/Quests`, read once. It needs a small way to add and remove one made in code. Money and stones stay 0 in it: the desk pays, not `QuestRewards`. A bounty does not go into the list of finished quests.
- Its flags carry the poster's id and are cleared once it is paid.

## Ranks

- `HisRank` also knows B and A: flags `Guild_RankB`, `Guild_RankA`.
- **Points by distance from his rank**, in place of the fixed list: own rank or above 2, one lower 1, lower 0. For D Rank that is exactly what card 105 has.
- **With every new card the points go back to 0**, and so do the bounties. Today `CollectPay` keeps the points at C: change that. Points above ten are lost.
- Up to C: ten points. From C up: ten points and three bounties. A bounty counts from a poster of his own rank or one lower, and only once he is C Rank. One slain before counts if it is collected after the new card.
- **C to B stops at nine points** until the flag `Awakened` is set. Nothing sets it yet: that is the story card, whose dungeon gives the tenth. So B cannot be reached now. Until then the map just shows 9 of 10; what he is told there comes with the story.
- B to A has no such stop. No way to S.
- Where it is shown: wherever card 105 shows the points, "Gates 7 of 10, bounties 2 of 3". For D Rank without the bounties.

## The desk

- The clerk pays gates and bounties together, with the box of card 105: "Mother Split slain: 40 bronze, 1 E Rank stone". From C Rank on also "1 bounty".
- Stones that do not fit in the bag: as `QuestRewards` does it.
- The money is given before the new rank is checked.

## The screen

Look: `1_Board_A_Large_Posters.png`; taken, slain and empty: `3_States.png`. All pieces are in `final/`, made by `export.py`. Sprites, Point, no compression, no mipmaps, 1 dot = 1 unit of the 640x360 canvas. Positions are left, top, from the top left.

| Piece | Size | Where |
|---|---|---|
| `Board` | 640x360 | 0, 0. The wall around it covers the hall |
| `Gap` | 168x234 | 54, 58; the next ones 182 further right. An empty place |
| `Poster_1` to `_3`, each also `_Chosen`, `_Locked` | 184x250 | 46, 50; 182 further right. They have 8 dots of room for edge and shadow. The chosen one 4 higher, with all that is on it |
| `Seal_F` to `_S` | 34x34 | 132, 24 on the paper |
| `Lock` | 20x24 | 74, 63 on the paper |
| `Stamp_Taken`, `Stamp_Slain` | 43x19 | 17, 43 on the paper |
| `monsters/Slime_<Kind>_<Colour>`, `_Locked` | as they are | centred, foot 112 down on the paper, a flat oval of (168, 142, 110) under it, 9 high |

Words, monogram 16 if not said otherwise, positions on the paper (168 wide):

| What | Where | Colour |
|---|---|---|
| WANTED, size 32 | middle 84, 20 | 50, 34, 30 |
| Name in capitals | middle 84, 135 | 136, 42, 38 |
| Known for, Last seen, Pays, Mana stones | left 12, lines at 159, 175, 191, 207 | 110, 84, 66 |
| their values | right at 156 | 50, 34, 30 |
| Collect at the desk (slain) | middle 84, 224 | 136, 42, 38 |
| C Rank only (locked) | dark box of card 100, 108x18 at 30, 216 | cream |

- Title box "GUILD BOUNTIES" 140x22 at 250, 5 and the closing cross at 614, 6. Buttons at 212, 330 (120 wide) and 338, 330 (90 wide), 20 high, boxes as in card 100.
- Button by state: "F  Take poster", "F  Hang back"; locked, slain or already on a hunt: grey, no gold edge.
- Keys: left and right choose, F does it, Escape closes. Mouse: a click chooses, the button does it. It opens with the middle poster chosen.
- Names have at most 16 letters, values at most 15, the mana stones at most 12.

## The board in the hall

A wooden board with three papers, about 64x48, on the back wall beside the desk. It is drawn together with the hall (card 103), in its light and wood. Near it: "F  Bounties". Before he is registered it does nothing.

## Order of work

1. `BountyRules`, `Bounties`, save, ranks, with tests. No scene needed.
2. The monster, tried in Forest Road.
3. The quest list and the desk.
4. The screen.
5. The board in the hall, once card 103 is there.

## To test

- Tests: number and ranks of posters over many days, never two alike, one taken at a time, hang back, slain survives saving and loading, pay only once, points and bounties for D, C and B, the stop at nine, back to 0 with a new card, no bounty counts at D Rank.
- In the game: each kind at 1.5 size, each power, a splitter, calling others at half life, dying and coming back, the town portal, night, all ten places, both control modes.
- Is an E poster a fair fight when he has just registered, and a D poster hard but possible? The life and touch numbers are worked out on paper only.
- Tests never touch the real saves.
- Afterwards: `ARCHITECTURE.md` (a line under "How to add": a bounty), `Tools/Where/guide.txt`, the Temper checklist, card 81 in `Playtest_Cards.md`.

## Not in this card

The awakening (story, lines, dungeon, power), new lines at each rank, S Rank, handmade monsters.
