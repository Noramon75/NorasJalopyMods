# Items

Mods of the items the player carries and uses (`src/Game/Items`): the repair kits, Durability with decimals, Fuel with decimals, Refill petrol from a loose tank, Refill water from a loose tank, the sponge, Items in the car weigh nothing, Basket collects, Price ratings, Buy and sell value, Fix: Item states in the save, Fix: Odd digits on notepad and till, Fix: Basket full after selling, Fix: Oil mix of a refilled petrol can, and Fix: Unpaid oil, petrol, and water usable. Facts are derived from the code and the scene data of game 1.0.

## Repair kits: Repair kit is never used up, Repair kit restores fully, Tyre repair kit is never used up, Tyre repair kit always repairs, Repaired parts gain value

Source: `src/Game/Items/CheatRepairKitUnlimited.cs`, `src/Game/Items/CheatSuperRepairKit.cs`, `src/Game/Items/CheatTyreKitUnlimited.cs`, `src/Game/Items/CheatTyreKitAlwaysRepairs.cs`, `src/Game/Items/QolRepairedPartsValue.cs` with their `.Info.cs` and `.Patch.cs` files; the sites several of them share are `src/Game/Shared/Hooks/RepairKitSites.cs`.

Game behavior behind the mods Repair kit is never used up, Repair kit restores fully, Tyre repair kit is never used up, Tyre repair kit always repairs, and Repaired parts gain value, derived from the code of game 1.0. The game's tyre repair kit refuses a tyre at condition 1.37 of 3, mounted and loose (the rule below: only tyres under 1.0); Tyre repair kit always repairs changes that.

