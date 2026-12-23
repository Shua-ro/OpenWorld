# Map pass: clearing and WorldMap

Branch `map-graphics` (not pushed, not merged). Date: 2026-12-23. All six items and the two added later (7, 8) are done.
Pictures here: `1_layers` (top before, bottom after), `2_shadows`, `3_water`, `6_ground` (left before, right after), `4_circle` (over time), `5_shading` (left before, right after all steps, both at night), `7_warp_stone` (lit at night, and by day after coming back).

## Done
0. **Smoke and warp stone** (second round, approved in the user playtest below): first commit of the branch, unchanged.
1. **Layers.** Cause: things were sorted by the middle of their picture, not by their feet. Trees counted as standing 2 tiles too high, the hero half a tile too high, so stones at his feet covered him and he was drawn over trees he stood behind. Now draw order is y + z of the root and everything carries the distance to its feet (`SortAtFeet` on hero, Elda and slimes; `MapSorting` for trees and props). Pebbles you can walk over lie flat under everybody.
2. **Shadows.** The art pack's own shadow shapes, falling to the lower right, plus a darker spot where a thing touches the ground. They darken what is under them, so they work by day and at night, and overlapping ones don't get darker. Trees now come in three shapes; those deep in the forest are a step darker. Trunks stayed where they were.
3. **Water.** Found: the stream was cut off square at the crossing with no bank, swamp ponds were bare rectangles, nothing moved, and 21 trees stood in the water. Now one tile draws its own banks and moves (4 pictures a second); the ponds are fuller and rounder; the trees moved to the bank.
4. **Magic circle.** Glows for 1 second, goes out in 2.6 seconds in six steps as in the video, and leaves a faint dark trace. Its light fades with it. He opens his eyes after that, so waking up takes about 3 seconds longer.
5. **Shading** (from `Tools/Redesign/Shading_Guide.md`): one light direction, trees no longer mirrored, night a little brighter (0.28, 0.34, 0.58) so shapes stay clear, a thin moonlit edge on the rock and the warp stone at night.
6. **Ground.** Soft darker and lighter patches, tufts, flowers in groups, pebbles, bare earth beside the path, grass growing into it, bushes and stones along the forest. Nothing new is solid; bushes only stand where the hero can't walk; the carved words stay clear. Made from art already in the project (`make_map_art.py`). The minimap was baked again.
7. **Warp stone moved** to the bottom of the map, where the old altar to Ashford was (20.5, -100.5). It is the only Ashford warp point there; the old altar plate is hidden, but arriving, the world map and older saves still use that spot. The boulders on the path are gone, so the road is open from the start. The stone stays dark and does nothing until the clearing's slimes are dead and the skill point tip is done; he can walk back and finish. Build Clearing now places it there.
8. **Hero's original dialogue faces** (`Portraits_Original.png`), exactly as they are, scaled into the same window. Menu: Tools > OpenWorld > Build Hero Faces. The old sheet is kept as `Swordsman_Game/Portraits.png`.

## Playtest fixes (2026-12-23)
9. **Stones are solid.** The user's stone (at the stream crossing) had a base only a few pixels deep, and the brick-shaped ones had none, so he walked into their picture. All 25 stones on the open ground, from about ankle to boulder size, now have a base about 70% as deep as they look. Only pebbles are walkable. Made by `MapSorting` (Map > 1 or 2, and Build Clearing). No path is closed for the hero or the slimes.
10. **Stone shadows** follow the whole bottom edge (`low_shadow` in `make_map_art.py`, rule in the Shading Guide). Trees, camp things and pillars keep theirs.
11. **The dungeon altar is gone** from the road, before and after Ashford. `Waypoint_ToDungeon` is now only an invisible spot at (28, -30) (`arrivalOnly`): leaving the dungeon and older saves still use it. Rebuilds keep it that way (`DungeonBuilder.RoadArrival`). New players can't enter the dungeon for now; a save that had already found it can still pick it on the world map.
   - **To test the dungeon:** open `Scenes/DungeonScene/DGrade`, tick Tools > OpenWorld > Play From Open Scene, press Play. Untick it afterwards.
