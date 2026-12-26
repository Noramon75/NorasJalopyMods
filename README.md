# Noras Jalopy Mods

A mod collection for [Jalopy](https://store.steampowered.com/app/446020/Jalopy/) (Steam App 446020), game version 1.0 (`original_jalopy` on Steam, 1.09 on GOG): fixes for the game's bugs, quality-of-life changes, economy tweaks, cheats, and graphics and sound tweaks, switched on and off in a small Windows app. The mods change the game's `Jalopy_Data/Managed/Assembly-UnityScript.dll`; there is no mod loader.

An unofficial fan project, not connected to the makers of Jalopy. The game and its files are not part of this repository.

**Use at your own risk.** The mods change the game's code; back up your saves (`%USERPROFILE%\AppData\LocalLow\MinskWorks\Jalopy`) before you use them. The software comes without any warranty (see [LICENSE](LICENSE)).

## The app

`NorasJalopyMods.exe` installs the mods into the game and switches them on and off. It patches the game DLL once, puts the mod assembly `NorasJalopyMods.Game.dll` next to it (both it and the runtime come from the package's folder `v1.0`), and replaces the game's Mono runtime `Jalopy_Data/Mono/mono.dll` with a rebuild that fixes the random crashes of the game's 64-bit runtime ([docs/mono-runtime.md](docs/mono-runtime.md)); which mods act is read at game start from `%APPDATA%\NorasJalopyMods\mods.ini`, the keys of Key bindings extended from `keys.ini` next to it. Before it changes anything, the app checks that the game files are the originals of version 1.0 and keeps backups of them. How it works: [docs/architecture.md](docs/architecture.md).

Requirements: Windows 10 or 11 with the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) (x64); Jalopy 1.0: the beta branch `original_jalopy` on Steam (Properties, Betas) or version 1.09 on GOG.

Use:

1. Unpack the package (a release package or your own build, see [Building from source](#building-from-source)) into a new folder and start `NorasJalopyMods.exe`. Delete the folder of a version before 2.5 completely first; the settings in `%APPDATA%\NorasJalopyMods` are kept.
2. Choose the Jalopy folder, select mods in the tabs, click Apply, then Start game. Changes in the app take effect at the next game start; while playing, "Nora's Mods" in the pause menu switches the mods with the same rules ([docs/game/menu.md](docs/game/menu.md#mod-menu-in-the-pause-menu)).
3. The page Save Editor shows the values of your save and changes the ones it knows, with a backup of the whole save first ([docs/save-editor.md](docs/save-editor.md)).
4. Reset switches all mods off and leaves the game prepared for them. Restore original on the tab App (or Apply with no mod selected) puts the original game files back byte for byte; the backups are in `%APPDATA%\NorasJalopyMods\backups`.

At start the app asks GitHub (`api.github.com`) in the background for the latest release of this project and, when it is newer than the running version, shows a link to it at the row App Version of the tab App. The request carries no user data; when it fails, the app shows nothing.

The mods, by tab: [docs/mods.md](docs/mods.md); the game behavior behind them, by game entity: [docs/game/README.md](docs/game/README.md); the difficulties Normal, Hard, and Hard+ compared: [docs/difficulties.md](docs/difficulties.md). Mods with a warning sign (⚠) can cause bugs; save before trying them. Mods with crossed swords (⚔) cannot be on together with the mod named in their row. Saves stay loadable without the mods. The package's `README.txt` has the details for players.

Changes per version: [CHANGELOG.md](CHANGELOG.md).

## Building from source

The game files are not in the repository, so the build needs a copy of the game's `Jalopy_Data/Managed` folder with the **original** DLLs (take it before installing the mods, or after Restore original). The mod assembly is compiled against it, and the tests patch copies of it.

Requirements:

- .NET SDK 10 (pinned in `global.json`). The app targets .NET 10 with WPF (`EnableWindowsTargeting`) and the mod assembly .NET 3.5 (through a reference assembly package), so the build also runs on Linux and WSL.
- The game copy in `.local/data/Managed` (the default of the MSBuild property `GameManaged`), or anywhere else with `-p:GameManaged=<path>`.
- For the scripts: bash (Linux, WSL, or Git Bash).

Build the app (output in `src/Ui/bin/Release/net10.0-windows`):

```bash
dotnet build NorasJalopyMods.slnx -c Release -p:GameManaged="<path to the copy of Jalopy_Data/Managed>"
```

Gate (the debug console build, then the build in Release and all tests; run it before every commit that changes code):

```bash
scripts/gate.sh
```

The tests in `tests/Windows` need Windows: the patched game DLL binding to `NorasJalopyMods.Game.dll` in its folder with the hooks' engine-free behavior, and the app's windows with every control and the selection rules. The gate builds them in WSL and, on WSL with Windows (`cmd.exe`, and the .NET 10 SDK or the .NET 10 Desktop Runtime on Windows) and the game copy, runs them on Windows from a copy in the Windows temp folder; they write only to temporary folders. With `NJM_PICTURES=<folder>` set, they also save pictures of the windows there. Tests that need the game copy are skipped without it.

Package (`dist/NorasJalopyMods-<version>.zip`: `NorasJalopyMods.exe`, a framework-dependent single-file publish for win-x64 with the app and Core inside, `Mono.Cecil.dll` beside it, `LICENSE.txt` and the texts in `src/Ui/package`, and in `v1.0` the files the app copies into game 1.0: `NorasJalopyMods.Game.dll` and `Mono/mono.dll` with its licence text; the script refuses any other file):

```bash
scripts/package.sh
```

- Both scripts pass their arguments to `dotnet`, for example `scripts/gate.sh -p:GameManaged=<path>`.
- The version is `VersionPrefix`/`VersionSuffix` in `Directory.Build.props`; the row App Version of the tab App shows it (`v2.0`, a preview `v2.0-prev`; the window title is the app name only). A package build of a preview, and every debug console build, adds its build number (`v2.0-prev (Build: 84)`); a release shows its version alone. The number is counted up by every run of `scripts/package.sh` in the untracked file `.local/data/build-number`.
- The patched game DLL must have a known hash (`src/Core/Patching/PatchInfo.cs`); when the hooks change, the tests print the new hash.
- Debug console for local test builds only: `dotnet build src/Ui/NorasJalopyMods.csproj -c Release -p:DevConsole=true` builds the mod assembly with it and the app as `NorasJalopyMods-dev.exe` with `v1.0/NorasJalopyMods.Game.dev.dll` (`src/Console`, [docs/dev-console.md](docs/dev-console.md)). It keeps all its files in `%APPDATA%\NorasJalopyMods\debug`, so test runs leave the main folder alone. Such a build must never be published; the gate compiles it first and then checks that the normal Release build has no console.
- The rebuilt Mono runtime is built outside this repository from Unity's Mono source and the patches in `third-party/unity-mono` ([docs/mono-runtime.md](docs/mono-runtime.md)); the build copies it from the MSBuild property `MonoRuntime` (default `.local/data/mono-runtime/mono.dll`) to `v1.0/Mono/mono.dll` in the app's output, and the package needs it. The installer tests also use a copy of the game's original `Jalopy_Data/Mono/mono.dll` (`GameMono`, default `.local/data/Mono/mono.dll`) and skip without the two files.
- The app icon is made from the game's Steam artwork and is not in the repository; the build embeds the file in the MSBuild property `AppIcon` (default `.local/data/app.ico`) when it exists, otherwise the app has the default icon.

| Folder | Content |
|---|---|
| `src/Ui` | the Windows app |
| `src/Core` | app logic and patcher |
| `src/Game` | the mod assembly loaded by the game: shared code in `Shared`, one folder per game entity with one file per mod |
| `src/Shared` | sources compiled into Core and Game |
| `src/Console` | the debug console of local test builds |
| `tests/Core.Tests` | xUnit tests (.NET 10) |
| `tests/Windows` | xUnit tests on Windows (.NET 10, WPF) |
| `scripts` | gate and package |
| `third-party/unity-mono` | the patches to Unity's Mono source for the rebuilt runtime, and the runtime's licence text |
| `docs` | architecture ([docs/architecture.md](docs/architecture.md), with the folders, the naming of the mod files, and how to add a mod), the mods by tab and by game entity, the difficulties, the Mono runtime, the debug console, the one-time actions, trade prices and economy states, the save editor, and the save format ([docs/save-format.md](docs/save-format.md)) |

## Licence

[MIT](LICENSE). Jalopy and its files belong to their rights holders and are not part of this repository; the licence covers only this repository's own content. The patches in `third-party/unity-mono` change the Mono runtime, which is licensed under the GNU LGPL 2 (`third-party/unity-mono/COPYING.LIB`); the icons of the app are Google's [Material Symbols](https://github.com/google/material-design-icons) under the Apache License 2.0. The release package's `THIRD-PARTY-NOTICES.txt` lists all shipped third-party components.
