# Playtest cards

Solo Kanban: one card at a time. "Fix now" comes first, ideas wait in the Backlog.
Status: Backlog, To do, Doing (one card only), Check (fixed, not seen yet), Done (seen, and right).
Board: https://github.com/users/Shua-ro/projects/1/views/1 (private). It shows each card's title and column; the full text stays here. Change both when a card moves.

## Fix now: added 2026-12-28

| # | Card | Done when | Status |
|---|---|---|---|
| 45 | An item taken from the bag can't be thrown away by dropping it outside the window | Drag an item out of the bag window and let go, or pick it up and click outside: it drops on the ground at the hero, the whole stack in the hand. Letting go on the window itself or on a slot never drops it | Check: open the bag, drag an item outside the window, or click it and then click outside: the whole stack lies at his feet, and F takes it back. Letting go on the window or a slot drops nothing |
| 46 | The hotbar is only for tomes | Items he picks up go straight to the bag, potions to the potion slots first (full: the bag). Only tomes can be put in the hotbar, also by drag and Ctrl+click. Nothing is lost if the bag is full | Check: pick up a stone: it is in the bag; a potion: in the potion slots; a tome: in the bag, and it can be put in the hotbar. Nothing else goes in the hotbar |
| 47 | Not every enemy should drop something | A normal enemy drops nothing exactly 20% of the time, in every zone; a boss always drops something, also every later boss (user, 2026-12-28). Today it is about 33% for a slime in the dungeon, 31% in the forest, so there is a bit more loot than now. How (suggested, not confirmed): all odds stay as approved; when the roll gives nothing, an F Rank stone falls often enough that 20% is left. Old Gulper already fits (stones, Swallowed Iron and gear at 100%); the small slimes he spits still drop nothing | Check: kill many slimes: about 1 in 5 drops nothing; Old Gulper always drops something. Stone find makes the empty ones rarer |

## Fix now: playtest of 2026-12-27

| # | Card | Done when | Status |
|---|---|---|---|
| 44 | Ashford parts 2 to 8: the quiet Elda (new script of the user) | The first evening, the night and the morning play as in `Ashford_Script.md` parts 2 to 8 | Check: New game, or Tools > OpenWorld > Story > Start From... > Ashford_Square: she acts as if she had not heard her name, then tea and her ledger, the lamp, the notice, her question in the dark, the gate. No ledger close-up (dropped by the user, 2026-12-28) |
| 42 | After Old Gulper, Elda is not back in her shop, and the blanket and tea of the story still lie there | From the first return to Ashford on she stands behind her counter for good and can be clicked (F too); blanket, cups and tea are gone | Check: after the boss (Start From, last part), go into the shop: Elda is behind the counter, the blanket, cups and pot are gone; F beside her or a click on her walks up and opens her trade window (card 39); she is no longer at the gate |
| 43 | Old Gulper's jump: the wave starts the moment he lands, no time to dodge | The wave starts 0.5 seconds after the landing, at every jump that makes one, also in the wave lesson | Check: fight Old Gulper: after a jump he trembles for half a second, then the wave starts; in the first wave of a game you are stopped when the wave starts |
| 33 | Items left on the dungeon floor are still there on the next visit | A new visit starts with none; a portal trip and save/load keep them; opened chests stay opened | Check: drop something, leave by the altar, come back: it is gone |
| 34 | The two health potions lying in the dungeon come back every visit | Once picked up, each is gone for good in that save | Check: take one potion, leave and come back: only the other is there |
| 35 | The half-life checkpoint and the retry in the boss room are also there when grinding | Story only; after the first win any death in the dungeon brings him to Ashford with full life, and the dungeon is fresh | Check: after beating Old Gulper, die to a slime and to him: both end at the warp stone |
| 27 | "Don't show this again" in the skip box also hides the warning in other new games | The tick belongs to one save; every new game shows the warning again | Check: tick the box, then start a new game: the warning is there again (the Settings row says "In game" on the title screen) |
| 28 | Elda stands frozen in the middle of a step, sword out, at the Ashford gate, at the dungeon entrance and at the boss door | She stands still with both feet down, sword in hand, breathes and blinks | Check: gate, dungeon entrance and boss door: feet together, sword in hand, she breathes and blinks |
| 29 | Leaving the dungeon puts him on the closed side road in the forest, not at the warp stone (leftover from when the dungeon opened there) | He arrives beside the warp stone in the clearing | Check: leave the dungeon by its altar: you stand at the warp stone in the clearing |
| 30 | The town portal in Ashford stands by the well | It stands behind the warp stone, on the round paving at the very top; he arrives there and goes back from there | Check: T, then F: the portal is centred above the stone; you arrive right of the stone; walk up and a little left for F back |
| 31 | Too few slimes to farm; no large ones (replaces the amount in card 24) | Dense packs like Path of Exile, with a few large slimes that have more life and damage; the first visit stays unchanged | Check: 60 slimes in 10 packs, 6 large ones; one clear is about 1,700 EXP |
| 32 | He can warp out of Ashford as soon as he has entered it | No warping out of Ashford until Old Gulper is beaten; the gate and a portal back into the dungeon still work | Check: before the boss the stone says it does not answer and the dungeon altar leads to Ashford; after it both work as before |

