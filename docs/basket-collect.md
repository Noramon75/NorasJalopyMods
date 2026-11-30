# Basket collects

Game behavior behind the mod Basket collects, derived from the code of game 1.0, and how the mod works. Not checked in game yet.

With a carried container in a hand, a clicked item goes straight into the container instead of into a free hand.

## How the game picks up and stores items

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

## The mod

- **Decision at the click.** A prefix in `ObjectPickup.PickUp` (`BasketCollect.BeforePickUp`) looks for carried containers in hand 1, 2, and 3, including inactive children of the held items, and takes the first one in hand order that has room for the item (a full basket is skipped). It collects only when one hand is free (otherwise the game refuses the pick-up anyway), the item does not lie in an item the player holds (items in the carried basket are taken out as usual), the item is not a container itself, not the key, passport, wallet, a wheel, the car jack, or an item connected to another, and it fits: the same tests as `InstantTrigger` and its `InstantCheckSpaceFor*` methods. Otherwise the game's pick-up runs unchanged and nothing else happens.
- **Pick-up.** The game picks the item up as usual into the first free hand. A prefix in `DragRigidbody.Update` (`BasketCollect.Tick`, every frame) waits until `pickingUp` and the item's `isTweenTransition` are off, then two more frames, so that `MoveToSlot` has finished and does not reset the item's layer and rotation after it lies in the basket. For a petrol can it also waits its `timeToComplete` plus 0.1 s, until its own move to the hand has happened; placed earlier, the can was pulled out of the basket again and the basket's slots stayed marked as occupied.
- **Placement.** The mod checks again that both item and basket are in a hand, the basket's inventory is not busy (its private `tweenTransition` and `inventoryClickBlock`, read by reflection), and the item still fits. It then stops the drop-off point glow as the click does, sets the hand fields to (item, the other hands in their order) without moving anything, and calls the basket's `InventoryLogic.InstantTrigger`, which places `isHolding1`. For small items and bottles this happens at once; for a tall item the mod first sets `nextInventorySlot` to the slot the game's own search (`FindNext1x2x1Slot`) would find, so the game does not start its animated search. Larger sizes are placed by a game coroutine one frame later. The game's `MoveItemsRightInventory` then gives back the other hands in their old order, so the basket stays in its hand.
- **Layer.** A placed item gets the layer `Default`, while a held item and its children are on the layer `PickUp`, which the hand camera draws with its own view; an item placed into a held basket looked shifted against it until the basket was put down (the drop sets every child to `Default`). While the basket is held, the mod gives the item the basket's layer, at the placement and during the following two seconds (larger sizes set their layer in a coroutine).
- Supported hands: the basket may be in any hand, and one hand must be free, since the item passes through it. With all three hands full (three baskets, for example) the game refuses the pick-up and the mod does nothing.
- Without a fit the item stays in its hand as in the game, without the error sound. If the game does not place the item after all, the mod restores the hand fields and switches the item's colliders off again as a held item has them. After 3 s without a result the attempt is given up.
- The hooks change nothing while the mod is off.

## Debug messages

With "Debug messages & logs" and "More details" on, each step writes a trace line starting with `Basket collects:` to the log (`output_log.txt` and the log file of the game start); the hands appear as `1 <name> | 2 <name> | 3 <name>`:

- `click <item>; hands …` at every pick-up click, then for each carried basket in hand order `basket <name> in hand <n>, free slots <n>, inventory <name> active|inactive` until one has room, or for each held item its id, child count, and inventories (active, home, crate, free slots) followed by `normal pick-up: no basket in a hand`;
- the decision: `collect: waiting for the pick-up (<size>)` or `normal pick-up: <reason>`;
- `picked up into hand <n>; hands …`, `placing from hand <n> into <basket> (free slots <n>); hand fields …, expected after …`, `placing (one frame)` for larger sizes;
- `petrol can: waiting <s> s for its own hand move` before a petrol can is placed;
- the result: `done: <item> is in <basket> (slot <slot>, free slots <n>); hands …`, or a line starting with `normal:` or `given up` with the reason and the hands;
- `taken out again: <item> left <basket> …` when a collected item leaves the basket within two seconds without a click.

The decision and the result are written to the log at level Info, each distinct line at most once every five seconds; a successful collection writes `Basket collects: <item> into <basket>`.
