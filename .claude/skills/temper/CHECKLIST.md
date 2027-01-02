# Temper checklist
Forge adds what it did not test. Temper ticks what it saw working.

## Death screen
- [x] Red flash and recoil on the killing hit (2026-12-22)
- [x] 1.5 s of protection after respawning (2026-12-22)
- [x] Dying with the bag open, mid-swing, mid-dash and during a level up (2026-12-22)
- [x] Freeze seen once after using the editor's Pause and Step: does it ever happen in normal play? (2026-12-22)
- [x] Dying near a map edge: is the text still clear of the hero? (2026-12-22)

## Level up effect
- [x] Level up from a real slime kill (only the test menu was used) (2026-12-22)
- [x] Gaining several levels at once (2026-12-22)

## Minimap
- [x] Redraws by itself after painting and saving WorldMap (2026-12-22)
- [x] Thin grass strips along the stream bank and the far map edges (2026-12-22)

## Waypoint
- [x] Travel both ways again now that death can cancel a trip (2026-12-22)

## Player stats
- [x] Crit from a real swing shows a gold slash and gold flash (2026-12-22)
- [ ] Feel: is the tiny freeze on a crit right?
- [x] High Dexterity: swings stay smooth and still hit at +50% attack speed (2026-12-22)
- [x] Two-digit attributes and points still fit; "Max" shows on Dexterity at its cap (2026-12-22)
- [x] B, C, tabs and X by hand, with the mouse and while holding an item (2026-12-22)
- [x] HUD hides during a conversation and comes back (2026-12-22)
- [x] Undo after taking damage does not give free life (2026-12-22)

## Slimes
- [x] Four slimes chasing at once: no shoving, no pile-up on the hero (2026-12-22)
- [ ] Feel: is a real fight against them fair and fun?

## Skill tree
- [x] Full-screen tree: combat skills once more in a fight (their ids were renamed), "In combat" on Reset, one keystone limit (2026-12-26)
- [x] Full-screen tree: hidden and closed by dying and by dialogue; K with an item on the cursor; F, G and number keys do nothing behind it (2026-12-26)
- [ ] Full-screen tree: feel of drag and scroll with a real mouse; a window smaller than 1080p (partly passed 2026-12-25; left: feel of drag and scroll)
- [ ] Leveling curve: how long levels 2 to 10 take
- [x] All notables and keystones, and the damage, crit and life skills, do what they say; Reset, keystone limit, K / mouse / X; kept through death (2026-12-22)
- [ ] Move speed, attack speed, dash recovery and regen skills measured in play (only the code was read) (partly passed 2026-12-25; left: attack speed skill, dash recovery)
- [x] A swing hits each enemy only once (2026-12-22)
- [ ] Feel: is each arm (Wind, Blade, Stone) fun and about equally strong in real fights? Balance is from a simulation
- [ ] Feel: is Twin Dash easy to control, and does Cutting Dash read as an attack?
- [ ] Feel: each level needs 40% more XP than the last (level 2 = 3 slimes, level 5 = 21 in total). Right pace once there are more enemies?

## Skill tomes
- Aim each skill with the mouse in all directions, also standing right at a wall and in Ashford (hero size 1).
- Charged Slash: tap, half and full charge; dash, get hit, open the bag, talk or travel while charging; let go of the key while the bag is open.
- Whirlwind: open the bag, dash, get hit, travel or die in the middle; swing right after it.
- Skills on Old Gulper: damage, no push, the crit and life steal lines count.
- Tomes in the bag, dropped, picked up, saved and loaded; two of the same tome share the cooldown; tooltip fits.
- Sounds: not too loud together. Heavy push never puts a slime inside a wall.

## First-try rewards, affinity, titles
- Real playthrough: watch all talks in the shop, sleep: +50 box in the morning. Skip one: no box, no heart in the talks after it, Bonds shows 0.
- Warning only once per saved game, also after loading; heart on the four shop parts, none at the gate.
- Beat Old Gulper for real on the first try; also die in phase 3, die together with him, quit in the middle.
- Save and load after winning: title, speed, points stay and no box comes again.
- Bonds page before meeting Elda; box over a talk, over the bag and in a small window.

## Mana stones and materials
- [x] All eleven: on the ground, stacking, bag, hotbar, saving, one dropped on the ground (2026-12-23)
- [ ] S stone: its light sorts correctly with the hero in front of and behind it; seen in the dungeon

## World
- [x] The player can't get into the forest anywhere from the altar to the village (2026-12-22)

## Travelling between scenes
- [ ] In a real build (.exe), not only the editor
- [x] F on the altar mid-swing, mid-dash, and while slimes are chasing (2026-12-26)
- [x] Travel with an item on the cursor or the skill tree open (2026-12-26)
- [ ] Feel: is the trip (about 1.5 seconds) too slow or too fast?
- [x] Dying on the way: right before the altar takes you (2026-12-25)

## Save and load
- [ ] In a real build (.exe): save, quit with Alt+F4, load
- [ ] Quit in the middle of a talk: it plays again after loading (partly passed 2026-12-25; left: a talk with a townsperson)
- [x] Quit in the middle of a fight and on an altar trip (2026-12-26)
- [x] A full bag with an item on the cursor: nothing lost after loading (2026-12-25)
- [x] Menus on a window smaller than 1080p (2026-12-26)
- [ ] Feel: is loading in exactly where you left, among respawned slimes, fair?

## First dungeon, potion and chest
- [ ] Walk the whole dungeon by hand, fighting: into the store and the treasure room, along every wall, behind pillars and barrels
- [ ] Feel: are three slimes in the hall and two at the chest fair at level 1? Is one potion on the way enough?
- [ ] Feel: is Q a good key, and are +60 life and a 1 second wait right?
- [x] Drink mid-swing, mid-dash and while being hit; Q does nothing in menus, during a talk and when dead (2026-12-26)
- [x] Potions: drink from the bag, more than one stack, drop with G, the tooltip, the Q moving to another slot (2026-12-26)
- [x] Chests: F while slimes attack; open one, quit with Alt+F4 right after, load (2026-12-26; quitting tested as save-on-quit, not a real Alt+F4)
- [ ] A save made before this version loads, and both chests are still closed
- [ ] Torchlight and minimap on a window smaller than 1080p, and in a real build (.exe)

## Skipping story talks (Esc)
Seen working 2026-12-25: all five parts skipped once near their beginning; Keep watching with F.
- [ ] Skip in the middle of the new parts 3 to 6: while she turns the key, writes in the ledger, the lamp flickers, the gate view, she takes the notice down, he lies down

## Ashford parts 2 to 8, the quiet Elda (built 2026-12-27)
Seen by script: one full run from Start From, all five skips near their beginning, closed in the night and loaded again, the boss door talk.
- [ ] By hand at a normal reading speed: the faces, the beat after "Elda...?", the pauses in the dark
- [ ] By ear: no sound when she turns the key; the unlock and the door in the morning
- [ ] A real click on the notice and on the shop door; the game closed in parts 3, 4 and 5
- [ ] After Old Gulper: she is behind her counter, no notice, tea, blanket or ledger left
- [ ] A recorded voice stops during the question and goes on after Keep watching; it is silent after a skip
- [x] By mouse: both buttons, and a click beside the box does nothing (2026-12-26)
- [x] Esc twice quickly; Esc closes the question; quit with Alt+F4 while it is open, then load (2026-12-26; quitting tested as save-on-quit, not a real Alt+F4)

