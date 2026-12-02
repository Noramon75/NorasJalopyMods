# Economy

Mods of the money (`src/Game/Economy`): Money with cents and Infinite money. Facts are derived from the code and the scene data of game 1.0. The other money mods: Shops buy every good ([shops.md](shops.md#shops-buy-every-good)) and Motel guests give money ([motel.md](motel.md#motel-guests-give-money)). The prices of the trade goods per country and economy state: [trade-prices.md](../trade-prices.md).

## Infinite money

Source: `src/Game/Economy/CheatInfiniteMoney.cs`, `src/Game/Economy/CheatInfiniteMoney.Patch.cs`.

- The wallet (`Wallet.totalWealth`, an integer) changes only through `Wallet.ChangeMoneyPart2`, which adds `incomingFunds`: buying, selling, fines, picked-up cash, and loading a save.
- Infinite money makes the result always 10000, which the next save stores. Shops buy from you only up to their own cash (`Shop.shopCash`, 200–600).

## Money with cents

Source: `src/Game/Economy/EcoMoneyCents.cs`, `src/Game/Economy/EcoMoneyCents.Rules.cs` (the arithmetic), `src/Game/Economy/EcoMoneyCents.Patch.cs`.

Game facts:

- The wallet is the integer `Wallet.totalWealth` (`Director.totalWealth` is a copy), saved as the integer `moneyAmount` in `mainMenu.SaveData` and loaded in `mainMenu.LoadPlayerDetails`, which runs at every start of the game scene.
- Prices are floats; the trade goods are rounded to 0.1 ([trade-prices.md](../trade-prices.md)), other items can be finer, so the mod keeps cents. The game loses every fraction in two places only, both `incomingFunds = (int)((float)incomingFunds - price)`: the shop basket (`Shop`'s checkout coroutine; the price is the net of the bought and the sold goods and can be negative) and the Laika catalogue order (`EngineComponentsCataloguePage.PurchaseGo`). The cast truncates towards zero, so a purchase costs up to 0.9 less and a sale pays up to 0.9 less than the prices say.
- The affordability checks of the shop and the catalogue page compare `(float)totalWealth` with the price. Motel rooms, home storage, and border fines have whole-number prices and change `totalWealth` directly; they need no cents.
- The wallet note's text (`Wallet.ChangeMoneyPart2`, the `TextMesh` `moneyText`) is `totalWealth.ToString()` in every branch; the branches below 5 only differ in how many extra notes they show. At 0 the game hides the note.

Behavior:

- `totalWealth` stays the whole part of the wallet. The mod keeps the cents (0 to 99) beside it. At the two places above, the price is rounded to cents and the wallet pays exactly: the cents are carried across the unit boundary in both directions, and only the whole units go into `incomingFunds`. A purchase costs its price, a sale pays its price, and a net payout of a cent crossing a unit adds one unit. The new cents take effect together with the whole units, when `Wallet.ChangeMoneyPart2` adds `incomingFunds` after the wallet note's 0.75 s animation; until then the checks and a save see the old amount.
- The affordability checks count whole units plus cents, plus a tolerance of 0.004 (below half a cent, the rounding of a payment) so that float noise in a summed price cannot refuse a purchase the wallet covers.
- The wallet note shows the amount with two decimals and a point, whatever the system language (`123.45`), in a text a quarter smaller than the game's (`TextMesh.characterSize` times 0.75), so the longer amount stays on the note. With 0 units and some cents the note stays visible (`0.05`), where the game hides it.
- Other changes of the wallet (rooms, storage, fines, found cash) change the whole part and leave the cents.
- Save: `moneyAmount` stays the whole part, so a save loads without the mod and loses only the cents. The cents are stored in the key `norasMoneyInCents` as the whole amount in cents (units times 100 plus cents). Loading uses the value only when its whole part equals the loaded `moneyAmount`; a value left from a save made while the mod was off, or a new game, gives 0 cents. Saving with the mod off removes the key.
- The cents exist only while the mod is on: with it off, every hook sets them to 0 and acts like the game (no cents, no decimals); switching it on again starts at 0 cents.
- Not combinable with Infinite money, which sets the wallet to a fixed whole amount.

Patch sites (game 1.0): the `sub` of the two truncating payments (2); every `(float)wallet.totalWealth` in `Shop`, `EngineComponentsCataloguePage`, and their coroutine types (11); the call of `ReturnMoney` at the end of `Wallet.ChangeMoneyPart2` (1), where `EcoMoneyCents.Show` sets the text and calls it; the `ES2.Save<int>` of `moneyAmount` (1); the call of `Wallet.UpdateWealth` at the end of `LoadPlayerDetails` (1).
