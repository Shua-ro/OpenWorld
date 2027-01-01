# The hero's portraits (card 89): research, 2027-01-01

Question: are the portraits moving in the right direction, and should they become pixel art? Answer: **yes to pixel art. Keep his design, size and framing; replace the way he is coloured and posed.** The user picked style C; see `BRIEF.md`.

## What is wrong now (measured, `0_Why_Not_Pixel.png`)
1. Too many colours. One face, sampled to its 96x96 drawn pixels, has about 2,000 colours. His small sprite (standing, boots) has 20; Bertram's portrait has 47. Cheek, hair and eye are soft gradients, which reads as a shrunk painting.
2. Smoothing. The faces are 400 and 448 pixel cells, shown Bilinear in a 96 window, so the edges are blended again.
3. He is not the same person twice: the portrait has tan skin, the small sprite is pale.
4. Every face has the same pose: same head angle, same shoulders. Only eyes and mouth change, a few pixels each. `serious` is the most used face in the talks. So his personality hardly shows.

What is already right: 96x96 at 3 screen pixels per drawn pixel (1920x1080) is the same pixel size as the UI around it.

## What others do
- Stardew Valley portraits are 64x64 each (forums.stardewvalley.net, nexusmods.com/stardewvalley/articles/1459).
- Village Monsters: 48x48 base. With no budget for animation, its developer leans on writing and portraits for personality. Lip sync was tried and called possibly distracting (josh-bossie.itch.io/village-monsters/devlog/249628).
- Why generated pixel art looks fake: blurry borders, several colours in one pixel cell, no steady grid. The fix is fewer colours and one colour per cell (dev.to/handsupmin, a post that also promotes its own tool).
- Not found: a good source on why some pixel games use smooth, high resolution portraits. It is a real style, but it needs a deliberate contrast; ours sits in between.

## Limits from earlier decisions
- 2026-12-23: the user refused three redrawn or recoloured tries and wanted the original sheet. Going to real pixel art reopens that, so it needs the user's yes.
- Keep: tired eyes, navy hair, gray hoodie, cold and laid-back, small smiles, semi-anime, the quieter version of comedic faces.
- Elda, the innkeeper and the others must follow later, or he will look out of place beside them. Not part of this card.
- Colours: the user kept today's (card 87), so the faces use those of his small figure.
