# Slower story, ROUND 2 (Ashford parts 5 to 8, before the dungeon)
Started 2026-12-24 21:21. Words and staging: `Ashford_Script.md` only.

## State
- Code, words and light pictures are in; tests are running. Nothing committed yet.

## Decisions
- Story flags, each set at the end of its part, so a closed game goes on from the last one: `Ashford_LampOut` (after 5b), `Ashford_ShopTalk` (after 7, as before), `Ashford_Slept` (while it is black), `Ashford_Morning` (he is up). Then `Ashford_Dragged` and `Ashford_AtTheGate` as before.
- Her smile did not exist in the small figures: `Elda_Actions/smile.py` changes 3 or 4 pixels round the mouth of the approved cells (`Elda_Smile.png`). No new drawing.
- `WindowGlow` did not exist: `night.py` makes `Light_Window` (the crooked lamp through the curtain) and the parts of the evening light, one per lamp, plus moonlight.
- The stone she straightens is the F stone from the bag, always on the counter.
- Silences: a key can't skip one, at the most it makes it half as long (`StoryScene.Silence`).
- He shivers at the end of the night, before the black: "You were shivering."
