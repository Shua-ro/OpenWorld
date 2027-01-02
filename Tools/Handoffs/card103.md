# Card 103 hand-off: Adventurers Guild registration, art done, next chat builds (2027-01-02)

**DONE 2027-01-02: built in Unity. What is there now: `Tools/Redesign/Guild_Hall/BRIEF.md` and ARCHITECTURE.md, "The Guild hall". The rest of this page is the old plan.**

**State:** art drawn, nothing in Unity, nothing committed. **The user has NOT said yes yet:** last question was "Should I build it like this?", after they had the clerk's position corrected. If they start this card with "build", that is the yes; otherwise show `1_Hall.png` and ask.

## Read, in this order
1. `Guild_Registration_Script.md`: locked words, do not change.
2. `Tools/Redesign/Guild_Hall/BRIEF.md`: what was drawn, choices not confirmed, build steps.
3. `Tools/Redesign/World_Map/BRIEF.md`, "For card 103": the flag and the call for the map.
4. Memory note `unity-automation`, before the first Unity step. `Tools/Story_System/RULES.md` for the story part.

## Settled
- User: art from Google Flow, shown first, built after the yes. Downloads for this art were allowed.
- User (card 102): the guild quest comes only after the armour scene, so the part goes `after: AsInEarned_Armour`.
- `World_Map/SYSTEM.md`: gates count from the day he registers; the two earlier ones do not.

## Art, in `Tools/Redesign/Guild_Hall`
- `pieces/`: room pieces, people, seven 96x96 faces (wide, as the town people's). Floor, hearth, lamp and door come from `Armour_Shop/pieces` and `Inn/final`.
- `hall.py` holds every position in room pixels: divide by 32 for tiles, y down, bottom centre. That is the same system as `ArmourShopBuilder`.
- **Traps:** the window in `Counter.png` is painted dark, not see-through: put the clerk ABOVE the counter, already clipped to 28x30 (x 88 to 116, y 16 to 46 of the piece). The bare table, the blue cloak, mirrored people and cut-off seated people are made inside `hall.py`; export them as files. There is no `final/` folder yet.
- Only one picture per person: no breathing or blinking, no clerk from the side. E, D, the crystal's light and the big card are drawn by `show.py` as a mockup only.

## Build
Copy the nearest: `Editor/ArmourShopBuilder.cs` (room, door, lights), `Editor/ArmourPromiseBuilder.cs` and `Scripts/World/ArmourPromiseScene.cs` (scene), `Resources/Places/ArmourShop.asset`, `EldaArtBuilder.BuildWideFaces` (faces). `TownBuilder.cs` keeps the guild's door shut today (line 213). At the card: `StoryFlags.Set(GuildGates.Registered)`; talking to the clerk afterwards: `GuildMapScreen.Instance.Show()`. The board hangs there and does nothing (card 81).

## Open
- Name and wording of the quest: no words from the user yet.
- Card 105's map was committed but, by the last report, not play-tested.
- Not measured with `Style_Critic/measure.py`; evening light not drawn.

## When done
Delete `Tools/Dashboard/choices/guild-hall.json`, move row 103 in `Playtest_Cards.md` and the GitHub board to Check, say what was not tested. Commit only this card's files: many other changes in git status are not ours (`Tools/Dashboard/dashboard.py` too). No co-author. Push only on the user's word.
