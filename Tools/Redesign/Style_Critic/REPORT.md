# Style critic: does our art hold together? (card 87, 2027-01-01)

**Direction A was picked on 2027-01-01, after trial pictures of all three: brief in `trial_A/BRIEF.md`. On hold: "meet in the middle" (`trial_M/README.md`) is waiting for the answer.** Before that: direction B was picked. Its trial screen (`trial/README.md`) was **stopped the same day: "Not better than today: stop"**. The reason was the blurriness, not the idea. Do not build B from it. Crisp pictures since then: B in `trial_B2/README.md` and C in `trial_C/README.md` (user: "no need for it"), A in `trial_A/README.md`, picked.

Looked at: real game screenshots of 2026-12-24 to 2026-12-31, and the sprite files. Critique only, no new art. [M] = measured (`measure.py`), the rest is judgement. Not repeated here: light, pixel grid, motion (`../Pixel_Setup`, `../Palette`, `../Game_Feel`).

## Verdict

**No, it does not hold together. But single pieces are mostly good.** There are two faults, and they need different cures:

1. **Clashes.** The game is drawn by at least four hands: a bought forest, Ashford from Google Flow, toy slimes, painted faces. This is the smaller fault.
2. **The style itself.** Yes, it is part of the problem. Ashford, our most consistent place, still gives the "AI picture" feeling. It is the look a generator gives when nobody sets a rule: black line around everything, brown and olive, every brick drawn, every object equally important. Nothing in it says "this is our game". Fixing only the clashes gives a tidy game that still looks like everyone's.

**What a person would do and our art does not: leave things out.**

## The clashes, worst first

| # | What | Why it clashes | Picture |
|---|---|---|---|
| 1 | **Forest against Ashford** | Forest trees: no dark line, leaf by leaf, mustard yellow, nearly twice as large. Ashford trees: 97% dark line, smooth ball, dark green [M]. The ground changes as well: soft painted patches, then hard outlined stones. Walking into town feels like starting another game. | `1_Two_Worlds.png` |
| 2 | **Faces** | Hero and Elda are smooth paintings. Bertram, the innkeeper, Bram and Tilly are clean pixel portraits. They meet in the same talk box. **The new hero faces add a third kind:** his blocks are 3 times as large as on Bertram's group. | `2_Portraits.png` |
| 3 | **Everything in Ashford shouts** | Guild, paving and flower boxes have as much drawing as the hero, and the same black line. He is grey and dark blue with almost no colour (0.12; slime 0.66) [M]. The eye goes to the guild door. | `3_Everything_Shouts.png` |
| 4 | **Monsters are four families** | Slimes: toys, no dark line. Old Gulper: glossy and realistic, 100% dark line. Nobody would guess they are related. Skeletons: about half their pixels are single specks, slimes 15 to 18% [M]. | `6_Side_By_Side.png` |
| 5 | **Grass and dirt** | Large soft blobs that look like camouflage. Beside a finely drawn hero they look like a blurred photo. This is the largest area on the screen in the first hour. | `4_Field.png` |
| 6 | **Interface** | Five kinds of box in one picture. The life bar is the brightest thing on the screen, also in the dark boss room. Armour icons have up to 300 colours, the potion 9 [M]. | `7_Interface.png` |
| 7 | **Sizes** | The hero (38 pixels) is taller than the inn door (29); the guild door next to it is 63. Small heads and doors are normal in such games, but the rule must be the same for all. | `5_Doors.png` |

## What is good: keep it

- **Small people:** hero, Elda, guards, townspeople. Same proportions, same way of drawing. The best part of the game.
- **Bertram, innkeeper, Bram, Tilly:** the best faces.
- **Ashford in the evening:** dark violet, few warm windows. The only place with a mood of its own. It works because the dark hides most of the detail.
- **Dungeon stone:** calm, so hero and monsters stand out.

## Three directions

No drawing times: nobody has measured them. Counts are pictures in the project; some may be unused.

| | A. Ashford is the rule | B. Quiet world, drawn people | C. Ink and shadow |
|---|---|---|---|
| **Idea** | Everything gets Ashford's black line and way of drawing | Walls, ground and trees lose most of their detail and get a soft coloured line. Only people, monsters and usable things keep the dark line and fine drawing | Like a manhwa page: large black shadow shapes, 2 to 3 tones per thing, one strong colour per place |
| **Clashes** | Solves most; not 3 | Solves all | Solves all |
| **"Looks like AI"** | Hardly helps | Helps a lot | Helps most |
| **Redraw** | Forest: 3 trees, 6 bushes, about 10 stones and props. The ground. 8 slime sheets | All of A, plus about 30 Ashford pieces (houses, lit houses, wall, paving, props) and about 70 indoor pieces | Nearly everything: most of about 380 pictures, and every person with all walk pictures |
| **Faces** | The same in all three, see below | same | same |
| **Stays** | Ashford, rooms, dungeon, people | People, skeletons, Old Gulper, dungeon; layouts of town and rooms | Layouts only |
| **Cost** | Small | Middle | Very large |
| **Risk** | Tidy, but still ordinary | Can look empty if done badly | Breaks the choice to keep today's colours and light; months of good work thrown away |

**My pick: B, tried on one screen first.** It goes at the cause and keeps the best part, the people. Start with the south gate of Ashford only: one house, paving, one tree, one lamp. If that screen does not clearly beat today's, stop there and do A.

B keeps today's colours and light. It is not setup C of card 86, which was not picked: the pixel size stays.

## Decide before building: the hero's new faces (card 89)

They are approved, and his expressions and pose are better than before. But put in alone they make clash 2 worse. Two ways out:
- **Redraw his 16 faces as finely as Bertram's**, keeping the approved poses and moods. Then Elda's (up to 28) follow in the same way. My pick: the fine faces already exist for four people, and they show Elda better.
- **Keep his faces and redraw everyone else coarse:** up to 38 pictures.

## A rule so it does not come back

Google Flow falls back to its own style each time. Cleaning up afterwards did not help (see `../Pixel_Setup/cleanup_test`). So for any direction: first one page with six approved sample pieces and the rules (line, number of tones, detail, door and head size), attach it to every prompt, and measure each result with `measure.py` before it goes in.

## Not checked

- The game in motion, and anything in Unity.
- Skeletons and the necromancer inside a real dungeon screenshot: only their sprites. `6_Side_By_Side.png` shows them at the larger size from card 86.
- The world map, skill tree and crafting windows.
- The cost counts come from file lists, not from a list of what each scene really needs.

Pictures: `mark.py`. Numbers: `measure.py`.
