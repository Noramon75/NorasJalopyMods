# Shops

Mods of the markets and petrol stations (`src/Game/Shops`): Four tyres per kind, Shops buy every good, and Fix: Goods falling behind the shop counter. Derived from the code and the scene data of game 1.0. The Laika dealer is in [laika-dealer.md](laika-dealer.md).

## Four tyres per kind

Source: `src/Game/Shops/QolFourTyresPerKind.cs`, `src/Game/Shops/QolFourTyresPerKind.Patch.cs`, `src/Game/Shops/HelperShop.Rules.cs`.

- A shop (`Store`, markets and petrol stations) has three prefab arrays and three lists of places: `onRoadTyre`, `wetTyre`, `offRoadTyre` with `...SpawnLocs`. The prefabs are named `Road_Tyre_1..3`, `Wet_Tyre_1..3`, `off_Tyre_1..3`; the suffix is the hardness: 1 has the most grip (road 450, wet 350, off-road 350) and costs 20, 2 costs 25, 3 has the least grip and costs 30; durability is 3 for all. The array order is not always 1, 2, 3 (Market_BUL's wet tyres are 1, 3, 2), and the CSFR petrol station has a single road tyre model.
- `Store.SpawnOffRoadTyres`, `SpawnOnRoadTyres`, and `SpawnWetTyres` (once per shop at its start) copy the arrays into lists and roll `Random.Range` three times: the count (0 or 2 up to the number of places, per kind), a prefab index for every tyre, and a free place. Nothing else reads the prefab arrays.
- Four tyres per kind: the count roll goes through `QolFourTyresPerKind.TyreCount` (4, but never above the number of places of that shop and kind). A prefix on the three methods picks one hardness per shop (random 1 to 3, once per shop, the same for all three kinds) and sets the array to that one prefab; the index roll then always finds it. The prefab comes from the shop's own array or, when the shop lacks it, from a table of all hardnesses seen in any shop (`Resources.FindObjectsOfTypeAll(typeof(Store))` plus the shop itself), so CSFR gets all three road models. A kind without places in a shop gets nothing; a hardness no shop has leaves that shop's own array.

## Shops buy every good

Source: `src/Game/Shops/CheatShopsBuyEverything.cs`, `src/Game/Shops/CheatShopsBuyEverything.Patch.cs`, `src/Game/Shops/HelperShop.Rules.cs`; the shelf cards through the shared hook `src/Game/Shared/Hooks/StoreSpawnSupplies.cs`.

- A shop refuses a good when `ObjectPickup.sellValue == 0` (`Shop.Trigger` and `BulkTransaction`: it answers "we don't buy that", `NoneSellable`); the batch sale skips such goods and ends in `NoneSellable` when none is left. The player is paid `totalPrice`, which `PlaceObjectIntoShoppingBagConvertToMoney` reduces by each good's `sellValue`.
- The game sets the value to 0 for engine parts at condition 0 (`ObjectPickup.SetPriceTag`: condition 0 gives 0, below 34 % of the durability 34 % of `originalSellValue`, below 67 % 67 %, else 100 %) and for an empty water bottle (`WaterBottleLogic`); fuel cans (`PortableFuel`) range from 1 to 10. Trade goods get their value from the shop's catalogue and are not 0.
- Shops buy every good: every read of `sellValue` in `Shop`, in the notepad (`DragRigidbody`), and in the Director's log of sold goods goes through `CheatShopsBuyEverything.SellValue`, so the check, the liquidity check, the payout, and the notepad's sell line agree. A value above 0 stays the game's. At 0 the value is 34 % of `originalSellValue` (the game's lowest tier, rounded, at least 1) if that is above 0, else half the buy value. An item without any price (key, passport, wallet, map) stays at 0, so a shop still refuses it and nothing the game needs can be sold. The field itself is not changed, so the game's tiers, Repaired parts gain value, and the other readers of the field stay as they are. The notepad's sell line is red only at 0 and therefore not red for these goods.
- The shelf cards: `Store.SpawnSupplies` hangs one of four cards (`Store.saleSigns`) on a good's shelf sign by its tier (`supplyCatalogueState`): tier 0 (no stock) gets `saleSigns[0]`, named `BannedCard` in the scene data, the "(X)" shown to the player; tiers 3, 4, and 5 get `miniSaleCard`, `miniSaleCard`, and `SaleCard` (the "25 %" and "50 %" cards). With Shops buy every good or No illegal goods a postfix (`StoreSpawnSupplies.AfterSupplies`) hides the "(X)" card. The notepad's sell line is red only at 0.

## Fix: Goods falling behind the shop counter

Source: `src/Game/Shops/FixShopCounter.cs`, `src/Game/Shops/FixShopCounter.Patch.cs`.

Game behavior behind the mod Fix: Goods falling behind the shop counter (`ShopCounterFix`), from the code and the scene data of game 1.0.

- A trade at the market's till (`Shop`) moves each good of the held basket, and the good in hand, along the path `Shop/path1` to `path3` onto the counter and gives it a rigidbody there (`PlaceObjectIntoShoppingBag`, `PlaceObjectIntoShoppingBagConvertToMoney`); the goods lie loose on the counter top in a pile. Cancelling with the lever returns unpaid goods to their shelves and drops the player's own goods in front of the counter.
- The counter (`HUB_Market/Cube_1111`, 10.8 × 2.8 units) is open towards the shop lady (`Shop.shopCharacter`). A good that rolls or is pushed off its back edge falls behind the counter, where the player cannot go.
- Every market prefab (one per country: `Market_CSFR`, `Market_HUN`, `Market_YUGO`, `Market_BUL`, `Market_TURK`) holds the same `HUB_Market` with this counter, turned with the building.
- With the fix, `FixShopCounter.Build` (prefix of `Shop.Start`, so once per market when the town spawns) adds an invisible box collider as a child of the counter: in the counter's own frame from its mesh bounds, on the side towards the shop lady, along the whole counter, 1.5 units high above the top and 0.1 units thick, on the counter's layer. It has no renderer and is named `NorasJalopyMods.CounterWall`. The log names each wall with its position (`Shop counter: wall behind the counter of …`).
