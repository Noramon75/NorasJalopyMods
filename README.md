# Jalopy Mod

A patcher for [Jalopy](https://store.steampowered.com/app/446020/Jalopy/) (Steam App 446020), game version 1.0. A console menu switches mods in `Jalopy_Data/Managed/Assembly-UnityScript.dll`, grouped in two layers; there is no mod loader.

| Layer | Mod | What it does |
|---|---|---|
| Quality of Life | [Price info](docs/price-info.md) | the inspector notepad rates the buy and sell value of trade goods from `(---)` to `(+++)`, green for a good price and red for a bad one |
| Quality of Life | [Door icons](docs/door-icons.md) | the game's exit sign floats above every door that can be opened |
| Quality of Life | [Basket collects](docs/basket-collect.md) | with a basket in hand, picked-up items go straight into it |
| Quality of Life | [Extra buttons](docs/extra-buttons.md) | keys for handbrake, hazard lights, horn, ignition, wipers, lights, and radio in the driver's seat; Left Shift to run; the keys can be changed on the game's key binding page |
| Cheats | [No Wear](docs/no-wear.md) | fuel, water, fuel-oil mix, battery charge, and part condition stop decreasing |
| Cheats | [Open all doors](docs/open-doors.md) | every lockable door opens without key |
| Cheats | [No border search](docs/no-border-search.md) | the border guard never searches the car and always says "all OK" |

## Status

Work in progress. Version 1.2.1 is the state after the first in-game test (2026-11-26); some mods do not work yet:

- Price info: the colors are not shown (the notepad label ignores the color markup); the rating itself shows.
- Extra buttons: the ignition key does not start the engine (the mouse does) and works without the key in the ignition; running does not work on the stairs at the beach; on the key binding page the "MORE KEYS" page shows, but keys cannot be changed yet, its headers do not match, and the button text is larger than the game's.
- Basket collects: does not work (the item ends up in hand 2).
- Open all doors: the black doors at the Laika dealer and in the petrol station still do not open.
- No border search: not verifiable in game so far.

The patcher reads the status from the DLL's code, keeps the original DLL, and rebuilds the DLL from it with exactly the selected mods. Every build has a known SHA-256; with all mods off the original is restored byte for byte. How it works: [docs/patcher.md](docs/patcher.md).

## Requirements

- Windows with Windows PowerShell 5.1
- Jalopy 1.0
- `JalopyMod.Hooks.dll` in `src/main/lib/`, built from `src/hooks/` (see Development)
- `Mono.Cecil.dll` 0.11.6 in `src/main/lib/`: `lib/net40/Mono.Cecil.dll` from the NuGet package [Mono.Cecil](https://www.nuget.org/packages/Mono.Cecil/0.11.6) (MIT license). It is not part of the repository.

## Usage

The files in `src/main/` are what a user gets: `JalopyMod.bat`, `JalopyMod.ps1`, `lib/`, and the user readme `README.txt`.

1. Quit Jalopy and back up the save game.
2. Run `JalopyMod.bat`. It finds Jalopy in the Steam libraries, otherwise it asks once for `Assembly-UnityScript.dll` and remembers it in `%APPDATA%\JalopyMod\settings.json`.
3. Choose a layer (1 Quality of Life, 2 Cheats), then the number of a mod to switch it; 0 goes back or exits.

## Development

Larger mods are written in C# 3 in `src/hooks/` and compiled to `src/main/lib/JalopyMod.Hooks.dll` with the .NET Framework 3.5 compiler (Windows feature ".NET Framework 3.5"); the patcher copies their types into the game DLL. Build after changing `src/hooks/`:

```powershell
.\src\build\Build-Hooks.ps1 -ManagedDir <copy of Jalopy_Data\Managed with the original DLL>
```

The gate runs the static checks (all scripts parse and have a UTF-8 BOM, hook sources avoid constructs the merge cannot copy, package files exist) and, with local copies of the game files, builds the hooks and runs the full patcher test:

```powershell
.\src\test\Run-Tests.ps1 -ManagedDir <copy of Jalopy_Data\Managed with the original DLL> -NoWearDll <DLL patched by the old No Wear byte patcher>
```

Without game files it runs the static checks only; the two paths can also come from `JALOPYMOD_MANAGED` and `JALOPYMOD_NOWEAR`. The full test (`src/test/Test-JalopyMod.ps1`) prints the build hash of every mod combination; these are the values of `$ModBuildHashes` in `src/main/lib/Mod.ps1`. What only the running game shows is listed in `src/test/Manual-InGame-Test.md`.

The user package is built into `dist/` (ignored), named after `src/main/VERSION`:

```powershell
.\src\build\Build-Package.ps1
```

## Project layout

| Path | Contents |
|---|---|
| `src/main/` | the patcher as shipped; the mods in `lib/` |
| `src/hooks/` | C# sources of the larger mods |
| `src/build/` | build and package scripts |
| `src/test/` | gate, patcher test, manual in-game test |
| `dist/` | package builds (ignored) |
| `docs/` | how the patcher and the mods work; [trade good prices](docs/trade-prices.md) as derived from the game code |

## License

No license file; all rights reserved by the author. Jalopy and its files belong to their rights holders and are not part of this repository. Mono.Cecil is MIT-licensed.
