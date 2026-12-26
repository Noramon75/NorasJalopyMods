# Border

Mods of the border control (`src/Game/Border`): the parts of Hard mode's border control, Car search is skipped, Fines are nullified, Stolen goods are ignored, the border automation (Passport handed over automatically, Border fines paid automatically, Handbrake released after border control), Fix: Roof rack baskets in the border search, Fix: Roof rack baskets for the Bootlegger achievement, Fix: Unpaid items in baskets in the border search, Fix: Border search checks every slot size, Fix: Bootlegger achievement after a border fine, Fix: Error at the border window with empty hands, Fix: Fine paid during the guard's speech, and Fix: Alcohol always banned at the last borders. Facts are derived from the code and the scene data of game 1.0. Goods never banned and Stolen goods stay change the world rather than the border control and are in [world.md](world.md); the automatic route choice at the border is in [route.md](route.md); the wallet in [economy.md](economy.md).

## Fines and searches in the game

- Driving fines: `CarLogic.penaltyFare` rises by 10 for each red light (`TrafficLightPenalty`) and each collision with another car faster than `CarCollisions.fineVelocity`; the border charges it (`DrivingFine`), also when the guard does not search. It also raises the chance of a search. It is not saved.
- Goods: the boot and crate searches (`PerformBootSearch`, `PerformCrateSearch`) take away banned trade goods and unpaid items and count them (an item that is not a trade good and has `ObjectPickup.isPurchased` false counts as stolen; Stolen goods are ignored makes the searches read it as paid, so stolen goods stay, cost nothing, and the guard says nothing about them); `BannedGoodsSearch` then charges 10 per item. Without enough money the fine is owed at the next border (`RepayFine`, not saved).
- What the boot search sees: `PerformBootSearch` looks only at the items lying directly in the boot's single slots (`InventoryLogic.inventorySlots`) and, in the large slots (`slot3x2x3`), only into baskets (object ID 210). An item that takes a larger slot is never checked, whether stolen or banned ([Fix: Border search checks every slot size](#fix-border-search-checks-every-slot-size)).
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
- Hard mode looks the goods up by the post's border instead (the town of its hub, slot border - 1, in Hard+ also slot border), and in Hard the marks show only after the motel newspaper was read ([world.md](world.md#hard-mode)).
- Goods never banned ([world.md](world.md)) makes the searches match no good and leaves out the sign; Stolen goods are ignored only changes the stolen count. Neither changes the table, the economy state, or the save.

## Hard mode border control

