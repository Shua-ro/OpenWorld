# Build brief: music in the game (card 77)

Status: **waits for the user's picks** (dashboard, `music-1-road` to `music-6-boss`). Do not build before the table below has them.

## Decided by the user (2027-01-01)

- Free tracks by real composers. Nothing bought, nothing from AI.
- Quiet and moody everywhere; a big fantasy orchestra when it gets epic, like a boss fight.
- The 18 takes were downloaded with the user's yes. They are in `takes/` (not in git). Another download needs a new yes.

## Places and picks

| Slot | Plays in | Takes | Pick |
|---|---|---|---|
| Road | title, `WorldMap` (clearing, Forest Road) | A Beyond These Walls, B Path Through The Mountains, C Memories Of Stone | open |
| AshfordDay | `Village`, `AshfordGate`, `AshfordRide` while `DayClock.Dark` is below 0.5 | A Home Was You, B Amberlight, C Town Theme | open |
| AshfordNight | the same scenes from 0.5 on | A The Long Way Home, B Moonlight, C There Is A Place | open |
| Inside | `EldaShop`, `ArmourShop`, `Inn`, `InnUpstairs` | A A Small Fire Will Do, B Glow, C The Old Tower Inn | open |
| Dungeon | `DGrade`, `ERankGate` | A Shadows And Dust, B Descent, C Dungeon Ambience | open |
| Boss | every `BossRoom` fight | A Goliath, B Juggernaut, C The Summoning | open |

## Sources and licences

- Scott Buckley (all but the four below): `https://www.scottbuckley.com.au/library/`, CC-BY 4.0. Free in a sold game too; the credit is required: "[Track] by Scott Buckley, released under CC-BY 4.0. www.scottbuckley.com.au". Say "edited" if a track is cut to loop.
- CC0, no conditions, from opengameart.org: Town Theme (cynicmusic), A Small Fire Will Do (Trex0n), The Old Tower Inn (RandomMind), Dungeon Ambience (yd).
- Put the used ones in `Assets/_Project/Resources/Music/CREDITS.txt`, and show the credit somewhere the player can read it. There is no credits page yet: ask the user where it goes before building one.

## Files

- Chosen takes go to `Assets/_Project/Resources/Music/<Slot>.ogg` (the slot names above), made with `imageio_ffmpeg` (`py`, Python 3.14 has it).
- Level them all to -20 LUFS, so the volume in code is the same for all. Measured now: most about -14 to -16; Dungeon Ambience -39.5, A Small Fire Will Do -22. Use the original files, not the two `*_louder.mp3` listening copies.
- Loop: these pieces have a beginning and an end. Don't cut them: play to the end, wait 20 to 40 s in silence, start again. The boss track has no pause: overlap its end and its start by 3 s.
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
- Prologue and boss video without music under them. Talks and recorded lines easy to hear.
- Also update: `ARCHITECTURE.md` (Music part), `Tools/Where/guide.txt`, and delete the `music-*.json` choices once picked.
