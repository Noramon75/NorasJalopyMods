# Border fines, illegal goods, and money

Game behavior behind the mods No border fines, No illegal goods, Infinite money, and the border automation (Hand over the passport, Pay border fines, Choose a route), derived from the code of game 1.0 (2026-11-27); not yet checked in game. The border search itself: [no-border-search.md](no-border-search.md).

## Fines

- Driving fines: `CarLogic.penaltyFare` rises by 10 for each red light (`TrafficLightPenalty`) and each collision with another car faster than `CarCollisions.fineVelocity`; the border charges it (`DrivingFine`), also when the guard does not search. It also raises the chance of a search. It is not saved.
- Goods: the boot and crate searches (`PerformBootSearch`, `PerformCrateSearch`) take away banned trade goods and unpaid items and count them (an item that is not a trade good and has `ObjectPickup.isPurchased` false counts as stolen; Ignore stolen goods makes the searches read it as paid, so stolen goods stay, cost nothing, and the guard says nothing about them); `BannedGoodsSearch` then charges 10 per item. Without enough money the fine is owed at the next border (`RepayFine`, not saved).
- No border fines keeps `penaltyFare` at 0 and clears both counters before the charge; found items are still taken away.

## Illegal goods

- `BorderLogic.bannedNumber` is the banned trade good (`supplyNumber` 0..5) of the border, set from the route level and the economy state; the border shows its sign (`SpawnSignage`), and the searches compare each good with it.
- No illegal goods makes the comparisons of the boot and crate search match no good and leaves out the sign. The smuggler achievement check (`WineAchievementCheck`) is left as it is.

## Money

- The wallet (`Wallet.totalWealth`, an integer) changes only through `Wallet.ChangeMoneyPart2`, which adds `incomingFunds`: buying, selling, fines, picked-up cash, and loading a save.
- Infinite money makes the result always 10000, which the next save stores. Shops buy from you only up to their own cash (`Shop.shopCash`, 200–600).

## Border automation

Derived from the code of game 1.0 (2026-11-28); not yet tried in game. The passport and the fine are handed over the way the player does it: the item is put into `DragRigidbody.isHolding1` and `BorderLogic.ActionRelay` (the click on the window) runs, so the search, the speech, and the gate continue as in the game. The check runs every frame in a prefix on `BorderLogic.Update`.

- Hand over the passport automatically (`AutoPassport`): when `readyToTakePapers` is set (after the greeting) and no fine is pending, the object `PassportStuff` is handed over, unless the player holds another item (the automation waits until the hand is free). It happens once per border visit.
- Pay border fines automatically (`AutoPayFines`): when `readyToTakeWallet` is set, the speech is finished (or 6 seconds passed), the car is within 25 m of the window, and the wallet holds at least the fine (found goods times 10, otherwise `penaltyFare`, as `FinePaid` computes it), the wallet is handed over. With too little money nothing happens and the game's flow stays: you click the wallet yourself and get the game's "cannot pay" scene (`FinePaidInsufficiantFunds`). Handing it over would not help: that scene sets `readyToTakeWallet` again, and the automation would repeat it every frame. No fine (0) is never paid.
- Choose a route automatically (`AutoRoute`): prefix on `BorderLogic.OpenGate`. Without a selected route (`RouteGenerator.routeGenerated` false) the first usable map relay of `mapText1..3` (distance above 0, not locked; normally route 1) is chosen with `MapRelay.LockMap()`; because `MapRelay.Update` starts the route only while the map page is open, the work of its `SpawnRoute` coroutine is done at once (`routeChosenLength`, `isMorning = false`, the uncle's `OpenHomeGate`, `SpawnRoute1/2/3`) and `loadRouteGo` is set so it cannot run twice. The original `OpenGate` then opens the gate immediately. Not on the way home from the last country (the map shows no routes there).
- Search odds, fine amounts, achievements, and the other border mods are untouched.
