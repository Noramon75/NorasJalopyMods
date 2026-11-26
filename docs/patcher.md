# Mod patcher

`src/main/JalopyMod.ps1` (started by `JalopyMod.bat`) is a console menu that switches the mods in `Assembly-UnityScript.dll`. The main menu shows two layers with the status of their mods: 1 Quality of Life ([Price info](price-info.md), [Extra buttons](extra-buttons.md), [Door icons](door-icons.md), [Basket collects](basket-collect.md)) and 2 Cheats ([No Wear](no-wear.md), [Open all doors](open-doors.md), [No border search](no-border-search.md)). In a layer, a number switches a mod and 0 goes back; 0 in the main menu or closing the window ends the patcher. The logic is in `src/main/lib/Mod.ps1`, the layers are `$ModGroups`.

## Finding the DLL

1. The path remembered in `%APPDATA%\JalopyMod\settings.json`, if the file still exists.
2. Otherwise the Steam libraries: the Steam path from `HKCU\Software\Valve\Steam`, `Program Files (x86)\Steam`, and every `path` in their `steamapps\libraryfolders.vdf`, each with `steamapps\common\Jalopy\Jalopy_Data\Managed\Assembly-UnityScript.dll`.
3. Otherwise a file dialog. The found path is saved.

Mono.Cecil resolves the game's other assemblies from the DLL's folder, so only this one file is needed.

## Status

The status is read from the DLL's code, not stored anywhere:

- No Wear: the instructions at the 80 sites are all `pop` (on) or all the original `sub`/`add` (off). A mix is reported as an unknown state.
- Price info and Extra buttons: the types `JalopyMod.PriceInfo` (or the prototype's `JalopyMod.PriceRating`) and `JalopyMod.ExtraButtons`.
- Open all doors: the `isLocked = false` prefix of `EnvironmentDoors.Trigger()`.
- Door icons: the type `JalopyMod.DoorIcons`.
- No border search: no `"GuardToBoot"` left in `BorderLogic.ReadThroughPapers`.
- Basket collects: the type `JalopyMod.BasketCollect`.
- The menu notes when the DLL is none of the known files: the original, the old No Wear byte patch, or a build of this patcher (current, or an earlier version listed in `$ModPreviousBuildHashes`).

## Switching

- The original DLL is kept as `Assembly-UnityScript.dll.jalopymod-original`. On first use it is taken from the DLL itself, from `.nowear-original` (old No Wear patcher), or from the prototype backups `.pricerating-previous` and `.carkeys-previous`. A copy with the old No Wear byte patch is turned back into the original by undoing the 80 bytes. Every source is accepted only with the original hash.
- Each switch rebuilds the DLL from the original with exactly the selected features, in the order No Wear, Price info, Extra buttons, Open all doors, Door icons, No border search, Basket collects. No Wear goes first because it finds its sites by the original IL offsets. With no feature selected, the original is copied back.
- Mono.Cecil 0.11.6 gives the same bytes for the same input, so every combination has a known SHA-256 (`$ModBuildHashes` in `Mod.ps1`). A build with another hash is not installed. The new DLL is written to a temporary file next to the DLL, checked, and swapped in with `File.Replace`; the swap backup is deleted after the result hash is confirmed.
- Switching is refused while Jalopy runs.

## Mods in C#

Mods with more logic are C# 3 classes in `src/hooks/` (namespace `JalopyMod`), compiled against the original game DLLs to `JalopyMod.Hooks.dll`. `Copy-HookTypes` in `lib/CecilPatch.ps1` copies a mod's types into `Assembly-UnityScript.dll`: references to game types map to the DLL's own definitions, framework and UnityEngine references are imported into its existing assembly references. The merged IL does not depend on the compiler's non-deterministic metadata (MVID, timestamp), so build hashes stay stable. Not supported in hook code: nested types (lambdas, iterators, anonymous types), generic type parameters, generic methods, and initializers of constant arrays of numbers (`new int[] { 1, 2 }`: the compiler adds a helper type with a random name); string arrays are fine. Hooks never add methods to existing game types; that would shift the MethodDef row ids No Wear relies on.

## Changing a mod

Any change to a mod, to Mono.Cecil, or to the build order changes the build hashes. `src/test/Test-JalopyMod.ps1` prints the new values for `$ModBuildHashes` (see the README for the command).
