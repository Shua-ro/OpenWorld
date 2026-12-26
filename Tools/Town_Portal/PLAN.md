# Town portal: plan (card 26)

Read from the code on 2026-12-27, nothing built or tried yet. Reread `ClearingScene.cs`, `HotbarManager.cs` and `Waypoint.cs` before building.

**In short:** T, stand still 1.5 seconds, a doorway of light opens beside him. F takes him to the square of Ashford, F there takes him back to the exact spot. What he killed stays dead. Free, no item, no cooldown.

## How it plays
- **Button:** T (free: nothing in `GameInput.cs` uses it). The first time he is somewhere it works, the tip box says "T  Open a town portal" until he opens one, at most 10 seconds per visit.
- **Unlocked** when `Ashford_Gate` is over (the blue quest screen at the gate). Before that T does nothing and says nothing, so it spoils nothing.
- **Refused with a message** (tip box, 2 seconds, sound `Refused`):
  - Boss fight: "Not during a boss fight"
  - Ashford and its rooms: "You are already in Ashford"
  - Dungeon while Elda is with him (`Ashford_Inside` or `Ashford_BossDoor` is due): "Not while Elda is waiting"
  - No free ground: "No room for a portal here"
- **Ignored silently**, like the other keys: story scenes, wave lesson, talks, open windows, travelling, death.
- **Opening:** 1.5 seconds. Long enough that it is no escape from a slime beside him, short enough for farming. A hit, a step, a dash, an attack or a skill stops it: "Interrupted".
- **Place:** about 1.2 tiles beside him, first the side he faces, then the others. It must be free (`Zones.IsFree`), with no wall or bars between, and not on a warp stone. It is not solid.
- **Entering:** F, not walking in, as at the gate and the altars, so nobody leaves by accident in a fight. An item within reach gets the F first.

## Both ways
- **Ashford:** fixed spot in the middle of the square, left of the well: town tile (12.4, 11.0). By the layout tables it is clear of walls, props and all ten walking routes. He arrives just below it.
- **Back:** exactly where he stood when he opened it, with the same 1.5 seconds of safety as after loading.
- **One at a time:** a new one replaces the old. It closes when he has come back through it.
- **Elda's shop:** going in and out keeps it open.
- **Warp stone or dungeon gate instead:** it closes, and that place is left for good, with today's rules.
- **Death:** a portal he has not used yet closes. He wakes where he does today.
- **Save and load:** in Ashford it is saved and still there. Out in the field an unused one is not saved; he opens another.

## The place he left
Today every trip loads the place fresh: all slimes, the dungeon's two loose potions, the fog and **Old Gulper** come back. With a portal that would mean endless boss loot beside the portal. So a portal trip counts as **the same visit**:
- **Stays gone:** killed enemies and picked-up loose items. Living enemies are back at their posts with full life.
- **Stays known:** explored fog, a beaten Old Gulper, his half-life checkpoint.
- **Bars:** a cleared corner is open, silently. A half-cleared one still needs its remaining slimes. He returns only to where he already stood, so no bars can be skipped.
- **Items on the ground:** already kept by `Zones`.
- **Refilling** works only as today: warp stone, gate, or loading a game out there.
- **The clearing (card 24):** after Ashford it holds 20 to 25 slimes in packs. Arriving by warp stone fills them all again; coming back through his portal does not: dead ones stay dead, items stay on the ground. This also holds for a second and third portal in the same visit.
- **Story:** no flag is set or skipped, because it is refused while Elda is with him.

## Look and sound
- **Not an oval with a swirl:** those are the dungeon gates. This is a **narrow doorway with a round top**, straight sides, about 22 x 36 pixels: thin pale mint-white lines, warm window light inside ("home"), a flat ring of light at its foot, a few rising motes.
- **Opening:** a line of light grows from the ground and widens (6 pictures), then a loop of 8. Closing is the same backwards.
- **Made by** a small Python script in `Tools/Town_Portal`, on the game's pixel grid. Unlit, so the dungeon's darkness does not swallow it. The same picture in both places.
- **Sounds, all existing:** `Arrive` when it opens, `Travel` when he steps in, `Arrive` when he comes out.

## Files
- **New:** `World/TownPortal.cs` (key, cast, rules, both portals, memory of the visit), the pictures, `Tools/Town_Portal/portal.py`.
- **Small changes:** `GameInput` (T), `Zones` (travel to an exact spot; note who is there on arrival, remove who was dead), `SaveFiles` and `SaveGame` (one new field, no new save version), `BossRoom` (keep its two flags during a portal trip), `DungeonMap` (keep the fog), `DungeonCorner` (open silently if its slimes were already gone), `RespawnManager` (close on death).
- **No scene is changed**, so no builder has to run. Then `ARCHITECTURE.md` and card 26.

## Risks
1. **Who was dead:** enemies have no id. I use name plus starting place, noted as the zone loads, before anything moves. Two with the same name on the same spot would count as one; the check looks for that.
2. **The clearing's packs** were not in the project yet when this was written (checked 2026-12-27), so read that code first. Slimes on fixed places work with the rule above, whether they stand in the scene or are made by code. If code makes them, it must do so before the portal removes the dead ones. If their places are random, the portal must instead remember where the living ones stood and put only those back.
3. **Old Gulper's flags** are cleared when the dungeon unloads. If he goes on by warp stone or gate, the portal must clear them itself, or the boss stays dead for good.
4. **F** is also pick up, talk and altar: same order as `ClosedGate`.

## Short test (one scripted run, test save folder)
1. Clearing with the full packs: kill two slimes, drop an item, go and return: same spot, only those two gone, item there. Again with a second portal. Then by warp stone: all slimes back.
2. Dungeon: half-clear a corner, go and return: only the rest alive, bars still shut, fog kept.
3. Beat Old Gulper, go and return: still dead. Leave by the gate and re-enter: he is back.
4. Refused in the boss fight and in Ashford; a hit and a step interrupt.
5. Save and load in Ashford with the portal open, then return. Warp stone instead: portal gone.
6. Screenshots of the portal in the dungeon and in Ashford.

## Built on 2026-12-27: small differences from the plan
- The portal opens to his side first, whichever way he looks. In front of him it would hide him.
- The clearing's "not within 7 tiles" rule does not apply when he returns through his portal, so no pack is missing.
- How it works for the next programmer: `ARCHITECTURE.md`, "The town portal". The pictures: `Portal_Dungeon.png`, `Portal_Town.png`.
