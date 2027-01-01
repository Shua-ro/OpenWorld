# A tome that replaces the basic attack (card 78)

STATUS 2027-01-01: all picks are in, ready to build. Nothing built. All numbers below are calculated from the code, none was played.
Pictures: `Concepts.png` (`mock.py`), `Icons.png` (`icons.py`).

## Decided by the user, 2027-01-01
- **First build: Ember Cut (fire) and Bolt Step (lightning).** Ice and wind come later, once these feel good.
- **Ember Cut comes from the last slime in the clearing**, for everyone. This adds one step to the locked clearing script.
- **Bolt Step flashes to any enemy.** A small spark marks those that one hit kills. Killed within 1 s: ready again at once. Still alive after 1 s: 3 s wait.
- **Tome pictures:** from Google Flow with card 99's page, "Use both" (2027-01-01). 25x26 pixels, a little smaller than the old tomes. Bolt Step's contrast is 0.26, limit 0.25: accepted. Sources `Flow_Ember.png`, `Flow_Bolt.png`; `icons.py` cuts them.
- **Gear must match the tome:** "+% fire damage" lines on the sword or armour help Ember Cut, lightning lines help Bolt Step. Fire lines do nothing for Bolt Step, also on a fire sword.
- Earlier, on the card: fire is a bit larger than the normal attack and scales with fire damage.

## Decided here, not asked (the user may change them)
- The names Ember Cut and Bolt Step, the numbers, and the two books.
- A basic attack tome has its own element, and its hits are of that element whatever the sword is. So "+% fire damage" lines count with Ember Cut without paying the smith, and the sword's own element does nothing for these hits. The sword's element still counts for the plain swing and the three older skills.
- Bolt Step is sold by Elda for 4 silver (400), like her other two skill tomes.
- Picked up with the Basic attack spot empty, Ember Cut goes straight into the spot. Only for basic attack tomes.
- Both also fit on the hotbar.

## The numbers
| | Ember Cut | Bolt Step | Plain sword |
|---|---|---|---|
| Element | fire | lightning | the sword's |
| Damage | 1x | 1.5x, one enemy | 1x |
| Reach | 1.5 tiles, 80 degrees to each side | flash up to 5 tiles | about 1 tile |
| Ready | always, as fast as the sword | kill: at once. Else 1 s + 3 s | always |
| With Heavy | 1.4x, swings 30% slower | 2.1x, 1 s + 3.9 s | - |

- **Heavy on a tome without a wait:** "30% longer until ready" becomes "30% slower swing". That is the same trade as on every other skill, about 8% more damage over time. Without this rule Heavy would be +40% for nothing.
- Rusty sword (10), no points: a hit is 24, a slime has 100. So Bolt Step is a finisher early, and it chains through packs once gear is better. Steel Sword (20) with 5 Strength: 1.5x is 115, one hit for a slime.

## Later, NOT in this build (on the board)
- **Icicles:** three icicles, 4 tiles, 0.8x, one enemy takes one.
- **Twin Gale:** two quick cuts of 0.5x while walking at full speed.

## Together with the other cards
- **Card 83, Heavy:** built. Section 3 below is the only new rule.
- **Card 84, resistance:** build it FIRST. It may let enemies resist one element, so both cards need a hit to carry its element. Use what 84 built in `PlayerSkills.Hit` and `PlayerStats`; do not add a second way. Its brief has all of section 1 (optional element, `DamageAs`, `NormalHit`) in its section 4, so section 1 here should only need checking. Read `Tools/Redesign/Resistance/BRIEF.md` before starting.
- If enemies resist fire, Ember Cut is weak against them. That is intended: he swaps the tome.

---
# BUILD BRIEF for Sonnet
Before starting: card 84 finished, Unity free, and the memory note `unity-automation.md` read. Line numbers are from 2027-01-01 and may have moved.

## 1. A hit has an element: `PlayerSkills.cs`, `PlayerStats.cs`
- `Hit` and `SkillHit` get an optional `Element? element = null`. Null = `stats.HitElement(gear)`, as today. So nothing changes for the sword, the three older tomes, Riposte and Cutting Dash.
- `PlayerStats`: `DamageMultiplier` takes the element instead of asking `HitElement` itself. Add `DamageAs(Element)` and the same with boss damage. `Damage` and `DamageToBoss` stay, for the gear's element.
- Move the sum of a normal hit (no crit, no burst, with Executioner, boss damage, Slipstream, resistance) out of `Hit` into one method `NormalHit(Health enemy, float multiplier, Element? element)` that `Hit` itself uses. Bolt Step's mark asks the same method, so mark and hit can never disagree.

