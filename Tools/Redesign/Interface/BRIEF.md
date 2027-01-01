# Card 100: one interface style, brief for the build

**Picked by the user 2027-01-01:** box **C** (one frame, dark over the game, paper where you read), life bar **1**, armour icons **2**. Model for the build: Sonnet.

Targets: `Box_C.png` (play screen, shop, talk), `Life_Bar.png` (picture 1), `Armour_Icons.png` (row 2), `Bag_Window.png` (the bag, drawn with the finished sprites). `Bag_Window.png` was made after the pick: show the user the real bag window before the last commit.
Smudges and a cut-off sword in the pictures come from painting over old boxes. Ignore them.

Before starting: card 84's build must be finished and committed. It changes `CharacterStatsView.cs` and `ItemTooltip.cs`, and it has Unity. Read `git status` first. Read the memory note `unity-automation.md` before the first Unity step.

## The rule

One frame, 1 dot = 1 canvas unit (3 screen pixels at 1920x1080): near-black outline with the corner dots off, one line inside it, flat middle. No ornaments, no second frame, no cream edge.

| Sprite (`sprites/`) | Middle | Line | For |
|---|---|---|---|
| `Box_Dark` | 38,36,46 | 112,96,84 | everything over the game; window titles; names; the open tab |
| `Box_Dark_Deep` | 28,26,34 | 74,66,66 | a box inside a dark box |
| `Box_Paper` | 206,190,172 | 150,122,102 | windows, talk box |
| `Box_Sheet` | 220,206,190 | 150,122,102 | what is read inside a window; tooltips |
| `Box_Button` | 188,170,150 | 150,122,102 | buttons and closed tabs on paper |
| `Slot_Dark`, `Slot_Paper` | 52,47,52 / 134,115,91 | as their box | slots over the game / in windows |
| `Slot_Gold` | 52,47,52 | 228,174,81 | the chosen skill slot |
| `Bar_Back` | 30,22,28 | none | behind every bar |
| `Life_Fill`, `Boss_Fill`, `Exp_Fill` | 140,52,54 / same / 122,120,70 | top row lighter | 13, 6 and 3 high |
| `Cross` | 62,46,38 | none | close, 8x8 |

Outline everywhere: 24,20,26. Near-black text rims stay.

Text: on dark 245,236,226, quiet 168,154,144. On paper 62,46,38, quiet **104,82,70**, better **48,104,42**, worse **150,44,44**. Older, paler ones (150,128,110 / 112,90,78 / 122,104,88 / 70,140,60 / 170,60,60) are too weak on the new paper: replace them where they stand on paper.

## Step 1: sprites

1. Copy `sprites/*.png` to `Assets/_Project/Art/UI/Box/`. New folder, new names: the old LiteUI files stay until step 6.
2. `InventoryUIBuilder.cs`: `ArtScale` 0.5 to **1**. In `ImportArt`, import `Box/` with border 3 for `Box_*` and `Slot_*`, 2 for `Bar_Back`, 0 for the fills and `Cross`. Give `Load` the new folder for these names.
3. `WorldMapBuilder.cs:178` has its own 0.5: also 1.

Everything that is still a LiteUI frame after this would be drawn at half size, so do step 2 in the same go.

## Step 2: what becomes what (builders)

