# Slower story, ROUND 1 (Ashford parts 1 to 4): DONE 2026-12-24, committed locally, not pushed; the user plays it next
Stroll with control (2.2 tiles a second, normal is 3.6), three thoughts in any order, a memory flash (the square by day, then a hard cut to the empty night) and his shock in the normal box (the full-screen close-up was built, the user hated it, removed the same day: no zoom on faces), Elda behind him, one guard. See ARCHITECTURE.md, "The first story scene".
- Commits: `d40569c`, then `1fc44b7` (close-up out), then the memory flash. Nothing unfinished in Unity, test script removed.
- The user chose the memory flash ("sure just make it good"). Numbers to tune: `MemoryLight.cs` (colours, haze) and `AshfordScene.Memory()` (seconds).
- Session `graphics-dialogue` (local_55a0f7d9-8edd-43b0-97f9-bf9bc35b9b9a) works on better dialogue scenes: mockups first, builds only when Unity is free.
- ROUND 2 waits for the user's play: parts 5 to 7b, the free morning, part 8 when he talks to Elda, the blanket (`blanket/`, approved), the crooked lamp goes out for good (`CrookedLamp.Working`, needs a story flag).
- Faces that do not exist: a blank shock in his new look (used: "shocked"; `Tools/Portraits/Swordsman/blank_shock.png` is the old hero), and Elda smiling with cold eyes (used: "suspicious").
- `Elda_Raise.png` (raised hand) is not used any more; the file stays.
- Tested by script on copies of saves: two orders of the thoughts, all keys, 266 places for the two of them, closing after two and after three thoughts, an older save, High and Low, parts 1 to 8 in one run.
Open tests: by hand at reading speed (is it slow enough?), by ear (crowd fading, her step), from the clearing with the real warp, a controller or long play in the square before the third thought, a built .exe.

# Townspeople of Ashford: DONE 2026-12-24, committed locally, not pushed
Two each of Lady, Worker, Old_Woman, Gentleman, Market_Woman, all walking, plus the one vendor in his stall. Table `Routes` in `TownBuilder.cs`; `Crowd` is gone; `routes_check.py`: 0 problems. Picture: `../Ashford_Town/Square_Ten_Walkers.png`.
- Choices: one Gentleman walks on the bridge (the checker now keeps only its mouth free); waits are 3 to 5 s instead of 4 to 7; the two of a kind stay at least 7 tiles apart, but in this small square both are often on one screen.
- Tested by script on copies of saves: 6 minutes of game time (sped up 6 times), hero in everybody's way twice, parts 1 to 7 (all hidden, back, walking), frame rate not lower. Not tested: by hand, built .exe.

# In Unity: DONE 2026-12-24 (shop room and Ashford parts 5 to 7), committed locally, not pushed
- Zone `EldaShop`, builder `Editor/EldaShopBuilder.cs`, scene `World/EldaShopScene.cs`; see ARCHITECTURE.md, "Elda's shop". End flag `Ashford_ShopTalk`.
- Tests passed in Play on copies of saves. Game pictures: `game/`.
- `light.py` makes the light pictures and two ground shadows in `Assets/_Project/Art/World/EldaShop`.
- Elda's lines follow the noble wording the user locked on 2026-12-24, also in parts 1 to 4.
- Choices of the build: she walks up to him before "No one in this town knows that name" (the box covers her at the door); "Then tell me what you know of that gate" comes while she walks round the counter; the door in the room is closed except in the scene and when he leaves.
- Not done: trade window (prices), part 8. In the square she still glides (parts 1 to 4 do not use `Elda_Walk.png`).

## Open tests (belong in the Temper checklist; that edit was blocked in the build session)
Seen on 2026-12-24 in the editor at 1920x1080 by script, Graphics Low: parts 1 to 7 in one run, an older save, stopped in the middle, by day and in the evening, in and out, every line fits. The user has not playtested it.
- [ ] By hand, reading at a normal speed: the door, the walk up to him, collar, punch, her way round the counter, the slam
- [ ] By ear: door, lock, punch, slam (nobody has listened to them)
- [ ] A whole New Game in one go, from the video to the end of part 7
- [ ] Closed with Alt+F4 or the window's X in the middle of parts 5 to 7
- [ ] The scene with another sword, or none, in his hand
- [ ] In the room while it gets dark at normal speed
- [ ] Attacking, dashing and dropping things in the shop
- [ ] Other window sizes: black around the room, nothing else
- [ ] A built .exe

