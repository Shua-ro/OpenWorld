# The necromancer, boss of the E Rank dungeon (card 72)
Look, moves and numbers chosen by the user, 2026-12-31. In the game.
User's words: "since this is an E dungeon but looks harder than the gulper, it should balance with a weaker boss", "a weak necromancer", and during the build: "summon 15 at start then continue summoning 3 after 10 summons of 3 summon another 15, killing those summons grants no exp".

Chosen: fight "hides behind his dead"; look 4, the deer skull (`1_Looks.png`); rewards "sure Rare gear"; strength "a bit stronger".

| | |
|---|---|
| Life | 6,000 (Old Gulper 15,000) |
| Grave fire | three ovals, one after another, 45 each, 0.9 s warning |
| Bone hands | a marked line, 60, 0.9 s warning; twice after half life |
| Raising | 15 (12 warriors, 3 archers) at the start, can't be broken. Then 3 (2 warriors, 1 archer) after every attack; 200 damage in the 2.2 s chant breaks it and he is tired. After ten groups that came up, 15 again. No limit to how many stand |
| Half life | one giant, once |
| Fading | after 600 damage; then tired 2.5 s |
| First win | a Rare E piece, a potion, 1,500 EXP; later 120 EXP |
| Every win | 2 F stones, 60% an E stone, an E piece (40% Magic, 5% Rare) |

The plan said 300 damage breaks the chant; 200 was built, because a Steel Sword deals only about 260 in that time. The name "Necromancer" is plain on purpose, and the death screen has no words of its own yet.

## How the art was made
Google Flow, Nano Banana 3, 3 pictures, none rejected. Order, `python -B`: `guide.py`, `preview_look.py`, `pose_guide.py`, `sheet.py`, `effect_guide.py`, `hands.py`, `anim_gif.py`. New sheets: copy `Necromancer.png` and `BoneHands.png` to `Assets/_Project/Art/Enemy/Boss`, then menu World Kit > 11. The fire is the skeleton mage's.
