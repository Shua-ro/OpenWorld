# Selling as an offer in the shop window (card 91): design and build brief

For a Sonnet chat. Designed 2027-01-01, NOT built. Card 92 (Forge tab) is built after this one, in the same window.
Read first: memory note `unity-automation`. Unity must be free. No push. Pictures: `mock.py` draws them, its numbers are the numbers below.

The user: "the User Experience with the Shop could be improved. Selling stuff is hard compared to the Faustus of Path of Exile layout."

## Picked by the user, 2027-01-01
1. Layout **A, the offer** (`A1_Empty.png`, `A2_Offer.png`, `A3_Bertram_Asks.png`). Not B (`B_Marked_In_Bag.png`) or C (`C_Sold_At_Once.png`).
2. **Add all** takes everything the merchant buys, but no Magic or Rare gear.
3. "Really sell?" is asked **only for Rare**. Magic sells without a question.

Chosen by the designer, change if the user says so: it opens on Sell when he carries something the merchant buys; a click takes a thing back; "Keep it" takes the Rare pieces out of the offer; the price line in the tooltip (not in the pictures).

## Why selling is slow today
Both merchants use one window (`UI/TradeWindow.cs`), so one change fixes both.
- Every kind costs 3 clicks in two places: the stack, All, Sell. A Magic or Rare piece costs 3 too: the piece, Sell, Sell it. 12 different things = about 36 clicks. With the offer: 12 + 1, or Add all + Sell = 2.
- Nothing says that Ctrl + click sells at once (card 73).
- What a thing brings is only seen after clicking it, and there is never one total for several things.
- 18 or 19 of the merchant's 24 places are always empty.

