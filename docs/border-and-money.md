# Border fines, illegal goods, and money

Game behavior behind the mods No border fines, No illegal goods, and Infinite money, derived from the code of game 1.0 (2026-11-27); not yet checked in game. The border search itself: [no-border-search.md](no-border-search.md).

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