## Fix now: playtest of 2026-12-26, evening

| # | Card | Done when | Status |
|---|---|---|---|
| 10 | Clearing: he is small in the opening with the smoke | He has the same size there as when he walks | Check: same size in the opening |
| 11 | Ashford: he is suddenly smaller than in the clearing (1x there, 1.5x everywhere else) | He looks the same size in every place, and the people of Ashford fit him | Check: 1.5x in Ashford too; house doors look short beside him |
| 12 | Slimes are no threat to a level 1 hero (5 damage of 200 life) | A slime hurts: first try 15 a touch | Check: 15 a touch, 14 touches to die |
| 13 | "F  World map" lies on top of the stone, the waypoint looks hidden behind it | Stone and label are clear at first sight | Check: prompt at the top, nothing on the stone |
| 14 | The warning about losing affinity with Elda goes away | It comes every time, until the player ticks "Don't show this again" | Check: comes every time until ticked off |
| 15 | Awakening gear costs 3 F stones | It costs 1 | Check: costs 1 F Rank stone |
| 16 | Voices: one is louder than the other | All recordings equally loud | Check: all recordings equally loud |
| 17 | Dungeon entrance: awkward pause between his answer and "Then lead the way" | The talk flows | Check: about 0.25 s between speakers |
| 18 | Elda's voice is too old for her face | A new voice that sounds 19 to 22, chosen by the user | Check: Elda's new voice is in |
| 19 | New words at the entrance: Elda "It looks like an E Rank Dungeon to me." and his answer "It is. ...Mostly." (chosen by the user) | New words in the game and recorded | Check: new words and recordings in the game |
| 20 | Rank letters stand alone ("an E", "D") | The player always reads "E Rank", "D Rank" and so on: talks, quests, items, stones, menus | Check: "E Rank" everywhere; badges keep the letter |
| 21 | Old Gulper: try again inside his room, the shockwave lesson with the old game's lore, new rewards | He comes back in the room, half-life checkpoint, "Dash through it!" at the first wave, tome Charged Slash and title +1% crit at the first win | Check: built and tested by script; fight it once by hand, listen to the four thoughts |
| 22 | MAJOR: Old Gulper pushed him into the back wall of the boss room and he can't get out | Nothing in the fight can put him inside or behind a wall; if it ever happens he is put back on the floor at once | Check: stand at the back wall while he leaps on you; you stay on the floor and can walk out past him |
| 23 | Wave lesson: a dash pressed too early skips or misses the voice lines | No control from the moment the first wave starts until the thoughts are over; then only the dash works | Check: mash dash as he lands and during the thoughts; all three are said, then "Dash through it!" and only then the dash |

## Fix now: playtest of 2026-12-25, evening

