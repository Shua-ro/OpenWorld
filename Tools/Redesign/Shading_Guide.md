# Shading guide (map and clearing)

Written 2026-12-23 for "Improve the clearing and map graphics". The middle colours are measured from the tiles already in the game. The other steps, the opacities and the sizes are chosen defaults: tune them by eye.

## 1. Rules
1. **One light: upper left, a little in front.** Top and left faces are light, right and lower faces are dark. This matches the TopdownBasic pack. Never mirror a shaded prop (`flipX`): its light would come from the wrong side.
2. **Shade the form, not the outline.** Think of a box, ball or cylinder first. No shading that follows the edge all the way round (pillow shading), and no bands of tones that hug each other (banding).
3. **Shadows change hue, not only brightness.** Darker = cooler, lighter = warmer, 5 to 20 degrees per step. No pure black, no pure white.
4. **Tones:** ground 3 (it must stay quiet), props 4, trees and big stones 5. Small items 3 plus one highlight pixel or line.
5. **Contrast order:** hero and enemies strongest, then things you can use, then props, then ground. If the ground draws the eye, reduce its contrast, do not raise everything else.
6. **Texture in clusters** of 3 to 8 pixels, with empty areas between. No single stray pixels, no even noise, no smooth gradients or blur on sprites.
7. **Outlines:** 1 pixel. Props: the pack's brown `#4f2913`, never black. Leave it lighter or open on the lit upper-left side. Ground tiles have no outline.
8. **Whole pixels only.** Do not scale or rotate sprites by odd amounts. World art is 32 PPU; hero, items, circle and ground text are 48.

## 2. Shadows on the ground
Colour `#39160a` at 30% (alpha 77), as baked into the pack. At night: `#0a0c1e` at 40%. Two parts:

| Part | Shape | Opacity |
|---|---|---|
| **Contact** | Flat ellipse at the base, 80 to 100% of the base width, height 1/4 of its width, hard edge | 45% |
| **Cast** | From the base to the lower right, about 1/3 of the object's height, hard edge | 30% |

