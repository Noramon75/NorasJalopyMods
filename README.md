# Noras Jalopy Mods

A mod collection for [Jalopy](https://store.steampowered.com/app/446020/Jalopy/) (Steam App 446020), game version 1.0 (Steam beta branch `original_jalopy`). The mods change the game's `Jalopy_Data/Managed/Assembly-UnityScript.dll`; there is no mod loader.

## The app

`NorasJalopyMods.exe` (version 2.0.0-prev, a preview of 2.0) installs the mods into the game and switches them on and off. It patches the game DLL once and puts the mod assembly `NorasJalopyMods.Game.dll` next to it; which mods act is read at game start from `%APPDATA%\NorasJalopyMods\mods.ini`. How it works: [docs/architecture.md](docs/architecture.md).

Requirements: Windows 10 or 11 with .NET Framework 4.8; Jalopy 1.0 (Steam beta branch `original_jalopy`).

Use: unpack the package, start `NorasJalopyMods.exe`, choose the Jalopy folder, select mods, Apply, Start game. Reset switches all mods off and leaves the game prepared for them. Restore original on the tab Game (or Apply with no mod selected) puts the original game file back byte for byte; the original is backed up in `%APPDATA%\NorasJalopyMods\backups`. The package's `README.txt` has the details for players.

| Tab | Mod | What it does |
|---|---|---|
| Quality of Life | [Price info](docs/price-info.md) | the inspector notepad rates the price of trade goods, e.g. `7.3 >>>` |
| Quality of Life | [Buy and sell value](docs/price-info.md) | the notepad of a trade good shows buy and sell value, also in a shop |
| Quality of Life | [Door icons](docs/door-icons.md) | the game's exit sign floats above every door that can be opened |
| Quality of Life | [Extra buttons](docs/extra-buttons.md) | fixed keys for dashboard controls in the driver's seat and a run key; the ignition needs the key |
| Quality of Life | [Repaired parts gain value](docs/repair-kits.md) | a repaired part's sell value follows its new condition |
| Quality of Life | [Silent alarm clock](docs/home-and-car.md) | the alarm clock at home does not ring |
| Quality of Life | [Remove the back seat bundle](docs/home-and-car.md) | hides the covered bundle on the back seat |
| Quality of Life | [Wing mirror](docs/home-and-car.md) | after loading, the wing mirror is in its second position |
| Quality of Life | [Battery keeps its charge while the engine runs](docs/home-and-car.md) | no drain while the engine runs |
| Quality of Life | [Third-person view](docs/third-person.md) ⚠ | in the car, V switches to a view from behind the car |
| Quality of Life | [Always room 1A](docs/motel-and-loot.md) | the motel always gives room 1A |
| Quality of Life | [Less slope braking](docs/driving.md) ⚠ | uphill the car loses much less speed; flat top speed unchanged |
| Quality of Life | [Minimum uphill speed](docs/driving.md) ⚠ | below 30 km/h the car climbs as if the road were flat |
| Quality of Life | [Odometer counts map km](docs/driving.md) | a route adds about its map distance to the odometer |
| Quality of Life | [Odometer fix](docs/driving.md) | fixes the odometer at high total distances |
| Quality of Life | [Every Laika shop sells all extras](docs/laika-shop.md) | all 7 extras in the Laika catalogue instead of 3 |
| Quality of Life | [More paints and decals](docs/laika-shop.md) | 7 paints and decals in the Laika catalogue instead of 4 (the page's maximum) |
| Quality of Life | [Can't buy extras twice](docs/laika-shop.md) | installed extras and the fitted replacement door are not offered again |
| Quality of Life | [Hand over the passport automatically](docs/border-and-money.md) | the passport goes to the border guard without holding it and clicking |
| Quality of Life | [Pay border fines automatically](docs/border-and-money.md) | the fine is paid when the wallet holds enough, otherwise as in the game |
| Quality of Life | [Choose a route automatically](docs/border-and-money.md) | without a selected route the border picks the first one |
| Cheats | [No Wear](docs/no-wear.md): engine parts, tyres | the parts keep their condition; crashes do not crack the windows |
| Cheats | [No Drain](docs/no-wear.md): fuel and oil, water, battery | fuel, oil mix, water, and battery charge are not used up |
| Cheats | [Open all doors](docs/open-doors.md) ⚠ | every lockable door opens without key |
| Cheats | [No border search](docs/no-border-search.md) | the border guard never searches the car |
| Cheats | [No border fines](docs/border-and-money.md) | no driving fines and no fines for found goods |
| Cheats | [No illegal goods](docs/border-and-money.md) | no trade good is banned at the border |
| Cheats | [Ignore stolen goods](docs/border-and-money.md) | the border search ignores stolen goods |
| Cheats | [Infinite money](docs/border-and-money.md) | the wallet always holds 10000 |
| Cheats | [Weather](docs/weather.md): sun, light rain, heavy rain, fog | which weathers can occur (all on: the game's weather) |
| Cheats | [Car never dirty](docs/dirt-and-cleaning.md) | no dirt from roads, grass, and puddles |
| Cheats | [Sponge never runs out](docs/dirt-and-cleaning.md), [Super cleaner](docs/dirt-and-cleaning.md) | the sponge stays clean; one wipe cleans a part |
| Cheats | [Repair kit unlimited](docs/repair-kits.md), [Tyre repair kit unlimited](docs/repair-kits.md) | the kits are never used up |
| Cheats | [Super repair kit](docs/repair-kits.md) | the repair kit and the tool rack's spanner repair a part completely |
| Cheats | [Tyre repair kit always repairs](docs/repair-kits.md) | +1 condition on any tyre that is not new, also loose; no early blow-out |
| Cheats | [Scrapyard parts](docs/motel-and-loot.md): game, half, all | how many shelf slots of the scrapyard hold a part |
| Cheats | [Scrapyard gate always works](docs/motel-and-loot.md) | no part of the scrapyard gate is broken or missing |
| Cheats | [Wrecks with all engine parts](docs/motel-and-loot.md) | wrecks have every engine part and four tyres |
| Cheats | [Motel guests give money](docs/motel-and-loot.md): at random, always, never | whether knocking on motel doors gives money |
| Graphics | [Longer view distance](docs/graphics.md) ⚠ | twice the view distance, half the fog |
| Graphics | [No dust clouds](docs/graphics.md) | no dust clouds on dirt roads, no smoke on grass |

The Economy tab has no mods in this version. "Debug messages & logs" shows a line on the screen and in `output_log.txt` whenever a mod acts, and writes everything the game logs to a new file per game start in `%APPDATA%\NorasJalopyMods\logs` (the icon button next to the switch deletes these files).

[Trade good prices](docs/trade-prices.md): price ranges of the six trade goods per country and economy state, derived from the game code.

Version 1.2.1, a PowerShell console patcher, is in the Git history up to commit `5a1e2d9`; its changes are listed in [CHANGELOG.md](CHANGELOG.md).

## Development

- .NET SDK 10 (`global.json`); the app targets .NET Framework 4.8, the mod assembly .NET 3.5, both through reference assembly packages, so the build also runs on Linux and WSL.
- The game files are not in the repository. The mod assembly and the tests that patch need a copy of the game's `Jalopy_Data/Managed` folder with the original DLLs; its location is the MSBuild property `GameManaged`, default `.local/data/Managed` (`-p:GameManaged=<path>` to change it).
- Gate: `scripts/gate.sh` builds the solution in Release and runs the tests; on WSL with Windows PowerShell it also runs `tests/Windows/Test-Windows.ps1` (patch, binding, and windows on .NET Framework 4.8). Tests that need the game copy are skipped without it.
- Package: `scripts/package.sh` builds `dist/NorasJalopyMods-<version>.zip` with the app, `NorasJalopyMods.Core.dll`, `NorasJalopyMods.Game.dll`, `Mono.Cecil.dll`, and the texts in `src/App/package`.
- The version is `VersionPrefix`/`VersionSuffix` in `Directory.Build.props`; the window title shows it (`v2.0-prev`).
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
