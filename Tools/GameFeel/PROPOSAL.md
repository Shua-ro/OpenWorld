# Game feel: walk, swing, dash (2026-12-24)
**The user chose MEDIUM on 2026-12-24. It is built; what was built and tested: `PROGRESS.md`.** The build brief below is the plan from before. Pictures: `Preview_Now_vs_Medium.gif`, `Preview_All_Three.gif` (a preview, not the game). Numbers: `sim.py`, results in `sim_result.txt`.
[M] = read from our code and art, [S] = from a source, [C] = calculated, [J] = judgement. **Feel can only be judged by playing.**

**CORRECTION (2026-12-24, after the user had chosen):** the first version said the hero is 0.83 tiles tall everywhere. That is only so in Ashford. On the road, in the dungeon and in Elda's shop he is drawn 1.5 times as big, 1.25 tiles. The numbers in tiles, seconds and damage were right; "own heights" were 1.5 times too high there. So by body size only the walk in Ashford was much faster than the Zeldas; elsewhere it was about the same, and medium is slower than them (2.9 heights a second against 3.8). If walking feels too slow on the road, soft (4.3 tiles) is the nearer match.

## Why it feels too fast
- **Walking:** 5 tiles a second is 4 of his own heights on the road and 6 in Ashford, where he is smaller; the sprint 5.6 and 8.4 [M, C].
- **The sword has no wind-up.** The hit area is on from the first frame; the whole swing is 0.13 s and the next can start 0.05 s later: 5.4 a second, 9.3 with full bonuses [M, C]. The clip HAS a raised-sword picture, shown for only 0.017 s.
- **The dash is 2.8 of his heights (4.2 in Ashford)**, ready again after 0.6 s. Sprint plus dash moves him 9.9 tiles a second, half a screen [C].
- He reaches full speed in 0.06 s and stops in 0.04 s, so he has no weight [M, J].

**Weighty or just slow?** Weight: sword goes back (you see it coming), hit is quick, the game freezes a moment when it lands, the arm follows through, and each hit counts for more. Slow: the same swing stretched evenly, or a delay with nothing to see. So the hit part stays quick (0.10 s) and the time goes before and after it. The wind-up stays under 0.1 s in medium so a click still answers at once [J].

## Other games
| Game | Walk or run, tiles/s | Own heights/s | Screen widths/s | Swings/s |
|---|---|---|---|---|
| **OpenWorld now** [M] | 5.0 / sprint 7.0 | 4.0 / 5.6 (Ashford 6.0 / 8.4) | 25% / 35% | 5.4 |
| Zelda: A Link to the Past | 5.6 [S1] | about 3.8 [J: Link about 24 px] | 35% | not found |
| Zelda: Link's Awakening DX | 3.75 [S2] | about 3.8 [J: 16 px] | 38% | not found |
| Stardew Valley, run | about 5.2 [J: from memory of its code; the wiki only says "5", no unit] | about 2.6 | depends on zoom | 2.5 (sword 400 ms) [S3] |
| Path of Exile 2 swords | not found | - | - | 1.35 to 1.5, energy blade 1.7 [S4] |
| Hyper Light Drifter | not found | - | - | next dash of a chain about 0.25 to 0.3 s later [S5] |
| Hades, CrossCode, Moonlighter | **no trustworthy numbers found, so none given** | | | |

How to read it: in tiles, our walk is normal. In hero heights it is the same as the Zeldas, and 1.6 times as fast in Ashford. The swing is the furthest out: twice Stardew, over three times Path of Exile. No source gave a dash length, so the dash numbers rest on our own boss and on judgement.
Freeze on hit: guides say about 4 to 6 frames (0.07 to 0.10 s) for a normal hit, 2 to 3 for a light one [S6, blog-level sources]. Medium uses 3 (0.05 s) because the hero hits often [J].