| # | Card | Done when | Status |
|---|---|---|---|
| 1 | Clearing: the way back uses an old waypoint | Travelling back puts the hero at the warp stone, and the stone is where you use it | Check: he arrives beside the stone; F and the label are at the stone |
| 2 | Clearing: the sword and the bag can be skipped, and the slimes then stand frozen | The hero can't get to the slimes before the sword is in the weapon slot | Check: an unseen wall until the sword is worn; the sword tip shows |
| 3 | Too many points: 3 stat points a level | Each level gives 1 stat point and 1 skill tree point | Check: 1 stat and 1 tree point a level; one stat point is worth the old three |
| 4 | Extra stat points after the talk in the shop (user not sure) | Cause found, or shown that it does not happen | Check: does not happen (points unchanged over the shop talks, the night, a zone change and a load) |
| 5 | Two places on the forest road block the hero where nothing stands | He can walk through the empty ground at both places | Check: empty forest squares opened; trees block at the trunk only |
| 6 | Ashford: "F  World map" is far from the warp stone | The label is at the stone, and F works where you would expect | Check: label over the stone, F all round it |
| 7 | Shop: he drinks with the sword in one hand and a floating extra arm | No sword while he drinks, and the cup is held by his own arm | Check: he drinks with his own arm (3 new frames, not judged by you yet), no sword |
| 8 | "(Ashford... I know that name.)" has a calm face | Shocked, wide eyes | Check: shocked face |
| 9 | Blue quest screen shows the reward | Reward: ??? on the screen and in the quest list | Check: Reward: ??? on the screen and in the quest list |

## Doing now: backlog picked by the user on 2026-12-27

| # | Card | Done when | Status |
|---|---|---|---|
| 24 | More slimes in the clearing area | Many to farm when he comes back, in packs, blue, green and red; the first visit is unchanged | Replaced by card 31 |
| 25 | An item dropped with G beside a warp stone lands on the stone | It lands on free ground beside it and can be taken from every side | Check: drop beside the stone from each side; from above it, the item lands partly behind the tall stone |
| 26 | Town portal like in PoE 2 | A button opens a portal where he stands; it leads to Ashford and back | Check: T outside Ashford, stand still, F; F in the square brings you back to the same spot and killed slimes stay dead. Not in the boss fight. Where it stands in Ashford: card 30 |

## Backlog

Added by the user on 2026-12-27. Not started.

