# Card 105: the Guild map with gates (DRAFT, do not build yet)

State 2027-01-02: pictures drawn, nothing picked yet. Becomes the build brief once the picks and questions below are answered.

## The wish

"we could redraw that first layout and places stays but the artstyle matches ours. Then when we talk to the clerk it opens that map in with the area near Ashford, fog covers other locked regions. then we will see icons of gates over the map, player can click through those see details and wether to enter or not"

## Files

| File | What |
|---|---|
| `World_Map_Draft_2026-12-28.jpg` | The layout to keep |
| `world_map.py` | Redraws it at 1280x960, three looks: `map_land.png`, `map_paper.png`, `map_night.png` (no names, fog or gates on them) |
| `screens.py` | Makes the numbered pictures: 1 look, 2 fog, 3 icon, 4 details |

Screens use the interface's 640x360 canvas, so the map is two screens wide. It opens at 640, 176 on the map, with Ashford in view. Boxes and text follow card 100.

## To pick (also on the dashboard)

1. Look: A living colours (suggested), B old paper, C night
2. Fog: A pale mist, B dark cloud (suggested)
3. Icon: A small gate (suggested), B guild pin, C tear
4. Details: A guild sheet (suggested), B small card

## To ask, one at a time

1. Which gates are on the map at first
2. Which details a gate shows
3. What entering does (straight in, or a ride first), and what a cleared gate does
4. Gates above his rank: locked, or allowed with a warning
5. What lifts the fog

## Good to know

- Gate colours by rank are the approved ones from `Tools/Redesign/Portals`. The large gate on the sheet is `Portals/sprites/Portal_D.png`.
- The gates, names, enemies and rewards in the pictures are examples, not canon.
- The crossed swords of the draft are left out: they would look like gate icons. Its small cave mouths are left out too, except the dwarves' mine; they could be gate places.
- The game already has a map, opened by an altar (`WorldMapScreen`, built by `WorldMapBuilder`), for travel between found places. This one is a second screen.
- Needs card 103 (the clerk) first. Ranks and bounties: card 81.
