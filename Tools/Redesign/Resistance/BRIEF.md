# Elemental resistance, for the hero and for enemies (card 84)

STATUS 2027-01-01: all picks are in, ready to build. Nothing built.
Pictures (made by `mock.py`): `A_Four_Signs.png` (picked), `Item_Tooltip.png`. `OLD_B_One_Row.png` was not picked.

## Decided by the user, 2027-01-01
- The card: armour takes physical damage, resistance takes elemental damage, at most 75%.
- Elements enemies deal now: fire only. Ice, wind and lightning resistance come with the first enemy that deals them.
- Where it comes from: "every equipment except weapons and tomes". No skill in the tree.
- "enemy should also have their own resistances, for example if slime is red, then a fire resistance". And a weakness: 40% less from their own element, 25% more from one other.
- A red slime's touch is fire.
- Reaching 75% is hard: a line gives 6 to 18%.
- Stats tab: A, four signs. That an enemy resists or is weak is NOT shown: no word, no other spark.
- "weapons should also scale with tomes used, if weapon has fire modifier": a tome's hits have the sword's element, with its "+% fire damage" lines and the enemy's resistance or weakness.

This replaces "No weakness, no resistance" in `../Sword_Forge/BRIEF.md`.

## Defaults, not asked
- The base value of armour pieces (2, 4, 3%) is physical only. The line "-% damage taken" still works on every hit, as its words say.
- Old Gulper, his two slimes, and the warrior, archer and giant skeletons have no element. Old Gulper's acid, arrows and the Necromancer's bone hands are physical.
- Physical hits are never resisted. Riposte stays physical: it hits for his life, not with the sword.

## How it is today (read from the code)
- `Health.TakeDamage` knows no element; `PlayerStats.Defend` takes `LessDamageFor` off every hit.
- All the hero's hits go through `PlayerSkills.Hit`; tomes get there by `SkillHit`. They already use the sword's damage and its matching element lines. Only the enemy's side is new.
- Red and green slimes share the data files of the blue ones, so their element cannot stand in `EnemyData` alone. `slime_farm_red` and `slime_large_red` are variants of `slime_red` (green the same), which carries `SlimeColour`.

---
# BUILD BRIEF for Sonnet
Before starting: Unity free. Card 78 (the basic tome) is built after this one, not at the same time: both touch the hit code. No new art.

## 1. Numbers (`LootRules`)
- `MaxResist = 75`, `EnemyResists = 40`, `EnemyWeak = 25` (percent).
- `LineKind`, added at the end: `FireResist = 16, IceResist = 17, WindResist = 18, LightningResist = 19`.
- Four `Lines`: words "% fire resistance" (ice, wind, lightning), weak 6-9, good 10-14, perfect 15-18, weight Normal, does "Fire hits hurt you less."
- Only `FireResist` goes into `ArmourLines` (also used for shield and amulet) and `RingLines`. A comment there: add the other three with the first enemy that deals them.
- Chance of the fire line (simulated): armour 8% with 1 line, 17% with 2, 27% with 3; ring 11, 25, 44%.

## 2. The hero takes a hit
- `Health.TakeDamage(..., Element element = Element.Physical)`; `Defence` becomes `Func<float, Element, float>`.
- `GearBonus`: `fireResist`, `iceResist`, `windResist`, `lightningResist`, and `Resist(Element)` like `Matching`. `Gear.Amount` already gives a share.
- `PlayerStats`, static: `ResistFor(gear, element)` = the sum, at most 75%. What is left of a hit, one function that `Defend` and the Stats tab share:
  - physical: `1 - LessDamageFor(gear)`, as today (armour + lines, at most 50%)
  - element: `(1 - ResistFor) x (1 - min(gear.lessDamage, 50%))`. `gear.armour` does not count.
- Dodge comes first, as today.

## 3. Enemies
- `EnemyData`: `touchElement`, `resists`, `weakTo` (Physical = none). `SlimeColour`: the same three, and when it is on the enemy all three replace the data's.
- `Enemy`: `TouchElement`, and `Takes(Element hit)` = 0.6, 1.25 or 1 (always 1 for Physical).

| Enemy | Deals | Resists | Weak to | Set on |
|---|---|---|---|---|
| Blue slimes: `slime`, `slime_farm`, `slime_large` | physical | ice | lightning | the data files |
| Red slimes | fire | fire | ice | `SlimeColour` of `slime_red` |
| Green slimes | physical | wind | fire | `SlimeColour` of `slime_green` |
| `skeleton_mage` | fire | fire | ice | data file |
| `necromancer` | fire (Grave Fire), physical (hands, touch) | fire | ice | data file |
| All others | physical | none | none | nothing |

