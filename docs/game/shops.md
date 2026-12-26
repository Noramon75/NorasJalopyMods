# Shops

Mods of the markets and petrol stations (`src/Game/Shops`): the shop stock switches (Tyres, Petrol cans, Engine repair kits, Tyre repair kits, Water, Oil, and Trade goods in shops), Shops buy every good, Fix: Goods falling behind the shop counter, Fix: Goods stuck on the shelf after the reset lever, Fix: Shop gate after paying or returning goods, and Fix: Shop cash for bulk sales. Derived from the code and the scene data of game 1.0. The Laika dealer is in [laika-dealer.md](laika-dealer.md). The fuel pump is described below; its price per litre is changed by Fuel price by economy ([economy.md](economy.md#fuel-price-by-economy)).

## Shop stock

Source: `src/Game/Shops/QolShopPetrolCans.cs`, `QolShopRepairKits.cs`, `QolShopTyreRepairKits.cs`, `QolShopWater.cs`, `QolShopOil.cs`, `QolShopTradeGoods.cs` with their `.Patch.cs`, the shared patch sites in `src/Game/Shops/HelperShopStock.Patch.cs`, and the count rule in `src/Game/Shops/HelperShop.Rules.cs`; the tyres in [Tyres in shops](#tyres-in-shops).

- A shop (`Store`, markets and petrol stations) stocks itself once at its start. Each kind has its own method, a prefab array, and a list of places: `SpawnGasCans` (`gasCanSpawnLocs`), `SpawnRepairKits` (`repairKitSpawnLocs`), `SpawnTyreRepairKits` (`tyreRepairKitSpawnLocs`), `SpawnWater` (`waterSpawnLocs`), `SpawnOils` (`oilSpawnLocs`). Each method rolls the count once before its loop, then for every item a prefab and a free place. The count roll is `Random.Range(0, places + 1)` for petrol cans and both repair kits, `Random.Range(waterMin, waterMax)` for water, and `Random.Range(oilMin, oilMax)` for oil (limits set per shop).
- The trade goods (`SpawnSupplies`): six goods (alcohol, coffee, tobacco, textiles, meat, pharmaceuticals), each with its list of places `supplySpawnLocs1..6` and a tier `supplyCatalogueState` set by the country and the economy. Tier 0 is the good without stock (the banned good, marked by the "(X)" card, see below): it gets no roll and no goods. Tiers 1 to 5 roll `(int)Random.Range(0f, places * share)` with a share of 25 %, 50 %, 75 %, 75 %, and 100 %; so the roll never reaches every place.
- Each switch has three positions (`HelperShopRules.Stock`): game keeps the roll; at least 1 keeps it but makes it at least one where the shop has a place for that kind, and never more than the places; full fills every place of that kind. The roll is replaced by the mod's `Count`, which makes the game's roll in every position (so the random numbers drawn stay the game's) and then applies the position. Trade goods in shops is one switch for all six goods; the good without stock stays empty in every position, and the tier's prices and shelf cards stay as they are. The game sets each good's prices through `supplyNumbers` but its count through the shelf's own tier, so a good can be put out with buy price 0, which the till charges as 0; such a good keeps the game's count in every position.
- A kind without places in a shop gets nothing in every position.
- [Hard mode](world.md#hard-mode) replaces the setting of these mods (it locks them off): a kind of petrol cans, engine repair kits, tyre repair kits, water, or oil gets 1 or 2 items in Hard; in Hard+ the count depends on the kind and on whether the shop is a petrol station (`BigHardModeRules.StockRange`, [values](../difficulties.md#economy-and-shops)); never more than the shop has places for (`BigHardMode.ShopStock`; the game's roll is still made, so the random numbers stay the game's), and each trade good 75 % (Hard) or 50 % (Hard+) of the count the game rolls, rounded down (`BigHardModeRules.TradeGoods`); a good the game sets out for free keeps its count.

## Tyres in shops

Source: `src/Game/Shops/QolShopTyres.cs`, `src/Game/Shops/QolShopTyres.Patch.cs`, `src/Game/Shops/HelperShop.Rules.cs`.

- A shop (`Store`, markets and petrol stations) has three prefab arrays and three lists of places: `onRoadTyre`, `wetTyre`, `offRoadTyre` with `...SpawnLocs`. The prefabs are named `Road_Tyre_1..3`, `Wet_Tyre_1..3`, `off_Tyre_1..3`; the suffix is the hardness: 1 has the most grip (road 450, wet 350, off-road 350) and costs 20, 2 costs 25, 3 has the least grip and costs 30; durability is 3 for all. The array order is not always 1, 2, 3 (Market_BUL's wet tyres are 1, 3, 2), and the CSFR petrol station has a single road tyre model.
- `Store.SpawnOffRoadTyres`, `SpawnOnRoadTyres`, and `SpawnWetTyres` (once per shop at its start) copy the arrays into lists and roll `Random.Range` three times: the count (`Random.Range(0, places + 1)` per kind), a prefab index for every tyre, and a free place. Nothing else reads the prefab arrays.
- The count roll goes through `QolShopTyres.TyreCount` with the positions of the [shop stock](#shop-stock): game, at least 1 per kind the shop has places for, or full (every place). At game and at least 1 every tyre keeps the game's random prefab, so the hardness differs from tyre to tyre.
- Full also gives all tyres of a shop one hardness: a prefix on the three methods picks one hardness per shop (random 1 to 3, once per shop, the same for all three kinds) and sets the array to that one prefab; the index roll then always finds it. The prefab comes from the shop's own array or, when the shop lacks it, from a table of all hardnesses seen in any shop (`Resources.FindObjectsOfTypeAll(typeof(Store))` plus the shop itself), so CSFR gets all three road models. A hardness no shop has leaves that shop's own array.
- While [Hard mode](world.md#hard-mode) is on, its rule replaces this mod's setting (Hard mode locks the mod off): the count per kind and the hardness follow the level and the kind of shop. A shop is a petrol station when its `Store` object's name starts with `PetrolStation` (`HelperShopRules.IsPetrolStation`; the prefab names are `PetrolStation`, `PetrolStation_CSFR` … and `Market`, `Market_CSFR` …), otherwise a town shop. Hard: a petrol station has 1 to 3 tyres per kind, a town shop 4 per kind (never more than the shop's places), all tyres of a shop of one hardness (the rule of full above). Hard+: a petrol station has no tyres, a town shop 4 per kind, all of one hardness.
- Key `ShopTyres`. The former key `FourTyresPerKind` (the mod was called Four tyres per kind) is still read (`src/Shared/Config/SettingsMigration.cs`), on as full and off as game, and the app writes the new one.

## Shops buy every good

Source: `src/Game/Shops/CheatShopsBuyEverything.cs`, `src/Game/Shops/CheatShopsBuyEverything.Patch.cs`, `src/Game/Shops/HelperShop.Rules.cs`; the shelf cards through the shared hook `src/Game/Shared/Hooks/StoreSpawnSupplies.cs`.

- A shop refuses a good when `ObjectPickup.sellValue == 0` (`Shop.Trigger` and `BulkTransaction`: it answers "we don't buy that", `NoneSellable`); the batch sale skips such goods and ends in `NoneSellable` when none is left. The player is paid `totalPrice`, which `PlaceObjectIntoShoppingBagConvertToMoney` reduces by each good's `sellValue`.
- The game sets the value to 0 for engine parts at condition 0 (`ObjectPickup.SetPriceTag`: condition 0 gives 0, below 34 % of the durability 34 % of `originalSellValue`, below 67 % 67 %, else 100 %) and for an empty water bottle (`WaterBottleLogic`); fuel cans (`PortableFuel`) range from 1 to 10. Trade goods get their value from the shop's catalogue and are not 0.
- Shops buy every good: every read of `sellValue` in `Shop`, in the notepad (`DragRigidbody`), and in the Director's log of sold goods goes through `CheatShopsBuyEverything.SellValue`, so the check, the liquidity check, the payout, and the notepad's sell line agree. A value above 0 stays the game's. At 0 the value is 34 % of `originalSellValue` (the game's lowest tier, rounded, at least 1) if that is above 0, else half the buy value. An item without any price (key, passport, wallet, map) stays at 0, so a shop still refuses it and nothing the game needs can be sold. The field itself is not changed, so the game's tiers, Repaired parts gain value, and the other readers of the field stay as they are. The notepad's sell line is red only at 0 and therefore not red for these goods.
- The shelf cards: `Store.SpawnSupplies` hangs one of four cards (`Store.saleSigns`) on a good's shelf sign by its tier (`supplyCatalogueState`): tier 0 (no stock) gets `saleSigns[0]`, named `BannedCard` in the scene data, the "(X)" shown to the player; tiers 3, 4, and 5 get `miniSaleCard`, `miniSaleCard`, and `SaleCard` (the "25 %" and "50 %" cards). With Shops buy every good or Goods never banned a postfix (`StoreSpawnSupplies.AfterSupplies`) hides the "(X)" card. The notepad's sell line is red only at 0.
- [Hard mode](world.md#hard-mode) passes every value above 0 through the same reads first (`BigHardModeRules.PartSellValue`): in Hard a shop pays half the game's value for a tyre (rounded to cents, at least 0.01), in Hard+ 1.00 for a tyre or engine part and nothing for empty containers, newspapers, and cups (`BigHardMode.Unsellable`); a value of 0 stays 0, so the shop still refuses that part (Hard mode locks Shops buy every good off).

## Fix: Goods falling behind the shop counter

Source: `src/Game/Shops/FixShopCounter.cs`, `src/Game/Shops/FixShopCounter.Patch.cs`.

Game behavior behind the mod Fix: Goods falling behind the shop counter (`ShopCounterFix`), from the code and the scene data of game 1.0.

- A trade at the market's till (`Shop`) moves each good of the held basket, and the good in hand, along the path `Shop/path1` to `path3` onto the counter and gives it a rigidbody there (`PlaceObjectIntoShoppingBag`, `PlaceObjectIntoShoppingBagConvertToMoney`); the goods lie loose on the counter top in a pile. Cancelling with the lever returns unpaid goods to their shelves and drops the player's own goods in front of the counter.
- The counter (`HUB_Market/Cube_1111`, 10.8 × 2.8 units) is open towards the shop lady (`Shop.shopCharacter`). A good that rolls or is pushed off its back edge falls behind the counter, where the player cannot go.
- Every market prefab (one per country: `Market_CSFR`, `Market_HUN`, `Market_YUGO`, `Market_BUL`, `Market_TURK`) holds the same `HUB_Market` with this counter, turned with the building.
- With the fix, `FixShopCounter.Build` (prefix of `Shop.Start`, so once per market when the town spawns) adds an invisible box collider as a child of the counter: in the counter's own frame from its mesh bounds, on the side towards the shop lady, along the whole counter, 1.5 units high above the top and 0.1 units thick, on the counter's layer. It has no renderer and is named `NorasJalopyMods.CounterWall`. The log names each wall with its position (`Shop counter: wall behind the counter of …`).

## Fix: Shop gate after paying or returning goods

Source: `src/Game/Shops/FixUnpaidGoods.cs`, `src/Game/Shops/FixUnpaidGoods.Patch.cs`.

Game behavior behind the mod Fix: Shop gate after paying or returning goods (`UnpaidGoodsFix`), from the code of game 1.0.

- A goods shop (`Store`) closes its gate (`GateClose`) when a customer takes a good from a shelf and enters the good in `Store.unPaidCatalogue` (`ObjectPickup.PickUp`, only while the third hand is free). `Store.GateCheck` opens the gate again only when every listed good is paid and in the cart and the cart and the total price are empty.
- Putting a good on the counter to pay (`Shop.Trigger`) or putting the goods of a basket there (`Shop.BulkTransaction`), and returning a good to its shelf (`ObjectPickup.ReturnToShelf`) remove the list's first entry (`RemoveAt(0)`), whichever good it is: the order of the list is the order of taking the goods, the order of paying is the player's.
- With two goods taken (list: first, second), paying or returning the second one removes the first one's entry. The list then holds the second good, which is paid or back on its shelf, and not the first one, which the player still carries unpaid: the gate opens once the second good is paid although the first is not, or stays shut over a good that is back on the shelf.
- With the fix, `FixUnpaidGoods.Remove` replaces the `RemoveAt(0)` in those seven places and removes the entry of the good being paid or returned (a good that is not in the list removes nothing).

## Fix: Goods stuck on the shelf after the reset lever

Source: `src/Game/Shops/FixReturnedGoods.cs`, `src/Game/Shops/FixReturnedGoods.Patch.cs`.

Game behavior behind the mod Fix: Goods stuck on the shelf after the reset lever (`ReturnedGoodsFix`), from the code of game 1.0.

- Taking a good switches its collider off (`ObjectPickup.PickUp`). Dropping an unpaid good switches it on again before `ObjectPickup.ReturnToShelf` puts the good back on its shelf.
- The reset lever and a wallet that cannot cover the sum call `Shop.ReturnAllToShelf`, which returns the goods in the hands with `ReturnToShelf` alone: the collider stays off, the player's aim goes through the good on the shelf, and it cannot be taken again. Goods on the counter are not affected (`Shop.PlaceObjectIntoShoppingBag` switches the collider on).
- For a good in the second or third hand `DragRigidbody.Swap2With1` or `Swap3With1` also starts `ObjectPickup.MoveToSlot1`, whose last part runs a frame later: it turns the good on the shelf and marks its drop-off points as if it were held.
- With the fix, `FixReturnedGoods.Returned` (postfix of `ReturnToShelf`) switches the collider on and releases the drop-off points, and does so again two frames later, with the good's place and rotation, unless it was taken in the meantime.

## Fix: Shop cash for bulk sales

Source: `src/Game/Shops/FixBulkSellCash.cs`, `src/Game/Shops/FixBulkSellCash.Patch.cs`.

Game behavior behind the mod Fix: Shop cash for bulk sales (`BulkSellCashFix`), from the code of game 1.0.

- A shop pays the player's sales from its cash (`Shop.shopCash`, 200 to 600, reduced by what it pays). Selling the contents of a basket at the counter (`Shop.BulkTransaction`, started by the click on the shopkeeper with a shop basket in the first hand) goes through the basket's slots in five groups by size: single slots (1x1x1), 2x2x1, 2x1x2, 2x2x2, and 2x2x3.
- Only the first group checks that the shop can pay the good (the good's sell value less the sum in the counter against `shopCash`) and answers with the shop's "insufficient funds" line when it cannot. The four groups of larger goods put the good on the counter without the check, so a basket of petrol cans, repair kits, or batteries is paid out whatever the shop has, and the shop's cash goes below zero.
- With the fix, `FixBulkSellCash.Short` runs in front of the selling code of each of those four groups with the same test; when the shop cannot pay, it does what the first group does (the "insufficient funds" dialog, the shop ready again), the good stays in the basket and the transaction ends.

## The fuel pump

Game behavior from the code and the scene data of game 1.0; Fuel price by economy ([economy.md](economy.md#fuel-price-by-economy)) builds on it.

- Every market and petrol station prefab (`Market`, `Market_CSFR` … `Market_TURK`, `PetrolStation`, `PetrolStation_CSFR` … `PetrolStation_TURK`) has one pump, `Pump_German`, with a handle (`FuelHandle`, script `RefuelLogic`) that belongs to the building's `Shop` and `Store`.
- While the player holds the handle to the car's filler or a petrol can, `RefuelLogic.Update` adds the frame time to `fuelUsed`, so one litre flows per second. Each time `fuelUsed` passes the litre counter `fuelWatcher` (1 after the till was cleared), the pump counts a litre: `fuelWatcher` + 1, `Shop.totalPrice` + 1, the till's text (`Shop.visualPrice`, a `TextMesh`) set to `totalPrice + ".00"`, and `FuelLitreUpdate` and `FuelPriceUpdate` turn the wheels. The bill is `Shop.totalPrice`, together with the shop's other goods, so a litre costs 1 in every country and economy state.
- The pump stops when the tank or the can is full, or when `fuelWatcher == (float)Director.totalWealth`: then the whole money less one litre is billed. At 0 money the test is never true.
- `Shop.fuelPrice` is 0 in every shop. It is read only for the event log's line about the fuel bought (`fuelUsed * fuelPrice` in the `Payed` coroutine), not for the bill.
- The pump's display has two rows of four digit wheels, the amount `priceObjs` (`PriceDial_1000`, `PriceDial_0100`, `PriceDial_0010`, `PriceDial_0001`) and the litres `litreObjs` (`LitreDial_…`): tens, units, tenths, and hundredths. A tenth of a turn about the wheel's local z axis (`iTween.RotateBy`, 0.5 s) moves a wheel by one digit. `FuelPriceUpdate` turns the units wheel by one digit at every litre and the tens wheel when `fuelUsed` passes 10, 20, and 30; its count of those tens steps (`fuelDigitTracker2`) is never reset, so the tens wheel moves at most three times per pump and scene. The tenths and hundredths never turn, so the amount shows as the litres with `.00`. The litre wheels work the same way (`FuelLitreUpdate`).
- No field or text of the pump holds a price per litre.
- Paying (`Payed`) and returning the goods with the lever (`ReturnAllToShelf`, which also takes the fuel billed back out of the tank and the cans) clear `totalPrice`, `fuelUsed`, and the till text (`00.00`), set `fuelWatcher` to 1, and set the wheels listed in `Shop.petrolCounters` and `petrolPriceCounters` back to 0. A petrol station lists all four wheels of each row, a market only the units wheel (`LitreDial_0100`, `PriceDial_0100`), so a market's tens wheels keep their digit.
