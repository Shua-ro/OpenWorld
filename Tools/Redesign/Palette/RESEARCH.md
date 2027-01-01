# Palette and visual cohesion: research (card 87, step 1, 2027-01-01)

**Verdict: half right.** Cohesion is a real fault, but pouring Endesga 32 or Resurrect 64 over the game does not fix the complaint and makes it uglier. The sprites are mostly fine. What lies on top of them is not: smooth light, in thousands of colours.

## What good pixel games do
- One pixel size, hard edges, few colours that are used again everywhere. The usual signs of AI pixel art are the opposite: uneven grid, hundreds of colours, soft edges. ([Retro Diffusion](https://retrodiffusion.ai/blog/ai-pixel-art-isnt-pixel-art), [Rangy](https://rangy.ai/blog/ai-pixel-art/), [Pixel Art Workshop](https://pixelartworkshop.com/guides/identify-ai-pixel-art-tells); all three sell tools.)
- Colour reduction alone does not repair the grid or shapes (same sources).
- Lightness first, hue second: shapes must read in grey. ([Voidless](https://voidless.dev/tutorials/guides/pixel-art-color-palette-theory))
- Shadows cooler, lights warmer. Already our rule: `../Shading_Guide.md`.
- Palettes: [Resurrect 64](https://lospec.com/palette-list/resurrect-64), [Endesga 32](https://lospec.com/palette-list/endesga-32).
- Not found: a good source with numbers for hero against background. Our contrast order in the Shading Guide stays the rule.

## Our game, measured (`measure.py`, `research_test.py`; file data from `../Pixel_Setup/textures.csv`)
| What | Result |
|---|---|
| Single sprites | Good: hero 24-25 colours, skeletons about 27-31, Old Gulper 38, slimes 5-8. Hand-made sprites: about 8-32 |
| Whole screen | Ashford by day 19,246 colours, evening 52,829, boss room 12,063 (with HUD) |
| Why | Full-HD soft lamps, glow, dark corners, mist and cloud shadows over the sprites |
| Outliers | TopdownBasic props about 8,400 colours, Elda's cabinet 3,385, water 1,111, armour icons 222-347 in 36x36 |
| Hero against ground (lightness 0-1) | Hero 0.48, grass 0.47. Only his outline and dark hair part him from it |
| Strong contrast (spread) | Hero 0.22, inn 0.16, guild 0.16, path 0.08, grass 0.03: the houses pull the eye almost like he does |

## The test (`research_day.png`, `research_evening.png`, `research_boss.png`)
- **Resurrect 64 as a filter:** 36-46 colours, but pink paving, green spots under the lamp, a greenish face, and Old Gulper melts into the floor. Rejected.
- **One pixel size alone:** small change in a still picture; the lamp light stays smooth. (Corrected: the hero's broken eyes in these test pictures came from my sampling, one pixel off. In the game he has the same pixel size as the town.)
- Endesga 32 was not tested. It has half the colours, so the same fault is likely.

## Direction that should work
1. **Our own palette**, about 48-64 colours, built from the colours the user already likes, with cool shadows and warm lights. Resurrect 64 only as a model for its order.
2. **Light in 3-4 hard steps** on the pixel grid instead of smooth glow. Largest effect.
3. **Calmer background:** less contrast in houses and paving; hero, enemies and usable things keep the strongest contrast.
4. **Outliers** redone in the palette.

Needs card 86 (one pixel size) with it. "Pictures moving" may also come from the motion (the hero is a cut-out puppet): cards 86 and 88. Stills cannot show that; not checked here.
Shown since then in `A_soft.png`, `B_strong.png`, `C_day_strong_night_soft.png`; how to build: `BRIEF.md`.
