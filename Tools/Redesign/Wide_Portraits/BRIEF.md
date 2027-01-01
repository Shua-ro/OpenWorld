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

**The bodies are the originals** (`source/body/<body>.jpg`, 1024x1024), downloaded from Flow on 2027-01-02 with the user's yes; GRID was measured again on them and the colours are taken as they are. They replaced the screen reads; the 15 portraits look the same, a little cleaner.

## Known
- The steel is a bit more teal in the side armour than in the front armour.
- Her head stands lower in the frame than his, because of the hat.

## Still to do
1. The four town people: see the last part. Anyone else who talks is still close: not decided.
2. Build: as in "build" of `../Elda_Portraits/BRIEF.md`, with 96x96 at 3 screen pixels. Not written out yet.

`Beside_Hero.png` and `Approved_In_The_Box.png` show her with the hero's final faces (`../Hero_Cape/final/`).

Not tested: Unity, the evening look, smaller screens.

## Bram, Tilly, Bertram and the innkeeper (sample, waiting for the user's yes)
Asked by the user (2027-01-02, through the Orchestrator): "we need a tweak on those portraits like mc and elda which was closeup portraits zoomed out". **Only the sample is drawn: Bram, calm.** The other 14 faces wait for the yes.
- `Town_Sample_Row.png` (hero, Elda, Bram side by side), `Town_Sample.png` (in the talk box; both lines are made up), `cut/town/Bram_calm.png` (96x96).
- `town_wide.py` makes them, same way as Elda: close-up from `../Town_Portraits/faces/`, 0 changed pixels, on `source/body_town/<body>.png`, in the person's own 44 colours. The body is a screen read; for the final art download it from Flow (ask first), then set its grid again and colour strength 1.
- Flow got two pictures: the close-up on green (`source/Guide_One_Bram_Side.png`) and his old chest-up portrait for the clothes (`source/Guide_Clothes_Bram.png`). The prompt is under the picture in Flow.
- Bodies still to draw: Bram front (firm, fond), Tilly front (calm, flat, happy, and surprised if it fits) and side (proud), Bertram side to the right (calm, approving) and to the left (appraising), innkeeper side (calm, curious, smile). Bram puzzled goes on the sample's body. The clothes come from their old portraits in `Assets/_Project/Art/Npc`.
- The pick is on the dashboard: `Tools/Dashboard/choices/wide-bram.json`; delete it after the answer.
