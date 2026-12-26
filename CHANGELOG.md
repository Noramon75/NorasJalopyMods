# Changelog

## [2.5.1] - 2026-12-26

### Fixed

- Laika fan: large goods, such as petrol cans, no longer stay in the boot or on the roof rack after the sale.
- Hard mode: the border search also finds large goods in a basket on the ground, and an unpaid basket that holds only a large item of yours is no longer taken.

## [2.5.0] - 2026-12-26

### Added

- Big Mods, a new tab for mods that change a whole part of the game. Time trial has moved there.
- Hard mode (Big Mods > World): two new difficulties, Hard and Hard+, with a tougher economy, more wear, longer routes with fewer stops, and a stricter border. Hard+ also takes away most helpers, the good roads, and the way home, except after a total loss. Only the mods that fit the challenge stay on. Switching it on resets the save. All differences: [docs/difficulties.md](docs/difficulties.md).
- Restart story: once the uncle's story is finished, the pause menu starts it again in Berlin. On Normal you keep everything; on Hard and Hard+ every finished story brings points for parts and extras to take along and for permanent upgrades.
- Story vignettes: stickers on the windscreen show how often you have finished the story on Normal (N), Hard (H), and Hard+ (H+).
- Quality of Life, car and driving: Car can be pushed with the wheels turned, Jack lowers without a tyre, Passenger door never sticks, Radio stays on with the engine off, and Windows do not crack.
- Quality of Life, items and home: Refill petrol from a loose tank, Refill water from a loose tank, Durability with decimals, Fuel with decimals, and Home storage fills from the back.
- Quality of Life, on the way: Torch (key F, on foot), Town markers (letters for the motel, the Laika dealer, and the shop), Motel prices stable per town, Newspaper in every language, and AI cars removed when stuck.
- Quality of Life, game: Game keeps running in the background, Full screen does not minimise, and Language selected automatically.
- Fixes for the uncle: Uncle falls silent in Bulgaria and Turkey, Uncle gets out at the shop, Uncle keeps looking at the player while driving, Uncle stuck after a crash, Uncle waits in the lobby with the room open, and Uncle's story skipped by leaving him.
- Fixes for the car and the shops: Error when releasing the pump at the car, Goods stuck on the shelf after the reset lever, Odd digits on notepad and till, Oil stays in an empty tank, Tyres cannot be cleaned, and Unpaid oil, petrol, and water usable.
- Fixes for the border and the road: Alcohol always banned at the last borders, Border search checks every slot size, Fine paid during the guard's speech, and Stuck in the fence at the ford.
- Fixes for the game and the motel: Economy state 6 never rolled, Menu entries react only in the middle, Monitor choice forgotten, Motel sign in the wrong language, Mouse comes loose after switching windows, No newspaper in the morning, and Returning home takes no time.
- F9 shows the versions and the frame rate; pressed again it also shows memory, system, and place.
- The app supports the GOG version 1.09, which is the same game as Steam's version 1.0, and names the store of the chosen game.

### Changed

- The app has a new window: the pages are in a column at the left, the save editor is a page of its own, and messages, questions, and help open inside the window. Only one instance of the app runs at a time.
- Most mods have a new name that starts with the thing they change, such as "Engine does not wear out" (No engine wear) or "Dialogs hidden: uncle" (No dialogs: uncle). Your settings are kept.
- Engine does not wear out no longer hides the cracks in the windows; the new mod Windows do not crack does.
- Descriptions and help texts are shorter.
- Time trial locks more mods that help the car or the wallet and requires Oil behaves more realistically. If you update with it on, those mods are switched off.
- Crate and wreck markers fade with the distance and keep their colour at night.
- Key bindings extended: the door key also closes the open door while driving.
- Border fines paid automatically and Passport handed over automatically also work with an item in the hand.
- Dialogs hidden: short notes tell you what a hidden line was about when it matters, such as the amount of a fine and its reasons.
- Extras cannot be bought twice: a bought extra leaves the catalogue at once.
- Port to city leaves the uncle in the town where he was.
- Radio plays your own music is for the car radio; the main menu plays the game's music.
- Fuel price by economy and Part prices by economy have a price step for each of the six economy levels.
- Money with cents shows a debt correctly.
- Autobahn traffic increased warns that it can lower the frame rate.
- Save editor: the saved states of the windows, mirrors, and sun visors can be changed, and values below 0 that the game writes itself are no longer reported as errors.

