# Changelog

## [1.2.1] - 2026-11-27

### Changed

- Marked as work in progress after the first in-game test; the readme lists what does not work yet (price info colors, the ignition key, changing keys on the key binding page, basket collects, a few doors with Open all doors).

## [1.2.0] - 2026-11-26

### Added

- Mod patcher with a menu (`JalopyMod.bat`) in two layers, Quality of Life and Cheats. It finds Jalopy in the Steam libraries or asks once and remembers the game DLL, shows which mods the DLL contains, and restores the original DLL when all mods are off.
- Price info: the notepad rates the buy and sell value of trade goods from `(---)` to `(+++)`, green for a good price and red for a bad one.
- Extra buttons: keys for handbrake, hazard lights, horn, ignition, wipers, lights, and radio in the driver's seat, and a run key; the keys can be changed on the game's key binding page under "MORE KEYS".
- Door icons: the exit sign floats above every door that can be opened.
- Basket collects: with a basket in hand, picked-up items go straight into it.
- Cheat Open all doors: every lockable door opens without key.
- Cheat No border search: the border guard never searches the car and always lets it pass.

### Changed

- No Wear is part of the mod patcher and can be combined with all other mods.
- All texts of the patcher and its readme are in English.

### Removed

- The separate No Wear tool (`NoWear.bat`) and its German readme `LIESMICH.txt`.

### Upgrade notes

- A game DLL patched by the old No Wear tool or by a test build is recognized; the first switch rebuilds it from the original, which the patcher keeps as `Assembly-UnityScript.dll.jalopymod-original`.
- `lib\Mono.Cecil.dll` (0.11.6, MIT license) must be next to the patcher's scripts.

## [1.1.0] - 2026-11-26

### Fixed

- Switching the mod on or off failed on Windows with "Der Pfad hat ein ungültiges Format" when replacing the DLL.

## [1.0.0] - 2026-11-26

### Added

- One switch that stops fuel, water, fuel-oil mix, battery charge, and part condition from decreasing in Jalopy 1.0, and restores the original DLL when switched off.
