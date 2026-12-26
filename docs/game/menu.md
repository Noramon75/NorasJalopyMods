# Menu

Mods of the game's menus (`src/Game/Menu`): Pre-compile game code, Fix: Oil mix when skipping the tutorial, Fix: Statistics and parts kept by a new game, Fix: Menu entries react only in the middle, Fix: Monitor choice forgotten, Main menu Laika revs, and the mod menu in the options book (no switch) on the title screen, started from the shared hook `src/Game/Shared/Hooks/MenuStart.cs`; Fix: Menu entries react only in the middle, the pause menu layout, and the mod menu in the pause menu (the last two without a switch), started from `src/Game/Shared/Hooks/SceneStart.cs`.

## Pre-compile game code

Source: `src/Game/Stability/FixPreCompile.cs`, `src/Game/Stability/FixPreCompile.Info.cs` (category Stability of the tab Stability & Fix).

An option, off by default: it can make the game faster overall, but the game start takes longer.

- The game's runtime is the 64-bit Mono of Unity 4.5. It compiles a method the first time it runs (just in time), so first actions of a session (getting into the car, switching on the lights, a route, a town) wait for code to be compiled.
- The mod (`PreCompile`) compiles most of that code at the title screen instead (`MainMenuBook.Start`, once per game start): it requests the function pointer of every method and constructor of `Assembly-UnityScript`, `Assembly-UnityScript-firstpass`, `Assembly-CSharp`, `Assembly-CSharp-firstpass`, `NorasJalopyMods.Game`, `UnityEngine`, `Boo.Lang`, `UnityScript.Lang`, the pathfinding plugin's `Pathfinding.JsonFx` and `Pathfinding.Ionic.Zip.Reduced`, Easy Save (`ES2`, `MoodkieSecurity`), and the camera effects (`AmplifyColor`, `ProCore`, `SixBySeven`); Mono compiles a method when its function pointer is requested, for an engine call (`InternalCall`) its wrapper. Then the .NET base libraries `mscorlib`, `System`, and `System.Core`, for at most 3 seconds (`LibraryBudget`); the mod stops there if they take longer.
- Skipped: abstract methods, generic definitions, and the runtime's own methods (delegate `Invoke` and the like); they are compiled when used, as without the mod. Generic methods over value types (`Array.Resize<Vector3>`, `List<int>.Sort`, `ES2.Save<bool>`) and the runtime's wrappers are still compiled when first used. The other .NET libraries are left out: compiling every loaded assembly runs class constructors of System.Drawing that load native libraries, and the game crashed.
- Cost: the title screen takes up to about 5 seconds longer once per game start (about 48,000 methods: the game and the engine about 2 s, the .NET libraries about 2 s, at most 3 s), right after the language choice. With debug messages on, the mod reports the number of methods and the time in the log and as a line on the title screen (the other mod messages show only in the game scene).
- Saves, achievements, and the game's behavior are not touched.
- The crashes of the game's 64-bit runtime ("Oops! The game crashed" at a first action or while loading) do not depend on this option: Apply installs a rebuilt runtime that fixes them ([../mono-runtime.md](../mono-runtime.md)).

## Fix: Oil mix when skipping the tutorial

Source: `src/Game/Menu/FixTutorialOil.cs`, `src/Game/Menu/FixTutorialOil.Patch.cs`.

- Game behavior (game 1.0, from the code): Skip Tutorial on the title screen (`MainMenuClickers.StartNewGameSkipTutorial`) deletes the save and saves the start of a new game as the tutorial would leave it: the parts fitted at condition 3, the doors fitted, 10 litres in the tank, four water charges, a full battery. It saves the tank's oil mix as 3 (`ES2.Save(3, "fuelTankFuelMix")`), rich, one step more oil than the optimal mix 2 ([car.md](car.md#oil-behaves-more-realistically)).
- Fix: Oil mix when skipping the tutorial (`TutorialOilFix`): the 3 goes through `FixTutorialOil.OilMix`, which gives 2 with the fix, so the new game starts with the optimal mix. The other start values stay.

## Main menu Laika revs

Source: `src/Game/Menu/SfxMenuRevving.cs`, `src/Game/Menu/SfxMenuRevving.Info.cs`.

Sound > Menu, switch `MenuRevving`. Five seconds after the title screen opens, the Laika's engine starts; then every 3 to 6 seconds it revs in one of four rhythms: "brum", "brum brum", "brum brum bruuum", and "bruuuuuuuuum" (each "u" about a second). A rhythm starts only after the previous one has ended, and never twice in a row. Game behavior it relies on and its implementation, derived from the code of game 1.0.

