# Player

Mods of the player figure (`src/Game/Player`): Third-person view and Keep items when getting in. Facts are derived from the code and the scene data of game 1.0 unless a check in game is named.

## Third-person view

Source: `src/Game/Player/GfxThirdPerson.cs`, `src/Game/Player/GfxThirdPerson.Patch.cs`.

Behavior of the mod Third-person view and the game behavior it relies on, derived from the code of game 1.0. Checked in game (version 2.0 preview): the view switches; the first version showed the car only from the side and could not be turned; the orbiting camera with a tilt of 10 degrees is confirmed.

- The player camera (tag `MainCamera`) carries `MouseLook` (pitch), `HeadBobber`, and `DragRigidbody`, which casts every interaction ray from it; its parent, the player, carries `MouseLook` (yaw) and `RigidbodyController`, which rewrites the camera's local height every physics step. While seated the chain is car → `SeatLogic.seatLoc` → player → camera; `SeatLogic.isSat` is set when sitting down starts and cleared when getting out starts.
- The game uses V only on its key binding page; a game action bound to V by the player would fire as well.
- The mod adds a component to the player camera (`GfxThirdPerson.Attach`, prefix in `RouteGenerator.Start`). While the player sits in the car and the game is not paused, V toggles the view. The camera is moved only for rendering: `OnPreCull` sets the third-person pose and the end of the frame restores the seat pose. The camera orbits a point 0.8 m above the car's origin at 7.2 m, in the direction the player looks from the seat, tilted down by 10° (25° at first, lowered later): looking ahead puts it behind and above the car, and the mouse turns it around the car within the seat's look limits. The car model's forward axis points sideways (the fixed pose behind the car along that axis showed the car from the side), so the pose follows the look direction instead. All game logic therefore sees the seat: interaction rays, mouse look, rain, and sound stay as in first person, and the mouse still aims from the seat in third person.
- The travel book is shown in first person while it is open. The choice stays while the player gets out and in again, for the game session.

## Keep items when getting in

Source: `src/Game/Player/QolKeepItemsInCar.cs`, `src/Game/Player/QolKeepItemsInCar.Patch.cs`.

- Keep items when getting in: `DragRigidbody.DropAllItems` does nothing but drop what is held: slots 1 (not a car key), 2 and 3 are unregistered from their drop-off points, get layer `Default` and a rigidbody, `ThrowLogic`, a throw force, and unpurchased shop goods return to the shelf; no other state is reset. `SeatLogic.Trigger` starts it by name (`StartCoroutine("DropAllItems")`); the mod replaces that call by `QolKeepItemsInCar.Start`, which starts nothing with the mod on, so everything the player holds stays in the hands and the rest of `Trigger` (seating, tween, mouse look, `DragRigidbody` disabled until `RestoreControl`) is unchanged. `BedLogic` and `MagazineLogic` start the same coroutine and are left alone. Insert the key when getting in works with it on: the key is found in any of the three hand slots (before, a key in slot 2 was thrown out first). Verified in game (Jalopy 1.0): the held items stay in the hands when getting in and out, the view, the dashboard clicks and the drop key in the seat behave as usual, and with the mod off getting in drops everything as in the game while Insert the key when getting in still works.