S1 [ZSR](https://www.zsr.gg/alttp/tech/movement) 1.5 px a frame; S2 [ZeldaSpeedRuns](https://www.zeldaspeedruns.com/ladx/general/movement-speeds) 1 px a frame (both x 60 frames / 16 px a tile, 256 and 160 px screens); S3 [Stardew wiki](https://stardewvalleywiki.com/Weapons), an older page version, seen only as a search summary; S4 [Mobalytics](https://mobalytics.gg/poe-2/database/one-handed-swords), search summary; S5 [HLD wiki](https://hyperlightdrifter.fandom.com/wiki/Abilities_and_Upgrades), search summary; S6 [Uhiyama Lab](https://uhiyama-lab.com/en/notes/unity/unity-game-feel-hit-feedback/) and similar, search summary.

## The three sets
| Value | Now | Soft | **Medium** | Strong | Reason |
|---|---|---|---|---|---|
| Walk, tiles/s | 5.0 | 4.3 | **3.6** | 3.2 | 2.9 heights/s, in Ashford 4.3 |
| Sprint | 7.0 | 6.0 | **5.0** | 4.4 | same gap as now (x1.4); sprint = today's walk |
| Speed up / stop, s | 0.06 / 0.04 | 0.08 / 0.05 | **0.10 / 0.06** | 0.13 / 0.08 | a little body weight, no ice |
| Wind-up, s | 0 | 0.05 | **0.08** | 0.12 | the raised sword can be seen |
| Hit part, s | 0.117 | 0.09 | **0.10** | 0.10 | stays quick |
| Follow-through, s | 0.017 | 0.11 | **0.17** | 0.23 | the sword comes to rest |
| Pause after, s | 0.05 | 0.05 | **0.05** | 0.05 | - |
| Swings a second | 5.4 | 3.3 | **2.5** | 2.0 | like Stardew |
| Freeze when a swing lands, s (crit) | 0 (0.04) | 0.03 (0.05) | **0.05 (0.08)** | 0.06 (0.10) | the "thunk" |
| Moving while swinging | 0 | 0.3 | **0.2** | 0 | x walk speed, so he is not glued down |
| Step forward in the hit part, tiles | 0 | 0.1 | **0.2** | 0.3 | body goes with the blade |
| Damage of each swing | x1 | x1.8 | **x2.4** | x3.0 | keeps damage a second |
| Dash, tiles | 3.5 | 2.9 | **2.4** | 2.0 | 1.9 heights (Ashford 2.9); one dash still leaves the boss's landing circle (2.31) |
| Dash time, s | 0.25 | 0.23 | **0.22** | 0.20 | still a burst |
| Dash cooldown, s | 0.6 | 0.7 | **0.8** | 0.9 | a choice, not a way to travel |
| Invincible, s | 0.12 | 0.13 | **0.15** | 0.16 | fair for the shorter dash |
| Remembered press, s | 0.12 | 0.15 | **0.18** | 0.20 | slower swings need it |
| Leg loop / step sound every | 0.42 s / 1.5 | 0.44 / 1.3 | **0.47 s / 1.1** | 0.49 / 1.0 | see Feet |

A dash still cancels a swing at any moment. There is no new combo: the skill Third Strike already is one.

## What it changes elsewhere [C]
**Damage.** With nothing adjusted, fights take about 2.4 times as long in medium. With swings at x2.4 damage a second is 0.98 of now:
| Medium against now | Slime (100 life) | Boss (1400 life) |
|---|---|---|
| Level 1, sword 10 | 10 hits, 1.6 s -> 5 hits, 1.8 s | 61 s -> 63 s (148 s with no change to damage) |
| Level 5, sword 20 | 4.6 hits -> 2 hits | 21 s -> 23 s (50 s) |
| Level 10, sword 30, good gear | 2.6 hits -> **1 hit** | 9 s -> 9 s (21 s) |

- The boss times assume perfect play that uses every opening; real fights are longer. Trust the comparison, not the seconds. It suggests the boss may die too fast at level 10 ALREADY; that is a separate question.
- Strong heroes kill slimes in one hit. To stay harder, use x2.0 (2 hits; about 17% less damage a second).
- Put the factor on the SWING, not on the weapons or on enemy life: sword names and loot numbers (10/20/30) stay, and Riposte and Cutting Dash don't grow by accident. The stats page must show it.
- **It still gets a little harder**, because a missed swing costs more and slimes are stunned (0.15 s) for a third of the time, not for most of it. One slime is still held off in medium; in strong it slowly gets through.

**Escaping.** Worst case, hero in the middle of the mark, notices after 0.25 s. Spare seconds, now -> medium:
| Attack | Dash | Sprint | Walk |
|---|---|---|---|
| Jump, out sideways (2.31 tiles in 0.7 s) | 0.28 -> 0.24 | 0.12 -> **-0.01** | -0.01 -> **-0.19** |
| Jump, out up or down (1.53) | 0.34 -> 0.31 | 0.23 -> 0.14 | 0.14 -> 0.02 |
| Spit, sideways (0.94 in 0.9 s) | 0.58 -> 0.56 | 0.52 -> 0.46 | 0.46 -> 0.39 |
| Rush lane (0.875 in 0.6 s) | 0.29 -> 0.27 | 0.22 -> 0.17 | 0.17 -> 0.11 |

The dash escapes everything in all three sets; its cooldown is shorter than the gap between the boss's two jumps. Dashing straight THROUGH the rush needs about 0.14 s of safety: just missed today (0.12), just possible in medium (0.15). Slimes give no warning but move 1 tile a second, so walking is enough. In strong, walking no longer escapes the jump. Left out: walls, extra slimes, being pushed, the 0.5 s squat that also warns of the jump.

**Bonuses.** Percentages keep their worth. Most attack speed today (+50% dexterity, +13% tree, +8% weapon): 9.3 swings a second now, 4.3 in medium (3.8 with the freeze). Keep the +50% cap. **Shorten the freeze by attack speed too**, or speed loses worth. Move speed: tree +12%, three armour pieces up to +18%: sprint 9.1 now, 6.5 in medium. Dash limit 0.4 s: reached at 33 intellect, not 17; keep it.
**Life steal, life on kill:** the same a second, since damage and kills a second are the same. Life steal comes in fewer, bigger gulps.
**Skills.** Third Strike, Slipstream (2 s, longer than the cooldown), Executioner, Twin Dash: fine. Gulper's Tooth, every 5th hit: same damage a second. Slime kills use fewer hits, so a burst or third strike shows up less often per slime. Cutting Dash is not a swing, comes 25% less often and is 31% shorter: raise 150% to 200%, text too.
**Travel, now -> medium.** Forest road (145 tiles): walk 29 -> 40 s, sprint 21 -> 29 s. Town side to side (28): walk 6 -> 8 s. Dungeon straight to the boss (27): walk 5 -> 7 s. If the road feels long, make only the sprint faster (5.5).
**Feet.** One leg loop (2 steps) covers 2.1 tiles now and 1.7 in medium, so feet slide less but still some; his legs are short. Legs also run at the same speed in a sprint today: tie leg speed to real speed. Step sounds are out of step with the legs today (1.5 tiles against 1.05); 1.1 keeps today's rhythm, 0.84 would match every footfall but sound busy.

## Build brief (later, one Unity session)
1. `Bootstrap.unity`, PlayerMovement (the scene's values win over the script; change both): walkSpeed, sprintSpeed, accelerationTime, decelerationTime, stepLength, the four dash fields, swingRecovery, swingMoveMultiplier, inputBufferTime.
2. The four `Sword_Swing_*.anim` clips, length 0.35 s. Pictures: 1 = wind-up (0 to 0.08), 2 to 4 = hit (0.08 to 0.18), 5 to 8 = follow-through (0.18 to 0.35). Events: enableHitbox at 0.08, disableHitbox at 0.18. Look at Down and Up: their sweep may need pictures 1 and 2 as wind-up. `HeroArtBuilder.cs` keeps the key times, but line 109 on handles the swing states: read it first.
3. `PlayerMovement.cs`: `StartSwing` turns the hitbox on at once and starts slash and sound at once; all three must wait for enableHitbox. The slash lasts hit part + 0.06 s, not the whole swing. Add the step forward (stop at walls), and leg speed = real speed / walkSpeed (reset `anim.speed` for idle, swing and dash).
4. `PlayerStats.cs`: `HitStopTime` is a constant used only for crits. Make it a field with a normal and a crit value, once a swing, divided by attack speed. `GamePause` still accepts presses while frozen. New `swingPower`, also in `Sheet.damage` and `damagePerSecond`.
5. `PlayerSkills.cs`: `SwingHit` uses swingBonus x swingPower; `CutBonus` 2.0 and the text in `SkillTree.cs`.
6. Not touched: enemies, loot, caps, story walks (they set their own speed).

**Trying the sets in Play:** add an Editor menu `Tools > OpenWorld > Feel > Now / Soft / Medium / Strong` that sets all fields on the running hero. For it, make wind-up, hit and follow-through times fields and play the clip in those three parts instead of fixed clip times. Then nothing needs rebuilding and the user can compare in one minute.
**Test:** slime with sword 10 and 30; all three boss attacks by dash; a hit against a wall; swing cancelled by dash in the wind-up leaves no hitbox; two slimes in one swing freeze once; full attack speed; footsteps; Cutting Dash.
