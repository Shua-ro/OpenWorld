# Elda's trade window (card 39)

STATUS: BUILT 2026-12-28, version A. The user chose a "Faustus type Layout from POE". Code: `Trade.cs` (prices), `Money.cs`, `TradeWindow.cs`, `TradeWindowBuilder.cs`.
- Click a stack in the bag, or one of her stones: a box in the middle shows the price each, - / + / 1 / All (Max when buying), the total, and Sell or Buy. What she doesn't buy is faded in the bag.
- F, Esc, the bag key or the cross closes it. No dragging (offered, not asked for).
- She also sells (user, 2026-12-28): F stones 2, health potions 10 (never more than the 5 he can carry; they go to the potion slots first), the tomes Crescent Wave and Whirlwind 400 each. She buys none of the potions or tomes.

## Decided with the user, 2026-12-28 (wins over "empty" below)
- **Whole numbers ("A").** Money comes only from selling; enemies drop none. Since card 53 (2026-12-28) every price below is in bronze: 100 bronze = 1 silver, 100 silver = 1 gold (`Currency_Fix_Draft.md`).

| Thing | She pays for 1 | She sells 1 for |
|---|---|---|
| F stone | 1 | 2 |
| E stone | 10 | 20 |
| D stone | 200 | 400 |
| Health potion | no | 10 |
| Tomes Crescent Wave, Whirlwind | no | 400 each |
| Slime Core | 5 | no |
| Swallowed Iron | 50 | no |

- No bulk selling: any number can be sold, 1 or 14, each always worth the same. The user is fine with up to 2 decimals in the money display; whole prices don't need them.
- S stones are never for sale (`Ashford_Script.md`).

Shown to the user, no objection, not confirmed word for word:
- Version 1 has F, E and D only. C, B and A do not drop and their crafts are not built; later 20 times per rank (sell / buy): C 4,000 / 8,000, B 80,000 / 160,000, A 1,600,000 / 3,200,000. Big numbers short, "3.2M".
- She does not buy S stones either.
- Selling: click a stack, choose how many, buttons for 1 and all, the total is shown before confirming.
- Armour and weapons belong to the other shop (card 38).

Still open, ask the user:
1. Answered: potions and tomes, see the table.
2. Answered: window A.
3. Later: more stock with more affinity? Large slimes have the same drop chances as small ones with 3.5 times the life: more loot?

Facts, calculated from the enemy files: a slime drops a stone 50% of the time (F 93, E 6.5, D 0.5 of 100), worth 1.29 bronze on average, about 1.6 with cores; 60 slimes give about 77 from stones, about 47 if D stones are kept; a D stone drops about once in 7 clears.
She must never seem money hungry: fixed prices, no haggling.

# The window (written while it was still empty)

A was chosen and built; B was not.
Pictures (1920x1080, on real screenshots): `A_Two_Windows.png`, `B_Talk_Box.png`. Drawn by `mock.py`; its numbers are the numbers below.

The user: "elda returns to the shop at the table as stationary merchant npc when click shows the Faustus or Ange type UI. for now show nothing", then "Empty window".

## What Faustus and Ange do (seen in screenshots, 2026-12-27)
- First click: one wide panel. Name plate in the middle of the top edge, two halves with a line between. Faustus' bust stands on the top edge. His choices: Currency Exchange, Manage Shop, Gamble, Sell, Goodbye; Ange's list is shorter. (Ange was seen only in a small picture.)
- The shop itself: a tall window with item places on the LEFT edge of the screen, the player's inventory on the RIGHT edge, the world visible between them. Tabs on top of the shop.
- Taken over: A = the shop window, with the bust from the first panel. B = the first panel, with item places in its two halves.

## Both versions
- Canvas 640x360 like the inventory. All numbers: canvas units, x/y from the top left of the SCREEN, y down.
- Empty: no goods, prices, money, tabs, buttons or other words. Only "ELDA"/"Elda", "BAG" and the close cross.
- Item places: `LiteUI/Slot`, 36x36, 38 from one to the next, 6 across and 4 down (`Grid` and `Slot` in `InventoryUIBuilder`).
- The bag side must be the hero's REAL bag (same 24 places, same order), so it shows what he carries. The pictures show it empty only because this hero carries nothing.
- Her 24 places do nothing: no hover, no click, nothing can be put in. 24 is only a match for the bag, not a decision about her stock.
- Portrait: `polite_smile` from `Elda_Expressions.png`, existing cut, 96x96. Always this one. Never retouch it.
- Font: monogram, size 16. Cream (245,236,226), ink (62,46,38).
- Opens: F at the counter or a click on her, when the quest state allows it (the shop session owns that rule). No talk line first.
- Closes: the cross, Esc, F again, or the bag key. Suggested: same open and close sounds as the bag, and the game pauses like with the bag.
- While it is open the bag window, stats and skill tree cannot open over it. An item held on the cursor goes back to the bag on closing (`ReturnHeldItem`).
- Hide the "F Talk" hint and quest text while it is open.

## A. Two windows (recommended)
| Part | x, y, w, h | Art |
|---|---|---|
| Dark over the shop | whole screen | black, 45% (same as the bag) |
| Her window | 8, 128, 254, 190 | `LiteUI/Panel` |
| Her plate, "ELDA" | 22, 116, 100, 34 | `LiteUI/Title_Panel_1` |
| Her places | from 22, 156 | `Slot` |
| Portrait, no frame, stands on the top edge | 162, 34, 96, 96 | in front of the window |
| Bag window | 378, 128, 254, 190 | `Panel` |
| Bag plate, "BAG" | 500, 116, 100, 34 | `Title_Panel_1` |
| Bag places | from 392, 156 | `Slot` |
| Cross (closes both) | 604, 131, 24, 24 | `Btn_Frame` + `Cross_Icon` 16x16 |

The hotbar stays in its corners below (from y 327). The top edge at 128 is on purpose: the small Elda ends at 127, so she stays visible.

## B. The talk box, opened up
| Part | x, y, w, h | Art |
|---|---|---|
| Dark over the shop | whole screen | black, 30% |
| Box | 16, 158, 608, 186 | `Talk/Box` (the talk box: same sides and bottom, but 186 high) |
| "BAG" | from 32, text line at y 177 | ink |
| Bag places | from 30, 184 | `Slot` |
| Line between the halves | 265, 170, 1, 162 | (190,170,152) |
| Her places | from 274, 184 | `Slot` |
| Name tab "Elda" | 274, 147, 49, 20 | as in the talk box: edge (240,235,220), inside (38,38,54) |
| Portrait frame | 516, 236, 108, 108 | exactly the talk box's right face |
| Cross | 592, 166, 24, 24 | as A |

The hotbar must be hidden while B is open: the box covers it.

## Critique
- A, good: closest to both games; same frame as our inventory; hotbar stays; room above and between for tabs or prices later. Weak: covers the hero and most of the counter; two Eldas on screen (small one and portrait).
- B, good: feels like still talking to her; her and the counter stay visible. Weak: wide and heavy; hides the hotbar; bag on the left and shop on the right, the reverse of Path of Exile (her face is on the right in every talk); little room for tabs or prices.

## Not decided (ask the user before adding)
- Does she get tabs or a list of choices (buy, sell, exchange)? None are drawn.
- What she sells, for what money, and how many places she needs.

The mock-ups were made before the build; the built window differs only by the middle box, the goods and the coins.
