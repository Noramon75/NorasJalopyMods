# Third-person view

Behavior of the mod Third-person view and the game behavior it relies on, derived from the code of game 1.0 (2026-11-28). Not yet checked in game; the camera position is a first guess.

- The player camera (tag `MainCamera`) carries `MouseLook` (pitch), `HeadBobber`, and `DragRigidbody`, which casts every interaction ray from it; its parent, the player, carries `MouseLook` (yaw) and `RigidbodyController`, which rewrites the camera's local height every physics step. While seated the chain is car → `SeatLogic.seatLoc` → player → camera; `SeatLogic.isSat` is set when sitting down starts and cleared when getting out starts.
- The game uses V only on its key binding page; a game action bound to V by the player would fire as well.
- The mod adds a component to the player camera (`ThirdPerson.Attach`, prefix in `RouteGenerator.Start`). While the player sits in the car and the game is not paused, V toggles the view. The camera is moved only for rendering: `OnPreCull` sets a pose 6.5 m behind and 3 m above the car's origin, looking at a point 0.8 m above it, and the end of the frame restores the seat pose. All game logic therefore sees the seat: interaction rays, mouse look, rain, and sound stay as in first person, and the mouse still aims from the seat in third person.
- The travel book is shown in first person while it is open. The choice stays while the player gets out and in again, for the game session.
