# Calm Elda, Ashford parts 1 to 8 (started 2026-12-25)
Words and staging: `Ashford_Script.md` only. State below is kept current; if this chat ends, go on from "Left".

## The user's rules for this job
- "build the story": parts 1 to 8 with PLAYER CONTROL 1 to 5. Parts 9 and 10 came later, see below.
- No portrait close-ups. Elda never shakes, hits or shouts. Never retouch a face by hand. Finished art stays in the project.
- Commits: one short plain line, no Co-Authored-By, no push. Never commit `Packages/` or `ProjectSettings/`.
- New rule (user, 2026-12-25): old saves are removed after an update; no code and no tests for them.
- His neutral face is the old "serious" (`Swordsman_Faces.png`), not the new "tired": the user likes those eyes better.

## Done (code compiles, builders ran)
- Faces: `Tools/Redesign/rig/faces_12.py` -> `Elda_Expressions.png`, `Swordsman_Expressions.png`; menu Build Story Faces. Do NOT run Build Hero Faces: it copies the old sheet with the green edge over the cleaned one.
- Props: `Tools/Redesign/Elda_Shop/story3/props.py` (pot, cup, saucer, notice (on the wall, held, folded), empty table, bread table, Elda walking with her sword).
- Sounds Pour, Sip, Cup, Page in `Tools/Sounds/make_sounds.py`.
- `AshfordScene`, `EldaShopScene`, `GateScene` rewritten, `ShopRoom`, `Door`, `ClosedGate`, `DialogueSystem` (lines without a name), `BossRoom` (flag at the door, script only) changed, `DragPair` removed.
- Builders: Ashford/Build Elda Shop, Ashford/Build Town, Quests/Build Quests. New flags: `Ashford_InShop`, `Ashford_ReadNotice`, `Ashford_FollowedElda`, `Ashford_EnteredGate`, `Ashford_BossRoomDoor`.
- Test games with their own save: Tools > OpenWorld > Ashford > Test Game (1 to 8), then Load game in the title.

## New part 7 (2026-12-25, locked text): the ledger is out
- She takes the notice off the wall (`TakeTheNotice` in `EldaShopScene`, pose `Elda_Reach.png`), holds it while they talk (`Ashford_7_Safe`), folds it and puts it away. It hangs only until `Ashford_ShopTalk` is set.
- `Ashford_7_Page` is deleted. The ledger pictures (`Ledger.png`, `Ledger_Closed.png`, `Ledger_Names.png`) stay as finished art; no scene uses them.

## The pinch line in the clearing (2026-12-25)
- Its place is built (`ClearingScene.ThinksAloud`), silent until `Resources/Voice/Clearing_AfterScreen_2.mp3` exists.
- NOT tested: that it plays, its timing, the skip and stop rules of both lines. Part 7: saving and loading not repeated after the last small fix, part 5 and the walk to the gate not replayed.

## Parts 9 and 10 (2026-12-25)
- `DungeonStory` in `DGrade` (menu Build Dungeon Story): subtitles inside the gate, door talk, `Resources/Videos/BossRoom.mp4` (Draft3), the fight and its line. Test Game 9 starts inside the gate.
- Left as they were, waiting for the user: how the room is sealed, and Old Gulper's sprites. None of the 6 subtitle lines is recorded yet.
- Tested in one run: all of it in order, the video to its end. NOT tested: skipping the video, dying and coming back, saving and loading in between, walking the whole dungeon to the door, recordings with these subtitles, the new-game prologue after the change in `Prologue.cs`, the two clearing subtitles.

## Failed on the way
- Unity's command line stops waiting after 30 s: long builders need `--timeout 280` and to run in the background. Build Town takes minutes.
- The bread table at x 8.7 cut the bakery off in `routes_check.py`; at 8.95, 8.6 it is clean.

## What differs from the script, and why
- **The gate, part 8:** the crowd moves aside and the guards line up during a short moment of black, not by walking. He can arrive from any side, so walking them could take them through him.
- **The guards** stand in a row beside the gate, not across it: across it they would hide it and him.
- **Doors** open by walking against them, as everywhere in the game. Only the notice and the gate use F.
- **On the way to her shop** the life bar and hotbar are hidden, because he strolls as in the first part.
- **Closest face used** where the handoff tables name none. In the dark Elda has only a dark shape for a face.
- **"Find the boss room"** is done when he comes within 3 tiles of the boss door. That is in `BossRoom.cs`; see also "Parts 9 and 10".

## How to reach the scenes
Tools > OpenWorld > Ashford > Test Game, 0 to 8, then "Load game" in the title. It has its own save, gone when Play stops.
0 the blue screen in the clearing (then his voice), 1 arrival, 2 walk to her shop, 3 the tea, 4 the notice, 5 the night, 6 the morning and the sword, 7 walk to the gate, 8 the open gate.

## For Temper
- Mashing F and Esc through every talk, and holding a direction while a scene starts.
- Closing the game halfway in each part and loading again (new saves only).
- All sounds by ear: pouring, sip, cup, page, the door, and no voice on narrator lines.
- The silences at real reading speed: the lamp dying, the night, the morning.
- Frame rate in the square and in the shop; Low graphics.
- Controller, and other window sizes for the narrator box and the quest screen.
- "It is locked.": the box covers him, because the door is at the bottom of the room.
- Reaching Elda at the gate from the left, from below and between the guards.
- Leaving town in the middle of "Follow Elda to her shop" and coming back.