## First boss (Old Gulper) and potion limit
Rebuilt 2026-12-25: three phases, 15000 life (twice raised the same day, story: a D boss takes four D ranks), new attacks and warnings. Older lines below about its length and the double jump mean the old fight.
- [ ] By hand from New game: hard but fair, winnable with the Steel Sword and with the starting sword, not too long
- [ ] Each attack by hand: leap and its wave (dash through), acid and pools, rushes in a row, swallow (run out of it), geysers, spiral, flood (reach a pale blue place)
- [ ] By ear: BossRoar, BossInhale, BossChomp, BossGeyser; not too loud when many geysers go off
- [ ] Die, travel or quit while he breathes in: nothing drags the hero afterwards
- [ ] Pause menu and bag during a shaking screen, the flood and the inhale (partly passed 2026-12-25; left: during the shake, the flood and the inhale)
- [ ] Frame rate with the spiral, pools and geysers together, on Low graphics too, and in a real build (.exe: does the floor shader show?)
- [ ] A whole fight by hand, with the starting sword and with Sword Level 2: fair, fun, and winnable with each?
- [ ] Feel: is the fight too short with Sword Level 2 (about 30 s by calculation)? (old fight, outdated)
- [ ] Feel: does the life bar cover the hero or the warnings near the bottom of the room?
- [ ] Feel: can each warning be dodged by walking, and by dashing? Is the double jump after half life fair?
- [x] Hit it from all sides, also standing behind it; dash through it; Cutting Dash, Riposte and Third Strike on it (2026-12-26)
- [x] Fight in the corners and along the walls: nobody gets stuck between the boss and a wall, or inside the slime door (2026-12-26)
- [x] Stand level with the boss when it rushes (right above or below it) (2026-12-26)
- [ ] Bag, skill tree, pause menu and a level up in the middle of each attack (partly passed 2026-12-25; left: skill tree, level up, each attack)
- [ ] Die in the same moment the boss dies; die to a small slime (partly passed 2026-12-25; left: die to a small slime)
- [ ] Quit with Alt+F4 in the fight, and right after winning with the loot still on the floor (partly passed 2026-12-25; left: quit in the fight, and with the loot on the floor, where the boss wakes again on loading)
- [x] Win with a full bag: the sword stays on the floor and is still there after leaving and loading (2026-12-26)
- [x] Potion limit: a chest with a potion when carrying 5 (stays closed, says why), potions on the cursor count too (2026-12-25)
- [x] After a refused potion: drink one and step on it again (2026-12-25)
- [ ] On a window smaller than 1080p, and in a real build (.exe)

## Sounds and settings
- [ ] By ear, in real play: does each sound fit what happens, and is any too loud, too quiet or tiring after ten minutes?
- [ ] By ear: does a sound come late after the click or the hit? (Then try Project Settings > Audio > DSP Buffer Size: Good latency)
- [ ] By ear: footsteps match the walk and the sprint, on grass and on stone, and are silent against a wall
- [ ] A big fight (four slimes, dash, crits, a level up) stays clear, and nothing cuts off the level up
- [ ] A whole boss fight by ear: the gurgle before each attack helps, and the rush stops at the wall
- [ ] Refused sounds: full life, no potions, five potions, full bag (now also says so), wrong equipment slot, a skill that can't be taken
- [ ] By ear: the voices in a whole talk, the hero and a villager: easy to tell apart, not tiring
- [ ] By ear: the louder footsteps, menu move and refused sounds are not too loud over a long walk
- [ ] By ear: the new level up (choir and bells, 3.5 s) in the middle of a fight
- [ ] The skills Third Strike, Unbroken and Riposte sound right
- [ ] Settings: the volume stays after closing the game, and is the same in every save slot
- [ ] In a real build (.exe): fullscreen and window, both ways, also with Alt+Enter, on the second screen, and after a restart
- [ ] The window size: every menu, the bag and the skill tree still fit (partly passed 2026-12-25; left: other menus, changing size with the Screen row)
- [ ] Silent when the game is not the active window

## World map (altars)
- [ ] Feel: is F, F as quick as the old single F? Is the choice easy to see?
- [x] Click the altar mid-swing, mid-dash and in a fight (a fight click must swing, not open the map) (2026-12-26)
- [x] Click next to the altar and on its label; open and close the map quickly many times (2026-12-26)
- [ ] A real save from before the map: loads, unlocks places again on the altars
- [x] Two save slots with different places found (2026-12-25)
- [ ] Bag open or an item on the cursor when stepping on the altar; G, Q and 1-5 do nothing behind the map (partly passed 2026-12-25; left: an item on the cursor, keys 2, 4, 5)
- [x] Dying right after choosing a place (2026-12-25)
- [ ] By ear: opening, moving the choice, a locked place, and that travelling has no closing sound on top
- [ ] On a window smaller than 1080p, and in a real build (.exe)

## Gear with rarity and lines
Use Tools > OpenWorld > Give Item (in Play).
- [x] The dungeon chest still gives a Common Steel Sword and Old Gulper's first win a Common Iron Sword; both stay the same after saving (2026-12-26)
- [ ] A real version 1 save (a copy was seen working): nothing missing, and `slot1.json.v1` is there
- [x] Ctrl + click gear between bag and hotbar, also when the other side is full (2026-12-26)
- [ ] Rare and Unique frames on the selected hotbar slot: is it still clear which slot is selected?
- [x] Tooltip near the screen edges, over the Craft tab, and with a sword that is worse (red numbers) or changes nothing (2026-12-26)
- [ ] Stats page: Damage, Life and Crit with gear, Strength and skills together (7 or 8 rows still fit)
- [x] Attack speed and crit lines measured in real swings; crit stops at 50% (2026-12-26)
- [ ] Refused drop: not annoying in narrow places, near trees, NPCs and altars
- [x] A dropped potion or sword on the edge of a door or bridge can be picked up again (2026-12-26)
- [ ] Balance: attack speed 3-5 / 6-7 / 8%, crit 1-2 / 3 / 4%, life 10-15 / 16-22 / 23-25, second Magic line 50% (chosen without play)
- [ ] Balance: skills keep the share of life, gear keeps the number. Life skill + life gear + skill reset outside a fight can give about 4 life

## Loot drops
Use Tools > OpenWorld > Give Item (in Play): the buttons at the bottom let loot fall. Checked once on 2026-12-23: repeat win, 40th win, pickup, travel, save and load, every 5th hit.
- [x] A real first win: the Iron Sword is there too, and has to be picked up with F (2026-12-26)
- [x] A slime that drops gear in the forest (F) and in the dungeon (E): only the chances were checked, none fell in the test (2026-12-26)
- [ ] By ear: DropRare and DropUnique, also right after the boss burst (nobody has listened to them yet)
- [ ] Feel: the hop, the light shooting up, names over a busy floor after 3 or 4 wins without picking up
- [x] Slimes that die beside trees, walls, water, doors, altars and chests: everything can be reached (2026-12-26)
- [x] F with a plain sword beside an NPC, a chest and an altar: only one thing happens (2026-12-26)
- [x] Bag full, or 5 potions, on a stack: takes what fits, the rest stays with the right count (2026-12-26)
- [ ] Quit with Alt+F4 between the boss's death and the burst: the loot is there after loading (partly passed 2026-12-25; left: real Alt+F4)
- [x] Die in the same moment the boss dies: the loot is still there (2026-12-25)
- [x] A held stack when the bag closes full falls as one stack (2026-12-25)
- [x] Gulper's Tooth: the burst with Cutting Dash, Riposte and Third Strike, on a dying enemy, and after swapping swords (2026-12-26)
- [ ] Balance: is plain gear on the floor too much after a long hunt?
- [ ] Names and rays in a real build (.exe), and on a window smaller than 1080p

