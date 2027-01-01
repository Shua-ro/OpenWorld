# Elite enemies (card 80)

STATUS 2027-01-01: all picks are in, ready to build. Nothing built.
Pictures (made by `mock.py`): `D_Edge_And_Body.png` (picked; at its right edge two red slimes, to see that their own colour stays readable). `A_One_Gold.png`, `B_Colour_Per_Twist.png` and `C_Glowing_Body.png` were not picked. The game's pictures are in `cut/` (made by `art.py`).

## Decided by the user, 2027-01-01
- Look D, B and C together: a coloured edge and light on the floor, and a light tint on the body, weak enough that a slime's own colour (its element) still shows. Green = fast, orange = explodes, pale blue = shielded. (Picked last, after B in the chat and C on the dashboard.)
- 1 enemy in 60 is an elite: about 4 in each dungeon, 1 on the road.
- Loot: always one E stone on top of the enemy's normal loot, and in 5% also a D stone.
- Shield: a bubble that breaks after 5 hits. Every hit counts as one, strong or weak. Once broken it stays broken.
- Explosion: when it dies. A red circle fills for about a second, then it bursts. It also hurts other monsters.

## Defaults, not asked
- One twist each, all three equally often. 2.5 times the life, 3 times the EXP. Its own hits are not stronger.
- Never an elite: bosses, what a boss calls or splits into, the two tutorial slime groups of the clearing, anything that drops nothing.
- No name, no tip, no sound of its own when it appears, no mark on the minimap.

## How it is today (read from the code)
- `TownPortal.Loaded(scene)` runs once for each zone, before anything moves, and lists every enemy outside a boss room (`here`), also those switched off. A trip through the town portal must bring the same elites back, or he could go in and out until there are more.
- `Health.Awake` and `Enemy.Update` (night) both set life from `data.life`. `EnemyData` is shared by every enemy of the kind: never write into it.
- `HitFeedback` and `DungeonLook` collect an enemy's SpriteRenderers. `HitFeedback` does it in Awake, `DungeonLook` only takes those with a `Sprite-Lit` material.

---
# BUILD BRIEF for Sonnet (`claude-sonnet-5-6`)
Before starting: Unity free. Read the memory note `unity-automation.md`. Card 79 (new slimes) may be built before or after: nothing here depends on it.

## 1. Numbers and the choice: new `Scripts/Enemies/Elites.cs` (static)
- `enum Twist { None, Fast, Burst, Shield }`.
- `OneIn = 60`, `Life = 2.5f`, `Exp = 3`, `DStone = 5f` (percent).
- Fast: `Speed = 2.2f`, `Pause = 0.6f`. Shield: `ShieldHits = 5`. Burst: `Fuse = 1f`, `BurstArea = (1.6, 1.05)` tiles (half size), `BurstDamage = 1.5f`, `BurstPush = 9f`.
- Colours: Fast (190, 255, 90), Burst (255, 110, 40), Shield (150, 215, 255).
- `Twist Of(int seed, string key)`: always the same answer for the same two. FNV-1a over the characters of `seed + " " + key`, then mix: `v ^= v>>16; v *= 0x85ebca6b; v ^= v>>13; v *= 0xc2b2ae35; v ^= v>>16` (uint). `v % OneIn != 0` is None, else twist number `1 + v / OneIn % 3`. Not `string.GetHashCode`, and not the mix left out: both give wrong shares. Checked in Python over 3,000 dungeons of 256: 4.2 each, the three twists equal, 1 dungeon in 85 without any.
- `bool CanBe(Enemy e)`: not `data.isBoss`, not `data.dropsNothing`, no `EnemyGroup` above it (`GetComponentInParent<EnemyGroup>(true)`).
- `Seed`: this visit's number.

`TownPortal`:
- `PortalTrip` (`Core/SaveFiles.cs`) gets `public int elites;`. `Enter` writes `Elites.Seed` into it.
- `Loaded`: `Elites.Seed` = `Trip.elites` when `CameBack`, else a new random number. Read it BEFORE `Trip = null`. At the end, after the dead ones are out: for every `Enemy` in `here` that `CanBe`, `enemy.MakeElite(Elites.Of(Elites.Seed, key))`.
- Do not rename an elite's GameObject: the name is its key.

