# Brief: one pixel size and a fixed pixel grid (card 86)

For a Sonnet chat. **The user picked setup B on 2027-01-01: "B: grid fixed, camera nearer".** Not built yet. Why: `RESEARCH.md`. Goal pictures: `gate_day_*`, `gate_evening_*`, `town_day_*`, `shop_*`. Read memory notes `unity-automation` and `graphics-method` first. One commit per step, no push.

**Setup B:** base view 480x270, 4 screen pixels per art pixel at 1080p, 15 x 8.4 tiles seen (today 640x360, 3, 20 x 11.25). Not chosen: A (same view) and C (everything redrawn coarser).

## What can be built now

| Step | When |
|---|---|
| 1. One size: skeletons, arrow, Necromancer | **Now, first.** The user sees the new size before the commit |
| 1. Portal, gate ground, mana stones, large slimes | **Now: only the list and pictures.** The redraw waits for card 87's palette, so nothing is drawn twice. Until then they look uneven on the grid |
| 2. The grid and the nearer view | **Now**, after the skeletons |
| 3. Movement | **Now** |
| 4. Camera moves in scenes | **Now** |
| 5. Light in hard steps | **Wait for card 87** (the user picks 3 or 5 steps, and the colours). Until then the light should sit on the grid (one colour per art pixel), but still fade softly |
| 6. Compression | **Now** |
| Check of rooms, story scenes and boss fights | **Now**, right after step 2 |

## Steps

1. **One size: 32 pixels per tile on screen (pixels per unit divided by scale).** Do this before step 2, or small sprites lose pixels.
   - Skeletons, arrow, Necromancer: 48 to 32 in `Editor/SkeletonBuilder.cs` and `Editor/NecromancerBuilder.cs`, including every `/ 48f`. They become 1.5 times bigger, which matches the hero (he is 48 at scale 1.5). Check body boxes, reach and doorways. **Show the user a picture of the new size before committing.**
   - Portal E and its aura (24, sparks 12), `Gate_Ground` and `Gate_Crack_Light` (21.3, in `Editor/RankBuilder.cs`): resizing by code gives uneven pixels. List them as art to redraw at 32; do not stretch them.
   - Large slimes (scale 1.6), mana stones, healing moss, the ring (48 and 56): list them too, with a picture of how they look on the grid.
   - Full list: `placed.csv`, where `eff_x` is not 32. Sizes set in code are not in it: search for `localScale` in `Scripts`.
2. **The grid.** In `Editor/PixelPerfectSetup.cs` set `gridSnapping = UpscaleRenderTexture`, the base view 480x270 (`RefWidth`, `RefHeight`), and the filter mode to Point. Run it on the main camera in `Bootstrap`. The HUD is mostly an overlay canvas at 640x360 and should not change; one canvas in `UI.unity` is drawn in the world (render mode 2), so check that one.
3. **Movement.** `CameraFollow` glides softly, so the hero may tremble by one pixel against the ground. If he does, round the camera's place to 1/32 after following, keeping the unrounded place for the next frame.
4. **Camera moves in scenes.** `StoryScene.cs` (about lines 231 to 253) switches the pixel camera off and zooms smoothly, which breaks the grid. Remove the zoom or make it one whole step.
5. **WAIT for card 87. Light in hard steps** (3 or 5 steps, by the user's pick: strong is 3, soft is 5, or 3 by day and 5 in the evening; look, colours and build details: `../Palette/BRIEF.md`; rules for the grid: `FOR_CARD_87.md`).
   - `m_LightRenderTextureScale` in `Assets/Settings/Renderer2D.asset` from 0.5 to 1. At 0.5 the light is drawn at half size, so its edges cannot sit on the art pixels.
   - Almost all town lights are point lights with a smooth falloff, which has no steps. Two ways, test both on one lamp and keep the better: a stepped light picture (Sprite light, Point filter, 32 pixels per tile), or rounding the light amount in the sprite shader. Overlapping lamps add up; only the second way keeps the steps clean there.
   - Dark corners (vignette) and bloom are smooth too: switch them off in `Editor/MapLook.cs` (`Day`, `Night`), unless 87 draws them in steps.
   - Cloud shadows and mist: hard edges, and they move by whole art pixels.
   - Smooth light pictures at 8 per tile (`EldaShop/Light_*`, Bilinear) need stepped ones at 32, or the same rounding.
6. **Compression.** Set the 30 pictures marked `1` in `textures.csv` to None.

## Less is seen: check this after step 2

- Rooms are built for 20 x 11.25 tiles (`EldaShopBuilder`, `InnBuilder`, `ArmourShopBuilder`, `RankBuilder` line 486), so the camera will now move inside them. `ZoneLimits` already stops it at the edges.
- Play every story scene and look for people or things outside the picture.
- Boss fights: danger marks and far archers (reach 6.5) and mages (reach 7) can start outside the view, which is 7.5 tiles to each side and 4.2 up and down. If that is unfair, tell the user instead of changing the fight.

## Done when

- `py grid_check.py 4 <picture>` on new 1920x1080 screenshots without HUD (4 = setup B; 2 at 1280x720) shows close to 100 percent flat blocks. Today: 60 to 63 percent in the town and at the gate.
- Before/after pictures of the same spots, and a short film of the hero walking, shown to the user.
- Also checked at 1280x720 and 2560x1440, and on Low graphics.

## Not part of this

Palette (87), particles, squash and hitstop (88), portraits (89). More walk frames and one style for trees and ground need new art: propose them as their own card.
