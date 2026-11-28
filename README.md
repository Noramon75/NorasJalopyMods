# Noras Jalopy Mods

A mod collection for [Jalopy](https://store.steampowered.com/app/446020/Jalopy/) (Steam App 446020), game version 1.0 (Steam beta branch `original_jalopy`): quality-of-life changes, cheats, and graphics and sound tweaks, switched on and off in a small Windows app. The mods change the game's `Jalopy_Data/Managed/Assembly-UnityScript.dll`; there is no mod loader.

An unofficial fan project, not connected to the makers of Jalopy. The game and its files are not part of this repository.

**Use at your own risk.** The mods change the game's code; back up your saves (`%USERPROFILE%\AppData\LocalLow\MinskWorks\Jalopy`) before you use them. The software comes without any warranty (see [LICENSE](LICENSE)).

## The app

`NorasJalopyMods.exe` (version 2.0.0-prev, a preview of 2.0) installs the mods into the game and switches them on and off. It patches the game DLL once and puts the mod assembly `NorasJalopyMods.Game.dll` next to it; which mods act is read at game start from `%APPDATA%\NorasJalopyMods\mods.ini`. Before it changes anything, the app checks that the game file is the original of version 1.0 and keeps a backup of it. How it works: [docs/architecture.md](docs/architecture.md).

Requirements: Windows 10 or 11 with .NET Framework 4.8; Jalopy 1.0 (in Steam: Properties, Betas, `original_jalopy`).

Use:

1. Unpack the package (a release package or your own build, see [Building from source](#building-from-source)) and start `NorasJalopyMods.exe`.
2. Choose the Jalopy folder, select mods in the tabs, click Apply, then Start game. Changes take effect at the next game start.
3. Reset switches all mods off and leaves the game prepared for them. Restore original on the tab Game (or Apply with no mod selected) puts the original game file back byte for byte; the backup is in `%APPDATA%\NorasJalopyMods\backups`.

Mods with a warning sign (⚠) can cause bugs; save before trying them. Saves stay loadable without the mods. The package's `README.txt` has the details for players.

## Mods

| Tab | Mod | What it does |
|---|---|---|
| Quality of Life | [Price ratings](docs/price-info.md) | a price rating and the average price for trade goods in the inspector notepad, e.g. `Buy: 7.3 ⋙ Ø13.8` |
| Quality of Life | [Buy and sell value](docs/price-info.md) | the notepad of a trade good shows buy and sell value, also in a shop |
| Quality of Life | [Door icons](docs/door-icons.md) | an exit sign marks every door that can be opened |
| Quality of Life | [Info text](docs/information.md) | region and economy level at the top left, above the debug messages |
| Quality of Life | [Extra key bindings](docs/extra-buttons.md) | fixed keys for the controls in the driver's seat and a run key; the ignition needs the key |
| Quality of Life | [Wing mirror position](docs/home-and-car.md) | after loading, the wing mirror is in its second position |
| Quality of Life | [No battery drain while the engine runs](docs/home-and-car.md) | no drain while the engine runs |
| Quality of Life | [Close boot and bonnet when driving off](docs/home-and-car.md) | releasing the handbrake closes an open boot and bonnet |
| Quality of Life | [Close doors when driving off](docs/home-and-car.md) | releasing the handbrake closes the driver's and passenger's door |
| Quality of Life | [Insert the key when getting in](docs/home-and-car.md) | sitting down in the driver's seat puts the key into the ignition, without starting the engine |
| Quality of Life | [Paint the whole car](docs/home-and-car.md) | spraying a body part paints the whole outside, an interior part the whole interior |
| Quality of Life | [Repaired parts gain value](docs/repair-kits.md) | a repaired part's sell value follows its new condition |
| Quality of Life | [Less slope braking](docs/driving.md) ⚠ | uphill up to half again as much power; flat top speed unchanged |
| Quality of Life | [Minimum uphill speed](docs/driving.md) ⚠ | below 30 km/h up to twice the power uphill |
| Quality of Life | [Map distance on odometer](docs/driving.md) | a route adds about its map distance to the odometer |
| Quality of Life | [Odometer fix](docs/driving.md) | fixes the odometer at high total distances |
| Quality of Life | [All extras in every Laika shop](docs/laika-shop.md) | all 7 extras in the Laika catalogue instead of 3 |
| Quality of Life | [More paints and decals](docs/laika-shop.md) | 2 paints, 2 pearl paints, and 3 decals in the Laika catalogue instead of 4 offers (the page's maximum) |
| Quality of Life | [Can't buy extras twice](docs/laika-shop.md) | installed extras and the fitted replacement door are not offered again |
| Quality of Life | [Four tyres per kind](docs/shops.md) | every market and petrol station offers 4 road, 4 wet, and 4 off-road tyres of one hardness |
| Quality of Life | [Always room 1A](docs/motel-and-loot.md) | the motel always gives room 1A |
| Quality of Life | [Automatic passport handover](docs/border-and-money.md) | the passport goes to the border guard without holding it and clicking |
| Quality of Life | [Automatic fine payment](docs/border-and-money.md) | the fine is paid when the wallet holds enough, otherwise as in the game |
| Quality of Life | [Automatic route selection](docs/border-and-money.md) | without a selected route the border, the home gate, and the town gates pick the first one |
| Quality of Life | [Route info](docs/border-and-money.md) | a white text for 6 seconds names the automatically chosen route: length, stop, weather, road |
| Quality of Life | [Pre-compile game code](docs/stability.md) | compiles the game's code at the title screen, against crashes of the game's runtime |
| Cheats | [Infinite money](docs/border-and-money.md) | the wallet always holds 10000 |
| Cheats | [Shops buy every good](docs/shops.md) | shops pay the game's lowest sell value for goods they refuse (broken parts, empty bottles) |
| Cheats | [Motel guests give money](docs/motel-and-loot.md): at random, always, never | whether knocking on motel doors gives money |
| Cheats | [No engine wear or window cracks, No tyre wear](docs/no-wear.md) | the parts keep their condition; crashes do not crack the windows |
| Cheats | [Unlimited fuel and oil, water, battery charge](docs/no-wear.md) | fuel, oil mix, water, and battery charge are not used up |
| Cheats | [Unlimited repair kit](docs/repair-kits.md), [Unlimited tyre repair kit](docs/repair-kits.md) | the kits are never used up |
| Cheats | [Super repair kit](docs/repair-kits.md) | the repair kit, the tool rack's spanner, and the tyre repair kit repair completely |
| Cheats | [Tyre repair kit always repairs](docs/repair-kits.md) | +1 condition on any tyre that is not new, also loose; no early blow-out |
| Cheats | [Unlimited sponge](docs/dirt-and-cleaning.md), [Super cleaner](docs/dirt-and-cleaning.md) | the sponge stays clean; one wipe cleans a part |
| Cheats | [Car never dirty](docs/dirt-and-cleaning.md) | no dirt from roads, grass, and puddles |
| Cheats | [Scrapyard parts](docs/motel-and-loot.md): game, half, all | how many shelf slots of the scrapyard hold a part |
| Cheats | [Fully stocked wrecks](docs/motel-and-loot.md) | wrecks have every engine part and four tyres |
| Cheats | [Open all doors](docs/open-doors.md) ⚠ | every lockable door opens without key |
| Cheats | [Scrapyard gate always works](docs/motel-and-loot.md) | no part of the scrapyard gate is broken or missing |
| Cheats | [No border search](docs/no-border-search.md) | the border guard never searches the car |
| Cheats | [No border fines](docs/border-and-money.md) | no driving fines and no fines for found goods |
| Cheats | [No illegal goods](docs/border-and-money.md) | no trade good is banned at the border |
| Cheats | [Ignore stolen goods](docs/border-and-money.md) | the border search ignores stolen goods |
| Cheats | [High acceleration](docs/driving.md) ⚠ | three times the drive torque; top speed unchanged |
| Cheats | [Weather](docs/weather.md): sun, light rain, heavy rain, fog | which weathers can occur (all on: the game's weather) |
| Graphics & Sound | [Third-person view](docs/third-person.md) ⚠ | in the car, V switches to a view from behind the car |
| Graphics & Sound | [Longer view distance](docs/graphics.md) ⚠ | twice the view distance, half the fog |
| Graphics & Sound | [No dust clouds](docs/graphics.md) | no dust clouds on dirt roads, no smoke on grass |
| Graphics & Sound | [Hide back seat bundle](docs/home-and-car.md) | hides the covered bundle on the back seat |
| Graphics & Sound | [Silent alarm clock](docs/home-and-car.md) | the alarm clock at home does not ring |

"Debug messages & logs" shows a line on the screen and in `output_log.txt` whenever a mod acts, and writes everything the game logs to a new file per game start in `%APPDATA%\NorasJalopyMods\logs` (the icon button next to the switch deletes these files).

Known limitations:

- Extra key bindings: running up the stairs at the beach does not work (running down does).

[Trade good prices](docs/trade-prices.md): price ranges of the six trade goods per country and economy state, derived from the game code.

Version 1.2.1, a PowerShell console patcher, is the state of the branch `main` before 2.0 (commit `5a1e2d9`); its changes are listed in [CHANGELOG.md](CHANGELOG.md).

## Building from source

The game files are not in the repository, so the build needs a copy of the game's `Jalopy_Data/Managed` folder with the **original** DLLs (take it before installing the mods, or after Restore original). The mod assembly is compiled against it, and the tests patch copies of it.

Requirements:

- .NET SDK 10 (pinned in `global.json`). The app targets .NET Framework 4.8 and the mod assembly .NET 3.5, both through reference assembly packages, so the build also runs on Linux and WSL.
- The game copy in `.local/data/Managed` (the default of the MSBuild property `GameManaged`), or anywhere else with `-p:GameManaged=<path>`.
- For the scripts: bash (Linux, WSL, or Git Bash).

Build the app (output in `src/App/bin/Release/net48`):

```bash
dotnet build NorasJalopyMods.slnx -c Release -p:GameManaged="<path to the copy of Jalopy_Data/Managed>"
```

Gate (build in Release and all tests; run it before every commit that changes code):

```bash
scripts/gate.sh
```

On WSL with Windows PowerShell the gate also runs `tests/Windows/Test-Windows.ps1` (patch, binding, and windows on .NET Framework 4.8). Tests that need the game copy are skipped without it.

Package (`dist/NorasJalopyMods-<version>.zip` with the app, `NorasJalopyMods.Core.dll`, `NorasJalopyMods.Game.dll`, `Mono.Cecil.dll`, and the texts in `src/App/package`):

```bash
scripts/package.sh
```

- Both scripts pass their arguments to `dotnet`, for example `scripts/gate.sh -p:GameManaged=<path>`.
- The version is `VersionPrefix`/`VersionSuffix` in `Directory.Build.props`; the window title shows it (`v2.0-prev`). A package build adds its build number (`v2.0-prev (Build: 68)`), counted up by every run of `scripts/package.sh` in the untracked file `.local/data/build-number`.
- The patched game DLL must have a known hash (`src/Core/PatchInfo.cs`); when the hooks change, the tests print the new hash.
- The app icon is made from the game's Steam artwork and is not in the repository; the build embeds the file in the MSBuild property `AppIcon` (default `.local/data/app.ico`) when it exists, otherwise the app has the default icon.

| Folder | Content |
|---|---|
| `src/App` | the Windows app |
| `src/Core` | app logic and patcher |
| `src/Game` | the mod assembly loaded by the game |
| `src/Shared` | sources compiled into Core and Game |
| `tests/Core.Tests` | xUnit tests (.NET 10) |
| `tests/Windows` | checks on .NET Framework 4.8 |
| `scripts` | gate and package |

## License

[MIT](LICENSE). Jalopy and its files belong to their rights holders and are not part of this repository; the license covers only this repository's own content.