# Elda's shop, inside: progress
**2026-12-24: the user approved the room and the open door (`final/Door_Open.png`).**
**STATE 2026-12-24: room APPROVED by the user ("Approve the room"). STEP 4 DONE: `final/` (25 files), `LAYOUT.md`, `BRIEF.md`. Next: the Unity session.**
- Rebuilt from `final/` only: matches `Room_Day.png` and `Room_Evening.png`; largest colour difference 2 of 255, in under 800 of 2,073,600 pixels (rounding in the shadows). Walk and order tests passed.
- Counter is now top, front, scale, ledger and lamp. Bare wood was continued from the same row. The open door's dark opening was made see-through, because it would have hidden the hero; the user has not seen the open door yet (`Final_Check.png`, lower half).
- Solid boxes are deeper than in `room.py`, so the hero is never hidden whole. Not tested in Unity.
- `source/Room1_*`, `Room2_*`: guides (`guides.py`) and screen copies of the three Flow pictures (Nano Banana 3; the third only swapped the gear cabinet for `Cabinet_Boxes`, 250 credits seen before; balance not read again afterwards). No download made.
- `cut.py` makes the 26 single pieces in `pieces/` (32 PPU). `room.py` places them (all positions are its lists at the top), adds shadows, people and light, and runs a walk test: door to talking spot straight and free, punch spot, behind the counter, chairs all reachable, no wrong overlaps.
- Code-drawn, not from Flow: only flat wall beams, shadows and light. Not tested in Unity.
- Notes from before step 4 (splits and door are solved now): the counter is one piece with scale, ledger and lamp on it (split them, the hand slam needs the counter); the stones are painted into their cabinets (split if goods must change); `Door_Open` exists but is not shown yet; door hides the hero's legs while he stands in it; the buy and sell window fits over the left half, about x 0.3 to 9.8, y 0.5 to 8.6 tiles.

**2026-12-24: the user chose LAYOUT B, THE SALON** (through the orchestrator; exact words: "go with B, she will act like Faustus and ange from path of exile"). `Layout_B.png` is the plan to follow; A and C are not used. `layouts.py` drew the sketches (py -3.14, Pillow only): all positions of B are in its function `B()`. The sketches are plans only: the final art comes from Google Flow. 

## What she is: a mana stone broker
The user, through the orchestrator, 2026-12-24: "only the stones, gears... we have blacksmith shop innit?" So she trades **mana stones only**: no gear, swords, armour or potions as goods, and no materials (not confirmed).
- Goods: stones on velvet and in small boxes (many F and E, few D and C, **no S**), brass scale, open ledger, small safe, tagged parcels.
- Nothing may hint at HER sword or that she is undercover. No copy of Path of Exile's art, no reuse of our loot sprites. Goods stay separate pieces.

## Research, what we use
The searches found real shop fittings, but little on layout; lines marked * are our own design judgement.
1. Rebuilt chemists of the time (Hull, York Castle, Beamish): a heavy dark wood counter in front of tiered shelves, with rows of jars and glass-fronted cabinets.
2. Period fittings: drawers below, glazed shelves above, brass edges, sometimes a clock or an arch as the centrepiece.
3. Furniture is kept in proportion to people and wall height (slynyrd.com, Pixelblog 35).
4. *Eye order: Elda, counter, door, goods. A plain dark green panel and two lamps behind her; busy shelves beside her, never behind her head.
5. *Goods in small groups per shelf with gaps: few and neat looks expensive, full looks like a market.
6. *Light in pools: brightest at the counter, darker corners, dim side rooms.
7. *Three layers: wall and shelves, counter and people, low front wall. At least 1.5 tiles of free floor on the main way.

## Fixed in all three
- Door in the middle of the front wall, as outside. Front wall cut low, the door leaf stands full height so closing and locking can be seen. Street in front.
- Left and right: dim stock room and stairs of the same house, scenery only. No plain dark filler (the user disliked it in town).
- Colours from `../Ashford_Town/Elda_Shop.png`: dark green, cream, walnut, brass; wine red carpet.
- Elda's feet about y 4.0, counter foot 5.0 to 5.15. The sword is never drawn.
- Dropped without drawing: a round counter in the middle of the room (weak background for Elda, no room for the punch).

## Weak points
A: safest, a little stiff; the window covers part of the counter. B: way in is slightly diagonal. C: least space for the window (about 6.6 tiles), and she needs a flap in the counter.

## Mana stone main colours (from Assets/_Project/Art/Items/ManaStones)
F brown-gray 796f67, E pale gray 8c9b9f, D green 2ca25f, C blue 3c79c1, B orange e78b26, A red c11e37, S violet 553272 with gold f1bc3f.

## Open
Nothing for the art. The user may want to see the open door.

### Round 2 (slower parts 5 to 8, 2026-12-24)
Done. State, tests and pictures: `ROUND2_PROGRESS.md`.
