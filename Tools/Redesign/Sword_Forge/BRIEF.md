# Swords are bought, elements are forged on (card 92)

STATUS 2027-01-01: three picks answered, two open. Nothing built. The user: "make it that swords dont drop unless its pre made reward. it should be bought in blacksmith, so we need a way to put like element modifier on the weapons".
Picture: `B_Forge_Money.png` (made by `mock.py`).

## Decided by the user, 2027-01-01
- Element on a sword: "B: the smith does it for money only". No shards.
- What it does: "As today: nothing by itself, only its '+% fire damage' lines count". No weakness, no resistance.
- Iron Sword after Old Gulper: "Yes, for 6 silver". Replaces the decision of 2026-12-28.

## Open, on the dashboard
- Who the blacksmith is. This brief is written for Bertram.
- The price of forging. Proposed: F Rank 50, E 100, D 250 bronze.

## How it is today (read from the code)
- Swords are the ONLY gear ordinary enemies drop (`ItemLookup.GearOf`: weapons only). Taking them out empties the gear row of every enemy.
- A dropped sword has an element 40% of the time. The element alone changes nothing: same damage, no weakness. It only lets a "+% fire damage" line count.
- Pre-made swords already there: the first sword (Rusty, 10 damage), the Steel Sword (20) in the chest of a side room in Old Gulper's dungeon, the Iron Sword (30) for the first win, Gulper's Tooth (38). These stay, also the amethyst ring.
- Bertram sells Rusty 10 and Steel 150, always without element. His shop opens only after Old Gulper, so before him the chest is the only way to a better sword. Today a clear drops about 15 swords, so nobody misses the Steel Sword; afterwards who skips the chest meets Old Gulper with 10 damage instead of 20.
- Calculated, not played: a full clear of either dungeon gives about 360 bronze in stones; the 15 or so dropped swords sell for about 25 together.

## What changes with it
- Magic and Rare swords no longer fall. They come only from crafting: bought Common, F stone, D stone. The table "How long it takes" in `Loot_Proposal.md` no longer holds.
- Forging pays only for a sword (or worn armour) with a line of that element: 4 to 10% more damage a line. The tab says so, so nobody pays for nothing unknowingly.

---
# BUILD BRIEF for Sonnet
Build after card 91 (`../Shop_Selling/BRIEF.md`), in the same `TradeWindow`. Before starting: smith and price answered, Unity free. No new art.

## 1. No swords from enemies
- `LootTable`: take out `gear`, `rarity`, `ownGrade`, `grade`, `GradeIn`, and `Not(gear)` in `EmptyIn`. `Loot.Roll`: only the Unique is left of that part. F stones fill the gap by themselves, 20% of ordinary kills still give nothing.
- Bosses lose a sure sword. Instead (default, not asked): GiantSlime gives 2 E stones instead of 1, the necromancer's E stone is sure instead of 60%. Change the files with an editor script, not by hand, and `NecromancerBuilder` (line 106) and `SkeletonBuilder` (line 42) too, or a rebuild brings the old rows back.
- Delete what nothing uses afterwards, searching each first: `ItemLookup.GearOf`, `Gear.RollElement`, `Gear.Roll(Item, Odds)`, `LootRules.Odds`, `LootRules.WeaponElements`, `PlaceData.lootGrade` with `WorldPlaces.GradeOf` (also set in `RankDungeonBuilder` line 76).
- Correct `ContentCheck` (84, 94, 114), `LootSimulation`, `GiveItemWindow` (56), `LootTests`.
- Do not touch `BossRoom.firstLoot`, `gift`, the chest, `Zones.FirstSword`, Gulper's Tooth, or element and rolls in save files. Swords already owned keep everything.

## 2. Shop
`Trade.Bertram`: add `new("Sword Level 3", 0, 600)`; correct the comment above it and `TradeTests` line 242.

## 3. Forging
- `LootRules`: price by the sword's Rank (see Open). Ranks above D: refused.
- New `Items/Forging.cs`, no UI, same pattern as `Crafting`: `PlanFor(Item sword, Element to)` gives the price and `why`; `Forge(...)` checks again, takes the money, puts `sword.WithElement(to)` in the same place, saves at once.
- Refused, nothing spent: not a weapon; Unique ("Uniques can't be forged"); already this element; too little money.
- Rarity, name and lines stay. Another element later costs the same again. No way back to physical.
- A worn sword works too: it is shown first when nothing is picked, and the new one goes back where it was worn (see `CraftScreen`).

## 4. The Forge tab (`TradeWindow`, `TradeWindowBuilder`)
Only when the merchant forges (new bool on `Merchant`, true for Bertram). Canvas units (640x360), as in the picture:
- Tabs at y 132, height 21: Buy 125 wide 35, Sell 163 wide 38, Forge 204 wide 44. Elda keeps card 91's two.
- Sword place 22, 157, 36x36; name at 66, 172; "Damage 20, no element yet" or "Fire damage 20" at 66, 186.
- Four rows, x 22, y 200 + 27 per row, 226x25: element sign, name, and at 112 "+8% line counts" (all matching lines of this sword and the worn armour and ring together) or "no line for it" in the soft colour. Picked row gold.
- Middle: sword with the sign in its corner, name, new damage line, "Its lines stay", price, button "Forge". When refused, the reason stands above the button, which is grey.
- It asks first, Yes and No, when the sword has an element ("Replace Ice with Fire?") or nothing matches ("No line for Fire yet. Forge anyway?").
- In the bag only weapons are bright. A click never sells here, Ctrl + click neither.
- Opening the tab empties card 91's offer. Test: offer a sword, open Forge, go back to Sell: the offer is empty and the sword is still in the bag.
- Empty: "Click a sword in your bag".
- Success: sound of the crafting tab, the sign flashes once.
- The element sign also shows in the corner of a sword's place in the bag and when worn.

## 5. Done when
- Tests: no enemy or boss roll contains a non-Unique weapon; 20% of ordinary kills give nothing; a forge takes exactly its price and keeps lines, name and rarity; each refusal spends nothing; after forging Fire a "+% fire damage" line counts and before it does not; element survives save and load.
- `ContentCheck` and all tests pass. One short Play check: buy an Iron Sword, forge Fire on it, hit something.
- Updated: `Loot_Proposal.md` (drops, times), `ARCHITECTURE.md` (loot), `Tools/Where/guide.txt`, `.claude/skills/temper/CHECKLIST.md`.
- For the playtest: Old Gulper without the dungeon's dropped swords.

## If the smith is not Bertram
Odette: same tab, opened by talking to her at the anvil; her figure, portrait and greeting need approval first. A new smith: room, person and shop front first, a card of its own.

## Sources
- Path of Exile 2, runes put an element on a weapon: https://www.poe2wiki.net/wiki/Rune
- Dark Souls 2, a smith puts an element on a weapon with a stone and can replace it: https://darksouls2.wiki.fextralife.com/Upgrades
- Monster Hunter World, element against a monster's weakness: https://game8.co/games/Monster-Hunter-World/archives/292368
(Read only as search summaries.)