### Game behavior it relies on

- The game has no gearbox and no idle state of its own: in driving mode each driven wheel gets a constant torque ([driving.md](driving.md#slopes-in-the-game)). The rising and falling engine note while driving is only sound: `CarControleScript.EngineSound` sets the engine `AudioSource`'s pitch from the speed, with fake gear steps (`gearRatio`).
- Starting the engine (`CarLogic.EngineTurnedOn`) plays `CarLogic.engineStartAudio` once on the engine object's `AudioSource` and, 0.94 s later, loops the installed engine's `EngineComponent.engineAudio` at its `engineAudioPitch` (divided for damage and fuel mix).
- `MainMenuBook.Start` runs when the title screen opens.

### Implementation

- `src/Game/Menu/SfxMenuRevving.cs`, started from `MenuStart.Attach` (the prefix in `MainMenuBook.Start`). A component on the `MainMenuBook` object waits 5 seconds, then finds the menu car (`CarLogic`) and its clips: the start clip and the installed engine's loop and pitch where the car has them, else the game's clips by name among the loaded ones (`Engine_Start`, `EngineStart_01`, `ignitionStart`; `Engine`, `lowIdle`, `medIdle`).
- It plays them on an `AudioSource` of its own on the car's engine object, with the 3D settings of the car's engine sound: the start clip, after 0.94 s the loop at the idle pitch and 0.8 volume. A rev raises the pitch to 1.6 times idle (1.9 for longer revs) and the volume to 1 within 0.15 s, holds for the rest of its length, and falls back within 0.35 s; the revs of a rhythm are 0.2 s apart.
- Sound only: the car's physics, controls, and engine state are not touched, so the car cannot move. The component ends with the title screen.
- With debug messages on it logs, prefixed "Menu revving:", which car and clips it uses, or that no engine sound was found; with More details also when the engine starts and each rhythm it starts, with the seconds since the title screen opened (`revving "short short" at 14.2 s`; each rev is named by its length: "short", "med", "long", or "very long", so the four rhythms are "short", "short short", "short short long", and "very long").

## Pause menu layout

Source: `src/Game/Menu/AutoPauseLayout.cs`. No switch and no `mods.ini` key: active whenever the mod assembly runs, and not counted for `AnyModActive` or `CheatsActive` (the boot sticker).

The pause menu's pages get more room: the title ("Pausiert") moves from y 260 up to 270, Akzeptieren and Zurück of the option page and Accept and Back of the key binding page from -200 down to -275, the key binding page's "reset to default" from -170 to -245 (the toggle `KEYS n/3` of Key bindings extended stays on its height). Everything stays inside the black bars of the pause screen.

Behind the pause menu a light, half-transparent white field lies between the black bars, so the menu's grey text with its dark outline stays readable over a dark or busy scene. It fades in when the game pauses and out when it goes on. It is a copy of the top eyelid (the bars are the eyelids `mainMenu.topEyeLid` and `bottomEyeLid`, flat meshes in front of the main camera that the pause menu squints to local y ±0.65), sized to the gap between the squinted lids and placed a little behind them, so the lids cover it where they meet; it uses NGUI's shader `Unlit/Transparent Colored` with a 1×1 white texture. The menu's text is drawn by the UI camera afterwards and lies on top. (An NGUI texture widget in the menu's panel was not drawn in game 1.0.)

The inspector notepad is put away while the pause menu is open (`PauseNotepad`). `DragRigidbody.Update` shows and hides it (`componentUI`) by what the player aims at, and `mainMenu.Pause` disables that script, so the game leaves an open notepad over the right side of the menu. When the game goes on, the notepad opens again if the player still aims at the same thing.

### Game behavior it relies on

Measured in game 1.0 (16:9):

- The pause menu's widgets (`mainMenu.pauseUI`, `controllerOptions`, the confirmation pages) have no `UIAnchor` or `UIStretch`, and no game code sets a position: their positions are fixed in the scene. Index 0 is the title, 1, 2, 3, 8, 10 the main list, 4 to 7, 9, 12 to 14 the option page (7 Akzeptieren, 9 Zurück).
- The UI root scales by height (about 808 units from the bottom of the screen to the top, whatever its resolution); y 0 is the screen centre. The black bars are the eyelids (`mainMenu.topEyeLid`, `bottomEyeLid`, 3D objects before the camera), which `mainMenu.Squint` moves to local y +-0.65 while paused: their inner edges are at about +-289 UI units. A 22 units high label at 270 or -275 ends at 281 or -286.
- Rows of the option page are 25 units apart; the main list runs from Optionen at -40 to Fortsetzen at -160.

### Implementation

`AutoPauseLayout.Attach()` from `SceneStart` (start of `RouteGenerator.Start`, the game scene) finds the `mainMenu` and sets the y positions above as absolute values, so another call changes nothing. Positions only change where the game never writes them; colliders move with their widgets.

## Mod menu in the pause menu

Source: `src/Game/Menu/AutoPauseModMenu.cs`, its layout and texts in `src/Game/Menu/AutoPauseModMenu.Rules.cs`, the widgets in `src/Game/Shared/Menu`. No switch and no `mods.ini` key, like the pause menu layout.

The pause menu's list has the entry "Nora's Mods" below "Optionen" (the entries below it move down one row). It opens an overview of the areas, the app's tabs in the app's order (`ModView`), each with how many of its mods are set differently from the game, and a short legend. An area opens its mods by category, one per game entity in the app's order (headers in capitals, with half a row of space above a header that does not start its column), in two columns 19 rows high; where an area does not fit, a "Page n/m" button cycles its pages. A category starts in the next column when it does not fit in the rest of one; a category longer than a column goes on under its header again. Back and Escape lead back one level: from an area to the overview, from the overview to the pause menu's list. The texts are English; Back is the game's own button with its text in the game's language.

- Rows look and act like the game's "Invertierte Sicht": the text is "Name: value" and changes on click. On/off mods show On or Off (an inverted switch, Weather, shows On while its key is not set), three-way switches cycle their positions left, middle, right and show the chosen option, a switch with a list (Time of day fixed, Motel room, Acceleration boosted) shows Off or the chosen option and has a slider like "Mausempfindlichkeit" below it, one step per option (usable while the switch is on; a switch-on takes the slider's option, at first the mod's default: 12:00, 1A, 3x).
- A click changes the mod at once through `Settings.Apply`: the app's rules (conflicts and keep-one groups refuse, requirements are switched on, a required mod stays on) and the same `mods.ini` the app writes. The line below the rows says what happened ("Not changed: <reason>" for a refusal) and when the change takes effect.
- Blocked rows are faded, as the app greys them; hovering or clicking one shows the app's reason ("Not possible because ...", "Cannot be switched off: ..."). Hovering any other row shows its description. Switching on a mod that locks others (Time trial) while some of them are on puts the question on the status line; a second click on the mod turns them off and it on, any other click leaves it off. Hard mode is set in the app only: its row is greyed and says "Change it in the app."
- Markers after the name: "(!)" in amber for a mod with a warning in the app, "(achievement)" in red (prevents or endangers), orange (may prevent), or green (helps to get it) for the trophy; after the value "(next load)" or "(new places)" for a mod whose change takes effect at the next load or for what the game generates from now on (`ModInfo.Applies`).
- The fixes are one category BUGS with a single row "S.C.R.E.W. Bugs: On/Off": a click switches every fix on or off (`ModSettings.With` switches all of them through one key). The fixes are not listed, since switching one shows nothing in the game; the app lists them.
- Not in the menu: the one-time action Port to city, the debug switches, and the "Select all" of the other categories.

### Game behavior it relies on

From the code of game 1.0 (`mainMenu`) and the measurements in [Pause menu layout](#pause-menu-layout):

- `mainMenu.isPaused` holds the pause page: 0 running, 1 main list, 2 unpausing, 3 options, 4 key bindings, 5 to 7 the confirmation pages. `mainMenu.Update` reads Escape (the input button "Pause") and acts only for these values; every reader compares with `==`. The confirmation pages switch the list off and on at once with `NGUITools.SetActive` and enable or disable the entries' colliders.
- The main list's entries fade in and out with `TweenAlpha` and switch their colliders in `Pause`, `UnPause`, `OpenOptions`, and the page changes; their positions are fixed in the scene.
- The option rows are labels with a `UIButton` whose click calls a `mainMenu` method; "Mausempfindlichkeit" is a label with a `UIScrollBar` below it, whose "<" and ">" step it by 0.1 (`MainMenuClickers.SliderUp/Down`) and whose `onChange` sets the sensitivity.

### Implementation

- `AutoPauseModMenu.Attach()` from `SceneStart` puts a `PauseModMenu` component on the `mainMenu` object. It clones the "Optionen" entry as "Nora's Mods" and moves Neustart, Nach Hause zurückkehren, Speichern & Beenden, and Fortsetzen down by 25 units. Every frame (`LateUpdate`) the clone copies the "Optionen" entry's active state, alpha, and collider, so it follows all of the game's fades and page changes without a hook.
- In Hard+ ([world.md](world.md#hard-mode)) the same component fades the entry "Nach Hause zurückkehren" (`pauseUI[10]`, `UIButton.defaultColor` and `hover` at 40 % alpha, as a blocked row of the mod menu); the click itself is refused by `BigHardMode.ReturnHome`, a prefix of `mainMenu.OpenReturnHome`.
- A click on the entry while the list shows (`isPaused` 1, fully faded in) builds the pages once, sets `isPaused` to 8, a value the game ignores, hides the title and the list like the game's confirmation pages, and shows the overview. Back and Escape are handled in `LateUpdate`, after `mainMenu.Update` has read the same Escape, so one press never closes two levels; leaving the overview restores exactly the hidden objects and sets `isPaused` to 1.
- The pages are clones of the option page's widgets: rows of "Invertierte Sicht", headers, status line, and legend of the "Mausempfindlichkeit" label, the slider of its `UIScrollBar` (one step per option, the game's `onChange` and step handlers replaced), the title of "Pausiert", Back and Page of Zurück and Akzeptieren at their places on every page. Rows sit at y 235 to -215, the status line at -245, the buttons at -275 (inside the bars, at 16:9). The columns take the UI root's width minus 60 units margin on each side and 80 units between them, at most 620 units each (540 at 16:9).
- Debug messages log the build ("mod menu built: 5 areas, ...") and every change or refusal.

## Restart story

Source: `src/Game/Menu/AutoStoryRestartMenu.cs`; what it does and the rules are in [uncle.md](uncle.md#restart-story). No switch.

- While the save holds the finished story, the pause menu's list has the entry "Restart story" below "Nora's Mods"; the entries below it move down one row more. It mirrors the "Optionen" entry as the mod menu's entry does.
- The entry opens one page: three lines on what the restart does on this difficulty. On Normal the third says that Hard and Hard+ have special bonuses, and there is nothing else. On Hard and Hard+ follow the engine parts with what is fitted (left) and the extras (right), below them the permanent upgrades in two columns (tyres and start money left; dash, roof rack, and tool rack right), the points left, and on a line of its own the number of finished stories that brings the next one. Only parts and extras the car has are listed; an empty list says "<none>". The permanent upgrades are all shown from the first restart on, of tyres, start money, and tool rack only the next level, or the owned one when there is no next. The first line names the money the run starts with and follows the picked upgrade. The page is built afresh at every opening.
- A click on a row picks or drops it, never for more than the points left. A row that cannot be picked is faded; hovering it says why (from which restart on it can be bought, owned already, stays anyway as a permanent upgrade), hovering any other describes it; a click on one that costs more than the points left says so. An extra that a picked upgrade replaces is dropped.
- Restart, at the place of the option page's Akzeptieren, restarts at once. While the points left would still buy something, the first click asks on the status line and the second goes on. Back and Escape lead back to the list and change nothing.
- `mainMenu.isPaused` is 9 while the page shows (the mod menu uses 8); the game does nothing at that value.

## Mod menu in the options book

Source: `src/Game/Menu/AutoTitleModMenu.cs`, with the layout and texts of the pause menu's mod menu (`src/Game/Menu/AutoPauseModMenu.Rules.cs`) and the widgets in `src/Game/Shared/Menu`. No switch and no `mods.ini` key, like the pause menu's.

The options book of the title screen has the entry "NORA'S MODS" below "MITWIRKENDE" on its main page. It opens the same overview of the areas and the same area pages as the [mod menu in the pause menu](#mod-menu-in-the-pause-menu), in the book's panel, fonts, and colours: two columns 22 rows high, the category headers in capitals with the same space above them, "PAGE n/m" where an area does not fit, Back (the book's own "ZURÜCK") and Escape one level back, from the overview to the options' main page. The rows act as in the pause menu (switches, three-way switches, blocked rows with the app's reason, hover descriptions, markers), with these differences:

- No game scene runs on the title screen, so every change takes effect when a game is started or continued; the status line says so after a change. The rows mark only the mods that act on what the game generates "(new places)"; "(next load)" would stand after every mod.
- A switch with a list (Time of day fixed, Motel room, Acceleration boosted) is a drop-down like the book's "Verkehrsdichte": Off and the options; a click on its switch alone switches on at the mod's default option. Its open list stays inside the book's panel. A blocked list does not open and shows its reason.
- The lines start at a common left edge (the book centres the lines of its own pages).

### Game behavior it relies on

From the code of game 1.0 (`MainMenuBook`, `MainMenuClickers`, `EscChecker`) and measurements at an aspect ratio of 16:9:

- The options are pages under the UI root's `Options` object: `optionsBackdrops` (the panel and "OPTIONEN"), `optionsMenuMain` (one object: the title "HAUPT" with the entries Gameplay, Grafik, Ton, Mitwirkende, and Verlassen as children), and a page object per sub page. `OpenOptions` switches the backdrops and the main page on; a sub page's entry switches the main page off and its page on; its Back calls `CloseOptionsX` and `OpenOptions`. The entries and Back play `MainMenuClickers.audioClip` on the book's `AudioSource`.
- Escape is read by an `EscChecker` on each page object, only while that page is active: on the main page it closes the options, on a sub page it goes back to the main page. `MainMenuBook.Update` reacts to Escape only while the book is open, not while the options show.
- The UI root of the options is 1050 units high. The panel spans x -626 to 620 and y -470 to 448 (local to `Options`), the page titles sit at y 322, the main page's entries are 42 to 44 units apart, the Back and Accept buttons sit at y -451 in the panel's lower strip.
- "Verkehrsdichte" exists once per language (`aiTrafficDensityLocalisedObj`); `MainMenuBook.Start` keeps the current language's in `aiTrafficDensityTextObj`. It is a label with an NGUI `UIPopupList`, whose `Show` builds the list as a sibling of the label, below or above it, kept on the screen only.

### Implementation

- `AutoTitleModMenu.Attach(book)` from `MenuStart` puts a `TitleModMenu` component on the book. The first time the options' main page shows (after the book's `Start` and the language choice set its texts and fonts), it clones "MITWIRKENDE" as a child of the main page one entry step below it, so the game shows and hides it with the page.
- A click on the entry builds the pages once, switches the main page off, and shows the mod's page, a sibling of the book's own pages: the title is a clone of "HAUPT" without its entries, the rows clones of the gameplay page's "Invert Mouse" (font size 24, 28 units apart from y 230), headers, legend, and status line clones of "Sichtempfindlichkeit", Page and Back clones of the gameplay page's Accept and the credits page's Back at their places. Leaving the overview switches the page off and calls the book's `OpenOptions`.
- Escape is handled in `LateUpdate`: the main page's `EscChecker` is inactive while the mod's page shows and becomes active only through Back, after every `Update` of that frame, so one press never closes two levels. A press while a drop-down is open only closes the list.
- The drop-down (`MenuPopup`) is a clone of `aiTrafficDensityTextObj` with the mod's entries (font size at most 24), its `onChange` replaced and the popup's old `textLabel` link cleared (it would overwrite the row's text with the entry); after `Show` it moves the list into the panel above the button strip (y 440 to -425).
- Debug messages log the build ("title mod menu built: ...") and every change or refusal.

## AI traffic density in Hard mode

Source: `src/Game/World/BigHardMode.cs` (`LockTraffic` and the component `HardModeTrafficLock`), started from `MenuStart`. Only while Hard+ ([Hard mode](world.md#hard-mode)) is on; in Hard the book's setting works as in the game.

- The title book's "Verkehrsdichte" (video page) is held at its maximum (`opt_video_18`): at the title screen's start the save's `aiCount` is set to 4 before the book reads it, and a component on the book sets `MainMenuBook.aiTrafficDensitySetting` back to 4 (with `UpdateAITrafficDensity` for the label) whenever it differs, in `LateUpdate`. The graphics quality presets (`ChangeQuality`) set it to 2, 1, or 0, and `SetGameplayValues` writes the book's value to `aiCount` whenever the gameplay page opens or closes, so the saved value stays 4.
- The game's own drop-down (`aiTrafficDensityTextObj`, the current language's) takes no clicks (its collider is off), an open list is closed, and its label is dimmed to 40 % alpha like the blocked rows of the mod menus. The mod menu's drop-downs are clones of it whose collider and alpha `MenuRow` sets again, so they are not affected.
- The pause menu has no traffic option. With Hard+ off nothing is added; `aiCount` stays at 4 until the player changes it.

## Fix: Statistics and parts kept by a new game

Source: `src/Game/Menu/FixNewGameSave.cs`, `src/Game/Menu/FixNewGameSave.Rules.cs`, `src/Game/Menu/FixNewGameSave.Patch.cs`.

Game behavior behind the mod Fix: Statistics and parts kept by a new game (`NewGameSaveFix`), from the code of game 1.0.

- Both ways to start a new game (`MainMenuClickers.StartNewGame` and `StartNewGameSkipTutorial`) call `EraseSaveData`, which deletes the state of the old game: the trade statistics, the day count, the parts and tyres, the extras, the dirt, the story stamps, the money, the inventory, paint, and route files.
- It leaves some of the old game's state: the statistics `footStepsCounter`, `fuelUsedStats`, `tyrePoppedStats`, `topSpeedStats`, and `repairKitsUsedStats`, the cleaning counter `cleanedTimes` (the Proud Owner achievement unlocks at 50 wipes), the original-part flags of the parts and the four tyres (`carEnginePurist`, `ignitionCoilPurist`, `fuelTankPurist`, `carburettorPurist`, `airFilterPurist`, `waterTankPurist`, `batteryPurist`, `flTyrePurist`, `frTyrePurist`, `rlTyrePurist`, `rrTyrePurist`; the Purist achievement), the licence plate (`plateStringID`, `plateStringIDDate`; both are drawn at random when missing), and `savedStolenGoods` (a theft flag of the old game's last save). The new game loads them: it continues the statistics and the cleaning count, and a fitted part takes over the flag of the old game's part.
- With the fix, `FixNewGameSave.Erase` (a postfix of `EraseSaveData`) deletes exactly those keys (`FixNewGameSaveRules.Keys`) if they exist. Not touched: the options, key bindings, language, and display settings, the traffic density, achievements, the odometer (`odometerTotalDistance`), and the flags the game keeps across games (the tutorial and story flags it deletes itself).

## Fix: Menu entries react only in the middle

Source: `src/Game/Menu/FixMenuClicks.cs`, `src/Game/Menu/FixMenuClicks.Info.cs`.

Game behavior behind the mod Fix: Menu entries react only in the middle (`MenuClickFix`), from the code of game 1.0.

- The entries of the pause menu (`mainMenu.pauseUI`) and of the options and key binding pages (`mainMenu.localisationPickup`) are NGUI `UILabel`s, each with a `BoxCollider` on the same object as its click area. The game only sets the label's text (`Language.Get`); NGUI resizes a collider to the text only when the label's `autoResizeBoxCollider` is set, and the font swap of a language does not. The areas keep the size of the scene, so a text that is longer than it (German "Nach Hause zurückkehren", "Speichern & Beenden", "AUF STANDARD ZURÜCKSETZEN") reacts only on a part.
- With the fix a component on the `mainMenu` object (`MenuClickAreas`, from `SceneStart`) checks every such label about three times a second and sets the collider to the union of the area the scene gave it and the label's printed size (`UILabel.printedSize`), which hangs on the label's pivot: both ways around a centred pivot, to the right of a left pivot, to the left of a right one; the same for the height. The area never gets smaller than the scene's, and with the switch off the scene's size is restored.

## Fix: Monitor choice forgotten

Source: `src/Game/Menu/FixMonitorChoice.cs`, `src/Game/Menu/FixMonitorChoice.Rules.cs`, `src/Game/Menu/FixMonitorChoice.Patch.cs`, `src/Game/Menu/FixMonitorChoice.Info.cs`.

One of the bundled fixes (Fix > Save, menus, and story), key `MonitorChoiceFix`. Game behavior behind it, derived from the code of game 1.0:

- The video options of the title screen's book offer monitor 1 to 3 (`MainMenuBook.ChangeMonitor`; a monitor that `Display.displays` does not have falls back to 1). Accept (`SaveVideoValues`) saves the index as `newMonitorIndex` and writes it to the engine's setting `UnitySelectMonitor`, which the engine reads when it starts.
- `MainMenuBook.SetLists`, which runs on every title screen, writes the field `newMonitorIndex` to `UnitySelectMonitor` when the save entry exists, but no code loads the entry into the field. The field is 0, so every title screen sets monitor 1 again, and the options show "1".

With the fix a prefix of `SetLists` loads the entry into the field first (`FixMonitorChoiceRules.Index`), so the game's own code sets and shows the chosen monitor. A monitor that is not connected counts as monitor 1; the save entry stays, so the choice counts again once the monitor is back.