| Now | Where | New |
|---|---|---|
| `Panel` | bag window; trade `HerWindow`, `BagWindow` | `Box_Paper` |
| `Panel_2` | `EquipmentPanel`, trade `Deal`, Craft `Card`, Bonds `People`, Quests `Sheet` | `Box_Sheet` |
| `Tooltips_Panel` | `TooltipBox`, Stats `Breakdown`, skill tree `Tooltip` | `Box_Sheet` |
| `Tooltips_Panel` | `Status`, `Minimap`, boss `Frame` | `Box_Dark` |
| `Gold_Desc_Frame` | `LevelBadge` | `Box_Dark_Deep` |
| `Title_Panel_1` | bag, trade plates, skill tree, world map | `Box_Dark` |
| `Btn_Frame` | `Close` (4 places), `Undo`, skill tree `Reset` | `Box_Button` |
| `Tab_Btn_1` / `Tab_Btn_2` | bag tabs | `Box_Dark` / `Box_Button`, now Sliced |
| `Slot` | `Slot()`, trade `IconSlot`, `QuestLogScreen.slot` | `Slot_Paper`; hotbar, potions, portal button: `Slot_Dark` |
| `Talk/Box.png` | `Framed()`: `DialogueBox`, `Choices`, `NameEntry` | `Box_Paper` |
| `Talk/Box.png` | `Framed()`: `HeroFace`, `OtherFace` | `Box_Dark` |
| `Bar_Frame`, `HP_Bar`, `STM_Bar` | life, EXP, boss | `Bar_Back`, `Life_Fill`, `Exp_Fill`, `Boss_Fill` |

Give `Slot()` a `dark` argument, default false.

**Places** (x, y from the top left, like the builders):

- **Life:** `Status` 8,8 150x32. Inside it: `LevelBadge` 4,4 24x24 with the number in the small text size (16), no rim. `HPFrame` 32,4 114x15, `XPFrame` 32,22 114x5. Fill inside a bar: 1 in from each side. The life number stays on the bar with its rim.
- **Points hint** (`PointsHint`): one `Box_Dark` in place of `Box` + `Face`, 8,44, 18 high, `minWidth` 0, `padding` 12.
- **Map:** `Minimap` 92x92, 8 from the top and right edge. `View` 2,2 88x88 (same size as now). Ground colour 10,10,14.
- **Boss:** `Box` 242x35, 10 from the bottom. `Plate` 70,0 102x18 as `Box_Dark`. `Frame` 0,19 242x16. Behind the life `Bar_Back` 4,4 234x8; `Lag` and `Fill` 5,5 232x6; `Half` 120,5 2x6.
- **Bar slots** (hotbar, potions, portal): stay 8 from the edges. They are scaled by 2/3, so in `Small()` set `pixelsPerUnitMultiplier = HudSize` on the slot and its `highlight`: then the line is exactly 1 dot. The highlight becomes `Slot_Gold`, colour white (`HotbarManager` only changes its alpha). Keep the icon sizes as they are now: the pictures draw the potion a little larger.
- **Bag window:** title 154,-11 140x22, text centred. Close 422,8 18x18, cross 5,5 8x8. Tabs: x as now, y 27, 58x24, text centred over the whole tab. `InventoryTabs.inactiveText` 76,56,44. The gold number on a tab stays.
- **Trade:** plates 117 from the top, 100x22. Close 609,133 18x18.
- **Skill tree:** title 140x22, 8 from the top. `Points` and `Help`: `Box_Dark` in place of `Ink` + `Inset`; "points to spend" keeps its gold fill, inset 2. `Points` text is 62,46,38 on gold: on dark it must be cream. Check where `SkillTreeScreen` sets it.
- **World map:** title 250,8 140x22 (move `TitleText` along). Close 18x18, cross 8x8.
- **`Arrow_Icon`** is 8x8: draw it 8x8, also the talk arrows (now 10x10).
- **Talk:** `NameTab` is one `Box_Dark`, 18 high, without `Fill`. `DialogueSystem` sets its width per line: look there before changing its parts. `Line` in the face frames goes; the frame is enough.
- **Name entry:** field and keys keep their shapes; line colour 150,122,102.

`Img` and `Sliced` are shared: after the change, search for every old name in the table (`Assets/_Project --include=*.cs`) until none is left.

## Step 3: boxes drawn by scripts

Add one helper to `PixelUI.cs`: `public static Sprite Frame(bool dark)`, 7x7, border 3, drawn in code with the colours above, kept in a static field like `Heart`. Pixels per unit 100, or the border comes out wrong. Then use one sliced `Image` in place of an edge plus a plate:

