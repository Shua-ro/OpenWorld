# New hero (hoodie) and a sword that changes with the weapon

Approved by the user on 2026-12-23. The art is finished; this is the build part. Look at `Preview.png`, `../Swordsman_Walk_Preview.gif` and `../Swordsman_Swing_Preview.gif` first.

## Files (all in this folder)
- `Body.png`: the hero with his ground shadow, WITHOUT a sword.
- `Sword1.png`, `Sword2.png`, `Sword3.png`, `GulpersTooth.png`: only the sword, for prefabs sword_lvl1, sword_lvl2, sword_lvl3 and GulpersTooth.

Every sheet is 1632x384 with the same grid: **96x96 cells, 17 columns, 4 rows**.
- Rows from the top: Down, Left, Right, Up.
- Columns: 0-2 idle (stand, breath, blink; Up has no blink), 3-8 walk (6 frames), 9-16 swing (8 frames).

Import: Sprite Multiple, **48 PPU** (same as Elda and the items; the old hero was 32), Point, no compression, no mipmaps, **pivot (0.5, 0.427)** in every cell. That pivot puts his feet where the old hero's feet are, so colliders and the slash effect should not need moving. Check it.

## How it works
- The sword is a second SpriteRenderer, a child of the player at (0,0), always drawn just above the body. Parts of the sword hidden by his body or hand are already cut out of the sword sheets, so no sorting changes are needed per direction.
- It shows the cell with the same index as the body's current sprite, in the sheet of the equipped weapon. Do this in LateUpdate from the body's sprite; do not animate it separately.
- WeaponData gets a field for its in-hand sprites. Empty field: use Sword2. PlayerCombatStats already has CurrentWeapon, HasWeapon and StatsChanged.
- No weapon: hide the sword renderer. The same body clips work with and without a sword.

## Watch out for
- `PlayerMovement`: keep the state names (`Idle_`, `Player_Walk_`, `Sword_Swing_` + direction), the 0.133 s swing length (`SwingSeconds` reads the clip) and the enableHitbox / disableHitbox events at 0 and 0.1167 s. Swing speed is balance: do not change it.
- `Player_Walk_Down` has state speed 0.25 in `Player.controller`, and the walk clips are only 0.1 s long. Match the walk speed seen in the preview: about 70 ms per frame.
- Suggested idle: stand about 1 s, breath about 0.6 s, one blink of about 0.13 s now and then.
- `AfterimageTrail` (dash) and `DeathEffect` copy only the body's sprite. Add the sword, or check it looks fine without.
- `LevelUpEffect` uses the hero's renderer. The slash renderer uses the body's order + 1: keep it above the sword (it could move to + 2).
- `GameMenuBuilder.cs:17` and `InventoryUIBuilder.cs:899` load the old idle sheet for menu and inventory pictures. Switch them, and check the size there: these cells are 96x96 with empty space around him, the old ones were 64x64.
- His new dialogue faces are in `Portraits.png`: see `../Dialogue_Border_Brief.md`.
- Keep the old sheets until this is checked in Play.

## Quick check in Play
Walk and stand in four directions; swing in four directions; dash; equip each of the four weapons and see the sword change; unequip and see empty hands; feet and collider still match; save and load with a weapon equipped; menu and inventory pictures.

## New swords later
Add a line to `SWORDS` in `../rig/hswing.py` (length, width, guard) and run `hexport.py`. Or ask the art session.

## Update: sword pointing forward to the sides (approved by the user, 2026-12-23)
See `SwordForward_Preview.gif`. In the Left and Right rows the blade now points forward and slightly down, and the side swing is one downward cut. Down and Up are unchanged.

**Install**
1. The five sheets in this folder are already the new ones: `Body`, `Sword1`, `Sword2`, `Sword3`, `GulpersTooth`. Same size, grid, order, names and pivot, so run Tools > OpenWorld > Build Hero Art. Install all five together: the arms in `Body` must match the swords.
2. Changed cells, rows Left and Right only: every column of the sword sheets; columns 9-16 (swing) of `Body`.
3. `SwordSlashVfx.Play` flips `reverse` on every swing, so every second slash sweeps up while the sword cuts down. On side swings it must always sweep down: `reverse = true` aiming right, `false` aiming left. Up and down keep alternating.
4. Do not change the swing length (0.133 s) or the hitbox events.

**Check in Play**
- Left and right: stand, walk and swing several times in a row with each of the four swords. The slash moves down with the blade every time, and the swing ends without a jump.
- Diagonal aim: the slash still matches the way he faces.
- Dash with a sword: the afterimage looks right.
- No weapon: empty hands. The swing arms in `Body` changed, so look at this too if he can swing without a weapon.
