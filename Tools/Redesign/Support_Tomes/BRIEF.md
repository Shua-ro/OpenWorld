# Support tomes: a page that makes a skill tome stronger (card 83)

STATUS 2027-01-01: all picks are in, ready to build. Nothing built. All numbers are calculated from the files, not played.

## Decided by the user, 2027-01-01
- **What:** a support tome is attached to a skill tome and raises its damage. Later there are a few kinds, each with a price, like support gems in Path of Exile.
- **First version: only Heavy.** +40% damage, and the skill takes 30% longer to be ready.
- **Places:** one in every skill tome. Later a second, opened once per tome with a D Rank stone. It comes together with the next kinds. NOT in this build, and nothing on screen speaks of it.
- **Where from:** Old Gulper and the Necromancer, 10% on every win. Elda sells it for 8 silver (800 bronze).
- **Screen A, "drop it on the tome":** `A_On_The_Tome.png`. No new window.
- **Picture:** a loose page with a purple seal, `Shape_1.png` (number 1 in `Shapes.png`). Not a full book: that was turned down.
- Taking it out is free and nothing is lost.

## Decided here, not asked (the user may change them)
- Elda doesn't buy it back, as with skill tomes.
- The same kind never twice in one skill tome. Later bonuses are added together, not multiplied.
- Steady +15%, Giant Slayer +35% on bosses and Blood Price +50% for 6% life were shown as ideas and NOT picked. Don't build them.

## The numbers
| Skill | Damage | With Heavy | Ready after | With Heavy |
|---|---|---|---|---|
| Charged Slash, at once | 1.3x | 1.82x | 6 s | 7.8 s |
| Charged Slash, full | 4x | 5.6x | 6 s | 7.8 s |
| Crescent Wave | 1.8x | 2.52x | 5 s | 6.5 s |
| Whirlwind, each of 4 hits | 0.8x | 1.12x | 8 s | 10.4 s |

Used all the time that is only about 8% more skill damage (1.4 / 1.3). The gain is the single big hit.
From bosses: half of players have one after 7 wins, 90% after 22. One Heavy serves one skill; three skills need three.

## Together with card 82 (nights)
No clash: nights never touch bosses, and Heavy drops only from bosses. Both cards change `LootTests`, `Loot_Proposal.md`, `ARCHITECTURE.md` and the Temper checklist, so build them one after the other, not at the same time. If Heavy is ever given to outdoor enemies, card 82 doubles it at night as a "material": decide that then.

---
# BUILD BRIEF for Sonnet
Before starting: Unity free, and the memory note `unity-automation.md` read.

## 1. The kinds: new `Scripts/Items/Support.cs`
- A small class with `item` ("SupportHeavy", in save files, never rename), `label` ("Heavy"), `damage` (0.40f), `wait` (0.30f). `Support.All` holds the one Heavy. A later kind is one more row.
- `Support.Of(Item)` by item name, null for anything else.
- For a skill tome's item: `PowerOf(item)` = 1 + the sum of `damage`, `WaitOf(item)` = 1 + the sum of `wait`. Nothing in it = 1.
- `Places = 1`. `CanTake(tomeItem, supportItem)`: a skill tome, a free place, not the same kind in it.

## 2. The item holds it: `Item.cs`, `SaveFiles.cs`, `ItemLookup.cs`
- `Item`: a hidden serialized `List<string> supports` (names), a read-only `Supports`, and `WithSupports(names)`, which makes a copy like `WithElement`. Never change an item in place: the tome from `FindItem` is the shared one on the prefab.
- `SaveData.Roll`: add `List<string> supports`, filled in `Of`. Older files lack it: null = empty. The version stays 2.
- `ItemLookup.Make`: today everything that isn't gear comes back as the shared item. A tome whose roll has supports must come back as `WithSupports(...)`. Saves, and tomes lying on the ground (`Zones`), both go through here. A name the game doesn't know stays in the list and does nothing.

## 3. The fight: `SkillCaster.cs`, `Tome.cs`, the three tomes
- The numbers belong to the COPY he uses, not to the skill: he may own two Whirlwinds, one with Heavy. So `Press(Item item, GameKey key)` instead of the name, also in the `early` buffer. Callers: the hotbar loop in `SkillCaster.Update`, and `PlayerMovement` line 374, which needs the item in the Basic attack spot (give `BasicAttack` a property for it).
- `Tome` gets `Power` and `Wait`, set by the caster right before `tome.Press()`. Each tome multiplies its own damage by `Power`: `Cut`, `Wave`, and `Tick` of Whirlwind. In `Wave` copy it into a local first: the cut lands later.
- `Used`: ready after `cooldown * Wait`. Remember that length per tome, because `CooldownShare` divides by it; with the plain cooldown the shade would stand still at full for the first seconds.
- The cooldown stays shared by all copies of a skill, as today.

