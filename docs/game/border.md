# Border

Mods of the border control (`src/Game/Border`): Car search is skipped, Fines are nullified, Stolen goods are ignored, the border automation (Passport handed over automatically, Border fines paid automatically, Handbrake released after border control), Fix: Roof rack baskets in the border search, Fix: Roof rack baskets for the Bootlegger achievement, Fix: Unpaid items in baskets in the border search, Fix: Bootlegger achievement after a border fine, Fix: Error at the border window with empty hands, Fix: Fine paid during the guard's speech, and Fix: Alcohol always banned at the last borders. Facts are derived from the code and the scene data of game 1.0. Goods never banned and Stolen goods stay change the world rather than the border control and are in [world.md](world.md); the automatic route choice at the border is in [route.md](route.md); the wallet in [economy.md](economy.md).

## Fines and searches in the game

- Driving fines: `CarLogic.penaltyFare` rises by 10 for each red light (`TrafficLightPenalty`) and each collision with another car faster than `CarCollisions.fineVelocity`; the border charges it (`DrivingFine`), also when the guard does not search. It also raises the chance of a search. It is not saved.
- Goods: the boot and crate searches (`PerformBootSearch`, `PerformCrateSearch`) take away banned trade goods and unpaid items and count them (an item that is not a trade good and has `ObjectPickup.isPurchased` false counts as stolen; Stolen goods are ignored makes the searches read it as paid, so stolen goods stay, cost nothing, and the guard says nothing about them); `BannedGoodsSearch` then charges 10 per item. Without enough money the fine is owed at the next border (`RepayFine`, not saved).
- What the boot search sees: `PerformBootSearch` looks only at the items lying directly in the boot's single slots (`InventoryLogic.inventorySlots`) and, in the large slots (`slot3x2x3`), only into baskets (object ID 210). An item that takes a larger slot is never checked, whether stolen or banned.
- With a roof rack fitted (`ExtraUpgrades.roofRackInstalled`) it checks the roof's single slots the same way; its loop over the roof's baskets reads the boot's large slots instead ([Fix: Roof rack baskets in the border search](#fix-roof-rack-baskets-in-the-border-search)).

