# Player

Mods of the player figure (`src/Game/Player`): Items stay in hand when getting into the car, Torch, Fix: Car key kept when getting into the car, Fix: D-pad left with a gamepad, and Fix: Error on a gamepad click with empty hands. Camera views acts on the car and is in [car.md](car.md#camera-views). Facts are derived from the code and the scene data of game 1.0.

## Items stay in hand when getting into the car

Source: `src/Game/Player/QolKeepItemsInCar.cs`, `src/Game/Player/QolKeepItemsInCar.Patch.cs`.

- Items stay in hand when getting into the car: `DragRigidbody.DropAllItems` does nothing but drop what is held: slots 1 (not a car key), 2 and 3 are unregistered from their drop-off points, get layer `Default` and a rigidbody, `ThrowLogic`, a throw force, and unpurchased shop goods return to the shelf; no other state is reset. `SeatLogic.Trigger` starts it by name (`StartCoroutine("DropAllItems")`); the mod replaces that call by `QolKeepItemsInCar.Start`, which starts nothing with the mod on, so everything the player holds stays in the hands and the rest of `Trigger` (seating, tween, mouse look, `DragRigidbody` disabled until `RestoreControl`) is unchanged. `BedLogic` and `MagazineLogic` start the same coroutine and are left alone. Key inserted when getting in works with it on: the key is found in any of the three hand slots .

## Fix: Car key kept when getting into the car

Source: `src/Game/Player/FixKeyInHand.cs`, `src/Game/Player/FixKeyInHand.Patch.cs`.

Game behavior behind the mod Fix: Car key kept when getting into the car (`KeyInHandFix`), from the code of game 1.0.

- `DragRigidbody.DropAllItems` throws everything the player holds: sitting down in the car (`SeatLogic.Trigger`), going to bed (`BedLogic`), and the magazine (`MagazineLogic`) start it. The car key (the held object named `CarKey`) is spared, but only in hand 1; the blocks for hand 2 and hand 3 have no such test.
- The key is picked up like any item and goes to the first free hand, so with hand 1 taken it is in hand 2 or 3, and is thrown into the car or the room when the player sits down or goes to bed.
- With the fix, `FixKeyInHand.Before` (prefix of `DropAllItems`) takes a key out of hand 2 or 3 and `FixKeyInHand.After` (postfix) puts it back into hand 1 with the game's own `Holding2ToHands`, which is where the game keeps a key in hand 1 through the same method. The other items are thrown as before. Items stay in hand when getting into the car replaces the call of `DropAllItems` in `SeatLogic.Trigger`, so it is unaffected; the key in hand through the bed and the magazine is kept with either mod.

## Fix: D-pad left with a gamepad

Source: `src/Game/Player/FixPadItemSwitch.cs`, `src/Game/Player/FixPadItemSwitch.Patch.cs`, `src/Game/Controls/PadInput.cs`.

Game behavior behind the mod Fix: D-pad left with a gamepad (`PadItemSwitchFix`), from the code of game 1.0.

- `DragRigidbody.Update` switches the items in the player's hands with the mouse wheel (one direction `MoveItemsRight`, the other `MoveItemsLeft`) and with the gamepad's D-pad (`JoypadDpadX` at 1 or -1, then a 0.3 s wait). Both D-pad directions call `MoveItemsRight`, so D-pad left switches the same way as D-pad right.
- With the fix the call of the left branch is `FixPadItemSwitch.Left`, which calls `MoveItemsLeft` while the mod is on. The two D-pad reads go through `PadInput.Axis`, which reads the axis as the game does.

## Fix: Error on a gamepad click with empty hands

Source: `src/Game/Player/FixPadClick.cs`, `src/Game/Player/FixPadClick.Patch.cs`, `src/Game/Controls/PadInput.cs`.

Game behavior behind the mod Fix: Error on a gamepad click with empty hands (`PadClickFix`), from the code of game 1.0.

- In gamepad mode (`mainMenu.padInput` 1, set in the game's options) `DragRigidbody.Update` sends `UnAction` to the item in hand 1 when the pad's click button goes down (`Fire1`, which the game's input manager maps to joystick button 0 only). Unlike the mouse and key branches beside it, that branch does not test whether hand 1 holds anything, so every pad click with empty hands throws a `NullReferenceException` (logged; the rest of that frame's `Update` is skipped).
- With the fix the button read of that branch is `FixPadClick.Down`, which reads the button through `PadInput.ButtonDown` and, while the mod is on, counts the press only when hand 1 holds an item. With empty hands the click goes on to the other branches, which test the hand and do nothing.

## Torch

Source: `src/Game/Player/QolTorch.cs`, `src/Game/Player/QolTorch.Info.cs`.

Game behavior behind the mod Torch (`Torch`), from the code of game 1.0.

- A spotlight (`TorchLight` on the scene's director, about 20 m of reach, 55 degrees) hangs on the player's camera, a little to the right of and below the eyes.
- The key is the action `Torch` of `keys.ini` (default F, on foot; [controls.md](controls.md#key-bindings)). In the car F is the key of the hazard lights; the two never act at the same time. The key works with Key bindings extended off; its row on the game's key page needs both mods.
- In the driver's seat the torch goes off and stays off after getting out. It uses no battery and nothing is saved.
