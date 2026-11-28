# Info text

The mod Info text (`InfoText`, Quality of Life, category Information) shows the country and the economy level at the top right of the screen in the game scene (`Scn2_CheckpointBravo`, not the main menu), user request 2026-11-28. Derived from the code of game 1.0; not yet checked in game.

```
Region: Hungary
Economy: 4
```

- Region: `Store.SetValues` derives the country code from `RouteGenerator.routeLevel`: the level itself on the way out, the level minus 1 on the way home (`drivingTowardsHome`; also `wakeUpInTown` for a motel). 0 Germany, 1 Czechoslovakia, 2 Hungary, 3 Yugoslavia, 4 Bulgaria, 5 Turkey. The mod uses the same rule and keeps the result in 0 to 5 (at the last border the game counts one level further). Not checked: the value inside a border town (`Hub_CitySpawn.countryHUBCode` is what the shops there use).
- Economy: `RouteGenerator.economyState`, one value for the whole trip, `Random.Range(1, 6)`, so 1 to 5 (`GenerateMarketEconomies`). `RouteGenerator.Start` (every start of the game scene) loads the saved value when there is one and the route level is above 0, otherwise it rolls: so a new game (`MainMenuClickers` deletes the key) and every start at home (route level 0, including loading a save made at home) give a new value, while on the road it stays, also across loading and borders. It is saved with the game (`mainMenu.SaveData`, for example when sleeping). It selects the table of tiers per trade good in `Store.Set<Country>Values`: which good is not stocked, scarce and dear, or plentiful and cheap in the shops and petrol stations of the country ([trade-prices.md](trade-prices.md)). The code gives no ranking of the levels, so the app's "?" help makes no claim about better or worse.
- Debug messages (yellow): with the mod on they are drawn below these lines at the top right, right-aligned; with it off they stay at the top left. The overlay (`MessageOverlay`) exists without any message: `InfoText.Attach()` creates it at the start of the game scene, from the prefix on `RouteGenerator.Start` that Longer view distance already uses. The lines are read from the Director's `RouteGenerator` every frame (found by tag, searched once per second until it exists).
