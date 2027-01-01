# Four new slimes: Spitter, Dasher, Splitter, Sticky (card 79)

STATUS 2027-01-01: designed, ready to build. Nothing built.
Pictures: `Concepts.gif` (all four moving; `mock.py`). `Spitter_Sheets.png`, `Dasher_Sheets.png`, `Splitter_Sheets.png`, `Sticky_Sheets.png`: every picture in three colours, the game's own on the left and the six of `SlimeLife` on the right. The game's files are in `final/` (made by `sheets.py`, drawn in `slimes.py`).

## Decided by the user, 2027-01-01
- **All four.** Picked on the dashboard. (In the chat "Spitter" had been clicked as well; the dashboard pick, passed on by the Orchestrator, is the one that counts.)
- **Where:** in the packs around the clearing and in Old Gulper's dungeon. A new slime takes the place of a normal one, so no pack grows. One Spitter in each of the 10 clearing packs and in each of the dungeon's 47 packs of five.

## Defaults, not asked (the user may change them)
- The other three share one more place in each of those packs, in turn: Dasher, Splitter, Sticky. So a pack of five is 3 normal slimes, 1 Spitter and 1 other.
- Shape tells the type, colour stays the element: each exists in blue, green and red.
- Floor colours keep their meaning: red = it will hurt here, acid green = it hurts while you stand in it. The Sticky's slime has the slime's own colour, because it only slows.
- A hit stops a spit or a dash that has not begun yet.
- The Sticky circles the hero instead of walking straight at him (the GIF shows only its slime). Straight on, its slime would always lie behind it and never matter.
- Loot of a farm slime for all four. The Splitter's two small ones drop nothing.
- No tips, no names over them, no new sounds.

## The numbers

| | Farm slime, today | Spitter | Dasher | Splitter | its small ones | Sticky |
|---|---|---|---|---|---|---|
| Life | 100 | 80 | 90 | 250 | 40 | 90 |
| EXP | 20 | 30 | 30 | 30 | 10 each | 25 |
| Touch | 15 | 15 | 15 | 20 | 10 | 10 |
| Tiles a second | 1 | 1 | 1.2 | 0.7 | 1.4 | 1.6 |
| Its attack | | spit 21 (touch x 1.4), puddle 5 each 0.5 s (touch / 3) | dash 30 (touch x 2), push 7 | | | half speed in its slime |

| | Spitter | Dasher |
|---|---|---|
| From how far | 6 tiles, backs off under 2.5 | 4.5 tiles |
| Warning | 1.1 s (puff 0.5, flight 0.6) | 0.7 s |
| Shape | oval, half size 0.6 x 0.4 | lane, 4 tiles long, half width 0.4 |
| After | puddle 3 s | dizzy 1 s |
| Pause | 2.6 s | 2.5 s after the dizziness |

---
# BUILD BRIEF for Sonnet (`claude-sonnet-5-6`)
Before starting: Unity free. Read the memory note `unity-automation.md`. Order: sections 1 to 3, then one slime after the other (Spitter, Dasher, Splitter, Sticky), each with a commit, then placing and tests. Card 80 (elites) may come before or after: section 9.

## 1. Art
From `Tools/Redesign/Slime_Types/final/`, for Blue, Green and Red:
- `Slime_<Type>_<Colour>.png`, `Slime_Spit_<Colour>.png` and `Slime_Trail_<Colour>.png` to `Art/Enemy/Slime/`.
- `Slime_<Type>_<Colour>_Life.png` to `Art/Enemy/Slime/Resources/SlimeLife/`, with the importer settings of `Slime_Medium_Blue_Life.png` (not its sprites).
- Slice with `EldaArtBuilder.Slice`, 32 pixels per unit, Point, no compression, pivot centre:
  - Types: cells of 32x32, 3 rows (Down, Right, Up; left = Right with `flipX`). Spitter 4 columns: stand, step, puff, spit. Dasher 4: stand, step, drawn together, dash. Splitter and Sticky 2: stand, step.
  - `Slime_Spit`: 2 cells of 12x12. `Slime_Trail`: 3 cells of 16x8.
