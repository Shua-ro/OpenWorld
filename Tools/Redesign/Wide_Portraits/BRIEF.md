# Wide portraits of Elda (card 102): her approved close-ups, unchanged, on a body that faces the same way

The hero gets wide portraits so that his cape shows. The user picked "Both wide" (2027-01-01): Elda gets them too.

**Rule from the user (2027-01-02), shown on a picture of the hero:** the close-up face stays; everything else must fit it. "If the portrait is looking forward, then make the damn body forward". Refused: a front face on a side-turned skull and body. Also missed by the user: the seven front faces, when they were all turned to the side.

**APPROVED set (user, 2027-01-02: "it lookd good to me"):**
- `cut/approved/<name>.png`: 15 faces, 96x96, shown whole at 3 screen pixels (1920x1080), as the hero's. `Approved_Wide.png`: all. `Approved_In_The_Box.png`: three in the talk box beside the hero (the line under "sad" is made up).
- `approved_wide.py` makes them: the 48x48 close-up from `../Elda_Portraits/faces/` goes whole on a body from `source/body/`. Checked: 0 changed close-up pixels in all 15.

| Body | Faces |
|---|---|
| front_jacket | unimpressed, commanding, determined, anxious |
| front_low (only the hat; rest front_jacket) | hidden_shadow |
| side_jacket | polite_smile, sad, cold, sweet_smile |
| side_low | hidden_tears |
| back | hidden_back |
| front_armour | armour_dry, armour_glare |
| side_armour | armour_quiet, armour_smile |

**Older set, REPLACED, do not use:** `All_15_Wide.png`, `In_The_Box.png`, `cut/Elda_wide_<name>.png`, `cut.py`, `source/screen/` (redrawn faces, all turned to the side, 4 screen pixels). The user said "it's good" to it on 2027-01-02, then missed the front faces. `source/screen/front/` was refused. `preview.py` made the first test. `cut.py` is still needed: the new script uses its colours.

## How it was made
Google Flow, shuaaroramirez account (the user's choice), project "Jan 01 - 23:53", Nano Banana 3, 1:1, 0 credits. One picture per body: the close-up on green (`source/Guide_One_*.png`), prompt "zoom out, finish the same portrait, body faces the same way". Flow kept the close-up almost exactly, so the unchanged one fits on top. Prompts are under the pictures in Flow.
- Each body has its own pixel size and place, measured against its close-up (GRID in the script).
- Colours: the 44 of her close-ups and two teals for the jacket. No pixel painted by hand; up to 3 rows at the lower edge repeat the last one.
- A picture gets into Flow without the Windows file window: show it in a local browser tab, take a screenshot, drop it on the page. Flow's settings go back to 16:9 on a new visit.

**The bodies are read from the screen**, 6 to 7 screen pixels per drawn pixel. For the final art, download the 7 bodies from Flow (ask the user first) and measure GRID again.

## Known
- The steel is a bit more teal in the side armour than in the front armour.
- Her head stands lower in the frame than his, because of the hat.

## Still to do
1. Final art from downloads: ask the user first.
2. The hero in `Approved_In_The_Box.png` and `Beside_Hero.png` is his old version. The cape chat reports it refused and his 16 faces drawn whole instead (`../Hero_Cape/Whole_Faces.png`, about 101 drawn pixels across, hers 96), not approved yet: put the two side by side once he is.
3. Everyone else who talks is still close, so they look larger beside these two: not decided.
4. Build: as in "build" of `../Elda_Portraits/BRIEF.md`, with 96x96 at 3 screen pixels. Not written out yet.

Not tested: Unity, the evening look, smaller screens.
