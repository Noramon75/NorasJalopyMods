# Economy

Mods of the money and prices (`src/Game/Economy`): Money with cents, Fuel price by economy, Part prices by economy, Trade prices narrower, Economy changes on Mondays, Laika fan, Money never runs out, Fix: Money after quick purchases, and Fix: Country trade statistics counted twice. Facts are derived from the code and the scene data of game 1.0. The other money mods: Shops buy every good ([shops.md](shops.md#shops-buy-every-good)) and Motel guests give money ([motel.md](motel.md#motel-guests-give-money)). The prices of the trade goods per country and economy state: [trade-prices.md](../trade-prices.md).

## Money never runs out

Source: `src/Game/Economy/CheatInfiniteMoney.cs`, `src/Game/Economy/CheatInfiniteMoney.Patch.cs`.

- The wallet (`Wallet.totalWealth`, an integer) changes only through `Wallet.ChangeMoneyPart2`, which adds `incomingFunds`: buying, selling, fines, picked-up cash, and loading a save.
- Money never runs out makes the result always 10000, which the next save stores. Shops buy from you only up to their own cash (`Shop.shopCash`, 200–600).

## Money with cents

Source: `src/Game/Economy/EcoMoneyCents.cs`, `src/Game/Economy/EcoMoneyCents.Rules.cs` (the arithmetic), `src/Game/Economy/EcoMoneyCents.Patch.cs`.

Game facts:

- The wallet is the integer `Wallet.totalWealth` (`Director.totalWealth` is a copy), saved as the integer `moneyAmount` in `mainMenu.SaveData` and loaded in `mainMenu.LoadPlayerDetails`, which runs at every start of the game scene.
- Prices are floats; the trade goods are rounded to 0.1 ([trade-prices.md](../trade-prices.md)), other items can be finer, so the mod keeps cents. The game loses every fraction in two places only, both `incomingFunds = (int)((float)incomingFunds - price)`: the shop basket (`Shop`'s checkout coroutine; the price is the net of the bought and the sold goods and can be negative) and the Laika catalogue order (`EngineComponentsCataloguePage.PurchaseGo`). The cast truncates towards zero, so a purchase costs up to 0.9 less and a sale pays up to 0.9 less than the prices say.
- The affordability checks of the shop and the catalogue page compare `(float)totalWealth` with the price. Motel rooms, home storage, and border fines have whole-number prices and change `totalWealth` directly; they need no cents.
- The wallet note's text (`Wallet.ChangeMoneyPart2`, the `TextMesh` `moneyText`) is `totalWealth.ToString()` in every branch; the branches below 5 only differ in how many extra notes they show. At 0 the game hides the note. Below 0 no branch sets the text, so the note keeps the last amount it showed, with the extra notes of that amount.

Behavior:

- `totalWealth` stays the whole part of the wallet. The mod keeps the cents (0 to 99) beside it. At the two places above, the price is rounded to cents and the wallet pays exactly: the cents are carried across the unit boundary in both directions, and only the whole units go into `incomingFunds`. A purchase costs its price, a sale pays its price, and a net payout of a cent crossing a unit adds one unit. The new cents take effect together with the whole units, when `Wallet.ChangeMoneyPart2` adds `incomingFunds` after the wallet note's 0.75 s animation; until then the checks and a save see the old amount.
- The affordability checks count whole units plus cents, plus a tolerance of 0.004 (below half a cent, the rounding of a payment) so that float noise in a summed price cannot refuse a purchase the wallet covers.
- The wallet note shows the amount with two decimals and a point, whatever the system language (`123.45`), in a text a quarter smaller than the game's (`TextMesh.characterSize` times 0.75), so the longer amount stays on the note. With 0 units and some cents the note stays visible (`0.05`), where the game hides it.
- Below 0 (a debt, which Hard mode's border fines can cause) the amount is the whole part plus the cents, as the payments give it: the whole part -7 with 50 cents is -6.50. The note shows it without a minus sign (`6.50`, the texture already carries a small struck-through "1" in front) in red on one note (the colour of the text's material, `_Color`, which the note's font uses instead of the text's vertex colour; the game's colour again at 0 and above), where the game would leave the last positive amount on it.
- Other changes of the wallet (rooms, storage, fines, found cash) change the whole part and leave the cents.
- Save: `moneyAmount` stays the whole part, so a save loads without the mod and loses only the cents. The cents are stored in the key `norasMoneyInCents` as the whole amount in cents (units times 100 plus cents, negative for a debt: -650 for -6.50). Loading uses the value only when its whole part (rounded down) equals the loaded `moneyAmount`; a value left from a save made while the mod was off, or a new game, gives 0 cents. Saving with the mod off removes the key.
- The cents exist only while the mod is on: with it off, every hook sets them to 0 and acts like the game (no cents, no decimals); switching it on again starts at 0 cents.
- Not combinable with Money never runs out, which sets the wallet to a fixed whole amount.

Patch sites (game 1.0): the `sub` of the two truncating payments (2); every `(float)wallet.totalWealth` in `Shop`, `EngineComponentsCataloguePage`, and their coroutine types (11); the call of `ReturnMoney` at the end of `Wallet.ChangeMoneyPart2` (1), where `EcoMoneyCents.Show` sets the text and calls it; the `ES2.Save<int>` of `moneyAmount` (1); the call of `Wallet.UpdateWealth` at the end of `LoadPlayerDetails` (1).

## Price step per country and economy state

Source: `src/Game/Economy/HelperEconomyStep.Rules.cs`, shared by Fuel price by economy and Part prices by economy.

- In the game fuel and the Laika catalogue cost the same in every country and economy state ([economy-states.md](../economy-states.md)). The two mods give each country a price step from 1 (cheapest) to 6 (dearest) per state of the trip (`RouteGenerator.economyState`, 1 to 6). The game rolls states 1 to 5; state 6 occurs only with [Fix: Economy state 6 never rolled](world.md#fix-economy-state-6-never-rolled).
- The step is 6 minus the country's alcohol tier in that state: the state in which alcohol is plentiful there (tier 5) is step 1, the state in which the country only buys alcohol (tier 0) is step 6. Over the six states each country has every alcohol tier once, so every country has each step in exactly one state.

| Country | State 1 | State 2 | State 3 | State 4 | State 5 | State 6 |
|---|---:|---:|---:|---:|---:|---:|
| Germany | 4 | 3 | 5 | 1 | 6 | 2 |
| Czechoslovakia | 5 | 4 | 6 | 2 | 1 | 3 |
| Hungary | 6 | 5 | 1 | 3 | 2 | 4 |
| Yugoslavia | 1 | 6 | 2 | 4 | 3 | 5 |
| Bulgaria | 2 | 1 | 3 | 5 | 4 | 6 |
| Turkey | 3 | 2 | 4 | 6 | 5 | 1 |

| Step | 1 | 2 | 3 | 4 | 5 | 6 |
|---|---:|---:|---:|---:|---:|---:|
| Fuel per litre | 0.50 | 0.75 | 1.00 | 1.25 | 1.50 | 1.75 |
| Factor on the catalogue price of parts and extras | 0.8 | 0.9 | 1.0 | 1.15 | 1.4 | 1.75 |

- A country or state outside these (none occurs in the game) counts as the game's price.

## Fuel price by economy

Source: `src/Game/Economy/EcoFuelPrice.cs`, `src/Game/Economy/EcoFuelPrice.Patch.cs`; the step in `src/Game/Economy/HelperEconomyStep.Rules.cs`. How the pump works in the game: [shops.md](shops.md#the-fuel-pump).

- Key `FuelPrice`. Requires Money with cents, which carries the cents of the bill into the wallet.
- The price per litre is the step's ([table above](#price-step-per-country-and-economy-state)) of the pump's country, `Store.countryCode` of its store (the town's country, or on the road the country the shop's route lies in, `Store.SetValues`), in the trip's economy state.
- At every litre the pump counts, `Shop.totalPrice` grows by that price instead of 1, and the till shows the total with two decimals (`05.50`, `37.75`, a leading zero below 10 as in the till's own `00.00`).
- The pump's price wheels show the fuel amount of the bill with cents: the litres billed since the till was last cleared (`fuelWatcher` - 1) times the price, tens, units, tenths, and hundredths; the game's `FuelPriceUpdate` is skipped. Each wheel turns forward to its digit with the game's tween (a tenth of a turn per digit, 0.5 s). The mod keeps the digit of each wheel; at the first litre of a new bill the wheels the till has set back to 0 count as 0, and a market's tens, tenths, and hundredths wheels, which the till leaves, turn on from their digit. The amount goes up to 99.99 and then starts at 0 again. The litre wheels stay the game's.
- The pump stops when the money would not cover another litre: the test `fuelWatcher == money` compares the litre counter with the litres the money (with its cents) covers at that price, so, as in the game, one litre's price stays spare. With less money than one litre the pump stops at once.
- The event log's line about the fuel bought uses the price per litre instead of the game's `Shop.fuelPrice` of 0.
- The price board above every petrol station and market (`PetrolStationSignage_01`, a child of the object with the `Store`) shows the price per litre in the board's own format (`00,50`, `01,25`, `02,00`). In the game its TextMeshPro texts are fixed in the scene data: the country's words ("PREIS MARK LITER", "CIJENA MARK LITRA", "Litre fiyat", …) and the price `01,00`, the same in every country. A component on the `RouteGenerator` object (`FuelPriceBoards`, attached from `SceneStart.Attach`, no patch site of its own) sets the price text of every board in the scene once a second, so a store spawned with the route or a new economy state shows up within a second; with the mod off the board gets its own text back.
- [Hard mode](world.md#hard-mode) requires the mod and adds 0.25 (Hard) or 0.75 (Hard+) per litre to every step (`BigHardModeRules.FuelSurcharge`): 0.75 to 2.00 and 1.25 to 2.50. The till, the wheels, the board, and the pump's stop use that price.
- With the mod off every hook gives the game's value: 1 per litre, the till's `.00` text, the game's wheels, the board's `01,00`, and the game's stop test.
- When goods are added at the counter after the fuel, the till's text is the game's again (`Shop.PlaceObjectIntoShoppingBag` and `PlaceObjectIntoShoppingBagConvertToMoney`), which writes a `0` after a total with two decimals (`01.250`).

Patch sites (game 1.0): in `RefuelLogic.Update` the `1` added to `Shop.totalPrice` (2), the till's text (2), and the money in the stop test (2), each once for a petrol can and once for the car; a prefix on `RefuelLogic.FuelPriceUpdate` (1); the read of `Shop.fuelPrice` in the `Payed` coroutine (1).

## Part prices by economy

Source: `src/Game/Economy/EcoPartPrices.cs`, `src/Game/Economy/EcoPartPrices.Patch.cs`; the step in `src/Game/Economy/HelperEconomyStep.Rules.cs`. How the catalogue reads its prices: [laika-dealer.md](laika-dealer.md#the-game).

- Key `PartPrices`. Requires Money with cents.
- Every price the Laika catalogue shows, adds up, checks against the wallet, and charges goes through the mod: for engine parts and extras it is the catalogue price (`ObjectPickup.buyValue` of the offered prefab) times the factor of the step ([table above](#price-step-per-country-and-economy-state)) of the shop's country in the trip's economy state, rounded to a whole number (halves up) and at least 1. Paints, pearl paints, and decals (the page's paint and decal lists, or an item with a `PaintCan`) keep their price.
- The shop's country: a Laika shop in a town belongs to the town (`Hub_CitySpawn.countryHUBCode`, Dresden 1 to Istanbul 6, town k in country k - 1); the shops in Berlin and in the start area have no town and count as Germany.
- `buyValue` itself is not changed, so a delivered part keeps the game's values (its sell value, the notepad's price rating). The extra slots that Laika shops stock all extras and Extras cannot be bought twice fill show the same price.
- The factor is computed in one place (`EcoPartPrices.Factor`), where the Laika fan's factor ([below](#laika-fan)) multiplies before the rounding; with Part prices by economy off only that factor applies.
- With the mod off the factor is 1 and every price is the game's.

Patch sites (game 1.0): every read of `ObjectPickup.buyValue` in `EngineComponentsCataloguePage` (40: the slots of the extras and paints pages, the three methods that add to the shopping list) and in `CataloguePagePurchaseRelay.UpdateState` (1, the price of an engine part's slot).

## Laika fan

Source: `src/Game/Economy/EcoLaikaFan.cs`, `src/Game/Economy/EcoLaikaFan.Rules.cs` (value, offer, factor, sales file), the speech bubble `src/Game/Shared/Speech/SpeechBubble.cs`. The catalogue's prices: [Part prices by economy](#part-prices-by-economy).

Game facts:

- The installed parts are the fields `installedEngine`, `installedIgnitionCoil`, `installedFuelTank`, `installedCarburettor`, `installedAirFilter`, `waterTankObj`, and `installedBattery` of `CarPerformance`; each part's `EngineComponent.loadID` is its index in the car's catalogue of that part, the number the save keeps. Index 1 is the starter part a new game fits.
- A part's sell value (`ObjectPickup.sellValue`, set when its price is shown) is the prefab's sell value (`originalSellValue`) by condition: 0 when broken, 34 % below 34 % of its durability, 67 % between 34 % and 67 %, else the full value, rounded with `Mathf.Round`.
- The fitted extras are flags of `ExtraUpgrades` (`roofRackInstalled`, `bullBarInstalled`, `mudGuardsInstalled`, `dashUIInstalled`, `lightRackInstalled`, `toolRackInstalled` with `toolRackLevel` 1 to 3) and the replacement door, `CarPerformance.carDoorRepaired`. The tool rack is bought level by level: for a fitted rack the catalogue offers the next level (`prefabExtrasUpgradeLvls`).
- The uncle's question before the journey (`Scene1_Logic.StandardUncleIntroduction`, within 5 units of him) is the panel `mainMenu.pauseUI[15]` (`UI Root/UncleStuff`: the label `Restart` and the buttons `Accept` and `Back`, whose `UIButton` calls `UncleJoinJourney` or `UncleDontJoinJourney`). While it is open the game stands (`Time.timeScale` 0, both `MouseLook` off, the cursor free, `mainMenu.restrictPause`); after a no he asks again only when the player has been more than 6.5 units away.
- `mainMenu.SaveData(0)` is the night's save: money, car, inventories of boot, roof rack, and home storage (with the night's roll for stolen goods), and at home `routeLevel` 0. Loading the game scene at home wakes the player in the bed in Berlin; the eyelids (`mainMenu.topEyeLid`, `bottomEyeLid`) are what the game closes before a reload (`mainMenu.RestartDemo`).
- The home cabinets hold a full starter set at every load of the start area ([home.md](home.md#the-home-cabinets)).
- The traffic cars' driver (`NPCDriver_01` in the AI car prefabs `RouteGenerator.aiCarPrefabs`, scale 2.2 in the car) and the Laika shopkeeper (`Laika_Driver_02`) have the same skeleton: the same bone names and bind rotations, the driver's bones at half the length. The driver's controllers (`LadaDriver`, `YugoDriver`) know only the seated pose; the shopkeeper's controller `MaleNPC` stands while `driving` is false (`LaikaBuilding.Start`), leaning with crossed arms and crossed legs, one foot raised. Its clips are Generic and write the bones' local positions as well, so on the driver's skeleton they would double every bone's length.

The mod:

- Key `LaikaFan`. Needs no other mod: the offer and the catalogue's prices are whole numbers.
- While the mod is on and the uncle's story is over (`UncleLogic.uncleGoneForever`, as for [Laika shop in Berlin](home.md#laika-shop-in-berlin)), the fan stands in the start area nearest the player at route level 0 or 1 (a root with `HomeLogic`: the scene's own or the one spawned when the player drives home, which the game makes `RouteGenerator.startingEnvironment` only at the next sleep there) left of the Laika shop seen from the street, in front of the two bins, on the ground below that spot, looking at the shop front. He has a capsule on the Default layer (4.5 units high, radius 1). With the mod off or before the story's end he is removed.
- His figure is the traffic driver at his size in the cars, in the shopkeeper's standing pose: a hidden copy of the shopkeeper plays `MaleNPC` (culling mode AlwaysAnimate, since it has no visible renderer), and after the Animator each frame the driver's bones take the rotation of the shopkeeper's bone of the same name and its local position at half length. Pelvis and legs keep the driver's stored pose (straight legs), the upper back takes the shopkeeper's rotation in world space, so the arms stay crossed; then the body is moved so that the lower ankle is as high as in the stored pose, with both feet on the ground.
- When the player walks within 5 units on foot, outside the pause menu and with no other line open (`DragRigidbody.inputRestrict`), he values the car and, with an offer above 0, says in the game's speech bubble (name "Laika-Fan (Lv. n)": his level, 1 before the first sale and one more per sale): "Nice Laika 601! Do you want to sell it? I'll pay {offer}." The typed line shows the game's click icon and waits for the click as every speaker's line does (`Fire1` or the two dialog keys of the key binding page, `mainMenu.assignedInputStrings` 16 and 17; [Dialogs continue by themselves](dialogs.md#dialogs-continue-by-themselves) continues it as well). After the click a clone of the uncle's question opens with "Sell Laika for {offer}? Cargo is lost and you get a new one." and the buttons Yes and No and stops the game as the uncle's does. With Dialogs hidden for the Laika dealer ([dialogs.md](dialogs.md#dialogs-hidden)) the line is left out and the question opens at once. After either answer, or with no offer, he asks again only once the player has been more than 6.5 units away.
- The value: every installed part at its sell value by condition (the starter part, index 1, counts 0), plus every fitted extra at its catalogue price (`ObjectPickup.buyValue` of the catalogue prefab, found in the catalogue pages in memory: `ExtraComponent.componentID` 0 to 4, the tool rack's levels up to the fitted one, the replacement door's `FixDoorScript.isReplacementDoor`), without the economy step and without the fan's factor. The permanent upgrades of [Restart story](uncle.md#restart-story) do not count (of the tool rack only the levels above the owned one), since they are back on the car after the reload. Tyres, fuel, water, paint, and cargo never count. The offer is half of the value, rounded down; with nothing but starter parts and no extras it is 0 and he does not ask.
- Yes sells. The eyelids close in a second with the game's loading text; then the offer is added to the wallet, every item in the boot and on the roof rack is removed (places of every size and the wheel holders, `Cargo`), and the game saves as at night (`mainMenu.SaveData(0)`), so the save holds the payment and no cargo. After the save the car's keys are rewritten to a fresh Laika (`EcoLaikaFanRules.ResetKeys`): the seven part slots and the four wheels empty (ID 0, their condition, original flag, fuel, water, charge, and compound keys deleted), every extra's keys deleted (as the game saves an unfitted one), `doorFitted` true and `carDoorRepaired` false (the right door fitted and dented, as before its repair), and `trabbiPaint.txt` and `customDecal` deleted (the game's paint, no sticker), as a new game leaves them. The sale is counted and the scene loaded again: the player wakes at home, the car stands empty, and the starter parts and tyres to rebuild it are the game's own in the home cabinets. Money, odometer, statistics, story, and achievement keys are not touched; a car rebuilt from the starter parts counts as original again.
- If the save fails, the payment is taken back, nothing is reset, and the eyes open again.
- Every sale raises the catalogue's factor on parts and extras by 50 % (`EcoPartPrices.Factor`; 150 % after the first sale, 200 % after the second); paints and decals keep their price. The number of sales is kept in `%APPDATA%\NorasJalopyMods\laikafan.txt` (`sales=<n>`), outside the game's save, so it outlasts a new game; only Restart story sets it back; with the mod off the factor is 1.
- Odometer, statistics, and achievements are left alone.

## Trade prices narrower

Source: `src/Game/Economy/EcoNarrowTrade.cs`, `src/Game/Economy/EcoNarrowTrade.Rules.cs` (the range arithmetic), `src/Game/Economy/EcoNarrowTrade.Patch.cs`. How the game prices trade goods: [trade-prices.md](../trade-prices.md).

Game facts:

- Every market and petrol station (`Store`) draws one base price per trade good when it is spawned, `Random.Range(lo, hi)` from the good's base range (`Store.RandomizeBasePrices`). Its buy and sell prices are that base price times the factors of the good's tier in the store's country and economy state (`Store.Set<Country>Values`), rounded to 0.1 (`Store.PriceRounding`). The goods on the shelves, the goods in the car (`ObjectPickup.SetPriceTag`, `CarLogic.UpdateBootPrices`), and what the counter pays for a sold good all take their prices from these arrays.
- So the buy and sell range of a good in a country, state, and tier is its base range times the tier's factor.

Behavior:

- Key `NarrowTrade`. Requires Money with cents.
- Each end of the base range moves 20 % of the range towards its middle, so the draw keeps the middle 60 % of the range. Because every buy and sell price is the base price times a factor, every buy and sell range of every good, country, economy state, and tier narrows in the same way around its middle.

| Good | Base range | Narrowed |
|---|---|---|
| Alcohol | 40 – 55 | 43 – 52 |
| Pharmaceuticals | 15 – 20 | 16 – 19 |
| Coffee | 1.5 – 3 | 1.8 – 2.7 |
| Textiles | 0.5 – 1.25 | 0.65 – 1.1 |
| Tobacco | 10 – 15 | 11 – 14 |
| Meat | 3 – 5.5 | 3.5 – 5 |

- The mod only narrows the draw: the tiers, their factors, the anomalies of the price tables, and the game's rounding to 0.1 stay as they are. The draw is still one `Random.Range` call per good, so the random numbers the game draws afterwards are the same with the mod on or off.
- A store keeps the prices it drew; a change of the mod acts on stores spawned afterwards.
- Price ratings ([items.md](items.md#rating)) rate against the narrowed ranges and show their averages while the mod is on.
- [Hard mode](world.md#hard-mode) switches the mod on with its own share: each end moves 20 % (Hard) or 25 % (Hard+) of the range towards the middle (`BigHardMode.TradeShare`).
- With the mod off the draw is the game's.

Patch sites (game 1.0): the six `Random.Range(float, float)` calls of `Store.RandomizeBasePrices` (6).

## Economy changes on Mondays

Source: `src/Game/Economy/EcoMondayEconomy.cs`, `src/Game/Economy/EcoMondayEconomy.Rules.cs` (the new state), `src/Game/Economy/EcoMondayEconomy.Patch.cs`; the Monday rule is `QolWeekdaysRules.IsMonday` (`src/Game/World/QolWeekdays.Rules.cs`, [Weekdays](world.md#weekdays)).

Game facts:

- The trip's economy state (`RouteGenerator.economyState`, 1 to 5; 1 to 6 with [Fix: Economy state 6 never rolled](world.md#fix-economy-state-6-never-rolled)) is rolled by `RouteGenerator.GenerateMarketEconomies`. The start coroutine of `RouteGenerator` (every start of the game scene) loads the saved `economyState` when the save holds it and the route level is not 0, and rolls otherwise: a new game (`MainMenuClickers` deletes the key), coming home from a trip (the scene reloads at home), and loading a save made at home give a new state ([world.md](world.md#region-and-economy)).
- The game counts a day (`Director.daysPassed + 1`) at two places: the night in a bed (`BedLogic.Trigger`, in a motel and at home), which ends with a save (`mainMenu.SaveData(0)`), and `mainMenu.ReloadLevel1`, which saves at home (`SaveAndReturnHome`, `SaveData(3)`) and reloads the scene there; it is started only by `mainMenu.RestartDemo` (from a travel book entry, `MapRelay` entry 6). The pause menu's "Return home" calls `SaveAndReturnHome` itself: it saves at home and reloads without counting a day. `SaveData` writes `daysPassed` and `economyState` together.
- Shops take the state when they are spawned (`Store.Set<Country>Values`); a shop that stands keeps its prices.

Behavior:

- Key `MondayEconomy`.
- A saved state is always loaded, also at home: the route level the start coroutine checks reads as not 0 while the mod is on. A new game has no saved state and rolls as in the game.
- When a day is counted and the new day is a Monday (day 1, 8, 15, …; day 1 is a Monday as in Weekdays), the mod rolls the state anew: one of the four states other than the old one, each equally likely (`EcoMondayEconomyRules`, `src/Game/Economy/EcoMondayEconomy.Rules.cs`), set as `GenerateMarketEconomies` sets its draw (the number and the state's `EconomyState1..5`). Both places save right afterwards, so the new day and the new state are saved together, and loading that save keeps them; a save from before the night has the old day and the old state, and the next Monday rolls again.
- Shops spawned after the roll (the next leg, the next town) use the new state; shops that already stand keep their prices.
- [Hard mode](world.md#hard-mode) runs the same mechanism with its own period instead of the Mondays: a change day is day 1 and then every 5 days (Hard) or every 4 days (Hard+) (`BigHardMode.RotationDays`, `EcoMondayEconomyRules.IsChangeDay`), whether or not the mod's own switch is on.
- With the mod off the game rolls as described above.

Patch sites (game 1.0): in the start coroutine of `RouteGenerator`, the read of `routeLevel` in `ES2.Exists("economyState") && routeLevel != 0` is followed by `EcoMondayEconomy.LoadLevel` (1); in `BedLogic.Trigger` and `mainMenu.ReloadLevel1`, the new value of `daysPassed + 1` passes `EcoMondayEconomy.NewDay` before it is stored (2).

## Fix: Returning home takes no time

Source: `src/Game/Economy/FixReturnHome.cs`, `src/Game/Economy/FixReturnHome.Rules.cs`, `src/Game/Economy/FixReturnHome.Patch.cs`, `src/Game/Economy/FixReturnHome.Info.cs`.

One of the bundled fixes (Fix > Economy, items, and motel), key `ReturnHomeFix`. Game behavior behind it, from the code of game 1.0:

- The pause menu's "Return home" calls `mainMenu.SaveAndReturnHome`: `SaveData(3)` (which saves `daysPassed` and `economyState` with everything else, then `routeLevel` 0 and deletes `hubSpawn.txt`), the reset of the There-and-back achievement progress, and a reload of the game scene at home. No day is counted, so the day counter stays and nothing that follows it (the weekday, [Economy changes on Mondays](#economy-changes-on-mondays), Hard mode's rotation) moves, however far the player had come.
- The game's own economy roll happens at every start of the game scene at home (see above); only with Economy changes on Mondays or Hard mode, which keep the saved state at home, does the economy depend on the day counter alone.
- `RouteGenerator.routeLevel` is the town a leg starts from; the leg goes to `routeLevel + 1` on the way out and `routeLevel - 1` on the way home (`drivingTowardsHome`, [route.md](route.md)).

With the fix:

- A prefix of `SaveAndReturnHome` adds days to `Director.daysPassed`: half a day per town from Berlin, rounded up (`FixReturnHomeRules`): Berlin 0, Dresden and Sturovo 1, Letenye and Dubrovnik 2, Malko Tarnovo and Istanbul 3. The town counts where the player is: the area of a spawned town or of home (`QolInfoText.TownArea`, as the Region line of World info) that holds the player; on the road between two towns the destination of the leg counts.
- Each added day passes `EcoMondayEconomy.NewDay` as a night does, one value at a time, so every change day among them (Mondays with Economy changes on Mondays, every few days with Hard mode) rolls the state; `SaveData(3)` saves days and state together right afterwards. With both off nothing rolls, as for a night, and the game's own roll at home applies.
- `mainMenu.ReloadLevel1` (started by `RestartDemo`) counts its own day and calls `SaveAndReturnHome`; a prefix of `RestartDemo` sets a flag so that call adds nothing.

Patch sites (game 1.0): prefix `FixReturnHome.Home(this)` in `mainMenu.SaveAndReturnHome` and prefix `FixReturnHome.Restart(this)` in `mainMenu.RestartDemo` (2).

## Fix: Money after quick purchases

Source: `src/Game/Economy/FixWalletDelay.cs`, `src/Game/Economy/FixWalletDelay.Patch.cs`.

Game behavior behind the mod Fix: Money after quick purchases (`WalletDelayFix`), from the code of game 1.0.

- A payment changes the wallet in two steps. The shop's checkout, the Laika catalogue, the home storage clipboard, and the motel write the price into `Wallet.incomingFunds` and call `Wallet.UpdateWealth`, which calls `Wallet.ChangeMoney`. That moves the wallet note away in a 0.75 s tween, and only when the tween has ended does `Wallet.ChangeMoneyPart2` add `incomingFunds` to `totalWealth` (and copy it to `Director.totalWealth`, which the fuel pump reads).
- Every affordability check reads `totalWealth`. For 0.75 s after a payment it still holds the money that is already spent, so a second purchase in that time is allowed against it, and both together can take the wallet below zero.
- With the fix, `FixWalletDelay.Settle` runs at the start of `ChangeMoney`: it adds `incomingFunds` to `totalWealth`, sets `incomingFunds` to 0, and copies the sum to `Director.totalWealth`, so the next check sees the payment. `ChangeMoneyPart2` then adds 0 and shows the note as before.
- With Money with cents the cents of a payment are taken over with the whole part (`EcoMoneyCents.Settle`), so the checks, which count whole units plus cents, see the new amount as a whole. Money never runs out sets the wallet to a fixed amount in `ChangeMoneyPart2`, so the fix leaves the adding to it while it is on.

## Fix: Country trade statistics counted twice

Source: `src/Game/Economy/FixTradeTracker.cs`, `src/Game/Economy/FixTradeTracker.Patch.cs`.

Game behavior behind the mod Fix: Country trade statistics counted twice (`TradeTrackerFix`), from the code of game 1.0.

- `Shop.CheckAchievements` runs after every sale (`totalPrice` below 0). It adds the value of the sale to the trade statistic of the shop's country (`Director.gerGoodTracker`, `csfrGoodTracker`, `hunGoodTracker`, `yugoGoodTracker`, `bulGoodTracker`, `turkGoodTracker`; saved, shown on the statistics board per country and as the total). When the Steam object exists, a second block sends the value to it (`UpdateGerGoodsTracking` and the others) and, for the countries 1 to 5 but not Germany, adds the value to the same statistic once more.
- Those five statistics therefore grow by twice the turnover; Germany's by the turnover. The Steam script keeps its own value (it takes the value of the single sale, `UpdateCsfrGoodsTracking` assigns it) and never reads these statistics, so the trade achievements are not affected.
- With the fix, the `add` of that second update goes through `FixTradeTracker.Add`, which returns the statistic unchanged. The message to the Steam object is as in the game.