- The check begins when the car drives into the border's trigger (`BorderLogic.OnTriggerEnter`, on the way home `DrivingBackTrigger` for a return border): with the border open `PapersPlease` sets `Director.isSatAtBorder` in its first step and `RestrictCarControl` puts the car into the border state (`CarLogic.BorderControlState`: handbrake, locked driver's door, no ignition); with a fine still owed `RepayFine` runs instead. It ends in `OpenGate`, which clears `isSatAtBorder`, lifts the border state, and sets `borderCrossed`. Without the money for a fine (`FinePaidInsufficiantFunds`) the car is released without `OpenGate`, so `isSatAtBorder` stays set. Time trial takes its start and end from these two flags ([route.md](route.md#time-trial)).

Karma, the overnight swap of stolen goods, is separate from the border: [world.md](world.md#stolen-goods-stay).

## Banned goods at the borders

The banned trade good (`BorderLogic.bannedNumber`) depends on two things only: the table slot a post looks up and the economy state. There is no random roll of its own, no day or rotation, and no per-post setting.

`BorderLogic.Start` runs 2.5 s after the post loads and takes the slot from the route level (`RouteGenerator.routeLevel`, the town the leg starts from: 0 Berlin, 1 Dresden, 2 Sturovo, 3 Letenye, 4 Dubrovnik, 5 Malko Tarnovo, 6 Istanbul; [route.md](route.md)), minus 1 when `Director.wakeUpInTown` is set. The game sets that flag when a saved game is continued in a town (`RouteGenerator.DresdenStart` … `IstanbulStart`) and never clears it in that session. The slot each post uses:

| Post | Slot without a load | Slot after continuing a game in a town |
|---|---|---|
| Dresden → Czechoslovakia | 1 | 0 |
| Sturovo → Hungary | 2 | 1 |
| Letenye → Yugoslavia | 3 | 2 |
| Dubrovnik → Bulgaria | 4 | 3 |
| Malko Tarnovo → Turkey | 5 | 4 |
| Istanbul → Bulgaria | 6 | 5 |
| Malko Tarnovo → Yugoslavia | 5 | 4 |
| Dubrovnik → Hungary | 4 | 3 |
| Letenye → Czechoslovakia | 3 | 2 |
| Sturovo → Germany | 2 | 1 |

Between Berlin and Dresden there is no post; slot 0 is reached only after a load.

Presumably the table is numbered by border, not by town: after a load the five onward posts use slots 0 to 4 and each finds an entry, the post into Turkey included; without a load every post uses the slot one higher, and the post into Turkey falls on slot 5, which has no entry. The code does not show which of the two paths was meant; it only shows that the same post can ban another good depending on whether the game was continued from a save.

Economy state (`RouteGenerator.economyState`): rolled 1 to 5 by `RouteGenerator.GenerateMarketEconomies` (`Random.Range(1, 6)`; 1 to 6 with [Fix: Economy state 6 never rolled](world.md#fix-economy-state-6-never-rolled)) when no state is saved or the route level is 0, else read from the save key `economyState`. The same number sets the shops' stock and prices ([economy.md](economy.md), [shops.md](shops.md)). The table has a sixth state that the game's roll never reaches.

Goods (`ObjectPickup.supplyNumber`): Al alcohol (0, the wine of the Bootlegger achievement), Ph pharmaceuticals (1), Co coffee (2), Te textiles (3), To tobacco (4), Me meat (5).

| Economy state | Slot 0 | Slot 1 | Slot 2 | Slot 3 | Slot 4 | Slot 5 | Slot 6 | Slot 5 with the fix | Slot 6 with the fix |
|---|---|---|---|---|---|---|---|---|---|
| 1 | To | Al | Ph | Co | Me | Al | Al | Te | Me |
| 2 | Te | Ph | Al | To | Co | Al | Al | Me | Al |
| 3 | Al | Me | To | Ph | Te | Al | Al | Co | Ph |
| 4 | Co | To | Me | Te | Al | Al | Al | Ph | To |
| 5 | Ph | Te | Co | Me | To | Al | Al | Al | Co |
| 6 (rolled only with the fix) | Me | Co | Te | Al | Ph | Al | Al | To | Te |

- Slots 0 to 4 are the game's table in `BorderLogic.Start`. Slots 5 and 6 have no entry there, so the post keeps the value saved with it in the scene data, which is 0 (alcohol) for every post. [Fix: Alcohol always banned at the last borders](#fix-alcohol-always-banned-at-the-last-borders) gives them the last two columns.
- With states 1 to 5 each slot has one good that is never banned (slot 0 meat, 1 coffee, 2 textiles, 3 alcohol, 4 pharmaceuticals); state 6 holds exactly these, so the game never bans them and Fix: Economy state 6 never rolled lets every slot ban each good.
- `BorderLogic.SpawnSignage` shows the sign of the good (`bannedSigns[bannedNumber]`); the searches take a trade good with this `supplyNumber` ([Fines and searches](#fines-and-searches-in-the-game)).
- The "(X)" card on a shop shelf (the good without stock, `Store.SpawnSupplies`) comes from the country's own table in `RouteGenerator.EconomyState1..6` and is not this good; the two are independent.
- Stolen goods are not a banned good: an item that is not a trade good and is unpaid is counted separately (see above), whatever the table says.
- Goods never banned ([world.md](world.md)) makes the searches match no good and leaves out the sign; Stolen goods are ignored only changes the stolen count. Neither changes the table, the economy state, or the save.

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

Derived from the code of game 1.0. The passport and the fine are handed over the way the player does it: the item is put into `DragRigidbody.isHolding1` and `BorderLogic.ActionRelay` (the click on the window) runs, so the search, the speech, and the gate continue as in the game. `ActionRelay` reads the item only from that slot, so it goes there for this one call and the slot then gets back what it held: an item in the player's hand stays there, and neither automation waits for a free hand. A passport or wallet carried in a side slot (`isHolding2`, `isHolding3`) is not handed over: that slot would keep pointing at it, and only the game's own drop clears it. The check runs every frame in a prefix on `BorderLogic.Update`.

### Passport handed over automatically

Source: `src/Game/Border/QolAutoPassport.cs`, `src/Game/Border/QolAutoPassport.Info.cs`.

- Passport handed over automatically (`AutoPassport`): when `readyToTakePapers` is set (after the greeting) and no fine is pending, the object `PassportStuff` is handed over, also while the player holds another item. It happens once per border visit.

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

## Fix: Fine paid during the guard's speech

Source: `src/Game/Border/FixBorderFineSpeech.cs`, `src/Game/Border/FixBorderFineSpeech.Rules.cs`, `src/Game/Border/FixBorderFineSpeech.Patch.cs`, `src/Game/Border/FixBorderFineSpeech.Info.cs`.

Game behavior behind the mod Fix: Fine paid during the guard's speech (`BorderFineSpeechFix`), from the code of game 1.0.

- The speeches for a driving fine (`DrivingFine`), stolen goods, and banned goods start `DialogueCheck`, which sets `isTalking` and `dialogueConvoItem`, then queue their lines and start `DialogueSpeech`, and set `readyToTakeWallet` and enable the window's collider at that same moment. Each line waits for a click, so the speech takes as long as the player needs; the last line asks for the money. `isTalking` and `dialogueConvoItem` are cleared together when the last line is dismissed (`dialogueSpeechComplete` is set then).
- A wallet handed over in between (`ActionRelay`, then `FinePaid`) clears `readyToTakeWallet`, disables the window, takes the money, and starts `NoSearch`. Its `DialogueCheck` sees the running speech, queues itself behind it, and `NoSearch` ends without `OpenGate`. Nothing starts it again: the barrier stays shut, neither the passport nor the wallet is accepted, and the car stays locked.
- With the fix, `FixBorderFineSpeech.Refuse` skips `ActionRelay` when `readyToTakeWallet` and `isTalking` are set and the wallet is in hand 1: nothing is taken, the wallet stays in the hand, and the click shows no note. After the speech the click works as usual. A passport handed over is not affected. Border fines paid automatically waits for the end of the speech anyway.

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

## Fix: Alcohol always banned at the last borders

Source: `src/Game/Border/FixBannedGoods.cs`, `src/Game/Border/FixBannedGoods.Rules.cs`, `src/Game/Border/FixBannedGoods.Patch.cs`.

Game behavior behind the mod Fix: Alcohol always banned at the last borders (`BannedGoodsFix`), from the code of game 1.0.

- The posts that look up slot 5 or 6 ([Banned goods at the borders](#banned-goods-at-the-borders)): without a load the post into Turkey and the homebound post out of Malko Tarnovo (slot 5) and the post out of Istanbul (slot 6); after continuing a game in a town the post out of Istanbul (slot 5). The game's table has no entry for them, so they ban alcohol in every economy state.
- With the fix `FixBannedGoods.Set` runs in the start coroutine of `BorderLogic` after the game's table and before the sign (`SpawnSignage`), with the post and the slot the game computed. For slots 5 and 6 it sets `bannedNumber` from `FixBannedGoodsRules`; slots 0 to 4 keep the game's good.
- Slot 5 holds, per economy state, the good missing from that state's slots 0 to 4, so slots 0 to 5 hold every good once per state and once per slot. Slot 6 holds another good in each state than slot 5, every good once over the six states.
- Alcohol is banned at these posts in one state each (slot 5 in state 5, slot 6 in state 2) instead of always. The Bootlegger achievement needs banned wine at the post (`BorderLogic.WineAchievementCheck` runs only when `bannedNumber` is 0); its logic is unchanged, but these posts offer it in those states only.
- The good is set when the post starts; a post already standing keeps its good. Goods never banned still leaves out the sign and matches no good.
