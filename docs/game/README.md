# Mods by game entity

One document per entity folder of `src/Game`: the game behavior the entity's mods rely on, what each mod does, and the facts with their conditions. Each mod has a section named as the app shows it, with its source files. The mods by tab of the app: [../mods.md](../mods.md).

| Document | Folder | Mods |
|---|---|---|
| [car.md](car.md) | `src/Game/Car` | Engine does not wear out, windows do not crack, Tyres do not wear out, Fuel and oil do not deplete, Water does not deplete, Battery does not run down, Battery does not drain while the engine runs, Car never dirty, Car particles removed, Odometer count improved, Engine starts when accelerating, Boot and bonnet close when driving off, Doors close when driving off, Key inserted when getting in, Cockpit settings are saved, Paint covers the whole car, Horn never breaks, Oil behaves more realistically, Headlights repaired, Wiper never sticks, Laika driver, Camera views, Camera views: instruments, Fix: Odometer, Fix: Heavier car uses more fuel, Fix: Grip of the parked car, Fix: Error when pulling the running engine, Fix: Fuel taken while pushing or with the engine off, Fix: Error when closing the bonnet without an engine, Fix: Fuel leak of a broken tank, Fix: Original carburettor in the save, Fix: Flickering lights option for the headlight, Fix: Removed tyres in the save, Fix: Water tank wear warning, Fix: Error with a flat battery |
| [driving.md](driving.md) | `src/Game/Driving` | Slopes brake less, Uphill speed kept at about 30 km/h, Tipping reduced in fast bends, Car never tips over, Handbrake does not tip the car, Acceleration boosted, Car does not tilt in mid-air |
| [border.md](border.md) | `src/Game/Border` | Car search is skipped, Fines are nullified, Stolen goods are ignored, Passport handed over automatically, Border fines paid automatically, Handbrake released after border control, Fix: Roof rack baskets in the border search, Fix: Roof rack baskets for the Bootlegger achievement, Fix: Unpaid items in baskets in the border search, Fix: Error at the border window with empty hands, Fix: Bootlegger achievement after a border fine |
| [route.md](route.md) | `src/Game/Route` | Route selected automatically, Map closes after route selection, Route info, Routes can be rerolled, Time trial, Route marks on the titles, Autobahn traffic increased, Fix: No traffic at density Low, Fix: Crate pick-up after a route change, Fix: Heavy rain on route 2 and in Turkey, Fix: Invisible wall before Berlin |
| [traffic.md](traffic.md) | — | How the AI cars drive (game behavior; the traffic mods are in route.md) |
| [world.md](world.md) | `src/Game/World` | World info, Door icons, Doors open without a key, Scrapyard gate always works, Goods never banned, Stolen goods stay, Weather, Road, Time of day fixed, Weekdays, View distance doubled, ???, Fix: Home storage after a theft, Fix: Gate stops opening when hit |
| [loot.md](loot.md) | `src/Game/Loot` | Crate and wreck markers, Scrapyard parts, Wrecks hold every engine part, Crates always full, Fix: Error in wreck generation, Fix: Empty crate does not unfold when opened |
| [motel.md](motel.md) | `src/Game/Motel` | Motel room, Motel guests give money |
| [home.md](home.md) | `src/Game/Home` | Alarm clock silent, Laika shop in Berlin |
| [shops.md](shops.md) | `src/Game/Shops` | Shop stock switches (tyres, petrol cans, repair kits, water, oil, trade goods), Shops buy every good, Fix: Goods falling behind the shop counter, Fix: Shop cash for bulk sales, Fix: Shop gate after paying or returning goods |
| [laika-dealer.md](laika-dealer.md) | `src/Game/LaikaDealer` | Laika shops stock all extras, Paints and decals: more per shop, Extras cannot be bought twice |
| [decorations.md](decorations.md) | `src/Game/Decorations` | Mini Laika and Boot sticker (no switch), Back seat bundle hidden |
| [items.md](items.md) | `src/Game/Items` | Repair kit is never used up, Repair kit restores fully, Tyre repair kit is never used up, Tyre repair kit always repairs, Repaired parts gain value, Sponge never gets dry, Sponge cleans with one wipe, Items in the car weigh nothing, Basket collects, Price ratings, Buy and sell value, Fix: Basket full after selling, Fix: Item states in the save, Fix: Oil mix of a refilled petrol can |
| [player.md](player.md) | `src/Game/Player` | Items stay in hand when getting into the car, Fix: Car key kept when getting into the car, Fix: D-pad left with a gamepad, Fix: Error on a gamepad click with empty hands |
| [controls.md](controls.md) | `src/Game/Controls` | Key bindings extended |
| [dialogs.md](dialogs.md) | `src/Game/Dialogs` | Dialogs continue by themselves, Dialogs hidden |
| [uncle.md](uncle.md) | `src/Game/Uncle` | Uncle rides along, Fix: Uncle back at home after the story |
| [economy.md](economy.md) | `src/Game/Economy` | Money never runs out, Money with cents, Fuel price by economy, Part prices by economy, Trade prices narrower, Economy changes on Mondays, Laika fan, Fix: Country trade statistics counted twice, Fix: Money after quick purchases |
| [radio.md](radio.md) | `src/Game/Radio` | Radio plays your own music, Uncle knows it all |
| [menu.md](menu.md) | `src/Game/Menu` | Pre-compile game code, Fix: Oil mix when skipping the tutorial, Fix: Statistics and parts kept by a new game, Main menu Laika revs, Pause menu layout and Mod menu in the pause menu (no switch) |

