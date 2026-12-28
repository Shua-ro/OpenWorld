# Armour and weapon shop in Ashford (card 38)

STATUS 2026-12-28: BUILT in Unity with the greeting, not committed, waits for the playtest (card 38). The orchestrator owns this file; the art session adds only the section "Art".

## Decided by the user
- One shop for armour AND weapons, buying and selling both. No separate blacksmith (2026-12-24, 2026-12-27).
- Armour never drops from enemies: he can only buy it (2026-12-23).
- The money is bronze, silver and gold (card 53); every price here is in bronze. The window is laid out like a merchant in Path of Exile, as at Elda's (card 39).

## Already there
- The outside: `Armour_Shop.png` and `Armour_Shop_Lit.png` stand in the square of Ashford (`TownBuilder.cs`, at 17.62, 7.9), without a door that opens.
- How a shop room works: `ShopRoom.cs`, `EldaShopBuilder.cs`, `Resources/Places/EldaShop.asset`; the door: `TownBuilder.ShopDoor`; the merchant: `EldaMerchant.cs`; the window: `TradeWindow.cs`, `Trade.cs`.
- Wares with pictures: Worn Leather Cap, Vest, Trousers (F Rank), Rusty Sword (F), Steel Sword (E), Iron Sword (D). Shield, ring and amulet have slots but no items.