- `RepairKit` is one script for the repair kit, the tyre repair kit (`isTyreRepairKit`), and the garage tool rack.
- Repair kit: each use repairs up to 1.0 condition (`RepairKit.SpannerRot`) and adds the repaired amount to `spannerDamageLvl`; at 3.0 the kit is used up (`RepairEnd`). The kit is a budget of 3.0 condition, not three uses. Repair kit is never used up keeps the budget unused. Repair kit restores fully removes the per-use cap of 1.0 (the compared constant in `SpannerRot`), so the part is repaired up to its durability; the budget is charged at most 1.0 per use, so the kit still lasts three repairs.
- Tool rack (the spanner on the garage wall, `RepairKit.ToolRackSpannerRot`): +1.0 condition per use, up to `durability × spannerDamageLvl`; the rack's level is 0.33 in the scene, so it repairs to a third. Repair kit restores fully raises the level to 1 (`CheatSuperRepairKit.RackLevel`) and lets one use repair fully (the step 1.0 through `CheatSuperRepairKit.RepairCap`).
- Tyre repair kit: works only on a mounted tyre (`ObjectPickup.isInEngine == 1`) whose condition is below 1.0 (`RepairKit.Action`: `condition >= 1.0` calls the empty `TyreRepairKitError`), sets the condition to 1.0 (`EngineComponent.TyreRepairKitActions`), and is destroyed after one use (`TyreRepairKitRot`). With a durability of 3 the stock kit only rescues a nearly flat tyre to a third. Tyre repair kit is never used up keeps it and puts it back into the hand.
- After a repair the tyre gets a new blow-out threshold `tyrePopCondition = Random.Range(0, 0.5)`: the tyre bursts when its condition falls to that value. Tyre repair kit always repairs sets it to 0, so the tyre bursts only when fully worn; it lets the kit work on every tyre below its durability (the limit 1.0 goes through `RepairKitSites.TyreLimit`) and adds 1.0 to the condition instead of setting it to 1.0 (`RepairKitSites.TyreRepaired`, at most the durability), and it works on loose tyres too (the repair updates the car's grip only for a fitted tyre, `EngineComponent.UpdateCondition`). Repair kit restores fully also lifts the 1.0 limit and sets a repaired tyre to its durability (the super repair should include the tyre kit); loose tyres still need Tyre repair kit always repairs.
- Both kits are used through `DragRigidbody.Update`: it calls `RepairKit.Action(part)` only when the clicked object has the tag `Pickup`, an `EngineComponent`, and a condition below its `durability`. A full part, or a tyre at its durability, gets no reaction at all. In `Action` the regular kit ignores tyres (any grip value above 0), the tyre repair kit ignores parts without grip, a tyre at condition 1.0 or above, and (without the mod) a loose tyre; it also needs the kit to be paid for (`isPurchased`) and not busy (`restrictAction`).
- With mod messages on, `RepairKitSites.Inspect` (prefix of `RepairKit.Action`) reports the part, its condition and durability, mounted or loose, and an unpaid or busy kit, so a refused repair can be traced.
- Used kits count in the statistic "repair kits used" when they are destroyed; unlimited kits are not counted.
- Sell value of parts: `ObjectPickup.SetPriceTag` sets the sell value from the condition (in thirds of the original value). The tyre repair calls it, the repairs with repair kit and tool rack do not, so a repaired part kept its old value. Repaired parts gain value calls it after these repairs.

## Durability with decimals

Source: `src/Game/Items/QolDurabilityDecimals.cs`, `src/Game/Items/QolDurabilityDecimals.Patch.cs`, `src/Game/Items/QolDurabilityDecimals.Rules.cs`, `src/Game/Items/QolDurabilityDecimals.Info.cs`.

- Game 1.0: `DragRigidbody.SetEngineCompUI1` writes the notepad's condition line of a car part or tyre (`componentTitles[6]`, key `ui_pickup_21`) as the label, `" : "`, `Mathf.Round(condition)`, `"/"`, and the durability, each float through `Single.ToString()`. The condition is rounded to a whole number; the colour thresholds use the unrounded value.
- The mod: `QolDurabilityDecimals.Round` returns the condition unrounded while the mod is on, and `QolDurabilityDecimals.Text` prints it with one decimal (`0.0`, the current culture's separator). The durability stays as the game prints it. In Hard+ the line is empty ([world.md](world.md#hard-mode)), so the mod has nothing to show there.
- A repair kit shows its remaining budget only through the fading `spannerDamage` overlay on the kit, not in a text. `RepairKit.SpannerRot` adds each repair (at most 1.0) to `spannerDamageLvl` and `RepairEnd` destroys the kit once it is 3.0.
- The kit line: the pickup branch of `DragRigidbody.Update` empties the unused label `componentTitles[8]`; that call goes through `QolDurabilityDecimals.KitLine`, which for a kit (not the tool rack, not the tyre repair kit, not with Repair kit is never used up) shows `remaining: x.y` (3.0 minus `spannerDamageLvl`, one decimal, English text) in a clone of that label (`KitRemainingLine`, right-aligned, top pivot; the clone's NGUI anchors and tweeners are removed, so nothing else moves it). The clone is empty whenever the notepad shows anything but that kit. Its place is the label's x and, every frame after the game has set the text, the top of the value line's printed text (`componentTitles[5]`: "Einkaufswert" alone for an unpaid kit, "Verkaufswert" over "(Einkaufswert)" for a bought one), plus `QolDurabilityDecimals.KitLineX/KitLineY`, so it stands level with the value line's first line at the right edge; the debug console's `item kitline` sets them live ([dev-console.md](../dev-console.md)).

## Fuel with decimals

Source: `src/Game/Items/QolFuelDecimals.cs` with its `.Info.cs`, `.Rules.cs`, and `.Patch.cs` files.

- The game prints a fuel tank's litres rounded to a whole number (`Mathf.Round(EngineComponent.currentFuelAmount)`), so below 0.5 litres the notepad reads 0 while the car still runs; the engine stops only at an empty tank (`IgnitionLogic`). The places are the notepad's five value columns (`DragRigidbody.SetEngineCompUI1` to `SetEngineCompUI5`: "x / y", and for a tank that is not fitted the difference to the fitted one) and the tank page of the Laika catalogue (`MagazineComponentRelay.FuelTankSelected`). The cockpit has a needle, no number.
- With the mod (`FuelDecimals`, QoL > Items) the rounding is left out and the litres are printed with one decimal (`QolFuelDecimalsRules.Litres`): at least 0.1 while there is any fuel, and a plain 0 for an empty tank. The capacity stays as the game prints it.
- Petrol cans hold whole litres (`PortableFuel.fuelLevel` is an int) and are not changed.

## Refill petrol from a loose tank

Source: `src/Game/Items/QolRefillPetrol.cs` with its `.Info.cs` and `.Rules.cs` files, `src/Game/Items/HelperRefill.cs`; the shared hook is `src/Game/Shared/Hooks/HandClick.cs`.

QoL > Items, key `RefillPetrol`. Game behavior behind the mod, from the code of game 1.0.

- The game fills the fitted fuel tank (`EngineComponent` with `totalFuelAmount`) from a petrol can (`PortableFuel.Action`), a litre per click and on while the button is held. A loose tank in the hand can only be fitted, so the petrol in it is out of reach while another tank is in the car.
- With the mod the raycast of the click in `DragRigidbody.Update` goes through `HandClick.Raycast`. With a paid loose tank in hand 1 and the fitted tank clicked, a litre moves and the click ends there; the last portion is what is left or still fits (`QolRefillPetrolRules.Portion`). Otherwise the click stays the game's. `RefillPouring` repeats the portion every 0.6 s while the button is held, the tank stays in hand 1, and the car stays in reach.
- The filler and the lid are children of the tank with colliders of their own; a click on them counts as one on the tank.
- Oil mix: the fitted tank takes the litre through the game's own messages (`FuelSupplyRelay.PortableFuelActionNoOil` to `RichOil`), so its mix changes as with a can.

## Refill water from a loose tank

Source: `src/Game/Items/QolRefillWater.cs` with its `.Info.cs` and `.Rules.cs` files, `src/Game/Items/HelperRefill.cs`; the shared hook is `src/Game/Shared/Hooks/HandClick.cs`.

QoL > Items, key `RefillWater`. Game behavior behind the mod, from the code of game 1.0.

- The game fills the fitted water tank (`EngineComponent` with `totalWaterCharges`) from a water bottle, one of its three levels per click, which is four units of the tank (`WaterSupplyRelay.Action`). A loose water tank in the hand can only be fitted.
- With the mod a loose tank in the hand pours four units into the fitted one, with the same click and repeat as Refill petrol; the last portion is what is left or still fits (`QolRefillWaterRules.Portion`).
- The fitted tank takes the water through the game's own `EngineComponent.Action`, which opens the lid and updates the dashboard's warning.

## Sponge never gets dry, Sponge cleans with one wipe

Source: `src/Game/Items/CheatSpongeUnlimited.cs`, `src/Game/Items/CheatSuperCleaner.cs` with their `.Info.cs` and `.Patch.cs` files. Car never dirty is in [car.md](car.md#car-never-dirty).

- The sponge has three uses (`Sponge.cleanness`, refilled at the water bucket). A wipe (`Sponge.Dirty`) sends `Clean` to the part (`FrameDirt.Clean` → `Director.<Part>DirtDown`), which fades the dirt alpha by 0.33, so a part needs three wipes; then the sponge loses one use. Each wipe counts for the cleaning achievement.
- Sponge never gets dry keeps the uses; Sponge cleans with one wipe sets the alpha to 0 in one wipe. The two mods are independent; a super wipe still costs a sponge use unless Sponge never gets dry is on.

## Items in the car weigh nothing

Source: `src/Game/Items/CheatWeightlessItems.cs`, `src/Game/Items/CheatWeightlessItems.Patch.cs`.

Game behavior behind the mod Items in the car weigh nothing, derived from the code of game 1.0.

### How the game weighs items

- Every pickable item (`ObjectPickup`: goods, engine parts lying loose or in the boot, tyres, crates, cans, baskets) has a mass `rigidMass`.
- When an item goes into a car inventory (boot, roof, back seat; not a home or crate inventory), `InventoryLogic` adds `rigidMass` to `CarPerformance.carBootWeight` and `totalCarWeight` and updates the grip. Taking it out subtracts it again (`ObjectPickup`), and loading a save adds the loaded items (`mainMenu`). The sums are ints: the game truncates after each step (`(int)(weight ± rigidMass)`).
- `totalCarWeight` slows acceleration and changes handling (`CarPerformance`, factors 0.0015, 0.0125, 0.05). The car's own parts count through `EngineComponent.weight` (installed engine parts) and the extras' weights, not through `rigidMass`.
- The storage manual (`ManualStorage`) shows the items' weights.
- `rigidMass` also becomes the rigidbody's mass when an item is dropped or thrown (`DragRigidbody`) or put down by a shop (`Shop`). A throw is a fixed force (`throwPower`), so lighter items fly farther.

### The mod

- Every read of `rigidMass` that goes into a weight sum or the manual returns 0 (`CheatWeightlessItems.Weight`; 119 sites in `mainMenu`, `InventoryLogic`, `ObjectPickup`, `ManualStorage`; the manual writes a single item's weight with `rigidMass.ToString()` on the field's address, which goes through a new local). Items in the car therefore add no weight, whether put in, taken out, or loaded.
- Only items change. The car with its installed parts and extras, the player, and the uncle keep their weight.
- 0 rather than a small value: with the game's int truncation, a fraction would make the car 1 lighter with every item taken out.
- The six reads that set a rigidbody's mass are left alone, so the items' physics (throwing, falling, being pushed) stays as in the game. A mass of 0.1 was considered as a fallback in case physics broke; with the physics unchanged it is not needed.
- A save made with the mod still loads normally without it: the game recomputes the boot weight from the items on load.

## Basket collects

Source: `src/Game/Items/QolBasketCollects.cs`, `src/Game/Items/QolBasketCollects.Patch.cs`, `src/Game/Items/QolBasketCollects.Rules.cs`.

Game behavior behind the mod Basket collects, derived from the code of game 1.0, and how the mod works.

With a carried container in a hand, a clicked item goes straight into the container instead of into a free hand.

### How the game picks up and stores items

- **Hands.** The player has three hand slots, `DragRigidbody.isHolding1..3`; hand 1 is the one in use. A click on an item tagged `Pickup` sets `DragRigidbody.pickingUp` and sends the item `PickUp` (`ObjectPickup.PickUp`, a coroutine). It frees the item from where it lay (engine, inventory slot, shop shelf) and puts it into the first free hand: hand 1 when it is empty, else hand 2, else hand 3; with all three full it plays the error sound. The item then tweens for 0.2 s to its hand; at the end `MoveToSlot1/2/3` clears `pickingUp` and `isTweenTransition`, and one frame later sets the item's layer, rotation, and drop-off point glow.
- So with a basket in hand 1, a clicked item never reaches hand 1: it lands in hand 2.
- **Containers.** A carried container (the shop basket and similar) is an item with its own `InventoryLogic` below it (the shop basket, `objectID` 210, is an outer part to grab and hold with the inner storage part as its first child) that is not a home inventory. The shop basket's inventory is marked `isCrateInventory`. Its storage is a set of slots (`inventorySlots`, each an `InventoryRelay` with `isOccupied` and an optional slot above it) plus arrays of slot groups for larger sizes (`slot2x2x1` to `slot4x2x3`).
- **Storing by hand.** The player brings the item to hand 1 and clicks the container (a collider tagged `Inventory`). `DragRigidbody.Update` stops the drop-off point glow of `isHolding1` and calls `InventoryLogic.Trigger`, which places `isHolding1` by its size (`ObjectPickup.dimensionX/Y/Z`):
  - 1x1x1 (small items): into `nextInventorySlot`, the first free slot;
  - 1x2x1 (bottles): into a free slot whose slot above is also free;
  - 11 larger sizes: into the first slot group of that size whose cells are all free;
  - any other size: nothing happens.
  It refuses with the error sound when the inventory is full or has no place for the size, and always for the car key, the passport, and the wallet. Wheels (`WheelIntoInventory`) and the car jack have their own paths. After a 0.25 s tween the item sits in the slot, the inventory updates its free slots, `isHolding1` becomes empty, and `MoveItemsRightInventory` moves hand 2 (and 3) up.
- **Petrol cans.** The pick-up tween ends with the message `MoveToSlot2`/`MoveToSlot3` to the item. A petrol can (`PortableFuel`) answers it too: `StopPouringHands2/3` waits `timeToComplete` and then parents the can to that hand's holder again. The shop basket takes a petrol can (size 2x2x3, it fills the basket) or a repair kit, but then nothing else; three tyre repair kits fit.
- `InventoryLogic.InstantTrigger` is the same placement without the tween; it skips the key, passport, and wallet test and does not play the error sound for a full inventory.
- `isCrateInventory` only decides the weight: placing an item into an inventory that is neither a home nor a crate inventory adds its `rigidMass` to the car's boot and total weight, and taking it out subtracts it again. The shop basket is a crate inventory, so its contents add no weight. This is the game's own behavior and the same when the mod places the item.

### The mod

- **Decision at the click.** A prefix in `ObjectPickup.PickUp` (`QolBasketCollects.BeforePickUp`) looks for carried containers in hand 1, 2, and 3, including inactive children of the held items, and takes the first one in hand order that has room for the item (a full basket is skipped). It collects only when one hand is free (otherwise the game refuses the pick-up anyway), the item does not lie in an item the player holds (items in the carried basket are taken out as usual), the item is not a container itself, not the key, passport, wallet, a wheel, the car jack, or an item connected to another, and it fits: the same tests as `InstantTrigger` and its `InstantCheckSpaceFor*` methods. Otherwise the game's pick-up runs unchanged and nothing else happens.
- **Pick-up.** The game picks the item up as usual into the first free hand. A prefix in `DragRigidbody.Update` (`QolBasketCollects.Tick`, every frame) waits until `pickingUp` and the item's `isTweenTransition` are off, then two more frames, so that `MoveToSlot` has finished and does not reset the item's layer and rotation after it lies in the basket. For a petrol can it also waits its `timeToComplete` plus 0.1 s, until its own move to the hand has happened; placed earlier, the can is pulled out of the basket again and the basket's slots stay marked as occupied.
- **Placement.** The mod checks again that both item and basket are in a hand, the basket's inventory is not busy (its private `tweenTransition` and `inventoryClickBlock`, read by reflection), and the item still fits. It then stops the drop-off point glow as the click does, sets the hand fields to (item, the other hands in their order) without moving anything, and calls the basket's `InventoryLogic.InstantTrigger`, which places `isHolding1`. For small items and bottles this happens at once; for a tall item the mod first sets `nextInventorySlot` to the slot the game's own search (`FindNext1x2x1Slot`) would find, so the game does not start its animated search. Larger sizes are placed by a game coroutine one frame later. The game's `MoveItemsRightInventory` then gives back the other hands in their old order, so the basket stays in its hand.
- **Layer.** A placed item gets the layer `Default`, while a held item and its children are on the layer `PickUp`, which the hand camera draws with its own view; an item placed into a held basket looked shifted against it until the basket was put down (the drop sets every child to `Default`). While the basket is held, the mod gives the item the basket's layer, at the placement and during the following two seconds (larger sizes set their layer in a coroutine).
- Supported hands: the basket may be in any hand, and one hand must be free, since the item passes through it. With all three hands full (three baskets, for example) the game refuses the pick-up and the mod does nothing.
- Without a fit the item stays in its hand as in the game, without the error sound. If the game does not place the item after all, the mod restores the hand fields and switches the item's colliders off again as a held item has them. After 3 s without a result the attempt is given up.
- The hooks change nothing while the mod is off.

### Debug messages

With "Debug messages & logs" and "More details" on, each step writes a trace line starting with `Basket collects:` to the log (`output_log.txt` and the log file of the game start); the hands appear as `1 <name> | 2 <name> | 3 <name>`:

- `click <item>; hands …` at every pick-up click, then for each carried basket in hand order `basket <name> in hand <n>, free slots <n>, inventory <name> active|inactive` until one has room, or for each held item its id, child count, and inventories (active, home, crate, free slots) followed by `normal pick-up: no basket in a hand`;
- the decision: `collect: waiting for the pick-up (<size>)` or `normal pick-up: <reason>`;
- `picked up into hand <n>; hands …`, `placing from hand <n> into <basket> (free slots <n>); hand fields …, expected after …`, `placing (one frame)` for larger sizes;
- `petrol can: waiting <s> s for its own hand move` before a petrol can is placed;
- the result: `done: <item> is in <basket> (slot <slot>, free slots <n>); hands …`, or a line starting with `normal:` or `given up` with the reason and the hands;
- `taken out again: <item> left <basket> …` when a collected item leaves the basket within two seconds without a click.

The decision and the result are written to the log at level Info, each distinct line at most once every five seconds; a successful collection writes `Basket collects: <item> into <basket>`.

## Price ratings, Buy and sell value

Source: `src/Game/Items/QolPriceInfo.cs`, `src/Game/Items/QolPriceInfo.Patch.cs`, `src/Game/Items/QolPriceInfo.Rules.cs`.

Two mods for the inspector notepad of the six trade goods. Their hook is listed in [architecture.md](../architecture.md#hooks); the text is built in `src/Game/Items/QolPriceInfo.Rules.cs`.

### The game's notepad

`DragRigidbody.Update` writes the price line of a picked-up object (game 1.0):

- in a shop (not purchased): `Einkaufswert : 7.3` (buy value),
- once purchased: `Verkaufswert : 3.6` and below it `(Einkaufswert : : 7.3)` (sell value, then the buy value in brackets).

The labels come from the game's localization (`Language.Get("ui_pickup_15"/"ui_pickup_14", "Inspector_UI")`); the examples are the German ones.

### The notepad's price labels

The bottom of the notepad has two labels side by side (`DragRigidbody.componentTitles`): [5] "Sell Value" on the left (134x26 pixels, local position -65/-153) carries the price line, [6] "Durability" on the right (136x26, 77/-153) the condition of engine parts (empty in Hard+, [world.md](world.md#hard-mode)). For other pickups the game sets [6] to an empty text right after the price line. Both are centred, font size 16, overflow ShrinkContent; about 23 characters fit a line. Both mods use the two labels as two columns for trade goods, buy always on the left and sell always on the right, each as two lines:

```
Buy:                          Sell:
7.30 | ⋘ Ø2.63               3.60 |   Ø2.63 ≫
```

The first line of each column is the game's own label in the game's language with a colon (`Language.Get("ui_pickup_15"/"ui_pickup_14", "Inspector_UI")`: `Einkaufswert:` and `Verkaufswert:` in German, `Buy Value:` and `Sell Value:` in English), the English word "Buy" or "Sell" only where the game has no label; on its own line it has the room. The examples here use the short English words. Values and averages have two decimals with a point. In a rated line a rating symbol takes the place of one space, so its length is constant: the bad symbol (`<`, `≪`, `⋘`) stands left of the average and the good symbol (`>`, `≫`, `⋙`) right of it, the other side and the middle band show a space; `999.99 | ⋘ Ø999.99  ` has 20 characters. Without a rating (Price ratings off, unknown good, price 0) the second line is the value alone. Other objects keep the game's texts.

A label is one line high: NGUI wraps at most `height / line height` lines and drops the rest without shrinking, also for the game's own two-line text (`Verkaufswert` and `(Einkaufswert)`, of which only the first line shows). Setting a larger height had no effect (still 134x26 afterwards; the label is neither anchored nor bound to an aspect ratio, so the reason stayed open). A label showing a mod text therefore switches to the overflow ResizeHeight, which sizes the height to the text; each label keeps its own state, and for every other object the game's overflow and size come back. A found good has the buy value 0, so its buy value shows as `0.00`.

Both labels get the game's normal price colour (`DragRigidbody.blue`). The game colours the price labels only for engine parts (red at sell value 0, orange when worn, otherwise blue) and leaves them unchanged for other pickups, so a trade good showed the colour of the part inspected before, for example a red price.

### Price ratings

Rates the price that matters in the situation with the symbols and the average of the regular range, see above:

| Situation | Left label | Right label |
|---|---|---|
| In a shop | `Buy:` value, rating, average | the game's (empty) |
| Purchased | `Buy:` value only | `Sell:` value, rating, average |

### Buy and sell value

Shows both columns, also in a shop and without the game's brackets, values only:

```
Buy:          Sell:
7.30          3.60
```

Together with Price ratings both columns are rated.

Car parts and tyres (`EngineComponent`) get both values as well, on two lines in the left label, with the game's labels: `Einkaufswert: 50.00` over `Verkaufswert: 25.00`. The game writes only the sell value there (`DragRigidbody.SetEngineCompUI1`, `componentTitles[5]`), also in a shop where the buy value is what counts; a part's prices do not depend on the country, so there is no rating. The colour stays the game's (red at sell value 0, orange when worn, otherwise blue), and the right label keeps the part's condition. The patch replaces that label's `set_text` with `QolPriceInfo.NotepadPart`.

### Rating

- The reference is the good's regular price range over all countries and economy states, without the anomalies listed in [trade-prices.md](../trade-prices.md): buy 0.5 × base minimum to 1.5 × base maximum, sell 0.25 × base minimum to 2.0 × base maximum; coffee sell uses the buy range because the game sets the coffee sell price to its buy price. The average is the middle of that range. While Trade prices narrower is on, the base range is the narrowed one ([economy.md](economy.md#trade-prices-narrower)), and so are the ranges and averages.
- The range is split into seven equal bands, from `⋙` over the middle band (no symbol) to `⋘`; buying, cheap is good, selling, dear is good. Prices outside the range fall into the outer bands.
- Other objects, unknown goods, and a price of 0 get no rating; other objects keep the game's text.
- The notepad label does not render NGUI's color markup; the rating is therefore plain text.

### Diagnostics

- With debug messages on, the `price info:` log line records the game's and the mod's notepad text.

## Fix: Item states in the save

Source: `src/Game/Items/FixItemStateSave.cs`, `src/Game/Items/FixItemStateSave.Patch.cs`.

Game behavior behind the mod Fix: Item states in the save (`ItemStateSaveFix`), from the code of game 1.0.

- Saving (`mainMenu.SaveData`, at every sleep, Save & Quit, and the other saves) calls `mainMenu.SaveInventory`, which writes the boot, the roof rack, and the five home storages to `inventorySave.txt`. For every item it adds the item's values to nine lists of `mainMenu` and saves the lists again after each item: `componentConditions`, `componentWaters`, `componentFuels`, `componentFuelMixs`, `componentCharges`, `waterBottleLevels`, `fuelCanLevels`, `fuelCanMixs`, `oilBottleLevels`.
- `SaveData` clears the slot lists (which item lies where) before saving, but not these nine lists; they are cleared only after a load (`mainMenu.ClearInventoryLoadDetails`). The second save of a session therefore writes the first save's entries followed by the new ones, so each save repeats the items of the saves before it in the session (debug console `save lists component` shows the lists).
- Loading spawns the items in the saved order and gives each the front entry of each list (`[0]`, then `RemoveAt(0)`). After two or more saves in one session the items get the values of the session's first save: a fuel can or water bottle filled again, a part with its old condition, a battery with its old charge; with items added or removed in between the values shift to other items.
- With the fix, `FixItemStateSave.BeforeSave` calls `ClearInventoryLoadDetails` at the start of `SaveInventory`, so each save holds one entry per item, in the order the loader expects (boot, roof rack, home storages).

## Fix: Basket full after selling

Source: `src/Game/Items/FixInventorySlots.cs`, `src/Game/Items/FixInventorySlots.Patch.cs`.

Game behavior behind the mod Fix: Basket full after selling (`InventorySlotsFix`), from the code of game 1.0.

- Every inventory keeps the number of its free single slots in `InventoryLogic.slotsAvailable`. A click on the inventory with an item in hand (`Trigger`) and the direct placement (`InstantTrigger`) refuse the item (pick-up error) while it is 0 or larger than the number of slots.
- Only `InventoryLogic.AvailableSlotCount` recounts it, from the slots' `InventoryRelay.isOccupied`. The game calls it when an item is placed, when an item is taken out (`ObjectPickup`), and when the inventories are loaded.
- Holding the shop basket (`objectID` 210) at a shop counter sells its contents (`Shop.BulkTransaction`): each sold item is removed and its slots are marked free (`isOccupied = false`, `UnOccupy`), and `UpdateInventory` picks the next free slot, but `AvailableSlotCount` is never called. The basket keeps the count from before the sale; a basket that was full refuses every item until the next load.
- While the trade waits for payment the sold goods lie on the counter and their slots in the basket are free. The basket may take new goods meanwhile; cancelling the trade does not put the sold goods back into it (they drop in front of the counter, see [shops.md](shops.md#fix-goods-falling-behind-the-shop-counter)), and unpaid goods still in the basket go back to their shelves, so the basket never holds more than its slots.
- With the fix, `FixInventorySlots.BeforePlace` calls `AvailableSlotCount` at the start of `Trigger` and `InstantTrigger`, and Basket collects calls it before its own test for a full basket.

## Fix: Oil mix of a refilled petrol can

Source: `src/Game/Items/FixCanOilMix.cs`, `src/Game/Items/FixCanOilMix.Patch.cs`.

Game behavior behind the mod Fix: Oil mix of a refilled petrol can (`CanOilMixFix`), from the code of game 1.0.

- A petrol can (`PortableFuel`) holds a fuel level and a mix step (`fuelMix`, 0 to 3, shown by the colour of its window) and counts the litres until the next step in `fuelTillOilDown` (3 when it is made). `RefuelLogic` adds a litre per second while the player fills a can at the pump, takes one off `fuelTillOilDown`, and calls `PortableFuel.FuelOilDown` when it is 0 or below: the mix goes one step leaner.
- The car's tank sets its counter back to 3 after each step. The can's `FuelOilDown` does not, so after the first 3 litres the counter stays at 0 or below and every further litre takes another step: a can with a rich mix is lean after 3 litres and, from then on, with each litre the mix drops further.
- With the fix, `FixCanOilMix.Reset` is a postfix of `PortableFuel.FuelOilDown` that sets `fuelTillOilDown` back to 3.

## Fix: Unpaid oil, petrol, and water usable

Source: `src/Game/Items/FixUnpaidItems.cs`, `src/Game/Items/FixUnpaidItems.Patch.cs`

Game behavior behind the mod Fix: Unpaid oil, petrol, and water usable (`UnpaidItemsFix`), from the code of game 1.0.

- A shop's stock has `ObjectPickup.isPurchased` false; the till (`Shop`) sets it to true when the item is paid for. Dropping an unpaid item only puts it back on the shelf. Items the player owns, spawned by the game, or loaded from a save are purchased.
- `RepairKit.Action` returns at once for an unpaid kit. `OilBottle.Action`, `PortableFuel.Action` (pouring a can into the tank), and `WaterBottleLogic.Action` do not check the flag: an unpaid bottle or can can be emptied into the car and then be put back on the shelf, and the oil, petrol, or water stays in the car for free. Filling a can at a pump (`RefuelLogic`) is another path: the litres are billed.
- The three `Action` methods are UnityScript coroutine starters: the method itself only returns the enumerator Unity runs, and the item's pose, `isInAction`, and parent change inside that enumerator. The game's own refusal (a full tank) therefore runs after the item has moved and calls `UnAction`.
- With the fix, `FixUnpaidItems.Refuse` is a prefix of the three methods that returns an empty enumerator for an unpaid item (the original is not run), so the item stays in the hand untouched; a paid item gets `null` and runs the original. A refused use shows the note "Pay for it first." at the top of the screen, also without mod messages (`HelperUnpaidTool.Note`, at most once in 3 seconds, `HelperUnpaidToolRules.ShowsNote`). While the fix is on, the game's own refusal of an unpaid repair kit shows the same note (`RepairKitSites.Inspect`, prefix of `RepairKit.Action`, for an unpaid kit that is not busy). The crowbar and the jack are covered by two parts of Hard+, [Unpaid crowbar unusable and Unpaid jack unusable](#unpaid-crowbar-unusable-and-unpaid-jack-unusable).

## Fix: Odd digits on notepad and till

Source: `src/Game/Items/FixOddDigits.cs`, `src/Game/Items/FixOddDigits.Rules.cs`, `src/Game/Items/FixOddDigits.Patch.cs`.

Game behavior behind the mod Fix: Odd digits on notepad and till (`OddDigitsFix`), from the code of game 1.0.

- The notepad of a part (`DragRigidbody.SetEngineCompUI1` to `5`) prints the difference to the fitted part with a bare `float.ToString()`, so the binary remainder of the subtraction shows. The fitted part's value is lowered or raised by its condition (`CarPerformance`), so a worn part differs from an equal one: an ignition coil of 0.01 l at 80 % shows `+ 0.001999999`.
- The till (`Shop.visualPrice`) and the price tags (`ObjectPickup.SetPriceTag`) append `0` to a broken value and `.00` to a whole one, which fits values with one decimal only: 1.25 reads `1.250`, a cup sold for 0.05 reads `-0.050`. The petrol pump always appends `.00`, so with goods on the counter the till reads `6.3.00`.
- With the fix the notepad's numbers have at most four decimals without trailing zeros (`FixOddDigitsRules.Number`; every real part value keeps its digits), and prices have two decimals (`FixOddDigitsRules.Price`), written like the till's own `00.00` with a leading zero below 10 and a point. Only the texts change, no value and no price.
- Price ratings, Durability with decimals, and Fuel with decimals write their own texts; this fix takes the `ToString()` calls they leave. The pump's text goes through `EcoFuelPrice.TillText`, which uses the fix's text while Fuel price by economy is off.

## Unpaid crowbar unusable and Unpaid jack unusable

Source: `src/Game/Items/BigHardUnpaidCrowbar.cs`, `src/Game/Items/BigHardUnpaidJack.cs`, their `.Patch.cs` files, `src/Game/Items/HelperUnpaidTool.cs`, `src/Game/Items/HelperUnpaidTool.Rules.cs`

Two parts of Hard+ ([world.md](world.md#hard-mode)): mods of their own (`HardUnpaidCrowbar`, `HardUnpaidJack`; group Hard mode on the Debug page, shown in the debug console build only), usable only with Hard mode, required in Hard+ and locked in Hard. Game behavior from the code of game 1.0:

- A shop's stock has `ObjectPickup.isPurchased` false until the till takes it ([above](#fix-unpaid-oil-petrol-and-water-usable)); a crowbar or jack the game or a save spawns is purchased. `CrowbarLogic.Action` (the crowbar on a padlock) and `CarJack.JackUp` (the click on the jack's handle, sent by `CarJackRelay.Trigger`) never look at the flag, so an unpaid crowbar opens a lock and an unpaid jack lifts the car; a shop's tool is therefore usable without paying. Only the car's push on `DragRigidbody` checks the jack's flag, to put an unpaid jack back on the shelf.
- Both methods are coroutine starters. The prefixes (`BigHardUnpaidCrowbar.Refuse`, `BigHardUnpaidJack.Refuse`, `HelperUnpaidToolRules.Refuses`) return an empty enumerator for an unpaid item, so nothing happens: the crowbar stays in the hand and the lock stays shut, the jack stays down, and the note "Pay for it first." appears as for the fix above. A paid item runs the original.
