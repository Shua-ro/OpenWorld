# Build brief: everything follows Ashford (card 87)

Picked by the user on 2027-01-01 from `Today_And_A_road.png` and `Today_And_A_field.png`. Nothing is built yet. Ashford, rooms, dungeon and people stay as they are; layouts and walking space stay too.
**Not built:** the user picked "meet in the middle" instead (`../build_M/README.md`).


## The rule
- One dark line, 1 px, around trees, things and monsters. Ground has no line.
- 2 to 4 flat tones per material, large clear shapes, no single-pixel leaf noise.
- Colours of `Assets/_Project/Art/World/Ashford` and `GatePlace/Gate_Place_Ground.png`. Ground tones: grass (107,109,41), (93,97,38), (77,84,36), (119,118,49); road (122,103,74), (130,111,80), edge (101,85,60).
- One pixel size, as in setup B of card 86.

## Step 1: art, no Unity
1. **Sample page first, the user says yes or no:** 1 large and 1 small forest tree, 1 bush, 1 rock, a piece of ground with road edge, 1 slime, next to Ashford's tree and the hero.
2. Then the rest: at least 4 forest trees (two make the wood a pattern), about 6 bushes, 10 stones and props, fence, gate pillars, ground, water edge, warp stone line, 8 slime sheets (every frame).
3. Keep some flowers and lighter places: the loss of warm light was the weak point of the trial.

Helpers: `ashford_rule.py` (ground, slimes, fence, pillar), `../measure.py` (check line, colour strength and detail against Ashford).

## Step 2: into the game, after card 86 is finished
It changes the same pictures and the camera. Only one chat uses Unity.
- Ground: `Assets/_Project/Editor/MapBake.cs` (menu Map > 6. Paint Ground), `MapGround.cs` (4. Dress Ground), `Art/World/Map/Ground`.
- Trees and wood: `MapFill.cs` (5. Fill Forest), `ForestPainter.cs`, shadows `MapShadows.cs` (2. Add Shadows), water `MapWater.cs`.
- Clearing and warp stone: `ClearingBuilder.cs`; light `MapLook.cs`.
- Slimes: `Art/Enemy/Slime`; same frame sizes, so hits and animation stay.

## Done when
The walk from the clearing to Ashford looks like one place by day and in the evening, trees block and hide as before, slimes are easy to see and hit, and the user has said it is right. Before and after pictures of the real game.
