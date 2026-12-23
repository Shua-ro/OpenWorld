# Map pass: clearing and WorldMap

Branch `map-graphics` (not pushed, not merged). Date: 2026-12-23. All six items are done.
Pictures here: `1_layers` (top before, bottom after), `2_shadows`, `3_water`, `6_ground` (left before, right after), `4_circle` (over time), `5_shading` (left before, right after all steps, both at night).

## Done
0. **Smoke and warp stone** (second round, not approved yet): first commit of the branch, unchanged.
1. **Layers.** Cause: things were sorted by the middle of their picture, not by their feet. Trees counted as standing 2 tiles too high, the hero half a tile too high, so stones at his feet covered him and he was drawn over trees he stood behind. Now draw order is y + z of the root and everything carries the distance to its feet (`SortAtFeet` on hero, Elda and slimes; `MapSorting` for trees and props). Pebbles you can walk over lie flat under everybody.
2. **Shadows.** The art pack's own shadow shapes, falling to the lower right, plus a darker spot where a thing touches the ground. They darken what is under them, so they work by day and at night, and overlapping ones don't get darker. Trees now come in three shapes; those deep in the forest are a step darker. Trunks stayed where they were.
3. **Water.** Found: the stream was cut off square at the crossing with no bank, swamp ponds were bare rectangles, nothing moved, and 21 trees stood in the water. Now one tile draws its own banks and moves (4 pictures a second); the ponds are fuller and rounder; the trees moved to the bank.
4. **Magic circle.** Glows for 1 second, goes out in 2.6 seconds in six steps as in the video, and leaves a faint dark trace. Its light fades with it. He opens his eyes after that, so waking up takes about 3 seconds longer.
5. **Shading** (from `Tools/Redesign/Shading_Guide.md`): one light direction, trees no longer mirrored, night a little brighter (0.28, 0.34, 0.58) so shapes stay clear, a thin moonlit edge on the rock and the warp stone at night.
6. **Ground.** Soft darker and lighter patches, tufts, flowers in groups, pebbles, bare earth beside the path, grass growing into it, bushes and stones along the forest. Nothing new is solid; bushes only stand where the hero can't walk; the carved words stay clear. Made from art already in the project (`make_map_art.py`). The minimap was baked again.

## Choices
- Items were committed in the order 1, 2, 3, 4, 6, 5.
- Rebuild steps are in the menu Tools > OpenWorld > Map (1 to 4). After Build Route run 3, 2, 4, then Bake Minimap. Build Clearing does its own sorting and shadows.
- Things moved by hand in the clearing kept their places (compared before and after).

## Tested
New Game, prologue (skipped with Esc), waking up, walking, sword, slimes, level 2, warp stone, Ashford, and back by day: works. The open road, both banks, both ends of the stream and the ponds block or let through as they should. About 62 pictures a second in the editor. The test used its own save folder; it took down the slimes by script and filled in the name itself.

## Not tested
- Fighting the slimes by hand, the boss and the dungeon with the new draw order. Only WorldMap got the new shadows and ground, though slimes carry their shadow everywhere.
- A built game (only the editor), and the look of the moving water over time (seen in still pictures only).

## Please look at
- The speed of the water, and whether the circle should stay visible as a faint trace or vanish fully.
- The new tree shapes and the darker forest behind.
- The smoke, which still needs your yes.
- The new game started at about 17:41 (slot 3) ran while the change was half done, so its clearing was broken. Start that slot again.
