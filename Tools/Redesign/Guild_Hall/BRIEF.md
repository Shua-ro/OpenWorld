# Adventurers Guild hall and registration (card 103): art and build plan

**STATE 2027-01-02: BUILT in Unity** (`Editor/GuildHallBuilder.cs`; `export.py` makes `final/` from `pieces/`, then run Build Guild Hall). Words: `../../../Guild_Registration_Script.md` (locked, not changed).

Pictures: `1_Hall.png` the hall, `2_Crystal.png` E then D with the talk box, `3_Card.png` the D rank card, `4_Faces.png` the seven new faces. The talk box, the card and the crystal's light are drawn here by script: in the game the real dialogue frame is used.

## Chosen while drawing, not confirmed
- One fixed view of 20 x 11.25 tiles. Six empty tables on the left, two with the seven adventurers by the fire.
- The clerk stands in the third window; five are shut. The board (card 81) hangs left of the desk and does nothing yet.
- Adventurer 1 is the bearded man, Adventurer 2 the woman with the green hood. The other five do not speak.
- The clerk has no name, as in the script.

## How it was made
Google Flow, shuaaroramirez account, project "Jan 02 - 09:02", Nano Banana 3, 0 credits, one try for each of the five pictures (`source/`). `guides.py` (what Flow was given), `cut.py` (`pieces/`), `hall.py` (the view), `show.py` (pictures 2 to 4). All with `py -3.14 -B`. Floor, fire, wall lamps and door are the inn's and the armour shop's. One seated man and one mail shirt are used twice (mirrored), the red cloak is also used in blue. The people stay at full size (1 drawn pixel = 1 room pixel): heads match the hero. The clerk is clipped to the window opening, x 88 to 116, y 16 to 46 in `Counter.png`, and sorts behind the sill.

## The build plan (done)
1. Zone `GuildHall` with a builder like `ArmourShopBuilder`, a `Places` file, and the guild's door in town (`TownBuilder`, shut today).
2. Story part after `AsInEarned_Armour`: a quest to the Guild, the scene, its talks and faces. Crystal light E then D, the rank card.
3. At the card: `StoryFlags.Set(GuildGates.Registered)`. Afterwards talking to the clerk calls `GuildMapScreen.Instance.Show()` (`../World_Map/BRIEF.md`).
4. Story Check, tests, a quick play from Story > Start From.

Chosen while building, not confirmed: the quest is called "The Adventurers Guild" with the step "Register at the Adventurers Guild"; the crystal stays on the desk afterwards.
