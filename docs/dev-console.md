# Debug console

A console for testing in game, only in local test builds: `scripts/package.sh -p:DevConsole=true` compiles `src/Game/Dev` into the mod assembly (MSBuild property `DevConsole`, define `DEV_CONSOLE`). Release builds and packages never contain it; `tests/Core.Tests/ReleaseBuildTests.cs` fails when the Release mod assembly has it. It needs no patch site of its own: `SceneStart` and `MenuStart` start it, so the patched game DLL is the same as without it.

## Use

- In game, `^` (`KeyCode.BackQuote` on a German keyboard) opens a line at the bottom of the screen; Enter runs the command, `^` or Escape closes it. While it is open the game is paused (`Time.timeScale` 0) and mouse look and the player's clicks (`MouseLook`, `DragRigidbody`) are off, so typing does not act in the game.
- From outside: lines appended to `%APPDATA%\NorasJalopyMods\commands.txt` while the game runs are run in order, four times a second; what the file held when the game started is skipped. A test can drive the game this way without taking over mouse and keyboard.
- Every command and its result go to the log (level Info, prefixed `dev:`) and to `%APPDATA%\NorasJalopyMods\dev-output.txt`; screenshots go to `%APPDATA%\NorasJalopyMods\screens`.

## Commands

| Command | Does |
|---|---|
| `help` | lists the commands |
| `state` | scene, time scale; player position and on foot, seated, or driving; car position, speed, engine; route level and direction, chosen route, weather, town; time of day |
| `screenshot [name]` | saves a screenshot at the end of the frame (`shot-<time>.png` without a name) |
| `log <text>` | writes a marker line |
| `tp player <x> <y> <z>`, `tp player car` | moves the player (on foot only) to a position or beside the car |
| `tp car <x> <y> <z>`, `tp car player` | moves the car (rigidbody stopped) to a position or 5 m in front of the player |

Positions are world coordinates as `state` prints them. Teleporting can put the player or car into a building or below the ground; use a copy of the save.
