# OpenWorld Architecture Guide

This is your map of the project. Keep it open when you add something new.

## How to add

Copy the nearest one that exists, change it, then run **Tools > OpenWorld > Check Content**: it names every missing or wrong thing and the file. The game finds the files by itself; there are no lists to keep. For the rules of loot, saves and points: Window > General > Test Runner, Edit Mode, Run All (half a minute).

- **An item:** copy a prefab in `Resources/Items` (folders inside are free). Fill in `Item`: a new `Item Name` (saves use it: never change it later), icon, type. Gear: its slot, `Grade`; armour also `Less Damage`; a sword also a `Weapon` with damage. A potion: `Heals`. Keep the tag `Item`. No enemy drops a sword: sell it at Bertram (`Trade`) or give it as a fixed reward.
- **An enemy:** duplicate a prefab in `Prefabs/Enemy` and the `.asset` with its numbers (life, XP, level, touch, speed, loot). Point the prefab's `Enemy` at the new `.asset`, give it its pictures, put it in a scene. Choose its element (`Touch Element`, `Resists`, `Weak To` on the `.asset`; a coloured slime: on its `SlimeColour`). Keep the tag `Enemy` and the layer. A new way to fight is one more small component beside `EnemyWalk` and `EnemyTouch`. Set `Body Size` and `Body Middle` (tiles, its picture without empty pixels): it can be an elite, and Check Content asks for them. A new way to walk or fight asks `enemy.WalkSpeed`, `enemy.TouchEvery` and `enemy.PauseTimes`, not the data: a fast elite has others. A special slime is one class on `SlimeMoves`, which takes the place of `EnemyWalk` and the Animator (a row in `Editor/SlimeTypesBuilder.cs` makes its data and prefabs).
- **What an enemy drops:** the `Loot` of its `.asset`. What Magic, Rare, lines and stones mean for all: `Items/LootRules.cs`.
- **A place:** its scene (section 6, "Add a new zone") and a copy of a file in `Resources/Places`, named exactly like the scene: name for the player, loot grade, floor, where it is on the map. An outdoor place whose enemies get harder at night needs the tick `wildAtNight`.
- **A skill in the tree:** one row in `Player/SkillTreeSwordsman.cs` with the node's id (point at the node in the Editor to see it). More than numbers: a name at the end of `Power` in `SkillTree.cs`, given in the row, and its effect where the code asks `PlayerSkills.Has(Power.X)`.
- **A skill tome:** a class in `Player/Tomes` (copy the nearest), its name in `Tome.Make`, and an item with the same `Item Name` and `Is Tome` on. A tome for the Basic attack spot sets `basic`; `element` is what its hits are of (none = the sword's); `CanStart` false lets the sword swing instead.
- **A support tome:** a row in `Items/Support.cs` and an item of the same name in `Resources/Items/Tomes`, with `Is Tome` off.
- **A talk:** a few lines in a small text file in `Dialogue/Resources/Talks`; no code, no scene. How to write one is one page: `Tools/Dialogue_System/RULES.md`. All talks: `Tools/Dialogue_System/INDEX.md`. Then **Tools > OpenWorld > Check Talks**.
- **A speech bubble over somebody's head:** `@emote sweat` under a line in the talk file (`@emote Elda glare` = over somebody else), or `Emote.Show(elda.transform, "heart")` in a scene script (`Dialogue/Emote.cs`). Sparingly. It finds people by the names of their pictures (`Elda_...`, `Tilly_...`); a scene that shows another picture in place of the hero sets `Emote.StandIn`. **A new symbol:** draw it in `Tools/Redesign/Emotes/build.py`, in Unity duplicate a picture in `Resources/Emotes` (it keeps the settings), give it the new name and put the new drawing over it; its speed is a row in `Paces`.
- **A part of the story:** a few lines in `Story/Resources/Story/<chapter>.txt`: what must be over, place, night or clock, what plays, the flag at the end. A part that is only a talk needs no code. One page: `Tools/Story_System/RULES.md`; the whole story in order, one row per part: `Tools/Story_System/INDEX.md`. Then **Tools > OpenWorld > Story > Check Story**; **Start From...** plays from any part.
- **A key the player can change:** a name in `GameKey` (`Core/KeyBinds.cs`), its row and its default in each control mode there, and a property in `GameInput` that scripts ask. The Keys page in the settings shows it by itself.
- **Something the mouse can click in the world** (Mouse mode): `IClickable` (`World/IClickable.cs`) on its script, `Clickables.Add` in OnEnable and `Remove` in OnDisable. Copy `World/Chest.cs`. `Use()` does what F does there.
- **One more potion slot:** `PotionSlots` in `Editor/ControlsHudBuilder.cs`, a `GameKey` with its row, and the slot in `GameInput.PotionSlot`; then **Tools > OpenWorld > Build Controls HUD**.
- **A playable class:** a list like `SkillTreeSwordsman`, joined in `SkillTree.Filled`; its entry in `HeroClasses.asset`; its attack beside `Player/SwordAttack.cs`. The prologue, first zone and first weapon are still the Swordsman's.

## 1. How the game is put together

Two scenes are always loaded. On top of them sits exactly one **zone**, and travelling swaps it.

| Scene | What it holds |
|---|---|
| Bootstrap | Always loaded. The player, the camera, the event system, the title pages (`TitleScreen`), the pause menu and settings (`GameMenu`), and `Zones`, which swaps zones. |
| UI | Always loaded. Bag, hotbar, HUD, skill tree, dialogue, respawn screen. |
| WorldMap, Village, EldaShop, ArmourShop, GuildHall, DGrade, ERankGate | Zones. Only their own ground, props, enemies, light and spawn point. |

- `Core/Zones.cs` does the travelling: `Zones.Travel("Village", "Waypoint_ToRoad")` fades out, unloads the old zone, loads the new one and puts the player at that waypoint (or at the zone's spawn point).
- Because the player and the UI never unload, items, level, stats, skills and health carry over by themselves.
- A zone is rebuilt each time you enter it, so ordinary enemies come back. Dropped items are remembered. One-time things use a flag in `StoryFlags`: `ItemPickup.onceId`, `Chest.onceId`, `EnemyGroup`'s flag, a talk with `@once`.
- Play always starts the real game, at the title screen. While designing a zone, tick **Tools > OpenWorld > Play From Open Scene** to start in the open one instead; nothing is loaded or saved then (`Editor/PlayFromZone.cs`).

**Never put a player, main camera or event system in a zone.**

- A new game first plays the prologue video (`UI/Prologue.cs`, `Resources/Prologue/Prologue_Clean.mp4`) before its first zone loads. Its lines and their times are at the top of the script; holding Esc skips it.
- After the video a new game wakes up in the clearing, the tutorial in `WorldMap` (section 4, "The clearing").

### Saving

- `Core/SaveGame.cs` saves by itself: after a story flag, a level up or arriving in a zone, every 15 seconds, when the pause menu opens, and when quitting. Never while travelling, dying or talking.
- `Core/SaveFiles.cs` is the disk side: three slots as JSON in `AppData/LocalLow/DefaultCompany/OpenWorld/saves`, each with a backup.
- **Something new to remember?** A one-time event: set a flag in `StoryFlags`, done. Anything else: add a field to `SaveData`, fill it in `SaveGame.Capture`, put it back in `SaveGame.Restore`.
- Items are saved by `itemName`, plus what gear had rolled (`SaveData.Roll`). A new field needs no new save version: in an older file it is simply empty. The first save over a file from an older version keeps that file as `slot1.json.v1`.
- Zones are saved by scene name, skills by id. Renaming an item, zone or skill loses it in old saves (skill points are given back).
- `SaveData.hero` is the class, `enum Hero` as a number: never reorder that list, only add at the end. An older file lacks it, which is 0, Swordsman. When a second class becomes playable, raise `SaveData.CurrentVersion` in that job, or an older build loads a Mage as a Swordsman.

### The main menu

- `UI/TitleScreen.cs` has the three pages (main menu, hero cards, saved games) and their rules: a new game takes the first empty slot and never overwrites; F on an empty slot uses that slot. `UI/TitleBackdrop.cs` is only the picture behind them. `UI/MenuChooser.cs` is choosing by keys or mouse, for these pages, the pause menu and the settings. `GameMenu.Title()` runs it all and hands `Zones` the slot, save and class.
- **Adding a class to the menu:** fill in its entry in `Art/UI/Title/HeroClasses.asset` (title, weapon, sentence, portrait for the card, picture behind its saves, accent colour, `playable`). No menu code and no rebuild. Without a portrait the card shows a question mark, without a save picture the sunset. What the game itself needs for a second class: "How to add", at the top.
- The menus are built by **Tools > OpenWorld > Build Game Menu**; change `Editor/GameMenuBuilder.cs`, not the objects in Bootstrap. The game's title is one text, `Title/Main/Words/Name`.
- The big letters use the font `monogram (Hard)`: square pixels, only in sizes 16, 32, 48 and so on. The glows, dark sides and round corners are drawn by `Tools/Redesign/Main_Menu/ui_bits.py`.

### Sounds and settings

- **Playing a sound:** `Sfx.Play(Sound.Hit)`, from anywhere, also while the game is paused. That is the only way to play one: `Core/Sfx.cs` picks one of the takes, varies the pitch, plays the same sound at most once per 0.05 s and never more than 16 at once. `Sfx.Stop(Sound.BossRush)` fades one out.
- **The files** are in `Resources/Sounds` and are made by `Tools/Sounds/make_sounds.py` (plain Python, nothing downloaded). To change one: edit its recipe, run the script, listen in `Tools/Sounds/listen.html`, then run it with `--install`. How loud each sound is, is set there too, not in Unity.
- **A new sound:** add a recipe, add its name to the `Sound` list in `Sfx.cs`, call `Sfx.Play`.
- **Conversation voices:** `DialogueSystem` plays a short blip every second letter while a line types out. The speaker's row in `Talks/People.txt` picks the voice: `VoiceHero`, `VoiceElda` (also while she is still "???") or `VoiceOther` for everyone without one. Thoughts (lines that start with a bracket) are softer, people marked `silent` have none. A voice for a new character: a recipe, a name in `Sound` (`VoiceX`), and `sound X` in the row.
- **Settings** (`Core/GameSettings.cs`): sound volume 0 to 10, in PlayerPrefs, so it belongs to the computer and not to a save slot. Fullscreen or window is remembered by Unity itself. The menu is the third panel of `GameMenu`.
- **Graphics** High or Low (`GameSettings.HighGraphics`, PlayerPrefs; High by default): `DayNightLook` applies it at once. Low turns off Bloom (by its own runtime volume, the profile assets are never changed) and the moving things; colours and lights stay. `GameMenu` adds the row itself (a copy of Screen), so the menu builder and the Bootstrap scene know nothing of it.
- **Music** (`Core/Music.cs`): it makes itself like `Sfx` and looks each frame where the hero is: a boss fight, the title, or the zone (the list is in `Wanted()`; a new zone gets its line there, or it is silent). Six files, `Resources/Music/<slot>.ogg`, all levelled to -20 LUFS; `Base` in the code sets how loud under the sounds. A piece ends, rests 20 to 40 s and starts again; back in a place within 3 minutes it goes on where it was. It is silent in videos (`Prologue.Playing`) and on the death screen, half as loud in talks, and goes down with `Sfx.Quiet`. A story scene that wants silence calls `Music.Silence(this, seconds)` and `Music.Return(seconds)`.
- **Two volumes:** the Sound setting is `AudioListener.volume`; the music's sources ignore it (`ignoreListenerVolume`) and use `GameSettings.MusicVolume`.
- **Credits:** the title's "Credits" page shows `Resources/Music/CREDITS.txt`. Four tracks are CC-BY: their credit must stay.

## 2. Folder map

```
Assets/_Project/Editor     Editor-only tools (ProjectOrganizer: the Organize Project Folders menu item)
Assets/_Project/Scripts
  Core/       Game-wide plumbing: Zones, GameInput, GamePause, CameraFollow, FrameLimiter, Sfx (sounds), Music, GameSettings
  Player/     The player: Player, PlayerMovement, SwordAttack, Experience, SwordHitbox, PlayerInteractor, SkillTree..., Tomes/ (one class each)
  Combat/     Things that fight: Health, PlayerCombatStats
  Enemies/    Enemy, EnemyData (one file per enemy), EnemyWalk, EnemyTouch, Aggro (slimes), SkeletonFight (skeletons), SlimeMoves and the four special slimes, and the boss
  Items/      What an item is: Item, Gear (rolls gear), LootRules (its numbers), LootTable (what one enemy drops), Crafting (what mana stones do), ItemPickup, ItemLookup, ItemDropper, Weapon, WeaponData
  Inventory/  Bag, hotbar, equipment: the slot data, the slot drawing, the managers
  Story/      Story (whose turn it is), StoryParser (reads the list)
  Quests/     Quests as data: QuestData, Quests (who is where), QuestTracker (the list), QuestTarget (for the arrows)
  UI/         Screens and HUD: HealthGlobeUI, ExpBarUI, DialogueSystem, RespawnManager, FloatingText, DungeonEntryScreen
  World/      Things placed in the world: Waypoint, Chest, DungeonPortal, FarAsleep (monsters off the screen), DungeonMap (fog of war)
```

Art, prefabs, scenes and tiles will move into `Assets/_Project` too. Run the menu item **Tools > OpenWorld > Organize Project Folders**. The target layout is:

`_Project/Scenes`, `_Project/Prefabs`, `_Project/Animations`, `_Project/Art`, `_Project/Tiles`, `_Project/TilePalettes`, `_Project/Fonts`, `_Project/Rendering`.

`Settings`, `TextMesh Pro` and `Welcome` stay outside `_Project`. They belong to Unity or to packages.

## 3. How scripts talk to each other: the 4 rules

### Rule A: same prefab or object, use the Inspector

Dragging a reference in the Inspector is fine here. Example: `EnemyWalk` has an `EnemyTouch attack` slot, and both sit on the same slime prefab. `EquipmentManager` has slots for `InventoryManager` and `HotbarManager`, which live in the same UI scene.

### Rule B: across scenes, use a "front door"

You can't drag something from the UI scene onto an object in WorldMap. Unity only links objects inside one scene. So the important objects register themselves in a static `Instance` in `Awake`, and anyone can reach them.

| Front door | Use it for |
|---|---|
| `Player.Instance` | `.Health`, `.Movement`, `.Experience` |
| `InventoryManager.Instance` | The bag and the cursor item (`.Hand`) |
| `HotbarManager.Instance` | Where picked up items go, the hotbar (only tomes) and the potion slots |
| `PlayerCombatStats.Instance` | Current weapon damage |
| `DialogueSystem.Instance` | Opening an NPC dialogue |

Example, from `PlayerInteractor`: `HotbarManager.Instance.AddItem(pickup.item)`. The player is in the Bootstrap scene and the hotbar is in the UI scene.

Always check for `null`. A front door is empty if its scene is not loaded.

### Rule C: "something happened" means an event

An event is a notice. Scripts subscribe and get told when it happens. Nobody has to ask every frame.

| Event | Raised when |
|---|---|
| `Health.HealthChanged(current, max)` | Damage, heal, reset |
| `Health.Died(health)` | Health reaches 0 |
| `Experience.Changed` | XP or level changes |
| `PlayerCombatStats.StatsChanged` | The weapon changes |
| `ItemSlots.SlotChanged(index)` | A slot's item or count changes |
| `HeldItem.Changed` | The cursor item changes |

The pattern, from `HealthGlobeUI`: subscribe in `Start`, unsubscribe in `OnDestroy`.

```csharp
void Start()
{
    playerHealth = Player.Instance.Health;
    playerHealth.HealthChanged += Redraw;
    Redraw(playerHealth.CurrentHealth, playerHealth.maxHealth);
}

void OnDestroy()
{
    if (playerHealth != null)
        playerHealth.HealthChanged -= Redraw;
}
```

Always unsubscribe. If you forget, the dead object stays on the list and causes errors.

The old way was to check in `FixedUpdate`, many times a second: "did health change? did the weapon change?" That wastes work and is easy to get wrong. Now the UI redraws only when something really changed.

### Rule D: keys and pausing

- **Keys:** scripts never read the keyboard directly. They ask `GameInput`, for example `GameInput.InteractPressed` or `GameInput.AttackPressed`. `GameInput` asks `Core/KeyBinds.cs`, which holds the player's own keys, one set for each control mode (section 9, "Two control modes"). Words on the screen take key names from `GameInput` too, never written by hand. World keys do nothing while the pointer is on the HUD (mouse buttons), a menu or a talk is open, or in the frame one closed. Menus and talks also have fixed keys (F, Space, Enter, Esc, arrows, left click), so no choice of keys can lock the player out. In Mouse mode the Use key (F) and a click both use things, so whatever F uses must be an `IClickable` too. Usual prompts show only `GameInput.InteractKey`; a tip that teaches him or leads him through the story takes `GameInput.LessonKeys`, which adds "or Left click" in Mouse mode.
- **Pausing:** never set `Time.timeScale` yourself. Call `GamePause.Request(this)` when your window opens and `GamePause.Release(this)` when it closes. `GamePause` keeps a list of who wants a pause, and the game resumes only when the list is empty. With a plain `timeScale = 1`, closing the dialogue would unpause the game while the respawn screen was still open. With request/release, each window only removes its own request.

## 4. System by system

### Player (`Player/`)
| Script | Job |
|---|---|
| `Player` | Front door. Finds the other player components. |
| `PlayerMovement` | Walk, sprint, dash, facing, knockback (`ApplyKnockback`), and when he may swing. |
| `SwordAttack` | The sword swing itself, with its numbers. `PlayerMovement.sword`, called at fixed places of its frame. |
| `Experience` | XP and level. Raises `Changed`. |
| `ExpRules` | Every EXP rule: what a level needs, what a boss of each rank pays (first win F 250, E 500, D 1000, then double each rank; later wins a tenth), and how much less an enemy gives from 2 levels below the hero (a quarter less per level, never under 5%). Quests and first wins always pay in full. |
| `SwordHitbox` | On hit, damages an "Enemy" using `PlayerCombatStats.TotalDamage`. |
| `MouseWalk` | Mouse mode: walks to the click or the held pointer, and to a thing to use it. `PlayerMovement` asks `Way` instead of the walking keys. |
| `PlayerInteractor` | Picks up "Item" objects and talks to "Npc" objects. Dropped plain gear waits for F (`KeyTarget`), after NPCs, chests and altars. F, or a click on a loot name, takes the whole line (`TakeLine`). |

### Combat (`Combat/`)
| Script | Job |
|---|---|
| `Health` | Health for the player and enemies. `TakeDamage`, `Heal`, `ResetToFull`, events. Gives XP and destroys enemies on death. |
| `PlayerCombatStats` | Melee and magic damage from the equipped weapon. |

### Enemies (`Enemies/`)
| Script | Job |
|---|---|
| `Enemy` | On every enemy: points at its `EnemyData`, drops its loot when it dies. At night outside it is harder (`NightRules`: every number of the night). |
| `EnemyData` | The numbers of one kind of enemy, `Prefabs/Enemy/<name>.asset`. `Health` takes life and XP from it when it wakes. `Level`: the hero's level it is made for (slimes 4, E Rank skeletons 8). A boss's `Rank` sets its EXP. |
| `EnemyWalk` | Walks toward the player while they are in the `Aggro` zone. |
| `EnemyTouch` | Damages and knocks back the player on touch. |
| `Aggro` | Trigger zone that says whether the player is near. |
| `BossRoom` | One boss fight: sleeps until the hero comes in, closes the door, shows the life bar, keeps the camera on the room, gives the loot (rolled and saved the moment the boss dies, shown when the body bursts). If the hero is suddenly outside (died, travelled) it throws the whole fight away and puts a fresh boss there. |
| `SkeletonFight` | A skeleton: sees the hero (walls block its view), walks, winds up, strikes: sword, arrow (`SkeletonArrow`), fire under his feet, slam. A hit breaks off its attack, except the giant's. It falls into a pile of bones that fades after 5 s (`SkeletonFx`). |
| `Boss` | What `BossRoom` asks of every boss: `Setup`, `Wake`, `Marks` (lines on the life bar), `Leftover` and `End` (how he dies). **A new boss:** a script that inherits it, a prefab, and `BossBuilder.Room` with its own `beatenFlag`, an empty `foundFlag`, rewards and door pictures; copy `NecromancerBuilder`. |
| `GiantSlime` | The first boss, Old Gulper, hard on purpose: three phases (70% and 35% of his life, `BossBar` shows two lines there). Leap with a wave to dash through (it starts `waveWait`, 0.5 s, after the landing), acid volley that leaves pools, rush, swallow (drags the hero with `PlayerMovement.Pull`, then bites), geysers from phase 2, spiral from phase 3, and a flood with safe places between phases. His body is solid for the hero only while they don't overlap (`MoveTo` makes it passable), or he would push him through the thin walls; `BossRoom.KeepOnFloor` is the safety net. All numbers are on the component, those with three values are one per phase. His life and loot: `GiantSlime.asset`; the small slimes he splits into: `slime_gulper.asset`. Every pose is drawn facing right; mirrored he faces left. |
| `Necromancer` | The boss of the E Rank dungeon (card 72). Opens with a wall of about 84 skeletons over 80% of the floor (`RaiseWall`; they stand guard: `SkeletonFight.guards`, half damage), then in turn one attack (grave fire: three ovals; bone hands: a marked line, twice after half life) and one group of 3; after ten groups the holes in the wall fill again, never more than `mostStanding`. Dying to him brings the hero to Ashford, with no try again and no half-life start (`BossRoom.deathSendsHome`). He alone drops the Amethyst Ring (`BossRoom.gift`; its lines: `LootRules.RingLines`); `ItemLookup.GearOf`, what enemies drop, is weapons only. `chantBreaks` damage while he chants for three and it fails. 1,800 damage and he fades to another place and is tired. At half life one giant, once. The raised skeletons are the usual prefabs with a copy of their `EnemyData` without EXP and loot, and frail (`raisedLife`, `raisedDamage`). Built by `NecromancerBuilder`, called by `RankDungeonBuilder`. |
| `DangerZone` | One shape on the floor, drawn by `Art/VFX/DangerZone.shader` in whole game pixels: oval, pull, lane, room with safe places, wave, pool, crack. Red = it will hurt here, acid green = it hurts while you stand in it, pale blue = safe. It only draws: whoever makes it checks the hit, with the same size. Use it for every later boss. |
| `BossFx` | Flying drops, sparks, flashes of light, ghosts and one-time pictures for a boss fight. The shake is `CameraFollow.Shake(tiles, seconds)`, the short freeze `PlayerStats.Freeze(seconds)`. |
| `SlimeMoves` | Card 79: how the special slimes see, walk and look. The Spitter (`SlimeSpit`: a glob in an arc, a puddle), Dasher (`SlimeDash`: marked line, dash, dizzy), Splitter (`SlimeSplit`: two small ones on death) and Sticky (`SlimeTrail`: circles him, spots that slow him, `PlayerMovement.Slow`). One Spitter and one other in each clearing pack and each dungeon pack of five. Art and numbers: `Tools/Redesign/Slime_Types`. |
| `SlimeSplash` | `SlimeSplash.Show(place, size, count)`: drops of slime that fly out, blue, or in his colours with `SlimeSplash.Gulper`. |
| `Elite`, `Elites` | Card 80: 1 ordinary enemy in 60 is an elite: fast, explodes when it dies, or shielded (5 hits), with 2.5 times the life, 3 times the EXP and an E stone on top (D stone 5%). `Elites` has the numbers and picks them by name and place when a zone loads (`TownPortal.Loaded`, the same ones after a trip by town portal); `Elite` is the look (edge, tint, floor light, bubble) and what the twist does. Pictures and materials: `Resources/EliteLook.asset`. Try one: **Tools > OpenWorld > Test > Elite**. |

**The boss** comes back each time the dungeon is entered. The flag `Boss_OldGulper` only remembers the first win, which gives Sword Level 3 and more XP (by his rank: `ExpRules`). Everything the boss makes goes under the room's "Fight" object, so throwing that away cleans up all of it: put new attacks' objects there too. The prefab and the room are made by `Editor/BossBuilder.cs`, which `DungeonBuilder` calls; numbers changed by hand on the prefab are lost when the dungeon is built again, so change the defaults in `GiantSlime.cs` (his life and loot are in `GiantSlime.asset`, which stays).

### Inventory, hotbar, crafting, equipment (`Inventory/`)
| Script | Job |
|---|---|
| `ItemSlots` | **The data.** Items and counts, add, remove, click logic. No UI code. |
| `SlotGridView` | **The drawing.** Updates slot buttons. Each slot needs children named exactly `slot_icon` and `slot_count`. |
| `HeldItem` | The stack on the mouse cursor. Shared by all panels via `InventoryManager.Hand`. |
| `InventoryManager` | The bag, opening and closing (B), the cursor icon. |
| `HotbarManager` | The 5 hotbar slots, only for tomes, and the potion slots beside them (`PotionSlots`), their keys, drop, drinking. `AddItem` is where every pickup goes: the bag, potions to their slots first, a tome to the hotbar only if the bag is full. What a set of slots takes is the last argument of `ItemSlots`. |
| `BasicAttack` | The spot over the weapon. A tome in it is what the basic attack button does. **The one place that answers this:** `BasicAttack.ReadyTome` (null = the sword, also while the tome isn't ready). |
| `SlotDrag` | Drag and drop on every slot. Added by `SlotGridView`; a plain click still picks up and puts down. |
| `EquipmentManager` | Equipment slots. Tells `PlayerCombatStats` when the weapon changes, and `PlayerStats.SetGear` what all worn lines add up to. `Replace` swaps a worn item for crafting: stats follow at once, it never heals. |

The split: `ItemSlots` is the data, `SlotGridView` draws it, and the `*Manager` scripts are glue plus input. When data changes, `SlotChanged` fires and the view redraws that slot.

### Items (`Items/`)
`Item` (name, icon, equip slot, `heals`: life given back when drunk, 0 = not a potion; the hero can carry 5, `HotbarManager.MaxPotions`, checked by pickups and chests but not when loading a save), `ItemPickup` (an item lying in the world), `ItemLookup` (every item: the prefabs in `Resources/Items`; finds one by its name), `ManaStones` (which stone is which grade), `ItemDropper` (drops an item in front of the player), `Weapon` and `WeaponData` (weapon stats), `ItemSpin` (bobbing).

**Gear, rarity and lines** (the plan is `Loot_Proposal.md`)
- Every piece of gear is its own `Item` with a `Rarity` and `Lines`, and never stacks. Potions and stones are shared and do. The `grade` (F to S) belongs to the base item and is set on its prefab.
- **An item is never changed after it is made.** To change one (crafting), make a new one with `item.With(rarity, title, lines)` and put that in the slot. `ItemLookup.FindItem` gives the prefab's own item: never put that in a slot if it is gear.
- **Making gear:** `Gear.Roll(item, Rarity.Rare)`. `Gear.AddLines` picks kinds by `weight` in `LootRules.Lines`. Nothing else rolls. **All numbers are in `Items/LootRules.cs`**; items that exist keep what they rolled.
- **What enemies drop:** the `LootTable` in the enemy's `EnemyData`. items, mana stones and a Unique, never a sword. `Loot.Roll(table, zone)` rolls it. **After changing a number**, press "Check the chances" in Give Item: `LootSimulation` plays thousands of runs with the real tables. An ordinary enemy drops nothing `LootRules.Nothing` (20%) of the time in every zone: an empty roll gets an F stone just often enough (`Loot.FillChance`), and stone find raises that chance too. A boss (`boss: true`) never comes out empty. At night outside (`night: true`, `NightRules`): materials twice as often, better stone grades, 6% nothing.
- **Into the world:** `ItemDropper.Spawn(item, place, count)`, never `Instantiate` alone, or the lines are lost. `ItemDropper.Scatter` lets a whole roll fly out onto free floor.
- **On the ground:** every `ItemPickup` makes its own `GroundLook` (shadow, light rays), drawn in code. The names are `UI/LootNames`: names close together form one list with equal things on one line, and in both control modes a click on a name walks there (colours: `RarityLook.Plate`). Use `pickup.Home` for its place, not `transform.position`, which bobs.
- **Uniques** are made by hand like any item, with the rarity Unique: `effect` and `flavour` are the tooltip's words, the effect itself is in `WeaponData` (`burstEvery`) and `PlayerSkills.Hit`. `SaveGame.WinsWithoutTooth` counts wins for the guarantee.
- **Skill tomes:** an active skill is an item (`Item.isTome`), used with its key in the hotbar or as the basic attack. Each is a class in `Player/Tomes` with its words, cooldown and move; `SkillCaster` has the keys, the cooldowns and what the moves share (hits go through `PlayerSkills.SkillHit`, 1 = a normal swing), the pictures in `Resources/SkillFx` (`SkillShow` plays them), the shade on the hotbar in `UI/TomeCooldowns.cs`. After drawing new effect sheets: **Tools > OpenWorld > Cut Skill Effects**. Nothing drops tomes; Elda sells two (`Trade.Elda`).
- **A new kind of line:** add it at the end of `LineKind`, add a row to `LootRules.Lines`, add it to the pools (`WeaponLines`, `ArmourLines`) and to `GearBonus`, and use it in `PlayerStats` or `PlayerSkills.Hit`.
- **Elements:** a hit has one damage type, `PlayerStats.HitElement`: the weapon's `Item.Element`, else the hero's, else physical. Lines for another element do nothing (`GearBonus.Matching`) and are grey in the tooltip. Only Bertram gives a sword an element, for money (`Items/Forging.cs`, price by Rank in `LootRules.ForgeCost`; the Forge tab is in `UI/TradeWindow.cs`, shown where `Merchant.forges`); `item.With` and `Gear.Roll` keep it, so crafting must not change it. `SlotGridView` draws its sign in the sword's slot.
- **Resistance:** `Health.TakeDamage` takes the hit's element. `PlayerStats.LeftOfHit`: armour works on physical hits only, resistance (at most `LootRules.MaxResist`) on its element, "-% damage taken" on both. Enemies: `Enemy.Takes` (resists, weak to). The hero's hit can have its own element (`PlayerSkills.Hit`, `SkillHit`, `NormalHit`).
- **Armour:** how much a piece protects is `Less Damage` on its item. `Health.Defence` is where the hero's dodge and less damage taken work; both have a cap in `LootRules`. An attack that was dodged by luck is used up (`Health.Dodged`); one that i-frames ignored may try again.
- **Armour never drops:** merchants sell it. The pictures (36 x 36) are in `Art/Items/Armour`. Slots show them at 36 instead of 32, so the pixels stay whole.
- **Element icons** (20 x 20) are in `Art/UI/LiteUI/Elements`, set on `ItemTooltip.elementIcons` in the order of the `Element` enum.
- **Crafting** (`Crafting.cs`, no UI in it): `PlanFor` says what would happen, the cost, stones owned, the risk, and `why` if it can't. `Craft` takes the stones from the given slots, hands the new item to `put` (which places it where the old one was) and saves at once; its `Result` lists the lines kept, added and lost. `BreakDown` destroys the gear, so ask the player first. Costs and the risk are in `LootRules`.
- **Craft tab** (`UI/CraftScreen.cs`, the Stone Circle; plan in `Tools/Redesign/Crafting_Tab/BRIEF.md`): only shows and calls `Crafting`. Gear stays in the bag or worn slot and is swapped there; stones are counted in the bag, so closing the tab has nothing to give back. Layout: `Editor/CraftTabBuilder.cs`, **Tools > OpenWorld > Build Craft Tab** rebuilds only this page. Its art is in `Art/UI/Crafting`, 1 pixel = 1 canvas unit (LiteUI is 2). A stone unlocks by itself once `Crafting.PlanFor` knows an action for it.
- **Old saves** could hold items in a 3x3 crafting grid (`SaveData.craft`, no longer written). `SaveGame.Restore` puts them in the bag, or at the hero's feet if it is full.
- Life from gear never heals: putting it on only raises the maximum, taking it off cuts life down to the new one.
- **Item details** (`UI/ItemTooltip.cs`): holding the details key (left Alt at first, `GameInput.DetailsHeld`) shows the long version. It reads every number from the rules: `Gear.StrengthWords` for a line's range, `Crafting.Uses` for what a stone works on and costs. What a line does is `LootRules.Line.does` (a new kind of line needs one, without numbers). Something that shows an item but isn't a `SlotGridView` slot calls `SlotGridView.SetShownAt`, as the stones in the circle do. `GameInput` resets the keyboard when the window loses or regains focus: without that, Alt+Tab left Alt down. Anything that isn't gear, a stone or a potion says "No use yet": change that in `ItemTooltip.Fill` once materials have a use.
- Colours and the slot frame are in `UI/RarityLook.cs`. The tooltip's "If equipped" is `PlayerStats.CalculateWith`, so caps and skills count.
- **Trying it out:** Tools > OpenWorld > Give Item (in Play).

### UI (`UI/`)
`HealthGlobeUI` and `ExpBarUI` (HUD, event driven), `DialogueSystem` (NPC box), `RespawnManager` (death screen, respawn), `DungeonEntryScreen` (the "enter dungeon?" panel, not used now), `FloatingText.Show(place, words, colour)` (words that rise and fade), `BossBar.Instance.Show(name, health)` / `Hide()` (a boss's name and life at the bottom centre; **Tools > OpenWorld > Build Boss Bar**), `ControlsScreen` (the Keys page and the question at a new game, built in code), `PortalButton` (town portal on the HUD; the rules are in `TownPortal`).

### Quests (`Quests/`)
The list on the right, a bit above the middle of the screen (`QuestTracker.FromTop`), and the yellow arrows. A quest is data: one `QuestData` asset in `Resources/Quests`. No quest has code of its own.

- `Quests` works out from `StoryFlags` which quests are active and on which step, each time a flag is set. **Nothing about quests is saved**, so old saves are on the right step by themselves. After loading only `Quests.Loaded` is raised, so nothing counts twice.
- **Events:** `Quests.Started`, `GoalDone`, `StepDone`, `Finished`. They are raised only for what happens during play. Sounds, rewards and affinity belong there later; a quest log can read `Quests.Active`.
- **Rewards:** `exp`, `money` (bronze), `stones` + `stone` on the `QuestData`. `QuestRewards` pays on `Finished`, once (flag `QuestPaid_<id>`), and `UI/QuestBanner` shows it when he is free: `banner` = the large one with `Sound.QuestDone`, else a small notice. No quest pays affinity of its own; the quest log and banner only show what an Affinity row on the same flag gives.
- **Counting:** a step's only goal with `count` above 1: call `Quests.Count(flag)` for each one (kept as flags `flag#1`...). No quest uses it yet.
- `QuestTracker` draws the list and makes itself. It hides during conversations, windows, travelling, scenes without control, and with the HUD. Exception: while the player only strolls (`StoryScene.Stroll`) it shows without the HUD. A goal that is done just as a scene begins may still light up for 1.8 seconds.
- A quest that started during play is `Quests.IsNew` until the list has shown it: it waits until the player is free, slides in, and a `QuestGlint` (a band of light and two pixel sparkles) runs once over its title. Loading a game and a next step give no glint.
- `UI/SpotMarkers` is the only thing that draws arrows. It takes them from the active steps: one for each goal that is still open and has a target. If the target is in another zone, the arrow points at an open `Door` that leads straight there; if there is none, no arrow.
- `QuestTarget` (an id and an offset) goes on the thing or person the arrow points at. It counts only while it is switched on. In Ashford and the shop `AshfordStoryBuilder` places them, because building the town again replaces everything under it.

### Affinity and titles (`Affinity/`, `Player/Titles.cs`)
- **Affinity** works like the quests: one `AffinityData` asset per person in `Resources/Affinity`, and `Affinity.Of("Elda")` adds up the rewards whose story flag is set. Nothing else is saved, points never go down. New person or reward: only the asset.
- **The talk of the day** (`dailyFile`, `dailyPoints` in the asset): `TownMerchant` plays it before the window on the first talk of a day in the game and sets `Affinity_(id)_Day_(day)`; the talks of the file take turns, a new `== Day9` in `Talks/Elda/Elda_Daily.txt` is enough. **Better prices** (`perks`): `Merchant.Asks` and `Pays` ask `Affinity.Prices(name)`, whole bronze for each piece; `Trade.cs` keeps the usual prices.
- Reaching a step sets `Affinity_(id)_(step)`, for example `Affinity_Elda_Trusted` (400): a quest starts with it through `startsWith`.
- `StoryScene.Skippable(..., costs: Affinity.Elda)` marks a talk that counts: a heart beside "Esc Skip" and, once per saved game, a warning in `SkipBox`. Skipping one sets `Affinity_Elda_Skipped`; without it `EldaShopScene` sets `Affinity_Elda_Listened` after the night (+50). A later scene that counts for itself gives its name (`scene: "Ride"`, `"Promise"` in the armour scene): own flags `Affinity_Elda_Ride_Skipped` and `_Listened`, own row in the asset (+50, given at the end of the arrival).
- **Titles** are rows in `Titles.All`: a story flag, a name, a bonus that always works. The last one owned stands over the equipment in the bag window.
- `UI/GainBox.cs` shows both at the top of the screen, one after the other, never together with `UI/QuestBanner`, which goes first. The page in the bag window is `UI/BondsScreen.cs`; **Tools > OpenWorld > Build Bonds Tab** builds the tab.
- **Old Gulper's rewards** (`BossRoom`): the first win, also after dying to him, gives `firstExp`, `firstLoot` (with the tome Charged Slash), the title and +30 with Elda, all through the flag `Boss_OldGulper`. The Unique is never certain, except after `uniqueBy` wins without one.
- **Dying to him:** `RespawnManager` asks `BossRoom.Fight`; if he fought, he comes back just inside the room (`TryAgain`), the boss asleep, and gets back the potions he drank in that fight. `Boss_OldGulper_Half` = he was at half life once, so he starts there; it goes when he is beaten or the hero leaves the dungeon. All of this is for the story: once he has been beaten there is no half life, and any death in the dungeon takes the hero to the warp stone in Ashford (`RespawnManager.SendsHome`), which ends the visit. The words on the death screen: `BossRoom.lore`. While the guard's cap still lies there, a death in the dungeon is not a way home (`GuardCap.Keeps`).
- **After the first win** (`World/AfterBossScene.cs`, story part `Ashford_After`, placed by **Build Dungeon Story**): `BossRoom.Beaten` starts it when everything is saved; it holds the door, plays part 11 and sets `Ashford_AfterFight`, which also finishes the sub quest. A save made in between starts it again in the room. `GainBox.Hold` keeps the title and affinity popups until after the fade; `PlayerInteractor` picks nothing up while a scene runs.
- **Achievement popup:** `yield return AchievementBox.Show("Name")` (`UI/AchievementBox.cs`), for the player, not the hero. It only shows, nothing is saved.
- **The wave lesson** (`Enemies/WaveLesson.cs`), once per game. While it is due Old Gulper opens with a Volley and a Rush instead of the leap (`GiantSlime.Fight`), and changes no phase before it is learned. Over those attacks the fight goes on and the first two lines of `Ashford_10_Wave` play as subtitles (`Remember`), after what was said as the fight began; the leap waits for the second one (he stays tired). Then `SendWave` takes the player's control as the wave starts (`WaveLesson.Coming`, 2 seconds at most, nothing hurts him), `Hazards` stops everything when it is near, and only the third line is said there: "Dash through it!" and the dash work at once, the voice goes on over the dash, and `Ashford_10_Through` waits for its end. `PlayerMovement.DashThrough` brings him through. Over with the flag `Ashford_WaveLesson`; dying or loading before brings the lines again. `Sfx.Quiet` turns everything but the voice down while it is frozen.

### Hero art
**Tools > OpenWorld > Build Hero Art** (`Editor/HeroArtBuilder.cs`) takes the sheets in `Tools/Redesign/Swordsman_Game` (96x96 cells, 48 pixels per unit, `Body` without a sword and one sheet per sword) into `Art/Character/Hero`, the player's animation clips, the four weapon prefabs, the player and the title and inventory pictures. The sword is its own sprite, `HeldSword`, which shows the cell with the same number as the body's: `WeaponData.handSprites`, empty means the plain sword. A new weapon needs its sheet in the builder's lists. The old `Swordsman_lvl3_*` sheets are not used any more.

**What he wears** is decided in one place, `Player/HeroOutfits` (list: `Resources/HeroOutfits.asset`): each outfit has a story flag, and the last one whose flag is set counts. Now: socks, Elda's boots from `BootsScene.BootsOn` on, and her armour with the cape from `ArmourPromiseScene.Dressed` on (the look follows the story, not what lies in the slots). Nothing about it is saved but the flag, so loading, dying, travelling and a new game are right by themselves. Animations, prefabs and scenes only know his plain pictures; `HeroDressed`, on him and on the picture in the bag, swaps each one in LateUpdate for the same cell in his clothes. A script that sets his picture later in the frame asks `HeroOutfits.Dress(sprite)` itself, as the tea in `EldaShopScene` does. Plain on purpose, they belong to the time before the boots: `Hero_WakeUp`, `Shock_Body`, the title pictures.
- **Inside a scene:** a flag put into `StoryFlags.Early` counts already for his look and the wide portraits, and is never saved. The scene sets the real flag at its very end.
- **Wide portraits** of Elda and the town people (from the start) and of him (with the cape from the flag `wideSince` on, before it `wideBefore`, the hoodie): `TalkFaces.wide`, built by Ashford > Build Armour Promise. A face that is not drawn wide shows the nearest one (`Talks.Nearest`).
- **Another outfit:** draw over copies of the sheets in `HeroOutfitBuilder.Sheets` (same size and cells), add one line to `Outfits` there, run **Tools > OpenWorld > Build Hero Outfits**. The boots come from `Tools/Redesign/Hero_Boots/boots.py`, which also proves that only his feet changed. When `Body.png` changes, run that script and the menu again. `HeroOutfitTests` complains about a sheet of him that has no version.

**The swing** shows its full length in all four directions. To the left and right the sword points forward and the cut goes downward, and the slash sweeps down with it (`SwordSlashVfx`). Length and hit time are fields of `SwordAttack`, see "Movement and controls".

### NPCs (`Dialogue/`)
`NpcSprite` (breathes, blinks, faces a nearby player). **Tools > OpenWorld > Build Elda Art** slices Elda's and the Swordsman's PNGs and sets up the `Npc` prefab and the faces. Her sheet and faces come from `Tools/Redesign/Elda_Chibi_Sheet.png` and `Tools/Redesign/Elda_Game`.

**The words** are text files in `Dialogue/Resources/Talks`, never in code or scenes. To write or change one, read only `Tools/Dialogue_System/RULES.md` and the one file; why it is built like this: `DESIGN.md` beside it.
- **Id:** `Ashford_3_Tea` is the talk `Tea` in `Ashford/Ashford_3.txt`. Never rename one lightly: scenes, recordings and "played" flags (`Played_<id>`) use it. Check Talks names what no longer fits.
- **Code** (`Dialogue/`): `TalkParser` turns text into a `Talk`, `Talks` finds one by id and keeps a file once it was read, `DialogueSystem` plays it. A scene plays one with `yield return Say("id")`, an NPC with `NpcDialogue.talkId`, and `TalkStarter` plays the files `Start/Start_<zone>.txt` by themselves.
- **Poses that go with the words:** a mark in the text (`@mark turn`) and `Say("id", mark => ...)`. Never count lines.
- **Loading:** `Talks.Prepare("Ashford_3", ...)` in a scene's Awake reads the files and faces while the screen is dark.
- **Broken off** (skipped, died, travelled) is not played: `@once` and what stands at the end count only when a talk ends by itself.
- **Faces:** `Talks/Faces`, one file per person, written by **Refresh Talk Faces** (the face builders run it too).

In a conversation the hero's face is on the left and the other one on the right; whoever only listens is dark (`SpeakerFace`, built by **Tools > OpenWorld > Build Dialogue UI**). The hero's faces are his original ones (`Tools/Redesign/Swordsman_Game/Portraits_Original.png`), unchanged, scaled into the same window by **Tools > OpenWorld > Build Hero Faces**. The old sheet `Portraits.png` is kept. Elda's are cut to the same size in `EldaArtBuilder.FaceCut`; a face is never retouched. A 768 px painting is cut to head and shoulders (the numbers are in `SpeakerFace`); a 96x96 face is shown as it is. Without a face, or with a world sprite under 256 px tall, both frames are hidden and the text takes the whole box. Two more are one picture each, from `Tools/Redesign/Hero_Faces/final` and installed by the same menu: `scared` (strong and comic, for rare moments; `afraid` is the quiet one) and `proud`, with stars twinkling beside it while he speaks (`UI/FaceStars`, frames in `Art/Character/Portraits/Resources/Proud_Stars.png`). `Tools/Redesign/rig/faces_12.py` would bring back the old `wonder`: the new one is only in `Swordsman_Expressions.png` as approved.

**How the box behaves** (`DialogueSystem`; mockups and choices: `Tools/Redesign/Dialogue_Polish/PROGRESS.md`):
- **Thoughts:** a line that begins with "(" has no box, only his face and the words over a dark fade. Nothing to set.
- **Who is there:** the hero from the first line on if he has one in the conversation; someone else from their first line on. Pieces of one talk less than 10 s apart keep both. Forgotten when a zone loads.
- **"???"** as the speaker makes the face a dark shape. It shows in the next conversation without "???": in Ashford part 2 when he has turned around.
- **Recorded voices:** a file `Resources/Voice/<conversation>_<line from 1>` (`Ashford_3_Tea_1.mp3`) is spoken when that line shows; nothing else has to be set. That line has no blips, and its letters come at the pace of the recording. Lines without a file keep their blips. The first F shows all the text and the voice goes on; the next line or closing stops it. Lines that go on by themselves (`@auto`) wait for the voice. Plays on a place of its own in `Sfx` (`Say`, `Hush`, `Speaking`). A line put in or taken out moves the numbers of those after it: Check Talks sees it (`Tools/Voice/recorded.txt` knows what each recording says) and **Rename Moved Recordings** puts it right. `Tools/Voice/lines.py` writes `LINES.csv`: every line, its file name, and whether it is recorded. With a subtitle at the bottom of the screen instead of a conversation (`UI/Subtitle.Say(talk, line)`, for a talk with `@subtitle`, there as long as the voice): `ClearingScene.ThinksAloud` says `Clearing_AfterScreen_1` 7 seconds after the blue screen and `Clearing_AfterScreen_2` 5 seconds after that one ends (if the file is there), unless a talk or scene has begun.
- **A recorded thought** sounds like one: `Core/ThoughtSound` makes a copy of the recording with softer high notes and a short, quiet echo, just as loud. All its numbers are at the top of that file. Conversations and subtitles do it by themselves for thoughts. A single line that is too loud or too quiet gets a row in `Sfx.Louder`.
- **In the dark:** `@dark` makes the other face a dark shape and the hero's very dark, for the whole conversation; the names stay.
- **Someone without a face** gets a small bubble over the figure: `StoryScene.Say(id, onMark, who)`; an `NpcDialogue` does it by itself.
- **Movement** runs on unscaled time and never holds up a key. `QuitDialogue` lets the box fade; `CloseNow` is for death and travelling, where it must be gone at once.
- **Light:** no flat grey any more; the picture gets darker away from the hero (or from the middle between him and a speaker with a bubble).
- **Words** are as large as whole screen pixels allow (4 per dot at 1920x1080) and get smaller only if a line would not fit.
- **Pictures:** `Art/UI/Talk`, made by `Tools/Redesign/Dialogue_Polish/make_ui.py`. The frame is cut 9 dots from its edge; less smears the corners.

### The clearing (the tutorial)
The first minutes of a new game, all in `WorldMap`. The story words are locked in `Clearing_Script.md`. `ClearingScene` (`World/`) plays it; **Tools > OpenWorld > Build Clearing** (`Editor/ClearingBuilder.cs`) imports the art from `Tools/Redesign/Clearing` and `Tools/Redesign/Level_Screen` and places everything under "Clearing". Things moved by hand keep their places. Run **Tools > OpenWorld > Map > 7. Light and Filters** after it: the moonlight on the hero and the edge around the carved words come from there.

1. He wakes at night in a magic circle. It glows, goes out in six steps and leaves a faint trace.
2. Solid dark smoke closes in (`MistVfx`, shader `Art/VFX/SolidSmoke.shader`), three sword cuts clear it, and words are left carved in the ground.
3. Tips teach Move, Dash, picking up and equipping the sword in the rock, and Attack on one slime, then two more. They take him to level 2. Until the sword is in the weapon slot an unseen wall (`ClearingScene.BarTheWay`) keeps him from going down the road past the sword; it is only solid while he is above it.
4. The blue screen, then the attribute points and skill point tips.
5. The warp stone at the bottom of the map is dark until all that is done. F reads it, he types his name and warps to Ashford. From then on it is day and the stone is an ordinary altar. He arrives beside the stone; `Waypoint.spot` puts the reach of F at the stone itself (the same in Ashford), with the label over its top.

- **Flags:** each finished part is a story flag (`Clearing_Awake`, `Clearing_Slimes`, `Clearing_Done` ...), so a save made halfway goes on from there. Older saves that are past a part count it as done.
- **`Story`** (`Scripts/Story`) reads the list and answers `Story.IsDue("Ashford_Tea")`, `Story.IsDone(...)` and `Story.Night` from the flags. It sets none and saves nothing. No scene checks flags for its turn.
- **What every scene repeats** is in `StoryScene`: `Arrival` (wait until he is there), `NothingElse` (may something begin now?), `GiveControl` (the last thing of a scene).
- **`StoryScene.Running`** (`World/StoryScene.cs`, the base of every scene that plays by itself) is true meanwhile. It blocks walking, attacking, pickups, altars and the pause menu. The base also has `Say`, `Careful`, the hidden HUD and the camera moving in.
- **`StoryScene.Stroll`** above 0: the player walks him, at that speed, and can do nothing else (no sprint, dash, sword, bag, altar). The pause menu works. Ask `StoryScene.HandsOff` for "running or strolling".
- **Tips:** `UI/TipBox` draws one tip at the top of the screen and never stops the game. `TipBox.Show` every frame it is needed, `TipBox.Hide` after. Key names come from `GameInput`.
- **Blue screen:** `World/LevelScreen` is only the picture and his jump back. `UI/ScreenBox` is the blue text box, always in the exact middle of the view on whole pixels (also for the sub quest at the gate): it knows no words and can be reused (`yield return box.Play("TITLE", "line", "line")`, the caller holds the pause). It grows with its lines, and marks in a line make longer screens: `""` a gap between groups, `"#NAME"` a bright name, `"Label:\tvalue"` two columns with the label dimmer, `"*word*"` a word that stands out. `ClearingScene.BlueScreen` sets the order. It plays once (`Clearing_Screen`); a game closed in the middle plays it again.

### Ashford (`Village`)
The outside of the town. **Tools > OpenWorld > Ashford > Build Town** (`Editor/TownBuilder.cs`) builds it from the layout tables at the top of the file (tiles, y down from the top left; in Unity that is `x, 22 - y`) and the art in `Art/World/Ashford`. Running it again replaces the town, including changes made by hand.

- **Edges:** `World/ZoneLimits` holds the size of the map. The camera stops there, and a save made outside it or inside a wall starts at the arrival spot. Dropped items that now lie in a wall move to `lostThings`. Zones without `ZoneLimits` have no such edges.
- **Hero size:** elsewhere the hero is shown at 1.5 times his picture. Ashford is drawn for size 1, so `ZoneLimits.heroSize` sets that while he is there.
- **Day and evening:** `World/Town` switches light, shadows and lamps. The first visit straight from the clearing is in the evening (flag `Ashford_FirstEvening`). Once he leaves or has slept in Elda's shop (`Ashford_Day`), and in older saves, it is day.
- **The gate:** `World/GateAura` moves the light, mist, stones, motes and portal, and dims the ground. What F does there is `World/ClosedGate`: shut until `Ashford_AtTheGate`, then it leads into the dungeon and sets `Ashford_EnteredGate`. On Low graphics the glow and its moving parts are off; the dimmed ground, the turning portal and the lamps stay.
- **Townspeople:** `World/Townsperson` breathes and blinks. Ten, two of each design, are in the table `Routes` (`TownBuilder.cs`) and walk from stop to stop in straight lines and back, without pathfinding. They wait when the hero is in the way and turn back after 4 to 6 seconds, stand still while `StoryScene.Running`, and are switched off while off the screen. Sheets: 4 rows (down, left, right, up) of stand, breath, blink and six steps. After changing a way run `Tools/Redesign/Ashford_Town/routes_check.py`: it checks walls, props, people, doors, the story's lines and that the same person never comes closer than 7 tiles to himself.
- **Sprite shaders:** `GroundDim` and `PlainGlow` (`Art/VFX`) show how. In Unity 6 a SpriteRenderer's colour comes from `unity_SpriteColor`, not from the vertices.
- The east road stops at the map's edge.
- **The south** (below the canal): the map is 28 x 33.75 tiles (`TownBuilder.Bottom`; `At` still turns y with `H` = 22, so nothing in the old town moved). Cross street, the gate yard and the green, the inn and the Adventurers Guild (zones of their own), and the castle wall with the Castle Gate, which is always closed. Pieces and walls: the tables `South` and `SouthSolid`. The art is baked by `Tools/Redesign/Ashford_South/bake.py` (positions from `south.py`): it also rewrites `Ground_Town`, `Shadows_Town`, `Town_Front` and `Town_Front_Lit`, so after `Ashford_Town`'s scripts it must run again.

**The first story scene** (`World/AshfordScene.cs`, parts 1 and 2 of `Ashford_Script.md`) plays on the first evening: the player strolls into the square (`strollSpeed`), three thoughts, a memory of the square by day, Elda behind him, her name slips out of him and she acts as if she had not heard it. Then she walks ahead to her shop, waits beside the door, and the player walks there himself. **Tools > OpenWorld > Ashford > Build Story** (`Editor/AshfordStoryBuilder.cs`) places everything under "Ashford/Story"; Build Town calls it too.

- **When:** the part `Ashford_Square` of the story list. `Ashford_MetElda` is set when she has said her last word. If something goes wrong inside, it still ends and gives control back.
- **Thoughts:** the table `spots` in the builder: a place, how near his feet must come, a flag (`Ashford_SawWell`, `Ashford_SawBakery`, `Ashford_SawLamp`) and the id of the talk. Any order, each once. Closed before the first one, the scene starts at the stone again; after it, he goes on where he was with what is missing; with all three it starts at the memory.
- **Quest:** the three places are the quest "Back in Ashford" (section 4, "Quests"). Its yellow arrows point at the objects `Story/Quest_*`; the scene itself knows nothing of arrows.
- **After the third thought:** `MakeRoom()` walks him to a free place if Elda would not fit behind him (he is never moved while he can be seen), the crowd goes quiet, then `Memory()`: `Town.Show` goes 1 to 0 while `World/MemoryLight` and the people fade in, and back again. Nobody pops: `Fade` changes the alpha of pictures and shadows, `EndMemory` puts everything back, also when something went wrong. Elda is switched on, clear, in the last half of the way back. All lengths are fields of `AshfordScene` under "The memory".
- **A thought that goes by itself:** `@auto` at the top of the talk: no key, no pause, no dark edges. Everybody goes on walking under it.
- **Crooked lamp:** `World/CrookedLamp.Working` = false keeps it dark whatever the time of day. It goes out for good in part 4 (`EldaShopScene.LampIsOut`).
- **The walk to her shop:** `SheGoesAhead()` finds a way for her along the free lane under the houses (`laneY`), the people fade back in, and he may walk once she has a start of three tiles, still slowly (`Stroll`). A game loaded between `Ashford_MetElda` and the end of part 3 finds her beside the door (`waitsAt`). Until Old Gulper is beaten her door is the only one in town that opens.
- **The bread:** `Bread_Table`, eight loaves for the eight in the gate, is an ordinary prop in `TownBuilder.Props`. After part 11 `World/BreadTable` shows it empty.
- **Moving people:** `PlayerMovement.Lead(way, speed)` walks the hero, `NpcSprite.look` and `.pose` turn Elda or give her another picture. In the square she uses only `Elda_Walk.png`, standing and walking.
- **The blocked word** is written with the letter U+25A0. `DialogueSystem` plays `Sound.Static` for it instead of his voice, in any conversation. The pixel font borrows that letter from `Fonts/Pixel/Blocked Word`.
- **The crowd** (`World/CrowdNoise.cs`) is always there: silent in the courtyard, full in the square. `Silence` and `Return` are for the story. Its sound loops (`LOOPS` in `make_sounds.py`).

### Elda's shop (`EldaShop`)
A zone of its own: one room, exactly one camera view. **Tools > OpenWorld > Ashford > Build Elda Shop** (`Editor/EldaShopBuilder.cs`) builds the scene, the door in town and the story in it, from the tables at the top of the file (`Tools/Redesign/Elda_Shop/LAYOUT.md`). Running it again replaces everything in the scene.

- **Doors** (`World/Door.cs`): walk against one and you are in the other zone, at the door named in `arriveAt`. `opensWith` keeps it shut until a story flag is set; it is also shut during story scenes. The shop opens with `Ashford_MetElda`, so older saves that never play parts 1 and 2 can't go in. From inside it is locked until `Ashford_Dragged`. `HeroIsAtIt` tells a scene that he tries a door, shut or not.
- **Light** (`World/ShopRoom.cs`): four pictures of light (`Light_*.png`, made by `Tools/Redesign/Elda_Shop/light.py` from the approved room) instead of lamps, faded between day and evening by `DayClock.Dark` like the town. Going into the shop does not count as leaving Ashford, so the first evening lasts until he really leaves or the night is over. `Light_Night` and `Light_Night_1` to `3` (`night.py`) are the evening taken apart, so the lamps can go out one by one (`ShopRoom.lampsOut`); `Light_Moon` comes up with the last one; `Light_Window` is the crooked lamp behind the curtain (`ShopRoom.outside`).
- **People are 1.5 times as big in here** as in town (user's choice, 2026-12-24), so a pixel of theirs is as big as one of the furniture. One number: `EldaShopBuilder.People`. The hero gets it through `ZoneLimits.heroSize` and has his town size back when he leaves; Elda, every pose sheet, the distances in the poses and the walking speeds in `EldaShopScene` grow with it. The counter's solid back edge is lower than in `LAYOUT.md`, or he gets stuck between it and the safe.
- **The story** (`World/EldaShopScene.cs`) plays the parts `Ashford_Tea` to `Ashford_Morning` of the story list; each ends with its flag, and a game closed in between goes on from the last one. What comes when: `Tools/Story_System/INDEX.md`. `Ashford_Dragged` is an old name: she has left for the gate.

- **The tea:** pot, cups, saucer, notice and the empty table are pictures of their own, switched by the scene; `Rest()` puts all of them where the flags say. The notice hangs until `Ashford_ShopTalk`: in part 5 she takes it down, folds it and keeps it. Drawn by `Tools/Redesign/Elda_Shop/story3/props.py`.
- **Her ledger** (part 3): she writes at the counter (`WritesInHerLedger`). The close-up over it is the slot `ledgerFrames`: 16 pictures played by `StoryScene.Film` with the times in `LedgerTimes`. It is empty while `Art/World/EldaShop/Ledger_Closeup` does not exist; to put the approved picture in, copy `Tools/Redesign/Ledger_Closeup/Frames/Ledger_*.png` there and run Build Elda Shop.
- **The gate through the window** (part 5): `StoryScene.Glimpse` shows a picture over the whole screen, softly in and out. The picture is `Art/World/EldaShop/Gate_View.png`, the corner of the real square on the first evening, taken in the game. Take it again if the square changes there.
- **Skipping a part:** `yield return Skippable(Part(), "Ashford_3_Skip")` instead of `Careful(Part())`. Esc freezes the part and asks (`UI/SkipBox`), with the words of that talk (`@summary`). Skipped = the screen is black and `Skipped` is true: put everything where the part would have left it, then fade in. Inside such a part use `Beside(...)`, not `StartCoroutine`. Skippable now: parts 3, 4, 5, 6 and the talk at the gate (`black: false`, only the words are cut).
- **Silences:** `StoryScene.Silence`. A key can't skip one, at the most it makes it half as long.
- **Part 8** follows straight after the morning. In the shop (`TakeTheSword`): the sword, she walks out, `Ashford_Dragged` is set and the door stays open. In the square (`World/GateScene.cs`) she waits at the gate; when his feet come within `near` of hers, from any side, a moment of black puts the people aside and the guards in a row, they talk, and the blue screen gives him a sub quest. Afterwards Elda stands at the gate and her shop is empty, until part 11 is over (`Ashford_After`): then she is gone from the gate and stands behind her counter for good, with the story's blanket, cups and pot cleared away (`EldaShopScene.Rest`, `Back`). There she can be used (`World/TownMerchant.cs`: F or a click from in front of or beside her); the trade window is to come in `OpenTradeWindow`, which is empty.
  - Who stands aside where is the table `Aside` in `AshfordStoryBuilder.cs` (a stop of everybody's own way in `TownBuilder.Routes`, same order): `Townsperson.StandAt`.
  - The quest screen is only shown (`GateScene.questLines`). No reward, affinity does not exist, and the time limit is story only: no timer. The quest in the list is the asset `Ashford_OldGulper`; keep its title the same as on the screen.
  - `World/ClosedGate.cs` shows "Enter Gate" from then on, and F travels to `DGrade`. Inside, `World/DungeonStory.cs` goes on.
- **Elda's poses:** sheets in `Art/Npc/Elda`, cells and times in `Tools/Redesign/Elda_Actions/PROGRESS.md`. With a hand on the counter her arm is a picture of its own above it. In the night she sits in the right chair (`Elda_Sit.png`, only ever a dark shape). `Elda_Walk_Sword.png` is her walk with the sword of `Elda_Sword.png` laid over it. Not used since the calm version, but kept: `Pair_Collar`, `Pair_Drag`, `Elda_Door`, most of `Elda_Slam`. Her smile (`Elda_Smile.png`, `Elda_Actions/smile.py`) is a few changed pixels in the same cells. Lying down he is the sheet of the clearing (`Hero_WakeUp.png`), with `Blanket.png` and `Blanket_Heap.png` over it.
- **Faces:** 12 each, `Elda_Expressions.png` and `Swordsman_Expressions.png`, cut by `Tools/Redesign/rig/faces_12.py` and sliced by **Build Story Faces**. Which line gets which is in `AshfordStoryBuilder`. His neutral face is the old "serious" (`Swordsman_Faces.png`), not the new "tired": the user prefers its eyes.
- **A line without a speaker** has no name and no voice: the narrator, or something written.
- **Trying a part again:** **Tools > OpenWorld > Story > Start From...**, a button for every part of the story, with a save of its own (`Library/StoryTestGame`); then Load game in the title. The real saves are not touched.
- **Words:** the talks `Ashford_3` to `Ashford_8`, one talk per beat.
- Rooms like this one have a file in `Resources/Places` with `Is Room` on: only its name and floor count, it is not on the world map.
- **Trading** (once he wears the boots, `Trade.IsOpen`; see "Nine Days Late"): `TownMerchant` on Elda or Bertram opens `UI/TradeWindow.cs` for its `Merchant`: the wares (tab Buy) or the offer (tab Sell) left, his real bag right, the chosen thing and the total in the middle; he sells only from the bag. Things clicked in the bag go into the offer (`Items/Offer.cs`, only a list of bag places and counts: nothing leaves the bag before Sell); Add all leaves Magic and Rare gear; Ctrl + click sells a stack at once, never a Rare. The tooltip says what the merchant pays (`TradeWindow.SaysOfPrice`). A new tab: `TradeWindow.Tab` and a row in `TradeWindowBuilder.Tabs`. Who sells what is in `Items/Trade.cs`: `Trade.Elda` and `Trade.Bertram`, a new ware or price is one row there (pays 0 = not bought, asks 0 = not sold); what Bertram pays goes by grade and rarity (`PaysForGear`). One more merchant: an entry in `Trade.All`, his face in `TradeWindowBuilder`, a `TownMerchant` on him. Before an offer with a Rare piece is sold the window asks once. Its talk (`talkId`) is said once before the first trade (flag `greeted`); empty = the window opens directly. Money is `Items/Money.cs`: ONE number, the total in bronze (100 bronze = 1 silver, 100 silver = 1 gold), so change is given by itself; only from selling, saved in `SaveData.gold`, set back to 0 on the way to the title. `Money.Coins(total)` is the only way it is shown, in any TMP text: number and coin picture, largest first; `MoneyLabel` shows what he has. The pictures are `Art/UI/LiteUI/Coins.png` (made in `Tools/Redesign/Coins`). Built by **Tools > OpenWorld > Build Trade Window** (also part of Build Inventory UI). Tests: `TradeTests`.

### Nine Days Late (main quest, right after Old Gulper)
Words: `Nine_Days_Late_Script.md` (locked). Story file `NineDays.txt`, talks `NineDays_1` to `3`, quest asset `NineDaysLate`. **Tools > OpenWorld > Ashford > Build Nine Days Late** (`Editor/NineDaysBuilder.cs`) places all of it in three scenes and replaces only that; the big builders call it too. Nothing in it can be skipped.
1. **The cap** (`World/GuardCap.cs`, in the boss room): there once `Ashford_AfterFight` is set, at `BossRoom.Fell`, a spot clear of the loot that is saved with the game (`SaveData.bossFell`). If he left without it the boss is back, and it lies in the doorway, where picking it up does not wake him. It is no item, only the flag `NineDays_HasCap`. **While it lies there nothing leads out of the dungeon** (`GuardCap.Keeps`, the one rule; `ShutsDoor` for the door): the boss room's door shuts once he is past the doorway of the dead boss's room and opens when he has the cap; the altar and the town portal say "Search the boss room first"; dying does not send him to Ashford (`SendsHome`) but to the dungeon's altar. From outside the room the door never shuts, so he can always get in. A new way out of the dungeon must ask `Keeps` too.
2. **The guard** (`World/CapGuardScene.cs`, the left one at the gate): begins when he comes near. `NineDays_GaveCap`. `GuardIdle.Instead` turns a guard.
3. **The boots** (`World/BootsScene.cs`, in Elda's shop): begins at the counter. **`BootsScene.BootsOn` (`NineDays_BootsOn`)** is set while the screen is black: from then on he wears them (whoever draws him asks this flag) and `Trade.IsOpen` is true, for Elda and Bertram. `NineDays_Done` ends the quest, `UI/QuestBanner` says it. Closed between the two flags, it goes on with "They fit."

### Bertram's armour shop (`ArmourShop`)
A zone of its own like Elda's, one camera view. **Tools > OpenWorld > Ashford > Build Armour Shop** (`Editor/ArmourShopBuilder.cs`) builds the scene and the doors in town from the numbers in `Tools/Redesign/Armour_Shop/BRIEF.md`; running it again replaces everything in the scene.
- **Door:** in the square, `TownBuilder.ShopDoor`, shut until `Trade.OpensWith` (he wears Elda's boots), the same moment Elda begins to trade.
- **Light** (`World/ArmourShop.cs`): real lights, not pictures of light: one for the whole room, two lamps, three soft fills and a patch of sun, each with a colour by day and in the evening. The numbers were fitted to the approved pictures. `TownRoom` is what it shares with Elda's `ShopRoom`: the door pictures and how dark it is.
- **His greeting** is the talk `Bertram_1_Hello`, said once (flag `Bertram_Greeted`). He has one face, `calm`, the same picture as in the trade window.

### The inn and "A Place to Stay" (`Inn`, `InnUpstairs`)
Two zones, one camera view each, built like Bertram's shop by **Tools > OpenWorld > Ashford > Build Inn** (`Editor/InnBuilder.cs`, numbers from `Tools/Redesign/Inn/BRIEF.md`; it copies the art from `final/`, builds both scenes and the door in town, and replaces everything in them). Words: `A_Place_to_Stay_Draft.md`, talks `PlaceToStay_1`, story file `PlaceToStay.txt`, quest asset `APlaceToStay`. The rules and flags are in `World/InnStay.cs`.
- **The evening:** the first time the town loads after `NineDays_Done`, `Town` sets `PlaceToStay_Out`: the quest is up, the inn's door opens for good and the story holds the night until he has slept.
- **Money:** no bronze is held back for the room, the shops take all of it (card 76). With less than 5, a tip at the counter sends him to sell something; he can leave, earn it and come back.
- **Counter** (`World/InnCounterScene.cs`): the talk begins by itself; then "Pay 5 bronze" with F or a click. The stairs up (a `quiet` `Door`) open with `PlaceToStay_Paid`.
- **Bed** (`World/InnBedScene.cs`): "Sleep". He is a picture in the bed (the real hero hidden beside it), black, `DayClock.Sleep()`, `PlaceToStay_Slept`. After that night the bed is his, free and at any hour ("Sleep until morning"). **Card 50 begins here: `after: PlaceToStay_Bed`.** Later the inn is just open; the innkeeper says nothing.

### Rank Unconfirmed and the gate place (`AshfordGate`)
Built by **Tools > OpenWorld > Ashford > Build Rank Unconfirmed** (`Editor/RankBuilder.cs`, numbers from `Tools/Redesign/Rank_Unconfirmed/BRIEF.md`; Build Town and Build Elda Shop call its two halves). Words: `Rank_Unconfirmed_Draft.md`, talks `RankUnconfirmed_1` and `_2`, story file `RankUnconfirmed.txt`, quest asset `RankUnconfirmed` (made by the builder). Flags and who stands where: `World/RankStory.cs`.
- **Notice** (`World/RankNoticeScene.cs`, Elda's shop): large on the screen, then the talk with "Accept". **Yard** (`World/RankMeetScene.cs`): the three before the Castle Gate; the old guard of the square is Bram and is gone from the square from then on.
- **Gate place** (`World/RankGatePlace.cs`): the gate is `TownBuilder.Aura`, as in Ashford. It is a room, so it is not on the map and safe like town. Back by the road; afterwards walking down against the Castle Gate leads there again. Elda is back in her shop after the first return.
- **Ride** (zone `AshfordRide`, `World/RankRideScene.cs`): the four trot on the spot, road and trees roll past and come back at the right end; the real hero is hidden. Horse and rider only move together, and 6 pixels of road go with one picture of the trot, or the hooves slide. Then the **arrival** in `RankGatePlace`: he gets down, the roles, Bram and Tilly go into the gate, Elda waits at its edge. Words: `Ride_To_The_Gate_Script.md`, talks `RankUnconfirmed_3` and `_4`; `Bare` or `Vest` by `RankStory.WearsArmour` (a body armour is worn). Art: `Tools/Redesign/Ride/ART.md`. Menu for only these two zones: Build Ride To The Gate.
- The next part begins `after: RankUnconfirmed_Arrive` and sets `RankUnconfirmed_Entered`, the quest's last step.
- **Room:** `World/InnRoom.cs` (lamps by day and evening, night window, candle), `World/InnRoomDoor.cs` (his door opens as he comes). The bed's creak has no sound yet.

### The Guild hall (`GuildHall`)
The inside of the Adventurers Guild (card 103), a zone like the inn. **Tools > OpenWorld > Ashford > Build Guild Hall** (`Editor/GuildHallBuilder.cs`) copies the art from `Tools/Redesign/Guild_Hall/final` and builds the scene, the faces, the quest and the door in town, which opens with `RankStory.Earned`. `GuildHallScene` is the registration (`Guild_Registration_Script.md`, story part `Guild_Register`); at its end it sets `GuildGates.Registered`, and from then on `GuildClerk` opens the Guild's map at her window. The board on the wall is only a picture until card 81. The two adventurers at the table talk in bubbles (`UI/SpeechBubble.cs`, card 107): `yield return bubble.Say(Talks.Pick(id), line => figure)` in a scene plays a talk he only overhears, without the box. The crystal close-up and the stamp are in `GuildHallScene`, their art in `Tools/Redesign/Guild_Scene/art.py`. The whole hall is in view: `ZoneLimits.view` gives a zone another number of art pixels on the screen than the usual 480x270.

### The Guild's gates and map (`Guild/`)
The Guild's map (card 105), a second map beside the altars': `GuildMapScreen.Instance.Show()` at a clerk's desk, once the flag `GuildGates.Registered` is set. `GuildGates` keeps the open gates, his points and the gate he is in (`SaveData.guild`); all numbers, places and dungeons are in `GuildRules`. Enter plays `AshfordRide` alone, then `AshfordGate` stands in for every place: `ClosedGate` asks `GuildGates.LeadsTo`, `GuildGateLook.Dress` gives the gate its rank's colour or takes it away. In the dungeon `GuildGates` changes life and damage by the true rank and gives chests and placed items a name per gate. `BossRoom` reports the win; the map pays it the next time it opens.
- **A new dungeon:** add a line at the end of `GuildRules.Layouts`. Its scene needs a `BossRoom`, a `ClosedGate` as the way out and a `SpawnPoint`.
- **A new place:** add a line at the end of `GuildRules.Spots`, then look at it with `python Tools/Redesign/World_Map/export.py spots`.

### Map look and draw order
- **Draw order** is y + z of a thing's root, so what stands lower on the screen is in front. A root that isn't at the feet carries the difference as z: `SortAtFeet` on characters, `Editor/MapSorting.cs` for trees and props. Pebbles lie flat under everybody.
- **Solid stones:** stones from about knee height up have a base about 70% as deep as they look. Pebbles are walkable.
- **Time and date** (`World/DayClock.cs`, `World/GameDate.cs`): a whole day is 30 real minutes, light from about 5:30 to 20:30. The calendar has the real months, always 365 days; January 1 of year 1 is a Monday. A new game begins on January 4 at 21:00. The clock stands still in menus, talks, story scenes and while travelling, and while a part of the story with `time: night` is due (`Story.Night`); if it was still day then, it first goes to 21:00. `DayClock.Sleep()` goes to the next 6:00 (Elda's shop, his bed at the inn). Saved as `SaveData.day` and `minute`. On the screen: `UI/DateBox.cs`, made by `MinimapUI`.
- **What waits for a date** (later also the choices of the heroes): ask `DayClock.Today`, `Hour`, `Minute`, or hear `DayClock.DayStarted`: each day comes exactly once, also when he sleeps past midnight, and not when a game is loaded. In story parts `when: date >= Jan 29`, in talks `@when date >= Jan 29`. What a hero chose is a flag in `StoryFlags`, like everything else.
- **Night light:** `DayClock.Dark` goes from 0 (day) to 1 (night); `Town` and `ClearingScene` pass it to the sky, `DayNightLook` (filters, moving things) and `NightFade` (lamps, lit windows, moonlight).
- **Shadows** fall to the lower right and darken what is under them, so they work by day and at night (`Editor/MapShadows.cs`; rules in `Tools/Redesign/Shading_Guide.md`).
- **Water** is one moving tile that draws its own banks (`World/EdgeTile`, `Editor/MapWater.cs`).
- **Rebuilding:** Tools > OpenWorld > Map: 1. Fix Layers, 2. Add Shadows, 3. Fix Water, 4. Dress Ground. The forest is solid by whole squares and a tree only at its trunk (`MapShadows.TrunkOnly`): Dress Ground ends with `ForestPainter.OpenGaps`, which opens the reachable squares with nothing drawn over them and makes the trunks there solid. After Build Route run 3, 2, 4, then Bake Minimap. Build Clearing does its own sorting and shadows. The pictures come from `Tools/Redesign/Map_Pass/make_map_art.py`.

### World (`World/`)
`Waypoint`: an altar; F or a click opens the world map. Its `destinationScene` and `arriveAt` say where its own path leads: that place is chosen first on the map (F, F travels there), and standing on the altar unlocks it. That is how the hero first reaches a new zone.

**The world map** (`UI/WorldMapScreen`, `UI/WorldMapPlace`) draws the files in `Resources/Places`; change `At` there to move a place. A place is found once the hero was in the zone or stood on an altar that leads there, saved as the flag `Place_<scene>`; until then it shows as "???". Places whose scene isn't in the build's scene list are not shown. A trip arrives at the altar's own `arriveAt` if it leads there, otherwise at the place's `altar`. An altar the map can't show a way for travels directly, as before. **Tools > OpenWorld > Build World Map** rebuilds the screen; the art is in `Art/UI/WorldMap`.
**Mana stones** (F to S) and **crafting materials** (Slime Gel, Slime Core, Healing Moss, Swallowed Iron) are prefabs in `Resources/Items`; their pictures are in `Art/Items/ManaStones` and `Art/Items/Materials`. An `Item` can have `iconFrames` (its icon moves in the slots, `IconFrames`) and a `displayName` (what the player reads; `itemName` is what saves store). `SpriteLoop` plays frames in the world. F, E and D drop so far.

`Chest`: F opens it, gives its item once and stays open (flag `Chest_<onceId>`). With a full bag it stays closed and says so. To place one, drag in `Prefabs/Chest`, give it a unique `onceId` and an item prefab.
`DungeonPortal`: the older dungeon panel, not used now; altars do this.

**The town portal** (`World/TownPortal`, on the object of `Zones`; picture `TownPortalView`): T, stand still 1.5 s, F to the square of Ashford, F there back to exactly where he stood. Works from the end of `Ashford_Gate`. `Refusal()` holds the places where it says no.
- **Same visit:** a trip through it does not refill the place he left. `TownPortal.Loaded` notes every enemy and loose item by name and starting place as a zone loads, before anything moves, and takes out the ones that were gone. So give enemies on the same spot different names (a warning in the Console says so). It also keeps the dungeon's fog. Any other way out of town ends the visit, and the place is fresh again.
- **A visit, in every area:** leaving ends it. Loot on the ground is gone, also what he put down (`Zones.VisitGoesOn`, `ForgetEndedVisits`), and enemies are back, except the two tutorial slime groups of the clearing (`EnemyGroup`). Opened chests stay opened. It goes on only through his own portal, between the square and the rooms, and over saving and loading. One thing is never lost: with no weapon at all, his Rusty Sword stays where he left it.
- **A flag that lasts one visit** (Old Gulper beaten, his half life): end it with `TownPortal.EndOfVisit(flag)`, not `StoryFlags.Clear`.
- **Something that decides on arrival** who is there can ask `TownPortal.CameBack` (`FarmPacks` does).
- **Saved** as `SaveData.portal`, only while he is in town with a way back. Rooms (`Is Room`) belong to the town.
- **The big tip after Old Gulper** (`TownPortal.HomeTip`): from the purple cap until he has opened a portal once or left the dungeon (flag `Tip_PortalHome`), a big tip over his head (`TipBox.ShowNear`), a glow on `PortalButton` and the key in the quest line (`QuestTracker.StepText`). Not for someone who has opened a portal before.
- **Pictures:** `Tools/Town_Portal/portal.py`. A doorway, never an oval with a swirl: those are dungeon gates.

**The E Rank dungeon (`ERankGate`)** is built by **Tools > OpenWorld > World Kit > 11. Build E Rank Dungeon** (`Editor/RankDungeonBuilder.cs`). Its floor plan is `Tools/Redesign/Dungeon2/plan.py`, which checks itself and writes `areas.txt` for the builder. Reached only through its gate, so its place has `Off Map` on. Its 231 skeletons (warrior, archer, mage, giant) come from `Editor/SkeletonBuilder.cs`: prefabs from the sheets, packs in every room but the entrance, the safe room and the boss room. How they fight is one script, `SkeletonFight`, without an Animator; numbers in `Prefabs/Enemy/skeleton_*.asset`, times and reach in SkeletonBuilder. No boss yet.

**The first dungeon (`DGrade`)** is built by **Tools > OpenWorld > World Kit > 10. Build First Dungeon** (`Editor/DungeonBuilder.cs`) from its floor plan: floor, walls, collision, torches, slimes, chest, potions and the boss. Each placed potion has a `onceId`: picked up once, it is gone for good in that save. Running it again replaces everything in the scene, including changes made by hand. The boss room at the top has no pillars on purpose: the boss rushes from wall to wall.
- **Layout:** three winding rows up to the boss room. `Tools/Redesign/Dungeon_Large/plan.py` draws and checks it and writes `areas.txt` for the builder; `Editor/DungeonPlan.cs` reads it and places torches and props, for both dungeons.
- **No bars** any more (user, 2026-12-31): 256 slimes give enough EXP, nobody has to be killed to go on.
- **Slimes far away are switched off** (`World/FarAsleep.cs`), or 256 of them halve the frame rate.
- **A new visit is fresh** (it is a place to grind), like every area: mobs, bars and the boss come back, and items left on the floor are gone. Opened chests stay opened. A town portal trip, or saving and loading inside, is the same visit.
- **Fog of war:** `DungeonMap` holds the rooms and ways as data and what he has explored; the minimap shows only that, markers included. Only a zone with a `DungeonMap` has fog. It is kept after dying and forgotten on leaving. It also tells what is floor, so games and drops saved in an older layout land at the spawn, not in a wall.
- **Light and blending:** `DungeonLook` (scene component, made by the builder) gives floor and figures the same light, warm pools at the torches, dark wall feet and corners, a shadow under everything that stands, and an edge of light towards the nearest lamp (`Art/VFX/InTheDark.shader`, which also keeps eyes and shine bright). `strength` goes from 0 (soft) to 1 (strong, chosen). It follows from the `DungeonMap` and the torch list, so it fits any layout. Low graphics turns off the slimes' glow, the flicker and the dust. New lit sprites on an enemy get it by themselves; attack warnings must use an unlit material.
- **Art:** our own, in `Art/World/Dungeon`; the builder cuts the pictures itself (`Picture`, `Pictures`) and makes the tiles in `Tiles/WorldKit/DungeonStone`. Which cell of `dungeon_tiles.png` goes where: `Tools/Redesign/Dungeon/art/INSTALL.md`. Torches and fire bowls move with `SpriteLoop`, each from a random picture. A new solid prop is one `Stand(...)` line in `BuildProps`; it gets the dungeon light by itself, and `FootShadow` makes its shadow from the shape of its own base (`Shadows/`).
- **Boss door:** one wooden door with an open and a shut picture. `BossRoom` shows it shut during the fight and open otherwise; its blocker stands at the upper end of the doorway, a little behind the picture. `BossRoom` also sets `Ashford_BossRoomDoor` when he comes near it (quest step "Find the boss room"). While parts 9 and 10 are due, `DungeonStory` holds it shut (`HoldDoor`) from the moment the zone loads, and after the talk `OpenDoor` opens it in four pictures with a creak (`Sound.BossDoor`). Afterwards, after a death too, it stands open as usual. A game loaded nearer to the boss room than to the gate finds Elda at the door at once. The pictures between come from `Tools/Redesign/Boss_Room/door/build.py`. **After building the whole dungeon run Ashford/Build Dungeon Story too**, or the story has lost its boss room.
- **Parts 9 and 10:** `World/DungeonStory` (menu Ashford/Build Dungeon Story, its own root object, so building the dungeon again keeps it). Subtitles inside the gate, the talk near the boss door, `Prologue.Play("Videos/BossRoom")`, then `BossRoom` starts the fight; it waits while a story scene runs. A subtitle has the name in front, in the colour of `People.txt`; without a recording the line stays 1.5 s plus 0.05 s a letter.

The way into the dungeon is **Ashford's gate**, after part 8 of the story (`World/ClosedGate.cs`). Its old altar is gone from the road; Inside stands the same magic gate instead of a stone (a second `ClosedGate`): it leads out before Ashford's gate and is locked while the purple cap lies in the boss room. The world map still arrives at `Waypoint_ToRoad`, a spot without an altar. Until Old Gulper is beaten (`Boss_OldGulper`) there is no warp out of Ashford: its stone refuses, and a town portal only returns into the dungeon. A save that had found the dungeon can still pick it on the world map. Scene, code and travel data stay. To test it, open `Scenes/DungeonScene/DGrade`, tick **Play From Open Scene** and press Play.

## 5. Rename/move safety

- **Move or rename assets only inside Unity's Project window.** Unity then moves the `.meta` file, which holds the GUID. Every drag-and-drop link uses that GUID. Moving files in Explorer breaks the links.
- **Renaming a script:** the class name must match the file name.
- **Renaming a serialized field:** add `[FormerlySerializedAs("oldName")]` so saved values survive. Examples: `Health.maxHealth` was `health`. `EquipmentManager.combatStats` was `globalDamageCalculator`.
- **Button OnClick methods are wired by name** in the UI scene. Keep these names:
  - `InventoryManager.CloseInventory`
  - `DialogueSystem.QuitDialogue`
  - `RespawnManager.Respawn`
- **Animation events** call `PlayerMovement.enableHitbox` and `disableHitbox`. Keep these names too.

## 6. Recipes

An item, an enemy, a skill, a tome: see "How to add" at the top.

### Add a quest
1. In `Resources/Quests`: right click > Create > OpenWorld > Quest. Give it an `id` (never change it later), a title, Main or Sub, and an order.
2. `startsWith`: the story flags that must all be set. `endsWith`: flags that take it off the list when the story has moved on (may be empty).
3. Steps, one after the other: a short text and its goals. A goal is a story flag; several give a counter (1/3).
   The flags come from what the game already sets: a conversation line, a chest, an enemy group, a boss, a story scene.
4. An arrow? Put a `QuestTarget` with an id on the object in the scene, and write the same id and the scene's name in the goal. In a zone made by a builder, add it in the builder too.
5. **Tools > OpenWorld > Quests > Check Quests** reports flags nobody sets, missing or double targets, and double ids.

**Build Quests** in the same menu makes the first three quests if they are missing ("Back in Ashford", "The Shopkeeper", "The One That Swallows"). It never changes one that exists.

### Add a new UI window that pauses
1. Make the panel and a script that shows and hides it.
2. On open, call `GamePause.Request(this)`. On close, call `GamePause.Release(this)`.
3. Read keys through `GameInput`. Add a new binding there if you need one.

### Add a new zone
1. Make a scene with a `World` grid (copy DGrade and rename it is easiest), a `Global Light 2D` and an object tagged `RespawnPoint`. To stop the camera at the map's edge, add a `ZoneLimits`.
2. Add it to the build's scene list (File > Build Profiles).
3. Place a `Waypoint` in each of the two scenes. On each, set `destinationScene` to the other scene and `arriveAt` to the name of the waypoint there.
4. Copy a file in `Resources/Places` and name it like the scene. The picture is 76x58; `Altar` is the waypoint to arrive on. The map, the save slots, the step sounds and the loot all read it.
5. The minimap is baked when you save the scene (or with **Tools > OpenWorld > Bake Minimap**). A zone without a `ForestArea` tilemap counts as indoors: `Ground` tiles are floor, tilemaps whose name starts with `Wall` are stone. Ashford has no tilemaps; Build Town makes its minimap.

## 7. Phase 2: next steps (need the Unity editor)

- Optional: ScriptableObject **event channels** if cross-scene links grow.
- Review and delete leftovers in the editor:
  - The empty `Player_Data` script (still on an object in Bootstrap)

## 8. Behaviour changes to know about

- Respawn now restores health to the player's max (200 in the scene) instead of 500.
- Leftover XP now carries over when you level up.
- Closing the inventory puts the cursor item back into the bag (full: a tome to the hotbar, potions to their slots).
- Dragging an item out of the bag window, or clicking outside with it on the mouse, drops the whole stack at the hero's feet (`DropOutside`, `SlotDrag`). Until he has walked away from it, only F takes it back (`ItemPickup.PutDown`).
- Pressing G on an item with no prefab in `Resources/Items` no longer deletes it.
- G is refused when a wall is in the way: the item could never be picked up again.
- Closing the bag with everything full puts the cursor item at the hero's feet.
- Dungeon, dialogue and respawn pauses no longer cancel each other.

## 9. Movement and controls (feature/movement)

### Two control modes

- `GameSettings.MouseMode`, chosen in the settings and asked at every new game. It and the keys are in PlayerPrefs (`MouseMode`, `Keys_Wasd`, `Keys_Mouse`): they belong to the computer, not to a save. Esc is fixed.
- **WASD:** W A S D walk, F uses things, left click attacks, 1-5 hotbar, Q drinks (potion slots, then bag), T portal, Space dashes where he walks.
- **Mouse:** left click only walks, or goes to a thing and uses it; it never attacks. F uses what he stands at. Right click attacks toward the mouse, Q W E R T hotbar, 1 and 2 potion slots, V portal, Space dashes toward the mouse.
- Items on the hotbar, potion slots and basic spot are the same in both modes and are saved (`SaveData.potions`, `basic`).
- **Ways round walls:** `Core/PathFinder.cs` asks the physics whether his body fits, so there is nothing to bake for a new zone. Half-tile spots first, a quarter apart if that finds no way. Where there is no way he goes as near as he can. `MouseWalk` forgets the walk in a story scene, talk, pause, death, zone change and the wave lesson.
- **HUD:** `Editor/ControlsHudBuilder.cs`, **Tools > OpenWorld > Build Controls HUD**: potion bar in the bottom left corner, hotbar in the bottom right one with the portal button left of it, at 2/3 of the size of the slots in the bag. Nothing at the bottom centre may take clicks: in Mouse mode he walks by clicking there.

### Movement

- **Facing:** the longer way counts, in both modes and when a story scene leads him (`UpdateFacingFromMovement`). Near 45 degrees, so also on two keys, he keeps facing as he does.
- **Hits and skills:** from pressing a tome until its move is over (`PlayerMovement.InSkill`) a hit takes life but does not push him or stop the skill; a dash, death, a story scene and another zone do. A plain sword swing is ended by a push. A tome pressed while he is pushed, swinging or dashing starts right after it.

- WASD move (8 directions, quick acceleration/deceleration), Space dash (i-frames at its start), Space held on: sprint until he lets go, swings, uses a skill or is hit (user, 2026-12-27), left click swing.
- **The numbers are the set "Medium"** (user's choice, 2026-12-24; research and reasons: `Tools/GameFeel/PROPOSAL.md`): walk 3.8 and sprint 5 tiles a second, 2.5 swings a second, dash 2 tiles every 0.8 s. **Tools > OpenWorld > Feel > Now / Soft / Medium / Strong** (`Editor/FeelMenu.cs`) changes the running hero in Play to compare; "Now" is the game before that day. It lasts until Play stops or the title screen. The game starts with what is on the Player in Bootstrap; to make another set the real one, change it there, in the defaults of `PlayerMovement` and `SwordAttack` and the text of Cutting Dash in `SkillTreeSwordsman`.
- **A swing has three parts**, fields of `SwordAttack` ("Sword" on the PlayerMovement component): wind-up (`swingWindUp`: nothing can be hit yet), the cut (`swingHit`: hitbox, slash, sound and the step forward `swingStep`), follow-through (`swingFollowThrough`), then `swingRecovery`. Attack speed shortens all of them. The code shows the 8 pictures of the `Sword_Swing_*` clips by these times (`Show`, which picture belongs to which part: `SidePictures`...); the times and events in the clips are not used any more. A dash cancels a swing at any time, also in the wind-up: then nothing is hit.
- The step forward stops 0.3 tiles before an enemy (touching a slime hurts) and at walls.
- **Slow swings hit harder:** every swing deals `swingPower` (x2.4) times the damage, so damage a second stayed as it was. It is in `PlayerStats.Sheet.damage`, so the stats page and tooltips show it. Cutting Dash (`cuttingDashDamage`, 200%), Riposte and the weapons' own numbers don't have it.
- **Hit freeze:** the game stands still for `hitFreeze` when a swing lands, `critFreeze` on a crit, once a swing, divided by attack speed (`PlayerStats.HitFreeze`).
- The legs go by his real speed (`legLoop`, `legsFollowSpeed`), also when a story scene leads him.
- All speeds and distances are tiles, the same at every hero size (1 in Ashford, 1.5 elsewhere); only the sword's reach, a child of the hero, grows with him.
- The swing aims at the mouse when `SwordAttack.aimWithMouse` is on, locks facing for the swing, and slows movement (`swingMoveMultiplier`).
- All tuning numbers are on the PlayerMovement component in the Inspector. `Health.MakeInvulnerable(seconds)` provides i-frames; `TakeDamage` returns false for a dodged hit.
- Tools > OpenWorld > Add Pixel Perfect Camera sets up the main camera for 32 pixels-per-unit art.
- Slash effect: `SwordSlashVfx` (plain C# helper of `SwordAttack`) draws a pixel-art slash in code each frame: a blade-led crescent that sweeps across the exact aim angle and alternates direction every swing. Its colour comes from the equipped weapon's `WeaponData.slashColor` (sword lvl1 grey, lvl2 green, lvl3 pink-red), falling back to `SwordAttack.slashColor`. Shape numbers are at the top of SwordSlashVfx.cs.
- Hit effect: `HitFeedback` (Combat) listens to `Health.Damaged` and makes anything flash red and hop a little away from the attacker. To give a new enemy hit feedback, add the component and drag that enemy's movement/attack scripts into "Pause While Hit". Attackers pass their position to `Health.TakeDamage(amount, hitFrom)` so the hop goes the right way.
- Screen edges: `HurtEdges` (UI, added by `Player.Awake`) draws a soft red edge at a hit (with `CameraFollow.Nudge`) and a dark breathing one under 30% life (off at 35%). Hidden while dying, travelling, in a talk, a story scene or the prologue.
- Dash effect: `AfterimageTrail` (Combat) leaves fading copies of the sprite behind while playing. PlayerMovement adds it automatically and calls `Play(dashDuration)` on dash. Reusable on any sprite (e.g. an enemy lunge). Colour and spacing are set on the component.
- Death effect: `DeathEffect` (Combat) listens to `Health.Died` and plays a red pop plus a burst of pixel bits on a temporary object, so it shows even though the enemy is destroyed. Add it to any enemy prefab. The player gets a flash-only `HitFeedback` (added by PlayerMovement) because it already has its own knockback.
- One-time editor setup: `Editor/OneTimeSetup.cs` adds the Pixel Perfect Camera to WorldMap/DGrade and runs Organize Project Folders on the first Unity load, then writes `ProjectSettings/OpenWorldSetupDone.txt` so it never runs again.
- Inventory UI: built by `Editor/InventoryUIBuilder.cs` (Tools > OpenWorld > Build Inventory UI; also runs once automatically) on its own `InventoryUI` canvas in the UI scene: 640x360 reference, 1 art pixel = 1 canvas unit. One box: `Art/UI/Box`, `PixelUI.Frame`; dark over the game, paper in windows (the portal and arrow icons are still in `Art/UI/LiteUI`, by cathean). One window with Bag/Stats/Craft tabs (`InventoryTabs`), equipment around the player portrait with silhouette hints (`slot_hint` children, hidden by SlotGridView when filled), 6x4 bag, `ItemTooltip` (works on any SlotGridView slot via `SlotGridView.ItemShownAt`), `InventoryStatsView`, and the hotbar at bottom right (small, see "Two control modes"). To change the layout, edit the builder and run it again; it replaces the old canvas. The previous gothic panels are switched off in the scene, not deleted.
- HUD: the same builder adds a top-left status panel (level badge, HP bar with numbers, XP bar; driven by the existing `HealthGlobeUI` / `ExpBarUI`) and a top-right drawn minimap (`MinimapUI`). The minimap image is baked by `Editor/MinimapBaker.cs` (Tools > OpenWorld > Bake Minimap): one pixel per world unit, each the average colour of the tiles there, walls outlined; saved as `Art/UI/Minimap/<Scene>_map.png` + a `MinimapData` asset in `Resources/Minimaps`. Re-bake after editing the world. Markers: player, enemies (any Health), NPCs (tag Npc), portals (DungeonPortal). Hidden in scenes without a baked map. In dungeons a `DungeonMap` lays fog over it.
