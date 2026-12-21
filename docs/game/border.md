# Border

Mods of the border control (`src/Game/Border`): Car search is skipped, Fines are nullified, Stolen goods are ignored, the border automation (Passport handed over automatically, Border fines paid automatically, Handbrake released after border control), Fix: Roof rack baskets in the border search, Fix: Roof rack baskets for the Bootlegger achievement, Fix: Unpaid items in baskets in the border search, Fix: Bootlegger achievement after a border fine, and Fix: Error at the border window with empty hands. Facts are derived from the code and the scene data of game 1.0. Goods never banned and Stolen goods stay change the world rather than the border control and are in [world.md](world.md); the automatic route choice at the border is in [route.md](route.md); the wallet in [economy.md](economy.md).

## Fines and searches in the game

- Driving fines: `CarLogic.penaltyFare` rises by 10 for each red light (`TrafficLightPenalty`) and each collision with another car faster than `CarCollisions.fineVelocity`; the border charges it (`DrivingFine`), also when the guard does not search. It also raises the chance of a search. It is not saved.
- Goods: the boot and crate searches (`PerformBootSearch`, `PerformCrateSearch`) take away banned trade goods and unpaid items and count them (an item that is not a trade good and has `ObjectPickup.isPurchased` false counts as stolen; Stolen goods are ignored makes the searches read it as paid, so stolen goods stay, cost nothing, and the guard says nothing about them); `BannedGoodsSearch` then charges 10 per item. Without enough money the fine is owed at the next border (`RepayFine`, not saved).
- What the boot search sees: `PerformBootSearch` looks only at the items lying directly in the boot's single slots (`InventoryLogic.inventorySlots`) and, in the large slots (`slot3x2x3`), only into baskets (object ID 210). An item that takes a larger slot is never checked, whether stolen or banned.
- With a roof rack fitted (`ExtraUpgrades.roofRackInstalled`) it checks the roof's single slots the same way; its loop over the roof's baskets reads the boot's large slots instead ([Fix: Roof rack baskets in the border search](#fix-roof-rack-baskets-in-the-border-search)).