- The Splitter's small ones use the sprites of `Slime_Small_<Colour>.png` that are in the game already: 2 columns, and only the first three rows (Down, Right, Up). Their `_Life` sheets exist too.
- All feet are on the same pixel row as the normal slimes' (0.1875 tiles under the root).
- Measured with the Art Rule's `measure.py`, monster row. Outside by 0.01 or 0.02 in contrast or colour strength, all from behind, where there is no face: the Spitter's green back, the Dasher's blue, the Splitter's blue and green. Left like that.

## 2. `SlimeLife.cs`: one small change
`public bool Busy;`. In `LateUpdate`, when `Busy` and no hit is being shown (`since >= 0.2f`): show `source` and return, so puff, spit, drawn-together and dash pictures are not replaced by breathing. Nothing changes for the other slimes.

## 3. New `Scripts/Enemies/SlimeMoves.cs`: what all of them share
Summary line: "How the special slimes see, walk and look: it replaces EnemyWalk and the Animator. The Splitter's small ones use it as it is; SlimeSpit, SlimeDash, SlimeSplit and SlimeTrail add what each does." Model: `SkeletonFight.cs`.
- Fields: `Sprite[] frames`, `int columns`, `float stepTime = 0.25`.
- `SlimeLife` with `TryGetComponent` when first needed: `HitFeedback.Start` adds it, so it is not there in `Awake`.
- `Sees`: `Aggro.inAggroZone` (the zone every slime has, so packs still wake one at a time) and he is alive. `FreeLine`: `SkeletonFight.Free(feet, heroFeet)`, looked up at most 5 times a second. `heroFeet` is 0.65625 under the hero's root, as in `SkeletonFight`.
- Update asks a virtual `Think()` for the way to go; FixedUpdate moves with `rb.MovePosition` at `walkSpeed`, otherwise velocity 0. The plain `Think()`: towards him while `Sees`, and stop while `EnemyTouch.inArea`, like `EnemyWalk`.
- Faces the way it goes by the larger axis. Walking: columns 0 and 1 in turn. Standing: column 0, and `SlimeLife` breathes.
- `OnDisable` (`HitFeedback` pauses it after a hit, or `FarAsleep` switches it off) calls a virtual `Stop()`: a begun attack is over, its warning is destroyed, `Busy = false`, ready again after 0.6 s at the earliest. `OnDestroy` the same.
- Nothing hurts the hero while `Player.Instance` is null or he is dead.

## 4. Spitter: `SlimeSpit.cs`
Fields: `Sprite[] spit`, `Material danger`, `reach = 6`, `keepAway = 2.5`, `puff = 0.5`, `flight = 0.6`, `pause = 2.6`, `area = (0.6, 0.4)`, `spitTimes = 1.4`, `puddleTimes = 0.3333`, `puddleTime = 3`, `puddleTick = 0.5`.
- **Walks:** nearer than `keepAway`: away from him. Farther than 85% of `reach`, or no free line: towards him. Else it stands, facing him. Backed against a wall it stays there and spits.
- **Spits** when ready, in reach, with a free line. The target is fixed at once: his feet now. `Busy = true`, puff picture, `DangerZone.Make(transform.parent, danger, Oval, target, area, -50)`, its `fill` goes from 0 to 1 over `puff + flight`.
- After `puff`: spit picture for 0.25 s, `Sfx.Play(Sound.BossSpit, 0.6f)`, and a `SlimeGlob` starts from its mouth (0.28 tiles to the side it faces and 0.15 up; facing up or down only 0.1 up). The circle now belongs to the glob. Then `Busy = false` and the wait of `pause`.
- First wait after noticing him: random 0.3 to 1.2 s, so two do not spit together.

