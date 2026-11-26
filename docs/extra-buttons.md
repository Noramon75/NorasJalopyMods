# Extra buttons

Keyboard keys for the dashboard controls in the driver's seat, and a sprint key while walking.

| Key | Control (class) | Behavior |
|---|---|---|
| Space | handbrake (`HandbrakeLogic`) | like a click: apply or release |
| F | hazard lights (`HazardsLogic`) | like a click |
| H | horn (`CarHorn`) | sounds while held; the game breaks the horn after 15 s of continuous use |
| J | ignition (`IgnitionLogic`) | like holding the mouse on the key: hold to crank, release to let go |
| K | wipers (`WindowWipersLogic`) | like a click |
| L | lights (`HeadlightLogic`) | like a click: steps through the game's light positions |
| R | radio (`RadioFreqLogic`) | like a click on the radio knob |
| Left Shift | walking speed (`RigidbodyController`) | 16 instead of 8 while held; crouching stays at 3 |

Jalopy 1.0 has no turn signals.

## How it works

- Clicking a control makes `DragRigidbody` send the message `Trigger` to its GameObject. Extra buttons puts a prefix in front of each control's `Update()` that sends the same message when the key goes down, so the game's own conditions apply (battery, driver's seat, border).
- The prefix only acts while the player sits in the driver's seat and `Time.timeScale` is above 0 (not paused). Sitting is `SeatLogic.isSat` of the seat in `RigidbodyController.seatObj` (set by a click on the seat); `RigidbodyController.driving` (set by a click on the steering wheel) counts as well. The controller is found once with `FindObjectOfType` and cached.
- Horn and ignition decide "still held" and "released" with `Input.GetKey`/`GetKeyUp` on the mouse button. Those calls in `CarHorn.Update`, `IgnitionLogic.Update`, and the ignition's trigger coroutine are replaced by methods that also check the bound key.
- `RigidbodyController.FixedUpdate` sets the walking speed to the constant 8; that constant is replaced by a call that returns 16 while Left Shift is held.
- The methods live in the added type `JalopyMod.ExtraButtons`, which is also how the patcher detects the feature. The expected numbers of hooks (7 prefixes, 4 held checks, 2 + 2 release checks, 1 speed) are checked; any other count aborts the build.
- The keys are fixed. Keys the player binds to the same letters in the game's options also keep their game function. Not used by the game code of 1.0: F, H, J, K, L, R; Space is jump, which the game ignores while driving; Q is drop/turn page and is therefore not used.

## Verification status (2026-11-26)

- `src/test/Test-JalopyMod.ps1`: all prefixes and replacements are in place.
- In game (user report, 2026-11-26): the keys work while driving. The driver's seat check without driving mode is not checked in game.
