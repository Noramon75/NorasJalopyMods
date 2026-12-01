# Menu

Mods of the game's menus (`src/Game/Menu`): Pre-compile game code and Revving in the main menu on the title screen, both started from the shared hook `src/Game/Shared/Hooks/MenuStart.cs`; the pause menu layout, without a switch, started from `src/Game/Shared/Hooks/SceneStart.cs`.

## Pre-compile game code

Source: `src/Game/Menu/FixPreCompile.cs`, `src/Game/Menu/FixPreCompile.Info.cs`.

Behavior behind the mod Pre-compile game code, from crash dumps of game 1.0 (Windows, 64-bit player, Unity 4.5.3).

### The crash

- The game's runtime is the 64-bit Mono of Unity 4.5. It compiles a method the first time it runs (just in time) and calls other compiled methods with a 32-bit displacement, which reaches at most 2 GiB.
- Late in a session, new code can be placed more than 2 GiB away from code compiled early. In two dumps the calling code was at about 0x8A000000-0x8B000000 and the target at about 0x06000000-0x07000000, 2.06 GiB apart; the call landed exactly 4 GiB too high (`0x1_0xxx0000`), and the game stopped with "Oops! The game crashed" (access violation, the error log shows the address cut to 32 bits).
- It happened at first actions of a session: switching on the lights, buying home storage, getting into the car. It is not caused by a single mod and not reproducible on demand; it depends on where the code memory happens to lie, so more memory use makes it more likely.

### Measurements

A temporary diagnostics probe (removed again for the release) compiled one unused method every 15 seconds in the game scene and logged where its code lands and how far that is from code compiled at the title screen (automated runs, save continued at home, 2560 x 1440):

- One harmless mod or all mods on: new code lands about 1740 MiB from the early code, at the moment the game scene starts even about 1950 MiB. The limit is 2048 MiB, so the game itself runs close to it; the mods hardly change the distance.
- Compiling everything while the game scene loads put the code past the limit and crashed every time.
- Compiling at the title screen: 15,244 methods in 1.4 s, then no crash while loading and in the game (90 s each). Code compiled late still lands near 1976 MiB, but almost nothing is compiled late any more.
- Compiling every loaded assembly crashed: class constructors of System.Drawing load native libraries.

### The mod

- Pre-compile game code (`PreCompile`, off by default): at the title screen (`MainMenuBook.Start`, once per game start) it requests the function pointer of every method and constructor of `Assembly-UnityScript`, `Assembly-UnityScript-firstpass`, `Assembly-CSharp`, `Assembly-CSharp-firstpass`, `NorasJalopyMods.Game`, `UnityEngine`, `Boo.Lang`, and `UnityScript.Lang`; Mono compiles a method when its function pointer is requested. The memory is still nearly empty at the title screen, so all of this code lands close together, and later first actions compile almost nothing new.
- Skipped: abstract methods, generic definitions, and engine calls (`InternalCall`); they are compiled when used, as without the mod. The .NET base libraries are left out.
- Cost: the title screen takes about 1.5 seconds longer once per game start, right after the language choice. With debug messages on, the mod reports the number of methods and the time in the log and as a line on the title screen (the other mod messages show only in the game scene). Checked in game: about two hours of play without a crash.
- Saves, achievements, and the game's behavior are not touched.
- It lowers the risk; it cannot remove it, because methods compiled late still land near the limit.
- The mod stays off by default. When Start game launches the game with at least one mod on and this one off, the app shows a short hint: the game may crash, for example when getting into the car, and then this mod helps.

## Revving in the main menu

Source: `src/Game/Menu/GfxMenuRevving.cs`, `src/Game/Menu/GfxMenuRevving.Info.cs`.

Graphics & Sound > Sounds, switch `MenuRevving`. Five seconds after the title screen opens, the Laika's engine starts; then every 3 to 6 seconds it revs in one of four rhythms: "brum", "brum brum", "brum brum bruuum", and "bruuuuuuuuum" (each "u" about a second). A rhythm starts only after the previous one has ended, and never twice in a row. Game behavior it relies on and its implementation, derived from the code of game 1.0.

