# World info

The mod World info (`InfoText`, the key of its former name "Info text", so existing settings stay valid; Quality of Life, category Information) shows the country, the economy level, and the current route at the top left of the screen (left, not right) in the game scene (`Scn2_CheckpointBravo`, not the main menu). Derived from the code and the prefab data of game 1.0. Checked in game: Region and Economy show at the top left and the region after the fix. The route lines are not yet checked in game.

```
Region: Hungary
Economy: 4
Route: 350 km, poor road
Fuel stations: 0
Scrapyards: 1
Crates: 3 + 1
Wrecks: 1
```

## Region and economy

- Region: the game counts `RouteGenerator.routeLevel` up when the player sleeps in a town on the way out (`BedLogic`), so it names the destination of the next leg, and that leg starts with the border at the town's exit. The mod therefore shows country `routeLevel - 1` until the border of the leg is crossed and `routeLevel` afterwards; the crossing is noted when a border gate opens with a route chosen (`BorderLogic.OpenGate`, the prefix of Automatic route selection, `InfoText.Crossed`), and a new level or direction resets it (in Tarnovo it showed the destination, Turkey; ok after the change). On the way home it shows `routeLevel - 1`, as `Store.SetValues` prices the shops; not checked in game. After loading a save the crossing is not known, so on a leg loaded after its border the previous country shows until the next border. Codes: 0 Germany, 1 Czechoslovakia, 2 Hungary, 3 Yugoslavia, 4 Bulgaria, 5 Turkey.
- Economy: `RouteGenerator.economyState`, one value for the whole trip, `Random.Range(1, 6)`, so 1 to 5 (`GenerateMarketEconomies`). `RouteGenerator.Start` (every start of the game scene) loads the saved value when there is one and the route level is above 0, otherwise it rolls: so a new game (`MainMenuClickers` deletes the key) and every start at home (route level 0, including loading a save made at home) give a new value, while on the road it stays, also across loading and borders. It is saved with the game (`mainMenu.SaveData`, for example when sleeping). It selects the table of tiers per trade good in `Store.Set<Country>Values`: which good is not stocked, scarce and dear, or plentiful and cheap in the shops and petrol stations of the country ([trade-prices.md](trade-prices.md)). The code gives no ranking of the levels, so the app's "?" help makes no claim about better or worse.

## Route lines

A leg is the drive from one town (or home) to the next, chosen on the map page of the travel book (or by Automatic route selection, [border-and-money.md](border-and-money.md#border-automation)).

- When a route is known: `RouteGenerator.routeGenerated` is false from the night's sleep (`BedLogic` calls `DeleteRoute`) and at every start of the game scene, also after loading a save (a new `RouteGenerator` starts with it false), until a route is chosen. In that time (at home, in town, before the choice) every route line shows a dash (`–`), so the block keeps its height. The map's `MapRelay.LockMap` sets `routeGenerated` before the route spawns (the spawn waits for the map's circle animation, `MapRelay.SpawnRoute`), so the mod waits for the road segments themselves: the leg counts as spawned at the first refresh that finds a road segment (`SpawnContinue`) that was not there while no route was chosen, and the lines show the route from the refresh after that.
- The whole leg spawns at once: `SpawnRoute1..3` place the first segment, and each segment's `SpawnContinue.Start` instantiates the next one (`ContinueRoute1..3`, counting `routeAmmo` up to `routeChosenLength`) and finally the destination town. In the same `Start` each segment rolls its crates and its wreck. So the counts below are totals of the whole leg, known a few frames after the route spawns; nothing of the leg spawns later while driving.
- Route: `routeChosenLength` (from `MapRelay.distance`, 3 to 6 segments) times 70 map km, as the map book shows it, and the road condition `currentRoadCondition` that `SetRoadConditions` copies from the chosen route (0 good road, 1 poor road, 2 bad road; the map's road icon). The segments switch their road surface by it (`SpawnContinue.Start`, `roadConditions`). The weather is not shown; the player sees it.
- Fuel stations and Scrapyards: a leg has at most one stop-off, only with more than 3 segments (`GetRoute1..3`); `routeNStopOff` of the chosen route picks `stopOffObjectsN[0]`, a petrol station (`PetrolStation`, `PetrolStation_CSFR`, …, each with a `Store`), or `[1]`, the `ScrapYard` (`SpawnContinue.SpawnStopOff`), as in Route info. The destination towns have no petrol station of their own (`Hub_CitySpawn.petrolStation` is never used), so each line is 0 or 1.
- Crates: `SpawnContinue.SpawnCrates` places 0 to 2 crates per segment (0 to 4 at route level 1 on the way out and route level 2 on the way home) on the segment's crate nodes, each a random entry of `RouteGenerator.cratePrefabs`: three cardboard boxes with `BoxLogic` and three wooden boxes with `padLock`, the locked crates. The line shows normal + locked.
- Wrecks: `SpawnContinue.Start` spawns a wreck (`abandonCar`) on a segment with wreck nodes when a roll of 0 to 100 is at most `abandonCarSpawnChance` (10, so about 11 %) while `abandonCarSpawnAmmo` is above 0; it starts at 2 and `BedLogic` resets it every night, so a leg has at most 2 wrecks.
- Counting: while no route is chosen the mod notes the instance IDs of every `BoxLogic`, `padLock`, `abandonCar`, and `SpawnContinue` in the scene (crates in the boot, at home, or left from the last leg). From the spawn of the leg on it counts those not noted, once per second for 10 seconds, and keeps the largest count. The counts are the leg's totals: opening, taking, or emptying a crate or wreck does not change them. Only reading; world generation and the rolls are untouched. Not excluded: a crate that a destination prefab brings itself, which only the home's starting area has (one cardboard box), so the last leg home counts it.

## Display

- Debug messages (yellow): at the top left as always; with the mod on they start below these lines. The corner shows the newest 10 messages. The overlay (`MessageOverlay`) exists without any message: `InfoText.Attach()` creates it at the start of the game scene, from the prefix on `RouteGenerator.Start` that Longer view distance already uses. The lines are rebuilt once per second from the Director's `RouteGenerator` (found by tag).
