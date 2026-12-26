# Dialogue System: results, 2026-12-26 (13:55 to 15:10)

All talks moved from 50 Unity files and the C# code into 13 small text files plus `People.txt`. Nothing should have changed for the player.
Tested in the Unity editor by scripts with real key presses, on made-up saves in a temporary folder. The real saves were not used.

## Proven identical, old game against new
- **The data of all 52 blocks** (44 talks, 3 subtitle talks, 5 skip texts): words, speaker, face, recording, order, name question. No old talk had choices.
- **What the box shows**, every line, each talk alone and in story order: name, words, both faces and how dark they are, bubble, voice, room for the text.
- **Real play from waking up to the boss door, nine parts:** lines, faces, poses, story flags, subtitles and recordings came in the same order. Three parts were played again after the old files were deleted: same.

## Tested
- **Skipping with Esc:** tea, lamp, notice, night and gate, each early and in the middle. Same flags both ways, control comes back, the save loads. Keep watching goes on at the same line.
- **Breaking off:** dying, travelling and going back to the title in a talk; loading during a thought in the square and during the dungeon subtitles. Nothing stays open or paused, and the talk plays again from its start.
- **Keys:** F pressed every frame shows every line in order. Esc, K, I and M do nothing in a talk that must be finished.
- **New talks from text files alone** (removed again): choices with and without conditions, flags, jumps, versions that change with the story, once, affinity, "???", Esc to leave, and one that starts by itself.
- **Window sizes** 640x360, 800x600, 1366x768, 2560x1080: text and choices stay inside.
- **Check Talks:** a file full of mistakes, all named with file and line. A recording whose line moved was found and renamed right.
- **Voice list:** `lines.py` gives the same rows as before, without the 30 lines of old talks nobody plays.
- **Speed:** a game only reads the files it needs, under 3 ms each. 9100 lines read in 0.15 s. Check Talks takes 1 to 2 s, up to 16 s when Unity has not read the scenes for a while.
- **Builders** (Story, Dungeon Story, Clearing, Dialogue UI) ran once: the talks stay right and no old text comes back. The scenes were put back afterwards.
- Check Talks and Check Content: 0 problems. The 26 permanent tests pass. No console errors in the runs.

## Found
- Fixed: Check Talks was slow, and named the wrong talk for a moved recording when two talks have the same words.
- Not new: Build Clearing removes two pictures that `MapLook` adds (`MoonPool`, `WordsEdge`). Run its menu again after Build Clearing.

## Not tested
- By hand and by ear; choices with the mouse; a built .exe.
- The part from the first slime to the level screen was not played: its flags were set by script. It has no talks.
- Build Elda Art was not run. Its Refresh Talk Faces was.
