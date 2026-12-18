# Mods by game entity

One document per entity folder of `src/Game`: the game behavior the entity's mods rely on, what each mod does, and the facts with their conditions. Each mod has a section named as the app shows it, with its source files. The mods by tab of the app: [../mods.md](../mods.md).

| Document | Folder | Mods |
|---|---|---|
| [car.md](car.md) | `src/Game/Car` | No engine wear or window cracks, No tyre wear, Unlimited fuel and oil, Unlimited water, Unlimited battery charge, No battery drain while the engine runs, Car never dirty, No particles from the car, Map distance on odometer, Automatic ignition, Close boot and bonnet when driving off, Close doors when driving off, Insert the key when getting in, Keep cockpit settings, Paint the whole car, Horn never breaks, Realistic oil, Repaired headlights, Wiper never sticks, Laika driver, Camera views, Camera views: instruments, Fix: Odometer, Fix: Heavier car uses more fuel, Fix: Grip of the parked car, Fix: Error when pulling the running engine, Fix: Fuel taken while pushing or with the engine off, Fix: Error when closing the bonnet without an engine, Fix: Fuel leak of a broken tank, Fix: Error when releasing the pump at the car, Fix: Oil stays in an empty tank, Fix: Tyres cannot be cleaned, Fix: Original carburettor in the save, Fix: Flickering lights option for the headlight, Fix: Removed tyres in the save, Fix: Water tank wear warning, Fix: Error with a flat battery |
| [driving.md](driving.md) | `src/Game/Driving` | Less slope braking, Minimum uphill speed, Less tipping in fast bends, No tipping, No handbrake stoppie, High acceleration, No tilt in mid-air |
| [border.md](border.md) | `src/Game/Border` | No border search, No border fines, Ignore stolen goods, Automatic passport handover, Automatic fine payment, Drive on after border control, Fix: Roof rack baskets in the border search, Fix: Roof rack baskets for the Bootlegger achievement, Fix: Unpaid items in baskets in the border search, Fix: Error at the border window with empty hands, Fix: Bootlegger achievement after a border fine, Fix: Alcohol always banned at the last borders |
| [route.md](route.md) | `src/Game/Route`, Time trial in `src/Game/World` | Automatic route selection, Close map after route selection, Route info, Reroll routes, Time trial, Route marks on the titles, More traffic on the German Autobahn, Fix: No traffic at density Low, Fix: Crate pick-up after a route change, Fix: Heavy rain on route 2 and in Turkey, Fix: Invisible wall before Berlin |
| [traffic.md](traffic.md) | — | How the AI cars drive (game behavior; the traffic mods are in route.md) |
| [world.md](world.md) | `src/Game/World` | Hard mode, World info, Door icons, Open all doors, Scrapyard gate always works, No illegal goods, Stolen goods stay, Weather, Road, Fixed time of day, Weekdays, Longer view distance, ???, Fix: Home storage after a theft, Fix: Gate stops opening when hit, Fix: Economy state 6 never rolled |
| [loot.md](loot.md) | `src/Game/Loot` | Crate and wreck markers, Scrapyard parts, Fully stocked wrecks, Fully stocked crates, Fix: Error in wreck generation, Fix: Empty crate does not unfold when opened |
| [motel.md](motel.md) | `src/Game/Motel` | Motel room, Motel guests give money |
| [home.md](home.md) | `src/Game/Home` | Silent alarm clock, Laika shop in Berlin |
| [shops.md](shops.md) | `src/Game/Shops` | Shop stock switches (tyres, petrol cans, repair kits, water, oil, trade goods), Shops buy every good, Fix: Goods falling behind the shop counter, Fix: Shop cash for bulk sales, Fix: Shop gate after paying or returning goods |
| [laika-dealer.md](laika-dealer.md) | `src/Game/LaikaDealer` | All extras in every Laika shop, More paints and decals, Can't buy extras twice |
| [decorations.md](decorations.md) | `src/Game/Decorations` | Mini Laika and Boot sticker (no switch), Hide back seat bundle |
| [items.md](items.md) | `src/Game/Items` | Unlimited repair kit, Super repair kit, Unlimited tyre repair kit, Tyre repair kit always repairs, Repaired parts gain value, Unlimited sponge, Super cleaner, Weightless items, Basket collects, Price ratings, Buy and sell value, Fix: Basket full after selling, Fix: Item states in the save, Fix: Oil mix of a refilled petrol can, Fix: Unpaid oil, petrol, and water usable |
| [player.md](player.md) | `src/Game/Player` | Keep items when getting into the car, Fix: Car key kept when getting into the car, Fix: D-pad left with a gamepad, Fix: Error on a gamepad click with empty hands |
| [controls.md](controls.md) | `src/Game/Controls` | Extra key bindings |
| [dialogs.md](dialogs.md) | `src/Game/Dialogs` | Auto dialogs, No dialogs |
| [uncle.md](uncle.md) | `src/Game/Uncle` | Uncle rides along, Fix: Uncle back at home after the story |
| [economy.md](economy.md) | `src/Game/Economy` | Infinite money, Money with cents, Fuel price by economy, Part prices by economy, Narrower trade prices, Economy changes on Mondays, Laika fan, Fix: Country trade statistics counted twice, Fix: Money after quick purchases |
| [radio.md](radio.md) | `src/Game/Radio` | Own radio music, Uncle knows it all |
| [menu.md](menu.md) | `src/Game/Menu` | Pre-compile game code, Fix: Oil mix when skipping the tutorial, Fix: Statistics and parts kept by a new game, Revving in the main menu, Pause menu layout and Mod menu in the pause menu (no switch) |

