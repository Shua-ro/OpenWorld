# Quest system: progress (2026-12-25)

Built and quickly checked in Unity. How it works and how to add a quest: `ARCHITECTURE.md`, "Quests" and "Add a quest".

## Texts, NOT confirmed by the user yet
They are in `Assets/_Project/Resources/Quests` and can be changed in the Inspector.

| Quest | Kind | Step | Arrow |
|---|---|---|---|
| Back in Ashford | Main | Look at the well, the bakery and the crooked lamp 0/3 | on each one still left |
| The Next Morning | Main | Talk to Elda | on Elda; in town on her shop door |
| The One That Swallows | Sub | Defeat Old Gulper alone. Reward: ??? | none, the gate is closed |

## Decisions
- Quest progress is not saved. It is worked out from the story flags, so old saves are right by themselves.
- A goal is a flag plus, if wanted, a target. That is why a step's arrows go away one by one.
- "Talk to Elda" is finished by `Ashford_Dragged`. During the talk itself the list is hidden. If the game is closed in the middle of the talk, the quest is still there, like the talk.
- "Talk to Elda" starts with `Ashford_ShopTalk` + `Ashford_Day`, not with `Ashford_Morning`. So it also comes in older saves that left town before the night was written.
- "Defeat Old Gulper" is finished by `Boss_OldGulper`. An old save that already beat him never sees this quest. Decide when the gate opens.
- From another zone the arrow only knows doors that lead straight to the target. On the road there is no arrow, only the text.
- The list stands a bit above the middle of the screen (the user, 2026-12-25). One number: `FromTop` at the top of `QuestTracker.cs`.
- Arrows at the edge of the screen stay clear of the minimap, the list, the health bar and the hotbar.
- Build Quests never changes a quest that exists.

## Later
- Clearing tutorial: its hints are key tips (`TipBox`) shown by `ClearingScene`, not quests. To move it over: one quest asset with its goals on the flags it already sets (`Clearing_Slimes`, `Chest_Camp`, `Clearing_Done` ...), targets in `ClearingBuilder`, and a decision which tips stay as key tips.
- Quest log, rewards, sounds, affinity: hang them on the events of `Quests`.

## For Temper (not tested)
- Play the evening through to the gate without shortcuts, and the real night scene up to the bed. The walk to bed was run alone, by day.
- Real old saves: before the night existed, after the old part 8, Old Gulper already beaten.
- Key mashing at the moment the third thought closes.
- Controller.
- Other window sizes, very small and very wide.
- Frame rate with the list and arrows on, Low graphics.
- Death while a quest is on the list; bag, skill tree, world map and pause menu open and closed.
- More quests than fit on the screen: the last ones wait without a sign that there are more.
- A real quest with several steps. Only tried with a test quest: the next step came, its slide was not looked at.
- Other led walks in the story, now that he turns by the longer way: `MakeRoom` in the square, the gate.
