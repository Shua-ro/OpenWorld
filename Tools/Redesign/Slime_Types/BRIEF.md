# New slime: the Spitter (card 79)

STATUS 2027-01-01: designed, ready to build. Nothing built.
Pictures: `Concepts.gif` (four ideas moving, number 1 was picked; `mock.py`), `Spitter_Sheets.png` (all its pictures in three colours, left to right: stand, step, puff, spit, then the six of `SlimeLife`, then the flying spit). The game's files are in `final/` (made by `sheets.py`).

## Decided by the user, 2027-01-01
- **Only the Spitter.** Dasher, Splitter and Sticky were shown and not picked: do not build them. Their drawings stay in `slimes.py`.
- It keeps away and spits at the spot where the hero stands. A red circle warns; the puddle it leaves hurts for a while.
- **Where:** one in each of the 10 packs around the clearing and one in each pack of five in Old Gulper's dungeon (47 of 256). It takes the place of one normal slime, so no pack grows.

## Defaults, not asked (the user may change them)
- Shape tells the type, colour stays the element: blue, green and red Spitters, like the normal slimes. The puddle is acid green for all three, because acid green means "it hurts while you stand in it" everywhere (`DangerZone.shader`).
- A hit stops a spit that has not left its mouth yet. So going for the Spitter first is the right answer to a pack.
- Same loot as a farm slime, a little less life, a little more EXP.
- No tip, no name over it, no new sound.

## The numbers

| | Spitter | Farm slime, to compare |
|---|---|---|
| Life | 80 | 100 |
| EXP | 30 | 20 |
| Touch | 15 | 15 |
| Walking | 1 tile a second | 1 |
| Spit that hits | 21 (touch x 1.4) | none |
| Puddle | 5 each 0.5 s (touch / 3), 3 s long | none |
| Spits from | up to 6 tiles | |
| Backs off when nearer than | 2.5 tiles | |
| Warning | 1.1 s (puff 0.5, flight 0.6) | |
| Pause after a spit | 2.6 s | |
| Circle and puddle, half size | 0.6 x 0.4 tiles | |

---
# BUILD BRIEF for Sonnet (`claude-sonnet-5-6`)
Before starting: Unity free. Read the memory note `unity-automation.md`. Card 80 (elites) may be built before or after: see section 6.

