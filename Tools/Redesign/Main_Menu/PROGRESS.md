# Main menu look (2026-12-24)
## BUILT 2026-12-25 (local commits, not pushed)
All of `BRIEF.md` steps 1 to 5. How it works: `ARCHITECTURE.md`, "The main menu".

Different from the brief: the fireflies stay still (they are painted into the picture); a click on "Esc  Back" also goes back, so the mouse alone is enough; the big letters got their own font file `monogram (Hard)`, because the old one rounds big letters; the card shadow is as in the picture (the chosen one a little darker, not smaller).

**Temper list, still open:** three full slots and the delete way back; unreadable and newer saves; delete with mouse and double click; only mouse; F held through all pages; Settings from the title and from pause with every row; Esc everywhere; window sizes 1280x720, 1366x768, 2560x1440, ultra-wide; Graphics Low (nothing moves); back to title and new game twice in a row; prologue skipped and quit halfway (slot stays empty); the menu in a real build (the glow material's shader).

## Before the build
State: design APPROVED by the user 2026-12-24, architecture planned in `BRIEF.md`. Nothing built, nothing under `Assets` touched, no commit. Step 0 (cloud art) is done: `art/`, `Main_Menu_Moving.gif`, made by `cut_world.py` and `preview.py`. Movement approved. Next: the build, in a NEW session the orchestrator starts when the quest system is committed and Unity is free.

User on round 2: the idea for the load screen is right (picture follows the selected save's class). The main menu needed fixing: no portal as background, instead the world from very high up at sunset; hero choice as floating cards with portraits, a question mark for every class without a design.

## Screens now
1. `1_Main_Menu.png`: New game, Load game, Settings, Quit over the sunset world. Selected = gold bar and gold text with a soft glow.
2. `2_New_Game_Cards.png`: four floating cards. Swordsman = approved face from `../Swordsman_Game/Portraits_Original.png`. Archer, Mage, Saint = "?" and "Coming later". Selected card higher, gold, glowing.
3. `3_Load_Game.png`: 3 save slots with Continue and Delete; background = the selected save's hero waking up (Swordsman in the circle). An empty slot should show the sunset world (not drawn).
Moves: clouds in layers, river glitter, town windows, slow camera drift; cards bob gently, each a little out of step.

## For the build (check the code first)
- Slots leave the title screen: `GameMenu` needs New game and Load game rows and two new pages. New game uses the first empty slot; with 3 full slots it must send the player to Load game to delete one, never overwrite.
- No save: Load game is grey, New game selected. With a save: Load game selected.
- The save must know its class. Today "Level N Swordsman" is fixed text in `GameMenu.DrawSlot`, and a hero name is shown if there is one.
- Keep: delete question, two error texts for saves, Settings (Sound, Screen, Graphics, Back), Quit, keys W S, F, Del, Esc and mouse. A D is new for the cards.
- Clouds need cutting into layers. Flow screenshots are 1600x900; one drawn pixel is not a whole number of screen pixels: snap to a grid.

## Files
`round3.py` draws the three screens (uses `drafts.py`, `round2.py`). `source/`: Flow screenshots. `round1/`, `round2/`: older drafts; the four heroes and Mage pictures there are NOT approved designs.

## Open
- "OPEN WORLD" is the working name (memory `game-names`). Suggested extra, not in the drafts: a "Continue" row for the newest save.
- Not drawn: Settings page, delete question, error rows.

Flow (second account): 8 pictures in all, none rejected, balance still 250 afterwards. Click the edit box and check it has the cursor before typing: otherwise letters act as shortcuts.
