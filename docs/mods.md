# Mods

The mods of Noras Jalopy Mods for Jalopy 1.0, by tab of the app and, inside a tab, by game entity, as the app shows them. Each name links to the game behavior behind the mod and how it is built, in the documents per game entity ([game/README.md](game/README.md)). Mods with a warning sign (⚠) can cause bugs; save before trying them. Mods with crossed swords (⚔) cannot be on together with the mod named in their row. Saves stay loadable without the mods.

## Big Mods

Large mods that change a whole part of the game.

### World

| Mod | What it does |
|---|---|
| [Hard mode](game/world.md#hard-mode) 🏆 | Hard or Hard+, two competing switches: only the mods that fit the challenge stay on, a few are required, the rest is turned off and locked (red trophy: Bootlegger); all differences: [difficulties.md](difficulties.md) |
| [Time trial](game/route.md#time-trial) | after the story every leg is timed: the running time at the top, the best time per leg and length (from, to, length; with the weather, road, and traffic of the run that set it) kept for all saves and shown under each route in the travel book and on six records spreads of the book, one per leg, between the stats and the stamps; some mods are not allowed: they are turned off and locked while it is on, and Oil behaves more realistically is turned on and kept on |

## Stability & Fix

### Stability

| Mod | What it does |
|---|---|
| [Pre-compile game code](game/menu.md#pre-compile-game-code) | can make the game faster overall; the game start takes about 5 seconds longer |

### Bugs

The fixes are switched together: one switch "S.C.R.E.W. Bugs" switches all of them on or off, in the app and in the mod menus of the game. The app lists them behind the bug symbol next to that switch, by area of the game in the order of the initials: Save, Car, Remaining, Economy, World; the mod menus of the game show only the switch, since a fix shows nothing in the game.

#### Save, menus, and story

| Mod | What it does |
|---|---|
| [Fix: Flickering lights option for the headlight](game/car.md#fix-flickering-lights-option-for-the-headlight) | the game's option to prevent flickering lights also stops the right headlight flickering when the headlights are switched on |
| [Fix: Home storage after a theft](game/world.md#fix-home-storage-after-a-theft) | the home storage stays in the save when thieves take the goods from the car in the night; the game deletes the whole inventory save, so the shelves load empty |
| [Fix: Item states in the save](game/items.md#fix-item-states-in-the-save) | items in the boot, on the roof rack, and in the home storage load with the condition, fill level, and charge of the last save; the game gives them those of the session's first save |
| [Fix: Menu entries react only in the middle](game/menu.md#fix-menu-entries-react-only-in-the-middle) | the entries of the pause and options menus react to a click on their whole text in every language; the game sizes the click areas for one language |
| [Fix: Monitor choice forgotten](game/menu.md#fix-monitor-choice-forgotten) | the game stays on the monitor chosen in the video options instead of going back to monitor 1 on every title screen; monitor 1 is used only while the chosen one is not connected |
| [Fix: Mouse comes loose after switching windows](game/controls.md#fix-mouse-comes-loose-after-switching-windows) | after switching to another window and back the mouse is held in the game again, also after a look into the Laika catalogue |
| [Fix: Oil mix when skipping the tutorial](game/menu.md#fix-oil-mix-when-skipping-the-tutorial) | a new game started with Skip Tutorial gets the optimal oil mix in the tank, not the rich one |
| [Fix: Original carburettor in the save](game/car.md#fix-original-carburettor-in-the-save) | the carburettor keeps whether it is the car's original part after loading, as the other parts do (counts for the Purist achievement) |
| [Fix: Removed tyres in the save](game/car.md#fix-removed-tyres-in-the-save) | a tyre taken off the car stays off after loading (the car stands on bricks there); the game puts a new one back |
| [Fix: Uncle back at home after the story](game/uncle.md#fix-uncle-back-at-home-after-the-story) | after the story the uncle stays gone when the player drives home or sleeps at home; the game puts him back in front of the garage, where he stands without a word |
| [Fix: Uncle gets out at the shop](game/uncle.md#fix-uncle-gets-out-at-the-shop) | the uncle gets out only at the motel, not at a shop near it, where he walked into the fence for ever; when he hangs on his way, he is put a step further |
| [Fix: Uncle falls silent in Bulgaria and Turkey](game/uncle.md#fix-uncle-falls-silent-in-bulgaria-and-turkey) | the uncle no longer stops talking for good on the drive through Bulgaria or Turkey, after which he stayed in the car at the motel |
| [Fix: Uncle waits in the lobby with the room open](game/uncle.md#fix-uncle-waits-in-the-lobby-with-the-room-open) | the uncle goes straight to the motel room when its door is already open as he gets out of the car, instead of waiting in the lobby |
| [Fix: Uncle keeps looking at the player while driving](game/uncle.md#fix-uncle-keeps-looking-at-the-player-while-driving) | while the uncle sits in the car his head looks straight ahead; the game leaves it bent toward the player's cursor |
| [Fix: Uncle's story skipped by leaving him](game/uncle.md#fix-uncles-story-skipped-by-leaving-him) | the uncle waits in the town where he was last at the motel with you until you drive back there (he comes out before 10:00 or after a night at that motel); driving on without him, saving, and loading no longer skips his story |
| [Fix: Uncle stuck after a crash](game/uncle.md#fix-uncle-stuck-after-a-crash) | a crash while the uncle talks no longer garbles his speech or leaves him silent; when one of his remarks hangs, he goes on after 2 seconds, for example gets out at the motel |
| [Fix: Statistics and parts kept by a new game](game/menu.md#fix-statistics-and-parts-kept-by-a-new-game) 🏆 | a new game starts with empty statistics, a cleaning counter of zero, no original-part flags, and a new licence plate; the game keeps those of the old game (green trophy: Proud Owner, Purist) |

#### Car, driving, and parts

| Mod | What it does |
|---|---|
| [Fix: Error when closing the bonnet without an engine](game/car.md#fix-error-when-closing-the-bonnet-without-an-engine) | closing the bonnet of a car with no engine in it no longer causes an error |
| [Fix: Error when pulling the running engine](game/car.md#fix-error-when-pulling-the-running-engine) | taking the engine out of the car while it runs no longer causes an error that leaves the engine shaking and the driving mode half switched off |
| [Fix: Error with a flat battery](game/car.md#fix-error-with-a-flat-battery) | a flat battery with the engine off no longer causes an error in the battery's check |
| [Fix: Oil stays in an empty tank](game/car.md#fix-oil-stays-in-an-empty-tank) | when the car's tank runs empty, its oil mix goes back to none and the car's values follow; the game keeps the mix in the empty tank |
| [Fix: Tyres cannot be cleaned](game/car.md#fix-tyres-cannot-be-cleaned) | the sponge cleans a tyre at the position it is fitted to; the game washes the wrong tyre after fitting one and reads the wrong dirt for the front right tyre |
| [Fix: Fuel leak of a broken tank](game/car.md#fix-fuel-leak-of-a-broken-tank) | a broken fuel tank loses 0.001 litre per second at any frame rate; the game takes the length of one frame instead, about 0.001 litre per minute |
| [Fix: Error when releasing the pump at the car](game/car.md#fix-error-when-releasing-the-pump-at-the-car) | releasing the pump after filling the car no longer throws an error into the game's log |
| [Fix: Fuel taken while pushing or with the engine off](game/car.md#fix-fuel-taken-while-pushing-or-with-the-engine-off) | tapping the throttle at low speed uses no petrol while you push the car or the engine is off; the game takes 0.1 litre per tap |
| [Fix: Grip of the parked car](game/car.md#fix-grip-of-the-parked-car) | a tyre change or a weather change while the car is parked no longer leaves a wheel sliding or with a negative grip when you drive off; the game loses the parked car's extra grip on the wheel it updates |
| [Fix: Heavier car uses more fuel](game/car.md#fix-heavier-car-uses-more-fuel) | fixes the game making a heavier car use less fuel: weight now costs range |
| [Fix: Odometer](game/car.md#fix-odometer) 🏆 | fixes the odometer at high total distances (green trophy: It's a Classic) |
| [Fix: Oil mix of a refilled petrol can](game/items.md#fix-oil-mix-of-a-refilled-petrol-can) | a petrol can filled up at the pump loses one mix step per three litres, as the car's tank does; the game takes one step per litre after the first three |
| [Fix: Unpaid oil, petrol, and water usable](game/items.md#fix-unpaid-oil-petrol-and-water-usable) | an oil bottle, petrol can, or water bottle that is not paid for yet cannot be poured into the car; the game lets it, and putting the item back keeps the contents in the car |
| [Fix: Water tank wear warning](game/car.md#fix-water-tank-wear-warning) | a worn water tank shows the orange warning on the digital dash and keeps it; the game turns it back to green |

#### Economy, items, and motel

| Mod | What it does |
|---|---|
| [Fix: Returning home takes no time](game/economy.md#fix-returning-home-takes-no-time) | returning to Berlin from the pause menu lets days pass, half a day per town from Berlin rounded up (Dresden and Czechoslovakia 1, Hungary and Yugoslavia 2, Bulgaria and Turkey 3), so the economy changes follow; the game counts no day |
| [Fix: Basket full after selling](game/items.md#fix-basket-full-after-selling) | a shop basket whose contents were sold at a shop counter takes items again; the game keeps counting it as full until the next load |
| [Fix: Car key kept when getting into the car](game/player.md#fix-car-key-kept-when-getting-into-the-car) | the car key stays in the hand when you sit down or go to bed, also from the second or third hand; the game throws it away from there |
| [Fix: Country trade statistics counted twice](game/economy.md#fix-country-trade-statistics-counted-twice) | the trade statistics of the countries after Germany count the value of a sale once; the game adds it twice |
| [Fix: D-pad left with a gamepad](game/player.md#fix-d-pad-left-with-a-gamepad) | with a gamepad, D-pad left switches the items in your hands the other way round; the game switches them the same way as D-pad right |
| [Fix: Error on a gamepad click with empty hands](game/player.md#fix-error-on-a-gamepad-click-with-empty-hands) | with a gamepad, a click while you hold nothing no longer causes an error each time |
| [Fix: Goods falling behind the shop counter](game/shops.md#fix-goods-falling-behind-the-shop-counter) | an invisible wall along the back of the market counter keeps traded goods on it; the game lets them fall behind it, out of reach |
| [Fix: Goods stuck on the shelf after the reset lever](game/shops.md#fix-goods-stuck-on-the-shelf-after-the-reset-lever) | goods the shop takes out of your hands, by its reset lever or when your money is short, can be taken from the shelf again |
| [Fix: Money after quick purchases](game/economy.md#fix-money-after-quick-purchases) | a payment is taken from the wallet at once, so two quick purchases cannot take it below zero; the game does it only after the wallet note has finished moving (0.75 s) |
| [Fix: Odd digits on notepad and till](game/items.md#fix-odd-digits-on-notepad-and-till) | the notepad, the till, and the price tags show numbers without stray digits, e.g. `0.002` for `0.001999999` and `1.25` for `1.250` |
| [Fix: Shop cash for bulk sales](game/shops.md#fix-shop-cash-for-bulk-sales) | a shop does not pay more for the larger goods in a basket than the cash it has, as it does for small ones; the game checks only the small goods |
| [Fix: Shop gate after paying or returning goods](game/shops.md#fix-shop-gate-after-paying-or-returning-goods) | a shop keeps track of the goods you took and have not paid for correctly when you pay for or return the second one first, so its gate opens only when everything is paid |

#### World, routes, and borders

| Mod | What it does |
|---|---|
| [Fix: Alcohol always banned at the last borders](game/border.md#fix-alcohol-always-banned-at-the-last-borders) | the border into Turkey and the first two borders on the way home ban a good that depends on the economy state, as all other borders do; the game always bans alcohol there |
| [Fix: Bootlegger achievement after a border fine](game/border.md#fix-bootlegger-achievement-after-a-border-fine) 🏆 | the goods a guard has just taken from the car no longer count as smuggled through the border once you have paid the fine (green trophy: Bootlegger) |
| [Fix: Border search checks every slot size](game/border.md#fix-border-search-checks-every-slot-size) | the border's boot search checks every item in the boot and on the roof rack, whatever its size or slot, including the wheel holders and everything in baskets and crates; the game checks only the small slots, so a stolen tyre or repair kit passes |
| [Fix: Crate pick-up after a route change](game/route.md#fix-crate-pick-up-after-a-route-change) | items and crates that stay behind when the route is cleared at night can be picked up again; the game can fail to take them or take another one off its cleanup list |
| [Fix: Economy state 6 never rolled](game/world.md#fix-economy-state-6-never-rolled) | the trip's economy state is rolled from 1 to 6, so the game's complete sixth state of shop stock, prices, banned goods, and newspaper headlines occurs; the game rolls only 1 to 5 |
| [Fix: Error at the border window with empty hands](game/border.md#fix-error-at-the-border-window-with-empty-hands) | clicking the guard's window with empty hands while he waits for the papers or the fine no longer causes an error |
| [Fix: Fine paid during the guard's speech](game/border.md#fix-fine-paid-during-the-guards-speech) | the wallet is not taken while the guard is still speaking about a fine, stolen goods, or banned goods; the game takes it and then never opens the barrier, so passport and wallet are refused and the car stays locked |
| [Fix: Empty crate does not unfold when opened](game/loot.md#fix-empty-crate-does-not-unfold-when-opened) | a crate that holds nothing unfolds once its opening has played, as a crate does once its last item is taken; the game unfolds it only when an item is taken out |
| [Fix: Error in wreck generation](game/loot.md#wrecks-wrecks-hold-every-engine-part-fix-error-in-wreck-generation) | about one wreck in 16 no longer loses its tyres and licence plate to a game error |
| [Fix: Gate stops opening when hit](game/world.md#fix-gate-stops-opening-when-hit) | a gate that is opening keeps opening to the end when the car or an object hits it; the game stops it where it is |
| [Fix: Heavy rain on route 2 and in Turkey](game/route.md#fix-heavy-rain-on-route-2-and-in-turkey) | heavy rain on the second route is real weather and not only the map icon, and the last legs in Turkey no longer leave rolls 96 to 100 without weather |
| [Fix: Invisible wall before Berlin](game/route.md#fix-invisible-wall-before-berlin) | the median at the last roundabout before Berlin on the way home starts where its rail can be seen; the game lets it start about 20 units earlier, invisible, right at the roundabout's exit, where it stops the car or forces it onto the oncoming side |
| [Fix: Motel sign in the wrong language](game/motel.md#fix-motel-sign-in-the-wrong-language) | the motel's price sign is written in the language of its own country; the game writes it in the language of the town the leg came from |
| [Fix: No newspaper in the morning](game/motel.md#fix-no-newspaper-in-the-morning) | after a night at the motel a new newspaper lies in its place, with the headline of the morning; the game loses one that was dropped and keeps the evening's headline on one that was not touched |
| [Fix: No traffic at density Low](game/route.md#fix-no-traffic-at-density-low) | at the AI traffic density Low a road piece in Germany and Hungary gets none or one AI car instead of always none |
| [Fix: Roof rack baskets for the Bootlegger achievement](game/border.md#fix-roof-rack-baskets-for-the-bootlegger-achievement) 🏆 | wine in baskets on the roof rack counts for the Bootlegger achievement, and wine in the boot's baskets counts once; the game counts the boot's baskets twice and never the roof's (green trophy: Bootlegger) |
| [Fix: Roof rack baskets in the border search](game/border.md#fix-roof-rack-baskets-in-the-border-search) | the border search looks into the baskets on the roof rack and counts the baskets in the boot once; the game searches the boot's baskets twice (twice the fine) and never the roof's |
| [Fix: Stuck in the fence at the ford](game/route.md#fix-stuck-in-the-fence-at-the-ford) | the fence along the track to the ford in the CSFR stops you and the car instead of holding you fast |
| [Fix: Unpaid items in baskets in the border search](game/border.md#fix-unpaid-items-in-baskets-in-the-border-search) | the border search takes unpaid items such as oil out of baskets in the boot and on the roof rack, as it does when they lie in the boot; the game checks only trade goods there |

## QoL

### Border

| Mod | What it does |
|---|---|
| [Border fines paid automatically](game/border.md#border-fines-paid-automatically) | the fine is paid when the wallet holds enough, otherwise as in the game |
| [Passport handed over automatically](game/border.md#passport-handed-over-automatically) | the passport goes to the border guard without holding it and clicking |
| [Handbrake released after border control](game/border.md#handbrake-released-after-border-control) | when the border lets the car pass, driving mode starts as with a click on the steering wheel |

### Car

| Mod | What it does |
|---|---|
| [Engine starts when accelerating](game/car.md#engine-starts-when-accelerating) | in the driver's seat with the key inserted, holding accelerate or reverse starts the engine and drives off |
| [Boot and bonnet close when driving off](game/car.md#boot-and-bonnet-close-when-driving-off-doors-close-when-driving-off) | releasing the handbrake closes an open boot and bonnet |
| [Doors close when driving off](game/car.md#boot-and-bonnet-close-when-driving-off-doors-close-when-driving-off) | releasing the handbrake closes the driver's and passenger's door |
| [Horn never breaks](game/car.md#horn-never-breaks) 🏆 | the horn sounds as long as it is held and never burns out (red trophy: Hear me Roar) |
| [Key inserted when getting in](game/car.md#key-inserted-when-getting-in) | sitting down in the driver's seat puts the key into the ignition, without starting the engine |
| [Jack lowers without a tyre](game/car.md#jack-lowers-without-a-tyre) | the jack can be lowered while a tyre of the raised side is off; the car then rests on bricks under the empty hub until the tyre is back |
| [Car can be pushed with the wheels turned](game/car.md#car-can-be-pushed-with-the-wheels-turned) | the car can be pushed at the steering wheel round a corner, forwards and backwards; pushing backwards is as strong as forwards |
| [Cockpit settings are saved](game/car.md#cockpit-settings-are-saved) | the windows, the wing mirror, the rear-view mirror, and both sun visors stay as you left them over night |
| [Laika driver](game/car.md#laika-driver) | a Laika driver sits in the driver's seat while you sit in the car (or only in the view from behind the car), hands in his lap and on the steering wheel while driving |
| [Odometer count improved](game/car.md#odometer-count-improved) | a route adds about its map distance to the odometer |
| [Battery does not drain while the engine runs](game/car.md#battery-does-not-drain-while-the-engine-runs) ⚔ | no drain while the engine runs; not together with Battery does not run down |
| [Paint covers the whole car](game/car.md#paint-covers-the-whole-car) | spraying a body part paints the whole outside, an interior part the whole interior |
| [Radio stays on with the engine off](game/car.md#radio-stays-on-with-the-engine-off) | turning the engine off with the key no longer switches the radio off; it plays until you switch it off or the battery is empty |
| [Oil behaves more realistically](game/car.md#oil-behaves-more-realistically) | the oil in the fuel as in a two-stroke engine: lean goes farthest, rich is strongest, no oil is weakest |
| [Headlights repaired](game/car.md#headlights-repaired) | both headlights light up alike: no glass cap dims the left one, and the right one no longer flickers when switched on |
| [Windows do not crack](game/car.md#windows-do-not-crack) | the windows never show cracks; damage and the car's condition stay as they are |
| [Wiper never sticks](game/car.md#wiper-never-sticks) | the right wiper always sweeps the whole windscreen instead of getting stuck at the bottom now and then |
| [Passenger door never sticks](game/car.md#passenger-door-never-sticks) | the passenger door and its window winder work at every click instead of sticking now and then |

### Controls

| Mod | What it does |
|---|---|
| [Key bindings extended](game/controls.md#key-bindings-extended) | fixed keys for the controls in the driver's seat and a run key; the ignition needs the key |

### Dialogs

| Mod | What it does |
|---|---|
| [Dialogs continue by themselves](game/dialogs.md#dialogs-continue-by-themselves) | a finished dialog line continues by itself after 5 seconds |
| [Dialogs hidden](game/dialogs.md#dialogs-hidden): uncle ⚠, motel reception, motel guests, border guard, shopkeepers, Laika dealer | the speaker's lines are not shown or heard; what they are for (paying, the border, the story) still happens |

### Driving

| Mod | What it does |
|---|---|
| [Slopes brake less](game/driving.md#slopes-brake-less) ⚠ ⚔ | uphill up to half again as much power; flat top speed unchanged; not together with Acceleration boosted |
| [Uphill speed kept at about 30 km/h](game/driving.md#uphill-speed-kept-at-about-30-kmh) ⚠ ⚔ | below 30 km/h up to twice the power uphill; not together with Acceleration boosted |
| [Tipping reduced in fast bends](game/driving.md#tipping-reduced-in-fast-bends) ⚔ | the car rolls over less easily: beyond a lean of 5 degrees against the road it is held back about its long axis; speed, acceleration, and steering unchanged; not together with Car never tips over |
| [Car never tips over](game/driving.md#car-never-tips-over) ⚔ | the car never rolls over in a bend: beyond a lean of 5 degrees against the road it leans no further; not together with Tipping reduced in fast bends |
| [Handbrake does not tip the car](game/driving.md#handbrake-does-not-tip-the-car) | pulling the handbrake at speed no longer tips the car onto its nose: while it stops, it is held level with the road; the stop itself unchanged |

### Game

| Mod | What it does |
|---|---|
| [Game keeps running in the background](game/game.md#game-keeps-running-in-the-background) | the game goes on while another window is in front, instead of standing still |
| [Language selected automatically](game/game.md#language-selected-automatically) | leaves out the flags at the game start and uses the last language or a chosen one; the developer's logo stays until the title screen is loaded |
| [Full screen does not minimise](game/game.md#full-screen-does-not-minimise) | a click on another monitor or window no longer minimises the game: its full screen stays visible behind that window; resolution and video options stay as they are |

### Home

| Mod | What it does |
|---|---|
| [Home storage fills from the back](game/home.md#home-storage-fills-from-the-back) | the boxes of the storage shelves in Berlin are turned by 180 degrees, so new items go to the back first |

### Items

| Mod | What it does |
|---|---|
| [Basket collects](game/items.md#basket-collects) ⚠ | with a basket in a hand and one hand free, a clicked item goes straight into the first basket it fits in |
| [Buy and sell value](game/items.md#buy-and-sell-value) | the notepad of a trade good shows buy and sell value side by side, a car part or tyre both on two lines, also in a shop |
| [Durability with decimals](game/items.md#durability-with-decimals) | the notepad shows the condition of a car part or tyre with one decimal, e.g. `Condition : 73.4/100`, and a repair kit's remaining budget as `remaining: 2.4` |
| [Fuel with decimals](game/items.md#fuel-with-decimals) | the notepad and the Laika catalogue show the litres in a fuel tank with one decimal, e.g. `0.4 / 10`; the game shows 0 below half a litre although the car still runs |
| [Refill petrol from a loose tank](game/items.md#refill-petrol-from-a-loose-tank) | with a loose fuel tank in the hand, a click on the tank in the car pours the petrol over, a litre at a time |
| [Refill water from a loose tank](game/items.md#refill-water-from-a-loose-tank) | with a loose water tank in the hand, a click on the water tank in the car pours the water over, a third of a bottle at a time |
| [Price ratings](game/items.md#price-ratings) | a price rating and the average price for trade goods in the inspector notepad, e.g. `7.30 |   Ø13.75 ⋙` under `Buy:` |
| [Repaired parts gain value](game/items.md#repair-kits-repair-kit-is-never-used-up-repair-kit-restores-fully-tyre-repair-kit-is-never-used-up-tyre-repair-kit-always-repairs-repaired-parts-gain-value) | a repaired part's sell value follows its new condition |

### Laika dealer

| Mod | What it does |
|---|---|
| [Laika shops stock all extras](game/laika-dealer.md#laika-shops-stock-all-extras) | all 7 extras in the Laika catalogue instead of 3 |
| [Extras cannot be bought twice](game/laika-dealer.md#extras-cannot-be-bought-twice) | installed extras and the fitted replacement door are not offered again, and a bought extra leaves the shop at once |
| [Paints and decals: more per shop](game/laika-dealer.md#paints-and-decals-more-per-shop) | 2 paints, 2 pearl paints, and 3 decals in the Laika catalogue instead of 4 offers (the page's maximum) |

### Loot

| Mod | What it does |
|---|---|
| [Crate and wreck markers](game/loot.md#crate-and-wreck-markers) | an arrow marks unopened crates and wrecks that still have parts; it fades with the distance and shows less far in Hard mode |

### Motel

| Mod | What it does |
|---|---|
| [Motel room](game/motel.md#motel-room) | the motel always gives the chosen room (1A, 1B, 2A, 2B, 2C) |
| [Newspaper in every language](game/motel.md#newspaper-in-every-language) ⚠ | the motel's newspaper stays in every language (the game removes it unless English), its headline sized to fit |
| [Motel prices stable per town](game/motel.md#motel-prices-stable-per-town) | each town's motel costs its price of the way out in both directions (Dresden and Sturovo 20 up to Istanbul 40); the game's price follows the town the leg came from |

### Player

| Mod | What it does |
|---|---|
| [Items stay in hand when getting into the car](game/player.md#items-stay-in-hand-when-getting-into-the-car) ⚠ | getting into the car does not drop the items in your hands |
| [Torch](game/player.md#torch) | a key (F) switches a light in your hand on and off when you are on foot |

### Route

| Mod | What it does |
|---|---|
| [Route selected automatically](game/route.md#route-selected-automatically) ⚠ | without a selected route the border, the home gate, and the town gates pick the first one; only on the way out, or both ways |
| [Map closes after route selection](game/route.md#map-closes-after-route-selection) | the travel book closes a moment after you choose a route in it |
| [Autobahn traffic increased](game/route.md#autobahn-traffic-increased) ⚠ | on the roads through Germany the AI traffic density gives more cars per road piece: low 1-3, medium 2-6, high 3-9, max 4-12; can lower the frame rate massively |
| [Routes can be rerolled](game/route.md#routes-can-be-rerolled) | a die in the travel book rolls the three routes anew while none is chosen, also in Berlin and Istanbul |
| [Route info](game/route.md#route-info) | a white text for 6 seconds names the automatically chosen route: length, stop, weather, road |
| [AI cars removed when stuck](game/route.md#ai-cars-removed-when-stuck) | an AI car that stands or barely moves for 30 seconds disappears, also in view, so a car stuck against a wall or in a jam does not block the road for good |

### Shops

| Mod | What it does |
|---|---|
| [Tyres in shops](game/shops.md#tyres-in-shops) | road, wet, and off-road tyres in markets and petrol stations: as the game rolls, at least one per kind, or every place full with one hardness per shop |
| [Petrol cans in shops](game/shops.md#shop-stock) | petrol cans: as the game rolls, at least one, or every place full |
| [Engine repair kits in shops](game/shops.md#shop-stock) | engine repair kits: as the game rolls, at least one, or every place full |
| [Tyre repair kits in shops](game/shops.md#shop-stock) | tyre repair kits: as the game rolls, at least one, or every place full |
| [Water in shops](game/shops.md#shop-stock) | water bottles: as the game rolls, at least one, or every place full |
| [Oil in shops](game/shops.md#shop-stock) | oil cans: as the game rolls, at least one, or every place full |
| [Trade goods in shops](game/shops.md#shop-stock) | the six trade goods of a market, one switch for all: as the game rolls, at least one of each good in stock, or every shelf place full |

### Uncle

| Mod | What it does |
|---|---|
| [Uncle rides along](game/uncle.md#uncle-rides-along) 🏆 | after the story the uncle sits in the passenger seat again; his suitcase there is hidden (orange trophy: the letter achievements while diary stamps are missing) |

### World

| Mod | What it does |
|---|---|
| [Door icons](game/world.md#door-icons) | an exit sign marks every door that can be opened |
| [Town markers](game/world.md#town-markers) | letters mark the motel (H), the Laika dealer (L), and the shop (S) of the town you are in until you are within 15 m |
| [World info](game/world.md#world-info) | region (and the town you are in), economy level, and the current route (length, road, petrol stations, scrapyards, crates, wrecks) at the top left, above the debug messages |
| [Weekdays](game/world.md#weekdays) | the weekday with the day, such as "Monday (Day 1)", at the top right and in the travel book; day 1 is a Monday |

## Economy

### Economy

| Mod | What it does |
|---|---|
| [Money with cents](game/economy.md#money-with-cents) ⚔ | the wallet keeps the cents of every purchase and sale and shows two decimals, instead of rounding each payment to whole units; not together with Money never runs out |
| [Fuel price by economy](game/economy.md#fuel-price-by-economy) | a litre of fuel costs 0.50 to 1.75 by the country and the trip's economy instead of 1.00 everywhere; the price board above the station shows that price, the pump's price wheels and the till show the amount with cents; needs Money with cents |
| [Part prices by economy](game/economy.md#part-prices-by-economy) | the Laika catalogue's parts and extras cost 0.8 to 1.75 times their price by the shop's country and the trip's economy, rounded to whole numbers; paints and decals keep their price; needs Money with cents |
| [Laika fan](game/economy.md#laika-fan) | after the story a fan by the bins next to the Laika shop in Berlin offers to buy the Laika for half the value of its parts (original ones count nothing) and extras; a sale saves, empties the car to a fresh Laika (parts and tyres from the home cabinets, extras gone, door dented, paint reset, cargo lost) and wakes you at home; every sale makes the catalogue's parts and extras dearer by half their price |
| [Trade prices narrower](game/economy.md#trade-prices-narrower) | every buy and sell range of the trade goods keeps its middle 60 % in every country and economy: each end moves a fifth of the range towards the middle; Price ratings rate against the narrowed ranges; needs Money with cents |
| [Economy changes on Mondays](game/economy.md#economy-changes-on-mondays) | the economy level is rolled for a new game and when a Monday begins (day 1, 8, 15, …; always a different level), not at every start at home; a save keeps its level |

## Cheat

### Border

| Mod | What it does |
|---|---|
| [Stolen goods are ignored](game/border.md#stolen-goods-are-ignored) | the border search ignores stolen goods |
| [Fines are nullified](game/border.md#fines-are-nullified) | no driving fines and no fines for found goods |
| [Car search is skipped](game/border.md#car-search-is-skipped) | the border guard never searches the car |

### Car

| Mod | What it does |
|---|---|
| [Car never dirty](game/car.md#car-never-dirty) 🏆 | no dirt from roads, grass, and puddles |
| [Engine does not wear out, Tyres do not wear out](game/car.md#engine-does-not-wear-out-tyres-do-not-wear-out-fuel-and-oil-do-not-deplete-water-does-not-deplete-battery-does-not-run-down) | the parts keep their condition |
| [Fuel and oil do not deplete, water, battery charge](game/car.md#engine-does-not-wear-out-tyres-do-not-wear-out-fuel-and-oil-do-not-deplete-water-does-not-deplete-battery-does-not-run-down) ⚔ 🏆 | fuel, oil mix, water, and battery charge are not used up; battery charge not together with Battery does not drain while the engine runs |

### Driving

| Mod | What it does |
|---|---|
| [Acceleration boosted](game/driving.md#acceleration-boosted) ⚠ ⚔ | the drive torque, forwards and in reverse, and the push by hand times a chosen factor (1.5 to 5); top speeds unchanged; not together with Slopes brake less or Uphill speed kept at about 30 km/h |
| [Car does not tilt in mid-air](game/driving.md#car-does-not-tilt-in-mid-air) | without ground contact the car cannot pitch or roll any further; it keeps the tilt of the take-off |

### Economy

| Mod | What it does |
|---|---|
| [Money never runs out](game/economy.md#money-never-runs-out) ⚔ | the wallet always holds 10000; not together with Money with cents |

### Home

| Mod | What it does |
|---|---|
| [Laika shop in Berlin](game/home.md#laika-shop-in-berlin) | the closed Laika shop next to your home opens, after Turkey or at once |

### Items

| Mod | What it does |
|---|---|
| [Repair kit restores fully](game/items.md#repair-kits-repair-kit-is-never-used-up-repair-kit-restores-fully-tyre-repair-kit-is-never-used-up-tyre-repair-kit-always-repairs-repaired-parts-gain-value) | the repair kit, the tool rack's spanner, and the tyre repair kit repair completely |
| [Tyre repair kit always repairs](game/items.md#repair-kits-repair-kit-is-never-used-up-repair-kit-restores-fully-tyre-repair-kit-is-never-used-up-tyre-repair-kit-always-repairs-repaired-parts-gain-value) | +1 condition on any tyre that is not new, also loose; no early blow-out |
| [Repair kit is never used up](game/items.md#repair-kits-repair-kit-is-never-used-up-repair-kit-restores-fully-tyre-repair-kit-is-never-used-up-tyre-repair-kit-always-repairs-repaired-parts-gain-value), [Tyre repair kit is never used up](game/items.md#repair-kits-repair-kit-is-never-used-up-repair-kit-restores-fully-tyre-repair-kit-is-never-used-up-tyre-repair-kit-always-repairs-repaired-parts-gain-value) | the kits are never used up |
| [Sponge never gets dry](game/items.md#sponge-never-gets-dry-sponge-cleans-with-one-wipe), [Sponge cleans with one wipe](game/items.md#sponge-never-gets-dry-sponge-cleans-with-one-wipe) | the sponge stays clean; one wipe cleans a part |
| [Items in the car weigh nothing](game/items.md#items-in-the-car-weigh-nothing) | items in the car add no weight |

### Loot

| Mod | What it does |
|---|---|
| [Crates always full](game/loot.md#crates-always-full) | boxes and crates along the road are filled with goods to the top |
| [Wrecks hold every engine part](game/loot.md#wrecks-wrecks-hold-every-engine-part-fix-error-in-wreck-generation) | wrecks have every engine part and four tyres |
| [Scrapyard parts](game/loot.md#scrapyard-parts): game, half, all | how many shelf slots of the scrapyard hold a part |

### Motel

| Mod | What it does |
|---|---|
| [Motel guests give money](game/motel.md#motel-guests-give-money): at random, always, never | whether knocking on motel doors gives money |

### Shops

| Mod | What it does |
|---|---|
| [Shops buy every good](game/shops.md#shops-buy-every-good) | shops pay the game's lowest sell value for goods they refuse (broken parts, empty bottles) |

### World

| Mod | What it does |
|---|---|
| [Goods never banned](game/world.md#goods-never-banned) | no trade good is banned at the border |
| [Doors open without a key](game/world.md#doors-open-without-a-key) ⚠ | every lockable door opens without key |
| [Scrapyard gate always works](game/world.md#scrapyard-gate-always-works) | no part of the scrapyard gate is broken or missing |
| [Stolen goods stay](game/world.md#stolen-goods-stay) 🏆 | unpaid goods in the boot and on the roof are never swapped for junk overnight; prevents the achievement Garbage Cannot |
| [Road](game/world.md#road): good, poor, bad | which road qualities can occur when the game rolls a route (all on: the game's roads); one switch per quality under the heading Road, in the order of the game's road code, named "Road: Good" and so on in the in-game menus |
| [Weather](game/world.md#weather): sun, fog, light rain, heavy rain | which weathers can occur when the game rolls a route (all on: the game's weather); one switch per weather under the heading Weather, in the order of the game's weather code, named "Weather: Sun" and so on in the in-game menus |

### One time actions

A button at the end of the tab, not a mod: it changes the save once.

| Mod | What it does |
|---|---|
| [Port to city](one-time-actions.md#port-to-city) ⚠ (button and list) | the save moves once to home or a town of the route; the uncle stays where he was |

## Graphics

### Car

| Mod | What it does |
|---|---|
| [Car particles removed](game/car.md#car-particles-removed) | no dust clouds on dirt roads, no smoke on grass, no tyre smoke when skidding, no exhaust smoke |
| [Camera views](game/car.md#camera-views) ⚠ | in the car, V steps through the driver's view, a view from behind the car, and a bumper view at the front number plate (mouse look held still); the engine sounds as with a window open, a little quieter behind the car |
| [Camera views: instruments](game/car.md#camera-views-instruments) ⚠ | in the views from outside the car, the car's own instruments in the screen's corners: speedometer and fuel gauge, clock, and the digital dash when it is installed (needs Camera views) |

### Decorations

| Mod | What it does |
|---|---|
| [Back seat bundle hidden](game/decorations.md#back-seat-bundle-hidden) | hides the covered bundle on the back seat |

### Route

| Mod | What it does |
|---|---|
| [Route marks on the titles](game/route.md#route-marks-on-the-titles) ⚠ | in the travel book the red circle of the chosen route and the red crosses of the others sit on the route titles instead of beside them |

### World

| Mod | What it does |
|---|---|
| [Time of day fixed](game/world.md#time-of-day-fixed) ⚠ | the clock stops at an hour chosen in the app |
| [View distance doubled](game/world.md#view-distance-doubled) ⚠ | twice the view distance, half the fog |

## Sound

### Home

| Mod | What it does |
|---|---|
| [Alarm clock silent](game/home.md#alarm-clock-silent) | the alarm clock at home does not ring |

### Menu

| Mod | What it does |
|---|---|
| [Main menu Laika revs](game/menu.md#main-menu-laika-revs) | the Laika in the main menu starts its engine and revs it now and then, without driving off |

### Radio

| Mod | What it does |
|---|---|
| [Radio plays your own music](game/radio.md#radio-plays-your-own-music) | the car radio plays your own MP3, WAV, and OGG files from a playlist or a folder, shuffled or in order (set in the app only) |
| [Uncle knows it all](game/radio.md#uncle-knows-it-all) | with your own music, the uncle names artist and title five seconds into each track, while the radio is on and you sit in the car |

### World

| Mod | What it does |
|---|---|
| ??? | Did you hear that? |

## Without a switch

| Addition | What it does |
|---|---|
| [Performance display](game/game.md#performance-display) | F9 shows the versions and the frame rate at the top right, pressed again also memory, system, and place, and a third time hides them |
| [Mini Laika](game/decorations.md#mini-laika) | while the mods are installed, a miniature Laika hangs from the rear-view mirror |
| [Boot sticker](game/decorations.md#boot-sticker) | while any mod is on, a "Powered By Nora's Mods" oval sits on the boot lid, right of the lock; "Cheater Edition" is added while a cheat is on, "Hard Mode" or "Hard+ Mode" while Hard mode is on and no cheat is |
| [Story vignettes](game/decorations.md#story-vignettes) | for every difficulty on which you have finished the uncle's story, a vignette on the windscreen shows how often: N (Normal), H (Hard), H+ (Hard+) |
| [Restart story](game/uncle.md#restart-story) | once the uncle's story is finished, "Restart story" in the pause menu starts it again in Berlin; on Hard and Hard+ every finished story brings points for parts to take along and for permanent upgrades |
| [Mod menu in the pause menu](game/menu.md#mod-menu-in-the-pause-menu) | "Nora's Mods" below Options in the pause menu, and in the title screen's options book, switches the mods while playing, with the app's rules; some changes take effect at the next load |
| [Pause menu layout](game/menu.md#pause-menu-layout) | the pause menu's title sits higher and the buttons of the option and key binding pages lower, inside the black bars, so the pages have more room |

## Testing and limitations

Every game start writes a log file to `%APPDATA%\NorasJalopyMods\logs` with what the mods did and what went wrong; the app writes its own log there too. "Debug messages & logs" adds the mods' debug lines, shows the lines on the screen as well, and adds everything the game logs itself; "More details" adds what repeats while playing, such as the wear and drain ticks (the icon button next to the switch deletes the log files).

Known limitations:

- Key bindings extended: running up the stairs at the beach does not work (running down does).

[Trade good prices](trade-prices.md): price ranges of the six trade goods per country and economy state, derived from the game code.

[Economy states](economy-states.md): the tier of every trade good per country and economy state, and where each good is cheap and where it sells.
