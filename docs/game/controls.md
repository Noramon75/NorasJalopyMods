# Controls

Mods of the controls (`src/Game/Controls`): Key bindings extended with its key page, indicators, and pick-up keys, Fix: Mouse comes loose after switching windows. Facts are derived from the code and the scene data of game 1.0.

## Key bindings extended

Source: `src/Game/Controls/QolExtraButtons.cs`, `src/Game/Controls/QolExtraButtons.Patch.cs`, `src/Game/Controls/HelperKeyBindings.cs`, `src/Game/Controls/HelperKeyMenu.cs`, `src/Game/Controls/HelperIndicators.cs`, `src/Game/Controls/HelperPickUpKeys.cs` with their `.Info.cs` and `.Patch.cs` files.

> Describes the game behavior behind this mod and its implementation; its hook is listed in [architecture.md](../architecture.md#hooks). The keys come from `keys.ini`.

Keyboard keys for the dashboard controls in the driver's seat, and a sprint key while walking.

Each action acts only in its mode: on foot (outside the driver's seat), in the car (driver's seat, in any driving mode), driving mode off (driver's seat; `RigidbodyController.driving` false, see `CarLogic.DrivingGo`). With driving mode on there are no actions of their own. Two actions may share a key when their modes never overlap (on foot never overlaps the car modes); no default key is shared.

| Default key | Action (id) | Mode | Control (class) | Behavior |
|---|---|---|---|---|
| Left Shift | Run (`Run`) | on foot | `RigidbodyController` | walking speed 16 instead of 8 while held; crouching stays at 3 |
| F | Torch (`Torch`) | on foot | none | belongs to the mod [Torch](player.md#torch) |
| Space | Handbrake / driving mode (`Handbrake`) | in the car | `HandbrakeLogic` | like a click: apply or release |
| R | Radio (`Radio`) | in the car; on the title screen too | `RadioFreqLogic` | like a click on the radio knob (on the title screen the radio of the Laika there, for example to switch it off and hear Main menu Laika revs) |
| T | Driver's window (`DriverWindow`) | in the car | `WindowLogic` | like a click on the window handle (the game's chance of a stuck handle applies) |
| L | Lights (`Lights`) | in the car | `HeadlightLogic` | like a click: steps through the game's light positions |
| Y, X | Left and right indicator (`IndicatorLeft`, `IndicatorRight`) | in the car | `HazardsLogic` | blinks the lamps of one side like the hazard lights; see [Indicators](#indicators) |
| F | Hazard lights (`HazardLights`) | in the car | `HazardsLogic` | like a click |
| H | Horn (`Horn`) | in the car | `CarHorn` | sounds while held; the game breaks the horn after 15 s of continuous use |
| J | Wipers (`Wipers`) | in the car | `WindowWipersLogic` | like a click |
| U | Wiper spray (`WiperSpray`) | in the car | `WindowWiperSprayLogic` | like a click (`Trigger`, a coroutine: the game's battery check and error sound apply) |
| G | Driver's door (`DriverDoor`) | in the car | `DoorLogic` | like a click on the door: opens or closes it; a locked door plays its locked sound. With driving mode on it only closes the door |
| K | Insert the key (`InsertKey`) | driving mode off | `IgnitionLogic` | puts the key from the hand or the sun visor into the ignition (the routine of [Key inserted when getting in](car.md#key-inserted-when-getting-in)); the ignition is not turned. The ignition's error sound plays when the engine is on or no key is within reach. Pulling the key out is not built (open) |
| I | Ignition (`Ignition`) | driving mode off | `IgnitionLogic` | like holding the mouse on the key: hold to crank, release to let go |
| E | Get out (`GetOut`) | driving mode off | `DoorExitLogic` | like a click on the exit sign, which the game shows only while the driver's door is open |
| M, Z, P, C | Travel book, Laika manual, Passport, Wallet (`TravelBook`, `Manual`, `Passport`, `Wallet`) | driving mode off | `MapLogic`, `MagazineLogic`, `ObjectPickup` | like a click on the item in the car; see [Travel book, manual, passport, wallet](#travel-book-manual-passport-wallet) |

Horn, Lights, Hazard lights, and Wipers act in the driver's seat in any driving mode, Ignition only with driving mode off.

### Indicators

Jalopy 1.0 has no turn signals. The hazard lights (`HazardsLogic.Trigger` starts the coroutine `CarLogic.HazardLights`) switch all four lamps on and off every 0.5 s: the lamp meshes (`frontRHeadlight`, `frontLHeadlight`, `rearRHeadlight`, `rearLHeadlight`) get the on or off material, the four headlight `Light` components (`lightFrontRHeadlight` and so on) are enabled or disabled, and each step plays a click. With Key bindings extended on, the indicator keys do the same for one side only, front and rear, without a sound:

- Y switches the left indicator on, a second press switches it off; X does the same for the right side. Pressing the other side's key moves the blinking over. The keys act in the car in any driving mode.
- The hazard lights take over: while they are on, the indicator keys do nothing; switching them on ends the indicator. An indicator needs what the hazard button needs (a battery that has charge or a running engine, and is not broken) and ends when that is gone.
- When the indicator ends, its side's lamps go back to what the headlight switch says (`CarLogic.headlightsOn`). The blinking goes on when the player gets out, like the hazard lights; it is not saved and is off after loading a game. The battery is not drained by the indicator.
- Sides: `frontLHeadlight` and `rearLHeadlight` are the meshes `FL_HeadLight` and `L_RearLight`, on the side of the driver's seat `L_Seat` and the driver's door `L_Door`, i.e. the left side (scene data of game 1.0). A glass cap in front of the left headlight makes that lamp look grey when it is lit; [Headlights repaired](car.md#headlights-repaired) hides it.
- Implementation: `src/Game/Controls/HelperIndicators.cs`, a prefix `HelperIndicators.Tick(this)` in `HazardsLogic.Update` (the hazard button exists once, in the player's car). Built from the decompiled code and scene data. The rear light sources are crossed in the game (`lightRearLHeadlight` lights the right side, `lightRearRHeadlight` the left one); the hazard lights switch both, so only one side shows it, and the indicator uses the source of its own side. The two sources differ in colour (game 1.0: `LRLight` RGBA 0.988/0.796/0.831/1, `RRLight` 0.750/0.607/0.634/0, both pale pink, so one side alone looked different); with Key bindings extended on, the paler one gets the colour of the redder one once per car (its own alpha kept), for the indicators, the hazard lights, and the headlights alike. With debug messages on, both colours and positions are logged then.

### Travel book, manual, passport, wallet

The four keys do what a click on the item in the car does. All four items are tagged `Pickup`; a click makes `DragRigidbody.Update` set its `pickingUp` flag and send the item the message `PickUp`:

| Key | Item (scene object, game 1.0) | Place in the car | What `PickUp` does |
|---|---|---|---|
| M | travel book (`Map`, `MapLogic`) | driver's door pocket (`L_Door/MapLoc`) | `MapLogic.PickUp` opens the book (only seated and not driving) |
| Z | Laika manual (`LaikaUserManual_2`, `MagazineLogic`) | dashboard shelf | `MagazineLogic.PickUp` opens the manual |
| P | passport (`PassportStuff`, `PassportLogic`, `ObjectPickup`) | dashboard (`PassportLoc`) | `ObjectPickup.PickUp` takes it into the hand |
| C | wallet (`Wallet`, `Wallet`, `ObjectPickup`) | dashboard (`WalletLoc`) | `ObjectPickup.PickUp` takes it into the hand |

- The key acts only when the item is in the player's car (in the car's hierarchy, wherever it lies there), is not already in the hand (see below), and its collider is on (an open book switches its own off), no pick-up is running, and no book is open. Otherwise nothing happens; with debug messages on, a line says the item is not in the car or cannot be taken now. The travel book and the manual start inactive in the uncle's hand and count only once he has handed them over.
- Second press: the key puts the item back. The mode rule stays (driving mode off); a debug line says `put back` or that it cannot be put back now.
  - Passport and wallet in a hand slot: they have no drop-off point to use ("no place"), so the key remembers where the item lay when it took it (parent, local position and rotation, the colliders' trigger state) and puts it back exactly there; taken by mouse, it uses the place named `PassportLoc` or `WalletLoc` in the car. A `HoldingLogic` on that place, if any, gets its `DropOff` message; it counts as taken only when another item lies in it. The hand slot is cleared like the game does (`Holding2ToHands` when slot 2 is filled).
  - Travel book and manual while open (collider off, `isBookOpen`): they close the way the game's close keys do (drop key, the get-out key, pause). `MagazineLogic.Close` (`ZoomOutClose` when zoomed) is called; the travel book closes inline in `MapLogic.Update`, so `HelperPickUpKeys.CloseMap` repeats those steps (page parts off, closing animation, tween back to the door pocket, `ResumeCamera`). The game's tween goes in world space to where the door pocket is when it starts (0.5 s after the close) and `ResumeCamera` does not reset the book, so a door opened or a car moving during the next second left the book at the old point, beside the pocket; `CloseMap` tweens it instead to the pocket's local pose (0, 0, 0) under `doorLoc`, whose child the book stays from `PickUp` on, so it follows the door. Route selected automatically and Map closes after route selection close the book through `CloseMap` too. Not while `inputRestrictDropPress` is set, like the game's keys.
  - If the game binding has "drop item" on C, the wallet key, C takes the wallet and the game drops it at once. The key page marks such conflicts against the game's current keys.
- Implementation: `src/Game/Controls/HelperPickUpKeys.cs`, a prefix `HelperPickUpKeys.Press(this)` in `DragRigidbody.Update` (the player camera's click handler), which sends the same `PickUp` message. Built from the decompiled code and scene data of game 1.0.

### Key bindings

The keys are read once per game session from `%APPDATA%\NorasJalopyMods\keys.ini`, next to `mods.ini`: one line `Id=key1,key2` per action with Unity key names (`left shift`, `space`, `f1`), `#` starts a comment line. Each action has two keys, the second is empty by default. Unknown ids and invalid lines are ignored, an id that is missing takes its default; without the file all defaults apply. The app does not write or delete the file; the game's key binding page does (below). The overlap rule and the conflict check (the same key in modes that can act at the same time, also against the game's own keys as the game holds them now, edits on its page included, which the game's page does not check; without the game's assignment the defaults count) are `KeyBindingsFormat.Overlap` and `Conflicts`.

### The key binding page

With Key bindings extended on, the game's key binding page (title menu: Options, Gameplay, Key input; pause menu: Options, Key bindings) has a button `KEYS 1/3`. Each click shows the next page:

| Page | Column 1 | Column 2 | Column 3 |
|---|---|---|---|
| `KEYS 1/3` | the game's own page, unchanged | | |
| `KEYS 2/3` | On foot: Run, Torch (with the mod [Torch](player.md#torch) on) | In the car: Handbrake / driving mode, Radio, Driver's window, Lights, Left indicator, Right indicator | In the car (cont.): Hazard lights, Horn, Wipers, Wiper spray, Driver's door |
| `KEYS 3/3` | Driving mode off: Insert the key, Ignition, Get out, Travel book, Laika manual | Driving mode off (cont.): Passport, Wallet | Conflicts |

The layout is `KeyBindingsFormat.PageHeaders` and `PageColumns`; no column has more than six rows, the room of the pause menu's page.

- Rebinding: click a key box (it turns yellow), then press the new key. Backspace clears the second key; on the first key it is bound like any other key. A mouse click anywhere cancels. Escape is not bound and does not leave the page while a key is awaited; otherwise it leaves the page like Back. Mouse buttons cannot be bound. An empty second key shows a faint copy of the first key's picture.
- Accept saves the keys of the mod's pages to `keys.ini` together with the game saving its own keys; the new keys apply at once, also in the running game. `output_log.txt` gets the line `[NorasJalopyMods] keys saved to …: <id>=<key1>,<key2>; …` naming the changed actions. Accept without a change writes nothing.
- Back (and Escape) discards the changes on all pages, like the game does with its own keys.
- Reset to default on page 2 or 3 resets the mod's keys to their defaults and leaves the game's keys alone; on page 1 it resets the game's keys as before and leaves the mod's keys alone. Either takes effect with Accept.
- Conflicts (as above) tint both key boxes red; page 3 lists them as "key: action / action". They are warnings: the keys can still be saved.
- With Key bindings extended off there is no button and the game's page is unchanged.

### How it works

- Clicking a control makes `DragRigidbody` send the message `Trigger` to its GameObject. Key bindings extended puts a prefix in front of each control's `Update()` that sends the same message when the key goes down, so the game's own conditions apply (battery, driver's seat, border).
- The logic is C#: `src/Game/Controls/QolExtraButtons.cs` (key and mode checks), `src/Game/Controls/HelperKeyBindings.cs` (reads `keys.ini`), `src/Shared/Config/KeyBindingsFormat.cs` (action table, file format, conflicts). The prefixes call `QolExtraButtons.Down("<action id>")`. Wiper spray, doors, windows, get out, and insert the key pass the control itself to a hook of `ExtraButtons` (`this` in `Update` of `WindowWiperSprayLogic`, `DoorLogic`, `WindowLogic`, `DoorExitLogic`, `IgnitionLogic`), because the game has several doors and windows: the hook acts only for the car the player sits in, and for the door that is `SeatLogic.driverDoor` of the player's seat (the window whose `doorScriptTrgt` is that door).
- The prefix only acts while the action's mode is active (see above) and the game is not paused: `Time.timeScale` is 1 and `mainMenu.isPaused` is 0 (`Pause` sets 1 and fades the time scale to 0 over 0.8 s, the pause pages use 3 to 7, `UnPause` sets 2 and 0.8 s later 0). On-foot actions would otherwise work in the pause menu, since the player counts as not seated there. While the travel book or the Laika manual is open (`MapLogic` / `MagazineLogic.isBookOpen`) or still flying out or back (an `iTween` on it, or its collider off, from `PickUp` until `ResumeCamera`), only the Travel book and Laika manual keys act, so they can close it. The game clears `isBookOpen` when the close key is pressed (drop, get-out, Escape) and gives the player's controls back only when the book is back (`ResumeCamera`); a handbrake or ignition key acting in between let the car move under the book's world-space tween, and the book stayed on the road (the manual is found by its name `LaikaUserManual_2`, since the Laika dealer's catalogues and the home storage clipboard run `MagazineLogic` too). The view key of Camera views ([car.md](car.md#camera-views)) follows the same pause check. Sitting is `SeatLogic.isSat` of the seat in `RigidbodyController.seatObj` (set by a click on the seat); `RigidbodyController.driving` (set by a click on the steering wheel) counts as well. The controller is found once with `FindObjectOfType` and cached.
- Horn and ignition decide "still held" and "released" with `Input.GetKey`/`GetKeyUp` on the mouse button. Those calls in `CarHorn.Update`, `IgnitionLogic.Update`, and the ignition's trigger coroutine are replaced by methods that also check the bound key. The ignition's methods also serve [Engine starts when accelerating](car.md#engine-starts-when-accelerating), whatever this mod's switch.
- Ignition without the key (found in the code and scene data of game 1.0): `IgnitionLogic.Trigger` tests for the key with `transform.parent.GetChild(1)`, but child 1 is the key's drop-off point (`HoldingLogic`), which always exists, so the game starts with the mouse even without the key. The mod passes that call through `QolExtraButtons.KeyChild`, which returns nothing while no `ObjectPickup` (the key, parented to the drop-off point by `ObjectPickup.DropOff`) is in it; with the mod on, the ignition needs the key for the mouse and for the ignition key.
- Running on stairs: running down the beach stairs works, running up does not; the player hops off each step, because `RigidbodyController.FixedUpdate` steers only while `grounded`, which `OnCollisionStay` sets and every physics step clears. A grace time while running does not help; the beach stairs stay a known limitation.
- `IgnitionLogic.Update` cranks only while `isTriggered` and `isGlowing` are set; `isGlowing` means the cursor is on the ignition key (`RaycastEnter`/`RaycastExit`). That is why a key press alone would not start the engine (found in the code of game 1.0). The mod passes the flag through `QolExtraButtons.IgnitionHovered`, which also counts the held key.
- `RigidbodyController.FixedUpdate` sets the walking speed to the constant 8; that constant is replaced by a call that returns 16 while Left Shift is held.
- The key binding page (`src/Game/Controls/HelperKeyMenu.cs`): a postfix on `MainMenuBook.OpenOptionsKeyInput` (title) and `mainMenu.OpenOptionsSetKeyBindings` (pause) builds the extra pages once under the game's `InputOptions` object (`NJM_KeyPages`) and starts a working copy of the keys. Rows are clones of the game's first row of each column (`Forward`, `Accelerate`, `Pickup / Interact`; never the pause menu's `Backward`, `Left Strafe`, `Right Strafe`, `Crouch`, whose labels carry a stray `InvertMouse` button), headers are clones of the game's headers, the toggle is a clone of `Accept` at the height of "reset to default" (in the pause menu at -245 since the [pause menu layout](menu.md#pause-menu-layout) moved the page's buttons down). Rows sit on the game's row positions of the column, below them at the game's mean row step. The clones lose their click and key handlers (`UIButton.onClick` emptied, `UIKeyBinding`, `MainMenuClickers` removed; cloning, stripping, and the page helpers are the shared menu kit, `src/Game/Shared/Menu/MenuKit.cs`); each key box gets a `KeyBox` component, which receives NGUI's `OnClick` (left mouse button only). While page 2 or 3 shows, the game's active rows and headers are hidden; exactly those come back on page 1, at Accept or Back, and at the next open, so rows the game keeps hidden (`Item 3`) stay hidden.
- Capture: the page's `Update` waits for the next key down among the names of the menu's `inputStringLibrary`, each name once, without mouse buttons, and without the names Unity rejects (the scene holds the quote and backslash keys typed escaped, `\"` and `\\`; `Input.GetKey` throws for them). Key pictures are the menu's `keyboardInputUI` sprites at the name's first index, like the game's own boxes. During a capture the title menu's `EscChecker` is switched off and `MainMenuBook.bookClosed` set, the pause menu's `isPaused` moved off 4, so Escape and the right click do not leave the page; they are restored a frame after the capture ends.
- Accept, Back, Reset: a prefix on both `SaveKeyBindings` writes `keys.ini` (`HelperKeyBindings.Save`, which also replaces the keys in use); a prefix on both `ResetKeyBindingsToPrevSetting` drops the working copy; `if (HelperKeyMenu.Reset*(this)) return;` in front of both `ResetKeyInputToDefault` skips the game's reset while page 2 or 3 shows.
- Keys bound to the same key as a game action keep both functions; the page shows such conflicts but does not block them. Not used by the game code of 1.0: F, H, J, K, L, R, U; Space is jump, which the game ignores while driving; Q is drop/turn page and is therefore not used.

### Drop item follows the game's binding

The game drops the held item on `assignedInputStrings[18]` and `[19]` (the key page's "drop item" keys) and also on `Input.GetButtonDown("Drop")` (`DragRigidbody`, `MapLogic`, `MagazineLogic`, `Scene1_Logic`), an input manager button that is not part of the key page. Q would keep dropping the item after rebinding it. With Key bindings extended on, every `GetButtonDown("Drop")` call goes through `QolExtraButtons.DropButton`, which ignores that button, so only the game's binding drops the item. With the switch off the game is unchanged. That the "Drop" button is fixed to Q is concluded from behavior; the input manager's settings were not read.

## Fix: Mouse comes loose after switching windows

Source: `src/Game/Controls/FixFreeMouse.cs`.

Game behavior behind the mod Fix: Mouse comes loose after switching windows (`FreeMouseFix`), from the code of game 1.0.

- Windows releases the mouse when the game's window loses the focus. `mainMenu.Update` holds it again at the next key or click, but only while `mainMenu.lockCursor` is set. `MagazineLogic` sets that off when the Laika catalogue is opened and leaves it off when it is closed, so after a look into the catalogue the mouse stays loose.
- With the fix, `FreeMouseWatch` remembers whether the mouse was held before the focus was lost and holds it again in the first frames after the return, unless the pause menu is open. `Screen.lockCursor` is set off and on for that, because setting it to the value it has does nothing.
