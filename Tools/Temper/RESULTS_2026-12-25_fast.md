# Fast Temper results, 2026-12-25 (22:30 to 22:50)
Skill tomes, first-try rewards with affinity and titles, and Old Gulper's three-phase fight. Played in the Unity editor by a script with real key presses, on made-up saves in a temporary folder. The real saves were not used.
The boss was killed, and the hero too, by script damage; the hero was mostly invulnerable. So nobody has played a fair fight by hand here.
`CHECKLIST.md` was not edited.

## Fixed
- **Old Gulper could be killed in his sleep.** Crescent Wave reached him from the open door and he never woke up; that would even have given the first-try prize. Now nothing hurts him while he sleeps and the hero is not properly inside. (`BossRoom.cs`)
- **A wave from just inside the room started the fight with the hero still at the door.** Now it starts when he walks in. (`BossRoom.cs`)
- **A wave in the air outlived the hero:** it flew on after he came back and hurt the new sleeping boss. Now it is gone when he dies. (`SlashWave.cs`)
- **Crescent Wave cast right at a wall started inside the wall.** Now it breaks at the wall. (`SlashWave.cs`)
- **Old Gulper woke up again after winning, closing the game in his room and loading.** Now he stays beaten until the hero leaves the dungeon; then a new one sleeps there, as before. Saves made before this fix, after a win: he wakes up once more. (`BossRoom.cs`, story flag `Boss_OldGulper_StillBeaten`)

## Passed
**Tomes:** each of the three skills cut short by the bag (key let go while it is open), a dash, a hit and dying: nothing stays on, the skill and walking work afterwards. Travelling during Charged Slash and Whirlwind. Two of the same tome share the cooldown. In the bag, dropped, saved, loaded, picked up, on the cursor when the bag closes: none lost. Without a sword it refuses. The wave stops at walls in all four directions.
**Skills on Old Gulper:** all three hurt him, none pushes him (4.0, 1.8 and 3.6 swings, crits included).
**First try:** level 2 to 8, Gulper's Tooth, title with +5% speed, +30 with Elda, each box once. Closed right after the win, before the loot flies out: all of it is there after loading, and no box comes again. Full bag: the Tooth stays on the floor. A later win: 150 EXP and nothing twice.
**Losing:** died in phase 3: the loss is known at once and saved, the room is clean, the door open; the next win gives 300 EXP, no title, no affinity. Hero and boss dying together, both orders: loot stays, he comes back, door and camera are right. Hero first = no first-try prize; boss first = the prize counts.
**In the fight:** closed and loaded in the middle: no loss, not stuck, the boss fights again. Dying or travelling while he breathes in: nothing drags the hero.
**Affinity:** all of the night watched: +50 box in the morning. Night skipped: no points, no box. The warning comes once, also after loading. Bonds page before meeting Elda, with 0, and with 80 points.
**Console:** no errors or warnings from the game in any run.

## Not tested
- A whole fight by hand; each boss attack; fighting in corners and along walls; the bag in the middle of each attack.
- Life steal and crit lines with skills on the boss; heavy push of ordinary slimes near walls; travelling during Crescent Wave; skills in Ashford.
- The boxes in a small window, over a talk or over the bag.
- Skipping the evening talks (parts 5 to 7) with Esc: only the night was tested.
- Sounds, frame rate, and a built .exe.

## Left as it is
- Closing the game in the middle of the fight does not count as a loss (decided by the orchestrator).

## For the user to judge
- Feel and sound of the three skills. The charge slows him to 45%: right?
- The boss by hand: fair, and can each warning be dodged?
- The two boxes after the win, one after the other, together with the level up: too much at once?