## 1. Art
Copy from `Tools/Redesign/Slime_Types/final/`, for Blue, Green and Red:
- `Slime_Spitter_<Colour>.png` and `Slime_Spit_<Colour>.png` to `Art/Enemy/Slime/`.
- `Slime_Spitter_<Colour>_Life.png` to `Art/Enemy/Slime/Resources/SlimeLife/`. Import settings as `Slime_Medium_Blue_Life.png` (copy the importer's settings, not its sprites).
- Slice with `EldaArtBuilder.Slice`, 32 pixels per unit, Point, no compression, pivot centre:
  - `Slime_Spitter`: cells of 32x32, 4 columns (stand, step, puff, spit), 3 rows (Down, Right, Up). Left = Right with `flipX`.
  - `Slime_Spit`: 2 cells of 12x12.
- Measured with the Art Rule's `measure.py` (monster row): all 36 pictures pass, except that the green one's back is 0.14 in contrast instead of 0.15 in two of them. There is no face on a back. Left like that.
- Its feet are on the same pixel row as the normal slimes' (0.1875 tiles under the root).

## 2. `SlimeLife.cs`: one small change
`public bool Busy;`. In `LateUpdate`, when `Busy` and no hit is being shown (`since >= 0.2f`): show `source` and return, so the puff and spit pictures are not replaced by breathing. Nothing changes for the other slimes.
Its row count works already: the Spitter's two sheets have the same three rows.

## 3. New `Scripts/Enemies/SlimeSpit.cs`
Summary line: "A slime that keeps away and spits where the hero stands." Model: `SkeletonFight.cs` (way Fire) for seeing, backing off and the warning; `GiantSlime.Glob` for the flight.

Fields: `Sprite[] frames` (12), `Sprite[] spit` (2), `Material danger`; `reach = 6`, `keepAway = 2.5`, `puff = 0.5`, `flight = 0.6`, `pause = 2.6`, `area = (0.6, 0.4)`, `spitTimes = 1.4`, `puddleTimes = 0.3333`, `puddleTime = 3`, `puddleTick = 0.5`, `stepTime = 0.25`.

- It gets `SlimeLife` with `TryGetComponent` when it first needs it: `HitFeedback.Start` adds it, so it is not there in `Awake`.
- **Notices him** only while `Aggro.inAggroZone` (the same zone as every slime, so packs still wake one at a time) and he is alive. It spits only with a free line (`SkeletonFight.Free(feet, heroFeet)`), looked up at most 5 times a second. `heroFeet` is 0.65625 under the hero's root, as in `SkeletonFight`.
- **Moves** in FixedUpdate with `rb.MovePosition` at `walkSpeed`, otherwise velocity 0. Nearer than `keepAway`: away from him. Farther than 85% of `reach`, or no free line: towards him. Else it stands. Backed against a wall it stays there and spits.
- **Faces** him by the larger axis (as `SkeletonFight.Face`). Walking: pictures 0 and 1 in turn. Standing: picture 0, and `SlimeLife` breathes.
- **Spit:** ready, in reach, free line. The target is fixed at once: his feet now. `Busy = true`, puff picture, `DangerZone.Make(transform.parent, danger, Oval, target, area, -50)`, its `fill` goes from 0 to 1 over `puff + flight`.
- After `puff`: spit picture for 0.25 s, `Sfx.Play(Sound.BossSpit, 0.6f)`, and a `SlimeGlob` starts from its mouth (0.28 tiles to the side it faces, 0.15 up; Down and Up: 0.1 up). The circle now belongs to the glob. Then `Busy = false` and the wait of `pause`.
- **First wait:** a random 0.3 to 1.2 s after it notices him, so two Spitters do not spit together.
- **OnDisable** (a hit pauses it, or it is far away): a puff that has not become a glob is over and its circle is destroyed; `Busy = false`; ready again after 0.6 s at the earliest. Same in `OnDestroy`. A glob that is flying goes on.

**`SlimeGlob`** (same file, its own GameObject, parent = the enemy's parent, so it outlives the Spitter). At the start it takes over, because the Spitter may be dead when it lands: `enemy.TouchDamage` (this has the night in it), `enemy.TouchElement`, the splash colours (`SlimeColour.splash`, or null for blue).
- Flight: a straight line from mouth to target plus an arc 1.6 tiles high, in whole pixels. Picture 1 while it rises and falls steeply, picture 0 in the middle. Sorting layer `Players`, order 150. Rotation in steps of 45 degrees, as in `GiantSlime.Glob`.
- Landing: circle destroyed, `Sfx.Play(Sound.Splat, 0.6f)`, `SlimeSplash.Show(target, (1.2, 0.8), 12, colours)`. Hero's feet inside the oval: `TakeDamage(damage * spitTimes, target, "spitting slime", element)`, without knockback. A dash goes through it.
- Then the puddle: `DangerZone` shape `Pool`, same place and size, order -51. `fill` and `alpha` over time exactly as in `GiantSlime.Hazards` (grows in 0.3 s, fades in the last 0.4 s). It hurts from 0.3 s on until 0.4 s before its end, inside 88% of its size: `TakeDamage(damage * puddleTimes, null, "spitting slime", element)`.
- `static float nextTick` for all puddles together: standing in two never hurts twice. Reset it in a `SubsystemRegistration` method, as `SlimeLife` does.
- Everything stops if `Player.Instance` is null, and he is not hurt while he is dead.

## 4. Prefabs and data: new `Editor/SpitterBuilder.cs`
Menu **Tools > OpenWorld > Build Spitters**. It can be run again without doing anything twice.
- Data `Prefabs/Enemy/slime_spitter.asset`: a copy of `slime_farm.asset` (so the same loot and level) with life 80, EXP 30 and the note "Keeps away and spits: SlimeSpit. Touch Damage is its touch; the spit and the puddle are shares of it." An existing one is left alone.
- Prefabs `slime_spitter`, `slime_spitter_green`, `slime_spitter_red`: variants of `slime_farm`, `slime_farm_green`, `slime_farm_red`. So collider, touch, aggro zone and `SlimeColour` (element, splash) come along.
  - Remove `EnemyWalk` and switch the `Animator` off. Add `SlimeSpit` with its frames, `DangerZone.mat` and spit pictures. First picture = `frames[0]`.
  - `HitFeedback.pauseWhileHit` = `SlimeSpit` and the `EnemyTouch` that is in it today. **Trap:** anything left in that list is switched ON again after every hit.
- **Placing**, in the two scenes as they are now. Do NOT rebuild the scenes:
  - `WorldMap`: in each of the 10 packs under `FarmPacks` the last slime becomes the Spitter of the same colour.
  - `DGrade`: in each of the 47 packs of five, the slime farthest from the pack's middle becomes a blue `slime_spitter`, object name `spitting slime` (the death screen shows it). The middles come from the same lines as in `DungeonBuilder.BuildThings`: take them out into one `static IEnumerable<(Vector2 at, int count)> Packs(DungeonPlan plan)` that both use.
  - Use `PrefabUtility.ReplacePrefabAssetOfPrefabInstance`, keep position, parent and (in `WorldMap`) the name. Afterwards fill `FarAsleep.monsters` again from the scene: no empty entries, 256 in all.
  - Never touch `FirstSlime` and `MoreSlimes` (the tutorial).
- `ClearingBuilder.Packs` and `DungeonBuilder.Pack` put the Spitter in the same places, so a later rebuild keeps them.

## 5. Tests and check
- New `Editor/Tests/SpitterTests.cs`: the three prefabs have the right data, element and weakness (as in `ResistTests`), no `EnemyWalk`, and `pauseWhileHit` without an empty entry; `WorldMap` has 10 Spitters, one in each pack, none in the tutorial groups; `DGrade` has 47 and `FarAsleep.monsters` has 256 without an empty one; every frame array is full.
- All edit-mode tests pass, **Check Content** is clean, the Console is clean.

## 6. With card 80 (elites)
Nothing in the Spitter is written for elites, and every number can be multiplied from outside.
- If card 80 is built already: use `enemy.WalkSpeed` instead of `data.walkSpeed`, and multiply `pause` by `enemy.TouchEvery / data.touchEvery`. The puff and the flight stay the same when Fast, so it stays fair. Set `bodySize` (0.56, 0.44) and `bodyMiddle` 0.03 in `slime_spitter.asset`, or Check Content complains.
- If not: use the data's values, and add those two lines to `Tools/Redesign/Elite_Enemies/BRIEF.md` under "With card 79".

## 7. Done when
1. Section 5 is done.
2. One short Play check on a test save, never the real saves, with a picture of each: a Spitter puffing with its circle, the glob in the air, the puddle; one in the clearing and one in the dungeon's dark. Life goes down by 21 at a hit and by 5 in the puddle (no armour). A hit during the puff removes the circle. It backs off when he comes near. Compare with `Concepts.gif`.
3. Updated: `ARCHITECTURE.md` (the enemies table and the line on the dungeon's slimes), `Tools/Where/guide.txt` (spitter, spit), card 79 in `Playtest_Cards.md` to Check, and the untested rest in `.claude/skills/temper/CHECKLIST.md`.
4. Committed in short plain lines, no co-author, not pushed.

## Do not touch
- `EnemyWalk`, `EnemyTouch`, `SkeletonFight`, `GiantSlime`, the normal slimes' prefabs and numbers, `LootRules`, `NightRules`, the loot tables.
- The tutorial slimes, Old Gulper's two small slimes, the E Rank dungeon, saves.
- `.unity`, `.prefab` and `.asset` files only through Unity.

## For the Temper checklist
- A Spitter behind a wall, in a doorway, backed into a corner; a spit that lands beside a wall
- Killed while the glob flies: it still lands and the puddle still ends; the zone left with a puddle on the floor; out by town portal and back
- Two or three Spitters at once in rooms with two packs; frame rate in the dungeon
- Dash through the landing; dying in a puddle ("Slain by a spitting slime"); nothing hurts him after that
- At night outside: 200 life, spit 42, puddle 10 each half second
- A red one against fire resistance: touch, spit and puddle all lower
- Playtest: is it noticed in time? Is running after it fun or tiring? Too many in the dungeon?

## What it changes in play (calculated, not played)
- A new hero has 200 life: ten spits kill him, or a hit and a whole puddle take about 46.
- He needs 0.16 s to walk out of the circle from its middle and has 1.1 s. Alone it is easy; it gets hard when the rest of the pack holds him.
- He walks at 3.8, it at 1: he always catches it.
- A full clear of the dungeon gives 470 more EXP before the level rule (5,590 instead of 5,120).
