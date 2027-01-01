# Wide portraits of Elda (card 102): all 15 faces, one head angle, APPROVED by the user 2027-01-02 ("it's good")

The hero gets wide portraits so that his cape shows. The user picked "Both wide" (2027-01-01): Elda gets them too.

**Rule from the user (2027-01-02): head and body face the same way, and the same way in every face.** About the set copied from the close-ups: "angle is all over the place", "where the design is looking in front why the hell is the body still angled??". Seven close-ups face the front and eight the side; on a wide picture with a body that looks wrong. So all 15 now use her side-turned head (only `hidden_back` turns away), and only eyes, brows and mouth change. Seven therefore no longer have the head position of their close-up.

- `All_15_Wide.png`: the set. `In_The_Box.png`: three in the talk box (the line under "sad" is made up) beside the hero's newest picture.
- `cut/Elda_wide_<name>.png`: the faces, 96x96, one drawn pixel = one pixel, standing on the lower edge. Names and looks: table in `../Elda_Portraits/BRIEF.md`. `Elda_wide_calm.png` is the first test, not one of the 15.
- `cut.py` makes all of these from `source/screen/`. REFUSED, do not use: `source/screen/front/` (front-facing heads on the turned body). `preview.py` made the first test.

## Size and colours
About 64x77 drawn pixels (armour 68). The box shows 72x72 of the 96x96: columns 12 to 83, rows 16 to 87, at 4 screen pixels each (1920x1080). The lowest 8 rows are not seen. The close-ups are 48 across at 6 screen pixels, so coarser.
Colours: the 44 of her close-ups and two teals for the jacket. No pixel was painted by hand.

## How it was made
Google Flow, shuaaroramirez account (the user's choice), project "Jan 01 - 23:53", Nano Banana 3, 1:1, 0 credits. Prompts are under the pictures in Flow.
- **Side-facing ones:** four equal calm Eldas on one sheet (`Guide_Calm_x4.png`, `Guide_Armour_x4.png`), only the face changed. She stays at the same place and size.
- **sad, commanding:** drawn again 2027-01-02 on a sheet of their own, two tries each.
- Flow's settings go back to 16:9 on a new visit: set 1:1 again, or the faces come out too small.
- A picture gets into Flow without the Windows file window: show it in a local browser tab, take a screenshot, drop it on the page.

**Read from the screen**, 3.5 screen pixels per drawn pixel. For the final art, download the sheets from Flow (ask the user first) and cut them again.

## Known
- hidden_shadow and hidden_tears: the hat is rounder than in the others, because it is pulled down.
- hidden_tears differs from hidden_shadow only by the tear.

## The hero changed (2027-01-02, from the cape chat, not approved yet)
He now has his approved close-up faces unchanged on a wide body: 96x96 drawn pixels at 3 screen pixels (`../Hero_Cape/cut/approved/`, script `../Hero_Cape/approved_wide.py`). Elda is at 4, so the pixels no longer match; her head is about the same size as his. Side by side: `Beside_Hero.png`, made by `beside_hero.py`. `preview.py` still shows his old face.

Putting her close-up faces unchanged on a body, as for him, was offered; the user did not answer it, but they face two ways, which is what they refused. Open: her pixels are coarser than his (4 to 3). His faces turn three ways too, each with a body drawn for that direction.

## Still to do
1. Final art: ask the user for the downloads from Flow, then cut again.
2. Everyone else who talks is still close, so they look larger beside these two: not decided.
3. The hero's other wide faces: the cape chat.
4. Build: as in "build" of `../Elda_Portraits/BRIEF.md`, with the 72x72 part above. Not written out yet.

Not tested: Unity, the evening look, smaller screens.