- The check begins when the car drives into the border's trigger (`BorderLogic.OnTriggerEnter`, on the way home `DrivingBackTrigger` for a return border): with the border open `PapersPlease` sets `Director.isSatAtBorder` in its first step and `RestrictCarControl` puts the car into the border state (`CarLogic.BorderControlState`: handbrake, locked driver's door, no ignition); with a fine still owed `RepayFine` runs instead. It ends in `OpenGate`, which clears `isSatAtBorder`, lifts the border state, and sets `borderCrossed`. Without the money for a fine (`FinePaidInsufficiantFunds`) the car is released without `OpenGate`, so `isSatAtBorder` stays set. Time trial takes its start and end from these two flags ([route.md](route.md#time-trial)).

Karma, the overnight swap of stolen goods, is separate from the border: [world.md](world.md#stolen-goods-stay).

## Car search is skipped

Source: `src/Game/Border/CheatNoBorderSearch.cs`, `src/Game/Border/CheatNoBorderSearch.Patch.cs`.

The hook is listed in [architecture.md](../architecture.md#hooks).

Cheat: the border guard never searches the boot or the crates and always lets the car through with the game's "all OK", even with contraband or stolen goods.

### How it works

- After reading the papers, `BorderLogic.ReadThroughPapers` (a coroutine) decides by chance whether the guard searches the boot (`searchState` 1) or the crates (2) and starts `GuardToBoot`; otherwise it starts `NoSearch`. When the guard reaches the boot, `GuardArrivedAtBoot` runs `PerformBootSearch` or `PerformCrateSearch`, which find banned goods (`bannedNumber`) and unpaid, stolen goods (`isPurchased` false).
- The cheat replaces all six `StartCoroutine("GuardToBoot")` in the coroutine with `StartCoroutine("NoSearch")`. The guard stays put and the game's no-search path runs: it opens the gate (`OpenGate`) and runs `WineAchievementCheck`.
- Contraband and stolen goods are detected only by the two searches, so they pass. Unpaid fines and driving fines are separate border steps and stay unchanged.

### Achievements

The achievement logic is unchanged. `WineAchievementCheck` runs on the no-search path as in the game, so with this cheat every border passage counts as unchecked.

### Chance of a search

- Without a driving fine the roll is 0 to 99 plus 5 per annoyed motel guest (`Director.guestAnnoyance`, capped at 100), and up to 75 means no search, so 16 or more annoyed guests make every roll a search.

## Fines are nullified

Source: `src/Game/Border/CheatNoBorderFines.cs`, `src/Game/Border/CheatNoBorderFines.Patch.cs`.

- Fines are nullified keeps `penaltyFare` at 0 and clears both counters before the charge; found items are still taken away.

## Stolen goods are ignored

Source: `src/Game/Border/CheatIgnoreStolenGoods.cs`, `src/Game/Border/CheatIgnoreStolenGoods.Patch.cs`.

- In `BorderLogic.PerformBootSearch` and `PerformCrateSearch` the mod makes the searches read every item as paid, so stolen goods stay, cost nothing, and the guard says nothing about them (see [Fines and searches in the game](#fines-and-searches-in-the-game)). It does not change the karma.

## Border automation

Source: `src/Game/Border/HelperBorderWindow.cs` (handing an item to the border window), with the shared hook `src/Game/Shared/Hooks/BorderUpdate.cs`.

Derived from the code of game 1.0. The passport and the fine are handed over the way the player does it: the item is put into `DragRigidbody.isHolding1` and `BorderLogic.ActionRelay` (the click on the window) runs, so the search, the speech, and the gate continue as in the game. The check runs every frame in a prefix on `BorderLogic.Update`.

### Passport handed over automatically

Source: `src/Game/Border/QolAutoPassport.cs`, `src/Game/Border/QolAutoPassport.Info.cs`.

- Passport handed over automatically (`AutoPassport`): when `readyToTakePapers` is set (after the greeting) and no fine is pending, the object `PassportStuff` is handed over, unless the player holds another item (the automation waits until the hand is free). It happens once per border visit.

### Border fines paid automatically

Source: `src/Game/Border/QolAutoPayFines.cs`, `src/Game/Border/QolAutoPayFines.Info.cs`.

- Border fines paid automatically (`AutoPayFines`): when `readyToTakeWallet` is set, the speech is finished (or 6 seconds passed), the car is within 25 m of the window, and the wallet holds at least the fine (found goods times 10, otherwise `penaltyFare`, as `FinePaid` computes it), the wallet is handed over. With too little money nothing happens and the game's flow stays: you click the wallet yourself and get the game's "cannot pay" scene (`FinePaidInsufficiantFunds`). Handing it over would not help: that scene sets `readyToTakeWallet` again, and the automation would repeat it every frame. No fine (0) is never paid.

### Handbrake released after border control

Source: `src/Game/Border/QolBorderDriveOn.cs`, `src/Game/Border/QolBorderDriveOn.Info.cs`.

- Handbrake released after border control (`BorderDriveOn`): enters driving mode once when the border lets the car pass, so the player need not click the steering wheel or the handbrake. Derived from the code of game 1.0:
  - At the border: when the car enters the border's trigger, `BorderLogic.OnTriggerEnter` starts `PapersPlease`, which sets `Director.isSatAtBorder`, and `RestrictCarControl`, whose `CarLogic.BorderControlState` runs `DrivingStop` (handbrake applied, driving mode off), locks the driver's door, and sets `IgnitionLogic.preventIgnition`. The engine keeps running: the key cannot be turned while `preventIgnition` is set. While `isSatAtBorder` is set, the steering wheel and the handbrake lever only play their error sound.
  - The controls: greeting, passport (`ReadThroughPapers`), the search roll, the guard walking to the boot and the search (`GuardToBoot`, `PerformBootSearch`, `BannedGoodsSearch`), the fines (`FinePaid`), then `NoSearch`, which hands the passport back and calls `OpenGate` when that tween completes.
  - The release is the main branch of `BorderLogic.OpenGate`, which runs only with a route chosen (otherwise it asks for one, and `Update` calls it again once a route exists): it clears `isSatAtBorder`, starts the gate's 5 s opening tween, sets `borderCrossed`, and calls `BorderControlStateOff` (door unlocked, `preventIgnition` cleared). `borderCrossed` is set nowhere else and never cleared. Without enough money for the fine (`FinePaidInsufficiantFunds`) `BorderControlStateOff` runs but `isSatAtBorder` stays set and the gate stays shut; that is no release.
  - The mod watches `borderCrossed` of each border in the prefix on `BorderLogic.Update` and, on the frame it turns true, sends the steering wheel its `Trigger`, as a click does (`WheelLogic.Trigger` -> `CarLogic.DrivingGo`: handbrake released with its animation and sound, camera following the car, driving mode on; Close boot and bonnet and Doors close when driving off act as well). The gate is still opening then; the car only moves when the player accelerates.
  - It does nothing when the player is not in the driver's seat, the engine is off, or the player already drives. When the wheel's click would fail for another reason (`isSatAtBorder` still set, `preventHandBrake`, the handbrake lever not at its applied position), it tries again on each frame for 3 seconds, then gives up. It acts once per border.
  - It works with or without the other border automation mods, since it only reads the result of `OpenGate`, whoever triggered it.
  - With debug messages on, the lines start with `Handbrake released after border control:`: `border released the car`, `driving mode entered`, and `driving mode not entered (…)` with the reason (`not in the driver's seat`, `engine off`, `already driving`, `border`, `handbrake blocked`, `handbrake lever busy`); while it waits, the log gets `waiting (…)`.

- Search odds, fine amounts, achievements, and the other border mods are untouched.

## Fix: Roof rack baskets in the border search

Source: `src/Game/Border/FixBorderRoofSearch.cs`, `src/Game/Border/FixBorderRoofSearch.Patch.cs`.

Game behavior behind the mod Fix: Roof rack baskets in the border search (`BorderRoofSearchFix`), from the code of game 1.0.

- With a roof rack, `BorderLogic.PerformBootSearch` runs its basket loop a second time for the roof: the loop counts up to the roof's number of large slots (`roofInventory`'s `InventoryLogic.slot3x2x3`) but reads `bootInventory`'s `slot3x2x3[m]`. Boot and roof have four large slots each, so the index stays in range.
- The boot's baskets are therefore searched twice. The guard's removal (`ObjectPickup.BorderRemoveFromInventory`, a coroutine) has not taken a found good out of the basket yet when the second loop runs, so each banned good in a boot basket counts twice in `bannedGoodsFound`, and `BannedGoodsSearch` charges 20 instead of 10 for it. Baskets on the roof rack are never searched: banned and stolen goods in them pass.
- The fix passes the roof's inventory to that loop (`FixBorderRoofSearch.Inventory` after the loop's `ldloc bootInventory`), so the boot's baskets count once and the roof's are searched. The unpaid test of the goods in the baskets is a separate fix, [Fix: Unpaid items in baskets in the border search](#fix-unpaid-items-in-baskets-in-the-border-search), which works with this one.
- `BorderLogic.WineAchievementCheck` has the same loop; [Fix: Roof rack baskets for the Bootlegger achievement](#fix-roof-rack-baskets-for-the-bootlegger-achievement) corrects it, since achievement logic changes only in a mod made for it.

## Fix: Roof rack baskets for the Bootlegger achievement

Source: `src/Game/Border/FixBootleggerRoof.cs`, `src/Game/Border/FixBootleggerRoof.Patch.cs` (the site search is shared with Fix: Roof rack baskets in the border search, `FixBorderRoofSearchPatch.RoofLoop`).

Game behavior behind the mod Fix: Roof rack baskets for the Bootlegger achievement (`BootleggerRoofFix`), from the code of game 1.0.

- The achievement Bootlegger ("Smuggle 6 bottles of wine through a single checkpoint", `ACH_CHAL_1`) is counted by `BorderLogic.WineAchievementCheck`. The no-search path (`NoSearch`) starts it when wine (trade good 0) is the banned good. It counts the banned goods in the boot's single slots, in the boot's baskets, on the roof rack's single slots, and in the roof's baskets; at 6 or more it sends `SmugglerAchievement` to the Steam object, which sets `SteamStatsAndAchievements._smuggledWine`; that script's achievement check unlocks the achievement from the flag later.
- Its roof basket loop reads the boot's large slots (`bootInventory`'s `slot3x2x3[m]`), as in the border search: wine in the boot's baskets counts twice, wine in baskets on the roof rack not at all.
- The fix passes the roof's inventory to that loop (`FixBootleggerRoof.Inventory`), so every bottle counts once wherever it lies.

## Fix: Error at the border window with empty hands

Source: `src/Game/Border/FixBorderWindow.cs`, `src/Game/Border/FixBorderWindow.Patch.cs`.

Game behavior behind the mod Fix: Error at the border window with empty hands (`BorderWindowFix`), from the code of game 1.0.

- A click on the guard's window (`ActionRelay`, which sends `ActionRelay` to the `BorderLogic`) hands over what the player holds: with `readyToTakePapers` set (after the greeting) the item in hand 1 named `PassportStuff`, with `readyToTakeWallet` set (a fine is due) the item named `Wallet`.
- Both tests read `DragRigidbody.isHolding1.name` without testing for an empty hand. With the flag set and nothing in hand 1 the click throws a `NullReferenceException` (logged; the click does nothing else, and the window handles the next click as usual).
- With the fix, `FixBorderWindow.HeldName` replaces the two reads and gives an empty hand the name "", which matches neither item.

## Fix: Unpaid items in baskets in the border search

Source: `src/Game/Border/FixBorderBasketUnpaid.cs`, `src/Game/Border/FixBorderBasketUnpaid.Patch.cs`.

Game behavior behind the mod Fix: Unpaid items in baskets in the border search (`BorderBasketUnpaidFix`), from the code of game 1.0.

- In `PerformBootSearch` an item in a single slot of the boot or on the roof rack is tested like this: a trade good is taken when it is banned; any other item is taken and counted as stolen when it is unpaid (`isPurchased` false). Trade goods are tested only for being banned.
- The loops over the goods inside a basket (`objectID` 210, in a large slot of the boot or the roof rack) have the unpaid test inside the trade-good branch, as the `else` of the banned test: an unpaid trade good that is not banned counts as stolen, and an unpaid item that is not a trade good, such as a bottle of oil, passes unchecked. The boot's and the roof's basket loops are the same.
- These loops read only the basket's small slots (the `inventorySlots` of the basket's inventory). An item too large for them, such as a repair kit, lies in the basket's large slot and is not searched at all, with or without the fix.
- With the fix, the jump of the trade-good test in those two loops sends an item that is not a trade good into the game's own unpaid test while the mod is on (`FixBorderBasketUnpaid.On`). It is then counted and taken like in a single slot; what the game does for trade goods is not changed. The mod does not depend on [Fix: Roof rack baskets in the border search](#fix-roof-rack-baskets-in-the-border-search), which makes the roof's loop read the roof's baskets; with both on, the baskets of the boot and of the roof are searched once each.

## Fix: Bootlegger achievement after a border fine

Source: `src/Game/Border/FixBootleggerFine.cs`, `src/Game/Border/FixBootleggerFine.Patch.cs`.

Game behavior behind the mod Fix: Bootlegger achievement after a border fine (`BootleggerFineFix`), from the code of game 1.0.

- The coroutine `BorderLogic.NoSearch` runs when the guard does not search and after a search whose fine was paid (`BannedGoodsSearch` and the fine's payment both end in it). With wine banned (`bannedNumber` 0) it first calls `WineAchievementCheck`, which adds the wine it finds in the car to `bannedGoodsFound`, sends `SmugglerAchievement` at 6 or more (the Bootlegger achievement), and sets the counter to 0. Only after that call does `NoSearch` set `bannedGoodsFound` and `stolenGoodsFound` to 0.
- After a search that found goods, `bannedGoodsFound` still holds the count of the goods the guard took (the fine is charged from it). When the fine is paid, `NoSearch` runs with that count in place: 6 bottles taken by the guard make the check reach 6 and unlock the achievement for wine that was not smuggled through anything.
- With the fix, `FixBootleggerFine.Reset` sets `bannedGoodsFound` to 0 in front of the call of `WineAchievementCheck`, so the check counts only the wine that is in the car. The game's own reset after it stays.
