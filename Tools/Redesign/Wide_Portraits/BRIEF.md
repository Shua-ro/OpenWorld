# Wide portraits of Elda (card 102): all 15 faces drawn, NOT APPROVED YET

The hero gets wide portraits so that his cape shows. The user picked "Both wide" (2027-01-01): Elda gets them too. Then, on the way: **"You can use the position of the closeup, like just zoom them out you know"**: every wide face is her close-up, zoomed out, same head position and expression. Keep this for anyone else who gets wide portraits.

- `All_15_Wide.png`: each close-up with its wide version under it. `In_The_Box.png`: three of them in the talk box.
- `cut/Elda_wide_<name>.png`: the 15 faces, 96x96, one drawn pixel = one pixel, standing on the lower edge. Names and looks: table in `../Elda_Portraits/BRIEF.md`. `Elda_wide_calm.png` is the first test, not one of the 15.
- `cut.py` makes all of these from `source/screen/`. `preview.py` made the first test (`Side_By_Side.png`, `Both_Wide.png`, `Only_Hero_Wide.png`). Run with `py -3.14 -B`.

## Size and colours
About 64x77 drawn pixels (armour 68). The box shows 72x72 of the 96x96: columns 12 to 83, rows 16 to 87, at 4 screen pixels each (1920x1080), same pixel size as the wide hero. The lowest 8 rows are not seen. The close-ups are 48 across at 6 screen pixels, so coarser.
Colours: the 44 of her close-ups and two teals for the jacket. No pixel was painted by hand.

## How it was made
Google Flow, shuaaroramirez account (the user's choice), project "Jan 01 - 23:53", Nano Banana 3, 1:1, 0 credits. Prompts are under the pictures in Flow.
- **Side-facing ones:** four equal calm Eldas on one sheet (`Guide_Calm_x4.png`, `Guide_Armour_x4.png`), only the face changed. She stays at the same place and size.
- **Front-facing ones** (unimpressed, commanding, determined, anxious, hidden_shadow): the close-up at 40 of 82 drawn pixels on green (`Guide_Front_Hat.png`, `Guide_Front_Rest.png`), Flow drew the rest around it.
- **armour_dry, armour_glare:** Flow kept turning her head, so the close-up was set on the armour body first (`Guide_Front_Armour.png`) and Flow closed the gaps.
- A picture gets into Flow without the Windows file window: show it in a local browser tab, take a screenshot, drop it on the page.

**Read from the screen**, 3.5 screen pixels per drawn pixel. For the final art, download the six sheets from Flow (ask the user first) and cut them again.

## Known
- Her hat is rounder in the five front-facing ones than in the side-facing ones, and her head turns between lines, as in the close-ups.
- armour_dry and armour_glare: the head is a little taller than in the other two, and a faint line is left in the hair over the forehead.
- cold and sad differ less than in the close-ups: look at them in the game.

## The hero changed (2027-01-02, from the cape chat, not approved yet)
He now has his approved close-up faces unchanged on a wide body: 96x96 drawn pixels at 3 screen pixels (`../Hero_Cape/cut/approved/`, script `../Hero_Cape/approved_wide.py`). Elda is at 4, so the pixels no longer match; her head is about the same size as his. Side by side: `Beside_Hero.png`, made by `beside_hero.py`. `preview.py` and `cut.py` still show his old face.

**Open question to the user:** (A) keep these 15 as they are, or (B) do the same for her: approved close-up faces unchanged, at 3 screen pixels, only hat top, hair and clothes new. For B nothing is drawn yet. It needs wide drawings of her at 48-pixel face size in 96x96 (now the face part is 40 of 82): hat front, hat side, hat low, back, armour front, armour side. The sheets here can be the guides.

## Still to do
1. The user says yes or names the faces to change.
2. Everyone else who talks is still close, so they look larger beside these two: not decided.
3. The hero's other wide faces: the cape chat.
4. Build: as in "build" of `../Elda_Portraits/BRIEF.md`, with the 72x72 part above. Not written out yet.

Not tested: Unity, the evening look, smaller screens.