- Set them with an editor script through Unity, and in the builders that write these files (`SkeletonBuilder`, `NecromancerBuilder`), or a rebuild loses them. Check in Unity that the red and green farm and large variants inherit the values.
- Pass the element on: `EnemyTouch` (`enemy.TouchElement`), `SkeletonFight.Hurt` (`data.touchElement`), `Necromancer.Hurt` (new argument: Fire in `OneFire`, Physical for the hands). Skeletons he raises copy the data, so they keep it. `GiantSlime` stays as it is.
- Damage numbers and `NightRules` do not change.

## 4. The hero hits: `PlayerSkills.cs`, `PlayerStats.cs`
Card 78 is built after this one and uses all of it (`../Basic_Tome/BRIEF.md`, section 1).
- `Hit` and `SkillHit` get an optional `Element? element = null`. Null = `stats.HitElement(stats.Gear)`: the swing, today's three tomes and Cutting Dash.
- `PlayerStats.DamageMultiplier` takes the element instead of asking `HitElement` itself. Add `DamageAs(Element)` and the same with boss damage. `Damage` and `DamageToBoss` stay, for the gear's element.
- One method `NormalHit(Health enemy, float multiplier, Element? element)`: the damage of a hit without crit and burst, with Executioner, boss damage, Slipstream and the enemy's `Takes(element)`. `Hit` itself uses it, then adds crit and burst. Mind `NormalHitFactor` (All In): it counts only without a crit, so a crit must not get it.
- `plain` (Riposte) stays out of all this. Life steal follows by itself, it counts the life really lost.

## 5. Shown
- **Stats tab** (`CharacterStatsView`), made in code like `AddArmourRow`. Four signs 20x20 at page x 201, 243, 285, 327, y 243; number 21 to the right of each sign, on one line with it; Ink, or Soft at 0%. They end at x 369, the Undo button starts at 370: keep them clear. Sprites: take `ItemTooltip.elementIcons`, as `SlotGridView` does.
- `Value` gets the four at the end, each with a `StatHover`. Breakdown: "Fire resistance 36%", "Gear 36%", if over the cap "Over the limit -x%", "A hit of 100" with what is left of it (the function of step 2), "At most 75%".
- **Armour row**: its breakdown starts with "Physical hits -9%" instead of "Damage taken"; the rest stays.
- **Tooltip** (`ItemTooltip`): the base value reads "-4% physical damage taken". The resistance line looks like the other lines and is never grey. "If equipped": "Damage taken" becomes "Physical damage taken", and a row for each resistance that changes, after the cap.
- The crafting tab uses the same line words; check that they fit there.
- Forge tab: no change.

## 6. Done when
- Tests: 100 fire with 36% leaves 64; armour does not lower fire; resistance does not lower physical; 200% resistance still lets 25% through; a "-3% damage taken" line lowers both; `Takes` gives 0.6, 1.25, 1, and 1 for Physical; a red slime of each size deals fire and resists fire; a tome hit with a Fire sword on a red slime deals 60%, on a green one 125%; Riposte is not changed; an element passed to `Hit` makes only its own lines and the enemy's `Takes` for it count, whatever the sword is; null gives the sword's; `NormalHit` equals a real hit without crit, also with All In; no weapon can roll a resistance; armour and ring can roll only the fire one; the line survives save and load. `NothingGoesOverItsCap` also covers resistance.
- `ContentCheck`: an enemy that is weak to what it resists is a mistake.
- All tests pass. One short Play check: a vest with fire resistance, the Stats tab, a hit from a red slime and from a mage.
- Updated: `Loot_Proposal.md` (lines), `ARCHITECTURE.md` (items, enemies, and "How to add" an enemy: choose its element), the "No weakness, no resistance" line in `../Sword_Forge/BRIEF.md`, `.claude/skills/temper/CHECKLIST.md`, card 84.

## What it changes in play (calculated, not played)
- Four ordinary lines give about 36%: the Necromancer's fire takes 48 instead of 75. Four perfect ones give 72%.
- With all three leather pieces and no resistance, fire hurts a little more than today: 75 instead of 68.
- The Necromancer (18,000 life, about 15 seconds of steady hits): about 12 with an Ice sword, about 25 with a Fire sword.
- Old Gulper's dungeon has only blue slimes: Ice is the wrong sword there, Lightning the right one.
- For the playtest: since nothing shows it, does he notice that his sword's element matters?
