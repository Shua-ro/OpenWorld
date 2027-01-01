# Swords are bought, elements are forged on (card 92)

STATUS 2027-01-01: DESIGN, waits for five picks. Nothing built. The user: "make it that swords dont drop unless its pre made reward. it should be bought in blacksmith, so we need a way to put like element modifier on the weapons".
Pictures: `A_Forge_Shards.png`, `B_Forge_Money.png`, `C_Ready_Swords.png` (made by `mock.py`; the element pictures in the bag stand in for shard pictures that are not drawn yet).

## How it is today (read from the code)
- Swords are the ONLY gear ordinary enemies drop (`ItemLookup.GearOf`: weapons only). Taking them out empties the gear row of every enemy.
- A dropped sword has an element 40% of the time. The element alone changes nothing: same damage, no weakness. It only lets a "+% fire damage" line count.
- Pre-made swords already there: the first sword (Rusty, 10 damage), the Steel Sword (20) in the chest of a side room in Old Gulper's dungeon, the Iron Sword (30) for the first win, Gulper's Tooth (38). These stay, also the amethyst ring.
- Bertram sells Rusty 10 and Steel 150, always without element. His shop opens only after Old Gulper, so before him the chest is the only way to a better sword. Today a clear drops about 15 swords, so nobody misses the Steel Sword; afterwards who skips the chest meets Old Gulper with 10 damage instead of 20.
- Calculated, not played: a full clear of either dungeon gives about 360 bronze in stones; the 15 or so dropped swords sell for about 25 together.

## The five picks
1. **Who is the blacksmith?** Bertram (recommended: fits the decision of 2026-12-24, his shop already has an anvil), his wife Odette at that anvil, or a new smith with a house of their own.
2. **How does an element get on a sword?** A shards (recommended), B money only, C bought ready.
3. **What does an element do?** Weakness (recommended), only its lines as today, or an effect of its own.
4. **Is the Iron Sword for sale?** Yes for 6 silver (recommended), or no: it stays Old Gulper's.
5. **Prices of the forge**, below.

What speaks for the recommendations:
- A: 6% of kills left a sword; now they leave a shard, so fights keep their small surprise, and a sword he already crafted can get or change its element. B is the least work and needs no art, but nothing new falls. C needs no new tab, but a crafted sword can never change.
- Weakness: +25% against what is weak to it, -25% against what resists it. Without any effect an element on a plain sword is worth nothing, so nobody would pay. It still is "just damage" (rule of 2026-12-23: no burn, slow, push or chain) and prepares card 84. Effects of its own would replace that rule.
- Iron Sword: otherwise he can never have a second D Rank sword to craft on. This changes the decision of 2026-12-28.

## What changes with it
- Magic and Rare swords no longer fall. They come only from crafting: bought Common, F stone, D stone. The table "How long it takes" in `Loot_Proposal.md` no longer holds.
- Bertram's price list for gear stays, but there is little left to sell him.

## Shop screen, with card 91
Card 91 draws tabs Buy and Sell on the left panel. This card adds a third, Forge, at Bertram only. Canvas units (640x360): Buy 125, Sell 163, Forge 204, y 132, height 21, widths 35, 38, 44. Elda keeps card 91's two tabs. Layout A (the offer) was picked for card 91 on 2027-01-01, so the tabs are certain: `../Shop_Selling/BRIEF.md`. With C there is no Forge tab.

---
# BUILD BRIEF for Sonnet
Written for the recommended picks (Bertram, A, weakness, Iron Sword for sale). Changes for other picks are at the end. Build after card 91, in the same `TradeWindow`. Before starting: picks answered, shard pictures approved, Unity free.

## 1. No swords from enemies
- `LootTable`: take out `gear`, `rarity`, `ownGrade`, `grade`, `GradeIn`. New: `float shard` (chance in %) and `int shardCount = 1`. `EmptyIn`: `Not(shard)` instead of `Not(gear)`.
- `Loot.Roll`: the Unique as now; else if `Chance(table.shard)` add `shardCount` of ONE random shard (even chances). `zone` is still needed for `onlyIn`.
- Before the old fields go, one editor script copies the chances into the enemy files (never by hand): every slime file that has gear today keeps its number (slime 6; look at slime_farm and slime_large), skeleton_warrior 6, archer and mage 8, giant 15; GiantSlime 100 with count 3; necromancer 100 with count 2. Then correct `NecromancerBuilder` (line 106) and `SkeletonBuilder` (line 42), or a rebuild brings the old rows back.
- Delete what nothing uses afterwards: `ItemLookup.GearOf`, `Gear.RollElement`, `Gear.Roll(Item, Odds)`, `LootRules.Odds`, `LootRules.WeaponElements`, and `PlaceData.lootGrade` with `WorldPlaces.GradeOf` if nothing else reads them (also set in `RankDungeonBuilder` line 76). Search each one first.
- Correct `ContentCheck` (84, 94, 114), `LootSimulation`, `GiveItemWindow` (56), `LootTests`.
- Do not touch `BossRoom.firstLoot`, `gift`, the chest, `Zones.FirstSword`, or element and rolls in save files. Swords already owned keep everything.

## 2. Shards
- Four items in `Resources/Items/Materials`, made like `SlimeCore.prefab`: `ShardFire`, `ShardIce`, `ShardWind`, `ShardLightning`; shown as "Fire Shard" and so on. They stack. Tooltip: "A smith can work it into a sword."
- Elda buys each for 2 bronze (row in `Trade.Elda`), so spare ones are not rubbish.
- Art: four pictures, 32x32, one shard shape in four colours, Point, no compression. Must not look like the mana stones or the small element signs. Separate art job with approval.

