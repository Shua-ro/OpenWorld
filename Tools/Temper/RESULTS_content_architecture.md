# Content architecture: results, 2026-12-26 (05:20 to 06:10)

The game content (items, enemies, places, skill tree, tomes, sword swing) was rebuilt inside. Nothing should have changed for the player.
Everything was tested in the Unity editor by scripts, on made-up saves in a temporary folder. The real saves were not used.

## Proven equal, old code against new
- **Data, written down before the first change and after every step (all the same):** every item, the drops of thousands of kills with fixed dice, crafting, the skill tree and the stats it gives, tome words and cooldowns, places, the enemies as they stand in the forest, the dungeon and the boss room, and a full save loaded and saved again.
- **Swings, frame by frame (15 recordings, fixed 0.01 s frames, all the same for the tomes and the sword step):** every sword, slow and fast attack speed, all directions, walking, sprinting, dashing out of a swing, being pushed, all three tomes.
  - The honest limit: the first way of recording was noisy (sound dice went by real time). The clean one was made after the item step. For the item and enemy steps the noisy recordings differed only in the dice after a hit, as two runs of the same code also did.

## Played (real keys and clicks where it matters)
- **Places:** all four and a test place, by travel and by altar and map in both directions: name, floor sound, loot grade, found.
- **Enemies:** slime, the boss's small slime, a test enemy: life, XP, touch damage, push, walking speed and drops are those of their files.
- **Swords and dash:** each sword hits for what the stats page says; dash 2.40 tiles.
- **Tomes:** all three by their keys: damage and cooldown.
- **Old Gulper, twice:** wakes, door shuts, three phases, two small slimes, last hits by real clicks. First try: 3600 XP and the Tooth; second win: 150 XP. Loot as in his file, door opens, a new one sleeps there after leaving. The hero was kept alive and most of the boss's life was taken by script.
- **Crafting:** awaken, reshape, ascend, break down: cost, rarity and number of lines as planned.
- **Saving:** save, title, load by keys: everything the same, also an item left on the ground in another place.
- **Dying** to a touch: name on the death screen, back alive with full life. **New game** from the title through the prologue: slot, level 1, 200 life, no sword.
- **"How to add", rules only:** a test sword, enemy and place, without a line of code. As raw copies, Check Content named all four mistakes left in them; finished, it found none and all of the above worked with them. Then removed.
- No console errors or warnings in any run. Check Content: 0 problems. The 26 permanent tests pass.

## Not tested
- A fight by hand, and how it feels; a built .exe (items and places are now loaded from `Resources`, which builds include).
- The builders that were edited (Boss, Clearing, Craft Tab, Dungeon, Elda's shop, Hero Art, World Map) compile, but were not run: they rewrite scenes.
- The whole tutorial and the Ashford story from start to end; only their data and scenes were opened.
- Adding a tome or a tree skill by the guide.

## Repeating it
`Tools/Architecture/proof` (not in git): `run.sh` records, `cmp.py` compares with the old game, `temper/play.sh world|load|boss|death|new` plays the parts above (`world` and `death` need `temper/Add.cs` first).