| Script | Now | New |
|---|---|---|
| `DateBox` | own cream frame | dark frame; delete its `Panel()` |
| `TipBox` | grey edge + plate | dark frame; the cream key stays |
| `GainBox`, `SkipBox` (box and corner hint) | grey edge + plate | dark frame |
| `Subtitle` | see-through black | dark frame, not see-through; `OverBoss` stays 86 if it clears the new boss name by 4 or more |
| `QuestLogScreen` `List` | cream edge, 2 thick | dark frame; small tabs: open = dark, closed = 188,170,150 with dark text |
| `QuestLogScreen` `Follow`, Craft `Flat()` buttons | 2 thick edge | edge 1 thick in 24,20,26; gold stays gold |
| `BondsScreen` rows, portrait frame | flat edges | chosen row dark frame, others 188,170,150 with line 150,122,102 |
| `GameMenuBuilder` rows and load slots, `ControlsScreen` boxes | edge 62,60,75, plate 28,30,38 | edge 112,96,84, plate 38,36,46. The light blue edge of the chosen row stays |

Keep their sizes, texts, timing and sorting orders.

**Leave alone:** the blue system window (`ScreenBox`), the achievement card, the title screen and its class cards, `QuestBanner`, the quest list on the right (`QuestTracker`), a thought (no box), the plates of loot names (their colour says the rarity), craft circle, skill tree picture and nodes, map sheet.

## Step 4: armour icons

`icons/WornLeather*_2.png`, 32x32, 4 to 6 colours, made by `icons.py`. All three pass the "Item picture" row of `../Art_Rule/README.md`.

1. Overwrite the three files in `Art/Items/Armour/` without the `_2`. Keep the `.meta` files.
2. Each has one sprite with a 36x36 rect. In Unity set the rect to 0,0,32,32 and keep the sprite's name and id, so the prefabs keep their picture. Pixels per unit 48 to **32**, like the potion: one dot of the picture is one dot of the world.
3. Look at them on the ground: they become about 1.2 times as large as now. If a name or its light sits wrong, say so in the report and do not change the loot code.
4. `AmethystRing.png` has the same problem: 36x36 squeezed into 32. Cut 2 off every side (nothing is lost) and change the rect in `NecromancerBuilder.cs:85` to 32x32. Pixels per unit stay 56. Its picture does not change.

## Step 5: build and look

Run, in this order: Build Inventory UI, Build Dialogue UI, Build World Map, the game menu's builder. Build Inventory UI also builds trade, craft, bonds, quests, controls and boss bar. Compile without errors, run the Edit Mode tests.

Then real pictures at 1920x1080, next to the targets:

1. Dungeon with boss bar, a spoken line, a tip and the date box
2. Ashford by day: is the dark box calm there too?
3. Bag with a tooltip (better and worse lines), Stats with a breakdown, Craft, Bonds, Quests
4. Trade with Bertram, Forge tab, the question before selling
5. A talk with choices, a thought, the name entry
6. Skill tree, world map, pause menu, settings, keys, skip question

Check: every line exactly 1 dot and sharp; no text touches or leaves its box; numbers sit in the middle of their box; nothing of the old cream edge left; life bar area no brighter than about 50 of 255 on average in the dark dungeon (before: 134; measured in the mockup: 48).

The saves must not be touched by any of this.

## Step 6: finish

- Delete LiteUI frames that nothing uses any more, inside Unity, only after a search for their names and ids finds nothing.
- `Tools/Redesign/Dialogue_Polish/make_ui.py` must no longer write `Box.png`.
- `ARCHITECTURE.md`: one line where the UI is described: "One box: `Art/UI/Box`, `PixelUI.Frame`; dark over the game, paper in windows."
- Temper checklist: a part "One interface style (card 100)" with what was not seen; other window sizes (1280x720, 2560x1440) belong there.
- `Playtest_Cards.md` and the board: `Check`.
- Commits: one short plain line each, no co-author, only your own files, no push.

## Not tested in this design

Nothing was tried in Unity. Only the play screen, shop, talk and bag were drawn; Stats, Craft, Bonds, Quests, skill tree, map and menus follow the table. If one of them looks wrong with it, show the user a picture and ask.
