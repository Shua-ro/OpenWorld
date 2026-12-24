# Ashford part 8 in Unity (sword, hood, square, quest screen): BUILT 2026-12-24, committed locally, not pushed

How it works is in ARCHITECTURE.md, "Elda's shop", "Part 8". Code: `EldaShopScene.TakeTheSword`, `GateScene`, `DragPair`, `ClosedGate`; all places, faces and words in `AshfordStoryBuilder` (`PlaceInShop`, `PlaceAtGate`, table `Aside`).
After a change of words or places: Tools > OpenWorld > Ashford > Build Story (square) and Build Elda Shop (shop).

Flags: `Ashford_ShopTalk` (after part 7) -> `Ashford_Dragged` (she drags him out) -> `Ashford_AtTheGate` (over).

## Changed later on 2026-12-24
- The blue screen: SUB QUEST ISSUED / Defeat Old Gulper. / Reward: ??? / Affinity with Elda increases.
- People in Elda's shop are 1.5 times as big (`EldaShopBuilder.People`). The counter's solid back edge moved from 4.094 to 4.4.
- Part 8 has its own start: F on Elda at the counter (`EldaShopScene.BeginPartEight`). Part 7 still runs straight into it, by one line that can go. "No. I do not believe you." and "I shall see it for myself." are the asset `Ashford_8_Doubt`.
- Both blue text boxes (level 2 in the clearing, sub quest at the gate) stand in the exact middle of the view (`ScreenBox.Fit`), user's wish.
- Tested again in Play by script, all passed, no console errors: every way through the shop on foot at the new size, out and in by the door (he was stuck between counter and safe at first, fixed); parts 5 to 8 with a picture every 0.3 s; parts 1 to 8 in one run; by day from the town and by night (Low) with F; closed during the collar grab, the hood and the quest screen; loaded after the end. The box in the middle: both scenes at 1920x1080, the quest also at 1281x721.

## Choices of the build (not from the script)
- A save that ended after part 7, or was closed in the shop during part 8: he is free, Elda waits at the counter, F starts part 8 with "No. I do not believe you.", without the talk before it.
- The sword is not drawn in her walking pictures: behind the counter the counter hides it, round its end she glides with the side picture (sword low).
- The guards stand in one row above their way, not on both sides: the big tree would hide a lower row.
- Townspeople stand at stops of their own ways and look on; the crowd is silent. At the end a moment of black, in which everybody goes back.
- The small blue screen from the clearing opens beside him too, without the startled jump. The text box is wider (three lines).
- A soft light on the two of them at the gate, only in the dark, only during the scene, and coming up on the last stretch of the way.
- Afterwards Elda stands left of the gate with her sword, still (that picture has no breathing), and her shop is empty.
- Sounds `Rummage` and `Steel` are stand-ins made by `Tools/Sounds/make_sounds.py`.
- STAND-IN: "Enter Gate" at the gate; F shows "This gate is not open yet" for two seconds.

## Tested in Play by script on copies of saves, 1920x1080
Parts 1 to 8 in one run (first evening, High); part 8 from a save after part 7 on the first evening (Low), by day from the town (High), at night (Low, twice), at dusk (High); closed during the hood talk, while she drags him and at the quest screen, then played to the end; loaded after the end; into the empty shop and out again; clock stands still; no reward given.

## Open tests (belong in the Temper checklist)
- [ ] By hand in the shop at the new size: walking, sword swing and dash; items lying on its floor
- [ ] The points tips after the level screen in the clearing (the test save had spent its points)
- [ ] By hand, reading at a normal speed: sword, her way round the counter, hood, the way to the gate, the quest screen
- [ ] By ear: rummaging, steel
- [ ] Closed with Alt+F4 or the window's X in the middle
- [ ] Another sword, or none, in his hand
- [ ] Bag, map, attack and pause menu keys during the scene do nothing
- [ ] Walking into Elda and the guards at the gate; items lying at the gate and F
- [ ] Other window shapes, very small or very wide: the blue boxes
- [ ] A whole New Game from the video to the end of part 8
- [ ] A built .exe
