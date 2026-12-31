# The necromancer, boss of the E Rank dungeon (card 72)
Look, moves and numbers chosen by the user, 2026-12-31. In the game.
User's words: "since this is an E dungeon but looks harder than the gulper, it should balance with a weaker boss", "a weak necromancer", and during the build: "summon 15 at start then continue summoning 3 after 10 summons of 3 summon another 15, killing those summons grants no exp". Later the same day, which replaces the 15: "necromancer should summon manyyyy enemies that will prevent the player fro comming near him, like 2/3 of the room atleast".

Chosen: fight "hides behind his dead"; look 4, the deer skull (`1_Looks.png`); rewards "sure Rare gear"; strength "a bit stronger".

| | |
|---|---|
| Life | 6,000 (Old Gulper 15,000) |
| Grave fire | three ovals, one after another, 45 each, 0.9 s warning |
| Bone hands | a marked line, 60, 0.9 s warning; twice after half life |
| The wall | at the start, can't be broken: about 84 skeletons (one in 14 an archer) over 80% of the floor. The usual life, half the damage. The warriors stand guard: they strike when he comes within 2.6 tiles and go back to their place |
| Raising | Then 3 (2 warriors, 1 archer) after every attack; 200 damage in the 2.2 s chant breaks it and he is tired. After ten groups that came up, the holes in the wall fill again. Never more than 100 standing |
| Half life | one giant, once |
| Dying to him | back to Ashford (user, 2026-12-31: "no need for a save point here if he dies he just goes back to Ashford"). No half-life start; the dungeon and he begin anew. Old Gulper keeps both |
| Fading | after 600 damage; then tired 4 s, because he has to be reached through the wall |
| First win | the Amethyst Ring, a potion, 1,500 EXP; later 120 EXP and the ring 15% of the time (user: "not too op gear, maybe a ring"; it replaces the sure Rare piece). Picture: `Tools/Redesign/Necromancer_Ring` |
| Every win | 2 F stones, 60% an E stone, an E piece (40% Magic, never Rare) |

The plan said 300 damage breaks the chant; 200 was built, because a Steel Sword deals only about 260 in that time. The name "Necromancer" is plain on purpose.

## How the art was made
Google Flow, Nano Banana 3, 3 pictures, none rejected. Order, `python -B`: `guide.py`, `preview_look.py`, `pose_guide.py`, `sheet.py`, `effect_guide.py`, `hands.py`, `anim_gif.py`. New sheets: copy `Necromancer.png` and `BoneHands.png` to `Assets/_Project/Art/Enemy/Boss`, then menu World Kit > 11. The fire is the skeleton mage's.