## 2. `Tome.cs`: three new things
- `public Element? element;` null = the sword's.
- `public bool basic;` made for the Basic attack spot.
- `public virtual bool CanStart => true;` `BasicAttack.ReadyTome` returns null when it is false, so the sword swings. Ember Cut: true. Bolt Step: there is a target.
- `SkillCaster.Strike` and `HitAround` pass `tome.element` on.
- `SkillCaster.CooldownShare` divides by the wait: with 0 that is NaN. Return 0 when `SecondsLeft` is 0.
- Words: a tome without a wait shows "Always ready" in `ItemTooltip.FillTome` and `FillPutting` instead of "Ready again after 0 s". With Heavy: "Swings 30% slower" in red.

## 3. Ember Cut: new `Player/Tomes/EmberCut.cs`
It must be a real basic attack, not a skill swing. `SwingSkill` is the wrong door: it makes him immune to being pushed (`InSkill`), plays the heavy sound and skips Third Strike.
- `SwordAttack.Begin` gets one more optional argument, a small class `BasicCut { Element element; float reach, halfAngle, times, slower; Color32 color; }`. With it:
  - `IsSkill` stays false: he is pushed by hits as with the sword.
  - `swingSpeed` is divided by `slower` (`Wait` of the copy: 1, or 1.3 with Heavy).
  - In `Strike()`: `StartSwing()` is called as for the sword, so Third Strike counts and its sound plays. The hitbox stays off and `hitSteps = 1`, as for a skill. Then everything within `reach` and `halfAngle` is hit once, with `swingBonus * times` and the element. Reuse the search in `HitAround`.
  - A dash before the cut cancels it, as for the sword.
- `PlayerMovement.BasicStrike`: a tome with a `BasicCut` starts under `CanSwing()` and goes to `StartSwing`. From the hotbar it does the same.
- `Used(this)` with cooldown 0: harmless after the guard in section 2.
- **Picture:** a second `SwordSlashVfx`, outer radius 44 pixels, thickness 15, arc 160 degrees. Its texture is a fixed 64: make the size a constructor argument, 96 for this one. Colour (238, 110, 32); `Recolor` makes the lighter and darker tones. About 6 small sparks along the edge through `hero.Fx`, and a soft orange light of 3 tiles for 0.12 s. No screen shake: it happens 2.5 times a second.
- A crit still turns it gold: `TintSlash` must reach whichever slash is showing.

## 4. Bolt Step: new `Player/Tomes/BoltStep.cs`
- **Target:** a living enemy body (`PlayerSkills.EnemyBody`) at most 5 tiles from him and at most 2 tiles from the mouse, the one nearest the mouse. The way must be free of walls: `rb.Cast` toward it, only non-enemy solids block. A second enemy in between does not. Search at most once a frame and keep the answer.
- No target: from the Basic attack spot the sword swings. From the hotbar: `Refuse("No enemy near")`.
- **Flash:** a new `PlayerMovement.Flash(Vector2 to, float seconds, Action arrived)`, 0.08 s, moved in FixedUpdate like the dash. It uses no dash charge, starts no dash cooldown and never triggers Cutting Dash or Slipstream. He ends 0.3 tiles before the enemy's edge (`KeepAway`), facing it. Nothing hurts him during the flash and 0.1 s after.
- He may not do it while pushed, dashing or swinging (`CanUseSkill`). Death, a story scene or another zone stops it (`Tome.Stop`): he stays where he is, no hit.
- **Arrival:** one `Strike`, 1.5 x `Power`, lightning, then at least 0.25 s before the next flash, so a chain can be seen and steered.
- **Ready again:** on arrival set the wait to `1 + 3 * Wait` seconds. Watch the target for 1 s: dead by anything, also by the sword, means ready at once. A destroyed target counts as dead. The bar counts down from 4; that is honest, so leave it.
- Tooltip: "Flash to an enemy near the mouse,\n5 tiles: {1.5}x a normal swing". Row: "Kills it within 1 s" / "ready at once". Row: "Otherwise" / "3 s".
- **The mark:** while Bolt Step lies in the Basic attack spot or on the bar AND is ready, every enemy within 5 tiles whose life is at most `NormalHit` gets a small yellow bolt over its head, 5 x 11 pixels, colour (255, 226, 90) with a dark edge. One pool of sprites, at most 12, no new object per enemy. Checked 10 times a second, not every frame.
- **Picture:** a zigzag from start to end, 3 pixels wide, (255, 222, 84) with a white core and (196, 120, 20) edge, gone in 0.15 s; one see-through yellow copy of him at the start, same time; `Spark` on the enemy comes from `Strike`. Sounds: `Sound.Dash` at the start, the hit's own at the end.