### Removed

- Reset story in the app. Restart story in the pause menu takes its place.

### Fixed

- World info no longer loses the town after a night in its motel.
- The notepad no longer covers the pause menu.
- Laika fan: a second car can be sold without restarting the game first.
- The app shows mod changes made in the game's menu instead of overwriting them with the next Apply.

### Upgrade notes

- The app needs the .NET 10 Desktop Runtime (x64) instead of .NET Framework 4.8. Windows offers the download when it is missing.
- The package has a new folder structure: delete the folder of an older version completely, unpack 2.5.0 into a new one, and click Apply once. Your settings are in `%APPDATA%\NorasJalopyMods` and are kept.

## [2.4.1] - 2026-12-10

### Removed

- Quality of Life: Wing mirror position. Keep cockpit settings keeps the wing mirror where you left it over night; a saved Wing mirror position setting is ignored and dropped.

## [2.4.0] - 2026-12-09

### Added

- The save editor: the pencil button next to the save folder on the tab Game shows the values of your save and changes the ones it knows, such as money, the car's parts, tyres, extras, sticker, and fluids, within each value's range. It needs a closed game and backs up the whole save before every change.
- Quality of Life: Time trial (after the story every leg is timed from the line where the car leaves the town to the line where it reaches the next one, so towns and border checks are not timed; the running time shows at the top, and the best time per leg, length, weather, road, and traffic is kept and shown under each route in the travel book and on six records pages; green and chequered walls mark the leg's start and finish; mods that make the car faster or remove breakdowns are locked while it is on), Keep cockpit settings (the windows, mirrors, and sun visors stay as you left them over night), No tipping (the car never rolls over in a bend; the firm variant of Less tipping in fast bends), and Weekdays (the weekday with the day, such as "Monday (Day 1)", on screen and in the travel book).
- Economy: Fuel price by economy and Part prices by economy (fuel and Laika parts and extras cost more or less by country and the trip's economy; both with Money with cents), Narrower trade prices, Economy changes on Mondays (the economy level is rolled anew only for a new game and on Mondays), and Laika fan (after the story a fan by the Laika shop in Berlin buys your Laika; every sale makes the catalogue dearer).
- Graphics: Route marks on the titles (the travel book's red circle and crosses sit on the route titles).
- Fixes: Invisible wall before Berlin, and Uncle back at home after the story.

### Changed

- The tab Game is split into Game (the game, its files, and the save folder) and Mod (the mod file, the backup with Restore original, the settings folder, and Mods active).
- Reset story and Port to city back up the whole save folder first, as the save editor does.
- In Cheat > World the Road switches stand above the Weather switches, each block after a separator line.
- Camera views: instruments: the clock sits a little lower and no longer runs over the screen's top edge.

### Fixed

- Camera views: after a load, sitting down with the view behind the car no longer puts the camera in front of the car.
- Laika shop in Berlin: the shop is also open when you reach home by car, not only after sleeping there.

## [2.3.0] - 2026-12-06

### Added

- The app ships a rebuilt Mono runtime for the game (`Jalopy_Data/Mono/mono.dll`) that fixes the random "Oops! The game crashed" of the game's 64-bit runtime.
- A mod menu in the game: "Nora's Mods" in the pause menu and in the title screen's options book switches the mods while playing, with the app's rules; some changes take effect at the next load.
- New tabs: Stability & Fix, Economy, and Sound. The fixes are switched together with one switch, "S.C.R.E.W. Bugs"; the bug symbol next to it lists them by area of the game. A green trophy marks fixes that help to get an achievement, crossed swords mark mods that cannot be on together.
- Fixes: Basket full after selling, Bootlegger achievement after a border fine, Car key kept when getting into the car, Country trade statistics counted twice, Crate pick-up after a route change, D-pad left with a gamepad, Empty crate does not unfold when opened, Error at the border window with empty hands, Error on a gamepad click with empty hands, Error when closing the bonnet without an engine, Error when pulling the running engine, Error with a flat battery, Flickering lights option for the headlight, Fuel leak of a broken tank, Fuel taken while pushing or with the engine off, Gate stops opening when hit, Goods falling behind the shop counter, Grip of the parked car, Heavier car uses more fuel, Heavy rain on route 2 and in Turkey, Home storage after a theft, Item states in the save, Money after quick purchases, No traffic at density Low, Oil mix of a refilled petrol can, Oil mix when skipping the tutorial, Original carburettor in the save, Removed tyres in the save, Roof rack baskets for the Bootlegger achievement, Roof rack baskets in the border search, Shop cash for bulk sales, Shop gate after paying or returning goods, Statistics and parts kept by a new game, Unpaid items in baskets in the border search, and Water tank wear warning.
- Quality of Life: Auto dialogs (a finished line continues after 5 seconds), No dialogs (one switch each for the uncle, the motel reception, motel guests, the border guard, shopkeepers, and the Laika dealer), Laika driver, Uncle rides along (after the story), Horn never breaks, Realistic oil (the oil mix works as in a two-stroke engine), Repaired headlights, Wiper never sticks, Less tipping in fast bends, No handbrake stoppie, Reroll routes (a die in the travel book), More traffic on the German Autobahn, and shop stock switches for tyres, petrol cans, engine repair kits, tyre repair kits, water, oil, and trade goods (as the game rolls, at least one, or every place full).
- Economy: Money with cents (the wallet keeps the cents of every payment).
- Cheats: Fully stocked crates, and Road (which road qualities can occur: good, poor, bad).
- Graphics: Camera views: instruments (the car's speedometer, fuel gauge, clock, and digital dash in the screen's corners of the views from outside the car).
- Sound: Revving in the main menu, Own radio music (the car radio and the main menu's radio play your own MP3, WAV, and OGG files from a playlist or a folder, shuffled or in order; set in the app only), and Uncle knows it all (with your own music the uncle names artist and title of each track).

### Changed

- The mods are grouped by game entity within their tab; the Game tab scrolls when its rows do not fit.
- Third-person view is now Camera views: V steps through the driver's view, a view from behind the car, and a bumper view at the front number plate; the chosen view stays while the game is paused and in the save, getting in is shown from the seat, and the engine sounds as heard from each view.
- No dust clouds is now No particles from the car and also hides tyre smoke and exhaust.
- Always room 1A is now Motel room: choose 1A, 1B, 2A, 2B, or 2C. Four tyres per kind is now Tyres in shops. The selection of `mods.ini` is carried over.
- Automatic route selection is a three-way switch: off, only on the way out, or both ways.
- High acceleration takes a factor from 1.5 to 5.
- Pre-compile game code also covers the engine calls, the plugins, and the .NET libraries, and is offered as a speed option; the crash hint at Start game is gone.
- The Mini Laika hangs from the mirror whenever the mods are installed; the "Powered By Nora's Mods" oval ("Cheater Edition" with a cheat) is now a sticker on the boot lid.
- World info names the town in the region line and shows the crate and wreck counts in the markers' colours.
- The notepad shows Buy in the left column and Sell in the right.
- Extra key bindings: the radio key also works on the title screen; the travel book and the Laika manual go back to their place when put away, and the keys wait until they are there.
- The pause menu's pages are laid out inside its black bars.
- Every fix is named "Fix: …"; Odometer fix is now Fix: Odometer.

### Fixed

- The crosshair and cursors are hidden in the views outside the car.
- World info and Route info tell petrol stations and scrapyards apart reliably, count the leg when a route is locked, and show a route locked right after another one without a stop-off.
- The Mini Laika's sticker no longer shows through the door.

### Upgrade notes

- The app now also replaces the game's `Jalopy_Data/Mono/mono.dll` and keeps a backup of it; Restore original puts both game files back.

## [2.2.0] - 2026-11-29

### Added

- Quality of Life: Keep items when getting in, Crate and wreck markers (yellow crates, light blue locked crates, orange wrecks; full up to about 100 m, faint up to 300 m), Laika shop in Berlin (always, or after the story's end in Turkey), Basket collects (a clicked item goes straight into a carried basket), Automatic ignition (in the driver's seat with the key inserted, holding accelerate or reverse starts the engine and drives off), Close map after route selection, Drive on after border control, and Fix error in wreck generation.
- Cheats: Weightless items, Stolen goods stay (no junk swap for stolen goods overnight; prevents the achievement Garbage Cannot), No tilt in mid-air, and the group One time actions with Reset story (play the uncle's story again, starting at home) and Port to city (move the save to a town of your choice; both act on Apply and can be combined).
- Graphics & Sound: Fixed time of day (a chosen hour), and a sound mod in the new category Sounds.
- A Mini Laika hangs from the rear-view mirror while mods are installed, with "Cheater Edition" on its sticker while a cheat is on; its lamps are lit from 18:00 to 8:00.
- Start game reminds of Pre-compile game code when it is off, since the game may crash, for example when getting into the car.

### Changed

- Info text is now World info and adds the route: length and road, fuel station and scrapyard stop, crates and wrecks of the leg.
- The Game tab lists the game, its files, and what the app keeps, shows the active mods per tab and whether the installed mod file is up to date; the About tab and the footer are shorter; every file version carries the build number.
- High acceleration also applies in reverse, to pushing the car by hand, and while a wheel leaves the ground.
- The notepad prices read "Buy" and "Sell" in every game language.
- With debug messages on, only refused keys are shown on screen; everything else goes to the log.
- Automatic route selection warns to drive up to a gate slowly and about a motel close to the town gate.
- Graphics & Sound groups its mods into Visuals and Sounds.

### Fixed

- Automatic route selection at Istanbul's gate found no route and left the travel book's route texts floating in the car; an open book is now closed after an automatic choice, never opened.
- Extra keys no longer act in the pause menu or while the travel book or the Laika manual is open.
- The two rear light sources have the same colour for the indicators.
- The catalogue shows its first slots again in every category.

## [2.1.0] - 2026-11-29

### Added

- Key binding pages: with Extra key bindings on, a KEYS button on the game's own key binding page (Options > Gameplay > key input, in the title and the pause menu) shows two more pages with the mod's keys by mode. Click a key box, press a key, Accept; Back discards, Reset to default resets the page shown. Keys used twice, also against the game's own keys, are shown in red. The keys are stored in `keys.ini` next to `mods.ini`.
- New keys in the car: indicators (left and right, blinking like the hazard lights on one side), insert the key, driver's door, driver's window, get out, wiper spray, travel book, Laika manual, passport, and wallet (a second press closes the book or puts the item back).

### Changed

- New default keys. In the car, always: Space handbrake / driving mode, R radio, T driver's window, L lights, Y / X indicators, F hazard lights, H horn, J wipers, U wiper spray. With driving mode off: K insert the key, I ignition, G driver's door, E get out, M travel book, Z Laika manual, P passport, C wallet. On foot: Left Shift run.
- The help "?" next to a mod is a larger button.

### Fixed

- Rebinding "drop item" on the game's key page now works for every place the game drops an item; before, Q kept dropping in some places.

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
