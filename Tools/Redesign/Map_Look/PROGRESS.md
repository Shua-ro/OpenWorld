# Map look pass (2026-12-24)

**State: BUILT and committed, not pushed. The user plays it first.** User's choice: soft at night, strong by day.

## What is in the game (WorldMap only)
Tools > OpenWorld > Map, in this order; each step can be run again:

| Step | File | What it does |
|---|---|---|
| 5. Fill Forest | `MapFill.cs` | 285 trees in the gaps, only on blocked cells. The 2155 cells the hero can reach are exactly the same |
| 6. Paint Ground | `MapBake.cs` | One painted ground (18 pictures in `Art/World/Map/Ground`): smooth paths, round ponds, varied grass, shade under trees |
| 7. Light and Filters | `MapLook.cs` | Warm sun, moonlight in the clearing, pale line around the carved words, `Rendering/Look_Day` and `Look_Night` |
| 8. Moving Things | `MapLook.cs` | Cloud shadows and leaves by day; fireflies, mist and a small light on the hero at night |

**After changing paths, water or trees in WorldMap, run 6 again, or the change can't be seen** (about 1 minute). After Build Clearing run 7 and 8 again.

## Reuse in Ashford
Give the zone a `DayNightLook` with the two profiles (`MapLook.Look(scene, day, night)`) and call `Show(night)`. The filters switch on with it and off when the zone goes. `ClearingScene.ShowTime` does this for WorldMap. MapLook step 8 shows how to add clouds, leaves, fireflies and mist.

## Found on the way
- The boxy dark patch on the path was the test's coarse cloud shadow, not the ground. The clouds are new, on whole pixels, without straight sides.
- Dungeon: nothing changed there, on the user's wish ("not fix the dungeon yet"). Seen once in Play: the filters are off in it and come back on in the map. It was not compared with an older picture.

## Checked in Play at 1920x1080 (separate save folder)
- The way from the clearing to the warp stone, walked with the keys at night and by day: arrives, no gaps, no new console errors (only "video stands still", which was there before).
- Waking scene, dialogue and blue level screen at night; bag, skill tree and pause menu by day; slimes, loot and labels.
- Frame rate, new and old look switched in turn in the same run. Standing by day, warmed up: 58-59 new, 60-62 old. Walking by day: 53-58 new, 54-70 old. The computer was busy and single values swing a lot (28 to 79). For the first seconds after loading it is lower.
- After these tests only the moonlight in the clearing was lowered (0.38 to 0.22) and seen once.

## Not checked (belongs in `.claude/skills/temper/CHECKLIST.md`, which this session was not allowed to write)
- [ ] Clouds, leaves, fireflies and mist in motion: calm, no jumps, also while walking and dashing
- [ ] The smoke and the camera moving in during the waking scene, with the filters on
- [ ] The real change from night to day: warp stone to Ashford and back
- [ ] Side ways and fields away from the main road, by day and at night
- [ ] A fight at night by hand: slimes, damage numbers and loot in the dark corners
- [ ] World map, death screen and level-up burst with the filters on
- [ ] Dungeon and Ashford look as before (filters off there)
- [ ] Other window sizes: dark corners, pixels stay crisp, clouds cover the whole screen
- [ ] Frame rate in a built .exe on a quiet computer

## Pictures and tools
`7_`, `8_`, `9_built_*.png`: before and after from the real game. 1 to 6 are the older test pictures. `test_tools/Play_*.cs.txt` and `play_*`: temporary editor script that plays, walks the route and measures (copy to Assets/_Project/Editor as .cs, set the folder, delete afterwards).
