# Debug console

A console for testing in game, only in local test builds: `dotnet build src/App/NorasJalopyMods.csproj -c Release -p:DevConsole=true` compiles `src/Game/Dev` into the mod assembly (MSBuild property `DevConsole`, define `DEV_CONSOLE`). Release builds and packages never contain it; `tests/Core.Tests/ReleaseBuildTests.cs` fails when the Release mod assembly has it. It needs no patch site of its own: `SceneStart` and `MenuStart` start it, so the patched game DLL is the same as without it.

With the property the app is built as `NorasJalopyMods-dev.exe` (title ending in "[debug console]") and takes its mod assembly from `NorasJalopyMods.Game.dev.dll` next to it, so both apps of one build can lie in the same folder; each installs its own mod assembly as `NorasJalopyMods.Game.dll` in the game.

## Use

- In game, `^` (the key left of 1: `KeyCode.BackQuote` on a US keyboard, on a German one a dead key reported like the US `\` key) or F8 opens a line at the bottom of the screen; Enter runs the command, the same key or Escape closes it. Only key codes count, not the typed `^`: the dead key puts it in front of the next typed character. While it is open the game is paused (`Time.timeScale` 0) and mouse look and the player's clicks (`MouseLook`, `DragRigidbody`) are off, so typing does not act in the game.
- From outside: lines appended to `%APPDATA%\NorasJalopyMods\commands.txt` while the game runs are run in order, four times a second; what the file held when the game started is skipped. A test can drive the game this way without taking over mouse and keyboard.
- Start without animations: after a load or a town change the player lies asleep in bed, the eyelids (the black bars at the top and bottom) open slowly and blink, and the camera moves along a path before he gets up after about 10 seconds; in a town's motel the player is then moved out of the bed (`BedLogic.WakeUpFromLoad`, about 5 seconds after the load). For 12 seconds the console keeps the eyelids open, runs the game's own getting up (`mainMenu.EnabledLookAndWalk`) while the player is asleep, stops the tweens of camera and player, and puts the player straight beside the motel bed (`BedLogic.path[2]`). Later sleeping in a bed is left alone.
- Every command and its result go to the log (level Info, prefixed `dev:`) and to `%APPDATA%\NorasJalopyMods\dev-output.txt`; screenshots go to `%APPDATA%\NorasJalopyMods\screens`.

## Commands

| Command | Does |
|---|---|
| `help [command]` | lists every command with its short form; with a command, explains it with its options (`src/Game/Dev/DevHelp.cs`); a wrong call answers with the short form |
| `get pos player\|car` | the current position and heading of the player or the car |
| `town <1-6>`, `tp player town <1-6>` | changes the town without a load (1 Dresden, 2 Sturovo, 3 Letenye, 4 Dubrovnik, 5 Malko Tarnovo, 6 Istanbul): removes the current town, sets the route level, and runs the game's start of that town (`RouteGenerator.DresdenStart` … `IstanbulStart`), which wakes the player in its motel and parks the car in front |
| `state` | scene, time scale; player position and on foot, seated, or driving; car position, speed, engine; route level and direction, chosen route, weather, town; time of day |
| `screenshot [name]` | saves a screenshot at the end of the frame (`shot-<time>.png` without a name) |
| `log <text>` | writes a marker line |
| `tp player <x> <y> <z>`, `tp player car` | moves the player (on foot only) to a position or next to the car, on the side where the player is, clear of the car's colliders |
| `tp car <x> <y> <z>`, `tp car player` | moves the car to a position or in front of the player, past the car's own size so that it does not land on him |
| `tp player\|car gate` | 8 m on the town side of the town's gate (`Hub_CitySpawn.gateObj`), the exit towards home, which the game opens only for a route home |
| `tp player\|car border` | the car at the border post onwards (`BorderLogic`, not `BorderLogicReturn` in the lane home), facing away from the town, in the lane of the post's trigger (at least 2.3 m beside the guard's window, closer the car hit the booth and turned over) with the driver's seat level with the window (`BorderLogic.windowRelay`); the post's trigger is a few metres past the window, so once the car has settled the game's own `OnTriggerEnter` is called if the car does not reach into it (the guard asks for the papers); Istanbul has no border post |
| `tp player\|car segment <n>` | to the start of road segment n of the leg (as `segments` lists them) |
| `borders` | lists the border posts of the scene with their window, gate, trigger, and whether they were crossed |
| `segments` | lists the spawned road segments (`SpawnContinue`) in spawn order (later objects have lower instance ids) with their positions |
| `route [1\|2\|3]` | chooses a route of the travel book as the gate route does (`BorderAuto.ChooseRoute`), the first available without a number |
| `route create <d> <s> <sf> <w> <r>` | makes route 1 of the map with these values and chooses it (`src/Game/Dev/DevRoute.cs`): direction 0 onwards / 1 back (no way onwards from Istanbul, none back from Berlin), 3 to 6 segments (the game's `Gather…Route1` fills at most six), stop 0 none / 1 scrapyard / 2 fuel station, weather 0 sun / 1 light rain / 2 heavy rain / 3 fog, road 0 good / 1 bad / 2 poor. The game's route chain runs as usual, then the weather and road thresholds are set so that `GetRoute1` can only roll the wanted values, the stop-off is set (`route1StopOffPoint`, `route1StopOff` by kind, see `StopOffs`), and route 1's segments are gathered again. Only while the player is in the town (inside its renderers' horizontal bounds). A route already chosen is closed first: its segments and destination town are destroyed, the map unlocked, and the start point (`RouteGenerator.firstSegmentTarget`, which the destination town had moved to its own exit) set back to this town's exit. World info derives the stop-off from the length (as the game does), so it shows none on a 3-segment route with a stop and one on a longer route without |
| `time <hour>` | sets the clock (`DNC_DayNight`, as Fixed time of day); the light follows only with the game's own transitions |
| `money <amount>` | sets the wallet (`Wallet.totalWealth`) |
| `sit` | clicks the driver's seat (`CarLogic.playerSeat`), as the player does |
| `view first\|third` | switches the view of the Third-person view mod (needs the mod and the player in the car) |
| `drive` | clicks the steering wheel (driving mode), refused for the reasons of `SteeringWheel.Blocked` |
| `getup` | the game's getting up from the bed (`mainMenu.EnabledLookAndWalk`); after a load the player gets up by himself after about 10 seconds |

Positions are world coordinates as `state` prints them. Teleports put player and car on the ground below the target (the first collider below a point 2 m above the target that is neither the moved object nor the other one of player and car; starting higher met roofs, such as the border post's) and the car upright with its heading. The car and its wheels have rigidbodies of their own; a car teleport holds all of them kinematic for five physics steps, moves them together, and releases them without speed (moving only the main rigidbody let the others throw the car around). A car teleport reports the ground it found; with no ground below the target the car stays where it is. Teleporting can put the player or car into a building or below the ground; use a copy of the save.