### Game behavior it relies on

- The game has no gearbox and no idle state of its own: in driving mode each driven wheel gets a constant torque ([driving.md](driving.md#slopes-in-the-game)). The rising and falling engine note while driving is only sound: `CarControleScript.EngineSound` sets the engine `AudioSource`'s pitch from the speed, with fake gear steps (`gearRatio`).
- Starting the engine (`CarLogic.EngineTurnedOn`) plays `CarLogic.engineStartAudio` once on the engine object's `AudioSource` and, 0.94 s later, loops the installed engine's `EngineComponent.engineAudio` at its `engineAudioPitch` (divided for damage and fuel mix).
- `MainMenuBook.Start` runs when the title screen opens.

### Implementation

- `src/Game/Menu/GfxMenuRevving.cs`, started from `MenuStart.Attach` (the prefix in `MainMenuBook.Start`). A component on the `MainMenuBook` object waits 5 seconds, then finds the menu car (`CarLogic`) and its clips: the start clip and the installed engine's loop and pitch where the car has them, else the game's clips by name among the loaded ones (`Engine_Start`, `EngineStart_01`, `ignitionStart`; `Engine`, `lowIdle`, `medIdle`).
- It plays them on an `AudioSource` of its own on the car's engine object, with the 3D settings of the car's engine sound: the start clip, after 0.94 s the loop at the idle pitch and 0.8 volume. A rev raises the pitch to 1.6 times idle (1.9 for longer revs) and the volume to 1 within 0.15 s, holds for the rest of its length, and falls back within 0.35 s; the revs of a rhythm are 0.2 s apart.
- Sound only: the car's physics, controls, and engine state are not touched, so the car cannot move. The component ends with the title screen.
- With debug messages on it logs, prefixed "Menu revving:", which car and clips it uses, or that no engine sound was found.

## Pause menu layout

Source: `src/Game/Menu/AutoPauseLayout.cs`. No switch and no `mods.ini` key: active whenever the mod assembly runs, and not counted for `AnyModActive` or `CheatsActive` (the Mini Laika's sticker).

The pause menu's pages get more room: the title ("Pausiert") moves from y 260 up to 270, Akzeptieren and Zurück of the option page and Accept and Back of the key binding page from -200 down to -275, the key binding page's "reset to default" from -170 to -245 (the toggle `KEYS n/3` of Extra key bindings stays on its height). Everything stays inside the black bars of the pause screen.

### Game behavior it relies on

Measured in game 1.0 (German, 2133 x 1200 pixels, 16:9) with the debug console's `uidump`:

- The pause menu's widgets (`mainMenu.pauseUI`, `controllerOptions`, the confirmation pages) have no `UIAnchor` or `UIStretch`, and no game code sets a position: their positions are fixed in the scene. Index 0 is the title, 1, 2, 3, 8, 10 the main list, 4 to 7, 9, 12 to 14 the option page (7 Akzeptieren, 9 Zurück).
- The UI root scales by height; at this size one UI unit is 1.485 pixels and y 0 is the screen centre. The black bars are the eyelids (`mainMenu.topEyeLid`, `bottomEyeLid`, 3D objects before the camera), which `mainMenu.Squint` moves to local y +-0.65 while paused: their inner edges are at about +-289 UI units. A 22 units high label at 270 or -275 ends at 281 or -286.
- Rows of the option page are 25 units apart; the main list runs from Optionen at -40 to Fortsetzen at -160.

### Implementation

`AutoPauseLayout.Attach()` from `SceneStart` (start of `RouteGenerator.Start`, the game scene) finds the `mainMenu` and sets the y positions above as absolute values, so another call changes nothing. Positions only change where the game never writes them; colliders move with their widgets.

