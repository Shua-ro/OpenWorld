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