## New stats, elements and basic armour
Checked once by script on 2026-12-23: an old save, fire, wind and physical swords with matching and other lines, boss damage, crit damage, life steal, life on kill, armour, dodge, caps, stone find, save and load.
- [ ] By hand: a whole fight with an elemental sword that really dropped, picked up and equipped with the mouse
- [ ] Old Gulper by hand with dodge: a dodged jump, spit and rush is over (only the small slime's touch was tested)
- [x] Move speed measured while walking and sprinting (only the number was checked) (2026-12-26)
- [ ] The word "Dodged" over the hero: readable, not annoying
- [ ] Tooltip with many rows (a Rare against a Rare) near the screen edges, and at 720p (partly passed 2026-12-25; left: the normal tooltip, near the screen edges)
- [x] Stats page: Damage and Armour boxes with every row filled still fit (2026-12-26)
- [x] Life steal and life on kill with Cutting Dash, Third Strike, Riposte and on several enemies at once (2026-12-26)
- [ ] Basic armour (Give Item; it never drops): on the ground, in the bag, on the cursor and worn
- [ ] Tooltip icons of ice, wind and lightning (only fire was seen)
- [ ] Feel: an elemental weapon can't be told from a physical one on the ground or by its name. Is that fine?
- [ ] Balance: all new numbers, the caps (dodge 30%, less damage 50%), and how rare a wanted pair is now

## Crafting rules
Checked once by script on 2026-12-23, without a screen: every craft and refusal, breaking down, a full bag, stones spread over bag and hotbar, armour, save and load.
- [ ] Alt+F4 right after a craft: new item, stones gone (only the save file was checked) (partly passed 2026-12-25; left: real Alt+F4)

## Craft tab (Stone Circle)
Checked by script with simulated clicks on 2026-12-24 at 1920x1080: the states of the picture except four lines, worn and hotbar gear, 20 fast rerolls, the pause after a PERFECT line, stones in several stacks, breaking down with a full bag, 9 or more pieces, Esc, G, save and load, an old save with items in the grid.
- [ ] By ear: Learn, DropRare (Ascend and PERFECT), Refused, StoneCut
- [ ] By hand: is 0.8 s after a PERFECT line right, does fast rerolling feel good, is the white flash too much
- [ ] Tooltip over the gear row and the centre slot: does it cover the card in a bad way
- [x] Hold something on the cursor or Ctrl + click the hotbar while the tab is open (2026-12-25)
- [x] No gear at all: "No gear yet. Enemies drop it." (2026-12-25)
- [x] Other window sizes: sharp art, arrows and link in place (2026-12-26)
- [x] Build Inventory UI (the whole window) still builds the Craft tab: only Build Craft Tab was run (2026-12-26)
- [ ] An old save with items in the 3x3 grid, once that grid is gone
- [ ] Balance: Rare sword with damage and life by run 9 (half) and 28 (90%); by drops alone 42 and 141

## Hold Alt for item details
Checked by script on 2026-12-24 at 1920x1080, with a separate save folder: gear in the bag, hotbar, worn, crafting row and centre, F, E, D and locked stones, a core, a potion, a Unique, all corners, Alt with the mouse still, Alt + left click. Alt+Tab with real keys.
- [ ] By hand: is the text easy to read, and does the long box cover too much of the Craft tab
- [ ] 720p and other window sizes: sharp text, the whole box on screen (partly passed 2026-12-25; left: sharp text)
- [ ] The longest box: a Rare against a Rare with six different lines, also worn armour with three lines (partly passed 2026-12-25; left: six different lines, worn armour with three lines)
- [ ] In a real build (.exe), windowed and full screen: Alt alone, Alt+Tab, Alt+Enter
- [x] Alt while walking, fighting and with something on the cursor (2026-12-26)

## Framed dialogue portrait
Checked once on 2026-12-23: every line fits, the hero, choices, name entry, a long line, no face.
- [ ] A whole talk by hand: letter sounds, mouse on the choices, typing a name, dimmed background over the world
- [ ] The hero's faces the clearing doesn't use yet: each whole and centred, also at 720p

## Hoodie hero and held sword
Checked once on 2026-12-23: walk, idle and swing four ways, all four swords, empty hands, dash, level up, death, respawn, zone change, load.
- [ ] By hand: the walk speed (70 ms a frame), the idle breath and blink
- [ ] Trees, walls and doors: the longer sword against things in front of and behind him
- [ ] Hit flash on body and sword together; the level up flash and outline with a sword
- [x] Altar travel: hero and sword disappear and come back together (2026-12-26)
- [ ] The fallen hero on the death screen has no sword: is that fine?
- [ ] Title and inventory pictures at 720p (uneven pixels?); both show him without a sword

## Prologue video
- [ ] Only played by hand on New Game: not tried with Esc skip, a missing or broken video, other screen shapes, or in a built .exe (partly passed 2026-12-25; left: missing or broken video, other screen shapes, built .exe)

## The clearing (tutorial)
Seen working on 2026-12-23: a whole run by script and keys, two older saves, faces in the waking-up lines. The user playtested up to the sword fix (smoke and its sound, water, circle, stones, shadows, removed altar, sword pose).
- [ ] A whole run by hand on New Game, from the video to Ashford, and back to the stone by day
- [x] Die during the opening (slimes), and quit at each part (waking up, smoke, sword in the rock, slimes, points): loading goes on from there (2026-12-26)
- [ ] Smoke, water and magic circle in motion
- [ ] By ear: every sound in the clearing (smoke, sword cuts, stone lighting up, warp)
- [ ] Draw order: in front of and behind trees, stones, props and slimes, all along the road
- [x] Solid stones: walk at them from all sides; nothing closes a path for the hero or the slimes (2026-12-26)
- [ ] Shadows: under trees, stones, camp things and slimes, by day and at night
- [ ] All four swords by hand: the pose and the full swing in all four directions
- [x] Warp stone: dark and does nothing until the clearing is finished, then lights and works (2026-12-26)
- [ ] Dungeon and boss with the new layers (open `DGrade` with Play From Open Scene)
- [ ] Older saves (copies): from before the clearing, stopped halfway, and finished

## Blue level-up screen
Seen on 2026-12-23 in the editor at 1920x1080, with copies of saves. The user has not playtested it.
- [x] By hand: last slime killed facing left, right, up and down (2026-12-26)
- [x] Against a wall or rock: he doesn't jump into it (2026-12-26)
- [x] Without the Rusty Sword: empty hands, another sword (2026-12-26)
- [x] Closed in the middle: it plays again on loading (2026-12-26)
- [x] Older saves past the slimes don't get it (2026-12-25)
- [x] A dash at the last moment (2026-12-26)
- [x] Other window sizes (2026-12-26)

## Map look (ground, light, filters, moving things)
Seen on 2026-12-24 in the editor at 1920x1080 by script. The user has not playtested it.
- [ ] Clouds, leaves, fireflies and mist in motion: calm, no jumps, also while walking and dashing
- [ ] The smoke and the camera moving in during the waking scene, with the filters on
- [ ] The real change from night to day: warp stone to Ashford and back
- [ ] Side ways and fields away from the main road, by day and at night
- [ ] A fight at night by hand: slimes, damage numbers and loot in the dark corners
- [ ] World map, death screen and level-up burst with the filters on
- [x] Dungeon looks as before (filters off there) (2026-12-26)
- [ ] Other window sizes: dark corners, pixels stay crisp, clouds cover the whole screen
- [ ] Frame rate in a built .exe on a quiet computer

## Ashford, outside
Seen on 2026-12-24 in the editor at 1920x1080 by script: walls, reach, arrival, warp stone, day, evening, Graphics Low, an older save. The user has not playtested it.
- [ ] By hand on New Game: from the clearing's warp stone into Ashford in the evening, away and back by day
- [ ] The gate on High graphics in motion: light, mist, stones, motes, the lamp going down
- [ ] Walk everywhere by hand: canal, bridge, courtyard, both exits, behind the arch, stall and trees
- [ ] Hero's smaller size in town: attack, dash, loot, level-up burst; usual size again on the road
- [x] Drop items in town, leave and come back: still there and can be picked up (2026-12-26)
- [ ] Older saves (copies) that stood in the old Village
- [x] Other window sizes: the camera never shows outside the map (2026-12-26)
- [ ] By ear: stone steps
- [ ] Frame rate on High in a built .exe on a quiet computer

## Ashford story, parts 1 to 4
Seen on 2026-12-24 in the editor at 1920x1080 by script: from the clearing's warp stone to the end, stopped halfway and replayed, second visit, an older save, Graphics Low, every line fits. The user has not playtested it.
- [ ] By hand, reading at a normal speed: the walk, the shock, her coming closer, the flinch, the guards, the raised hand
- [ ] By ear: the crowd (loudness, no seam when it loops), its fading out and coming back, the static on the blocked word
- [ ] The static when the text is skipped to its end
- [ ] A whole New Game in one go, from the video to the end of the scene (partly passed 2026-12-25; left: with the video playing)
- [ ] Closed with Alt+F4 or the window's X in the middle of the scene (partly passed 2026-12-25; left: real Alt+F4 or the window X)
- [x] A name of 12 letters above the box (2026-12-26)
- [ ] Other window sizes: the camera moving in and jumping back
- [x] With another sword, or none, in his hand (2026-12-26)

## Ashford, walking townspeople and the small stall
Tested by script in the editor on 2026-12-24 (results in `Tools/Redesign/Townspeople/PROGRESS.md`).
- [ ] By eye: the walks look natural, no sliding feet, nobody seems to walk on the spot
- [x] By hand: running, dashing and swinging the sword into a walker (2026-12-26)
- [x] Saving and loading while standing on a walker's way or first stop (2026-12-26)
- [x] Things dropped on a walker's way can still be picked up (2026-12-25)
- [ ] Frame rate in a built game

## Night and day
Tested by script in the editor on 2026-12-24 with a fast clock (results in `Tools/DayNight/PROGRESS.md`).
- [ ] A whole 30-minute day at normal speed, also with fights and drops at night
- [ ] By eye: dusk and dawn look nice, nothing flickers when the lamps come on
- [ ] Fighting at night on the road: enemies and drops are easy enough to see
- [x] A whole New Game in one go: night clearing, first evening, then the clock (2026-12-26)
- [x] Dying and coming back at night (2026-12-26)
- [ ] Frame rate on High and Low in a built game, by day and at night

## Built game
- [ ] A built .exe: a whole New Game to Ashford, with the smoke, water, tips and the blue screen

## Controls: changeable keys, WASD and Mouse mode
Tested by script in the editor on 2026-12-27 (plan and pictures in `Tools/Controls`).
- [ ] A whole New Game in Mouse mode, with the wave lesson, fights and Old Gulper
- [ ] The same in WASD: it must feel as before
- [ ] Every key changed to something odd, then a talk, a shop, crafting, naming the hero and dying
- [ ] Mouse mode in a crowd of enemies: clicked and held walking, held right click, dash and sprint
- [ ] Clicking walkers, a chest behind a wall, items lying close together
- [ ] Every tome as the basic attack, also Charge with the button held
- [ ] Dragging fast between bag, hotbar, potion slots and worn gear; closing the bag in the middle of it
- [ ] The smaller hotbar is easy to read and click at other window sizes
- [ ] Alt+Tab with the walk or attack button held

## After Old Gulper (Ashford part 11, `World/AfterBossScene`)
Played by script in the editor on 2026-12-27: once from the win to control, once from a save that begins with the scene.
- [ ] By hand: a real first win, also at the far wall, in a dash, and during a wave
- [ ] Closing the game at the burst, in the talk, at the blue screen and in the fade: loot, level and title are there, the scene starts again, he is never locked in
- [ ] A second win: no scene, the door opens by itself as before
- [ ] Mashing F and clicking through everything: nothing is stuck, the blue screen still closes by itself
- [ ] Standing on loot when the scene begins or ends: it is picked up once, after the fade
- [ ] After the fade: "New title", then Elda's affinity; the sub quest is gone from the list
- [ ] The popup and the blue screen at other window sizes
- [ ] Sounds, by ear: cave air and drips from the opening door to the black, her steps fade as she leaves, the chime with the card; all follow the volume setting and stop if the scene is left
- [ ] Elda's eyes stay in shadow from "And if I had?" until she is gone (tears at "I know that."), also while clicking fast through the talks
- [ ] Small faces in her other talks (village, shop, gate, dungeon): they match the portrait and are gone when the talk is over

## Playtest fixes of 2026-12-25 to 27 (cards 1 to 35)
Checked by script when built, unless a line says otherwise; details in `Playtest_Cards.md`. All of these are by hand.
- [ ] Town portal (T): opens outside Ashford, F there and back to the same spot, killed slimes stay dead; not in the boss fight; behind the warp stone in Ashford
- [ ] Before Old Gulper is beaten the stone in Ashford does not answer and the dungeon altar leads to Ashford; after it both work
- [ ] Leaving the dungeon by its altar ends beside the warp stone in the clearing
- [ ] Dungeon after the first win: 60 slimes in 10 packs, 6 large ones: fair, fun, frame rate; the first visit is unchanged
- [ ] Large slimes: life, damage and size feel right, also several at once in a tunnel
- [ ] New visit: dropped items are gone; a portal trip and save/load keep them; opened chests stay open; the two potions on the floor never come back
- [ ] First fight: lose after half his life and try again in his room from there; after the first win every death ends in Ashford with full life and a fresh dungeon
- [ ] Wave lesson: mash dash as he lands and during the thoughts; all are said, then "Dash through it!", and only then the dash works
- [ ] Old Gulper with the shorter dash (2 tiles); hold Space after a dash to sprint
- [ ] At the back wall while he leaps: never inside or behind a wall
- [ ] "Don't show this again" in the skip box belongs to one save: a new game shows the warning
- [ ] Elda at the gate, the dungeon entrance and the boss door: feet together, breathes and blinks
- [ ] Clearing: slimes can't be reached before the sword is worn; the hero has the same size in the opening, the clearing and Ashford
- [ ] G beside a warp stone: the item lands on free ground and can be taken again
- [ ] A slime hits for 15 at level 1: fair? Awakening costs 1 F Rank stone; a level gives 1 stat and 1 tree point
- [ ] By ear: all recordings equally loud, no long gap at the dungeon entrance
- [ ] "E Rank" and so on everywhere the player reads a rank

## Elda back in her shop, later wave (cards 42, 43)
- [ ] A real F press and a real mouse click on Elda; F from behind the counter beside her
- [ ] After a real part 11: walk back to Ashford, she is in her shop and not at the gate; still so after save and load
- [ ] The boss or the hero dies in the half second between landing and wave: no wave appears
- [ ] Later phases: the waves of two or three jumps still come in order and can be dashed through

## Elda's trade window (card 39, `UI/TradeWindow`)
Checked by script when built (WASD and Mouse mode, 1920x1080): sell 1, some, all from the bag; buy E and D; too little money; full bag; refused things; all four ways to close; save and load; travel with it open. By hand:
- [ ] Look and text at other window sizes, also a narrow one
- [ ] Sounds, by ear: open, close, choose, sell, buy, refused
- [ ] Items with long names (rare and unique gear) in the middle box
- [ ] With changed keys: the new Use and Bag keys close it
- [ ] Play it for real: is the money from one dungeon run worth the walk to the shop?
- [ ] Tomes bought from her work in the hotbar and as the basic attack
- [ ] A new game after playing another save starts with 0 bronze

## Drop outside the bag, hotbar for tomes, loot (cards 45 to 47)
Checked by script when built (WASD and Mouse mode): drop by drag and by click, nothing dropped on window, slots and gaps; pickups to bag and potion slots; only tomes in the hotbar; 20,000 kills per zone; Old Gulper once. By hand:
- [ ] Drag and drop with a real mouse; other window sizes; sounds by ear
- [ ] A chest opened with a full bag stays closed and says so
- [ ] Potions given back after dying to Old Gulper
- [ ] Quit and load with a dropped item on the ground: it still lies there, and is not picked up by itself
- [ ] The small slimes Old Gulper spits drop nothing in the real fight
- [ ] A hero with stone find: fewer empty kills than 1 in 5

## Bertram's armour shop (card 38, zone `ArmourShop`)
Checked by script when built (Mouse mode, 1920x1080): door shut before and open after Old Gulper, entering, buying, too little money, selling Common, Magic and Rare, the question (keep, Esc, sell), stones and the Unique refused, ways to close, leaving, save and load. By hand:
- [ ] The same in WASD mode, and with changed keys
- [ ] After a real fight with Old Gulper: the door opens, also after loading
- [ ] Walk everywhere in the room, also behind the counter: never stuck, never hidden
- [ ] Day turning to evening while he is inside; other window sizes
- [ ] Leaving while a townsperson passes the door outside
- [ ] Full bag, and Max on a cheap ware; bought armour can be worn, crafted and broken down
- [ ] Sounds, by ear; the greeting's letter sounds
- [ ] Quit in the middle of the greeting, load: he says it again from the start

## Bronze, silver and gold (card 53)
Checked by script when built: buying with change at Bertram, selling and buying at Elda, save and load, long amounts in their boxes. By hand:
- [ ] The coins with real clicks and keys, walking up to both merchants
- [ ] Other window sizes: coins sharp, no text over the edge, also 1 silver 20 bronze on a ware
- [ ] Selling past 100 bronze: a silver coin appears; buying below it: it goes

## Nine Days Late (card 49)
Played by script when built (keys, 1920x1080), with save and load after each step. By hand:
- [ ] The same with the mouse: click on the cap, on Elda, on Bertram's door
- [ ] After a real fight: the cap is easy to see between the loot, also in a corner of the room
- [ ] Leave the dungeon without the cap by stone and by town portal, and come back for it
- [ ] Come to the guard from every side, also in the evening and with a townsperson in the way
- [ ] Quit in the middle of each of the three scenes, load: it goes on or starts again
- [ ] Sounds by ear; how long the silences feel

## His boots (card 51)
Checked by script when built (Mouse mode): socks before, boots after the black screen; walk, fight, dash, hurt, die, bag, load, travel; a new game in socks. By hand:
- [ ] The same in WASD mode, in the dungeon and in a real fight, also with tomes
- [ ] The boots in evening and night light: still to be seen
- [ ] Quit in the middle of the boots scene, load: his feet fit what has happened

## Quest log (card 61, design Tools/Redesign/Quest_Log/BRIEF.md)
Checked when built (Mouse mode): J opens and closes, Follow (button's click called from code), arrow mark and order on the HUD, Finished list with Elda's reward. By hand:
- [ ] Real mouse clicks on rows, small tabs and Follow; hover colour; mouse wheel and scroll bar with 7 or more quests
- [ ] World arrows: only the followed quest's goals; follow a sub quest; a followed quest with no place shows none
- [ ] Finish the followed quest; save and load while following; a new game after that follows nothing
- [ ] J in WASD mode and with an own key already on J; the Keys page with 11 rows a column
- [ ] J in a talk, while trading, in the menu, from the skill tree and from another page
- [ ] Two-line title, description, step counter, "N done before", empty log; glint of a new quest while another is followed

## Time and date (card 65, `World/DayClock`, `UI/DateBox`)
Decisions and what was checked when built: `Tools/DayNight/date/README.md`. By hand:
- [ ] A whole New Game: Thu Jan 4, 9 PM in the clearing and on the first evening; Fri Jan 5, 6 AM at Elda's. Close the game in the middle of that morning and load: still Jan 5
- [ ] Out of Elda's shop after the boots, by day: the clock goes to 9 PM, picture and box fit together
- [ ] Midnight while walking: the date changes, nothing jumps
- [ ] Load a saved game: the same date and time
- [ ] The box in the dungeon, on the road and in every shop; hidden in talks and story scenes; the bag and other pages lie over it
- [ ] Other window sizes (1280x720, 2560x1440, 4:3): sharp, under the map, quest list below it
- [ ] Sleep by mouse click; at midday; after midnight; quit during the black
- [ ] A story part and a talk with `date >=` (none exists yet)

## Horses at the meeting (card 66, `Tools/Redesign/Horses/BRIEF.md`)
Checked when built: they stand there by day during the talk; gone at the magic gate, back in town and in a save loaded after the meeting. By hand:
- [ ] Evening and night light on them
- [ ] Walk around and between them, WASD and mouse: he never gets stuck; before and behind them he is drawn right
- [ ] Come to the meeting from the east, past the horses: he still reaches his place
- [ ] Save and load after "Accept", before the meeting: they stand there

## The ride to the gate (card 67, `World/RankRideScene`, `World/RankGatePlace`, `Tools/Redesign/Ride/BRIEF.md`)
Checked when built: by day the meeting and the ride, both versions (with and without a body armour), arrival, Bram and Tilly go in, Elda at the edge, control back, +50 with Elda; at 9 PM the skip from the talk, no points after it, arrival and gate; all words by a test. By hand:
- [ ] Only a cap or trousers on: the version without armour
- [ ] Elda's affinity: the row on the Bonds page; "Don't show this again" ticked: no warning, the points are still gone
- [ ] The trot in motion at full speed: riders stay in the saddle, hooves don't slide, no jump when the road or a tree comes back; Low graphics too
- [ ] Skip: "Keep watching" goes on where it was; "Skip" in the silence between two talks
- [ ] Evening light on the whole ride (seen only behind the skip box)
- [ ] Close the game on the ride and at the arrival, then load: that part starts again; after it: Elda at the edge, Bram and Tilly gone
- [ ] Afterwards: walk around the four horses, back to town, Elda in her shop, to the gate place again (no horses, nobody)
- [ ] Quest log: "Ride to the gate", "Arrive at the gate", "Enter the gate"; its arrow
- [ ] Other window sizes (1280x720, 4:3, ultrawide): nothing empty beside or above the road
- [ ] The walk of Bram, Tilly and Elda in motion (code-made steps)

## 92 slimes in the dungeon (card 68, `Editor/DungeonBuilder.cs`)
Checked when built: 92 in the scene, 60 frames a second with 22 chasing in the hall (editor), 40 killed stay dead through the town portal, loot kept through portal and load. By hand:
- [ ] Fight through from level 3 or 4 by hand: is it deadly or fun? Potions enough?
- [ ] Save inside a pack, load: the slimes are back and can be on top of him (1.5 s of protection)
- [ ] Frame rate in the built game on Low and High graphics, fighting in the hall with skill effects and drops
- [ ] EXP and loot after a full clear: the level he reaches, bag space, stones

## Quest rewards and the Completed banner (card 62, `Tools/Redesign/Quest_Banner`)
Checked when built (flags set by code): paid once, not again after loading the flags, the large banner, the quest log. By hand:
- [ ] Finish a quest in normal play: the banner comes after the scene, not over it (Gulper: after Tutorial Completed)
- [ ] The sound by ear, and its loudness
- [ ] The small notice (Back in Ashford, The Shopkeeper, A Place to Stay)
- [ ] A real save and load: no banner, nothing paid again
- [ ] A full bag: the mana stones lie at his feet
- [ ] Quest log of an open quest: reward beside the Follow button
- [ ] A counting goal (Quests.Count): no quest uses it, never run

## What affinity with Elda gives (card 63, `Tools/Redesign/Affinity/5_Rewards.png`)
Checked when built (points set by code): one talk of the day, +10, the window after it, 10% less, the Bonds page. By hand:
- [ ] The next day in normal play: she talks again, once; the same day she opens the window directly
- [ ] All eight talks in a row, then number 1 again
- [ ] Save and load on the same day: no second talk, points kept
- [ ] Mouse mode: a click on her starts the talk
- [ ] Buy and sell at 200, 600 and 1000 points: the money is right, no heart line where the price stays (F stone)
- [ ] The price box when switching between things with and without the heart line, and at Bertram: nothing has moved
- [ ] Talking to her while a new notice hangs in the shop

## The E Rank dungeon (card 69, `Tools/Redesign/Dungeon2/Plan.png`)
Checked when built: in and out through the gate with F, every room walked to by a script, map fog at the start, Check Content. By hand:
- [ ] Walk from the gate to the boss room with the keys, and once in Mouse mode; a click on the gate goes in and out
- [ ] The whole map after exploring: only explored rooms show, the boss door shows when he stands before it
- [ ] Save and load inside: he is at the same place
- [ ] The town portal from inside and back: explored rooms stay on the map
- [ ] Die inside (by code): he comes back at the gate
- [ ] Low graphics; frame rate in the long rooms
- [ ] The quest "Enter the gate" stays open after he went in (its story part is not written)

## Skeletons in the E Rank dungeon (card 70, `Tools/Redesign/Skeletons/BRIEF.md`)
Checked when built: all four kinds attack and hurt, a pack killed with the sword, EXP and stones, piles of bones, death screen "Slain by a skeleton warrior", 72 frames a second (editor), Check Content. By hand:
- [ ] Play it with normal life from the gate to the boss door: deadly or fun, EXP, bag space
- [ ] Step aside from the arrow; dash through arrow, fire and slam; out of the red circle in time
- [ ] Is the warrior's wind-up clear enough without a red mark
- [ ] A hit breaks off the attack of warrior, archer and mage, not of the giant
- [ ] Break the line of sight round a corner: they come after him, then give up; nobody stuck at walls and pillars
- [ ] Skills, crits and burst on them; the hurt pose
- [ ] Sounds: borrowed ones (swing, spit, slam); are they right and not too loud with a whole pack
- [ ] Leave and come back; town portal: do killed ones stay dead as the slimes do
- [ ] Built game, Low and High graphics

## Old Gulper's larger dungeon (card 71, `Tools/Redesign/Dungeon_Large/Plan.png`)
Checked when built: every room walked to by a script, 256 slimes killed by code, the fight starts, the way out and its lock, Elda inside and at the boss door, 78 frames a second (editor). By hand:
- [ ] Walk and fight through by hand from a new game: deadly or fun, level at the boss, bag space
- [ ] Walk past slimes without fighting: how many follow him, frame rate then, do they come along to the boss
- [ ] Elda goes ahead unseen when he walks normally from the gate
- [ ] The whole story there in one go: talk, video, fight, she in the door, cap, way out
- [ ] Chest and both potions in the new places; each only once
- [ ] The world map brings him to the gate inside; town portal there and back, killed slimes stay dead (also far ones that sleep)
- [ ] Built game on Low and High graphics

## The necromancer (card 72, `Scripts/Enemies/Necromancer.cs`)
- [ ] The whole fight by hand with normal life: getting through the wall of skeletons, fire and bone hands fair to dodge, frame rate with the full wall
- [ ] Die to him: walk back from Ashford through the gate; he is at full life, the potions drunk in the fight are back
- [ ] Quit on the death screen, then load: the hero stands in Ashford
- [ ] Die to him while a town portal is open
- [ ] First win and a second win: rewards, loot, EXP; save and load after winning
- [ ] Old Gulper still has "Try again" and the half-life start
- [ ] Break his chant with a real sword (1,000 damage in 2.2 s)
- [ ] Reach him in time after he fades away: is 4 s tired enough to cut through the wall
- [ ] Dash, skills and Whirlwind against the wall; the skeletons go back to their places
- [ ] His sounds, all borrowed from other enemies
- [ ] Built game, Low and High graphics
- [ ] Amethyst Ring: save and load with it worn and in the bag, craft on it (a D stone can make it Rare), sell it to Bertram

## Sell all and Ctrl + click (card 73, 2026-12-31; "All" and its question for Magic replaced by card 91)
Checked: "All" with three stacks of E stones sold all 15; Ctrl + click sold the clicked stack of 7 only (window opened from code); the price tests pass.
- [ ] By hand at Elda and at Bertram, in WASD and in Mouse mode, also with the "move a whole stack" key changed in Settings
- [ ] Ctrl + click on a Magic or Rare piece asks first; on a thing they don't buy it only refuses
- [ ] "All" on Common gear sells every like piece, never a Magic or Rare one or what is worn

## Balance after Old Gulper (card 74, `Scripts/Player/ExpRules.cs`)
Checked: all tests; in Play with a test save, by code: EXP of a warrior at three hero levels, a first and a later boss win, the raised skeletons are frail. The levels below are calculated, not played.
- [ ] From a new game by hand: about level 7 at Old Gulper, 8 after him and at the E Rank gate, 9 at the necromancer
- [ ] Two or three grinds in the clearing: the EXP drops off, and the E Rank dungeon is still a fight
- [ ] Skeleton packs: warrior 3 hits, archer and mage 2, giant about 7; deadly but fair, potions enough, not a slog
- [ ] The necromancer with 18,000 life: length of the fight, fire 75 and bone hands 100, is his chant still breakable
- [ ] Old Gulper: his fight was not changed, but the hero is about a level lower there

## All money can be spent before the room is paid (card 76, 2027-01-01)
Checked: inn and trade tests; in Play with a test save: Bertram's Rusty Sword bought with the last 10 bronze (window driven from code); at the counter 3 bronze refused, 5 paid.
- [ ] By hand: spend everything at Elda and at Bertram, try the counter, earn 5 (farm, sell), come back, pay and sleep
- [ ] Nothing to sell and 0 bronze: the tip says "Sell something to Elda", is farming obvious enough?
- [ ] Save and load with under 5 bronze at the inn

## One pixel grid, camera nearer (card 86, 2027-01-01)
Checked: compiles, Console clean; `grid_check.py` 100% in town, gate, shop, dungeon at 1080p, in town at 720p, 1440p and on Low; story scenes with talk played once by "start from" flags; walking positions logged, no back-and-forth.
- [ ] Fights with the smaller view (15 x 8.4 tiles): skeletons see him from 8.5 x 5.5 tiles, archers reach 6.5, mages 7, so shots can start outside the picture; the Necromancer is half out of it from the doorway; Old Gulper's marks and body can be partly outside
- [ ] Bigger skeletons (1.5 times): body boxes, doorways, reach, packs, the Necromancer's wall stands tighter, arrows and fire land where shown
- [ ] Walk in every place: nothing trembles or shimmers; shake still looks right
- [ ] Rooms now scroll (shops, inn): counters, beds, doors and talks can all be reached
- [ ] Not seen in play: scenes that start by walking up or pressing a key (square memories, guards and cap, boots, inn counter and bed, notice, Gulper's door and after-scene)
- [ ] The clearing mist without the zoom
- [ ] Title screen, world map, death screen and level screen on the grid

## Portraits setting and close-up faces (card 90, 2027-01-01)
Checked: all 179 tests and Check Talks (0 errors) before the New game card went back to the classic face; in Play at 1920x1080 that card, the switch in Settings on the title, and one talk (`proud` with its stars, Elda opposite) in New and Classic.
- [ ] The other 15 new faces in the talk box, and the fade from one to the next
- [ ] A thought (the small window), a talk in `@dark`, and an unknown speaker's black shape, with New
- [ ] Switch in the pause menu in the middle of a game, then talk; still set after a restart
- [ ] 1280x720 and 2560x1440: pixels even and sharp
- [ ] Blue behind Elda and the others too with New: is that wanted?

## Nothing covers the quest notice (card 94, 2027-01-01)
Checked in Play in Old Gulper's dungeon, notices started by code: portal tip, a new title and a level-up take turns with the large and the small notice; cut by a scene for 2 s, it comes back and ends. No picture of the large one fully shown was taken.
- [ ] Beat Old Gulper and take the cap at once: the banner is readable, the portal tip comes after it
- [ ] A Place to Stay and Nine Days Late in normal play: one notice each, no "Quest complete" box
- [ ] A talk, the bag, an altar or dying in the middle of the notice: it goes on afterwards and is not lost
- [ ] Affinity after Old Gulper still comes, after the banner
- [ ] 1280x720 and 2560x1440: the key tip does not touch the small notice

## Close-up portraits for the town (card 97, 2027-01-01)
Checked: compiles, Console clean, Check Talks and 182 edit-mode tests; in Play at 1280x720 one line each of Bertram, Bram (as the guard), Tilly and the innkeeper with New, the innkeeper with Classic.
- [ ] appraising, approving, fond, flat and happy in a talk box (no line uses them until cards 92 and 95); they show in Classic too
- [ ] The other faces in their talks, and the fade from one to the next; is `puzzled` clear enough?
- [ ] Classic for Bertram, Bram and Tilly on screen; switching in Settings in the middle of a game
- [ ] Bertram's shop window still shows his old picture, in New and in Classic
- [ ] 1920x1080 and 2560x1440 sharp; the evening look

## Selling as an offer (card 91, 2027-01-01)
Checked: compiles, Console clean, the trade tests pass; in Play at 1920x1080 with the window opened from code and its buttons pressed by code: offer at Elda (count, taking back, Sell, Add all + Sell), a thing she does not buy, the question at Bertram and Keep it, a Magic piece without a question, closing with a full offer, buying one thing, the tooltip of a stone.
- [ ] Real mouse clicks at Elda and at Bertram, opened at the counter, in WASD and in Mouse mode
- [ ] Ctrl + click: sells at once, and a Rare only joins the offer; Sell it; Esc while it asks
- [ ] A changed "Move a whole stack" key shows in the hint
- [ ] Long names of Rare gear in the middle box; 24 things in the offer; total with affinity prices; the heart under a better price
- [ ] Tooltip in the offer, for a thing that is not bought, and none for a ware
- [ ] Other window sizes; sounds by ear; dying or travelling with things in the offer

## Swords bought, elements at the smith (card 92, 2027-01-01)
Checked: compiles, Console clean, 189 tests, Check Content fine; in Play on a test save with buttons pressed by code: bought an Iron Sword, forged Fire on it, hit a slime.
- [ ] Real mouse clicks at Bertram: buying the sword, the Forge tab, the sword place
- [ ] Forging a worn sword
- [ ] Gulper's Tooth refused on screen
- [ ] A sword with element lines
- [ ] Other window sizes; sounds by ear
- [ ] Save and load in Play
- [ ] Both boss fights without the dropped swords

## Screen edges at a hit and at low life (card 85, 2027-01-01)
Checked: compiles, Console clean; in Play in Ashford at night on a test save, by code: hit edge shows and ends, low edge on at low life and off above 35%.
- [ ] Real hits by a slime, a skeleton arrow and Old Gulper: edge and jolt; no edge on a dodge
- [ ] Many slimes at once: no flicker, enemies at the edge still visible
- [ ] By day on the road (never seen): is the low edge strong enough (0.6 + 0.2)
- [ ] Potion, altar, loading a save at low life
- [ ] Die at low life: death screen clean, no edge after waking
- [ ] Bag, map, pause menu, talk and story scene at low life
- [ ] Cave and town; 1280x720 and 2560x1440; grid_check.py at 1080p
- [ ] Old Gulper red marks still clear at low life

## Music (card 77, 2027-01-01)
Checked: compiles, Console clean. In Play on a test save, by code: Road on the title and into the clearing, night track in Ashford, indoors, dungeon, boss; death, retry, boss win, silent in the prologue and the door scene; music goes on with Sound at 0, silent with Music at 0; half as loud in a talk; Credits page seen.
- [ ] By ear: loudness under the sounds and recorded lines (`Base` 0.5 in Music.cs, default 6), each track in its place
- [ ] Day track in Ashford (never played), day to night fade, and back
- [ ] ArmourShop, InnUpstairs, AshfordGate, AshfordRide, ERankGate
- [ ] A track's end: 20 to 40 s of silence, then again; the indoor one twice; the boss track over its own end
- [ ] Back within 3 minutes goes on where it was
- [ ] After a boss: 3 s out, about 6 s silence, dungeon again (seen only with the door scene on top); same in Gulper's later fights
- [ ] Silent and back again: guard's cap, Ashford's gate, Ashford's memory; the boss video
- [ ] Wave lesson: music goes down with the sounds
- [ ] Settings with nine rows over the game and at other window sizes; click the Music pips
- [ ] Music and Sound kept after a restart; Credits by mouse

## Nights (card 82, `Enemies/NightRules`, 2027-01-01)
Checked: compiles, Console clean, all edit-mode tests pass. In Play on a test save, by code: outside at night 250/875 life and hits 30 (a large slime's 60 read, not landed), by day 100/350 and 15; a hurt slime stays at dusk; dungeon at 21:00 and the first fight keep day numbers; the tip shows, not again after loading.
- [ ] Played: packs of farm slimes at night at levels 2 to 4, large slimes
- [ ] Drops from real kills at night; night against a dungeon run for D stones
- [ ] The clock going into 20:30 and 5:30 by itself, with enemies in sight
- [ ] Loading a saved day; town portal out at night and back
- [ ] The tip behind a talk, the bag, another tip
- [ ] "Check the chances" in Give Item: the two night blocks

## Support tomes (card 83, `Items/Support`, 2027-01-01)
Checked: compiles, Console clean, all edit-mode tests pass. In Play on a test save, by code: Heavy goes in by click in the bag and the Basic attack spot; Whirlwind with it hits 32.3 against 23.0 and waits 10.4 s against 8; it stays after save and load; right click takes it out on the bar and the Basic attack spot, a full bag refuses; Elda sells it for 8 silver.
- [ ] By hand: drag Heavy onto a tome in the bag, on the bar and in the Basic attack spot, also from a stack of two
- [ ] Charged Slash and Crescent Wave hits with Heavy
- [ ] The seconds and shade on the bar over a whole cooldown
- [ ] A tome with Heavy dropped on the ground: pick up, save and load
- [ ] Drops from Old Gulper and the Necromancer (10%)
- [ ] Buying by click at Elda's, its tooltip there, the cheaper price with affinity
- [ ] Gold frame and ribbon on the bar in WASD and Mouse mode and at other window sizes
- [ ] Played: is it worth it on Whirlwind (10.4 s), is 8 silver right

## Loot names as a list (card 101, `UI/LootNames`, 2027-01-01)

Brief: `Tools/Redesign/Loot_Names/BRIEF.md`. Seen once: a pile like picture C in Mouse mode, the light under the pointer, and one click on "3x" took all three.

- [ ] WASD: click a name from 5 tiles away; again and press a walking key halfway (he stops); click in reach while walking; no strike in any of them
- [ ] WASD with a slime near: a click on a name strikes, the name does not light up
- [ ] F on a line takes every item of it that he reaches; the key shows in front of the line
- [ ] Bag with one free slot and two different lines, and five potions: one message, one sound, the rest stays
- [ ] Mouse mode: click the item's picture instead of its name (the whole line goes)
- [ ] A pile at the bottom edge (list above it) and at the side edges; two lists that meet; more than 10 lines ("+N more")
- [ ] Taking one line: the list holds still and closes the gap, and is rebuilt after 0.6 s
- [ ] A big pile after many kills, the boss's loot (Old Gulper, Necromancer), items thrown out of the bag, loot on both sides of a wall
- [ ] A list partly behind the hotbar, night, other window sizes, a left button bound to something else in WASD
- [ ] Rare and Unique plates and rays, skill tome plate, names in the dungeon's dark

## Elemental resistance (card 84, 2027-01-01)

Brief: `Tools/Redesign/Resistance/BRIEF.md`. Seen once: the four signs with a 7% vest and the fire breakdown, a mage's fire cut by it, a red slime's touch hitting. Tests cover the two formulas, the enemies' elements and which gear rolls it.

- [ ] Tooltip of a piece with fire resistance: "physical damage taken", the line, "If equipped" rows; the words fit on the Craft tab
- [ ] Armour row breakdown ("Physical hits"); a ring with the line; four lines added up; the line after save and load
- [ ] A sword's hit and a tome's hit on a red, green and blue slime with Fire, Ice and no element (numbers differ); a crit with All In; Riposte unchanged
- [ ] Necromancer: Grave Fire is resisted, bone hands and his skeletons' arrows are not; a skeleton mage, also a raised one
- [ ] No test yet: `NormalHit` equals a real hit, an element passed to `Hit`, a tome hit on an enemy, the line after save and load
- [ ] Playtest: nothing shows that an enemy resists. Is it noticed that the sword's element matters?

## Basic attack tomes (card 78, 2027-01-01)

Brief: `Tools/Redesign/Basic_Tome/BRIEF.md`. Seen once by code: the drop, the spot, both tips, kept after loading, one Ember Cut hit, Bolt Step mark, kill and wait.

- [ ] A new game to the warp stone by hand; also leaving without the book (it goes into the spot at the stone)
- [ ] Ember Cut: hits at 1.4 tiles, holding the button repeats, Third Strike, he is still pushed, a dash before the cut cancels it, crit turns it gold
- [ ] Bolt Step: never through a wall, no enemy near the mouse = sword, from the bar "No enemy near", a sword kill within 1 s clears the wait, chaining, the zigzag and ghost
- [ ] Heavy in each (1.4x and slower swing; 2.1x, 1 s + 3.9 s); both on the hotbar
- [ ] Tooltips, Stats tab with Ember Cut in the spot, grey lines on Craft and tooltip, buying Bolt Step from Elda
- [ ] Playtest: too strong in Old Gulper's dungeon? Is the plain sword still used?

## One interface style (card 100, 2027-01-01)

Brief: `Tools/Redesign/Interface/BRIEF.md`. Seen once at 1920x1080: the play screen in Ashford at night (life bar, map, date box, near tip, slots), the bag with a tooltip. Compiles, the 212 Edit Mode tests pass.

- [ ] Dungeon: boss bar and name, a spoken line (subtitle) clear of it, a tip, the date box; life bar area no brighter than about 50 of 255 in the dark
- [ ] Ashford by day: is the dark box calm there too?
- [ ] Bag tooltip with better and worse lines, Stats with a breakdown, Craft (buttons, arrows, question), Bonds, Quests (tabs, list, Follow)
- [ ] Trade with Bertram: both windows, plates, Forge tab, the question before selling
- [ ] A talk with choices (name tab, face frames, arrow), a thought, the name entry
- [ ] Skill tree (points box, Reset, help), world map, pause menu, settings, keys, skip question and corner hint, affinity gain box, points hint under the life bar
- [ ] Every line exactly 1 dot and sharp; no text touches or leaves its box; "EQUIPMENT" stands close over the head slot
- [ ] Other window sizes (1280x720, 2560x1440)
- [ ] Armour and the ring on the ground: armour is about 1.2 times as large as before; do name and light sit right?

## Four special slimes (card 79, 2027-01-01)

Brief: `Tools/Redesign/Slime_Types/BRIEF.md`. Seen once each in the dungeon on a test save, alone, with a level 1 hero: spit 21 and puddle 5 ("Slain by a spitting slime"), a hit during the puff removes the circle; lane, dash 30, dizzy 1 s that a hit does not end; split into two small ones that are safe at first; ring of slime, and a spot sets the slow (3.8 to 1.9 seen through `Slow`). A dungeon pack with its Spitter and Dasher seen. Compiles, 239 Edit Mode tests pass, Check Content clean.

- [ ] Not seen: the glob in the air and its splash; the small ones walking and breathing; the clearing packs in play; all four together; walking out of a spot with real keys
- [ ] Each one behind a wall, in a doorway, in a corner; a spit beside a wall; a dash that ends at a wall, among other slimes and on top of the hero
- [ ] Killed while it puffs, while the glob flies, while it aims, in the middle of a dash; the zone left with puddles and slime on the floor; out by town portal and back (the dead stay away)
- [ ] Two packs at once in one room; frame rate there with two Stickies
- [ ] His dash through a landing, through a Dasher, out of a ring of slime; dying to each ("Slain by a dashing slime")
- [ ] Whirlwind, Bolt Step and a heavy hit on a Splitter: both small ones are alive afterwards
- [ ] At night outside: life x 2.5, hits x 2, also for the small ones
- [ ] A red one of each against fire resistance
- [ ] Playtest: are two special ones in a pack too much for levels 2 to 4? Is the Spitter noticed in time? Is the Sticky understood without a tip? Is the dungeon now too long?

## Elite enemies (card 80, 2027-01-02)

Brief: `Tools/Redesign/Elite_Enemies/BRIEF.md`. Seen on a test save with the hero unhurtable: 9 elites chosen by themselves in the Gulper dungeon, 3 in the E Rank Gate; edge, tint, light and bubble on slimes and on warrior, archer and giant; elites of each twist killed by code, not with the sword; the burst's circle seen; its E stone went into the bag. 246 Edit Mode tests pass.

- [ ] Fight one of each with real attacks: sword hits on a shield (star, sound, cracks in the bubble), its breaking, a fast one chasing, the burst hurting and pushing the hero, a dash through it
- [ ] Not seen: a mage, the special slimes, a large slime, an elite on the road and in the farm packs
- [ ] At night (a large slime then has 2,188 life); out by town portal and back: the same elites, the dead ones stay away; save and load with the portal open
- [ ] Edge, tint and light on grass by day and at night, at a torch; are a red, a green and a blue slime still told apart; the pale hit flash under the tint; a fast archer or mage that backs off
- [ ] A burst beside a wall, in a doorway, in a crowd, two in a row, while he dies, while he leaves the zone
- [ ] Every tome, Whirlwind, Riposte and Bolt Step on a shield
- [ ] Frame rate with a full screen of slimes and a fast elite
- [ ] Playtest: are 4 in a dungeon enough to notice? Is the shielded giant too long a fight? A fast one's ghosts on a skeleton: too thick?

## Speech bubble emotes (card 104, 2027-01-02)

Brief: `Tools/Redesign/Emotes/BRIEF.md`. `@emote` in the talk files, `Dialogue/Emote.cs`. Seen once each in Play on a test save, all 10; the inn and the first meeting with the talk started directly.

- [ ] Skip a scene with Esc while a bubble is up; click fast through the lines; does a bubble stay over the black?
- [ ] At other window sizes and full screen: sharp pixels, right over the head
- [ ] `sleep` has no place yet. The `heart` is in card 102, at "...Thanks."
- [ ] `Emote.Show` from a scene script; somebody who walks while his bubble is up; somebody at the upper edge of the picture
- [ ] The redrawn question mark and dots in the game (only the new sweat drop was seen)
- [ ] The inn and the first meeting with Elda, played up to the bubble
- [ ] Playtest: are 10 bubbles too many, is one in the wrong place?

## The armour promise and the wide portraits (card 102, 2027-01-02)

Brief: `Tools/Redesign/Hero_Cape/BRIEF.md`, `DECISIONS.md`; portraits: `Tools/Redesign/Wide_Portraits/BRIEF.md`. Seen in Play on a test save: the whole scene with new and with classic portraits, the full bag (2 pieces, 1 piece, then it starts), skipping it, the worn items, the cape's slot and tooltip, his look in town. Skipping: heart beside Esc, the warning, no points; watching: +50 outside. Bram, Tilly, Bertram and the innkeeper wide in a talk each.

- [ ] Come from the gate by playing, not by a test save; the quest line before and after
- [ ] Walk, dash, swing in all four directions, drink a potion and die with the cape; at night and in a dungeon
- [ ] Take the cape off and on, drag it, sell it (0) and break it down (refused, with the reason); the Stats and Craft tabs; the look stays when he takes it off: is that right for the player?
- [ ] The Bonds page after watching and after skipping ("Listened to her at the counter"); "Don't show this again"; a save where the ride was skipped
- [ ] Every face of the four town people in its own scene, at the inn, in Bertram's shop and in the gate
- [ ] His 16 wide hoodie faces in their own scenes, from waking up in the clearing to the gate (seen: a plain one at the inn, `proud` with its stars in the hoodie and in the cape); the change to the cape in the middle of the armour scene; subtitles with his face
- [ ] Elda's wide faces in their own scenes, from the start of the game (seen: `unimpressed`, `sad`, `armour_quiet`); her silent look in `Ashford_11` (`hidden_turned`) has no wide picture and shows `hidden_back`: does it fit?
- [ ] Save and load after the scene; close the game in the middle of it: it starts again, he wears his old things
- [ ] Other talks after it with Elda and with the town people; the Classic setting in all of them
- [ ] Open the bag, trade and talk to Elda while the tip about the full bag is up; leave the shop with the tip up
- [ ] By ear: the bell, the buckle, the door; the dream at other window sizes
- [ ] The Inventory UI built again from nothing: the cape's slot is there and not over the basic attack
- [ ] Playtest: is the heart at "...Thanks." too much, is the silence after his question too long, is the dream clear?

## The Guild's map and gates (card 105, 2027-01-02)

Seen once: map, sheet, ride, green D gate, the skeleton dungeon, boss dead by a test hit, empty gate place, pay, the C Rank map.

- [ ] Mouse: click a gate, drag the map, Enter, Not now and the X; WASD with the sheet open; the C Rank map down to the border
- [ ] Skip the ride with each key and a click
- [ ] Old Gulper's dungeon to the end, with a real fight; are F, E, D and a wrong D (really C) fair for him alone?
- [ ] Town portal out of a gate and back: same visit, chests stay open; with the portal open choose another gate
- [ ] Clear a gate, leave by town portal, get paid, go back in and walk out
- [ ] Leave a gate early: enemies are back, opened chests stay open. A new gate with the same dungeon: chests are full
- [ ] Die in a gate, at an enemy and at the boss; close the game on the death screen
- [ ] Save and load on the way: in the ride, at the gate place, in the dungeon, after the boss
- [ ] Ten points: the C Rank line; a locked gate that becomes his rank

## The Guild scene (card 107, 2027-01-02)

Seen: the whole scene with Enter, the first bubble talk by mouse click, Skip in the close-up and in the "D?" bubble; at 1920x1080 in the morning.

- [ ] By ear: the stone cracking, the D, the thud of the stamp, the blips of the two in the bubbles
- [ ] Other window sizes and shapes (16:10, very wide): the close-up fills the picture, the bubbles stay inside it
- [ ] The hall in the evening: the light on the table and the darker rest while the two talk
- [ ] Skip during the card; close the game in the middle: the scene starts again
- [ ] F and Space in the bubbles; a hero name of 10 letters or more on the card, clear of the stamp
- [ ] Playtest: is the E long enough, is the flash before the D too bright?
