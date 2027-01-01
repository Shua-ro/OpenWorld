# Meet in the middle, built (card 87, 2027-01-01)

Picked by the user. Real game pictures: `Game_Ashford_Before_After.png`, `Game_Forest_Before_After.png`. The idea: `../trial_M/README.md`.

## What changed in the game
- **Dark line** (24,20,26) in place of the brown outer line: trees and bushes (`TX Plant.png`), stones, pillars, chests, signposts and barrels (`TX Props.png`, so also in the dungeon), warp stone, the rocks of the clearing. Branches and inner lines stay brown, grass blades too.
- **Slimes** (8 sheets, every frame): a dark line outside the shape, a fifth less colour strength. Frames and hit boxes are the same.
- **Ashford:** ground in the clearing's grass colours with its flowers, warmer paving; the clearing's tree and bushes; hedges and the trees painted into the town's back and front recoloured. Daylight a little brighter and warmer (`TownBuilder.cs`, `dayColor`). Town rebuilt with its builder, minimap too. The night light is unchanged.

## Make it again
`py -B make.py` (from the originals in commit d34bcba), `py install.py`, in Unity Tools > OpenWorld > Ashford > Build Town. `bash shots.sh before|after [ashford|forest]` takes the pictures in a throw-away save.

## Checked
In the real game at noon and at 21:30: street, square, castle gate, forest road, first field, clearing. No errors in the console. Rebuilt scene against the old one: only tree and bush sizes and the daylight differ. Every slime pixel lies inside its frame. Grass on screen: Ashford (111,136,55), clearing (117,137,51).

## Not checked, or still different
- Not checked: fights, the dungeon with the new lines, story scenes in Ashford, dawn and dusk.
- Small trees in Ashford are bushes now; the large tree is taller and hides people behind it more.
- Old Gulper, skeletons and the houses are as before.

## The magic gate and the ride (built 2027-01-01)
Pictures: `Game_Gate_And_Ride_Before_After.png`.
- Ground of both places in the clearing's grass and road colours, with its flowers. The dead grey ground around the gate stays, nothing blooms there. The trees are Ashford's new ones. No extra daylight is needed here. Layout is the same.
- Again: `py -B make_gate.py` (originals from commit d34bcba; writes the sources in `Tools/Redesign/Rank_Unconfirmed/final` and `Tools/Redesign/Ride/final`), copy the two gate pictures to `Assets/_Project/Art/World/GatePlace`, then Tools > OpenWorld > Ashford > Build Ride To The Gate. Pictures: `shots_gate.sh start`, `ride after`, `gate after`, `stop`.
- Checked in the real game at noon and at 21:30, no errors in the console. On screen: grass (122,142,53), clearing (117,137,51); road (161,108,68), clearing (151,104,67).
- The hero is missing in the gate pictures because the test jumped out of the ride, where he is hidden. The whole scene from the yard to the gate was not played through.
