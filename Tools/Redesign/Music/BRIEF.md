# Build brief: music in the game (card 77)

Status: **ready to build**. The user picked all six on 2027-01-01.

## Decided by the user (2027-01-01)

- Free tracks by real composers. Nothing bought, nothing from AI.
- Quiet and moody everywhere; a big fantasy orchestra when it gets epic, like a boss fight.
- The 18 takes were downloaded with the user's yes. They are in `takes/` (not in git). Another download needs a new yes.

## Places and picks

| Slot | Plays in | Picked track and file |
|---|---|---|
| Road | title, `WorldMap` (clearing, Forest Road) | **Memories Of Stone**, `takes/Road_C_MemoriesOfStone.mp3` |
| AshfordDay | `Village`, `AshfordGate`, `AshfordRide` while `DayClock.Dark` is below 0.5 | **Town Theme**, `takes/Day_C_TownTheme.mp3` |
| AshfordNight | the same scenes from 0.5 on | **Moonlight**, `takes/Night_B_Moonlight.mp3` |
| Inside | `EldaShop`, `ArmourShop`, `Inn`, `InnUpstairs` | **A Small Fire Will Do**, `takes/Inside_A_ASmallFireWillDo.wav` |
| Dungeon | `DGrade`, `ERankGate` | **Shadows And Dust**, `takes/Dungeon_A_ShadowsAndDust.mp3` |
| Boss | every `BossRoom` fight | **Goliath**, `takes/Boss_A_Goliath.mp3` |

## Sources and licences

- Scott Buckley (Memories Of Stone, Moonlight, Shadows And Dust, Goliath): `https://www.scottbuckley.com.au/library/`, CC-BY 4.0. Free in a sold game too; the credit is required: "[Track] by Scott Buckley, released under CC-BY 4.0. www.scottbuckley.com.au". Say "edited" if a track is cut to loop.
- CC0, no conditions, from opengameart.org: Town Theme (cynicmusic), A Small Fire Will Do (Trex0n). Name them on the credits page too.
- **Credits page (user, 2027-01-01):** a small "Credits" entry in the title's main menu (`TitleScreen`, `GameMenuBuilder`) opens a page with the music names and the credit line above; Esc goes back. Also keep the same text in `Assets/_Project/Resources/Music/CREDITS.txt`.

## Files

- Chosen takes go to `Assets/_Project/Resources/Music/<Slot>.ogg` (the slot names above), made with `imageio_ffmpeg` (`py`, Python 3.14 has it).
- Level them all to -20 LUFS, so the volume in code is the same for all. Measured now: most about -14 to -16; A Small Fire Will Do -22. Use its original `.wav`, not `Inside_A_louder.mp3`.
- Loop: these pieces have a beginning and an end. Don't cut them: play to the end, wait 20 to 40 s in silence, start again. A Small Fire Will Do is made as a loop and only 1:04 long: play it twice before its pause. The boss track has no pause: overlap its end and its start by 3 s.
- Import in Unity: Streaming, Vorbis, quality about 0.5, Load In Background.

## Code

- New `Core/Music.cs`, made like `Sfx` (`RuntimeInitializeOnLoadMethod`, `DontDestroyOnLoad`), with two AudioSources to fade from one track to the next. Unscaled time.
- It asks each frame which slot is wanted: `BossRoom.Fight != null` gives Boss; else `Zones.Current` gives the slot. Same slot: keep playing. So going from the title into the clearing, or from shop to inn, does not restart it.
- Going back to a place picks its track up where it stopped, if that was under 3 minutes ago.
- Fades: 2 s between places, 4 s from day to night, 0.5 s into the boss, 3 s out when he dies. Let `BossDie` be heard alone: the place's music comes back after about 6 s.
- Silent: `Prologue.Playing`, any story video with its own sound, and while `RespawnManager.IsDying`. At `Sfx.Quiet(true)` the music goes down with the sounds.
- Talks: down to 50 % between `DialogueSystem.Started` and `Ended`, 0.5 s each way.
- Story scenes that make the crowd quiet (`CrowdNoise.Silence` and `Cut`, `Sfx.Air`) want silence: fade the music out there and bring it back when the scene ends. Look at each one, keep its timing.
- Base loudness under the sounds: start at 0.5 and tune by ear with the user.

## Settings

- `GameSettings`: `MusicVolume` 0 to 10, its own PlayerPrefs key, default 6, same squared curve as `Volume`. 0 = off.
- `ARCHITECTURE.md` line 66: the sound setting works through `AudioListener.volume`, which would turn the music down too. Give `Sfx`, `CrowdNoise`, the prologue and the videos the sound volume themselves, and the music its own.
- One more row "Music" under "Sound" with the same pips: `GameMenu` (row numbers), `GameMenuBuilder`, then **Tools > OpenWorld > Build Game Menu**. Check that the panel still fits 640x360.

## Check in Unity (one session, nobody else in it)

- Each place plays its track; day to night fades; shop and back; boss start, win, die and try again.
- Sound 0 with music on, music 0 with sound on; both kept after a restart.
- The Credits page opens, reads well at 640x360 and closes.
- Prologue and boss video without music under them. Talks and recorded lines easy to hear.
- Also update: `ARCHITECTURE.md` (Music part), `Tools/Where/guide.txt`.
