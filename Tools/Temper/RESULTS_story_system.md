# Story System: results, 2026-12-26

The order of the story moved from ten scene scripts into two short text files (`Clearing.txt`, `Ashford.txt`, 15 parts). Nothing should have changed for the player.
Tested in the Unity editor by scripts, on made-up saves in a temporary folder. The real saves were not used.

## Proven identical, old game against new
- **The whole story played by script**, from New game to Old Gulper beaten and back in Ashford, once with the old code and once with the new: 40 checks passed both times, no console errors. All 259 recorded rows are the same and in the same order: 42 story flags (with place, light and clock), 121 spoken lines (words, faces, voices, poses), 12 quest steps, and every change of place, control and subtitle.
- **Whose turn it is:** 26 states a player can reach, 18 old rules each: no difference. Mixed-up flags that only very old saves could have can differ; old saves need no support.

## Tested
- **All 15 parts:** loaded at the start, closed and loaded again: the right part, only that one, the right light, the clock waits or runs as it should. From the warp stone on also: going away and coming back.
- **In the middle of a scene:** closed and loaded at the warp stone, in the square, the tea, the shop talk, the night, the morning, at the gate, in the dungeon and at the boss door. The part begins again. In the shop talk, night and morning also taken elsewhere by script.
- **Dying** in the square, the shop, the dungeon and against the boss. Losing to the boss, loading, and fighting again without the video.
- **Skipping with Esc:** tea, lamp, shop talk, night, morning. The next part is the right one, control comes back.
- **Day and night:** the story holds the night; after the morning the clock runs; night, dawn and day by the clock, also after loading; leaving the town on the first evening ends the night and Elda still waits.
- **A new part by the written rules only** (`RULES.md`, no code; removed again): a talk at the well that begins when he comes near, with a choice, two ways that meet again, and a sub quest beside it. Both answers played. Closed halfway: it begins again.
- **Check Story:** a file with a dozen mistakes, all named with file and line: no way to start, a circle, unknown flags, conditions that can't hold, wrong place, talk, script, person or time, two parts with one flag.
- Check Story, Check Talks and Check Content: 0 problems. The 26 permanent tests and 4 new ones for the story pass. No console errors in the runs.

## Found
- Not a fault, but good to know: a hero who leaves Ashford before meeting Elda could never go on. Old and new game are the same here, and a player can't do it: until she speaks to him the warp stone does not react (tried with the F key).
- If a script takes him out of a scene by force, the open line stays until a key is pressed. A player can't do that. The code of this did not change.
- Fixed: the list in `INDEX.md` said only "night" where it is "night until Ashford_Day".

## Not tested
- By hand, by eye and by ear; a built .exe; at a real player's pace. The boss and the slimes were beaten by script, the prologue video was skipped.
- The Start From window by mouse: the saves it makes were used for every test above, its buttons were not clicked.
- Closing the game in the middle of the clearing's waking up and blue screen (only at their start), and in the middle of the notice.