## 2. `Enemy.cs`
- `public Twist Twist { get; private set; }`.
- `FullLife` = `data.life` x night x elite. `Exp` = `data.exp` x elite. `WalkSpeed` and `TouchEvery` = the data's, times `Speed` / `Pause` when Fast.
- `MakeElite(Twist)`: None does nothing. Sets the twist, adds the component `Elite`. If Awake has already run: `health.SetMaxHealth(FullLife, keepShare: true)` and `health.expWhenKilled = Exp`. If not (farm packs are switched off), `Health.Awake` does it.
- `Health.Awake` takes `enemy.FullLife` and `enemy.Exp` instead of the data's. `Enemy.Update` uses `FullLife` after setting `AtNight`.
- `OnDied`: `Loot.Roll(...)` as today, and for an elite the list of `Loot.ForElite(PlayerStats.StoneFind)` put in front. One `Scatter` call for both.
- `EnemyWalk`: `enemy.WalkSpeed`. `EnemyTouch`: `enemy.TouchEvery` (2 places). `SkeletonFight`: `enemy.WalkSpeed` (FixedUpdate), `enemy.TouchEvery` (pause after a strike), and the walking pictures 1.5 times as quick when Fast. The wind-up of an attack stays the same, so it stays fair to dodge. In `EnemyWalk` also `anim.speed = 1.5f` when Fast.

`Loot.ForElite(float stoneFind)` (`Items/Loot.cs`): one E stone, and with `Chance(Elites.DStone * (1 + stoneFind))` one D stone, D first. `LootRules` and the tables stay as they are.

## 3. The twist and the look: new `Scripts/Enemies/Elite.cs`
One component, added by `MakeElite`. Everything is made in `Start`, so after `HitFeedback.Awake`. `[DefaultExecutionOrder(110)]`: `SlimeLife` (100) changes the slime's picture in LateUpdate, and the edge has to copy it after that.

