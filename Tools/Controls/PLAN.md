# Controls: how it is built (2026-12-27)

Design: the user's, confirmed 2026-12-27. WASD is the main mode, Mouse is like Path of Exile 2.

## Keys
- `Core/KeyBinds.cs`: every action (`GameKey`), the default key of each in each mode, what the player changed (PlayerPrefs, one line per mode), swapping and the names.
  An action that a mode does not have (walking with W in Mouse mode) has no key there, so nothing can leak.
- `GameInput` stays the only thing scripts ask. It looks the key up in the set of the mode that is on.
- Menus and talks have fixed keys (arrows, WASD, F, Space, Enter, Esc, left click) beside the player's own "Use" key: he can never lock himself out.
- A mouse button does nothing in the world while the pointer is on the HUD or a window.

| | WASD | Mouse |
|---|---|---|
| Walk | W A S D | Left click (also walks to things and uses them) |
| Basic attack | Left click | Right click, held on = goes on |
| Dash, sprint | Space, where he walks | Space, toward the mouse |
| Bar | 1 to 5 (choose; tomes) | Q W E R T (tomes; a potion there is drunk) |
| Potions | Q: the first there is | 1 and 2: that slot |
| Town portal | T | V, or the button |
| Use, bag, stats, skills, drop | F B C K G | F B C K G |

## Walking with the mouse
- `Player/MouseWalk.cs` turns the click into a direction; `PlayerMovement` takes it instead of the keys.
- `World/IClickable.cs`: chest, item, person, altar, gate, door, portal, stone. Each says whether the pointer is on it, where to stand, whether he reaches it, and what using it does (the same code as F).
- `Core/PathFinder.cs`: straight on if the way is free, else A* on a grid of half tiles with the hero's own body size, walked as straight as it can be. No way: the nearest spot there is. Stuck: a second try round the enemies too, then he stands.
- A story scene, talk, pause, death, journey or the wave lesson ends the walk; a new click is needed.

## Bar, potions, basic attack
- The bar is one set of five slots in both modes; only the keys differ, so nothing is lost by switching.
- Potion slots: `HotbarManager.PotionSlots` (2; more = more slots in the builder and more keys). Potions picked up go there first.
- `Inventory/BasicAttack.cs`: the spot in the bag, and the one place that says what the basic attack is.
- Saved: `SaveData.potions`, `SaveData.basic`.
- Real dragging (hold and let go) works on all slots, clicking as before too.

## Order
1. Keys, settings, the page for them, the question at a new game. 2. Walking with the mouse. 3. Potion slots, basic attack, portal button. 4. Tips. 5. Check, pictures, ARCHITECTURE.md.

## Changed after the plan (user, 2026-12-27)

The HUD bars were too big. Now 2/3 of the size, in three groups: potions left, hotbar in the middle, portal right (`Editor/ControlsHudBuilder.cs`). Pictures: `pictures/`.

## Changed after the user's playtest (2026-12-27)

- He faces the way he moves most, in both modes; on a diagonal he keeps facing as he does.
- The bars are in the corners: potions bottom left, hotbar and portal bottom right, so the bottom centre takes walking clicks. The boss bar moved down into the free place.
- F uses things in Mouse mode too, beside the left click. Usual prompts show only the Use key; tips that teach or lead the story (the stone in the clearing, the shop notice) say "F or Left click" there. WASD shows only F.
- A hit doesn't push him or stop a skill while one runs. A tome pressed while he is pushed starts right after.

These replace what the sections above say about them.

## Still to test by hand (meant for the Temper checklist)

Tested by script in the editor on 2026-12-27: keys and swap, both modes, slots, tomes, potions, portal, Ashford, the clearing's tips.

- [ ] A whole New Game in Mouse mode, with the wave lesson, fights and Old Gulper
- [ ] The same in WASD: it must feel as before
- [ ] Every key changed to something odd, then a talk, a shop, crafting, naming the hero and dying
- [ ] Mouse mode in a crowd of enemies: clicked and held walking, held right click, dash and sprint
- [ ] Clicking walkers, a chest behind a wall, items lying close together
- [ ] Every tome as the basic attack, also Charge with the button held
- [ ] Dragging fast between bag, hotbar, potion slots and worn gear; closing the bag in the middle of it
- [ ] The smaller hotbar is easy to read and click at other window sizes
- [ ] Alt+Tab with the walk or attack button held
