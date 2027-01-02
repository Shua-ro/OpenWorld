# World map with gates at the Guild clerk (card 105): what is built

The rules in words: `SYSTEM.md`. This page: where each part is, the numbers chosen while building, and what is left.

## Parts

| Part | File |
|---|---|
| Every number, place and dungeon | `Assets/_Project/Scripts/Guild/GuildRules.cs` |
| Which gates are open, the way in and out, points and pay, what is saved (`SaveData.guild`) | `Scripts/Guild/GuildGates.cs` |
| The map screen | `Scripts/Guild/GuildMapScreen.cs`, built by **Tools > OpenWorld > Build Guild Map** (`Editor/GuildMapBuilder.cs`) |
| How a gate of each rank looks | `Resources/GuildGates`, `Scripts/Guild/GuildGateLook.cs` |
| The pictures | `python Tools/Redesign/World_Map/export.py` makes `Art/UI/GuildMap` from `world_map.py` and `screens.py` |
| Tests | `Editor/Tests/GuildTests.cs` |

## For card 103 (registration, the clerk)

- When he gets his card: `StoryFlags.Set(GuildGates.Registered)`. From then on the gate place outside Ashford only shows a gate he chose on the map.
- At the desk: `GuildMapScreen.Instance.Show()`. It pays what he cleared and opens the map.
- Until then: **Tools > OpenWorld > Test > Guild** in Play mode.

## Numbers chosen while building (all in `GuildRules.cs`, easy to change)

- Three gates open; a new one 18 to 30 hours after one is cleared. 13 places around Ashford, 6 more in the empire at C Rank.
- As D Rank: about 72% E, 15% F, 13% D, never two F or two D at once. With 25% of the new ones a C gate shows too, for 3 days; once he is C Rank it stays.
- 10% are really one rank higher, and then the last party is "1 of 4 back" or "Nobody back".
- Pay by true rank: F 40 bronze, E 1 silver, D 3 silver, C 8 silver. The sheet shows the pay of the posted rank.
- Life and damage against an E gate: F 0.7 and 0.7, D 1.8 and 1.5, C 3 and 2.2. First guesses, not played.
- Mana stones are always by chance; a higher gate (true rank) only makes better ones likelier (user, 2027-01-02). When one drops, F / E / D in percent: F gate 96 / 3.8 / 0.2, E gate 93 / 6.5 / 0.5 (as everywhere), D gate 82 / 16.5 / 1.5 (as at night), C gate 68 / 28 / 4, B gate 52 / 40 / 8. How often one drops, the stones a boss always leaves and what elites add stay the same. The sheet says it in words by the posted rank: poor, normal, better, great, best odds.
- Two dungeons: Old Gulper's (slimes) and the Necromancer's (skeletons).

## Left

- Handmade story gates: wait for their stories.
- More dungeons, other enemies and bosses in the same dungeon.
- The pictures use the suggested looks (`1_Look_A`, `2_Fog_B`, `3_Icon_A`, `4_Details_A`); the user has not picked. Others: `LOOK`, `MIST`, `ICON` in `export.py`, then Build Guild Map.
- C Rank comes as a line on the map; the clerk stamping the card is a scene for card 81 or 103.
