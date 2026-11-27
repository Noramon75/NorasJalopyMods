# Weather

Game behavior behind the mod Weather, derived from the code of game 1.0 (2026-11-27); not yet checked in game.

## How the game picks the weather

- `RouteGenerator.GetPrecipitation` sets four thresholds `sunChance`, `fogChance`, `lightRainChance`, `heavyRainChance` from the route level and the direction (outbound or home), then rolls the three routes on the map (`GetRoute1` → `GetRoute2` → `GetRoute3`): a roll 0..100 per route; sun if roll ≤ sun, fog up to fog, light rain up to light, heavy rain up to heavy. The result sets the map icon and a weather code (0 sun, 1 fog, 2 light rain, 3 heavy rain).
- The weather is rolled at the game start, on loading a save, after sleeping, and whenever the map changes country; it never changes during a drive.
- `SetWeather` applies it when the drive starts: audio, rain prefab, windows, and which day-night lighting transitions of `DNC_DayNight` are active (sun: 0–3, heavy rain: 4–7, fog and light rain: 8–11). `currentWeatherCondition` then drives grip, tyre wear, puddles, and the uncle's rain remarks.
- Fog is a weather of its own (code 1), not an addition to sun or rain.
- Quirks of the game: the first level never rolls heavy rain; on the last level heavy rain is impossible and rolls of 96–100 match no weather; `GetRoute2` writes heavy rain into the code of route 3 (route 2 keeps the previous code for grip and wear).

## The mod

Weather.Roll sets the thresholds before the roll: always sun (100, 100, 100, 100), always fog (−1, 100, 100, 100), always light rain (−1, −1, 100, 100), always heavy rain (−1, −1, −1, 100); never fog makes the fog band empty, its share goes to sun. Map icons, codes, and visuals agree because `SetWeather` compares with the same thresholds. Grip and tyre wear follow the weather as in the game.
