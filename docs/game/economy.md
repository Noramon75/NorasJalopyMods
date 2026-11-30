# Economy

Mods of the money (`src/Game/Economy`): Infinite money. Facts are derived from the code and the scene data of game 1.0 unless a check in game is named. The app's category Money also holds Shops buy every good ([shops.md](shops.md#shops-buy-every-good)) and Motel guests give money ([motel.md](motel.md#motel-guests-give-money)). The prices of the trade goods per country and economy state: [trade-prices.md](../trade-prices.md).

## Infinite money

Source: `src/Game/Economy/CheatInfiniteMoney.cs`, `src/Game/Economy/CheatInfiniteMoney.Patch.cs`. Checked in game (game 1.0): works.

- The wallet (`Wallet.totalWealth`, an integer) changes only through `Wallet.ChangeMoneyPart2`, which adds `incomingFunds`: buying, selling, fines, picked-up cash, and loading a save.
- Infinite money makes the result always 10000, which the next save stores. Shops buy from you only up to their own cash (`Shop.shopCash`, 200–600).