The stricter border control of Hard mode ([world.md](world.md#hard-mode)) is split into mods of their own, the group Hard mode on the app's Debug page (shown in the debug console build only), each an on/off switch: Border always searches (`BorderAlwaysSearch`), Border search includes the ground (`BorderGroundSearch`), Border barrier faster (`BorderBarrierSpeed`), Barrier closes behind the car (`BorderCloseBehind`), and Border zone (`BorderZone`); beside them the display Border boxes shown (`BorderBoxes`, usable with Hard mode, not turned on by it); sources `src/Game/Border/BigBorder*`.

- They are usable only with Hard mode (`ModInfo.OnlyWith`) and required by it in both levels, so switching Hard mode on turns them on and keeps them on, and switching it off turns them off; the game applies both to a hand-edited `mods.ini` (`ModCatalog.Enforce`).
- Only the debug console build shows them (`ModInfo.DebugOnly`), in the app and the in-game menus right after Hard mode, greyed while Hard mode keeps them on; its option "Allow all mods in Hard mode" (`HardModeAllowAll`) lifts that, so each can be switched alone while Hard mode is on. The release build shows none of them but writes and reads them like any other mod.
- Border always searches and Border search includes the ground cannot be on together with Car search is skipped. Border always searches prevents the Bootlegger achievement (the game counts the smuggled wine only when the car is not searched); since its entry is hidden in the release build, Hard mode's entry carries the same trophy.

### Border always searches

Source: `src/Game/Border/BigBorderAlwaysSearch.cs`, `src/Game/Border/BigBorderAlwaysSearch.Patch.cs`.

- Every check, outbound and homebound, is the boot search (`searchState` 1): in the roll of `ReadThroughPapers` each `StartCoroutine("NoSearch")` starts `GuardToBoot` instead, and at the boot `GuardArrivedAtBoot` finds `searchState` set to 1 whatever the roll chose. The boot search covers the boot, the roof rack, and the baskets; the crate search (single slots only) is never used.
- A search without goods ends in `NoSearch` as in the game, which charges a driving fine and opens the gate; found goods are fined and removed as usual.
- The game sends the guard back to his place only in the fine branches (`BannedGoodsFound`, `StolenGoodsFound`, `StolenAndBannedGoodsFound`, `DrivingFine`); after a search without goods his `AIFollow.target` stays the car's `bootStandingLoc`, so he stands behind the car and blocks it reversing. With the mod on, the prefix of `OpenGate` (`BorderOpenGate`) sends a guard whose target is the boot back to `guardPostNode` (debug line `Border always searches: the guard of ... walks back to his place`).
- Bootlegger: `WineAchievementCheck` counts the wine only on the no-search path, and after a search the guard has taken it, so the achievement cannot be earned.
- With debug messages on, the lines start with `Border always searches:`.

### Border search includes the ground

Source: `src/Game/Border/BigBorderGroundSearch.cs`, `src/Game/Border/BigBorderGroundSearch.Rules.cs`, with the shared hooks `src/Game/Shared/Hooks/BorderSearchDone.cs` and `BorderUpdate.cs`.

- When the guard searches (with Border always searches at every check), the mod also looks at the items in the post's search box (a square aligned with the gate, reaching 30 m from the post in every direction, so 60 m by 60 m, and 10 m up and down; see [Border zone](#border-zone) for the gate's frame) that lie free: dropped on the ground or loose in the car's cabin (a dropped item has no parent), in the player's hands, and in a basket that lies free or is carried (its places of every size, `Cargo`). Items in the slots of the boot and the roof rack are the game's search; fitted parts, shop shelves, and the props of the towns have a parent and are never looked at.
- It takes what the car search takes: a trade good banned at the post (also Hard+'s second banned good; none with Goods never banned) and an item that is not a trade good and is unpaid (none with Stolen goods are ignored). The car key, the passport, the wallet, parts fitted in the engine or a gate lock, and items being removed stay.
- What it finds is counted into `bannedGoodsFound` and `stolenGoodsFound` before the guard announces the fine, so the speech, the fine, and Fines are nullified cover it as goods from the boot. Free items are taken out of the hands and destroyed; items in a basket leave it the way the boot search removes them (`BorderRemoveFromInventory`). An unpaid basket that still holds other items stays.
- The items that already lie free in the search box when a post is first seen are its scenery and are never taken.
- It runs at the start of `BorderLogic.BannedGoodsSearch`, before Fines are nullified clears the counters; the Bootlegger achievement is untouched (the wine check reads only the boot and the roof rack).
- With debug messages on, the lines start with `Border search includes the ground:`.

### Border barrier faster

Source: `src/Game/Border/BigBorderBarrierSpeed.cs`, `src/Game/Border/BigBorderBarrierSpeed.Patch.cs`.

- `BorderLogic.OpenGate` and `CloseGate` move the barrier with a tween of 5 s; with the mod on it takes 3 s, at every post and in both directions. The homebound posts close through `CloseGate` (`closeBorder`), so their closing is as fast, and so is the closing of [Barrier closes behind the car](#barrier-closes-behind-the-car).

### Barrier closes behind the car

Source: `src/Game/Border/BigBorderCloseBehind.cs`, `src/Game/Border/BigBorderCloseBehind.Rules.cs`, with the shared hook `src/Game/Shared/Hooks/BorderUpdate.cs`.

- In the game only the five homebound posts close their barrier behind the car: their child `closeBorder`, a trigger about 7 m past the post, calls `CloseGate` when the released car enters it. The outbound posts have no such trigger, and their barrier stays open once `OpenGate` has run.
- The mod watches every post without a `closeBorder` child in the prefix on `BorderLogic.Update`. On the frame `borderCrossed` turns true it records the gate plane: a point at the gate and the horizontal direction from the car, which stands at the window, to the gate. Once the box around all solid colliders of the car (body, wheels, the load on the roof rack) lies wholly beyond that plane by more than 1 m, it calls `CloseGate` once. The box is never smaller than the car, so the barrier does not close onto it.
- `CloseGate` tweens the gate to `gatePos[0]`, a local position stored in the scene. Sturovo's outbound post, the first border of every run, has `gatePos[0]` left at (0, 0, 0), which the game never notices because it never closes an outbound barrier; the gate would move to the town's origin. Every other post's `gatePos[0]` is the gate's place as it stands in the scene, so with this mod or Border zone on, a post first seen before its check whose `gatePos[0]` is (0, 0, 0) gets the gate's local position at that moment (`HelperBorderGate`).
- Reversing into the closed barrier is the same as at a homebound post. The homebound posts keep the game's own closing.
- With debug messages on, the lines start with `Barrier closes behind the car:`.

### Border zone

Source: `src/Game/Border/BigBorderZone.cs`, `src/Game/Border/BigBorderZone.Rules.cs`, with the shared hook `src/Game/Shared/Hooks/BorderUpdate.cs`.

- In the game a post stays open for good once it has released the car (`borderCrossed`): goods put down before the check can be fetched and loaded again afterwards. The mod gives every post, outbound and homebound, three boxes, all aligned with its gate (`HelperBorderBoxes`):
  - The check box is the game's own trigger collider of the post, near the window; its `OnTriggerEnter` starts the check, unchanged.
  - The zone box is the lane between the booth and the fence, taken from the guard's window: along the driving direction from 1.8 m behind the window to 1.5 m beyond the gate, across it from the window's side (the booth's window plane is one edge) 4.5 m into the lane, towards the gate's side. A window less than 0.5 m from the gate's line has no side to go from: the box is then 4.5 m wide and centred on the gate.
  - The search box is the square of the ground search (see Border search includes the ground): 30 m from the post in every direction.
  - A post can have its own zone and search box (`HelperBorderBoxes.Presets`, keyed by the post's parent and its way), where the derived ones do not fit its buildings; they replace the derived boxes of that post.
- A post's frame is read from its own objects the first time it is seen, and it moves along with the post: after a night in a town's motel `BedLogic` puts the whole town, which stands thousands of units away when the player came by car, at the world's origin. The gate's closed place is `gatePos[0]` in the gate's parent's space (the gate's place when that is unset). The barrier's arm is the gate's mesh with the longest horizontal extent; the driving direction is the horizontal perpendicular of its axis, turned to point from the guard's window to the gate: a car always drives towards the barrier, and the window stands on the side of the approach at every post. An arm outside 3 m to 10 m, or no mesh, falls back to the direction from the window to the gate (from the trigger when the post has no window). The window's place along the direction and to its side is read from the post's `windowRelay` (else `window`) and gives the zone box. Return posts have the booth on the other side; the frame follows the post's own objects, so the box is mirrored with them, turned 180° by the same rule. Where a car stands plays no part in the direction: the post's trigger reaches past the window, so a car driven up stops further on than one placed at the window.
- Once the post has released the car, the crossing ends when the car with the player in the driver's seat leaves the zone box backwards or to the side, or when the player on foot leaves it in any direction. Driving forward out of the box is the normal crossing; after it the box stays watched: when the player or the car comes back into it and leaves again, the crossing ends too (while the car stands beyond the box without its driver, the player who left it there and walks back is judged by the box alone).
- When a crossing ends, the post re-arms: a search still running (`GuardToBoot`, `BannedGoodsSearch`, `NoSearch`) is stopped, `borderCrossed`, the papers and wallet requests, the search state and counters, and `Director.isSatAtBorder` are cleared, the uncle may talk again, the guard walks back to his place (after a search without goods the game leaves him at the boot, and standing in the boot's trigger he would never notice arriving there for the next search), the guard's window collider (`windowRelay`, the click target for handing over the passport) is switched on again (the game turns it off at the handover and never on for the next check), and on an outbound post `RouteGenerator.borderOpen` is set again when this crossing's `OpenGate` cleared it. The barrier closes with `CloseGate` once no part of the car is within 1 m of the gate, so it never closes onto the car. The car that left the zone box backwards is outside the check box, and the game's own `OnTriggerEnter` runs the full check (search, ground search, fines) when it drives up to the window again.
- After a search without goods the guard stays at the boot, and `BootNavRelay` calls `GuardArrivedAtBoot` whenever he walks into the boot's trigger, also when the car moves under him (opening or shutting a door shakes it). The game then searches the boot a second time, after the crossing, and its `NoSearch` opens the barrier again. With the zone on, an arrival at a crossed post is ignored (`BorderGuardArrived`, prefix of `GuardArrivedAtBoot`; debug line `Border zone: the guard of ... reached the boot again after the check, no second search`).
- The zone never takes items. Walking back past the post while the car is beyond the closed barrier re-arms the post with the car on the other side: the car is locked out, and the way out is the reset to Berlin.
- The guard's window stays as it is; the game never turns it back either.
- With debug messages on, the lines start with `Border zone:`. The debug console's `border zone` shows each post's zone, and the switch Border boxes shown (also `border box all show`) draws the three boxes as see-through cubes, the check box purple, the zone box brown, the search box yellow ([dev-console.md](../dev-console.md)).

### Tuning values

The values of the border control (the barrier's time, the distances of the closing behind the car, the ground search box, and the border zone: `ZoneBackBehindWindow`, `ZoneFarEdge`, `ZoneLaneFromWindow`, `ZoneWindowSideMin`, the arm's limits, and the close clearance) are in `src/Game/Border/HelperBorderTuning.cs`; the debug console's `border tune` lists them and sets one for the running game ([dev-console.md](../dev-console.md)).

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

- Border fines paid automatically (`AutoPayFines`): when `readyToTakeWallet` is set, the guard's fine speech is over (he has been seen speaking, `isTalking`, and then `dialogueSpeechComplete` is set; without any speech, after 6 seconds), the car is within 15 m of the window, and the wallet holds at least the fine (found goods times the rate per good, 10 or Hard mode's, otherwise `penaltyFare`, as `FinePaid` computes it; in Hard mode the fine is always paid in full), the wallet is handed over. `readyToTakeWallet` is set when the fine speech starts: a wallet handed during it makes `FinePaid` run `NoSearch`, which only queues itself behind the running speech, and the barrier never opens. With too little money nothing happens and the game's flow stays: you click the wallet yourself and get the game's "cannot pay" scene (`FinePaidInsufficiantFunds`). Handing it over would not help: that scene sets `readyToTakeWallet` again, and the automation would repeat it every frame. No fine (0) is never paid.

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
- These loops read only the basket's small slots (the `inventorySlots` of the basket's inventory). An item too large for them, such as a repair kit, lies in the basket's large slot and is not searched at all, with or without the fix ([Fix: Border search checks every slot size](#fix-border-search-checks-every-slot-size) checks it).
- With the fix, the jump of the trade-good test in those two loops sends an item that is not a trade good into the game's own unpaid test while the mod is on (`FixBorderBasketUnpaid.On`). It is then counted and taken like in a single slot; what the game does for trade goods is not changed. The mod does not depend on [Fix: Roof rack baskets in the border search](#fix-roof-rack-baskets-in-the-border-search), which makes the roof's loop read the roof's baskets; with both on, the baskets of the boot and of the roof are searched once each.

## Fix: Border search checks every slot size

Source: `src/Game/Border/FixBorderEverySlot.cs`, `src/Game/Border/FixBorderEverySlot.Rules.cs`, `src/Game/Border/FixBorderEverySlot.Info.cs`, the shared hooks `src/Game/Shared/Hooks/BorderSearchDone.cs` and `src/Game/Shared/Hooks/BorderItemRemove.cs`.

Game behavior behind the mod Fix: Border search checks every slot size (`BorderEverySlotFix`), from the code of game 1.0.

- An inventory (`InventoryLogic`, the boot's and the roof rack's) has its small slots in `inventorySlots` and its larger slots in eleven arrays by size (`slot3x2x1`, `slot2x2x1`, `slot2x1x2`, `slot2x2x2`, `slot2x2x3`, `slot3x2x3`, `slot4x2x2`, `slot4x2x3`, `slot4x1x1`, `slot4x2x1`, `slot2x1x3`), plus up to four wheel holders (`wheelHolder1` to `wheelHolder4`). An item lies as a child of its slot; a basket holds an inventory of its own (on its first child), and a crate holds its goods in its own slots (`BoxContents.slots`).
- The boot search (`PerformBootSearch`, `searchState` 1) checks only the items lying directly in the small slots and, in the large slots, only into baskets, and there only their small slots (see [Fines and searches in the game](#fines-and-searches-in-the-game)). A tyre, jack, crowbar, repair kit, or crate in a larger slot, an item on a wheel holder, an item in a basket's large slot, and the goods in a crate are never checked. The crate search of the game's roll (`searchState` 2) checks only the small slots.
- `InventoryLogic.RemoveAllFromInventory`, which nothing calls, removes the items of all slot sizes through `ObjectPickup.BorderRemoveFromInventory`, the same coroutine the searches use: it frees the slot (`InventoryRelay`, and for the larger slots `UnOccupy` by the slot's name), takes the item's weight off the car, and destroys the item two frames later. An item without a slot (`inventoryPlacedAt` null, such as a crate's goods) is not destroyed by it.
- With the fix, at the start of `BannedGoodsSearch` after a boot search (through `BorderSearchDone`, before Border search includes the ground), every item lying in a slot or on a wheel holder of the boot and, with a roof rack, of the roof rack is checked, and every item in the containers among them at any depth (a basket's own inventory, a crate's slots, a basket in a crate), with the test of a small slot (an item's own parts that carry an `ObjectPickup` of their own, such as on the jack, are not separate goods): a trade good when it is banned at the post (with Hard+'s second banned good and Goods never banned), any other item when it is unpaid (with Stolen goods are ignored). Found goods count in `bannedGoodsFound` and `stolenGoodsFound` like the game's finds, so the guard's speech and the fine include them; with Hard mode a stolen item's shop price is recorded too.
- The items a search already takes are not counted again: every call of `BorderRemoveFromInventory` passes the shared hook `BorderItemRemove`, which marks the item as leaving. Parts fitted somewhere (`isInEngine`, `isInGateLock`) and the key, passport, and wallet are skipped.
- An item in a slot leaves through `BorderRemoveFromInventory`. A tyre on a wheel holder is taken off with `InventoryLogic.WheelOut`, and the goods in a crate leave the crate's count (`BoxContents.spawnedItems`, as when they are picked out of it); both are destroyed directly. A container the guard would take (an unpaid basket) stays while it still holds items that are not taken, so the player's own goods are not destroyed with it; it is decided after its goods.
- The crate search is not changed, and neither is the Bootlegger achievement: `WineAchievementCheck` counts the wine only on the no-search path.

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
- [Hard mode](world.md#hard-mode) requires the fix and takes over from it: `FixBannedGoods.Set` hands over to `BigHardMode.BannedGoods`, which looks the goods up by the post's border from the same table (`FixBannedGoodsRules.Banned`).
