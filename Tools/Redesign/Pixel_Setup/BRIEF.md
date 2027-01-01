# Brief: one pixel size and a fixed pixel grid (card 86)

For a Sonnet chat. **Wait for the user's pick (A, B or C).** Why: `RESEARCH.md`. Goal pictures: `gate_day_*`, `gate_evening_*`, `town_day_*`, `shop_*`. Read memory notes `unity-automation` and `graphics-method` first. One commit per step, no push.

| Pick | Base view | Screen pixels per art pixel at 1080p | Seen |
|---|---|---|---|
| A | 640x360 | 3 | 20 x 11.25 tiles, as today |
| B (recommended) | 480x270 | 4 | 15 x 8.4 tiles |
| C | 320x180, 16 pixels per tile | 6 | 20 x 11.25 tiles |

C means redrawing every world sprite. Do steps 1 to 4 as for A, then stop: the art needs its own plan and briefs.

## Steps

1. **One size: 32 pixels per tile on screen (pixels per unit divided by scale).** Do this before step 2, or small sprites lose pixels.
   - Skeletons, arrow, Necromancer: 48 to 32 in `Editor/SkeletonBuilder.cs` and `Editor/NecromancerBuilder.cs`, including every `/ 48f`. They become 1.5 times bigger, which matches the hero (he is 48 at scale 1.5). Check body boxes, reach and doorways. **Show the user a picture of the new size before committing.**
   - Portal E and its aura (24, sparks 12), `Gate_Ground` and `Gate_Crack_Light` (21.3, in `Editor/RankBuilder.cs`): resizing by code gives uneven pixels. List them as art to redraw at 32; do not stretch them.
   - Large slimes (scale 1.6), mana stones, healing moss, the ring (48 and 56): list them too, with a picture of how they look on the grid.
   - Full list: `placed.csv`, where `eff_x` is not 32. Sizes set in code are not in it: search for `localScale` in `Scripts`.
2. **The grid.** In `Editor/PixelPerfectSetup.cs` set `gridSnapping = UpscaleRenderTexture`, the base view from the table, and the filter mode to Point. Run it on the main camera in `Bootstrap`. The HUD is mostly an overlay canvas at 640x360 and should not change; one canvas in `UI.unity` is drawn in the world (render mode 2), so check that one.
3. **Movement.** `CameraFollow` glides softly, so the hero may tremble by one pixel against the ground. If he does, round the camera's place to 1/32 after following, keeping the unrounded place for the next frame.
4. **Camera moves in scenes.** `StoryScene.cs` (about lines 231 to 253) switches the pixel camera off and zooms smoothly, which breaks the grid. Remove the zoom or make it one whole step.
5. **Light in hard steps** (look, number of steps and colours: card 87; the rules for the grid: `FOR_CARD_87.md`).
   - `m_LightRenderTextureScale` in `Assets/Settings/Renderer2D.asset` from 0.5 to 1. At 0.5 the light is drawn at half size, so its edges cannot sit on the art pixels.
   - Almost all town lights are point lights with a smooth falloff, which has no steps. Two ways, test both on one lamp and keep the better: a stepped light picture (Sprite light, Point filter, 32 pixels per tile), or rounding the light amount in the sprite shader. Overlapping lamps add up; only the second way keeps the steps clean there.
   - Dark corners (vignette) and bloom are smooth too: switch them off in `Editor/MapLook.cs` (`Day`, `Night`), unless 87 draws them in steps.
   - Cloud shadows and mist: hard edges, and they move by whole art pixels.
   - Smooth light pictures at 8 per tile (`EldaShop/Light_*`, Bilinear) need stepped ones at 32, or the same rounding.
6. **Compression.** Set the 30 pictures marked `1` in `textures.csv` to None.

## Only for B: less is seen

- Rooms are built for 20 x 11.25 tiles (`EldaShopBuilder`, `InnBuilder`, `ArmourShopBuilder`, `RankBuilder` line 486), so the camera will now move inside them. `ZoneLimits` already stops it at the edges.
- Play every story scene and look for people or things outside the picture.
- Boss fights: danger marks and far archers (reach 6.5) and mages (reach 7) can start outside the view, which is 7.5 tiles to each side and 4.2 up and down. If that is unfair, tell the user instead of changing the fight.

## Done when

- `grid_check.py` on new 1920x1080 screenshots without HUD shows close to 100 percent flat blocks. Today: 60 to 63 percent in the town and at the gate.
- Before/after pictures of the same spots, and a short film of the hero walking, shown to the user.
- Also checked at 1280x720 and 2560x1440, and on Low graphics.

## Not part of this

Palette (87), particles, squash and hitstop (88), portraits (89). More walk frames and one style for trees and ground need new art: propose them as their own card.
