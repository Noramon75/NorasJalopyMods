# Noras Jalopy Mods

A mod collection for [Jalopy](https://store.steampowered.com/app/446020/Jalopy/) (Steam App 446020), game version 1.0 (Steam beta branch `original_jalopy`): quality-of-life changes, cheats, and graphics and sound tweaks, switched on and off in a small Windows app. The mods change the game's `Jalopy_Data/Managed/Assembly-UnityScript.dll`; there is no mod loader.

An unofficial fan project, not connected to the makers of Jalopy. The game and its files are not part of this repository.

**Use at your own risk.** The mods change the game's code; back up your saves (`%USERPROFILE%\AppData\LocalLow\MinskWorks\Jalopy`) before you use them. The software comes without any warranty (see [LICENSE](LICENSE)).

## The app

`NorasJalopyMods.exe` (version 2.3.0-prev, a preview of 2.3) installs the mods into the game and switches them on and off. It patches the game DLL once and puts the mod assembly `NorasJalopyMods.Game.dll` next to it; which mods act is read at game start from `%APPDATA%\NorasJalopyMods\mods.ini`, the keys of Extra key bindings from `keys.ini` next to it. Before it changes anything, the app checks that the game file is the original of version 1.0 and keeps a backup of it. How it works: [docs/architecture.md](docs/architecture.md).

Requirements: Windows 10 or 11 with .NET Framework 4.8; Jalopy 1.0 (in Steam: Properties, Betas, `original_jalopy`).

Use:

1. Unpack the package (a release package or your own build, see [Building from source](#building-from-source)) and start `NorasJalopyMods.exe`.
2. Choose the Jalopy folder, select mods in the tabs, click Apply, then Start game. Changes in the app take effect at the next game start; while playing, "Nora's Mods" in the pause menu switches the mods with the same rules ([docs/game/menu.md](docs/game/menu.md#mod-menu-in-the-pause-menu)).
3. Reset switches all mods off and leaves the game prepared for them. Restore original on the tab Game (or Apply with no mod selected) puts the original game file back byte for byte; the backup is in `%APPDATA%\NorasJalopyMods\backups`.

The mods, by tab: [docs/mods.md](docs/mods.md); the game behavior behind them, by game entity: [docs/game/README.md](docs/game/README.md). Mods with a warning sign (⚠) can cause bugs; save before trying them. Saves stay loadable without the mods. The package's `README.txt` has the details for players.

Changes per version: [CHANGELOG.md](CHANGELOG.md). Version 1.2.1 was a PowerShell console patcher (commit `5a1e2d9`).

## Building from source

The game files are not in the repository, so the build needs a copy of the game's `Jalopy_Data/Managed` folder with the **original** DLLs (take it before installing the mods, or after Restore original). The mod assembly is compiled against it, and the tests patch copies of it.

Requirements:

- .NET SDK 10 (pinned in `global.json`). The app targets .NET Framework 4.8 and the mod assembly .NET 3.5, both through reference assembly packages, so the build also runs on Linux and WSL.
- The game copy in `.local/data/Managed` (the default of the MSBuild property `GameManaged`), or anywhere else with `-p:GameManaged=<path>`.
- For the scripts: bash (Linux, WSL, or Git Bash).

Build the app (output in `src/Ui/bin/Release/net48`):

```bash
dotnet build NorasJalopyMods.slnx -c Release -p:GameManaged="<path to the copy of Jalopy_Data/Managed>"
```

Gate (build in Release and all tests; run it before every commit that changes code):

```bash
scripts/gate.sh
```

On WSL with Windows PowerShell the gate also runs `tests/Windows/Test-Windows.ps1` (patch, binding, and windows on .NET Framework 4.8). Tests that need the game copy are skipped without it.

Package (`dist/NorasJalopyMods-<version>.zip` with the app, `NorasJalopyMods.Core.dll`, `NorasJalopyMods.Game.dll`, `Mono.Cecil.dll`, and the texts in `src/Ui/package`):

```bash
scripts/package.sh
```

- Both scripts pass their arguments to `dotnet`, for example `scripts/gate.sh -p:GameManaged=<path>`.
- The version is `VersionPrefix`/`VersionSuffix` in `Directory.Build.props`; the window title shows it (`v2.0`, a preview `v2.0-prev`). A package build adds its build number (`v2.0 (Build: 84)`), counted up by every run of `scripts/package.sh` in the untracked file `.local/data/build-number`.
- The patched game DLL must have a known hash (`src/Core/Patching/PatchInfo.cs`); when the hooks change, the tests print the new hash.
- Debug console for local test builds only: `dotnet build src/Ui/NorasJalopyMods.csproj -c Release -p:DevConsole=true` builds the mod assembly with it and the app as `NorasJalopyMods-dev.exe` with `NorasJalopyMods.Game.dev.dll` (`src/Console`, [docs/dev-console.md](docs/dev-console.md)). Such a build must never be published; the gate checks that the normal Release build has no console.
- The app icon is made from the game's Steam artwork and is not in the repository; the build embeds the file in the MSBuild property `AppIcon` (default `.local/data/app.ico`) when it exists, otherwise the app has the default icon.

| Folder | Content |
|---|---|
| `src/Ui` | the Windows app |
| `src/Core` | app logic and patcher |
| `src/Game` | the mod assembly loaded by the game: shared code in `Shared`, one folder per game entity with one file per mod |
| `src/Shared` | sources compiled into Core and Game |
| `src/Console` | the debug console of local test builds |
| `tests/Core.Tests` | xUnit tests (.NET 10) |
| `tests/Windows` | checks on .NET Framework 4.8 |
| `scripts` | gate and package |
| `docs` | architecture ([docs/architecture.md](docs/architecture.md), with the folders, the naming of the mod files, and how to add a mod), the mods by tab and by game entity, the debug console, the one-time actions, and trade prices |

## License

[MIT](LICENSE). Jalopy and its files belong to their rights holders and are not part of this repository; the license covers only this repository's own content.