## Decided by the user, 2026-12-28
- It opens after Old Gulper, together with Elda's trading. Before that the door is locked.
- PRICES CONFIRMED by the user ("i picked, and confirmed prices"): buying and selling as in the two tables.
- Buying: the prices below. Selling: "Much less", about 6 bronze per dungeon clear from ordinary gear: only for clearing the bag, stones stay the main income.
- The merchant says a short greeting the first time (3 or 4 lines, once; the lines need the user's yes first). Afterwards the window opens directly, as with Elda.

| Ware | Price in bronze |
|---|---|
| Rusty Sword | 10 |
| Worn Leather Cap | 60 |
| Worn Leather Trousers | 90 |
| Worn Leather Vest | 120 |
| Steel Sword | 150 |

| He sells | Common | Magic | Rare |
|---|---|---|---|
| E Rank (the user's choice) | 1 | 3 | 15 |
| F Rank (worked out from it) | 1 | 2 | 10 |
| D Rank (worked out from it) | 5 | 12 | 60 |

- Uniques (Gulper's Tooth) are never bought.

## Proposed, not confirmed by the user
- He walks into the shop, a small room of its own, smaller than Elda's.
- Always the same wares, always Common, never sold out. Better gear comes from drops and crafting. The Iron Sword is not for sale: it belongs to Old Gulper.
- Magic and Rare ask once before the sale. No buying back. Worn gear is not in the bag, so it can't be sold by mistake.
- Breaking down gives 1 F stone (Magic, worth 1 bronze) or 1 E stone (Rare, worth 10): selling never pays less than that.

## Open
1. Answered 2026-12-28: Bertram, look A (the user: "A, Bertram"). His way of talking is only a suggestion: old soldier, honest, few words.
2. The words of the greeting. APPROVED by the user 2026-12-28 ("Yes, use them"), word for word:
   - Bertram: "Name's Bertram. Armour and swords. Nothing fancy."
   - Bertram: "That's cloth you're wearing."
   - Hero: "It's a hoodie."
   - Bertram: "It's a hole waiting to happen. Have a look around."

## Art

STATE 2026-12-28: ART DONE. **Approved by the user:** Bertram as the merchant (picture `old/Ideas.png`, idea A), the room (`Room_Day.png`, `Room_Evening.png`) and the trade window (`Trade_Window.png`); the user's exact words for the last two: "Approve both". The bigger small figure is in all three pictures. Ready to build. Not tested in Unity. Import only from `final/`.

Odette (idea B) is Bertram's wife (user, 2026-12-28: "save oddette design, that will be his wife"). Her design is kept in `Odette/`; she has no part in this build.

### Import settings
| File | Settings |
|---|---|
| All room pieces | Sprite, 32 PPU, Point, no compression, no mipmaps. Pivot bottom centre; `Room_Back`, `Shadows_Room`, `Room_Front` (640x360) top left at 0,0 |
| `Bertram.png` | 288x96, three cells of 96x96, 48 PPU, Point, no compression. Pivot at the feet: x 0.5, y 0.2083 (20 pixels from the bottom), as for the townspeople. Figure 32x46 |
| `Bertram_Portrait.png` | NEW semi-anime version, approved and in the game since 2026-12-28 (old one: `old/Bertram_Portrait_Realistic.png`). 576x576 = 96x96 drawn pixels: the cut in `ArmourShopBuilder.Portrait()` is 576x576, Bilinear, mipmaps on, no compression, max size 2048, like Elda's faces. The WHOLE picture goes into the 96x96 place, no cut |

`Bertram.png` cells: 0 standing, 1 breathing, 2 eyes closed. Suggested: cell 0 and 1 change every 0.6 s, cell 2 for 0.12 s every 3 to 5 s. Front view only.

### The room
20 x 11.25 tiles, one camera view, the camera stands still, built like Elda's (`../Elda_Shop/LAYOUT.md` explains the method). Units are tiles, x right, y **down** from the top left; Unity is (x, 11.25 - y). Positions are the bottom centre of a piece.

Order from the bottom: `Room_Back` (side rooms painted in), rug, `Shadows_Room`, wall pieces, things and people sorted by the y of the foot, `Room_Front`, then `Door_Closed` or `Door_Open`, never both. The opening of `Door_Open` is see-through.

Rug and wall pieces, in this order (file, pixels, foot):

- `Rug` 96x66: 10, 8.188
- `Cabinet` 72x85: 6.375, 3.469
- `Swords` 104x68: 10, 2.969
- `Lamp` 16x28: 8, 2.25
- `Lamp` 16x28: 12.062, 2.25
- `Window` 56x68: 13.625, 2.969

Things sorted with the people by the y of the foot (solid box: left, top, right, bottom):

- `Counter` 122x42: foot 10, 5.219; solid 8.125, 4.094, 11.875, 5.219
- `Suit` 38x63: foot 5.812, 5.5; solid 5.438, 4.25, 6.188, 5.5
- `Vest` 34x62: foot 5.812, 8; solid 5.438, 6.75, 6.188, 8
- `Mirror` 30x50: foot 14.312, 5.5; solid 13.875, 4.375, 14.75, 5.5
- `Stool` 36x28: foot 14.062, 6.438; solid 13.531, 5.938, 14.594, 6.438
- `Rack` 42x62: foot 14.125, 8.812; solid 13.5, 7.562, 14.75, 8.812
- `Ledger` 30x20: bottom centre 10.812, 4.469; lies on the counter: sort just in front of it, at foot y 5.219
- `Dagger` 34x26: bottom centre 9, 4.594; lies on the counter: sort just in front of it, at foot y 5.219

Spots (feet):

- entry: 10, 8.5
- talk: 10, 6.156
- merchant: 10, 4.094
- mirror: 13.25, 5.938
- suit: 6.688, 5.938
- door, both pictures: foot 10, 10

Lights (place; reach in tiles; strength by day; in the evening):

- Wall lamp left: 8.062, 1.562; 3.8; 0.21; 0.54
- Wall lamp right: 12.125, 1.562; 3.8; 0.21; 0.54
- Middle, soft fill: 10, 5.938; 7.9; 0.14; 0.34
- Left side, soft fill: 6.25, 5.938; 4.5; 0.07; 0.17
- Right side, soft fill: 13.75, 6.25; 4.5; 0.07; 0.17

Feet may walk inside 5.25, 3.78, 14.75, 9.19 minus the solid boxes. Leave trigger: x 9.5 to 10.5, y 8.9 to 9.2. He enters at `entry`, facing up, and trades from `talk`.

All art is in neutral light, lamps are painted lit; there are no separate lit pictures, as in Elda's room. Day: room light 0.93, 0.92, 0.93, lamps 1, 0.86, 0.62. Evening: room light 0.50, 0.49, 0.66, lamps 1, 0.80, 0.50. Day only: a soft patch of sun with corners 12.75,3.25; 14.125,3.25; 13.125,7.5; 11,7.5, strength 0.2. Compare by eye with the two pictures.

### The trade window
Same places and sizes as Elda's (`TradeWindowBuilder.cs`): only the portrait, the name plate "BERTRAM", the wares and the prices change. Portrait at 162, 34, 96x96. The note "Elda doesn't buy this" needs his name here. Mana stones are faded: he does not buy them. The money, the bag and the health bar in the picture are examples.

### Tested by script, not in Unity
- Room rebuilt from `final/` only: the same as the room shown first, except one row of floor pixels under the door.
- Entry, talk, merchant, mirror and armour are reachable, and the way from the door to the counter is straight and free. The hero is never fully hidden; worst is behind the steel armour, 71%.

### Good to know
- The steel armour, shield, spears and dagger are decoration, not wares.
- Shop front in town: unchanged, its door has no open picture.
- Google Flow, 5 pictures, none rejected, no download. 250 credits before and after the first four, not read after the fifth.
- Make it again: `guides.py`, `cut_shop.py` (`pieces/`), `bertram.py`, `new_portrait/bertram_anime.py` (his portrait; `portraits.py` would write the OLD one over it), `final.py` (positions are in `shop_room.py`), `trade_mock.py`.
- Missing: sounds, his spoken lines, side and back views.
