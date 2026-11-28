# Extra key bindings

> Describes the game behavior behind this mod and its implementation in version 1.2.1 (PowerShell patcher; the paths below refer to commit `5a1e2d9`). Version 2.0 reimplements the mod; its hook is listed in [architecture.md](architecture.md#hooks).

Keyboard keys for the dashboard controls in the driver's seat, and a sprint key while walking.

| Default key | Action | Control (class) | Behavior |
|---|---|---|---|
| Space | Handbrake | `HandbrakeLogic` | like a click: apply or release |
| F | Hazard lights | `HazardsLogic` | like a click |
| H | Horn | `CarHorn` | sounds while held; the game breaks the horn after 15 s of continuous use |
| J | Ignition | `IgnitionLogic` | like holding the mouse on the key: hold to crank, release to let go |
| K | Wipers | `WindowWipersLogic` | like a click |
| L | Lights | `HeadlightLogic` | like a click: steps through the game's light positions |
| R | Radio | `RadioFreqLogic` | like a click on the radio knob |
| Left Shift | Run | `RigidbodyController` | walking speed 16 instead of 8 while held; crouching stays at 3 |

Jalopy 1.0 has no turn signals.

## Key bindings

The keys are set on the game's own key binding page (title menu and pause menu). A button "MORE KEYS" next to "Reset to default" switches to a second page with the eight actions, placed in the game's columns (On Foot: Run; Driving: Handbrake, Hazard lights, Horn, Ignition; Interactions: Wipers, Lights, Radio), and "GAME KEYS" switches back. Each action has two keys like the game's actions. Clicking a key field waits for a key: Escape or a mouse click cancels, Backspace clears the second key. "Reset to default" on the mod's page resets the mod's keys (the game resets its own keys at the same time). The keys are stored in Unity's PlayerPrefs under `JalopyMod.Key.<action>.<slot>`, separate from the game's save files, and take effect immediately.

## How it works

- Clicking a control makes `DragRigidbody` send the message `Trigger` to its GameObject. Extra key bindings puts a prefix in front of each control's `Update()` that sends the same message when the key goes down, so the game's own conditions apply (battery, driver's seat, border).
- The logic is C#: `src/hooks/ExtraButtons.cs` (key checks), `KeyBindings.cs` (storage), `KeyNames.cs` (the 103 key names of the game's binding page with their pictures, taken from `mainMenu.UpdateKeyboardInputChange`), `KeyBindingsMenu.cs` (the second page). The prefixes call `ExtraButtons.Down("<action>")`.
- The prefix only acts while the player sits in the driver's seat and `Time.timeScale` is above 0 (not paused). Sitting is `SeatLogic.isSat` of the seat in `RigidbodyController.seatObj` (set by a click on the seat); `RigidbodyController.driving` (set by a click on the steering wheel) counts as well. The controller is found once with `FindObjectOfType` and cached.
- Horn and ignition decide "still held" and "released" with `Input.GetKey`/`GetKeyUp` on the mouse button. Those calls in `CarHorn.Update`, `IgnitionLogic.Update`, and the ignition's trigger coroutine are replaced by methods that also check the bound key.
- Ignition without the key (found in the code and scene data of game 1.0, 2026-11-28): `IgnitionLogic.Trigger` tests for the key with `transform.parent.GetChild(1)`, but child 1 is the key's drop-off point (`HoldingLogic`), which always exists, so the game starts with the mouse even without the key. Version 2.0 passes that call through `ExtraButtons.KeyChild`, which returns nothing while no `ObjectPickup` (the key, parented to the drop-off point by `ObjectPickup.DropOff`) is in it; with the mod on, the ignition needs the key for the mouse and for J.
- Running on stairs (user, test 6, 2026-11-28): running down the beach stairs works, running up does not; the player hops off each step, because `RigidbodyController.FixedUpdate` steers only while `grounded`, which `OnCollisionStay` sets and every physics step clears. A grace time while running did not help in game and was removed; the beach stairs stay a known limitation.
- `IgnitionLogic.Update` cranks only while `isTriggered` and `isGlowing` are set; `isGlowing` means the cursor is on the ignition key (`RaycastEnter`/`RaycastExit`). That is why the key of version 1.2 did not start the engine (found in the code of game 1.0, 2026-11-27). Version 2.0 passes the flag through `ExtraButtons.IgnitionHovered`, which also counts the held key.
- `RigidbodyController.FixedUpdate` sets the walking speed to the constant 8; that constant is replaced by a call that returns 16 while Left Shift is held.
- The page: a prefix in `mainMenu.Update()` and `MainMenuBook.Update()` calls `KeyBindingsMenu.TickPause/TickTitle`. When the key binding page is open the first time, it clones a game row (label plus two key fields, `keyboardInputTarget`) per action and the "Reset to default" button for the toggle, removes their click and key handlers (`UIButton.onClick`, `UIKeyBinding`, `MainMenuClickers`), and handles clicks itself through `UICamera.hoveredObject`. Key pictures come from the menu's `keyboardInputUI` sprites like the game's own fields. Rows the game keeps hidden stay hidden when switching back.
- The C# types are copied into the game DLL as `JalopyMod.ExtraButtons`, `KeyBindings`, `KeyNames`, `KeyBindingsMenu`; `JalopyMod.ExtraButtons` is how the patcher detects the feature. The expected numbers of hooks (7 prefixes, 4 held checks, 2 + 2 release checks, 1 speed, 2 menus) are checked; any other count aborts the build.
- Keys bound to the same key as a game action keep both functions; the page does not check for conflicts. Not used by the game code of 1.0: F, H, J, K, L, R; Space is jump, which the game ignores while driving; Q is drop/turn page and is therefore not used.

## Verification status (2026-11-26)

- `src/test/Test-JalopyMod.ps1`: all prefixes and replacements are in place, including the menu hooks.
- In game (user report, 2026-11-26, version 1.2.0): the keys work in the driver's seat without driving mode. The ignition key does not start the engine although it looks the same as with the mouse, and it acts even without the key in the ignition. Running works except on the stairs at the beach. The "MORE KEYS" page shows, but clicking a key field does not change the key; its headers do not match the actions, and the toggle's text is larger than the game's buttons.
- In game (user report, 2026-11-26): the keys work while driving. The driver's seat check without driving mode is not checked in game.
- In game (user, test 4, 2026-11-28, version 2.0 preview): J starts the engine only with the key inserted and cranks normally with it; the extra keys of version 2.0 are otherwise as in 1.2.