**`SlimeGlob`** (same file, its own GameObject, parent = the enemy's parent, so it outlives the Spitter). At the start it takes over `enemy.TouchDamage` (this has the night in it), `enemy.TouchElement` and the splash colours (`SlimeColour.splash`, null for blue).
- Flight: straight from mouth to target plus an arc 1.6 tiles high, in whole pixels. Picture 1 while it rises or falls steeply, picture 0 in the middle. Sorting layer `Players`, order 150, rotation in steps of 45 degrees, as in `GiantSlime.Glob`.
- Landing: circle destroyed, `Sfx.Play(Sound.Splat, 0.6f)`, `SlimeSplash.Show(target, (1.2, 0.8), 12, colours)`. His feet inside the oval: `TakeDamage(damage * spitTimes, target, "spitting slime", element)`, no push.
- Puddle: `DangerZone` shape `Pool`, same place and size, order -51, `fill` and `alpha` over time exactly as in `GiantSlime.Hazards` (grows in 0.3 s, fades in the last 0.4 s). Hurts from 0.3 s on until 0.4 s before its end, inside 88% of its size: `TakeDamage(damage * puddleTimes, null, "spitting slime", element)`.
- `static float nextTick` for all puddles together: standing in two never hurts twice. Reset it in a `SubsystemRegistration` method, as `SlimeLife` does.

## 5. Dasher: `SlimeDash.cs`
Fields: `Material danger`, `reach = 4.5`, `aim = 0.7`, `length = 4`, `halfWidth = 0.4`, `speed = 12`, `dizzy = 1`, `pause = 2.5`, `hitTimes = 2`, `push = 7`, `ghost` (`AfterimageTrail` if it fits as it is, else leave the ghosts out).
- **Walks** towards him, plain. First wait random 0.3 to 1.2 s.
- **Aims** when ready, in reach, with a free line. The way is fixed at once: from its feet to his, any angle (`DangerZone` lanes can do any angle). The length is cut by a wall: `rb.Cast` along the way against solid things, not counting enemies and the hero, less 0.1. Shorter than 1.5 tiles: it does not dash and tries again after 0.5 s.
- `Busy = true`, drawn-together picture, `Sfx.Play(Sound.BossWarn, 0.4f)`, a `Lane` at its feet with `way` and `size = (length, halfWidth)`, order -50, `fill` 0 to 1 in `aim` seconds. `EnemyTouch.cooldown` is set to `aim + 1.5`, so its touch never adds to the dash.
- **Dashes:** lane destroyed, dash picture, `Sfx.Play(Sound.Dash, 0.8f)`. In FixedUpdate along the way at `speed` until the length is done. Its solid collider is a trigger during the dash, so it goes through the hero and other slimes; the cast before has made sure of the walls. `Stop()` must set the collider back.
- It hits him once in a dash, when his feet are within `halfWidth` of its way and beside its body (nearest point in this step, as in `SkeletonArrow`, so a low frame rate can't jump over him): `TakeDamage(enemy.TouchDamage * hitTimes, ..., "dashing slime", enemy.TouchElement)`, and if it landed `ApplyKnockback(way * push)`. A dash of his own goes through it.
- **Dizzy:** it stands with its eyes shut (the blink column of `SlimeLife`: give `SlimeLife` a `public bool Shut` that always takes column 3) and three pale yellow pixels (255, 236, 150) circle over it, as in the GIF. Keep the end as a time (`dizzyUntil`): a hit pauses the component for a moment and must NOT end the dizziness, and it must not walk or aim before that time. `EnemyTouch.cooldown` covers it too.

## 6. Splitter: `SlimeSplit.cs`
Fields: `GameObject small`, `apart = 0.5`.
- **Walks** plain.
- On `Health.Died`: two of `small`, parent = the enemy's parent, name `small slime`, `apart` tiles left and right of it. A side without a free line from its feet takes its own place. `Sfx.Play(Sound.BossSplit, 0.5f)`, `SlimeSplash.Show(feet, (2, 1.2), 20, colours)`.
- The small ones are safe for 0.35 s (`Health.MakeInvulnerable`), or the swing that killed the big one kills them too, and do not move in that time.
- They are not in `FarAsleep` and not in `TownPortal`'s list. That is fine: they are only there near him, and a trip through the portal removes them.

## 7. Sticky: `SlimeTrail.cs`
Fields: `Sprite[] spots`, `ring = 1.8`, `every = 0.4`, `spotTime = 5`, `spotArea = (0.3, 0.16)`, `slow = 0.5`.
- **Walks:** farther than 3 tiles straight towards him, otherwise around him at `ring` tiles: the way along the circle plus a pull back to the ring's distance. Which way round is random. Blocked for 0.3 s (moved less than a quarter of what it should): the other way round.
- Each `every` tiles it leaves a spot under its feet: one of the three pictures at random, half the time mirrored, sorting order -49, parent = the enemy's parent. It fades out in its last 0.5 s. None while it stands.
- **Spot** (`SlimeSpot`, same file): while his feet are inside `spotArea` (oval) and it is not fading: `movement.Slow(slow, 0.1f)`. It never hurts.
- `PlayerMovement`: `public void Slow(float times, float seconds)` keeps the two until then; where the speed is made, after `speed *= SkillSpeed;`, one line: if it still holds, `speed *= times`. Two spots do not add up. Dash, knockback and story scenes stay as they are.

## 8. Data, prefabs, places: new `Editor/SlimeTypesBuilder.cs`
Menu **Tools > OpenWorld > Build Slime Types**. Running it again changes nothing twice.
- **Data** in `Prefabs/Enemy/`: `slime_spitter`, `slime_dasher`, `slime_splitter`, `slime_sticky`, copies of `slime_farm.asset` (same loot, level 4, elements) with the numbers above, and a note that says which script uses Touch Damage for what. `slime_split_small`: the same but `dropsNothing`. An existing file is left alone.
- **Prefabs:** for each of the five, `<name>`, `<name>_green`, `<name>_red`: variants of `slime_farm`, `slime_farm_green`, `slime_farm_red`, so collider, touch, aggro zone and `SlimeColour` come along.
  - Remove `EnemyWalk`, switch the `Animator` off, add the script with its pictures. The body's first picture = `frames[0]`.
  - `HitFeedback.pauseWhileHit` = the new script and the `EnemyTouch` that is in it today. **Trap:** everything in that list is switched ON again after every hit.
  - Splitter: solid collider 1.0 tiles wide, attack box 1.1. Small one: solid collider 0.5 x 0.45, attack box 0.6 x 0.55. Heights and middles of the others as they are. Look at the boxes once in the Scene view: the attack box has a large offset.
- **Places**, in the two scenes as they are now. Do NOT rebuild the scenes. Use `PrefabUtility.ReplacePrefabAssetOfPrefabInstance`; position and parent stay.
  - `WorldMap`: in each of the 10 packs under `FarmPacks` the last slime becomes a Spitter, the one before it the next of Dasher, Splitter, Sticky, in the colour of the slime it replaces. The names stay: the town portal knows them by name.
  - `DGrade`: in each of the 47 packs of five the slime farthest from the middle becomes a Spitter, the second farthest the next of the three (so 16 Dashers, 16 Splitters, 15 Stickies), all blue. Names: `spitting slime`, `dashing slime`, `splitting slime`, `sticky slime` (the death screen shows them). The packs' middles come from the same lines as in `DungeonBuilder.BuildThings`: take them out into one `static IEnumerable<(Vector2 at, int count)> Packs(DungeonPlan plan)` that both use.
  - Afterwards fill `FarAsleep.monsters` again from the scene: 256, none empty.
  - Never touch `FirstSlime` and `MoreSlimes` (the tutorial).
- `ClearingBuilder.Packs` and `DungeonBuilder.Pack` put them in the same places, so a later rebuild keeps them.

## 9. With card 80 (elites)
Nothing here is written for elites, and every number can be multiplied from outside.
- Card 80 built already: `enemy.WalkSpeed` instead of `data.walkSpeed`, and both `pause` values times `enemy.TouchEvery / data.touchEvery`. Warnings, flight and the dash itself stay the same when Fast, so they stay fair. Set in the data, or Check Content complains:

| | bodySize | bodyMiddle |
|---|---|---|
| Spitter | 0.56 x 0.44 | 0.03 |
| Dasher | 0.56 x 0.33 | -0.03 |
| Splitter | 0.78 x 0.41 | 0.02 |
| Sticky | 0.69 x 0.25 | -0.06 |

- Not built yet: use the data's values, and add this section to `Tools/Redesign/Elite_Enemies/BRIEF.md` as "With card 79".
- The small ones drop nothing, so they are never elites. An elite Splitter still splits into two ordinary small ones.

## 10. Done when
1. New `Editor/Tests/SlimeTypeTests.cs`: all 15 prefabs have the right data, element and weakness (as in `ResistTests`), no `EnemyWalk`, full frame arrays, and no empty entry in `pauseWhileHit`; `WorldMap` has 10 Spitters and 10 others, two in each pack, none in the tutorial groups; `DGrade` has 47 Spitters and 16, 16 and 15 of the others, and `FarAsleep.monsters` has 256 without an empty one; the small ones drop nothing.
2. All edit-mode tests pass, **Check Content** is clean, the Console is clean.
3. One short Play check on a test save, never the real saves, with a picture of each beside `Concepts.gif`: circle, glob and puddle; lane, dash and dizzy; a split; a ring of slime. One of them in the dungeon's dark. His life goes down by 21, 5 and 30 (no armour); he walks at 1.9 in the slime; a hit during puff and aim removes the warning; a hit does not end the dizziness.
4. Updated: `ARCHITECTURE.md` (the enemies table, and in "How to add" an enemy: a special slime is one class on `SlimeMoves`), `Tools/Where/guide.txt`, card 79 in `Playtest_Cards.md` to Check, and the untested rest in `.claude/skills/temper/CHECKLIST.md`.
5. Committed in short plain lines, no co-author, not pushed.

## Do not touch
- `EnemyWalk`, `EnemyTouch`, `SkeletonFight`, `GiantSlime`, the normal slimes' prefabs and numbers, `LootRules`, `NightRules`, the loot tables.
- The tutorial slimes, Old Gulper's two small slimes, the E Rank dungeon, saves.
- `.unity`, `.prefab` and `.asset` files only through Unity.

## For the Temper checklist
- Each one behind a wall, in a doorway, in a corner; a spit beside a wall; a dash that ends at a wall, among other slimes and on top of the hero
- Killed while it puffs, while the glob flies, while it aims, in the middle of a dash; the zone left with puddles and slime on the floor; out by town portal and back (the dead stay away)
- Two packs at once in one room; frame rate there with two Stickies
- His dash through a landing, through a Dasher, out of a ring of slime; dying to each ("Slain by a dashing slime")
- Whirlwind, Bolt Step and a heavy hit on a Splitter: both small ones are alive afterwards
- At night outside: life x 2.5, hits x 2, also for the small ones
- A red one of each against fire resistance
- Playtest: are two special ones in a pack too much for levels 2 to 4? Is the Spitter noticed in time? Is the Sticky understood without a tip? Is the dungeon now too long?

## What it changes in play (calculated, not played)
- A new hero has 200 life. Ten spits kill him, or seven dashes. A hit and a whole puddle take about 46.
- Out of the circle from its middle takes 0.16 s of walking, out of the lane 0.11 s, and the warnings are 1.1 and 0.7 s. In the Sticky's slime it takes twice as long. Alone each is easy; together with a pack they are not.
- He walks at 3.8, or 1.9 in slime. He catches all of them, and even then only the Sticky, 1.6, comes close.
- A full clear of the dungeon gives about 6,305 EXP before the level rule instead of 5,120 (+23%), and the packs have about 2,400 more life to cut through (+9%). The loot is the same.
