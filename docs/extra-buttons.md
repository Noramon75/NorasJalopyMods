# Extra key bindings

> Describes the game behavior behind this mod and its implementation. Version 1.2.1 (PowerShell patcher; paths of that version refer to commit `5a1e2d9`) had its own key page; version 2.0 reimplements the mod; its hook is listed in [architecture.md](architecture.md#hooks). Since 2.1 the keys come from `keys.ini`.

Keyboard keys for the dashboard controls in the driver's seat, and a sprint key while walking.

Each action acts only in its mode (user, 2026-11-28): on foot (outside the driver's seat), in the car (driver's seat, always), driving mode off, driving mode on (`RigidbodyController.driving`, set by the handbrake lever or the key, see `CarLogic.DrivingGo`). Two actions may share a key when their modes never overlap.

| Default key | Action (id) | Mode | Control (class) | Behavior |
|---|---|---|---|---|
| Left Shift | Run (`Run`) | on foot | `RigidbodyController` | walking speed 16 instead of 8 while held; crouching stays at 3 |
| R | Radio (`Radio`) | in the car | `RadioFreqLogic` | like a click on the radio knob |
| I | Ignition (`Ignition`) | in the car | `IgnitionLogic` | like holding the mouse on the key: hold to crank, release to let go |
| Space | Handbrake (`Handbrake`) | in the car | `HandbrakeLogic` | like a click: apply or release |
| L | Lights (`Lights`) | driving mode on | `HeadlightLogic` | like a click: steps through the game's light positions |
| F | Hazard lights (`HazardLights`) | driving mode on | `HazardsLogic` | like a click |
| H | Horn (`Horn`) | driving mode on | `CarHorn` | sounds while held; the game breaks the horn after 15 s of continuous use |
| J | Wipers (`Wipers`) | driving mode on | `WindowWipersLogic` | like a click |

The table of all actions of version 2.1 (`src/Shared/KeyBindingsFormat.cs`) and the key page also list functions that follow in later steps: Driver's door (T) and Driver's window (Z) in the car; Insert the key (K), Get out (E), Travel book (M), Laika manual (H), Passport (P), Wallet (C) with driving mode off; Left and Right indicator (Y, X), Wiper spray (K) with driving mode on. Insert the key and Wiper spray share K, the manual and the horn share H, without a conflict. The indicators are not built (the game has no turn signals; open decision) and take part in no conflict check.

Changes from the fixed keys of 2.0: Ignition J to I, Wipers K to J; Horn, Lights, Hazard lights, and Wipers now act only with driving mode on (before: in the driver's seat), Radio, Ignition, and Handbrake in the driver's seat, Run on foot.

Jalopy 1.0 has no turn signals.

## Key bindings

The keys are read once per game session from `%APPDATA%\NorasJalopyMods\keys.ini`, next to `mods.ini`: one line `Id=key1,key2` per action with Unity key names (`left shift`, `space`, `f1`), `#` starts a comment line. Each action has two keys, the second is empty by default. Unknown ids and invalid lines are ignored, an id that is missing takes its default; without the file all defaults apply. The app does not write or delete the file; the game's key binding page does (below). The overlap rule and the conflict check (the same key in modes that can act at the same time, also against the game's own keys as the game holds them now, edits on its page included, which the game's page does not check; without the game's assignment the defaults count) are `KeyBindingsFormat.Overlap` and `Conflicts`. Version 1.2's "MORE KEYS" page and its PlayerPrefs storage are gone.

## The key binding page

With Extra key bindings on, the game's key binding page (title menu: Options, Gameplay, Key input; pause menu: Options, Key bindings) has a button `KEYS 1/3` (user, 2026-11-28). Each click shows the next page:

| Page | Column 1 | Column 2 | Column 3 |
|---|---|---|---|
| `KEYS 1/3` | the game's own page, unchanged | | |
| `KEYS 2/3` | On foot: Run | In the car: Radio, Ignition, Handbrake / driving mode, Driver's door, Driver's window | Driving mode off: Insert the key, Get out, Travel book, Laika manual, Passport, Wallet |
| `KEYS 3/3` | Driving mode on: Lights, Left indicator, Right indicator, Hazard lights | (continued) Horn, Wipers, Wiper spray | Conflicts |

The layout is `KeyBindingsFormat.PageHeaders` and `PageColumns`; no column has more than six rows, the room of the pause menu's page.

- Rebinding: click a key box (it turns yellow), then press the new key. Backspace clears the second key; on the first key it is bound like any other key. A mouse click anywhere cancels. Escape is not bound and does not leave the page while a key is awaited; otherwise it leaves the page like Back. Mouse buttons cannot be bound. An empty second key shows a faint copy of the first key's picture.
- Accept saves the keys of the mod's pages to `keys.ini` together with the game saving its own keys; the new keys apply at once, also in the running game. `output_log.txt` gets the line `[NorasJalopyMods] keys saved to …: <id>=<key1>,<key2>; …` naming the changed actions. Accept without a change writes nothing.
- Back (and Escape) discards the changes on all pages, like the game does with its own keys.
- Reset to default on page 2 or 3 resets the mod's keys to their defaults and leaves the game's keys alone; on page 1 it resets the game's keys as before and leaves the mod's keys alone. Either takes effect with Accept.
- Conflicts (as above) tint both key boxes red; page 3 lists them as "key: action / action". They are warnings: the keys can still be saved.
- With Extra key bindings off there is no button and the game's page is unchanged.

## How it works

- Clicking a control makes `DragRigidbody` send the message `Trigger` to its GameObject. Extra key bindings puts a prefix in front of each control's `Update()` that sends the same message when the key goes down, so the game's own conditions apply (battery, driver's seat, border).
- The logic is C#: `src/Game/ExtraButtons.cs` (key and mode checks), `src/Game/KeyBindings.cs` (reads `keys.ini`), `src/Shared/KeyBindingsFormat.cs` (action table, file format, conflicts). The prefixes call `ExtraButtons.Down("<action id>")`.
- The prefix only acts while the action's mode is active (see above) and `Time.timeScale` is above 0 (not paused). Sitting is `SeatLogic.isSat` of the seat in `RigidbodyController.seatObj` (set by a click on the seat); `RigidbodyController.driving` (set by a click on the steering wheel) counts as well. The controller is found once with `FindObjectOfType` and cached.
- Horn and ignition decide "still held" and "released" with `Input.GetKey`/`GetKeyUp` on the mouse button. Those calls in `CarHorn.Update`, `IgnitionLogic.Update`, and the ignition's trigger coroutine are replaced by methods that also check the bound key.
- Ignition without the key (found in the code and scene data of game 1.0, 2026-11-28): `IgnitionLogic.Trigger` tests for the key with `transform.parent.GetChild(1)`, but child 1 is the key's drop-off point (`HoldingLogic`), which always exists, so the game starts with the mouse even without the key. Version 2.0 passes that call through `ExtraButtons.KeyChild`, which returns nothing while no `ObjectPickup` (the key, parented to the drop-off point by `ObjectPickup.DropOff`) is in it; with the mod on, the ignition needs the key for the mouse and for J.
- Running on stairs (user, test 6, 2026-11-28): running down the beach stairs works, running up does not; the player hops off each step, because `RigidbodyController.FixedUpdate` steers only while `grounded`, which `OnCollisionStay` sets and every physics step clears. A grace time while running did not help in game and was removed; the beach stairs stay a known limitation.
- `IgnitionLogic.Update` cranks only while `isTriggered` and `isGlowing` are set; `isGlowing` means the cursor is on the ignition key (`RaycastEnter`/`RaycastExit`). That is why the key of version 1.2 did not start the engine (found in the code of game 1.0, 2026-11-27). Version 2.0 passes the flag through `ExtraButtons.IgnitionHovered`, which also counts the held key.
- `RigidbodyController.FixedUpdate` sets the walking speed to the constant 8; that constant is replaced by a call that returns 16 while Left Shift is held.
- The key binding page (`src/Game/KeyMenu.cs`): a postfix on `MainMenuBook.OpenOptionsKeyInput` (title) and `mainMenu.OpenOptionsSetKeyBindings` (pause) builds the extra pages once under the game's `InputOptions` object (`NJM_KeyPages`) and starts a working copy of the keys. Rows are clones of the game's first row of each column (`Forward`, `Accelerate`, `Pickup / Interact`; never the pause menu's `Backward`, `Left Strafe`, `Right Strafe`, `Crouch`, whose labels carry a stray `InvertMouse` button), headers are clones of the game's headers, the toggle is a clone of `Accept`. Rows sit on the game's row positions of the column, below them at the game's mean row step. The clones lose their click and key handlers (`UIButton.onClick` emptied, `UIKeyBinding`, `MainMenuClickers` removed); each key box gets a `KeyBox` component, which receives NGUI's `OnClick` (left mouse button only). While page 2 or 3 shows, the game's active rows and headers are hidden; exactly those come back on page 1, at Accept or Back, and at the next open, so rows the game keeps hidden (`Item 3`) stay hidden.
- Capture: the page's `Update` waits for the next key down among the names of the menu's `inputStringLibrary`, each name once, without mouse buttons, and without the names Unity rejects (the scene holds the quote and backslash keys typed escaped, `\"` and `\\`; `Input.GetKey` throws for them). Key pictures are the menu's `keyboardInputUI` sprites at the name's first index, like the game's own boxes. During a capture the title menu's `EscChecker` is switched off and `MainMenuBook.bookClosed` set, the pause menu's `isPaused` moved off 4, so Escape and the right click do not leave the page; they are restored a frame after the capture ends.
- Accept, Back, Reset: a prefix on both `SaveKeyBindings` writes `keys.ini` (`KeyBindings.Save`, which also replaces the keys in use); a prefix on both `ResetKeyBindingsToPrevSetting` drops the working copy; `if (KeyMenu.Reset*(this)) return;` in front of both `ResetKeyInputToDefault` skips the game's reset while page 2 or 3 shows.
- Keys bound to the same key as a game action keep both functions; the page shows such conflicts but does not block them. Not used by the game code of 1.0: F, H, J, K, L, R; Space is jump, which the game ignores while driving; Q is drop/turn page and is therefore not used.

## Verification status

- Key binding page of 2.1 (2026-11-28): built from the decompiled code and the scene data of game 1.0; the patch and its hook counts are checked by the tests, the page itself is not checked in game yet.
- Version 1.2.1, `src/test/Test-JalopyMod.ps1`: all prefixes and replacements are in place, including the menu hooks.
- In game (user report, 2026-11-26, version 1.2.0): the keys work in the driver's seat without driving mode. The ignition key does not start the engine although it looks the same as with the mouse, and it acts even without the key in the ignition. Running works except on the stairs at the beach. The "MORE KEYS" page shows, but clicking a key field does not change the key; its headers do not match the actions, and the toggle's text is larger than the game's buttons.
- In game (user report, 2026-11-26): the keys work while driving. The driver's seat check without driving mode is not checked in game.
- In game (user, test 4, 2026-11-28, version 2.0 preview): J starts the engine only with the key inserted and cranks normally with it; the extra keys of version 2.0 are otherwise as in 1.2.
