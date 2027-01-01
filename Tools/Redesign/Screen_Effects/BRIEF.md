# Brief: screen effects when he is hit and at low life (card 85)

For a Sonnet chat. Not built yet. Read memory note `unity-automation` first. One commit per step, no push.

**Picks (2027-01-01):** hit = "Soft (recommended)". Low life = the user wrote "add viginette or something when lowhealth"; the design chat took **soft** for it (an edge only, colours stay). Not chosen: strong (wide edge, shake, drained colour: it takes the red out of the boss marks).

Goal pictures, middle row: `Hit_Today_Soft_Strong.png`, `Low_Today_Soft_Strong.png`. Working test code: `test_tools/Fx.cs.txt` (functions `Edge`, `Layer`, `Run` with hit 1 and low 1). Films `Hit_Soft.gif`, `Low_Soft.gif` are only on this PC, not in git.

## In the game already: keep, do not add again

- `HitFeedback`: he flashes red for 0.12 s. `PlayerSkills.OnDamaged`: sound `Hurt`. `ApplyKnockback`: the push.
- `CameraFollow.Nudge(away)`: the 1-pixel jolt of card 88, so far only when an enemy is hit. Reuse it.

## Step 1: the edge and the hit

New file `Assets/_Project/Scripts/UI/HurtEdges.cs` (MonoBehaviour, `<summary>` on top). `Player.Awake` adds it like `SkillCaster` (`Player.cs`, about line 35). It makes everything itself and destroys canvas and textures in `OnDestroy`. No scene, prefab or asset changes.

- **Canvas:** own root object, ScreenSpaceOverlay, `sortingOrder = 20`: over the world, under markers (30), HUD and bag (50) and all else. No GraphicRaycaster; `raycastTarget = false`.
- **Two full-screen RawImages**, each with its own 480x270 texture (one cell = one art pixel at 1080p), RGBA32, no mipmaps, Point, Clamp. Copy `Edge` exactly (rounded shape with power 3.2, squared ramp, alpha steps with a 4x4 Bayer dither). Build each texture once, with one `SetPixels32`.

| | Colour | inner | outer | steps |
|---|---|---|---|---|
| Hit | (176, 20, 28) | 0.78 | 1.15 | 4 |
| Low life | (70, 4, 14) | 0.70 | 1.15 | 5 |

- **Hit:** on `Health.Damaged` (so a dodge shows nothing). Image alpha = 0.6 * k * k, where k runs from 1 to 0 in 0.35 s. Same strength for every hit.
- **No flicker:** a hit within 0.35 s of the last pulse starts no new pulse (at most about 3 a second). The red flash, sound and push still happen.
- **Jolt:** `CameraFollow.Nudge((hero - from).normalized)` with each pulse, only if `from` has a value. No `Shake`.
- Time: `Time.deltaTime`, so it stands still in a pause.

## Step 2: low life

- **On** when life is under 30% of max, **off** at 35% or more (no flicker at the border). Use `HealthChanged`, and read the life once at the start, so a loaded game is right too.
- Comes and goes in 0.4 s (weight w from 0 to 1).
- Image alpha = w * (0.6 + 0.2 * sin(2 * pi * t / 1.8)): one slow breath every 1.8 s. **The films show 0.5 + 0.2;** it is 0.1 more here because it was faint on the bright road by day. Not seen yet: take a picture by day and compare.
- A hit at low life shows both: the hit image lies on top.
- No colour change, no Volume, no sound, no faster beat near death.

## Both are hidden at once

While `RespawnManager.IsDying`, `StoryScene.Running`, `Prologue.Playing`, `Zones.Travelling`, `Player.Instance == null`, or a conversation is open (`DialogueSystem.Instance.IsOpen`). The hit pulse is dropped; low life comes back with its 0.4 s afterwards. Disable an image when its alpha is 0, so it costs nothing.

Same on High and Low graphics. No new setting.

## Do not touch

`HitFeedback`, `Health`, `PlayerStats`, `DayNightLook` and its profiles, the HUD, enemy attacks, saves. Other chats' changes in git.

## Check in Play (test saves only)

1. Hit by a slime, a skeleton's arrow and Old Gulper: edge, jolt, no edge on a dodge.
2. Many slimes at once: no flicker, enemies at the edge still visible.
3. Life to 29%, heal to 34% (stays), to 35% (goes). Potion, regen, altar, load a save at low life.
4. Die at low life: the death screen is clean. After waking: no edge.
5. Bag, map, pause menu, a talk and a story scene at low life.
6. Cave, road by day and night, town; 1280x720 and 2560x1440; `py Tools/Redesign/Pixel_Setup/grid_check.py 4 <picture without HUD>` near 100% at 1080p.
7. Old Gulper's red marks at low life are as clear as before.

Test trap: switching `EnemyTouch` off does not stop its damage, destroy the component. Opening scene: set the `Clearing_*` flags and `Ashford_Day` to get daylight.

Then: a line in `ARCHITECTURE.md` next to "Hit effect" (about line 512), new lines in `.claude/skills/temper/CHECKLIST.md` for what was not tested, card 85 updated, one film shown to the user.