**Files it needs.** New ScriptableObject `EliteLook` in `Resources/EliteLook.asset` (loaded once): materials `flat`, `plain` (Unity's `Sprite-Unlit-Default`), `glow` (`Art/VFX/PlainGlow.mat`), `danger` (`Art/VFX/DangerZone.mat`), the bubbles and the lights.
- Copy `cut/*.png` to `Art/VFX/Elite/`. Import: 32 pixels per unit, Point, no compression, Full Rect, pivot centre. `Bubble_n` is cut into 3 pictures of equal width.
- New `Art/VFX/Flat.shader` and `Flat.mat`: a copy of `PlainGlow.shader` with `Blend SrcAlpha OneMinusSrcAlpha`, and the fragment is `clip(shape.a - 0.8); return i.color;`. Not `Silhouette`: that one ignores the renderer's own colour.
- `EnemyData` gets `Vector2 bodySize` and `float bodyMiddle` (height of its middle above the root), in tiles. Measured by `art.py`:

| Data file | bodySize | bodyMiddle | Bubble and light |
|---|---|---|---|
| `slime`, `slime_farm` | 0.50 x 0.41 | 0.02 | 1 |
| `slime_large` | 0.80 x 0.65 | 0.03 | 2 |
| `skeleton_warrior` | 1.09 x 1.28 | -0.23 | 3 |
| `skeleton_archer` | 1.00 x 1.22 | -0.27 | 3 |
| `skeleton_mage` | 1.06 x 1.38 | -0.19 | 3 |
| `skeleton_giant` | 1.72 x 2.47 | -0.27 | 4 |

- The number is not stored: take the smallest bubble that is at least 8 pixels wider and higher than the body, else 4. Set the two fields through Unity, and in `SkeletonBuilder` too, or a rebuild loses them. The skeletons' pictures have their own pivot: check in Unity that the bubble sits around the body, and correct `bodyMiddle` if not.

**The glow, for all three**
- Edge: 4 SpriteRenderers "Edge", material `flat`, the twist's colour, one game pixel (1/32 tile in the world, so divide by the scale) left, right, up and down. Order = body - 1, same layer. In LateUpdate they copy the body's `sprite`, `flipX` and `enabled`. The body is the first SpriteRenderer that is not "Shadow" or "InTheDark".
- Tint: one SpriteRenderer "Tint" exactly over the body, material `flat`, the twist's colour with alpha 0.25, order = body + 2 (`InTheDark` is + 1), same layer. It copies the body like the edges do. Do not change the body's own colour or material: `HitFeedback` puts those back after every flash.
- Light on the floor: `Light_n`, material `glow`, the colour with alpha 0.3, middle at the body's feet, layer `FrontObjects` as in `DungeonLook.cs:155`. Over the floor, under every figure. NOT a child of the enemy: its `SortingGroup` (layer Players) would lift the light over the figures behind it. Parent = the enemy's parent; it follows in LateUpdate, is hidden in OnDisable, shown in OnEnable (`FarAsleep` switches far enemies off) and destroyed in OnDestroy.
- Everything made here is scaled back to 1 (large slimes have scale 1.6), or its pixels are too big.

**Fast**: an `AfterimageTrail` on the body's object, tint green with alpha 0.5, `Play(0.1f)` while it moves. `AfterimageTrail` gets an optional `public Material look` (null = as today); here `flat`.

**Burst**
- Alive: 5 embers of one or two pixels (material `flat`, colours of `BossFx.Embers`) rise from it at 0.5 tiles a second for 0.8 s, and the edge's alpha goes between 0.6 and 1 every 1.2 s.
- When `Health.Died` comes: a new object "Elite Burst" with its own small script (`EliteBurst`, same file), parent = the enemy's parent, at its feet. It takes over `enemy.TouchDamage x BurstDamage`, `TouchElement`, `data.life` and the name, because the enemy is destroyed.
- It shows `DangerZone.Make(parent, danger, Oval, feet, BurstArea, -50)`, `fill` from 0 to 1 in `Fuse` seconds, with `Sound.BossWarn` at the start. Then `Sound.BossBurst`, `CameraFollow.Shake(0.12f, 0.2f)`, and bits: `SlimeSplash.Show(feet, (2.6, 1.8), 22, BossFx.Embers)`.
- The hero is hit if his feet are in the oval (the test of `SkeletonFight.InArea`): `TakeDamage`, and if it landed `ApplyKnockback` away from the middle with `BurstPush`. A dash goes through it.
- Every other enemy (tag `Enemy`, not a boss) with its feet in the oval takes `data.life` of the one that burst: an ordinary one of the same kind dies. He gets their EXP and loot as usual. Another exploding elite killed by it starts its own circle.

**Shield**
- `health.Defence = (amount, element) => ...`: while the bubble holds, count one and return 0 (`TakeDamage` then returns false, so no damage, hop, crit or life steal). The fifth hit breaks it and does no damage itself. Then `Defence = null`.
- Bubble: `Bubble_n`, material `plain` (`flat` would cut off the see-through middle), pale blue, order = body + 3 (over the tint), a child of the enemy. Picture 1 whole, 2 after 2 hits, 3 after 4 hits.
- Each hit: `PixelFx.Star` at the bubble's edge towards the hero, and `Sound.Steel`. Breaking: `SlimeSplash.Show` in three pale blues, and `Sound.StoneCut`. The blue edge, tint and light stay, so it is still seen as an elite.
- `Enemy.Shielded`: true while it holds. `Tomes/BoltStep.cs:136` must not mark a shielded one as a sure kill.

## 4. Checks, tests, a tool
- `ContentCheck.Enemies`: an enemy that can be an elite (not boss, not `dropsNothing`) without `bodySize` is a mistake. This also catches the new slimes of card 79.
- New `EliteTests`: `Of` gives the same answer twice; over 60,000 keys 1 in 60 within 10%, each twist a third within 10%; `CanBe` says no to a boss, to one that drops nothing and to one in an `EnemyGroup`; `ForElite` always has one E stone, a D stone in 5% (40,000 rolls), 7.5% with 50% stone find; an elite has 2.5 times the life by day, 2.5 x 2.5 at night, 3 times the EXP, and the shared data file is unchanged; four hits on a shield leave full life, the fifth too, the sixth hurts; `PortalTrip.elites` survives save and load.
- Menu **Tools > OpenWorld > Test > Elite**, with Fast, Burst and Shield: makes the enemy nearest to the hero one (Play mode only).

## 5. Done when
- All edit-mode tests pass, Check Content is clean, the Console is clean.
- One short Play check on a test save, with the menu: a fast, an exploding and a shielded one in the Gulper dungeon, and one skeleton in the E Rank Gate. Picture of each, beside `D_Edge_And_Body.png`. One kill of each: loot, EXP, the burst.
- Updated: `ARCHITECTURE.md` (enemies; "How to add" an enemy: set `bodySize`, and a new way to walk or fight asks `enemy.WalkSpeed` and `enemy.TouchEvery`, not the data), `Loot_Proposal.md` (a row in Randomness: "Elite, 1 enemy in 60: 1 E stone, D stone 5%, on top of its own loot"), `Tools/Where/guide.txt`, card 80 in `Playtest_Cards.md`, and the untested rest in `.claude/skills/temper/CHECKLIST.md`.

## With card 79 (the special slimes are built)
Nothing here is written for elites, and every number can be multiplied from outside.
- `enemy.WalkSpeed` instead of `data.walkSpeed`, and both `pause` values times `enemy.TouchEvery / data.touchEvery`. Warnings, flight and the dash itself stay the same when Fast, so they stay fair. Set in the data, or Check Content complains:

| | bodySize | bodyMiddle |
|---|---|---|
| Spitter | 0.56 x 0.44 | 0.03 |
| Dasher | 0.56 x 0.33 | -0.03 |
| Splitter | 0.78 x 0.41 | 0.02 |
| Sticky | 0.69 x 0.25 | -0.06 |

- Card 79 was built first: change `SlimeMoves.FixedUpdate` (`walkSpeed`) and the `pause` lines in `SlimeSpit` and `SlimeDash` here.
- The small ones drop nothing, so they are never elites. An elite Splitter still splits into two ordinary small ones.

## Do not touch
- The numbers in `LootRules`, `NightRules` and the loot tables. The bosses. Scenes: elites are chosen while playing, nothing is placed.
- Saves: tests never use the real ones.

## For the Temper checklist
- Elites in the farm packs and at night (a large slime then has 2,188 life); out by town portal and back: the same elites, the dead ones stay away
- Edge, tint and light on grass by day and at night, at a torch; are a red, a green and a blue slime still told apart under each tint; the pale hit flash under the tint; a fast archer or mage that backs off; a shielded giant
- A burst beside a wall, in a doorway, in a crowd, two bursts in a row, while he dies, while he leaves the zone
- Every tome, Whirlwind, Riposte and Bolt Step on a shield
- Frame rate with a full screen of slimes and a fast elite

## What it changes in play (calculated, not played)
- A full Gulper dungeon: about 4 elites, so about 12.6 E stones instead of 8.3, and 0.85 D stones instead of 0.64.
- Life by day: slime 250, large slime 875, warrior 750, mage 450, archer 500, giant 2,250. At about 120 damage a second the giant takes 19 seconds.
- Fast: slime 2.2 tiles a second, warrior 3.3, giant 1.8. The hero walks at 3.8, so he can always get away.
- The burst before armour and resistance: slime 23, large slime 45, warrior 33, archer 60, mage 90 (fire), giant 105. Night doubles it, outside only. The circle is 1.6 tiles to the side: half a second of walking.
- For the playtest: are 4 in a dungeon enough to notice? Is the giant too long a fight?
