# Game feel: progress
**BUILT 2026-12-24: set MEDIUM, as the user chose.** Committed locally, not pushed. How it works: ARCHITECTURE.md, "Movement and controls". Reasons: `PROPOSAL.md`.

**Compare while playing:** press Play, then the Unity menu Tools > OpenWorld > Feel > Now / Soft / Medium / Strong. Works at once on the running hero; the tick shows which one is on. Back to Medium when Play stops or at the title screen.

## Different from the brief
- **The research had the hero's size wrong** (only Ashford shows him at size 1, everywhere else 1.5): see the correction in `PROPOSAL.md`. On the road medium is slower by body size than was said. If it feels too slow, try Soft.
- **The dash really covered about 0.6 tiles more than its number** (he slid on): about 4 tiles instead of 3.5. The new sets stop exactly (`dashStopsExactly`); "Now" keeps the slide.
- The swing clips were not changed: the code shows their pictures by its own times, so the sets can be switched while playing. Down and Up use pictures 2 and 3 as wind-up.
- Cutting Dash: 150 / 175 / 200 / 225% in the four sets; the text in the skill tree always says 200%.
- The crit freeze is divided by attack speed in "Now" too, so with much attack speed it is a few thousandths of a second shorter than it was.
- Speeds are tiles a second at every hero size, as before. Only the story walks in Elda's shop were made faster for the bigger size, not his own walking.

## Tested in Play, on copies of the saves (measured by a script, since removed)
- All four sets: walk, sprint, standing still, leg speed, swings a second, damage and the stats page. Dash 3.87 / 2.90 / 2.40 / 2.00 tiles.
- Medium swing: no damage in the wind-up, a dash cancels it, one freeze when two slimes are hit, the step never walks him into a slime and stops at a wall. Full attack speed gives 3.5 hits a second. Works at 8 frames a second too.
- Cutting Dash does 200%. The menu switches the running hero.
- Elda's shop: size 1.5, same speeds, sword and dash work, he stays in the room; size 1 again in Ashford, 1.5 on the road.
- Old saves load. Ashford parts 1 to 8 run through with normal walking.
- Boss, 0.25 s to react, then a dash: jump and spit escaped in all three directions, rush upwards, in Medium, Strong and Now (Soft lies between and was not run). Standing still in the jump gets hit. Not measured: with extra slimes, or beside a wall.
- A new game in the clearing: he wakes, the tips come, three slimes by sword (14 swings, 9 s), the blue screen comes.
- Pictures from the game: `Swing_In_Game.png`.

## Open tests (by hand)
- The feel itself: swing, step, freeze, dash.
- Footsteps by ear: one sound per step, walking and sprinting.
- The other sword skills (Riposte, Third Strike, Twin Dash and so on): not tried one by one.
- The whole game with real loot: is ordinary fighting too easy or too hard with x2.4 a swing?

## Seen, not changed
- For Up and Down the white slash changes side every swing while the sword always sweeps the same way. Slower swings make it easier to notice. One line in `SwordSlashVfx`.