12. **Sword points forward** to the left and right, and the side swing is one downward cut (approved by the user). The slash always sweeps down on side swings (`SwordSlashVfx`). Also fixed: every swing used to stop at half (the animation controller blended into standing), so all four directions now show their full swing. Length and hit time are unchanged (`HeroArtBuilder`).

## User playtest
The user playtested and approved everything up to `931cfd4` ("everything is pass for me"): smoke and its sound, water, circle, stones, shadows, removed altar, sword pose. The blue screen below was added after that playtest.

## Blue level-up screen (part 5b)
Built from `Tools/Redesign/Level_Screen/BRIEF.md`. `LevelScreen` = the picture and the jump back, `ScreenBox` = the blue text box (knows no words, can be reused), `ClearingScene.BlueScreen` = the order. Build Clearing imports the art and sets it all up.
- After the last slime he can't be moved: the swing or dash ends, the golden burst plays (1.5 s), then the screen opens. Menus stay shut until it is over. The tips wait for it.
- Plays once (`Clearing_Screen`). A game closed in the middle plays it again on loading. Saves already past the slimes don't get it (`Clearing_ScreenComes` is set only while slimes are left).
- Any weapon but the Rusty Sword is out of sight from the jump until he is back in idle.
- Own choices: the existing window sounds, and the conversation's light dim stays behind the blue box so the world doesn't blink.
- Tested in Play with copies of saves: new game (last slime killed with a real swing) through the tips, warp stone and Ashford; left, right, up, down; rock behind him (he stays put) and in front; empty hands; another sword; closed in the middle; saves from before, after, and older ones past the slimes; a forced error (control comes back).
- Not tested: a dash at the last moment, other window sizes than 1920x1080, a built game.

## Choices
- Not the user's words, chosen as defaults: it stays night along the whole road, until he has been to Ashford.
- No tip text was added or changed, so nothing tells the player in words that the stone is far down the road. Its mark shows at the edge of the minimap.
- A very old save that had walked past the clearing without finishing it used to be marked finished. Now he has to go back and finish, or the stone stays dark.
- Items were committed in the order 1, 2, 3, 4, 6, 5.
- Rebuild steps are in the menu Tools > OpenWorld > Map (1 to 4). After Build Route run 3, 2, 4, then Bake Minimap. Build Clearing does its own sorting and shadows.
- Things moved by hand in the clearing kept their places (compared before and after).

## Tested
New Game, prologue (skipped with Esc), waking up, walking, sword, slimes, level 2, warp stone, Ashford, and back by day: works. Stone move: dark and silent when he runs ahead, lit after the clearing, the whole road walked with the keys from the clearing to the stone, name typed, Ashford, back to the stone by day, and to Ashford again by the world map. Two older saves (copies): one finished in Ashford, one stopped at the old place of the stone; both go on correctly. The road, both banks, both ends of the stream and the ponds block or let through as they should. About 62 pictures a second in the editor. The test used its own save folder; it took down the slimes by script and filled in the name itself.

Faces: the ones in the waking-up lines are whole and centred at 1920x1080 and 1024x576.

Playtest fixes, in Play with copies of saves: stones from the sides that have room, F at the altar's old place, the road walked with the keys to the warp stone and on to Ashford, leaving the dungeon twice (save inside it, and save that had found it), all four swords standing, walking and swinging, dash, empty hands, hits in six directions.

## Not tested
- The faces the clearing does not use; they have the same size and place in the sheet.
- Fighting the slimes by hand, the boss and the dungeon with the new draw order. Only WorldMap got the new shadows and ground, though slimes carry their shadow everywhere.
- A built game (only the editor), and the look of the moving water over time (seen in still pictures only).

## Please look at
- The new tree shapes and the darker forest behind.
- The new game started at about 17:41 (slot 3) ran while the change was half done, so its clearing was broken. Start that slot again.
