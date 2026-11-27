# Basket collects

> Describes the game behavior behind this mod and its implementation in version 1.2.1 (PowerShell patcher; the paths below refer to commit `5a1e2d9`). Version 2.0.0-prev does not include this mod.

With a basket in hand 1, an item you pick up goes straight into the basket instead of staying in your hand.

## Behavior

- Works with every carried container: an item with its own inventory (`InventoryLogic` below it) that is not a home or crate inventory, such as the shop basket (12 small items or 6 bottles).
- The item is placed like the game places it when you put it into the basket yourself (same slots, same sizes). If it does not fit or the basket is full, the item stays in your hand as usual.

## How it works

- The logic is the C# class `JalopyMod.BasketCollect` (`src/hooks/BasketCollect.cs`), copied into the game DLL (see `docs/patcher.md` in version 1.2.1).
- A prefix in `ObjectPickup.PickUp()` remembers the item when `DragRigidbody.isHolding1` is a basket. The game then picks it up as usual: item into hand 1, basket into hand 2.
- A prefix in `DragRigidbody.Update()` waits until the pick-up is finished (`pickingUp` false, item in hand 1, basket in hand 2) and calls the basket's `InventoryLogic.InstantTrigger()`. That places the item from hand 1 into the basket and ends with `MoveItemsRightInventory`, which moves the basket back to hand 1. While the basket is busy, the call does nothing and is repeated in the next frame, for at most 3 s.

## Verification status (2026-11-26)

- `src/test/Test-JalopyMod.ps1`: both prefixes are in place, and all combinations build with known hashes.
- In game (user report, 2026-11-26, version 1.2.0): does not work; with the basket in hand 1, a clicked item ends up in hand 2.
