# First dungeon, build progress (2026-12-25)

Built from `BUILD_BRIEF.md`, layout A2. Local commits on main, not pushed.

## Built
1. **Layout A2** in `Editor/DungeonBuilder.cs`: rooms and ways are named areas at the top. To change one, edit it and run World Kit > 10.
2. **Bars**: `Scripts/World/DungeonCorner.cs`, three of them (corner 1: 2 gates, hall: 3, corner 3: 1). They open when that corner's slimes are dead, and also when the hero is already past them (a loaded game). A slime he can't reach doesn't count.
3. **Fog of war**: `Scripts/World/DungeonMap.cs` in the scene, drawn by `MinimapUI`. The next dungeon only needs a `DungeonMap` with its areas (see `BuildPlan`).
4. **Art** (see "New art" below) replaced the blue-grey stand-in tiles, bars, props and the slime door.
Also: a game or a dropped item saved in the old dungeon where there is no floor now goes to the spawn.

## Checked in the game (temporary save folder, real saves unchanged)
A scripted hero with real key presses: the whole way to the boss door; every gate shut, then open; the way back; one death; an old save; a save made past the bars; the boss fight starting, its door closing and opening; fog at the three moments; the road without fog; a new visit.
The slimes and the boss were killed by the script, not with the sword.

## For Temper
- Fight it for real: is it fun, too hard or too easy with 8 slimes; do slimes get stuck at pillars or bars.
- Sword hits and slime attacks through the bars; dashing at the bars.
- The two side rooms not walked yet: chest (north), potion and unlit bowl (west).
- The boss's rush and jump in the moved room; dying to him.
- Quit and load inside a side room, and right next to a gate.
- Sound of the bars (it borrows "Steel").

## Weak spots
- After loading a game in the dungeon the map starts empty again.

## Hero size (user: "just make sure the player doesn't look tiny in it")
He keeps his usual 1.5; the dungeon has no `ZoneLimits`. In 1920x1080 pictures he is about 120 pixels tall (11% of the picture): about as tall as a wall face, taller than the pillars, over twice a slime. Not tiny in corridors, corners or the hall. The boss room is the widest space; there he looks smallest. Nothing was resized, the camera is unchanged. Pictures: `Built_Corner1.png`, `Built_Hall.png`, `Built_Corridor_BossDoor.png`.

## Putting in another layout
Only lists in `DungeonBuilder.cs` change: the rooms and ways, `Altar`, `Spawn`, torches, props, slimes, chest and potions, and one `Corner(...)` line per corner (its slimes, the floor before its bars, its bars). Fog, floor checks, walls and the map follow by themselves. Limits: a gate is 3 tiles when seen from the front (that is the picture's width); wall faces need 2 free rows above the floor; the boss doorway should be an even number of tiles wide.

## Light and blending (2026-12-25)
The user left the choice to us ("just make it look good"): **strong** was taken, because the torches read as fire and warm stands apart from cold. Code: `Scripts/World/DungeonLook.cs`, `Art/VFX/InTheDark.shader`, `BuildLights` in the builder. Before and after: `Blend_*.png`.
- Done from the light table in `wild/DESIGN.md`: 1 same light on floor and figures, 2 foot shadows, 3 edge light, 6 slime glow, 7 dust (no mist). Also darker walls, corners and narrow ways.
- Left out: long shadows, reflections, things in front of the hero, mist. The last two need art.
- Frame time in the editor, game frozen: 11 to 16 ms before and after, no clear difference.
- For Temper: a real fight in this light, loot in the dark, the boss's jump and rush warnings, Low graphics in motion.
- Checked in the game: a potion and slimes in the darkest corner are easy to see; Low turns glow and specks off; the hero's shadow and edge come back after dying and are gone on the road.

## New art (2026-12-25)
From `art/INSTALL.md` and `art/kit/`. Done: floor and walls; gates and boss door; fire and props.
- **Boss door:** open while he walks up, shut during the fight, open after the win. It replaced the slime door. Blocker and timing are the same as before. Its foot is one tile lower than INSTALL says (y 29): at y 30 its top would hide the hero at the lower edge of the boss room.
- **Places changed from the suggestions:** statue between the two torches of corner 1 (its own place hid a torch); rubble in the hall's lower left corner (the upper one is in the way to the north gate).
- **Added:** broken bars and a chain in the east side room (once a cell), an unlit bowl in the west one, a torn banner in corner 3.
- **Gone:** barrels, pot, skulls, bones, the stand-in tiles and the old bars. `Art/Enemy/Boss` still has the slime door's picture, not used.
- **No edge light on gates and boss door:** `DungeonLook` first drew every thin bar as a glowing line. They only get the normal light.
- **Checked in the game** (temporary save, one walk to the boss and out again): all wall corners on the walk without gaps; side and front gates shut, opening, open, hero on both sides; hero before the statue, pillar and behind a fire bowl; fires not in step; slimes in the dark corners of the hall easy to see; boss door open, shut in the fight, he can't leave, open after the win; real saves unchanged. Slimes and boss were killed by the script.
- **To know:** in the fight the life bar and hotbar cover most of the shut door, because the camera stays on the room.
- For Temper: the boss rushing into the shut door, hits and dashes at gates and new props, slimes stuck at props, sword swings over the fire bowls.

## Two fixes (2026-12-25, user: "Fix them")
- **Shadows of props:** they were ovals around the picture's lowest pixel, so wide bases floated, and their tint turned purple. Now the builder shapes each one after the prop's base, and they are plain black. All props, chest and bowls. The hero's shadow keeps its shape, only the purple is gone.
- **Side gates:** leaning lines replaced by 7 upright bars in a slanted row with two rails and a post at both ends (`art/kit.py`, `gate_side`, `gate_post_low`). Blocker and timing unchanged. The low post has no collider.
- Checked: gates shut, opening, open, hero on both sides. Pictures: `Fix_*.png`.

## The user's decisions, in their words
- Size, 8 slimes, blue-grey: "no this fine, just make sure the player doesn't look tiny in it".
- Fog: "this fog is only for dungeons alright?". Blending: "better blending, improve it. make the map(not the layout) look nicer like props textures or whatever". Strength: "well whatever just make it look good".
- New art: "yes then with four fixes" (the art session made them).
- The layout may be replaced: "im not putting restrictions of what he should design, tell him to go wild".

## Left
Nothing is open from the briefs. `art/kit/extra/` (ragged edges, floating blocks) is for a later step. What went wrong on the way: a refresh sent while Unity is still reloading (about 90 s) is lost, so send it again afterwards.
