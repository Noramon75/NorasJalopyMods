# Route

Mods of the route choice in the travel book (`src/Game/Route`): Automatic route selection, Close map after route selection, Route info, Reroll routes, More traffic on the German Autobahn, Fix: Crate pick-up after a route change, Fix: Heavy rain on route 2 and in Turkey, and Fix: No traffic at density Low. Facts are derived from the code and the scene data of game 1.0. The border control itself is in [border.md](border.md).

## Automatic route selection

Source: `src/Game/Route/QolAutoRoute.cs`, `src/Game/Route/QolAutoRoute.Patch.cs`; at the border through the shared hook `src/Game/Shared/Hooks/BorderOpenGate.cs`.

- Automatic route selection (`AutoRoute`, a three-way switch): `game` (off), `forwards` (only on the way out, away from Berlin: the border and the home gate choose a route only while `RouteGenerator.drivingTowardsHome` is false, and the town's gate, which is the way home, is left to the player, so the mod never turns the direction home), and `both` (out and back, as described below). A `mods.ini` with `AutoRoute=1` is read as `both`, `AutoRoute=0` as `game` (`SettingsMigration`, in the app and the game).
- At the border: prefix on `BorderLogic.OpenGate`. Without a selected route (`RouteGenerator.routeGenerated` false) the first usable map relay of `mapText1..3` (distance above 0, not locked; normally route 1) is chosen with `MapRelay.LockMap()`; because `MapRelay.Update` starts the route only while the map page is open, the work of its `SpawnRoute` coroutine is done at once (`routeChosenLength`, `isMorning = false`, the uncle's `OpenHomeGate`, `SpawnRoute1/2/3`) and `loadRouteGo` is set so it cannot run twice. The original `OpenGate` then opens the gate immediately. Not on the way home from the last country (the map shows no routes there).
  - Gates (also at home and on the way back, within about 10 m of the fence): a prefix on `CarLogic.Update` (`QolAutoRoute.Approach`) checks 4 times per second whether the car is within 30 game units (about 12 m; the player is 4.4 units tall; 10 and 25 too few, 60 too many) of the home gate (`UncleLogic.gateObj`, the object `OpenHomeGate` moves; set by `BedLogic` only when sleeping at home, to `HomeLogic.gateObj`) or of the gate of the town the night was spent in (`Hub_CitySpawn.gateObj` of `RouteGenerator.spawnedHub`, else `startingEnvironment`; the gate `SpawnRouteN` opens on the way back). If `routeGenerated` is false, the player sits in the driver's seat (`QolExtraButtons.InDriverSeat`, so not while paused), the car moves at 2 km/h or more (so getting into the car parked near the home gate chooses nothing), and a usable relay exists, the same choice as at the border is made; when the map book is open (`MapLogic.animatedBook` Animator bool `isBookOpen`), it is closed after the choice the way the game's close keys do (`HelperPickUpKeys.CloseMap`), and the mod never opens it and Route info shows its line. `routeGenerated` is false only from the night's sleep (`BedLogic` calls `DeleteRoute`, and unlocks the relays) until a route is chosen, so arriving at a gate with a route chosen, and driving into the home gate at the end of the way back, do nothing, and the choice cannot repeat. The distance is measured to the gate object's position (its pivot), not to the fence's edge. The town's gate (`Hub_CitySpawn.gateObj`, the courtyard fence in a motel town such as Tarnovo) is the exit towards home: only a route home opens it (`SpawnRouteN` calls `GateOpen` when `drivingTowardsHome`), the way on starts at the border. `BedLogic` sets the direction to onward every morning (and gives the uncle a gate, `UncleLogic.gateObj`, only when sleeping at home), and the player turns it in the map book ("head back", `MapRelay` route 8). Driving up to the town's gate therefore first turns the direction home as that button does (`drivingTowardsHome = true`, the button text `ui_headback_02`, `MapLogic.ChangeMap1`, which rolls the routes home), then chooses the first route. If no route can be chosen right after the turn, the direction is turned back to onward (`drivingTowardsHome = false`, `ui_headback_01`, `MapLogic.ChangeMap2`) and the log says so; otherwise the direction would stay on "head back" and the player's own choice in the map book would spawn a route home. After such a turn back no new turn is tried for 10 seconds. `ChangeMap1`/`ChangeMap2` are the button's page code and switch the route texts and a destination marker on (on the last level `ChangeMap1` shows the three route texts); with the book closed the mod switches them off again as the game's closing code does, otherwise they floated in the car where the pages would be. On the last level (Istanbul) the way on has no routes and the way home has; the mod's check respects that, so the route home is found at Istanbul's gate. The game opens the gate for a route home, and the mod calls `Hub_CitySpawn.GateOpen` once more itself and replaces its 8-second tween with one of 2.5 seconds to the same place (the game's slow tween let the moving car hit the fence and stop the animation). Not at home (route level 0) and not while sitting at a border. With debug messages on, the log says every 2 seconds why no route was chosen (seat, speed, map, or the distances to the gates); the car's speed is read from `CarControleScript`, which sits on the car's root, not on the `CarLogic` object. The route is chosen at the courtyard fence of the town (30 units, gate in 2.5 s). On the way out the game opens no town gate (`GateOpen` is only called when driving towards home), so the town case is certain on the way back; on the way out it fires only if the same conditions hold.
  - The app shows a warning: drive up to a gate slowly, since it only starts to open when the car is within range (about 12 m) and a car that hits it can block it; and where the motel is close to the town gate, driving off from it already brings the car within range, so the route is chosen before the player can pick one or turn around.

## Close map after route selection

Source: `src/Game/Route/QolCloseMapAfterRoute.cs`, `src/Game/Route/QolCloseMapAfterRoute.Info.cs`.

- Close map after route selection (`CloseMapAfterRoute`, QoL > Route): after the player chooses a route in the open travel book, the book closes as with the close key (`HelperPickUpKeys.CloseMap`, the body of `MapLogic.Update`'s closing branch), never opens. A click on a route runs `MapRelay.LockMap` (`routeGenerated`, `mapIsLocked`, `selectedRoute`); `MapRelay.Update` draws the red circle and, when it is complete, sets `loadRouteGo` and starts `SpawnRoute`, which spawns the route 0.1 s later. Both run only while the route text is active, and closing switches the route texts off, so the book closes 1 second after `loadRouteGo`. A component on the `RouteGenerator` object (`MapAutoClose`, attached from `SceneStart.Attach`, no patch site of its own) watches for it; a route seen first with the book closed (an automatic choice) is never acted on, so a book opened later stays open until the next day.

## Route info

Source: `src/Game/Route/QolRouteInfo.cs`, `src/Game/Route/QolRouteInfo.Info.cs`; the texts are built in `src/Shared/InfoStrings.cs`.

- Route info (`RouteInfo`, its own switch, meaningful only together with Automatic route selection; the catalog has no dependency concept, so the description says so): after the automatic choice, `MessageOverlay.AddNote` shows a white text for 6 seconds in the upper centre, independent of the debug switch and without the mod prefix, for example `Route 2: 350 km, scrapyard, light rain, poor road`. From the code of game 1.0; the text works in game without the segment count, the derivations below are not each checked:
  - Length: `MapRelay.distance` is the number of segments (`RouteGenerator.RouteDistances`: `Random.Range(3, 7)`, so 3 to 6); a segment is shown as 70 map km ([car.md](car.md#odometer)).
  - Stop: a route has a stop-off only with more than 3 segments (`GetRoute1..3` set `routeNStopOff` to 0 and the stop point to 0 otherwise). The stop-off object is `stopOffObjects[routeNStopOff]` (`SpawnContinue.SpawnStopOff`); the map shows a fuel icon for either value (`MapLogic.stopOffIcons[0/1]`), and the stop-off's sign (`GerSignageHack`) switches to its scrap mesh when the value is 1. The value 1 comes up in about 1 in 4 rolls. Which object an index is depends on the array (by route level and direction), so Route info identifies the spawned prefab by its scripts, as World info does ([world.md](world.md#world-info)).
  - Weather and road: `SpawnRoute1..3` call `SetRoadConditions` and `SetWeather`, which store the chosen route's codes in `currentRoadCondition` (0 good, 1 poor, 2 bad, as `GetRouteN` assigns them) and `currentWeatherCondition` (0 sun, 1 fog, 2 light rain, 3 heavy rain).

## Reroll routes

Source: `src/Game/Route/QolRerollRoutes.cs`, `src/Game/Route/QolRerollRoutes.Info.cs`; started from `SceneStart` (no patch site of its own).

- Reroll routes (`RerollRoutes`, QoL > Route): a die on the travel book's route page, right of the middle route; a click on it rolls the three routes anew. In the game the only reroll is the direction switch ("head back", `MapRelay` route 8, which calls `MapLogic.ChangeMap1`/`ChangeMap2`); it refuses in Berlin (route level 0, no way back), and in Istanbul (level 6) the way on has no routes to switch from, so there the routes of the morning were final.
- The roll is the game's own `RouteGenerator.RouteDistances` (lengths 3 to 6 segments, then `GetRoadCondition`, `GetPrecipitation`, and `GetRoute1..3`: road, weather, stop-off, the segment lists, and the page's distance texts and weather and road icons). The stop-off icons are set afterwards as `ChangeMap1`/`ChangeMap2` set them (`stopOffIcons[routeNStopOff]` for routes longer than 3 segments, else hidden), and the click plays the page sound of the direction switch. The route lines drawn on the map while the cursor is on a route text are picked by length (`MapRelay.SetRouteToMap`, `SetReturnRouteToMap`, which `BedLogic` calls each morning after its roll): the direction switch leaves the old lines, the die picks them again for the current direction. Nothing else changes; the chosen route is spawned by the game as before.
- The die is shown only while the mod is on, the book is open on its route page (route text 1 active: `MapLogic` switches the route texts off on its other pages, when closing, and in Istanbul on the way on), and no route is chosen (`RouteGenerator.routeGenerated`, set by `MapRelay.LockMap`; the night's `DeleteRoute` clears it). So it is gone once a route is chosen and comes back the next morning.
- It is built and clicked like the route texts: a flat ink drawing of a die's five (a texture made at start, shader `Unlit/Transparent Colored`) in the plane of the route texts, black, white while the cursor is on it (the route texts' hover colours). While the book is open the game frees the cursor and Unity sends `OnMouseEnter`/`OnMouseExit` to the collider under it; a highlighted control acts on the left mouse button or on the two keys `MapRelay.Update` also checks (`mainMenu.assignedInputStrings[16]`, `[17]`). Like the route texts, the die has a trigger collider on the layer `PickUp` with a kinematic rigidbody of its own: the book hangs below the player's camera in the car's hierarchy, and without its own rigidbody the collider would belong to the car's rigidbody (`FrameHolder`), which Unity then sends the mouse messages to.

## Fix: Crate pick-up after a route change

Source: `src/Game/Route/FixRouteCrates.cs`, `src/Game/Route/FixRouteCrates.Patch.cs`.

Game behavior behind the mod Fix: Crate pick-up after a route change (`RouteCratesFix`), from the code of game 1.0.

- Every crate the road spawns (`SpawnContinue`) and every item the player throws or drops (`ObjectPickup.ThrowLogic`) is added to `RouteGenerator.cratesToBeCleanedUp`, and the item keeps its place in the list as `ObjectPickup.isInGarbageCollection` (-1 when it is in none). Picking an item up removes the entry at that index and lowers the index of every later item by one (`RouteGenerator.UpdateGarbageCollection`).
- `RouteGenerator.DeleteRoute` runs at every night (`BedLogic`). It drops the entries that are destroyed and destroys the items farther than 150 units from the player, each with `RemoveAt(k)` in a forward loop: the entry behind a removed one moves to `k` and is skipped, and the items that stay are not renumbered.
- The items that stay (those near the player, and skipped ones) therefore keep indices of the old list. Picking one up removes the entry at its old index: another item's entry, which then no longer gets cleaned up, or, when the index is past the end of the shorter list, throws an `ArgumentOutOfRangeException` at the start of the pick-up coroutine, so the item cannot be picked up.
- With the fix, `FixRouteCrates.AfterDelete` (postfix of `DeleteRoute`) removes the destroyed entries from the list and sets every remaining item's `isInGarbageCollection` to its index.

## Fix: Heavy rain on route 2 and in Turkey

Source: `src/Game/Route/FixRouteWeather.cs`, `src/Game/Route/FixRouteWeather.Patch.cs`.

Game behavior behind the mod Fix: Heavy rain on route 2 and in Turkey (`RouteWeatherFix`), from the code of game 1.0.

- `RouteGenerator` rolls a weather per route (0 to 100) against four rising thresholds (`sunChance`, `fogChance`, `lightRainChance`, `heavyRainChance`) and stores a code (0 sun, 1 fog, 2 light rain, 3 heavy rain) in `route1WeatherCode`, `route2WeatherCode`, and `route3WeatherCode`; the weather of the route taken comes from its code, and the map shows the icon.
- In `GetRoute2` the heavy rain branch sets the map icon of route 2 but writes the code 3 into `route3WeatherCode` (route 3's own roll normally overwrites it right after). Route 2's code keeps its value from an earlier roll, so the weather on that route differs from the icon the map showed.
- On the last legs in Turkey (route level 5 outbound, 6 homebound) `GetPrecipitation` sets `heavyRainChance` to 10, below `lightRainChance` 95: heavy rain is then impossible and the rolls 96 to 100 match no branch, so icon and code keep their earlier values. The other legs use 100 or 101.
- With the fix `GetRoute2` writes the heavy rain code into `route2WeatherCode` (`FixRouteWeather.Route2Own` selects the branch), and the two assignments of 10 go through `FixRouteWeather.HeavyRain`, which gives 100: rolls 96 to 100 are heavy rain on those legs. Weather (the cheat) replaces the thresholds after this and is not affected.

## AI traffic

Source: `src/Game/Shared/Hooks/AICarSpawn.cs`, `src/Game/Shared/Hooks/AICarSpawn.Patch.cs`, `src/Game/Shared/Hooks/AICarSpawn.Rules.cs`; the switches in `src/Game/Route/FixLowTraffic.cs` and `src/Game/Route/QolAutobahnTraffic.cs`.

Game behavior, derived from the code and the scene data of game 1.0:

- `SpawnContinue.Start` calls `SpawnAICars` on every road piece when `RouteGenerator.aiCarPrefabs` has a prefab. It reads the title menu's AI traffic density (`MainMenuBook.aiTrafficDensitySetting`, saved as ES2 `aiCount`, 0 off to 4 max; the graphics quality presets set it to 2, 1, or 0) and rolls a count by route level and direction. `Random.Range(int, int)` leaves out its upper bound:

  | Density | Germany, Czechoslovakia, Hungary | Turkey |
  |---|---|---|
  | 0 | 0 | 0 |
  | 1 | `Range(0, 1)`: always 0 | `Range(1, 2)`: 1 |
  | 2 | `Range(0, 3)`: 0 to 2 | `Range(2, 4)`: 2 to 3 |
  | 3 | `Range(2, 4)`: 2 to 3 | `Range(3, 4)`: 3 |
  | 4 | 4 | 4 |
  | not saved | `Range(2, 4)`: 2 to 3 | `Range(2, 4)`: 2 to 3 |

  Germany is outbound route level 0 and homebound 1, Czechoslovakia 1 and 2, Hungary 2 and 3, Turkey 5 and 6. Yugoslavia and Bulgaria have no branch: no AI cars at any density.
- Each car takes a random prefab and a random free node of `SpawnContinue.trafficAINodes`, becomes the node's child 2 units above it, faces along it, and the node leaves the list; so a piece gets at most as many cars as nodes. The German pieces have 8 nodes, the Hungarian `HUN_2` pieces and the Turkish ones 4, the other pieces none (so Czechoslovakia gets no AI cars either). The AI cars steer by raycasts (`AICar_Script.FixedRaycasts`); their waypoint code is never called.

### Fix: No traffic at density Low

- Fix: No traffic at density Low (`LowTrafficFix`, Stability & Fix > World): at density 1 on the legs where the game rolls `Range(0, 1)`, `AICarSpawn` rolls `Range(0, 2)`: none or one car per piece. Turkey and the other densities stay as the game rolls them.

### More traffic on the German Autobahn

- More traffic on the German Autobahn (`AutobahnTraffic`, QoL > Route): on the German legs density d gives d to 3 × d cars per piece (`Random.Range(d, 3d + 1)`; 0, 1-3, 2-6, 3-9, 4-12; no saved density counts as 2). Beyond the 8 nodes, further rounds put one more car on each node, 30 units behind the previous one in the node's lane (the node's local −z). It takes precedence over the fix on the German legs.
