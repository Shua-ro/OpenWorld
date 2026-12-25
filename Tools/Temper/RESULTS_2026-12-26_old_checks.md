# Temper of the old open checks, 2026-12-26 (night)

Played in the Unity editor by script: real key and mouse events, plus direct game calls where a key could not set the scene up (teleport, giving items, killing enemies, forcing boss attacks, swings on a chosen target). Temporary save folder only; the real saves were not opened.

**No game bug was found that needed a fix.** No game file was changed. No console errors from the game.

## CHECKLIST.md was NOT ticked
The permission check (auto mode) blocked the edit. These line numbers were seen working and are ready to tick if you allow it (numbers as of commit 3fbcb7e):
36, 37, 71, 72, 79, 81, 88, 89, 90, 96, 98, 99, 113, 114, 115, 119, 142, 143, 153, 155, 157, 159, 161, 167, 168, 171, 172, 173, 177, 185, 188, 189, 206, 207, 217, 229, 239, 243, 246, 252, 253, 254, 255, 257, 258, 268, 278, 280, 291, 293, 298, 299, 308, 309.

## Passed
- **Items and saves:** two potion stacks, G, Q moving on; taking part of a stack; gear moves with both sides full (called directly; Ctrl itself was checked earlier); armour on floor, cursor and worn; travel with an item on the cursor or the tree open; drops in town and shop stay; drops at every edge of road, dungeon and town can be reached; chest sword stays the same; first-win sword taken with F; loading on a walker's way.
- **Story:** the clearing closed at each part, dying in the opening; blue screen in 10 variants (four facings, at the rock, no sword, other sword, mid-dash, two small windows) and replayed after closing; Esc twice, closing with the question open; skipping in the middle of parts 3, 4, 5, 7; mouse on the skip box; parts 1-4 with another sword and with none, 12-letter name; parts 9 and 10 (video skipped with Esc, dying, loading); the night with the real walk to bed; keys mashed and a direction held in parts 3 and 5.
- **Menus and stuck hero:** Reset "In combat" and the one-keystone limit; Q and tree shut during talks and menus; map and menus down to 800x600; altar while chased; dark and lit warp stone; night after dying.
- **Fighting:** sprint and gear move speed; attack speed line (swing 0.35 to 0.29 s); crit stops at 50%; slimes can drop gear; Gulper's Tooth 5th hit; life steal and on-kill; pushed slimes stay on the floor; tomes in all directions.
- **Old Gulper (attacks forced one by one):** each of the 7 ends with bag, tree and pause opened in the middle; hero stays free in the corners; hit from four sides; three sword skills; boss bar in small windows; dying to him.
- **Windows:** longest Alt box, stats and craft pages at 1920, 1280 and 1024 wide; quest list at 800x600, 2560x1080; town camera.
- **New changes:** the hero cannot leave the forest map and the warp stones, sword rock and spawn are reachable; the sword wall holds against walking and dashing, survives dying and loading on both sides, and lets him back up.
- **Minimap:** baked again, the picture is identical.

## Seen, not changed
- Dropping with G next to a warp stone puts the item on the stone; it can then only be taken from below (card added).

## Still open
- **D, the .exe checks: skipped.** Free memory was about 0.3 GB (a build needs about 1.5 GB). Lines 70, 77, 92, 108, 122, 136, 138, 149, 179, 216, 270, 282, 301, 310, 313 and the video in a build.
- Lines 174, 197, 290: only a real Alt+F4 or window close is left.
- Line 78: there is no townsperson to talk to. Line 97: no skippable part has a recorded voice.
- Line 221 (mouse on choices), 222 and 191 (looks of faces and icons), 64 (S stone against the hero): not judged.
- Line 104, 107, 116, 117: by hand, during a screen shake, level up in mid-attack, dying to a small slime: not run.
- Dodge against boss attacks: not measured (same damage code as other hits).
- From the progress files: slimes through the bars, sword over the fire bowls, frame rate: not run.
- Old saves: never tested (your rule).

## For you to try in one normal playthrough
1. Sound: the voices, door, lamp, counter slam, boss sounds; is anything too loud?
2. The sword swing, crit freeze and the three skills: do they feel right?
3. Slimes at level 1, then Old Gulper: fair? Can each warning be dodged?
4. Reading speed of the shop scenes, the night and the flashback.
5. Night and dusk on the road: can you still see enemies and drops?
6. Do the walkers slide or walk on the spot?
7. The altar trip and F, F: too slow or too fast?
8. Alt details and the quest screen: easy to read?