## 5. The clearing: `ClearingScene.cs`, `ClearingBuilder.cs`
- An `ItemPickup` with `onceId` "ClearingTome" and Ember Cut stands switched off in the scene, near the three slimes. Add only this one object, through Unity. Do not run the whole Build Clearing over the scene: check the user's changes first.
- When `Clearing_Slimes` is set and it isn't taken: switch it on and `HopFrom` the place where the last slime died (remember it each frame). After loading a save it simply lies at its place. It is a scene object and not a dropped item, so it is never saved twice.
- It may not be behind a wall or under the hero: lands 1 to 2 tiles from him on free ground.
- Order: last slime, tome hops out, blue screen as today, then the tips:
  1. "Walk up to the book to pick it up", until it is taken. Before "Level up! Spend your points".
  2. After taking it: attack key, "Ember Cut is your attack now", until he has attacked once or 6 s are over. Flag `Tip_Tome`.
- He can't miss it: if he uses the warp stone without it, `UseStone` puts it in his bag or spot silently and sets `Taken_ClearingTome`.
- The stone still lights after his skill point, as today. The new flag is not a condition of any story part.
- `Clearing_Script.md` part 5: one line, "The last slime drops the tome Ember Cut (user, 2027-01-01)". Change nothing else in it.

## 6. Picking up, spot and Stats tab
- `PlayerInteractor.PickUp`: a tome with `basic`, and the Basic attack spot empty: into the spot instead of the bag. Everything else as today.
- The spot's hint text stays.
- **Stats tab:** Damage, Attacks/sec and Damage/sec are about the basic attack. With Ember Cut in the spot use its element, its `Power` and its slower swing. With Bolt Step show the sword's. Refresh when the spot changes. `CharacterStatsView` line 173 names the element: same source.
- `ItemTooltip` line 266 and `CraftScreen` line 473 grey out lines of an element that does nothing. A line now counts if it fits the sword's element OR the element of the tome in the Basic attack spot.

## 7. Items and shop
- Art: `TomeEmberCut.png` and `TomeBoltStep.png` from this folder to `Art/Items/Tomes/`, import settings of `TomeWhirlwind.png`.
- Prefabs: copy `TomeWhirlwind.prefab` twice through Unity. Item names `TomeEmberCut`, `TomeBoltStep` (in saves, never rename), display names `Ember Cut`, `Bolt Step`, **Is Tome on**.
- `Tome.Make`: both added at the end.
- `Trade.Elda`: `new("TomeBoltStep", 0, 400)` after `TomeWhirlwind`. Ember Cut is not for sale.

## 8. Also
- Tests: new `BasicTomeTests`: an element passed to a hit makes only the matching lines count, and null gives the same numbers as before; `NormalHit` equals a real hit without crit; Heavy on Ember Cut is 1.4 and 1.3 slower; Bolt Step waits 4 s, 4.9 with Heavy; the spot takes a basic tome only when empty. `TradeTests`: 8 wares.
- `ARCHITECTURE.md`, "How to add", the line for a skill tome: say what `basic`, `element` and `CanStart` are for. `Skills_Draft.md`: both tomes under "Built", Icicles and Twin Gale under "Ideas".
- `.claude/skills/temper/CHECKLIST.md`: a short part "Basic attack tomes (card 78)" with what was not tried.

## Done when
1. Check Content has no errors and all edit-mode tests pass.
2. Seen in Unity with a test save, never the real saves: a new game up to the warp stone, with the tome dropping, going into the spot and both tips. Also once without picking it up.
3. Ember Cut hits a slime at 1.4 tiles that the sword misses, kills as fast as the sword on one enemy, and he is still pushed when hit.
4. Third Strike works with Ember Cut. Holding the attack button repeats it.
5. Bolt Step: a marked slime dies and the next flash is ready; an unmarked one starts the count, the sword swings meanwhile, and killing it within 1 s clears the count. It never goes through a wall.
6. With no enemy near the mouse the sword swings as always.
7. Heavy in each of them does what the table says.
8. Save and load: the tome is still in the spot.
9. Pictures of both attacks beside `Concepts.png`, for the user.
10. Card 78 says what was not tested. Commit: one short line, no co-author, no push.

## Watch when played
- Bolt Step among the 92 slimes of Old Gulper's dungeon: about 3 kills a second when every slime is marked. If it is too much, raise the 0.25 s between flashes first.
- Whether anyone still uses the plain sword after the clearing. Ember Cut is better in every way except for a sword with another element, which is what a first tome is for.