## 3. Forging
- `LootRules`: cost by the sword's Rank: F 2 shards and 20 bronze, E 3 and 50, D 5 and 200. Other Ranks: refused.
- New `Items/Forging.cs`, no UI, same pattern as `Crafting`: `PlanFor(Item sword, Element to, ItemSlots bag)` gives shards, have, bronze and `why`; `Forge(...)` checks again, takes shards and money, puts `sword.WithElement(to)` in the same slot, saves at once.
- Refused, nothing spent: not a weapon; Unique ("Uniques can't be forged"); already this element; too few shards; too little money.
- Rarity, name and lines stay. An element can be replaced by another at the same price; the old shards are not given back. No way back to physical.
- A click on a bag sword picks it. A worn sword must work too: show it first in the Forge tab when nothing is picked, and put the new one back where it was worn (see how `CraftScreen` does it).

## 4. The Forge tab (`TradeWindow`, `TradeWindowBuilder`)
Only when the merchant forges (new bool on `Merchant`, true for Bertram). Places as in `A_Forge_Shards.png`, canvas units:
- Sword slot 22, 157, 36x36; name at 66, 172; "Damage 20, no element yet" or "Fire damage 20" at 66, 186.
- Four rows, x 22, y 200 + 27 per row, 226x25: element sign, name, "vs ..." at 112, shards have/need right-aligned at 242. Picked row gold. Too few shards: words grey, number red, still clickable so the price can be read.
- Middle panel: sword with the sign in its corner, name, new damage line, "Its lines stay", costs, button "Forge". When refused, the reason stands above the button, which is grey.
- A sword that has an element asks first: "Replace Ice with Fire?", Yes and No.
- In the bag only weapons and shards are bright. Here a click never sells, Ctrl + click neither.
- Opening the Forge tab empties card 91's offer. Offered things stay in the bag until Sell, so otherwise one sword could be in the offer and in the forge at once. Test: offer a sword, open Forge, go back to Sell: the offer is empty and the sword is still in the bag.
- Empty: "Click a sword in your bag".
- Success: sound of the crafting tab, sign flashes once.
- The element sign also shows in the corner of every sword's slot in the bag and when worn.

## 5. What an element does
- `EnemyData`: `Element weakTo`, `Element resists` (Physical = none). `LootRules`: `WeakBonus = 25`, `ResistLoss = 25`.
- `PlayerSkills`, where the hit's damage is worked out (near line 285, inside `if (!plain)`): element = `stats.HitElement(stats.Gear)`; times 1.25 if weak to it, times 0.75 if it resists. Physical is never changed. Later a tome with its own element (card 78) goes before the weapon's.
- Show it: "Weak!" in the element's colour or "Resists" in grey with `FloatingText`, at most once a second per enemy.

| Enemy | Weak to | Resists |
|---|---|---|
| All slimes, Old Gulper | Lightning | Wind |
| Skeleton warrior, giant | Fire | Ice |
| Skeleton archer | Wind | Lightning |
| Skeleton mage | Ice | Fire |
| Necromancer | Fire | Ice |

His wall of frail skeletons: same as the kind they are. The "vs" words in the tab: Fire warriors, Ice mages, Wind archers, Lightning slimes (one word, more does not fit beside the shard count).

## 6. Shop
`Trade.Bertram`: add `new("Sword Level 3", 0, 600)` and correct the comment above it and `TradeTests` line 242.

## 7. Done when
- Tests: no ordinary enemy or boss roll ever contains a non-Unique weapon; shards fall as often as the tables say; 20% of ordinary kills still give nothing; a forge takes exactly its price, keeps lines, name and rarity; each refusal spends nothing; +25%, -25% and physical; element survives save and load.
- `ContentCheck` and all tests pass. One short Play check: buy a Steel Sword, forge Fire on it, hit a warrior and a slime.
- Updated: `Loot_Proposal.md` (drops, times), `ARCHITECTURE.md` (loot), `Tools/Where/guide.txt`, `.claude/skills/temper/CHECKLIST.md`.
- Elements are not tested against real fights before the playtest: the fight length against Old Gulper without the dungeon's dropped swords needs a look.

## If picked otherwise
- **Odette:** same tab, opened by talking to her at the anvil; needs her figure, portrait and a greeting approved. **New smith:** a room, a person and a shop front first: a card of its own.
- **B money only:** no section 2; `LootTable.shard` is left out, empty kills are filled with F stones as today, bosses give 1 E stone instead. Forge prices 100, 250, 600 bronze; no shard counts in the rows.
- **C ready swords:** no sections 2 and 3, no Forge tab. Wares as in `C_Ready_Swords.png`: Steel 150, with element 300; Iron 600, with element 900. `Merchant.Price` needs an element.
- **Only lines as today:** no section 5, no "vs" words. **Own effects:** stop, needs a design first.
- **Iron Sword not for sale:** no section 6.

## Sources
- Path of Exile 2, runes put an element on a weapon: https://www.poe2wiki.net/wiki/Rune
- Dark Souls 2, a smith puts an element on a weapon with a stone and can replace it: https://darksouls2.wiki.fextralife.com/Upgrades
- Monster Hunter World, element against a monster's weakness: https://game8.co/games/Monster-Hunter-World/archives/292368
(Read only as search summaries.)
