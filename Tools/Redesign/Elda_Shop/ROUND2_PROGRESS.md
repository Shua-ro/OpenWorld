**FLASHBACK DONE**, commit `0934c86`. Video: `Tools/Redesign/Elda_Shop/game/flashback.mp4` (no sound in it), strip: `game/flashback_strip.png`.

# Slower story, ROUND 2 (Ashford parts 5 to 8, before the dungeon)
Started 2026-12-24 21:21. Words and staging: `Ashford_Script.md` only. How it works: ARCHITECTURE.md, "Elda's shop".

## Decisions
- Story flags, each set at the end of its part, so a closed game goes on from the last one: `Ashford_LampOut` (after 5b), `Ashford_ShopTalk` (after 7, as before), `Ashford_Slept` (while it is black), `Ashford_Morning` (he is up). Then `Ashford_Dragged` and `Ashford_AtTheGate` as before.
- Her smile did not exist in the small figures: `Elda_Actions/smile.py` changes 3 or 4 pixels round the mouth of the approved cells (`Elda_Smile.png`). Nothing is drawn new.
- A glow in the window did not exist either: `night.py` makes `Light_Window` (the crooked lamp through the curtain), `Light_Moon`, and the evening light in parts, one per lamp.
- The stone she straightens is a green one from the shop's own cabinet (`stone.py`). It always lies on the counter.
- Before the counter slam she has the cold face ("suspicious"), not the shouting one: the script says she does not shout until then.
- Silences: a key can't skip one, at the most it makes it half as long (`StoryScene.Silence`).
- He shivers three times at the end of the night, before the black: "You were shivering."
- After the talk in the morning the blanket stays on the floor where he left it, until part 8.
- The day goes on during the free morning (14 minutes, then dusk). Elda waits at any hour.

## Report (2026-12-24, evening)
**State: built and committed locally, not pushed.** Parts 5, 5b, 6, 7, 7b, the free morning and part 8 up to the closed gate. The gate stays closed; the dungeon is not part of this round.

### What to load
- **Slot 2** (Ashford, first evening, before part 1) plays all of parts 1 to 8 the new way. A New Game does too.
- Slot 3 is after the old part 8: there only the dark crooked lamp is new.
- The real saves were never opened by the tests (copies in another folder).

### Older saves
- After the old part 7, on the first evening: the night starts when he is in the shop. If he has left the town since, it is day and Elda waits at the counter for part 8 (he misses the night).
- After the old part 8: goes on as before, at the closed gate.
- The crooked lamp is out in all of them.

### Closing the game in the middle
A part starts again from its beginning: 5b goes back to the door being locked (part 5), the night to the talk at the counter with the lamps lit. Closed while it is black: he wakes up in the morning.

### Pictures
`game/round2/`: 1 lamp still on, 2 lamp out, 3 night talk, 4 blanket in the morning, 5 "Did you--", 6 free morning in town, 7 the sword, 8 the sub quest.

### Passed (played in the editor by a test script, on copies of saves, no console errors)
- Parts 1 to 8 in one run, 121 lines read; the words of parts 5 to 8 match `Ashford_Script.md` (89 of 89 lines).
- Closed and loaded: in the middle of 5b, after 5b, in the dark, in the free morning, at the sub quest screen. Loaded from a save with the state "black screen, before the morning".
- Older saves: after the old part 7 (in the shop, in the town and in through the door, after leaving the town), after the old part 8.
- Free morning: out through the door into the town by day; loaded there and back in; F at the counter starts part 8.
- Crooked lamp out by day, by night on Low and on High; the other lamps burn.
- Bag, map, F, dash, W, skills, Esc, Shift and the attack click pressed all the time in the silences from part 5 to the gate: no line skipped, no window opened, no attack or dash.
- "Enter Gate" and its notice after part 8.

### Not tested
- By hand at reading speed: whether the silences feel right. The script reads much faster than a person.
- By ear: no sound was listened to.
- A real New Game in one go (the full run started in Ashford, before part 1).
- Controller, a built .exe, other window sizes.

## After the playtest (2026-12-24, late evening)
- **Flashback:** two thoughts lead into it, the world changes around him in 1.6 s, 4 s clear day, 0.9 s back, 0.8 s of silence. No cut, no full light. His thought in it goes by itself; the user changed it to "(This is exactly how I remember it.)". The lengths are fields of `AshfordScene`, "The memory".
- The soft light in the middle is 10%, not 35%: with 35% the picture got much brighter than the day itself, which looked like a flash.
- He is never moved while he can be seen: if Elda has no room behind him, he walks a few steps before the thoughts. She fades in with the night.
- **Yellow arrows** over the well, the bakery and the crooked lamp (asked by the user): at the edge of the screen when the place is outside, gone after the thought. Picture: `game/arrows.png`.
- Checked in Play, no console errors: two different last places (lamp, bakery), High and Low, about 14 ms a frame in both; bag, map, F, dash, W, skills, Esc and Shift pressed all through the memory on Low: nothing opened, nothing hung, afterwards night, nobody there, Elda behind him, all pictures solid again. Not checked: the sound by ear; a walk to all three arrows by hand.
- **Green edge:** taken out of `Swordsman_Faces.png` with `Elda_Actions/degreen.py`; alpha, size and eyes unchanged. The other `Swordsman_*.png` show the old hero, have no rim and were left alone. Before and after: `game/portrait_green_edge.png`.
- **Elda's arm (version A, approved by the user):** new `Pair_Collar.png` with 13 cells, `Elda_Smile.png` made again; the new cell 12 (she has let go) shows for 0.16 s before cell 0. One run of part 5 and 5b: every pose in order, no console errors. Pictures: `game/elda_arm.png`; portrait without the green edge: `game/portrait_in_game.png`.

## For Temper (not tested)
- The silences and the flashback at reading speed, by hand; walking to all three yellow arrows.
- All sound by ear: the crowd swelling and going dull in the flashback, the lamp, the counter slam.
- A real New Game in one go up to the closed gate.
- Esc and the pause menu while the arrows show; a game closed in the middle of the flashback.
- Controller, a built .exe, other window sizes.
