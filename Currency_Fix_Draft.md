# CURRENCY: BRONZE, SILVER AND GOLD

**Agreed with the user 2026-12-28.** Replaces the first version (silver and gold only; it is in git, commit `a410dde`).

- **100 bronze = 1 silver, 100 silver = 1 gold.** Bronze is the everyday money, gold is rare and valuable.
- Every price of today keeps its number and is in bronze.
- **One purse:** the game saves ONE number, the total in bronze (the number `Gold.Amount` holds today). The coins are only how it is shown. So there is nothing to change by hand, and he can never have "only silver": with 1 silver he pays 10 bronze and has 90 bronze left.
- **How it is shown:** only the coins that are not zero, largest first, each with its small picture: 40 = 40 bronze; 120 = 1 silver 20 bronze; 400 = 4 silver. One label in the bag and in the trade windows, not three windows.

| Thing | Price |
|---|---|
| Rusty Sword (buy) | 10 bronze |
| Worn Leather Vest (buy) | 1 silver 20 bronze |
| F stone (sell) | 1 bronze |
| E stone (buy) | 20 bronze |
| D stone (buy) | 4 silver |
| C stone (buy, later) | 80 silver |
| B stone (buy, later) | 16 gold |
| A stone (buy, later) | 320 gold |
| Inn room, one night | 5 bronze |

## What to change

- Three coin pictures (Google Flow) and the money label in the bag and the trade windows, also on the wares and in "each" and "Total".
- Every text that says "gold" and means money: windows, items, talks, `Ashford_Script.md` (what the player unlocks, price draft), the briefs of both shops.
- Old saves need no care: they are removed after an update.
