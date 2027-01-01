# Card 88: what makes a pixel game feel alive, and what ours lacks (2027-01-01)

Research only, nothing built. [M] = measured or read in our files, [S] = source, [J] = judgement. Looked at real game pictures, sprite sheets, clips and code; the game was not played for this.

## Answer

**The direction is right, but the order should change.** Most of card 88 is already in the game: lights, particles, hit freeze, a wind-up, the pixel font. More of it will not remove "pictures moving". That feeling has a plain cause: **our figures are mostly one picture that is pushed around.**

## The evidence [M]

How much of a figure is newly drawn from one walk picture to the next, after allowing for a small shift of the whole part:

| | Head | Body | Legs |
|---|---|---|---|
| Hero, from the side | **0%** | 29% | 71% |
| Hero, from the front | **0%** | 15% | 38% |
| Elda, from the side | **0%** | 32% | 63% |
| Elda, from the front | **0%** | 9% | 38% |

- The head is about half of a chibi figure. Hair, hat and face never move; the head only goes one pixel up and down. Elda's long hair does not swing.
- A standing slime has **one** picture, so it is frozen. Walking, medium slimes have 4 pictures and small ones 2.
- Trees, bushes, grass and flowers never move. Only cloud shadows, leaves, fireflies and mist do.
- Walking leaves no trace: no dust, no moving grass.
- Figures glide between pixels: snapping is off in the Pixel Perfect Camera. In Ashford the hero's pixels are also smaller than the town's (48 against 32 to a tile). Both belong to card 86.

## The list on the card, against the game [M]

| Wish | In the game now | Missing |
|---|---|---|
| 2D lights | Yes: clearing, road, town, shops, dungeon | Little. Sword hits and skills could flash |
| Pixel particles | Leaves, fireflies, boss drops and sparks, bits at a death | Step dust, dash dust, hit sparks on normal enemies |
| Hitstop of 2 to 4 frames | Yes: 0.05 s (3 frames), critical 0.08 s (5) | Nothing |
| Anticipation | Yes: 0.08 s, sword goes back | Only the arm moves; the body does not lean or crouch |
| Squash and stretch | Old Gulper; walking medium slimes; the death effect | A hit slime only turns red and hops |
| Pixel font | Yes, monogram | Achievement box uses a smooth font, perhaps on purpose |
| Own borders | Yes, on talk boxes and life bars | Nothing urgent |

## What the sources say

- Six walk pictures are enough for most pixel games, eight is a good balance [S1, S2]. **We have six, so more pictures is not the answer; better drawn ones are.**
- The head should be lowest when the foot lands and highest when the legs pass [S1].
- Hair and clothes should keep moving on their own, a little behind the body [S3].
- Wind-ups make an action bigger but slow the player, so they suit enemies more [S3]. Ours is short enough; keep it.
- Squash and stretch can be done by scaling, but drawn pictures look better [S3]. **For us: drawn only.** Scaling makes uneven pixels, which card 86 forbids. Today the death effect and Old Gulper do scale.
- Uneven pixel sizes, too many near-equal colours and too much detail are what people name as signs of AI pixel art [S4, S5; blog level]. Those are cards 86 and 87.

Not found: trustworthy numbers from Hyper Light Drifter, Eastward, Sea of Stars or CrossCode, so none are used.

S1 [Slynyrd, walk cycle](https://www.slynyrd.com/blog/2024/5/24/pixelblog-50-human-walk-cycle), S2 [Slynyrd, intro to animation](https://slynyrd.com/blog/2018/8/19/pixelblog-8-intro-to-animation), S3 [12 principles](https://cxong.github.io/2023/03/12-principles-of-animation), S4 [Why AI pixel art looks fake](https://dev.to/handsupmin/why-ai-pixel-art-looks-fake-and-how-i-turned-it-into-real-pixel-art-5b1b), S5 [The grid never lies](https://discover.oreateai.com/discover/the-grid-never-lies-how-to-spot-ai-in-pixel-art-and-digital-sprites) (S4 and S5 read as search summaries only).

## What helps most against the complaint [J]

1. **Walks with life in them.** Hair, hood and Elda's hair and skirt follow a little late; the body dips when a foot lands. Hero first, then Elda.
2. **Nothing stands frozen.** Slimes breathe; grass, bushes and tree tops sway in two or three drawn steps.
3. **The world answers.** Dust at steps and dashes, grass that bends, sparks at a hit, a drawn squash for a hit slime.
4. **The whole body swings.** Lean back, then into the cut.
5. Lights, font and borders: leave them as they are.

One pixel size (card 86) should be decided first: new walk pictures must be drawn at the final size, or they get drawn twice.

## Next, after the user's answer

Short clips, now against new, on a real game picture: the hero's walk (soft and strong), then a small scene with slimes, grass and dust.
