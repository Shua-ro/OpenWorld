# Loot, rarity and crafting

Approved 2026-12-23. Parts 1 and 2 of the build order are built (picture of part 2: `Loot_Drops_Board.png`); the numbers are in `Assets/_Project/Scripts/Items/LootRules.cs`. Picture: `Loot_Board.png`. Run counts come from a simulation, not from play testing.
One run = 6 dungeon slimes + Old Gulper.

**Changed 2027-01-01 (card 92):** no enemy drops a sword. Swords are bought from Bertram (Rusty, Steel, Iron) or are fixed rewards, Magic and Rare come only from crafting, and Bertram forges an element on a sword for money (F Rank 1 silver, E 2 silver 50 bronze, D 6 silver). See `Tools/Redesign/Sword_Forge/BRIEF.md`.

## The idea
- **Grade (F to S)** = how strong the base item is. The zone decides it: forest F, dungeon slimes E, Old Gulper D.
- **Rarity** = how many random lines it has: Common 0, Magic 1 to 2, Rare 3 (4 later), Unique = hand-made with its own rule.
- **Mana stones are money and crafting tools**, like orbs in Path of Exile. Shops only ever price in F.
- **Materials pick a line**, like essences in Path of Exile. The rest stays random.

## Randomness
| Roll | Chances |
|---|---|
| Slime: mana stone | 50% (F 93, E 6.5, D 0.5) |
| Slime: Slime Core | 6% |
| Old Gulper, every win | 3 F, 2 E, 1 Swallowed Iron, D stone 12% |
| Old Gulper's Unique | 0.5% (certain after 200 wins without it) |
| Necromancer, every win | 2 F, 1 E |
| Heavy support tome (Old Gulper and Necromancer) | 10% on every win; Elda sells it for 8 silver |
| Strength of each line | Weak 70%, Good 25%, Perfect 5% |
| Outside at night (card 82, `NightRules`) | materials x2, stones F 82, E 16.5, D 1.5, nothing 6% |
| Elite, 1 enemy in 60 (card 80, `Elites`) | 1 E stone, D stone 5%, on top of its own loot |

Lines in version 1: damage, attack speed, crit chance, life. One of each kind per item.
Fire resistance line (card 84; armour, shield, amulet, ring): Weak 6 to 9%, Good 10 to 14%, Perfect 15 to 18%, at most 75% together. Ice, wind and lightning resistance wait for the first enemy that deals them.
Damage line: Weak +6 to 9%, Good +10 to 13%, Perfect +14 to 15%.
Potion materials: Slime Gel 25% (every slime), Healing Moss 8% (forest slimes only, until there are green ones). 3 Gel + 1 Moss = 1 potion.
The first boss win still gives Sword Level 3. A win on the very first try always gives the Unique (user, 2026-12-25).

## Crafting
| Stone | Action | Cost | Version |
|---|---|---|---|
| F Awaken | Common to Magic | 3 F | 1 |
| E Reshape | reroll every line | 1 E on Magic, 4 E on Rare | 1 |
| D Ascend | Magic to Rare with 3 lines; 25% chance one old line is swapped for a random one | 1 D | 1 |
| C Reforge | reroll a Rare, keep one line | 1 C | later |
| B Engrave | add a 4th line | 1 B | later |
| A Erase | remove a line you choose | 1 A | later |
| S Transcend | past the limit, bonus line, nothing, or all lines rerolled; then sealed | 1 S | later |

- Slime Core guarantees a life line, Swallowed Iron a damage line. The strength is still random.
- A craft that cannot work is refused before anything is spent.
- Breaking gear down: Common gives nothing, Magic 1 F, Rare 1 E.
- Items are never destroyed.

## How long it takes
| Goal | Half of players by | 90% by |
|---|---|---|
| A bought Iron Sword made Rare with damage and life | run 9 | run 23 |
| Gulper's Tooth | run 136 | run 200 (guaranteed) |

## Gulper's Tooth (Unique)
Damage 38. Every 5th hit bursts in slime for double damage. "He never chewed."

## Build order
1. **Items with their own lines.** Each drop needs its own copy, saved with rarity and lines (save version 2); gear stops stacking. Bag, hotbar, craft and equip must carry the lines. Life from gear must not heal on swap or get lost on load.
2. **Drops.** Tables per mob, name labels, light rays for Rare and Unique, a count on stacks. Save after repeat boss wins and save the Unique counter.
3. **Crafting tab.** Three slots with a preview instead of the 3x3 grid, with F, E and D only.
4. Later: C to S, more materials, rings and other gear, more Uniques.

## Art needed
Slime Gel, Slime Core, Healing Moss, Swallowed Iron. Gulper's Tooth uses an existing sword picture for now.

## Sources
- Path of Exile forum, item guide: https://www.pathofexile.com/forum/view-thread/97657
- Path of Exile forum, orb overview: https://www.pathofexile.com/forum/view-thread/2580682
- PoE wiki, essences (search summary only): https://www.poewiki.net/wiki/Essence
- PoE 2 patch 0.5 review, loot clutter and crafting complaints: https://www.elyxir.gg/guide/path-of-exile-2/path-of-exile-2-patch-05-review-what-improved-what-still-needs-work
