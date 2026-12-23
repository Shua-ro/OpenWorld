# Prologue video: put it in the game

The user approved this version and wants it to **play after clicking New game, before the tutorial** (the clearing with Elda).

**File:** `Tools/Prologue/new/Prologue_Clean.mp4` (28.5 s, 1920x1080, 24 fps, H.264 with AAC sound, 1.9 MB, no text in it).
`Prologue_Draft2.mp4` is the same video with the text, only to see how it should look. Don't put that one in the game.

## Flow
1. Title screen, the player picks an empty slot (New game). The title already leaves the screen black.
2. The video plays full screen, with its own sound. No game music or HUD over it, and the hero can't be moved.
3. It ends on him lying awake. Fade to black, then the clearing scene starts as it does now.

- **New games only.** Never when loading a save or after dying.
- Keep the wait at the end short, but don't let the clearing start running behind the video (see below).
- Prepare the video before showing it, so there is no black gap or flash of an old frame.
- If the video can't play, carry on to the clearing. A new game must never get stuck here.
- Let the player skip it by holding a key (my suggestion, the user hasn't asked for it).
- The video's volume should follow the game's volume setting.

## Where it fits in the code (read, not tried)
`Zones.Start()`: after `SaveGame.Instance.Begin(...)` and before `Enter(...)`, only when `save == null`. The `testZone` path returns earlier, so test runs skip the video by themselves. The screen is black there through `ScreenFade` (sorting order 30000), so the video has to show above it or the black has to lift while it plays, then return before `Enter`. `Enter` fades in by itself.
Elda's first talk (`Elda_Arrival`) starts 1 second after the scene does, so the zone must not be running while the video plays.

## Text, drawn live by the game
| From | To | Line |
|---|---|---|
| 4.8 s | 8.7 s | (Can't believe this game is shutting down.) |
| 9.7 s | 12.8 s | (One last run before goodbye.) |

Game font (monogram), near-white (232,238,244) with a 1-pixel dark outline (8,12,20), centred near the bottom, no box. It types out at about 30 letters a second. In the draft the letters are 16 px on a 480x270 picture. Take the timing from the video's own clock, so text and picture can't drift apart.

## Look
Pixels are 4x4 on the 1920x1080 picture (480x270 grid). Use point filtering. Keep 16:9 with black bars on other screens.

## Known gaps
- The clearing still has the old stone circle, but the video shows a glowing magic circle drawn on the ground. The user said it's a summoning circle, not a stone circle. I can draw a matching one.
- I checked the pictures frame by frame, but nobody but the user has listened to the sound.
- None of this has been tried in Unity.
- The old clips in `Tools/Prologue/clips` still must not go into Assets or git.
