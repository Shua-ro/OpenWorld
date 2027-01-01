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
2. DONE 2027-01-02 for Elda (from the start, user: "show from the start") and the hero with the cape (from the armour scene on) (`TalkFaces.wide`, `wideSince`; `EldaArtBuilder.BuildWideFaces`). Faces not drawn wide: `Talks.Nearest`. The town people too, from the start of the game: `town_sheets.py` makes their sheets in `final/`.

`Beside_Hero.png` and `Approved_In_The_Box.png` show her with the hero's final faces (`../Hero_Cape/final/`).

Not tested: Unity, the evening look, smaller screens.

## Bram, Tilly, Bertram and the innkeeper (APPROVED by the user, 2027-01-02: "yes, all good")
Asked by the user (2027-01-02, through the Orchestrator): "we need a tweak on those portraits like mc and elda which was closeup portraits zoomed out", then all at once.
- `cut/town/<Person>_<face>.png`: 15 faces, 96x96, shown whole at 3 screen pixels. `Town_All_15.png`: all. `Town_In_The_Box.png`: one of each in the talk box (all lines are made up).
- `town_wide.py` makes them, same way as Elda: close-up from `../Town_Portraits/faces/`, 0 changed pixels in all 15, on a body from `source/body_town/`.

| Body | Faces |
|---|---|
| bram_side | calm, puzzled |
| bram_front | firm, fond |
| tilly_front | calm, flat, happy, surprised |
| tilly_side | proud |
| bertram_right | calm, approving |
| bertram_left | appraising |
| inn_side | calm, curious, smile |

- Flow got two pictures per body: the close-up on green (`source/Guide_Town_*.png`, Bram's side `Guide_One_Bram_Side.png`) and the old chest-up portrait for the clothes. Prompts are under the pictures in Flow. A body drawn only for Tilly's surprised face came out in another style and is not used.
- Colours: the person's 44; from the collar down also 20 from the old portrait (steel, leather, apron). A screenshot of Flow shows Display P3 colours; the script can turn them back to sRGB (flag in `BODY`, off for the downloads).
- Tilly's shield from the old portrait is left out, so that her armour shows. Bertram's wide shoulder touches the frame.
- **The bodies are the originals** (`source/body_town/<body>.jpg`, 1024x1024), downloaded from Flow on 2027-01-02 with the user's yes. Final art. The look is the approved one, with cleaner edges.

## The hero in his hoodie (all 16 APPROVED by the user, 2027-01-02: "yes, all good")
**In the game** since 2027-01-02 (`TalkFaces.wideBefore`; sheet `final/Swordsman_Hoodie_Wide_Faces.png` from `town_sheets.py`). Seen in Play: one plain face at the inn, `proud` with its stars. Not tested: the other faces in their own scenes, the change to the cape in the armour scene, subtitles with his face.
User (2027-01-02, through the Orchestrator): "make him a wide hoodie version". For talks BEFORE the armour scene; after it his cape set stays (`../Hero_Cape/final/`).

- `cut/hoodie/<name>.png`: 16 faces, 96x96, shown at 3 screen pixels. `Hoodie_All_16.png`: all. `Hoodie_In_The_Box.png`: in the talk box with Elda, Bram, Tilly and Bertram (lines made up). Made by `hoodie_wide.py`.
- His approved close-ups (`../Hero_Portraits/final_B/`) lie on top unchanged: 0 changed pixels in 14. Two exceptions. **`confused`:** the close-up looks annoyed; on the cape set the user had it made clueless, and noticed the old one here ("i believe the confused face got changed?"). So eyes, brows and mouth come from `../Hero_Cape/final/Swordsman_Wide_confused.png`, the rest is the close-up (`Hoodie_Confused.png`: before, now, cape). **`scared`:** face, hair and neck are unchanged, but his old hood stood higher than on the body and stuck out, so the cloth beside face and neck comes from the drawing.
- Five bodies (`source/body_hoodie/`), head and body face the same way:

| Body | Faces |
|---|---|
| front | resolute, sorrow, stunned, proud, frozen_smile |
| right | serious, deadpan, puzzled, shocked, confused |
| tilt (right, head a little tilted) | half_smile, uneasy, tired |
| scared (right, blue skin) | scared |
| left | wonder, awkward |

- Flow as above, same project, 0 credits. Two pictures per body: the close-up on green (`source/Guide_Hoodie_h*.png`) and the clothes (the classic hoodie picture, later a finished body so that the hoodie stays the same).
- **The bodies are the originals** (`source/body_hoodie/<body>.jpg`, 1024x1024), downloaded from Flow with the user's yes. Final art.
- Not tested: Unity, the evening look, smaller screens.
