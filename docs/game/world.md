# World

Mods of the world around the car (`src/Game/World`): World info, Weekdays, Door icons, Doors open without a key, Scrapyard gate always works, Goods never banned, Stolen goods stay, Weather, Road, Time of day fixed, View distance doubled, "???", Fix: Home storage after a theft, Fix: Gate stops opening when hit, and Fix: Economy state 6 never rolled. Facts are derived from the code and the scene data of game 1.0.

## Hard mode

Hard mode (`HardMode`, Big Mods > World; source in `src/Game/World`): two competing switches, Hard and Hard+, each with its own description and help (`ModInfo.SwitchPerOption`); switching one on switches the other off, both off is the game. The values of Normal, Hard, and Hard+ side by side: [../difficulties.md](../difficulties.md). `mods.ini` keeps one key: `game`, `hard`, or `hardplus`.

- Mod rules (`BigHardModeRules`, the mod's `ModInfo.LockRule`): allowed in both levels are Pre-compile game code, Border boxes shown, Laika driver, Odometer count improved, Key bindings extended, the dialog mods, Buy and sell value, Extras cannot be bought twice, Paints and decals: more per shop, Motel room, Uncle rides along, Weekdays, World info, Laika fan, Routes can be rerolled, Laika shop in Berlin (closed or after Turkey only), Home storage fills from the back, Game keeps running in the background, Language selected automatically, Full screen does not minimise, Sponge cleans with one wipe, Sponge never gets dry, Car particles removed, Back seat bundle hidden, Route marks on the titles, Alarm clock silent, Main menu Laika revs, Radio plays your own music, Uncle knows it all, Radio stays on with the engine off, Jack lowers without a tyre, Car can be pushed with the wheels turned, Cockpit settings are saved, Durability with decimals, Fuel with decimals, Refill petrol from a loose tank, Refill water from a loose tank, the motel neighbours, Autobahn traffic increased, and AI cars removed when stuck. Hard alone also allows Headlights repaired, Wiper never sticks, Price ratings, Crate and wreck markers, Door icons, Camera views, Camera views: instruments, and Windows do not crack. Required in both levels: S.C.R.E.W. Bugs (every bundled fix; the app also greys its "Select all"), Oil behaves more realistically, Money with cents, Fuel price by economy, Trade prices narrower, Part prices by economy, Motel prices stable per town, Newspaper in every language (the newspaper tells the banned goods, see below; Hard mode also keeps it when the mod is lifted), and the five parts of the border control (Border always searches, Border search includes the ground, Border barrier faster, Barrier closes behind the car, Border zone; [border.md](border.md#hard-mode-border-control)). Every other mod, Time trial too, is turned off and locked. Its entry carries the trophy "Prevents: Bootlegger" of Border always searches, whose own entry the release build does not show.
- It is set in the app only (`ModInfo.AppSetOnly`): the in-game mod menus show it greyed with "Change it in the app.", so a run keeps the level it was started with. Switching it on in the app asks: "Hard mode resets the Laika, its cargo, your money and home storage, and the story, takes you to Berlin, and may turn off some mods. Your permanent upgrades are kept. The save is not backed up. Read the mod's help (?) for more information. Turn it on?" Yes turns the locked mods off and the required ones on; No leaves it off. Hard to Hard+ asks the same question, as it resets the save too; Hard+ to Hard asks "Hard applies from the next game start; the save is not reset. Switch to Hard?" (`ModLockRule.ChangeQuestion`). Yes turns off what the new level locks; No goes back to the level before.
- Reset when switched on: when Apply writes `mods.ini` with Hard mode on and the file held it off before, the app writes the marker `hardmode-reset.txt` next to `mods.ini` (`HardModeMarker` in `src/Core/GameFolder`; the debug console build in its own folder `debug`), and its status line says "Applied. Hard mode resets the game when it is started next."; Hard to Hard+ writes it too; an Apply or Reset that turns Hard mode off deletes a pending marker; Hard+ to Hard leaves it as it is (no reset: Hard+ is the harder run). The marker is written only after `mods.ini` was, and Apply refuses while Jalopy runs. At the next title screen, before the title book reads the save (`BigHardMode.Reset` from `MenuStart`, the prefix of `MainMenuBook.Start`), the game rewrites the save with Easy Save calls and deletes the marker; with Hard mode off it only deletes the marker. A step that fails is logged and leaves the marker, so the reset is tried again at the next start (every step can be repeated).
  - Cargo: `inventorySave.txt` (boot, roof rack, baskets, home storages, and the value lists they share) is deleted and the flags of the bought home storages (`inventorySave.txt?tag=home1InventoryInstalled` to `home5…`) are written back, so the shelves stay and are empty. The home storages' contents cannot be kept by editing the file outside the game scene: which item takes which value from the shared lists depends on the item's kind in the scene's catalogue.
  - Car: as Laika fan's reset ([economy.md](economy.md#laika-fan)): every part slot and wheel empty, no extras, the right door fitted and dented, the game's paint, no sticker; the dirt keys a new game deletes are deleted too, so the car is clean. The starter parts and four tyres are in the garage cabinets, which the game refills at every start at home after the tutorial (`HomeTriggers.ForceTrigger`).
  - Story and place: `uncleStoryCompleted` and `norasUncleTown` (the uncle's town of Fix: Uncle's story skipped by leaving him) deleted, `uncleTutorialCompleted` true (without it the scene runs the tutorial, and `mainMenu.SaveData` leaves the car out of the save), `routeLevel` 0 (home), `hubSpawn.txt` (the town left) and `economyState` deleted, and the stolen goods flag `savedStolenGoods` deleted (it would put junk into the emptied boot). The player wakes in the bed in Berlin; the uncle stands at home and offers the journey; the Laika shop in Berlin set to "after Turkey" is closed again.
  - Money: `moneyAmount` 100 (Hard) or 50 (Hard+), times the start money upgrade of [Restart story](uncle.md#restart-story), with the cents key of Money with cents (`norasMoneyInCents`) at the same amount.
  - AI traffic: `aiCount` 4 in Hard+; Hard leaves the saved setting.
  - Level: `norasHardModeLevel` 1 (Hard) or 2 (Hard+). A new game started in Hard mode gets it too (`BigHardMode.NewGame`). At the title screen without a marker, a save that has a day counter (`daysPassed`) but a lower level or none (a save put back from before the reset, or a Hard save while Hard+ is on) is reset the same way; a Hard+ save is played on in Hard. The level is written last and only when every step of the reset worked, so an incomplete reset is tried again; a level that cannot be read resets nothing. The save editor shows the level read only.
  - Kept: the permanent upgrades and the counts of the finished stories ([Restart story](uncle.md#restart-story)), the odometer, the statistics, the settings and key bindings, the plate, the day counter (`daysPassed`), the diary stamps, and the country trade statistics; achievements are not in the save.
  - Without any save the same keys make a save at home past the tutorial with a bare car, which the title's Continue starts.
- New game: the title's New game stays the game's (tutorial, starter kit). It starts with 100 (Hard) or 50 (Hard+), more with the start money upgrades of [Restart story](uncle.md#restart-story): a postfix of `MainMenuClickers.EraseSaveData` (`BigHardMode.NewGame`, both ways to start a new game) writes `moneyAmount` (`AutoStoryRestart.StartMoney`) and the matching cents key; the scene loads `moneyAmount` when it exists and starts with 100 otherwise.
- AI traffic at its maximum, Hard+ only: while Hard+ is on, every road piece gets the cars of density 4 whatever `aiCount` holds ([route.md](route.md#ai-traffic)), and the title book's traffic density is held there ([menu.md](menu.md#ai-traffic-density-in-hard-mode)). Turning Hard+ off leaves `aiCount` at 4; the player can change it again. In Hard the title book's setting works as in the game.
- Wear and drain: every amount that lowers a value is multiplied by 1.10 (Hard) or 1.25 (Hard+): the condition of engine parts and tyres, fuel, oil, water, and the battery's charge (`BigHardMode.WearFactor` at the sites of Engine does not wear out and its siblings, [car.md](car.md#engine-does-not-wear-out-tyres-do-not-wear-out-fuel-and-oil-do-not-deplete-water-does-not-deplete-battery-does-not-run-down)). Whole-number steps carry their fraction, so 1.10 gives one extra step about every tenth time. The oil mix is a state and stays as it is.
- Fuel price: Fuel price by economy is required, and every step costs 0.25 (Hard: 0.75 to 2.00) or 0.75 (Hard+: 1.25 to 2.50) more per litre (`BigHardModeRules.FuelSurcharge`, [economy.md](economy.md#fuel-price-by-economy)).
- Economy: the trip's economy state is rolled anew every 5 days (Hard) or 4 days (Hard+), counted from day 1, by the mechanism of Economy changes on Mondays, which Hard mode drives with its own period instead of the Mondays ([economy.md](economy.md#economy-changes-on-mondays)). Trade prices narrower moves each end of a trade good's base range 20 % (Hard) or 25 % (Hard+) towards the middle ([economy.md](economy.md#trade-prices-narrower)).
- Shop stock: a shop holds 1 or 2 of each of petrol cans, engine repair kits, tyre repair kits, water, and oil in Hard; in Hard+ a town shop holds 0 or 1 petrol can, 0 to 2 tyre repair kits, 2 engine repair kits, 1 water, and 1 or 2 oil, a petrol station 0 or 1 petrol can, 0 to 2 tyre repair kits, 0 or 1 oil, and neither engine repair kits nor water (never more than its places). An engine repair kit costs 20 in Hard+ (`BigHardMode.PriceKits`), a shop still pays 5 for one. A shop holds 75 % (Hard) or 50 % (Hard+) of the trade goods the game rolls, rounded down ([shops.md](shops.md#shop-stock)). The tyres are above.
- Route lengths: a route has 4 to 6 pieces (280 to 420 km) in Hard, 5 or 6 (350 to 420 km) in Hard+, each length equally likely; the game's is 3 to 6 (`BigHardMode.RouteLength` in `RouteGenerator.RouteDistances`).
- Stop-offs: Hard turns the game's scrapyard into a petrol station or no stop-off (half each) and allows a petrol station only on routes of more than 4 pieces; Hard+ has no scrapyards and a petrol station only on 6-piece routes (`BigHardMode.StopOffs` in `RouteGenerator.GetRoute1` to `GetRoute3`). A route left without a stop-off shows no stop-off icon in the travel book (`HardModeStopOffIcons`). World info leaves out the lines Fuel stations and Scrapyards in Hard and shows only Region and Route in Hard+ ([World info](#world-info)).
- Roads, Hard+ only: no route's road is good (the Road mod's switches are locked and `CheatRoad.Roll` takes Hard mode's qualities), and the potholes and oil spills of a piece are 1.2 times the game's mean count, rounded to the nearest (`BigHardMode.Attach` scales the Director's base counts). Hard keeps the game's roads.
- Wrecks: a wreck spawns with a chance of 8 (Hard) or 5 (Hard+) where the game has 10 (the roll of 0 to 100 stays), and a route has at most 2 (Hard) or 1 (Hard+) where the game has 2 (`BigHardMode.Attach` sets `abandonCarSpawnChance` and `abandonCarSpawnAmmo` when the game scene starts). A wreck always holds at least one of the seven engine parts: one the game did not roll is spawned at random in a place the wreck has (`BigHardMode.BeforeWreckBoot`, [loot.md](loot.md#wrecks-wrecks-hold-every-engine-part-fix-error-in-wreck-generation)).
- Motel: in Hard a shady guest slides half the game's cash under the door (rounded down); in Hard+ no guest is shady, as with Motel guests give money set to never ([motel.md](motel.md#motel-guests-give-money)). In Hard+ the room price is 1.5 times the game's, rounded half up, on the sign and in the payment ([motel.md](motel.md#motel-prices-stable-per-town)).
- Border fines are paid in full: when the wallet is handed over, the fine is taken even when the wallet does not cover it (`BigHardMode.FineFunds` in both money tests of `BorderLogic.FinePaid`), so the money goes below 0 and the barrier opens; the game's way for too little money (the car released with the fine owed, paid at the next border) does not occur. The debt shows on the wallet note with Money with cents ([economy.md](economy.md#money-with-cents)). No other payment takes the wallet below 0: the shops, the Laika catalogue, home storage, and the motel refuse what the wallet does not cover, and the pump stops at once (its fixed price, through the stop of Fuel price by economy). A sale at a shop's counter is always accepted, so selling pays a debt off, also partly: the checkout's test "wallet < total" (`Shop.Trigger`, the wallet handed over) compares the total for a net sale (`BigHardMode.CheckoutFunds`), where the game refuses a sale whose payout leaves the wallet below 0. Adding a good to buy keeps the shop's own test, so a player in debt can buy only with the proceeds of the same basket, up to a wallet of 0. Switching Hard mode off leaves a debt as it is; the game's own rules apply to it then.
- Border fines: 15 per banned good and per driving offence in Hard, 20 in Hard+ (the game's 10; an offence adds its rate to `CarLogic.penaltyFare` when it happens). A stolen item (unpaid and not a trade good) costs its shop price (`ObjectPickup.buyValue`, what the shop asks for it), in Hard+ times 1.5, rounded up to whole money, and at least the level's rate. Every search removes a stolen item through `ObjectPickup.BorderRemoveFromInventory` right after counting it; a prefix there (`BigHardMode.BeforeBorderRemove`) records the price of an unpaid item while a post counts more stolen goods than it has prices for, and Border search includes the ground records its own finds. `BigHardMode.GoodsFine(goods, post)` replaces the game's `goods * 10` in the charge and in the guard's spoken sums, so the guard, the wallet, Dialogs hidden' hint, and Border fines paid automatically name the same amount. The prices are dropped when the post's counter goes back to 0 after the payment.
- Banned goods and the newspaper: a town's hub holds one post with two checks, `BorderLogic` (the way out) and `BorderLogicReturn` (into the town's country on the way home), both on the border numbered by the town (`Hub_CitySpawn.countryHUBCode`, 1 Dresden to 5 Malko Tarnovo). Hard mode bans the good of table slot border - 1 there, in Hard+ also the good of slot border ([border.md](border.md#banned-goods-at-the-borders)), so both checks of a post ban the same and a load changes nothing. Picking up the motel newspaper (a prefix of `Newspaper.Start`, `BigHardMode.AttachNewspaper`, adds its reader) shows one speech bubble per check the town reaches, the way out first: "Banned in <country>: <goods>" (Dresden only the way out, Istanbul only the way home; one "Nothing banned" with Goods never banned); each is continued with a click or by Dialogs continue by themselves, once per pick-up; the headline stays the game's. The read is saved with the day and the town (`norasNewspaperRead`, deleted by the reset). In Hard the prohibition marks on a post's board (`BorderLogic.bannedSigns`) are switched off until that day's newspaper of a town reaching the post was read, and off again after the next sleep; Hard+ switches off the whole board (`border_BannedSignage`), so only the newspaper tells. Hard mode keeps the newspaper in every language.
- Tyres in shops: Hard stocks a petrol station with 1 to 3 tyres per kind and a town shop with 4 per kind, each shop with one hardness; Hard+ stocks no tyres in petrol stations and 4 per kind in town shops, each shop with one hardness, too ([shops.md](shops.md#tyres-in-shops)).
- Crates: Hard keeps every crate the game spawns, Hard+ half of them (each kept with a chance of 0.5); a crate holds at most 80 % (Hard) or 70 % (Hard+) of the slots its good uses, rounded down but at least one: the game's count of goods, capped. Alcohol uses 6, 3, or 1 slots by the box size, every other good all its slots, so a one-bottle box of alcohol the game fills keeps its bottle. Hard+ also halves the chance of alcohol ([loot.md](loot.md#crates-always-full)). In Hard+ one large crate in seven holds an engine repair kit instead of goods (`BigHardMode.CrateItems`): the crate's only item, so taking it unfolds the crate.
- Selling tyres: in Hard a shop pays half the game's value for a tyre (rounded to cents, at least 0.01), engine parts as the game; in Hard+ a tyre or engine part the shop would buy pays 1.00. A part the game's shop refuses (value 0) stays refused. The notepad's sell line shows the same value (`CheatShopsBuyEverything.SellValue`, [shops.md](shops.md#shops-buy-every-good)). Hard+ shops do not buy empty petrol cans, water bottles, and oil bottles, the motel's newspaper (`objectID` 208), and its cups (209): their sell value reads 0 (`BigHardMode.Unsellable`).
- No return home, Hard+ only: the pause menu's "Return home" (`pauseUI[10]`) is faded and its click, `mainMenu.OpenReturnHome`, is refused by a prefix (`BigHardMode.ReturnHome`, a short line in the upper centre, the pause menu stays as it is); the entry is faded by the pause menu's mod component ([menu.md](menu.md#mod-menu-in-the-pause-menu)). In the app the one-time action Port to city, which puts the save at home or in a town, is greyed with a tooltip and shows Hard+'s sign (red, as a mod Hard+ locks) while Hard+ is selected, and a mark made before is dropped (`OneTimeActions.BlockedReason`). Hard keeps both. The travel book's restart (`mainMenu.RestartDemo`, which ends at home through `ReloadLevel1` and `SaveAndReturnHome`) is refused by the same prefix with the same line.
- Total loss, Hard+ only (`BigHardTotalLoss`, rule `BigHardModeRules.TotalLoss`): a car with all seven engine parts and four tyres fitted, at least 0.1 litre of fuel, and at least 1 % battery charge whose engine, ignition coil, or battery is at condition 0. With all parts fitted, fuel, and charge the game refuses to start only for the coil and the battery (`IgnitionLogic.Update`); an engine at 0 runs with 40 % of the top speed. When the player turns the ignition key in the standing car he is asked "Total loss! Do you want to return to Berlin?" (`YesNoQuestion`, a clone of the uncle's question before the journey). Yes runs `mainMenu.SaveAndReturnHome`: money, cargo, and the car stay as they are, and the garage's starter set is there again ([home.md](home.md#the-home-cabinets)). After a no a car that does not start asks at every further try; one that still starts (only the engine is at 0) asks again only after the player has got out, so he can drive on. At home there is no question.
- Durability on the notepad, Hard+ only: the right-hand label of the inspector notepad ("Condition : x/y" of a car part or tyre, `DragRigidbody.componentTitles[6]`, set in `SetEngineCompUI1`) is empty, so the player judges wear by the part itself; smoke, cracked glass, and the damage stay as the game has them. The wear colour the game sets stays on the empty label.
- Fill levels on the notepad, Hard+ only: the lines with the litres of fuel and water, the oil mix, and the battery's charge are empty, and a fitted tank shows its capacity only (`BigHardMode.NotepadLevel`).
- Laika dealer, Hard+ only: the extra "Digital Dash-Display" (`ExtraComponent.componentID` 3) is never offered, and the tool rack is not offered once the car has level 2 or more ([laika-dealer.md](laika-dealer.md)); both are taken out of the page's picks in `HelperLaikaCatalogue.SelectExtras` (`Withheld`), and the next extra takes the slot.
- Unpaid crowbar and jack, Hard+ only: two parts of Hard+, mods of their own (group Hard mode on the Debug page, shown in the debug console build only, like the border parts of Hard mode; locked in Hard, required in Hard+): a crowbar or car jack from a shop that is not paid for yet cannot be used ([items.md](items.md#unpaid-crowbar-unusable-and-unpaid-jack-unusable)).
- The game applies the rules when it reads `mods.ini` (`ModCatalog.Enforce`): with Hard mode on, a locked mod in a hand-edited file counts as off and a required one as on, and the log names them.
- The debug console build's option "Allow all mods in Hard mode" (`HardModeAllowAll`) lifts the rules ([../dev-console.md](../dev-console.md)).

## World info

Source: `src/Game/World/QolInfoText.cs`, `src/Game/World/QolInfoText.Info.cs`; the texts are built in `src/Shared/InfoStrings.cs`, the stop-offs are identified by `src/Game/Shared/Lookups/StopOffs.cs`.

The mod World info (`InfoText`, the key of its former name "Info text", so existing settings stay valid; QoL > World) shows the country (and the town while the player is in one), the economy level, and the current route at the top left of the screen (left, not right) in the game scene (`Scn2_CheckpointBravo`, not the main menu). Derived from the code and the prefab data of game 1.0.

```
Region: Hungary
Economy: 4
Route: 350 km, poor road
Petrol stations: 0
Scrapyards: 1
Crates: 3 + 1
Wrecks: 1
```

### Region and economy

- Town: while the player is in a town, Region also names it and takes the country from it: `Region: Hungary, Letenye`, at home `Region: Germany, Berlin`. A town is a `Hub_CitySpawn` whose `countryHUBCode` is 1 (Dresden) to 6 (Istanbul); home is the part of Berlin with the `HomeLogic` (code 0 for the mod). The mod knows the town of the night (`RouteGenerator.startingEnvironment`, which `BedLogic` sets to the town slept in; `spawnedHub`, which the town sets when the game is loaded there), home (searched once per scene start), and the leg's destination (searched with the leg's crates and wrecks, see below). Each town's area is the rectangle around its origin, streets (`Hub_CitySpawn.roadTargets`), gate, and motel, widened by 30 units, and measured again when the game moves the town (a night in its motel puts it at the world's origin); home's around the origin of its part of Berlin, the bed, the car's and the uncle's start, the storage, the gate, and the start of the road (`HomeLogic.continueTarget`), since the way home ends at that origin, about 300 units from the courtyard. Outside every area Region shows the country only.
- Region: the game counts `RouteGenerator.routeLevel` up when the player sleeps in a town on the way out (`BedLogic`), so it names the destination of the next leg, and that leg starts with the border at the town's exit. The mod therefore shows country `routeLevel - 1` until the border of the leg is crossed and `routeLevel` afterwards; the crossing is noted when a border gate opens with a route chosen (`BorderLogic.OpenGate`, the prefix of Route selected automatically, `QolInfoText.Crossed`), and a new level or direction resets it. On the way home it shows `routeLevel - 1`, as `Store.SetValues` prices the shops. After loading a save the crossing is not known, so on a leg loaded after its border the previous country shows until the next border. Codes: 0 Germany, 1 Czechoslovakia, 2 Hungary, 3 Yugoslavia, 4 Bulgaria, 5 Turkey.
- Economy: `RouteGenerator.economyState`, one value for the whole trip, `Random.Range(1, 6)`, so 1 to 5 (`GenerateMarketEconomies`; 1 to 6 with [Fix: Economy state 6 never rolled](#fix-economy-state-6-never-rolled)). `RouteGenerator.Start` (every start of the game scene) loads the saved value when there is one and the route level is above 0, otherwise it rolls: so a new game (`MainMenuClickers` deletes the key) and every start at home (route level 0, including loading a save made at home) give a new value, while on the road it stays, also across loading and borders. It is saved with the game (`mainMenu.SaveData`, for example when sleeping). [Economy changes on Mondays](economy.md#economy-changes-on-mondays) keeps the saved value at home too and rolls it only when a Monday begins. It selects the table of tiers per trade good in `Store.Set<Country>Values`: which good is not stocked, scarce and dear, or plentiful and cheap in the shops and petrol stations of the country ([trade-prices.md](../trade-prices.md), tiers per country and state in [economy-states.md](../economy-states.md)). The code gives no ranking of the levels, so the app's "?" help makes no claim about better or worse.

### Route lines

A leg is the drive from one town (or home) to the next, chosen on the map page of the travel book (or by Route selected automatically, [route.md](route.md#route-selected-automatically)).

- When a route is known: `RouteGenerator.routeGenerated` is false from the night's sleep (`BedLogic` calls `DeleteRoute`) and at every start of the game scene, also after loading a save (a new `RouteGenerator` starts with it false), until a route is chosen. In that time (at home, in town, before the choice) every route line shows a dash (`–`), so the block keeps its height. The map's `MapRelay.LockMap` sets `routeGenerated` before the route spawns (the spawn waits for the map's circle animation, `MapRelay.SpawnRoute`), so the mod waits for the road segments themselves: the leg counts as spawned at the first refresh that finds a road segment (`SpawnContinue`) that was not there while no route was chosen, and the lines show the route from the refresh after that.
- The whole leg spawns at once: `SpawnRoute1..3` place the first segment, and each segment's `SpawnContinue.Start` instantiates the next one (`ContinueRoute1..3`, counting `routeAmmo` up to `routeChosenLength`) and finally the destination town. In the same `Start` each segment rolls its crates and its wreck. So the counts below are totals of the whole leg, known a few frames after the route spawns; nothing of the leg spawns later while driving.
- Route: `routeChosenLength` (from `MapRelay.distance`, 3 to 6 segments) times 70 map km, as the map book shows it, and the road condition `currentRoadCondition` that `SetRoadConditions` copies from the chosen route (0 good road, 1 poor road, 2 bad road; the map's road icon). The segments switch their road surface by it (`SpawnContinue.Start`, `roadConditions`). The weather is not shown; the player sees it.
- Petrol stations and Scrapyards: a leg has at most one stop-off, only with more than 3 segments (`GetRoute1..3`); `SpawnContinue.SpawnStopOff` spawns `stopOffObjectsK[routeNStopOff]`, the array chosen by route level and direction (on the way out level 0..5 uses `stopOffObjects` to `stopOffObjects6`, on the way home level 1..6 the same six, any other level the first). Before the leg is spawned, World info and Route info pick the array as the game does and identify the prefab by its scripts (`src/Game/Shared/Lookups/StopOffs.cs`): `ScrapYard` for the scrapyard (checked first), `RefuelLogic`, `PetrolStationDistanceCheck`, or `Store` for a petrol station (`PetrolStation`, `PetrolStation_CSFR`, …); a prefab with none of them shows a dash in both lines. Once the leg is spawned, World info shows the stop-off the game built instead: the first object `SpawnStopOff` added to `RouteGenerator.spawnedRouteSegments` since the route was locked (not a town) with `ScrapYard`, or with `RefuelLogic` or `PetrolStationDistanceCheck`; when its kind differs from the chosen route's index, the log has a warning with the prefab's name. The destination towns have no petrol station of their own (`Hub_CitySpawn.petrolStation` is never used), so each line is 0 or 1.
- Crates: `SpawnContinue.SpawnCrates` places 0 to 2 crates per segment (0 to 4 at route level 1 on the way out and route level 2 on the way home) on the segment's crate nodes, each a random entry of `RouteGenerator.cratePrefabs`: three cardboard boxes with `BoxLogic` and three wooden boxes with `padLock`, the locked crates. The line shows normal + locked.
- Wrecks: `SpawnContinue.Start` spawns a wreck (`abandonCar`) on a segment with wreck nodes when a roll of 0 to 100 is at most `abandonCarSpawnChance` (10, so about 11 %) while `abandonCarSpawnAmmo` is above 0; it starts at 2 and `BedLogic` resets it every night, so a leg has at most 2 wrecks.
- Counting: when a route is locked (prefix `QolInfoText.BeforeLock` on `MapRelay.LockMap`, which the travel book, Route selected automatically, and the debug console all run) the mod notes the instance IDs of every `BoxLogic`, `padLock`, `abandonCar`, and `SpawnContinue` in the scene (crates in the boot, at home, or left from the last leg). From the spawn of the leg on (the first road segment not noted, looked for once per second for up to 30 seconds after the lock) it counts those not noted 1, 3, and 10 seconds after the spawn and keeps the largest count. Searching the scene for these types takes about 100 ms (game 1.0, a town of about 7000 objects); done every second, it would make the game stutter once a second, so it runs only at these moments. Region, economy, and the route's own values are fields of the `RouteGenerator`, read at every refresh (once per second) at no cost; a town change, a load, or the night resets the leg there. The counts are the leg's totals: opening, taking, or emptying a crate or wreck does not change them. Only reading; world generation and the rolls are untouched. Not excluded: a crate that a destination prefab brings itself, which only the home's starting area has (one cardboard box), so the last leg home counts it.

### Display

- The counts of the lines Crates and Wrecks are drawn in the colours of Crate and wreck markers ([loot.md](loot.md#crate-and-wreck-markers)), whether that mod is on or not, as they name the kinds: crates yellow (`#ffd133`), locked crates light blue (`#59bfff`), wrecks orange (`#ff8026`); the overlay draws them as rich text (`GUIStyle.richText`) and its black shadow from the text without the colour tags.
- Debug messages (yellow): at the top left as always; with the mod on they start below these lines. The corner shows the newest 10 messages. The overlay (`MessageOverlay`) exists without any message: `QolInfoText.Attach()` creates it at the start of the game scene, from the prefix on `RouteGenerator.Start` that View distance doubled already uses. The lines are rebuilt once per second from the Director's `RouteGenerator` (found by tag).
- With [Hard mode](#hard-mode) on, the block leaves out lines (`BigHardModeRules.InfoLines`, applied to the text as `QolInfoText` builds it): Hard drops Petrol stations and Scrapyards, Hard+ keeps only Region and Route.

## Weekdays

Source: `src/Game/World/QolWeekdays.cs`, the weekday rule in `src/Game/World/QolWeekdays.Rules.cs`.

- The game counts days, not weekdays: `Director.daysPassed` (saved as `daysPassed`) goes up by one with every sleep (`BedLogic`). `Director.UpdateDayUIText` writes it as "Day N" in the game's language (`ui_daydate_00` of the sheet `Inspector_UI`) into the label shown after waking (`dayUI1`) and into the travel book's day line (`RouteGenerator.mapDayText`, a `TextMesh`), after loading and after each sleep (again 2.5 s later). The language files have no weekday names; the game can also show day 0.
- The mod (`Weekdays`, QoL > World) shows "Monday (Day 1)": day 1 is a Monday, the week repeats every 7 days, and day 0 is the Sunday before day 1. The names are English.
- Screen: one line at the top right in the game scene, right-aligned, a little larger than the other overlay texts (font 20 against 16), drawn by the overlay of [World info](#world-info); in the views from outside the car the clock of [Camera views: instruments](car.md#camera-views-instruments) stands below it. The value is read from the Director at every draw.
- Travel book: a component on the Director sets the day line to the same text once a second while the mod is on, so it stays after the game rewrites it, at 85 % of the game's character size (at full size a long line such as "Wednesday (Day 157)" reaches the page's right edge and the note symbol there); switched off, the line goes back to the game's text and size (the label `dayUI1`, which the game keeps equal). The text after waking stays the game's.
- Display only: nothing in the game reads the weekday. The switch acts at once.

## Door icons

Source: `src/Game/World/QolDoorIcons.cs`, `src/Game/World/QolDoorIcons.Patch.cs`.

Shows the game's animated exit sign (the running-man sign above the car door when you can get out) above every door that can be opened.

### Behavior

- Icons appear above closed, unlocked doors (`EnvironmentDoors` with `open` and `isLocked` false) within 30 m of the camera. With [Doors open without a key](#doors-open-without-a-key) in the same build, locked doors get one too.
- The icon sits 0.3 m above the top of the door's collider (2.2 m above the door's origin without collider), turns to the camera, and plays the sign's frames.
- `EnvironmentDoors` sits on the door handle, in the plane of the door, so the frame or the wall could hide the icon. The icon is pulled 0.4 m toward the camera horizontally (at most half the distance).
- Doors without `EnvironmentDoors` cannot be opened in the game and get no icon.

### How it works

- The logic is the class `QolDoorIcons`; a prefix `QolDoorIcons.Tick(this)` at the start of `EnvironmentDoors.Update()` runs it for each door.
- The sign is the sprite object `DoorExitLogic.spriteTarget` of the car's exit trigger (`DoorExit`), animated by `DoorExitLogic` with `sprites` and `spriteTimerCheck`. `DoorExit` is inactive most of the time, so the template is searched with `Resources.FindObjectsOfTypeAll` (at most every 2 s until found).
- Each icon is a clone named `JalopyModDoorIcon`, a child of its door, so it disappears with the building. It copies the sign's orientation trick (`LookAt` with down as up, negative y scale) and compensates the door's scale.

## Town markers

Source: `src/Game/World/QolTownMarkers.cs`, `src/Game/World/QolTownMarkers.Rules.cs`, `src/Game/World/QolTownMarkers.Info.cs`, `src/Game/World/QolTownMarkers.Patch.cs`.

Game behavior behind the mod Town markers (`TownMarkers`), from the code of game 1.0.

- A town (`Hub_CitySpawn`) is spawned with the leg that leads to it. `Hub_CitySpawn.Start` puts the Laika dealer, the market, and the motel on random building places (`Hub_BuildingSpawn`) and keeps the choice for later visits.
- `QolTownMarkers.Town` (postfix of `Start`) adds a `TownMarkers` component to the town. While the player is in the town's area (`QolInfoText.TownArea`, the one World info uses) it shows a letter with an arrow above the roof: H above the motel (`MotelLogic`), L above the Laika dealer (`LaikaBuilding`), S above the market and its petrol station (`Shop`).
- The markers are drawn like [Crate and wreck markers](loot.md#crate-and-wreck-markers), by the same `MarkerCamera`: through everything in front of them and untouched by the fog, at about the same size on the screen, but without fading. Outside the town they are hidden.
- A marker is there to find the building: it is hidden while the player is less than 15 m from the building's outline (`QolTownMarkersRules.Shown`, 2.5 game units per metre, height ignored) and comes back farther away. The outline is the bounding box of the building's meshes within 40 units of its middle (a building place is 60 units wide): its particle systems lie at the world's origin until they play, and the shop's sale sign hangs on a rope and may swing far off.
- A night in the motel moves the town to the world's origin; the area is measured again then, and the markers are children of their buildings. Berlin is not such a town and has no markers.

## Doors open without a key

Source: `src/Game/World/CheatOpenDoors.cs`, `src/Game/World/CheatOpenDoors.Patch.cs`.

Cheat: a click on any door with a lock opens it as if it were unlocked, without key and without the locked sound.

### How it works

- Lockable doors in the world use `EnvironmentDoors`. A click (`Trigger`) starts a coroutine that checks `isLocked`: a locked door opens only when the player holds the matching key (`keyName`), otherwise it plays `lockedAudio`.
- The cheat puts `this.isLocked = false` in front of `EnvironmentDoors.Trigger()`. The coroutine runs after that, so every door opens normally.
- Doors of buildings without an interior can lead into unbuilt parts of the world.

### Limits

- It works for almost all doors. The black doors at the Laika dealer and in the petrol station do not open (not `EnvironmentDoors`, or locked another way). Doors the player is not meant to pass have an invisible wall behind them, which keeps the player from falling out of the world.

## Scrapyard gate always works

Source: `src/Game/World/CheatScrapyardGate.cs`, `src/Game/World/CheatScrapyardGate.Patch.cs`. The scrapyard's shelves are in [loot.md](loot.md#scrapyard-parts).

- At the entrance a gate needs four mounted parts: fuel tank, battery, engine, carburettor (`ScrapYard.gateGasTank`, `gateBattery`, `gateEngine`, `gateCarburettor`, held by `HoldingLogic`). The lever opens it (`CancelTransaction`) when all four are there, the fuel is at least 1, the charge at least 1, and every condition above 0; `GateOpen` uses 1 fuel and 10 charge. The scene values are full (condition 3 of 3, fuel 1.0, charge 100); there is no water tank.
- `ScrapYard.DefineLockSystem` breaks one thing at random with `Random.Range(0, 8)`: no fuel, no charge, fuel tank, battery, carburettor, or engine missing, engine or carburettor at condition 0 (its case 8 is never rolled).
- Scrapyard gate always works: the roll goes through `CheatScrapyardGate.GateLock`, which returns a value that matches no case and gives the four parts what one opening needs: condition 1, 1 litre fuel, 10 % charge.

## Goods never banned

Source: `src/Game/World/CheatNoIllegalGoods.cs`, `src/Game/World/CheatNoIllegalGoods.Patch.cs`. The border searches it acts on are in [border.md](border.md#fines-and-searches-in-the-game).

- `BorderLogic.bannedNumber` is the banned trade good (`supplyNumber` 0..5) of the border, set from the route level and the economy state; the border shows its sign (`SpawnSignage`), and the searches compare each good with it.
- Goods never banned makes the comparisons of the boot and crate search match no good and leaves out the sign. It also hides the "(X)" card on the shelf of the good without stock (`BannedCard`, see [shops.md](shops.md)). The smuggler achievement check (`WineAchievementCheck`) is left as it is.
- The hooks of this mod also carry Hard+'s second banned good per post ([Hard mode](#hard-mode)): the searches match it and its sign is shown (`BigHardMode.SecondBannedGood`, `SecondSign`). Hard mode locks the mod off.

## Stolen goods stay

Source: `src/Game/World/CheatNoKarma.cs`, `src/Game/World/CheatNoKarma.Patch.cs`.

- Karma, separate from the border (code): on every save (sleeping), `mainMenu.SavingStolenGoods` adds up the value of unpaid items in the boot and roof inventories (`AddToStolenGoodsValue`) and rolls: up to 10 a 10 % chance, up to 25 40 %, up to 50 80 %, above 100 %. On a hit it clears boot and roof, puts junk there (object IDs 171 and 172), and saves `savedStolenGoods`; opening the boot afterwards (`DoorLogic`) sends `ThiefAchieve`, the achievement "Garbage Cannot" ("Experienced karma"). Stolen goods are ignored only changes the border searches, so it neither prevents the karma nor this achievement. The cheat Stolen goods stay (`NoKarma`, Cheat > World) replaces the call `this.SavingStolenGoods()` in `mainMenu.SaveInventory` with `CheatNoKarma.SavingStolenGoods(this)`, which calls it only with the cheat off: the goods stay and the achievement cannot be earned while it is on.

## Weather

Source: `src/Game/World/CheatWeather.cs`, `src/Game/World/CheatWeather.Patch.cs`, `src/Game/World/CheatWeather.Rules.cs`.

Game behavior behind the mod Weather, derived from the code of game 1.0.

### How the game picks the weather

- `RouteGenerator.GetPrecipitation` sets four thresholds `sunChance`, `fogChance`, `lightRainChance`, `heavyRainChance` from the route level and the direction (outbound or home), then rolls the three routes on the map (`GetRoute1` → `GetRoute2` → `GetRoute3`): a roll 0..100 per route; sun if roll ≤ sun, fog up to fog, light rain up to light, heavy rain up to heavy. The result sets the map icon and a weather code (0 sun, 1 fog, 2 light rain, 3 heavy rain).
- The weather is rolled at the game start, on loading a save, after sleeping, and whenever the map changes country; it never changes during a drive.
- `SetWeather` applies it when the drive starts: audio, rain prefab, windows, and which day-night lighting transitions of `DNC_DayNight` are active (sun: 0–3, heavy rain: 4–7, fog and light rain: 8–11). `currentWeatherCondition` then drives grip, tyre wear, puddles, and the uncle's rain remarks.
- Fog is a weather of its own (code 1), not an addition to sun or rain.
- Quirks of the game: the first level never rolls heavy rain; on the last level heavy rain is impossible and rolls of 96–100 match no weather; `GetRoute2` writes heavy rain into the code of route 3 (route 2 keeps the previous code for grip and wear).

### The mod

- One switch per weather (sun, light rain, heavy rain, fog), all on by default; all on is the game's weather. At least one stays on. A switched-off weather is stored as `Weather.NoSun`, `Weather.NoLightRain`, `Weather.NoHeavyRain`, `Weather.NoFog` = 1 in `mods.ini`. While Time trial is on, all four stay on and cannot be switched off ([route.md](route.md#time-trial)).
- `CheatWeather.Roll` sets new thresholds before the roll (`CheatWeatherRules`, `src/Game/World/CheatWeather.Rules.cs`): left-out weathers get an empty band, the allowed ones share the 101 rolls in the proportion the game gives them on this level, and the last allowed band ends at 100, so every roll matches. If no allowed weather has a share on this level (for example only heavy rain on the first level), they share the rolls equally.
- Map icons, codes, and visuals agree because `SetWeather` compares with the same thresholds. Grip and tyre wear follow the weather as in the game.

## Road

Source: `src/Game/World/CheatRoad.cs`, `src/Game/World/CheatRoad.Patch.cs`; the band split is the one of Weather (`CheatWeatherRules`).

Game behavior behind the mod Road, derived from the code of game 1.0.

### How the game picks the road quality

- `RouteGenerator.GetRoadCondition` sets two thresholds `goodRoadConditionChance` and `poorRoadConditionChance` from the route level and the direction and ends with `GetPrecipitation`, whose `GetRoute1` → `GetRoute2` → `GetRoute3` roll each route's road with the weather: a roll 0..100; good if roll ≤ good, poor up to poor, bad above. The result sets the map icon and a road code (0 good, 1 poor, 2 bad).
- Outbound the thresholds fall with the route level, from 70/90 (70 % good, 20 % poor, 10 % bad) at level 0 to 20/40 at level 5.
- `SetRoadConditions` copies the chosen route's code into `currentRoadCondition` when the drive starts, without a new roll; the road pieces (`SpawnContinue`) read it.

### The mod

- One switch per road quality (good, poor, bad), all on by default; all on is the game's roads. At least one stays on; Road and Weather are separate keep-one groups in the category World. A switched-off quality is stored as `Road.NoGood`, `Road.NoPoor`, `Road.NoBad` = 1 in `mods.ini`. While Time trial is on, all three stay on and cannot be switched off ([route.md](route.md#time-trial)).
- `CheatRoad.Roll` sets new thresholds before the roll with `CheatWeatherRules.Thresholds` (bands good, poor, bad, the last ending at 100): left-out qualities get an empty band, the allowed ones share the 101 rolls in the proportion the game gives them on this level. Map icon, Route info, and the road agree, because the code of the roll is what the drive uses.
- [Hard mode](#hard-mode) locks these switches and sets the qualities itself (`CheatRoad.Roll` reads `BigHardModeRules.RoadAllowed`): Hard allows all three, so the roads are the game's; Hard+ allows no good roads, and its pieces carry more potholes and oil spills.

## Time of day fixed

Source: `src/Game/World/GfxFixedTime.cs`, `src/Game/World/GfxFixedTime.Info.cs`.

Game behavior behind the mod Time of day fixed and its implementation, derived from the code of game 1.0.

### How the game runs its clock

- The clock is `DNC_DayNight` in `Assembly-CSharp-firstpass` (not patched by the app). `Update` advances `_timeInSeconds` (a day lasts `dayCycleInMinutes`), derives `timeInHours`, turns the sun by the time, and returns early while `isPaused`.
- Light, sky, and fog change only in transitions (`timeOfDayTransitions`: start hour, duration, target state). While the clock is inside a transition's window, `ApplyCurrentTransition` blends from the light at its start to its target; outside every window the light stays as it is. There are 12 transitions: Night 19h, Sunrise 7h, Day 8h, and Sunset 18h, each in three sets. `RouteGenerator.SetWeather` enables one set when a drive starts: sun 0–3, heavy rain 4–7, fog and light rain 8–11 ([Weather](#weather)).
- The game stops the clock itself. After waking it stops at 7:30 (`isMorning`) until the border or the route choice sets `isPaused` false. At 23:00 `LateNight` stops it until the player sleeps. Sleeping sets 5:00 (`BedLogic`). The day counter of the save comes from sleeping; `DNC_DayNight.daysPassed` counts midnights, which the 23:00 stop prevents.
- Other readers of the clock:
  - the `Director` event log time stamps;
  - the camera's bloom (`mainMenu`);
  - `Director.isDay` (6:00 to 18:00), which drives street lights, the headlight logic, and the uncle's remark about headlights in daylight.
  - `Director.DayGo`, `NightGo`, and `LateNightGo` only pass on to `UncleLogic`, whose handlers are empty.

### The mod

- App: a switch with a drop-down list of the 24 full hours (the first mod with two elements). Off is the game's clock (`FixedTime=game` in `mods.ini`); on is the hour from the list (`FixedTime=0` to `23`). The list is usable only while the switch is on and starts at 12:00.
- At the start of the game scene `GfxFixedTime.Attach` (called from `SceneStart.Attach`, the prefix in `RouteGenerator.Start`, so no patch site of its own) adds `FixedTimeDriver` to the `DNC_DayNight` object. The driver:
  - sets `_timeInSeconds` and `timeInHours` to the hour in `Update` and `LateUpdate`;
  - turns the sun and keeps it at its anchor as `DNC_DayNight.Update` does, also while the game's clock is paused.
- Light: once after the start, and whenever the set of enabled transitions changes (weather), the driver picks the last enabled transition that started before the hour and the one before it. It sets them as the game's current transition and source (private fields, by reflection), and lets the game's `ApplyCurrentTransition` blend. With the clock held, the light then stays the same every frame: inside a window the game keeps blending to the same point, outside it the transition ends at its target.
- All readers above see the held hour. At 23:00 the game's late-night stop applies as usual.

## View distance doubled

Source: `src/Game/World/GfxViewDistance.cs`, `src/Game/World/GfxViewDistance.Info.cs`. A Graphics mod: it changes only what is drawn.

- How far the player sees is set by the player camera's far clip plane, the fog, and the quality level's LOD bias and shadow distance. The far clip plane, the culling distances, and the quality tables are scene and engine data; no game code changes them. The fog density is set only by `DNC_DayNight.ApplyEnvironmentState` (Assembly-CSharp-firstpass) per time of day and weather, which also reads it back. The routes are built completely at the start of a drive (`RouteGenerator.SpawnRoute1..3`), so nothing streams in with distance.
- The mod (`src/Game/World/GfxViewDistance.cs`): at the start of the game scene it doubles the camera's far clip plane and `QualitySettings.lodBias`, and a component on the camera halves `RenderSettings.fogDensity` while the camera renders (`OnPreRender`, restored in `OnPostRender`), so the game always reads its own value. Shadows are left as they are. With mod messages on it logs the original values to `output_log.txt`.
- It can lower the frame rate. If the fog is linear rather than exponential, halving the density has no effect (the log line names the fog mode).

## ???

Source: `src/Game/World/SfxMotelNeighbours.cs`, `src/Game/World/SfxMotelNeighbours.Patch.cs`.

- "???" (`MotelNeighbours`, Sound > World): a prefix `SfxMotelNeighbours.BeforeKnock` on `doorKnocking.Trigger` rolls once per door, at its first knock, whether its guests are busy (a chance of 1 in 20), for every door other than the player's room (`MotelLogic.roomNumber`, chosen when the motel starts, so known before check-in; the `doorKnocking` sits two levels above `roomDoors[i]`). Like the guest types ([motel.md](motel.md#motel-guests-give-money)), the result stays for that door until the game is loaded again or another motel is reached (new door objects). At every knock on a busy door `personalityType` is 0 for that knock, so nobody answers and no money comes, and 0.9 s after the knock (just before the 1.0 s knock sound ends) the door's `AudioSource` plays `CarPerformance.shakeSFX` (`178847__j1987__squeeks`, the car's springy squeak when its load changes) three times. The guest's own type comes back in the next frame.

## Fix: Home storage after a theft

Source: `src/Game/World/FixStolenGoodsSave.cs`, `src/Game/World/FixStolenGoodsSave.Patch.cs`.

Game behavior behind the mod Fix: Home storage after a theft (`StolenGoodsSaveFix`), from the code of game 1.0.

- `mainMenu.SaveInventory` writes the boot, the roof rack, and the home storage shelves to the save file `inventorySave.txt`, then runs the karma roll (`SavingStolenGoods`, see [Stolen goods stay](#stolen-goods-stay)). On a hit the method empties the boot and the roof rack in the scene (`ClearBootInventory`, `ClearRoofInventory`, which also empty the save lists), puts the junk there, and deletes the keys `savedStolenGoods` and the whole file `inventorySave.txt`.
- The home storage shelves are in that file and the theft does not touch them in the scene. Until the next save (the next night, or Save & Quit) a load finds no inventory at all: boot, roof rack, and home storage load empty, and the items of the shelves are lost with it.
- With the fix, `FixStolenGoodsSave.KeepHome` runs right after the delete: for each shelf that is installed it clears the shelf's save lists and writes it again (`ClearHomeNInventory`, `SaveHomeNInventory`, the calls `SaveInventory` makes), so the new file holds the home storage and, as in the game, an empty boot and roof rack.

## Fix: Gate stops opening when hit

Source: `src/Game/World/FixGateOpening.cs`, `src/Game/World/FixGateOpening.Rules.cs`, `src/Game/World/FixGateOpening.Patch.cs`.

Game behavior behind the mod Fix: Gate stops opening when hit (`GateOpeningFix`), from the code of game 1.0.

- The gates slide with `iTween.MoveTo` on the gate object (local position, 2 to 8 s): the goods shops' and the market's gate (`Store.GateOpen`, `GateClose`, `Store.gateClosed`), the town's gate (`Hub_CitySpawn.GateOpen`, `GateClose`), the home gate (`HomeLogic`, `UncleLogic.OpenHomeGate`), the scrapyard's gate (`ScrapYard.GateOpen`, which only opens), and the border gate (`BorderLogic.OpenGate`, `CloseGate`). The script `ShopGate` sits on some of these gate objects (which ones is scene data; the debug console's `world gates` lists them); it has only `OnCollisionEnter`.
- `ShopGate.OnCollisionEnter` calls `iTween.Stop` on the gate for every hit by an object that is not tagged `Player`, such as the car or a thrown item, whichever way the gate moves. A gate that is opening stops where it is and stays half open; the game does not start the movement again.
- With the fix `FixGateOpening.Keep` skips the method for every hit except one on a shop gate that is closing (`Store.gateObj` is the gate and `gateClosed` is set), where the stop keeps the gate from shutting on the hit object. A gate that is opening runs to its end. The town and home gates have no state that says whether they open or close; they are closed out of sight and opened for the player, so they never stop.

## Fix: Economy state 6 never rolled

Source: `src/Game/World/FixEconomyState6.cs`, `src/Game/World/FixEconomyState6.Patch.cs`.

Game behavior behind the mod Fix: Economy state 6 never rolled (`EconomyState6Fix`), from the code of game 1.0.

- `RouteGenerator.GenerateMarketEconomies` rolls the trip's economy state with `Random.Range(1, 6)`, whose upper bound is exclusive, so the state is 1 to 5 ([Region and economy](#region-and-economy)).
- State 6 is complete in the code: the method's own `economyState == 6` branch right after the roll (`EconomyState6`, the shops' "(X)" card), a sixth stock and price table in every `Store.Set<Country>Values` ([economy-states.md](../economy-states.md#state-6)), and a sixth row of the banned goods in `BorderLogic.Start` ([border.md](border.md#banned-goods-at-the-borders)). Without it every border post has one good that it never bans.
- With the fix `FixEconomyState6.RollEnd` raises the roll's upper bound to 7, so the state is 1 to 6. It acts at the next roll: a new game or a start at home; a trip under way keeps its saved state. A saved state 6 loads with the fix off too, since the game's own branches handle it.
- The motel newspaper (`Newspaper`, [motel.md](motel.md#newspaper-in-every-language)) has headlines for state 6 too (`EconomyState6`, `EconomyState6_FromStart`), but its `Start` coroutine tests `economyState == 5` twice in each of its two chains (at the morning and otherwise), so state 6 reaches neither and the paper keeps its scene text. With the fix `FixEconomyState6.NewspaperState` turns the constant of each second test into 6.
- Fuel price by economy and Part prices by economy have no price step for state 6 and keep the game's prices in it ([economy.md](economy.md#price-step-per-country-and-economy-state)).