- Small things (items, hero, enemies, pebbles): contact only.
- Trees: a wide leafy ellipse under the crown, about 75% of its width, plus a small contact shadow at the trunk.
- **Low stones** (lower than they are wide, or lying flat): no ellipse and no normal cast. Instead a dark strip that follows the stone's WHOLE bottom edge, corner to corner, 1 to 2 pixels thick, 45%. Optional cast: at most 2 pixels to the lower right, 30%. Never a shadow under only the lowest corner: that makes the stone look balanced on its tip. If it still does, let 1 to 3 grass pixels cover that corner so it sits in the ground. Trees and tall props keep their normal shadows.
- Walls and cliffs: a 4 to 6 pixel strip of shadow along the bottom, and 1 light line on the top edge.
- Overlapping shadows must not become darker: put them on one layer. Do not add one to a sprite that already has it (`... with Shadow.png`, the clearing's rock and stone: check first).

## 3. Day ramps (dark to light)

| | Shadow | Dark | **Base** | Light | Highlight |
|---|---|---|---|---|---|
| Grass | `#3f4a1c` | `#566019` | **`#72751b`** | `#8f8d2b` | `#aba03f` |
| Dirt | `#5a4530` | `#7d6c39` | **`#9a844b`** | `#b39a5c` | `#ccb676` |
| Stone | `#4a4350` | `#665f58` | **`#878579`** | `#a19e8f` | `#bdb8a2` |
| Water | `#262c52` | `#323f68` | **`#3a576b`** | `#5b7f92` | `#a9c3cc` |
| Leaves | `#2f3a20` | `#4a5316` | **`#676a15`** | `#8b8632` | `#aaa04a` |
| Bark | `#3a2a2c` | `#563915` | **`#7a6a5c`** | `#a09488` | `#c0b6a4` |

- **Grass:** 85% base, 10% dark, 5% light. Vary it with large soft-shaped patches (3 to 8 tiles) of dark, not with more tufts. Tufts gather near trees, rocks and paths.
- **Dirt:** broken edge against grass, 1 dark pixel line on the grass side so the path sits lower.
- **Stone:** light top, base front, dark right side. Cracks: shadow colour with a light pixel on the lower right.
- **Water:** dark in the middle, light at the bank, highlight only as short horizontal lines (2 to 6 pixels). A shadow strip under the upper bank.
- **Trees:** light clumps upper left, shadow lower right and under the crown. Trees at the back: one step darker, less contrast.
- **Two grass packs:** Piyoya's `#96bc20` is far brighter than TopdownBasic's `#72751b`. Do not show both next to each other; tint or replace one.

## 4. Night clearing
**Paint in day colours and let the light make the night.** Never paint night into a sprite as well: it would be darkened twice. `nightColor` in `ClearingScene.cs` (0.24, 0.29, 0.50) multiplies every lit colour. Results, for checking screenshots:

| | Dark | Base | Light |
|---|---|---|---|
| Grass | `#151c0c` | `#1b220e` | `#222916` |
| Dirt | `#1e1f1c` | `#252626` | `#2b2d2e` |
| Stone | `#181c2c` | `#20273c` | `#272e48` |
| Water | `#0c1234` | `#0e1936` | `#162549` |
| Leaves | `#12180b` | `#191f0a` | `#212719` |

- These are close together, so grass and trees can melt into one dark mass. Try (0.32, 0.38, 0.60) first if shapes get lost.
- Light only what matters: circle, text, sword in the rock, warp stone, path. Leave the forest edge dark. Pools of light lead the player.
- Light colours: circle lavender (0.72, 0.68, 1), warp stone cyan (0.45, 0.95, 1), moonlight pale blue (0.70, 0.76, 1). Lavender = summoning, cyan = travel: do not mix them.
- The circle and the stone's glow are light sources: keep them unlit, so the night does not darken them.
- One cool rim: 1 pixel of `#8fa3d0` on the upper-left edge of the rock and the warp stone.

## 5. Filters and moving things (built 2026-12-24)
- Profiles `Rendering/Look_Day` (strong) and `Look_Night` (soft), values in `MapLook.cs`. Paint sprites without them: they only add contrast, a little colour, glow and dark corners.
- At night everything brighter than about 60% glows. Only light sources may be that bright. Lit lines that are not lights (carved words: `#96ace8` at 50%) stay below it.
- Lights add up. Where several meet (the clearing), the hero's face must not turn white.
- Cloud shadows: about a third of the ground, two steps (16% and 29%), whole pixels, bent outlines, no straight sides. Mist at most 7%, none around the hero.
- Few moving things: about 8 leaves or 10 fireflies on the screen.
- Shade under trees is painted into the ground, with broken edges; the tree's own shadow lies on top.

## 6. Check before pushing
1. Screenshot in greyscale: are the hero, sword and path still easy to find?
2. Shrink it to 25%: is the first thing you see the thing the player should go to?
3. Do all shadows fall to the lower right, and does everything touch the ground?
4. Is any outline or shadow pure black? Change it.

## Sources
- Light direction, form before pixels, pillow shading: [Adobe, pixel art colour palette](https://www.adobe.com/uk/products/firefly/discover/pixel-art-colour-palette.html)
- Hue-shifted ramps: [GameDev.net, Color Palettes](https://www.gamedev.net/articles/visual-arts/color-palettes-r4964/), [SLYNYRD, Pixelblog 1](https://www.slynyrd.com/blog/2018/1/10/pixelblog-1-color-palettes), [OpenGameArt, colour ramps](https://lpc.opengameart.org/node/20643)
- 2D lights: [Unity, 2D light and shadow in URP](https://unity.com/how-to/2d-light-shadow-techniques-in-the-universal-render-pipeline)

Read as search summaries, not in full. Banding, outlines and the shadow numbers are common practice and my own choice, not taken from these pages.
