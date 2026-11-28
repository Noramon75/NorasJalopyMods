# Weather

Game behavior behind the mod Weather, derived from the code of game 1.0 (2026-11-27). In game (user, 2026-11-27): "always heavy rain" of the first version works; the four weather switches that replaced it are not checked in game.

## How the game picks the weather

- `RouteGenerator.GetPrecipitation` sets four thresholds `sunChance`, `fogChance`, `lightRainChance`, `heavyRainChance` from the route level and the direction (outbound or home), then rolls the three routes on the map (`GetRoute1` → `GetRoute2` → `GetRoute3`): a roll 0..100 per route; sun if roll ≤ sun, fog up to fog, light rain up to light, heavy rain up to heavy. The result sets the map icon and a weather code (0 sun, 1 fog, 2 light rain, 3 heavy rain).
- The weather is rolled at the game start, on loading a save, after sleeping, and whenever the map changes country; it never changes during a drive.
- `SetWeather` applies it when the drive starts: audio, rain prefab, windows, and which day-night lighting transitions of `DNC_DayNight` are active (sun: 0–3, heavy rain: 4–7, fog and light rain: 8–11). `currentWeatherCondition` then drives grip, tyre wear, puddles, and the uncle's rain remarks.
- Fog is a weather of its own (code 1), not an addition to sun or rain.
- Quirks of the game: the first level never rolls heavy rain; on the last level heavy rain is impossible and rolls of 96–100 match no weather; `GetRoute2` writes heavy rain into the code of route 3 (route 2 keeps the previous code for grip and wear).

## The mod

- One switch per weather (sun, light rain, heavy rain, fog), all on by default; all on is the game's weather. At least one stays on. A switched-off weather is stored as `Weather.NoSun`, `Weather.NoLightRain`, `Weather.NoHeavyRain`, `Weather.NoFog` = 1 in `mods.ini`.
- `Weather.Roll` sets new thresholds before the roll (`WeatherBands` in `src/Shared`): left-out weathers get an empty band, the allowed ones share the 101 rolls in the proportion the game gives them on this level, and the last allowed band ends at 100, so every roll matches. If no allowed weather has a share on this level (for example only heavy rain on the first level), they share the rolls equally.
- Map icons, codes, and visuals agree because `SetWeather` compares with the same thresholds. Grip and tyre wear follow the weather as in the game.
