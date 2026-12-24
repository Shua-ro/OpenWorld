# Dialogue polish: progress

**2026-12-24: DONE, built in Unity, committed locally (154cd8e, 566a9c8), not pushed.** The user chose my whole pick with strong thoughts ("i like it the new and strong thoughts", through the orchestrator). How it works: `ARCHITECTURE.md`, "How the box behaves". Built by **Tools > OpenWorld > Build Dialogue UI**; pictures by `make_ui.py`. Game pictures: `game/`.

**Different from the mockups:** people without a face, the stone and notes show no listener (the name would seem to belong to the wrong face). If only one person speaks in a conversation, only that face shows, unless the other was there less than 10 s before.

**Open:** a real playthrough by hand (speed, feel, sound), a built .exe, long names. In a 4:3 window the camera shows the blue outside the map: older, not the box.

**Words (Story Director, 2026-12-24):** parts 1 to 4 and the clearing are correct, speakers and thoughts too. Parts 5 to 8: the nine old lines in `WORDS_CHECK.md` all go in round 2, and "No. I do not believe you." moves from `Ashford_8_Doubt` to the night (7b); part 8 then opens with her pulling out the sword.
**Waiting for the user:** in part 2 her face shows before he turns around, which spoils "....Elda...?". Picture `7_Before_He_Turns.png`: a dark shape until he turns. Same question for the talk in the dark in 7b (round 2). Not built.

## What is wrong (seen in `Elda_Shop/game/round1` and the code)
- `Panel` is cut 6 px from the edge (`Sprite("Panel", 6)`), its corners are about 9 px: they get smeared. The ornament of `Title_Panel_1` is stretched too, and the name is drawn over it.
- The frame is drawn at twice the pixel size of words and world (`ArtScale` 0.5), two frames inside each other. One short line in a box 288 px high.
- A thought differs from speech only by slanted letters. All faces are in the same place. The guard has no face, so nothing shows who speaks.
- `Dim` is a flat 25% grey over everything. `DialogueSystem` switches the box on and off in one frame; faces change in one frame.
- The figures themselves are not hidden by the box in these shots. The shop scenes (parts 5 to 7b) were judged from the empty room and the code only: no picture with the box exists yet.

## Ranked list (most effect for least work first) and my pick
1. Box (`1_Box`): SOFT. One frame, cut 9 px, 1 art pixel = 3 screen px, 228 high, words 4 screen px per font pixel (font size 21.33 on the 640x360 canvas; check that it is sharp at other window sizes), name plate as wide as the name.
2. Motion (`6_Motion.gif`): box rises 20 canvas px and fades in, 0.35 s; words start 0.15 s later; faces and thoughts cross-fade 0.3 s. Unscaled time. A key press must still skip it.
3. Thoughts (`2_Thoughts`): STRONG. No box, words on a dark fade, his face without a frame (same size, no zoom).
4. Faces (`3_Faces`): STRONG. Hero always left, others right, the listener darkened 55%. `StoryScene.Say` passes no portrait, so the listener's last face must be remembered.
5. Light (`4_Light`): SOFT. Edges x (120,120,150)/255, middle not dimmed, centred on the speakers.
6. Speaker bubble (`5_Who_Speaks`): only for people without a face. The scene must say which figure speaks.

`0_All_Together` = picks 1, 4, 5. `1b_Longest_Line` = longest line of the whole script, with both faces.
Mockups: `python Tools/Redesign/Dialogue_Polish/mock.py` and `motion.py` from the repo root. The ground behind the old box is pieced together from the other real shots; a strip at the far left is mirrored.
Not allowed: full-screen faces, zoom on portraits, retouched faces, changed words.


## Dark shape: DONE (2026-12-24)
The user said "dark". While the speaker is "???" the face is a dark shape; it shows in the next conversation without "???" (part 2: "....Elda...?"). Played parts 1 to 3 in Unity: right, no errors. Picture: `game/6_dark_shape.png`. This replaces the waiting question above.
