# Nights: harder enemies, better drops (card 82)

STATUS 2027-01-01: all picks are in, ready to build. Nothing built. The user: at night drops are better, but enemies are 5 times as hard. All numbers below are calculated from the files, not played.

## Decided by the user, 2027-01-01
- **How hard:** "5x in total": life x2.5 and damage x2. 2.5 x 2 = 5, so a fight costs 5 times as much.
- **Where:** "Outside only". Today that is the slime packs around the clearing (`WorldMap`). Dungeons and every boss are the same at any hour.
- **Story nights stay normal:** while `Story.Night` holds, nothing changes. The first fight in the clearing is one.
- **Drops:** "Better stones and materials": the same number of stones, better grades, twice the materials.

## Decided here, not asked (the user may change them)
- EXP is the same as by day: the night pays in loot.
- Walking speed, knockback and the pause between two hits stay the same.
- Night is from 20:30 to 5:30 (`DayClock.Dark` above 0.5), when the time box shows the moon. That is about 11 of the 30 real minutes of a day.
- No new look for the enemies. The darkness, the moon and one tip the first time say it.

## The numbers
| Outside | Life by day | At night | Hit by day | At night |
|---|---|---|---|---|
| Slime, farm slime | 100 | 250 | 15 | 30 |
| Large slime | 350 | 875 | 30 | 60 |

A new hero has 200 life: a large slime needs 4 hits at night, 7 by day (without armour and healing).

| Drop, per kill | By day | At night |
|---|---|---|
| The stone row of the table | 50% | 50% |
| Its grade F / E / D | 93 / 6.5 / 0.5 | 82 / 16.5 / 1.5 |
| An E stone | 1 in 31 | 1 in 12 |
| A D stone | 1 in 400 | 1 in 133 |
| Slime Core | 6% | 12% |
| Slime Gel | 25% | 50% |
| Healing Moss | 8% | 16% |
| Nothing at all | 20% | 6% |

Why 6%: by day about 12% of kills get an F stone only because nothing else fell (`Loot.FillChance`). At night materials fall twice as often, so without a lower number there would be FEWER stones than by day. 6% keeps the total at about 62%, which is what "the same number of stones" promised.

---
# BUILD BRIEF for Sonnet
Before starting: Unity free, and the memory note `unity-automation.md` read. No new art, no scene edits, nothing in the save file.

## 1. Rules: new `Scripts/Enemies/NightRules.cs`
A static class, every number behind the night in one place:
- `Life = 2.5f`, `Damage = 2f`, `Materials = 2f`, `Nothing = 6f`, and the night's `Stones` (F 82, E 16.5, D 1.5), same shape as `LootRules.Stones`.
- `IsWild(string zone)`: `DayClock.Dark > 0.5f && !Story.Night`, and the place is marked outside.
- `PlaceData`: new tick `wildAtNight` ("Outside: at night its enemies are harder and drop better things"). Set it on `Resources/Places/WorldMap` only, through Unity. A new outdoor place only needs this tick.

`Story.Night` goes through every story part, so ask `IsWild` once for all enemies (kept for the frame, or about twice a second), not once per enemy.

## 2. Enemies: `Enemy.cs`
- `public bool AtNight { get; private set; }`, `public float TouchDamage => data.touchDamage * (AtNight ? NightRules.Damage : 1f)`.
- Never write into `data`: it is the shared file in the project.
- An enemy changes over only while it is at full life and alive, both at dusk and at dawn. One that is already hurt stays as it is until it dies or the zone is left. So nobody's bar jumps in a fight, and a harder enemy always pays the night's drops.
- Changing over: `Health.SetMaxHealth(data.life * ..., keepShare: true)`.
- Check in `Update`, not only in `Awake`: a loaded game sets the clock after the zone is there. Use the enemy's own scene name (`gameObject.scene.name`) as the zone.
- Never for `data.isBoss`.
- `EnemyTouch` line 40: `enemy.TouchDamage` instead of `enemy.data.touchDamage`.
- `SkeletonFight.Hurt` takes an `EnemyData`. Skeletons only stand in dungeons, so leave it. Write in the `wildAtNight` tooltip that skeletons need it first if they ever stand outside.

## 3. Drops: `Loot.cs`, `LootTable.cs`
- `Loot.Roll(..., bool night = false)`; `Enemy.OnDied` passes `AtNight`. Boss calls stay as they are.
- At night: materials (rows that are not mana stones) x `NightRules.Materials`, stones from `NightRules.Stones`, and `NightRules.Nothing` instead of `LootRules.Nothing`. `EmptyIn` and `FillChance` need the same `night`, or the fill is worked out from the day's chances.
- The Unique's chance and fixed stone rows never change at night. Stone find works as by day.
- With `night: false` everything must come out exactly as today.

## 4. Telling the player
Once per save, the first time he is in such a place on a wild night: `TipBox.Show(null, "Night: monsters are stronger and drop better loot")` for about 6 seconds, flag `Tip_Night`. Not in a talk, a story scene, a menu or while another tip shows (`TipBox.Current`).

## 5. Also
- `LootSimulation`: a second block for slimes at night.
- Tests (`LootTests`, or a new `NightTests`): the night's chances as in the table above; total stones at night about as many as by day; the day unchanged; `IsWild` false by day, false while the story holds the night, false in `DGrade`. Put clock and flags back afterwards, as `DateTests` does.
- `Loot_Proposal.md`: one line under "Randomness". `ARCHITECTURE.md`: one line each at Enemies, What enemies drop, and A place.
- `.claude/skills/temper/CHECKLIST.md`: a short "Nights (card 82)" part with what was not tried.

## Done when
1. Check Content has no errors and all edit-mode tests pass.
2. Seen in Unity in the clearing with a test save, never the real saves: a farm slime has 100 life by day and 250 at night, and hits for 15 and 30 (no armour); a hurt one does not change at dusk; an unhurt one does.
3. At 21:00 in `DGrade` a slime still has 100 life.
4. New game: the three slimes of the first fight have their day numbers.
5. The tip shows once and not again after loading.
6. Card 82 says what was not tested. Commit: one short line, no co-author, no push.

## Watch when played
Whether packs of farm slimes at night are too much for levels 2 to 4, and whether the night now beats a dungeon run for D stones (Old Gulper: 12% a win). Every number to change is in `NightRules`.