## 4. Putting it in and taking it out
- **In:** at the top of `ItemSlots.ClickWithHand`, before the `Takes` check (the bar takes only tomes): if the hand holds a support and a skill tome lies here, put ONE in and take one from the hand (it stacks). If the tome can't take it, return false and move nothing. One place, so click and drag both work in the bag and on the bar.
- `InventoryManager.OnSlotClicked` ignores that false today: play `Sound.Refused`. `BasicAttack.Clicked` refuses everything that isn't a tome before it gets there: let a support through when a tome lies in the spot.
- **Out:** right click on a tome that holds one, while the bag is open and the hand is empty. It goes to the bag. Bag full: `Sound.Refused`, nothing moves. `SlotDrag` already sits on exactly these slots: add `IPointerClickHandler` for the right button there. Not on worn gear, not in the trade window.
- Sounds: `Sound.Page` in and out.
- Ctrl + click on a support in the bag does nothing but refuse, as for stones.

## 5. What he sees (`A_On_The_Tome.png`)
- **Gold frame** on every skill tome that can take what is in his hand: bag, bar and Basic attack spot. `SlotGridView` knows the hand: listen to `Hand.Changed`.
- **Ribbon:** a small purple ribbon at the top right of a tome that holds one, in the same three places and in the bag of the trade window. Build it like `ShowSign`. Bottom right is taken by the seconds, top left by the key. Colours and shape: `ribbon` in `mock.py` (7 x 11). It must still be readable on the small bar.
- **Tooltip** (`ItemTooltip`):
  - The page: "Heavy Support Tome" / "Goes into a skill tome" / "+40% damage" green / "The skill takes 30% longer" red / "Drop it on a skill tome".
  - A tome with Heavy: its words with the NEW numbers in green, "Ready again after 7.8 s" in red, "Holds: Heavy  +40% damage", "Right click: take Heavy out". So `words` needs the power: make it a method, numbers as "0.##". The line about the bar stays only on a tome without one, or the box gets too tall.
  - With the page in hand over a tome that can take it: "Put Heavy into Charged Slash", damage "4x > 5.6x", ready "6 s > 7.8 s", "Click to put it in". Over a full one: "Already holds Heavy" in red. Today the tooltip is off while he holds anything: allow only this case, and fill again when the hand changes.

## 6. The item and where it comes from
- Art: copy `Shape_1.png` to `Art/Items/Tomes/SupportHeavy.png`, same import settings as `TomeWhirlwind.png`.
- Prefab: copy `TomeWhirlwind.prefab` to `SupportHeavy.prefab` in the same folder, through Unity. Item Name `SupportHeavy`, Display Name `Heavy Support Tome`, type `Goes into a skill tome`, **Is Tome off** (or it could lie on the bar).
- Drops: one row, `SupportHeavy`, 10%, count 1, in the loot of `GiantSlime.asset` and `necromancer.asset`, through Unity. Also the Necromancer's defaults in `NecromancerBuilder` line 105.
- `Trade.Elda`: `new("SupportHeavy", 0, 800)` after `TomeWhirlwind`. Her affinity makes it cheaper by itself (720, 640).

## 7. Also
- `ContentCheck`: every `Support.All` has an item of that name, and it isn't a tome.
- Tests: `TradeTests` (7 wares, the new price). New `SupportTests`: the table above; putting in makes a new item and leaves the shared one empty; a stack of 2 loses one; a full tome refuses and nothing moves; the tome keeps Heavy through `Roll.Of` and `Make`; a roll without the field gives an empty tome. `LootTests` must still pass with the new rows.
- `ARCHITECTURE.md`, "How to add": one line for a support tome. `Loot_Proposal.md`: one line in the drop table. `Skills_Draft.md`: a short part "Support tomes".
- `.claude/skills/temper/CHECKLIST.md`: a short "Support tomes (card 83)" part with what was not tried.

## Done when
1. Check Content has no errors and all edit-mode tests pass.
2. Seen in Unity with a test save, never the real saves: Heavy goes in by click and by drag, in the bag, on the bar and in the Basic attack spot; it comes out by right click; a full bag refuses.
3. Each of the three skills really hits 1.4 times as hard (same enemy, no crit) and the seconds on the bar count from the longer time.
4. Save and load: Heavy is still in the tome, in all three places. The same for a tome dropped on the ground.
5. Two copies of one skill, one with Heavy: each does its own damage.
6. Elda's window shows it with its price, and buying works.
7. Pictures of the bag and the bar next to `A_On_The_Tome.png`, for the user.
8. Card 83 says what was not tested. Commit: one short line, no co-author, no push.

## Watch when played
Whether Heavy feels worth it on Whirlwind (10.4 s is long), and whether 8 silver is too much or too little. The strength is in `Support.cs`, the price in `Trade.cs`.
