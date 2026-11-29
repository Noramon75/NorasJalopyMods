# Fixed time of day

Game behavior behind the mod Fixed time of day and its implementation, derived from the code of game 1.0 (2026-11-29). In game (user, test 6, 2026-11-29, game 1.0): the clock stays at the chosen hour and the light fits it, also in other weather.

## How the game runs its clock

- The clock is `DNC_DayNight` in `Assembly-CSharp-firstpass` (not patched by the app). `Update` advances `_timeInSeconds` (a day lasts `dayCycleInMinutes`), derives `timeInHours`, turns the sun by the time, and returns early while `isPaused`.
- Light, sky, and fog change only in transitions (`timeOfDayTransitions`: start hour, duration, target state). While the clock is inside a transition's window, `ApplyCurrentTransition` blends from the light at its start to its target; outside every window the light stays as it is. There are 12 transitions: Night 19h, Sunrise 7h, Day 8h, and Sunset 18h, each in three sets. `RouteGenerator.SetWeather` enables one set when a drive starts: sun 0–3, heavy rain 4–7, fog and light rain 8–11 ([weather.md](weather.md)).
- The game stops the clock itself. After waking it stops at 7:30 (`isMorning`) until the border or the route choice sets `isPaused` false. At 23:00 `LateNight` stops it until the player sleeps. Sleeping sets 5:00 (`BedLogic`). The day counter of the save comes from sleeping; `DNC_DayNight.daysPassed` counts midnights, which the 23:00 stop prevents.
- Other readers of the clock:
  - the `Director` event log time stamps;
  - the camera's bloom (`mainMenu`);
  - `Director.isDay` (6:00 to 18:00), which drives street lights, the headlight logic, and the uncle's remark about headlights in daylight.
  - `Director.DayGo`, `NightGo`, and `LateNightGo` only pass on to `UncleLogic`, whose handlers are empty.

## The mod

- App: a switch with a drop-down list of the 24 full hours (the first mod with two elements, user 2026-11-29). Off is the game's clock (`FixedTime=game` in `mods.ini`); on is the hour from the list (`FixedTime=0` to `23`). The list is usable only while the switch is on and starts at 12:00.
- At the start of the game scene `TimeOfDay.Attach` (called from `ViewDistance.Attach`, the prefix in `RouteGenerator.Start`, so no patch site of its own) adds `FixedTimeDriver` to the `DNC_DayNight` object. The driver:
  - sets `_timeInSeconds` and `timeInHours` to the hour in `Update` and `LateUpdate`;
  - turns the sun and keeps it at its anchor as `DNC_DayNight.Update` does, also while the game's clock is paused.
- Light: once after the start, and whenever the set of enabled transitions changes (weather), the driver picks the last enabled transition that started before the hour and the one before it. It sets them as the game's current transition and source (private fields, by reflection), and lets the game's `ApplyCurrentTransition` blend. With the clock held, the light then stays the same every frame: inside a window the game keeps blending to the same point, outside it the transition ends at its target.
- All readers above see the held hour. At 23:00 the game's late-night stop applies as usual.