| # | Card | Done when | Status |
|---|---|---|---|
| 36 | `Ashford_Script.md` still has the old entrance lines, rank words and Old Gulper story | The script says the same as the game | Done 2026-12-28: every spoken line of parts 1 to 11 compared with the talk files; only the thoughts in part 1 were old |
| 37 | High graphics are slow (the user saw about 40 fps) | Measured what costs the most; High is faster and looks the same (aim 60 fps, not promised) | Backlog, on hold until the word to start |
| 38 | Armour and weapon shop in Ashford: buy and sell both, no separate blacksmith | Designed, approved by the user, built | Check: get the boots from Elda first (card 49; Start From > NineDays > Shop), then walk into the door of the armour shop in the square; before the boots it stays shut. Press F at the counter or click on Bertram: the first time he says four lines, then the window opens; afterwards it opens directly, also after loading. Buy the Rusty Sword 10, leather cap 60, trousers 90, vest 120, Steel Sword 150; sell swords and armour from the bag. A Magic or Rare piece asks once first; he refuses Gulper's Tooth and stones, Elda refuses gear. Leave by the door, save and load. Prices: `Tools/Redesign/Armour_Shop/BRIEF.md` |
| 39 | Elda's trade window | The player can trade with Elda | Check: get the boots from Elda first (card 49; Start From > NineDays > Shop), then press F at the counter or click on her; before the boots nothing happens. Then: her stones left, the bag right. Sell mana stones, cores and iron from the bag (1, some, All), buy F, E and D stones, health potions (5 is the most he can carry) and the tomes Crescent Wave and Whirlwind; F, Esc, the bag key or the cross closes it; the money is also in the bag and still there after loading. Prices: `Tools/Redesign/Elda_Trade/BRIEF.md` |
| 40 | The story after Old Gulper | Written and locked with the user | Written and locked 2026-12-27 (`Ashford_Script.md` part 11). Built with card 41 |
| 41 | Build part 11: Elda at the open doors, 4 hidden-face pictures, achievement popup, blue screen SUB QUEST COMPLETE, his thought, fade out | It plays once, after the first win, as written in `Ashford_Script.md` part 11 | Check: beat Old Gulper for the first time (or Tools > OpenWorld > Story > Start From... > Boss): Elda at the open door, her four hidden faces, both popups, and after the fade you stand in the boss room with the loot. Sounds (cave air and drips from the opening door to the black, her steps getting quieter, the chime with the card; they follow the volume setting and stop if you leave) and her small faces (they match her portrait in every talk) |
| 48 | South part of Ashford City, with the Castle Gate (user, 2026-12-28). Ashford is a small castle, and the Castle Gate is the way out of it. The town itself gets longer: he walks on over the bridge and down the south road, no teleport and no new zone. Closed during the tutorial quest (taken as: until Old Gulper is beaten, like the shops). The inn, where he lives, is NOT part of this yet: the story brings it in with card 52 | Designed and approved by the user first, then built: he walks south without a loading screen; before Old Gulper something fitting stops him | Backlog |
| 49 | Main quest NINE DAYS LATE: dialogue (user, 2026-12-28). Starts in the boss room after Old Gulper: the purple cap, back to the guards, Elda gives him boots, then her trading opens. Words LOCKED 2026-12-28: `Nine_Days_Late_Script.md` | Built and voiced word for word. Decided (user, 2026-12-28): her trading and Bertram's shop open after the boots, no longer right after Old Gulper; the quest dialogue can't be skipped; the boots are only a story item, no gear | Check: Tools > OpenWorld > Story > Start From... > NineDays > Cap (or beat Old Gulper), then Load game. The purple cap lies in the boss room: F or a click. Go out to the guard left of the gate: he takes it. The bread table by the bakery is empty. In Elda's shop walk to the counter: the boots, the long silence, "Quest complete". Then Elda trades and Bertram's door is open, both not before. Save and load in between. From the boots on he is drawn with them (card 51). NOT voiced yet |
| 50 | Quest RANK UNCONFIRMED: dialogue (user, 2026-12-28). The morning after card 52: the notice, Elda ("Mara" in town), Bram and Tilly at the gate. Draft: `Rank_Unconfirmed_Draft.md` | AFTER card 48 (user) and after cards 49 and 52, which it follows in the story. Words locked with the user, then built and voiced. Needs art: Bram, Tilly, Elda's glare | Backlog |
| 51 | Change his outfit: he wears the boots Elda gives him (user, 2026-12-28). Until then he is in his socks | AFTER card 49. From the moment he puts them on he is drawn with boots everywhere: standing, walking, fighting, drinking, dashing, in the menus; still so after loading. Before that he stays in socks. Only his feet change; the look is judged here | Check: look at `Tools/Redesign/Hero_Boots/Before_After.png` first. Then Tools > OpenWorld > Story > Start From... > NineDays > Shop, Load game: he stands in socks. Walk to the counter: after the black screen he wears brown boots. Walk, fight, dash, open the bag, save and load, go to town: still boots. A new game: socks again. Another version (A flatter, C higher on the leg, `Preview.png` in the same folder): change the letter in `HeroOutfitBuilder.Outfits` and run Tools > OpenWorld > Build Hero Outfits |
| 52 | Side step A PLACE TO STAY: dialogue and the inn (user, 2026-12-28). This is where he stays from now on. In the evening after card 49 he finds the inn, pays for a room and sleeps; the next morning card 50 begins. Draft: `A_Place_to_Stay_Draft.md` | AFTER card 49, before card 50. Words locked with the user, then built and voiced. Needs art: the inn outside and inside, the innkeeper. The room costs 5 bronze (card 53 first). To settle first: where the inn stands (the south part is card 48) | Backlog |
| 53 | Money is bronze, silver and gold (user, 2026-12-28): 100 bronze = 1 silver, 100 silver = 1 gold. Every price keeps its number and is in bronze. Plan: `Currency_Fix_Draft.md` | BEFORE card 52. The game keeps one total in bronze and shows it as coins, largest first, so change is given by itself: with 1 silver he can buy for 10 bronze and has 90 left. Three coin pictures in the bag and both trade windows; no "gold" left where bronze is meant, `Ashford_Script.md` too | Check: sell something to Elda and look at the coins in her window and in the bag; past 100 bronze a silver coin appears. Buy the Rusty Sword (10 bronze) at Bertram with 1 silver: 90 bronze are left. The leather vest costs 1 silver 20 bronze. Still the same after saving and loading |

Decided by the user on 2026-12-27: closing the game in the middle of the Old Gulper fight does NOT count as a loss (as it is today).
