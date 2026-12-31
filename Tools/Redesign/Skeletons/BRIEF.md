# Skeletons of the E Rank dungeon (card 70)
Designs, attacks, animations and numbers APPROVED by the user, 2026-12-31. In the game. No boss yet (user: "no boss yet").
User's words: "have variations, skeleton warrior, a mage, a giant skeleton, and archer. skeletons are E rank because of theyre fragile and the only treat is the mage that has damage and archer".

| Kind | Life | Damage | EXP | Stone / gear | Attack |
|---|---|---|---|---|---|
| Warrior | 70 | 8 | 15 | 50% / 6% | short sword swing |
| Archer | 50 | 25 | 22 | 50% / 8% | keeps away, aims 0.9 s (still for the last 0.25 s), one straight arrow |
| Mage | 45 | 35 | 30 | 60% / 8% | red circle under him, after 1.1 s fire with skeleton hands |
| Giant | 220 | 18 and a push | 60 | 75% / 15% | slow slam on a marked oval |

The user said yes to 100% stones for the giant. The game's rule that 20% of kills give nothing (`LootRules.Nothing`) allows 75%.

## Pictures
`1_Skeletons.png` designs, `2_Animations.gif` all animations. Sheets: `Skeleton_*.png`, 8 columns (stand, breath, walk 1-3, wind-up, strike, hurt), rows Down, Right, Up, then falling apart; Left is Right mirrored. 96 px cells, giant 144, 48 PPU; the fire 32 PPU.

## How it was made
Google Flow, Nano Banana 3, 6 pictures, none rejected, 250 credits before the first. Order, `py -3.14 -B`: `guides.py`, `cut.py`, `preview1.py`, `pose_guides.py`, `sheets.py`, `effects.py`, `anim_gif.py`. By code: breathing, hurt, the second step, shadow, one outline colour. New sheets: copy to `Assets/_Project/Art/Enemy/Skeleton`, then menu World Kit > 11.
