# Player

Mods of the player figure (`src/Game/Player`): Keep items when getting into the car. Third-person view acts on the car and is in [car.md](car.md#third-person-view). Facts are derived from the code and the scene data of game 1.0 unless a check in game is named.

## Keep items when getting into the car

Source: `src/Game/Player/QolKeepItemsInCar.cs`, `src/Game/Player/QolKeepItemsInCar.Patch.cs`.

- Keep items when getting into the car: `DragRigidbody.DropAllItems` does nothing but drop what is held: slots 1 (not a car key), 2 and 3 are unregistered from their drop-off points, get layer `Default` and a rigidbody, `ThrowLogic`, a throw force, and unpurchased shop goods return to the shelf; no other state is reset. `SeatLogic.Trigger` starts it by name (`StartCoroutine("DropAllItems")`); the mod replaces that call by `QolKeepItemsInCar.Start`, which starts nothing with the mod on, so everything the player holds stays in the hands and the rest of `Trigger` (seating, tween, mouse look, `DragRigidbody` disabled until `RestoreControl`) is unchanged. `BedLogic` and `MagazineLogic` start the same coroutine and are left alone. Insert the key when getting in works with it on: the key is found in any of the three hand slots (before, a key in slot 2 was thrown out first). Verified in game (Jalopy 1.0): the held items stay in the hands when getting in and out, the view, the dashboard clicks and the drop key in the seat behave as usual, and with the mod off getting in drops everything as in the game while Insert the key when getting in still works.
