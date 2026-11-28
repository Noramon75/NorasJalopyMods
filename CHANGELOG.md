# Changelog

## [2.0.0] - 2026-11-28

### Added

- A Windows app (`NorasJalopyMods.exe`, .NET Framework 4.8) replaces the console patcher: tabs Quality of Life, Cheats, and Graphics & Sound, one switch per mod with a help "?" and warning signs, Select all per category, Apply, Reset, Restore original, Start game, and a log of every game start for testing ("Debug messages & logs", with "Hide wear and drain messages").
- The mods live in their own assembly next to the game; the game file is patched once, and every mod is switched on and off without patching again.
- Quality of Life: Price ratings and Buy and sell value in the notepad, Info text (region and economy level), Wing mirror position, No battery drain while the engine runs, Close boot and bonnet / Close doors when driving off, Insert the key when getting in, Paint the whole car, Repaired parts gain value, Less slope braking, Minimum uphill speed, Map distance on odometer, Odometer fix, All extras in every Laika shop, More paints and decals, Can't buy extras twice, Four tyres per kind, Always room 1A, Automatic passport handover, fine payment, and route selection (also at the home and town gate), Route info, and Pre-compile game code against the game's random "Oops! The game crashed".
- Cheats: Infinite money, Shops buy every good, Motel guests give money, separate switches for engine wear, tyre wear, fuel and oil, water, and battery charge, Unlimited and Super repair kits, Tyre repair kit always repairs, Unlimited sponge, Super cleaner, Car never dirty, Scrapyard parts, Fully stocked wrecks, Scrapyard gate always works, No border fines, No illegal goods, Ignore stolen goods, High acceleration, and a choice of weathers.
- Graphics & Sound: Third-person view (key V), Longer view distance, No dust clouds, Hide back seat bundle, and Silent alarm clock.

### Changed

- Price info shows one rating symbol and the average price, for example `Buy: 7.3 ⋙ Ø13.8`, in the colour of the game's price line.
- Extra key bindings use fixed keys; the ignition needs the key in the lock.
- No Wear is split into engine wear (including window cracks from crashes), tyre wear, and unlimited fuel and oil, water, and battery charge.
- Door icons mark every door that can be opened.
- All texts are in English.

### Removed

- The console patcher `JalopyMod.bat` and the changing of keys on the game's key binding page.
- Basket collects.

### Upgrade notes

- A game file changed by version 1.x is recognized: the app takes the original from the backup that 1.x left next to it (`Assembly-UnityScript.dll.jalopymod-original`) or undoes the old No Wear patch, and keeps its own backup in `%APPDATA%\NorasJalopyMods\backups`. Other changed game files are refused; restore the original with Steam (Verify integrity of game files).
- Running up the stairs at the beach does not work with Extra key bindings (running down does).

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