Path of Exile: in the first game things go from the bag into an offer, and one Accept sells them together (from the designer's memory, the wiki could not be opened). The second sells at once with Ctrl + click and has a Buyback tab ([guide](https://allthings.how/path-of-exile-2-how-to-sell-items/)). Only the idea is taken; art and layout are ours.

## How it works
**Nothing leaves the bag before Sell.** The offer is only a list of bag places and counts. Closing, dying or travelling with things in the offer loses nothing.

| He does | It happens |
|---|---|
| Opens the window | Tab Sell if any bag place has `Pays > 0`, else Buy. The offer is empty |
| Clicks a thing in the bag | Tab Sell. The whole stack in that place joins the end of the offer and is the chosen one. Something not wanted: `Sound.Refused`, and the middle says "Elda doesn't buy this" |
| Clicks it again, in the bag or in the offer | It leaves the offer. The last one left is the chosen one |
| - and + | Count of the chosen one, 1 to what that place holds |
| Add all | Adds all wanted places that are not in yet, in bag order, except gear that is not Common. The last added is the chosen one |
| Take all back | The same button, when Add all would add nothing and the offer is not empty. Empties the offer |
| Sell | Sells the whole offer. If it holds a Rare: the question first |
| Sell it | Sells the whole offer |
| Keep it, or Esc | The Rare pieces leave the offer, the rest stays, the question closes |
| Ctrl + click in the bag (`GameInput.MoveStackModifier`) | Sells that place at once, as today; the rest of the offer stays. A Rare is not sold: it only joins the offer |
| Tab Buy, or a click on a ware | As today: one ware, - + 1 Max, Buy. The offer is kept while he looks |

Any click in the bag, the offer, a tab or Add all closes the question first. Counts when the offer is sold: every place pays `Pays(item) * count`, so affinity prices stay right.

## Places (canvas 640x360, from the top left; the middle box starts at 265, 128)
Everything not listed stays as in `TradeWindowBuilder`.

| Part | x, y, w, h | Look |
|---|---|---|
| Tab Buy | 126, 132, 58, 21 | `Flat` look; on: Gold and GoldEdge, off: Quiet and QuietStrip |
| Tab Sell | 188, 132, 58, 21 | the same |
| Offer places | the same 24 places as the wares | `Grid` at 22, 156, a second grid; only one of the two is shown |
| Add all / Take all back | 10, 113, 90, 24 in the middle box | Quiet; only on Sell. `1` and `Max` are shown only on Buy |
| Hint | 0, 24, 110, 84 in the middle box | SmallText, centred, 12 per line |

- **Tab row:** build it from a list, so a merchant can have two or three tabs. Card 92 adds Forge at Bertram only, with narrower tabs there (Buy 125 wide 35, Sell 163 wide 38, Forge 204 wide 44). On Forge the bag never sells, and going there empties the offer. Card 92 builds that; keep `mock.py`, its pictures use it.
- `Flat` is always 24 high: give it an optional height (face h - 4, strip at h - 4, text at h / 2 - 6).
- **Offer place:** count top left in Cream (not for gear), money for all of it bottom right in `PriceColor`, silver above bronze as at the wares. The chosen one has the gold slot (`Picked`). The count needs a second text in the slot, "slot_held": 3, 2, 31, 15, top left, outlined like `slot_count`.
- **Bag place in the offer:** gold slot (`Picked`), icon at 35%. Not wanted: normal slot, icon at 35%, as today. In both cases the rarity frame is at 35% too; today it stays bright.
- **Middle box:** always shown now. Nothing chosen on Sell: the hint, Add all, "Total 0" in `Off`, Sell in the grey look it has today. Nothing chosen on Buy: only its hint.
- **Hint, Sell:** "Click things in / your bag to / sell them", a gap, then in CraftSoft "Ctrl + click / sells at once". The key name comes from `GameKey.MoveStack` (new `GameInput.MoveStackKey => Name(GameKey.MoveStack)`), never the fixed word.
- **Hint, Buy:** "Click what / you want / to buy".
- **Total** is for the whole offer, name and price each are for the chosen one.
- **Question:** "1 Rare piece / is in it. / Really sell?" or "2 Rare pieces / are in it. / Really sell?", the total under it, then Sell it (red) and Keep it, where they are today.

## Steps, one commit each
1. **The offer, without screen.** New `Scripts/Items/Offer.cs`, a plain class with a summary line: `Offer(ItemSlots bag, Merchant merchant)`, `IReadOnlyList<int> Places`, `CountAt(slot)`, `Toggle(slot)`, `SetCount(slot, n)`, `AddAll()`, `CanAddMore`, `Clear()`, `Total`, `Rares`, `TakeOutRares()`, `Sell()`, `Tidy()`.
   - `Sell()`: copy the list and clear the offer BEFORE selling, because each sale fires `Bag.SlotChanged`. Then `merchant.Sell(bag, slot, count)` for each. It takes from that place first, so counts never reach another stack.
   - `Tidy()`: drop places that are empty and lower counts that are too high. Call it at the start of `Draw`.
   - Remember the item of each place; if another item is there now, the place leaves the offer.
   - Tests in `Editor/Tests/TradeTests.cs`: total of several stacks; part of a stack; two stacks of the same stone stay apart; Add all skips Magic, Rare, Unique and unwanted things; Keep it leaves the rest; selling empties exactly those places and pays once; a changed place leaves the offer.
2. **The window.** `TradeWindow.cs`: `enum Tab { Buy, Sell }` instead of `Side` (card 92 adds Forge, so no bool). `TradeWindowBuilder.cs`: the places above. Run **Build Trade Window**, save the UI scene, commit `UI.unity` with it.
   - `Merchant.Held` and its test: remove them if nothing uses them any more. "All" of card 73 is replaced by Add all.
   - Keep: `CancelQuestion`, all ways to close, the affinity line and its heart, `MakeRoom`, `SaveGame.Instance.Soon()` after a deal, one `Sound.Pickup` for a whole sale.
3. **Tooltip.** In `ItemTooltip.Fill`, while `TradeWindow.IsOpen` and the thing is shown in the bag or the offer: a last row, left "Elda pays" (the merchant's name) in Soft, right `Money.Coins(Pays)` in Ink; not wanted: "Elda doesn't buy this". None for wares. Give `TradeWindow` a small static method for it. Check that `Fit` measures the coin picture.
4. **Papers.** `ARCHITECTURE.md`, the line "Trading"; the Temper checklist (below); card 91 to Check in `Playtest_Cards.md` and on the board.

## Done when
- At Elda and at Bertram: several things into the offer, one taken back, a smaller count, Sell: the right money, the right things gone.
- Add all + Sell empties everything Common he buys. Magic and Rare gear stays in the bag.
- Magic sells without a question, Rare asks once per sale. Ctrl + click on a Rare never sells it.
- Closing with a full offer changes nothing.
- Buying works as before, also with things in the offer.
- All Trade tests pass, no Console errors, and one screenshot of each state beside the picture here.

## For Temper
Changed Move stack key in the hint; long names of Rare gear in the middle box; 24 things in the offer; other window sizes; sounds by ear; affinity prices in the total; WASD and Mouse mode; dying or travelling with things in the offer.

## Not part of this
Buying back, selling from the hotbar, dragging, new prices, the Forge tab.
