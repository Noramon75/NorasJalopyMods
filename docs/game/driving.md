# Driving

Mods of the car's driving physics (`src/Game/Driving`): Less slope braking, Minimum uphill speed, High acceleration, and No tilt in mid-air. Facts are derived from the code and the scene data of game 1.0. These are mods made for driving, as the project rules require; with them off, the game drives as before. The odometer and the ignition are in [car.md](car.md).

## Slopes in the game

- The car is driven by `WheelScriptPC.TorqueControle`: each driven wheel gets a constant motor torque, a multiple of `CarControleScript.maxTorque` (`90 / acceleration × 0.75`, from `CarPerformance`); there is no gearbox and no torque curve. Throttle acts only below the speed limit `topSpeed` (half the engine's top speed value); above it the game brakes lightly.
- Uphill the car's weight pulls back with `mass × g × sin(slope)`, which takes a large part of the small constant drive force, so even small inclines slow the car a lot.

## Less slope braking

Source: `src/Game/Driving/QolSlopeAssist.cs`, `src/Game/Driving/QolSlopeAssist.Info.cs`, `src/Game/Driving/HelperSlopeBoost.cs`, `src/Game/Driving/HelperSlopeBoost.Rules.cs`; the shared hook is `src/Game/Shared/Hooks/WheelFixedUpdate.cs`.

- Less slope braking raises the torque the game set for each driven wheel, after the game set it: by `5 × slope`, at most +50 % (from a 10 % slope on), only uphill, with the wheel on the ground, when the game already applies positive torque (throttle, below the speed limit), and not while the car is pushed. On the flat nothing changes, and the speed limit stays the game's. On wet or steep roads the wheels may spin.

- The slope is the height component of the direction the wheel rolls along the ground (`WheelHit.forwardDir`), the way its torque pushes; the car body's own forward axis points sideways. It is smoothed over about one second (each reading counted up to 0.2), and below 2 % nothing happens: the roads read about 1 % even where they look flat (measured). The formulas are `src/Game/Driving/HelperSlopeBoost.Rules.cs`.

## Minimum uphill speed

Source: `src/Game/Driving/QolMinUphillSpeed.cs`, `src/Game/Driving/QolMinUphillSpeed.Info.cs` with `HelperSlopeBoost`.

- Minimum uphill speed (`MinUphillSpeed`, its own switch, works with or without Less slope braking): below 30 km/h on the speedometer (`CarControleScript.currentSpeed`) the torque is raised by `10 × slope`, at most doubled; above it Less slope braking applies if it is on, otherwise nothing. It helps the car up a climb; whether it really holds 30 km/h depends on the slope and the engine.

## High acceleration

Source: `src/Game/Driving/CheatHighAcceleration.cs`, `src/Game/Driving/CheatHighAcceleration.Patch.cs`, `src/Game/Driving/CheatHighAcceleration.Rules.cs` with `HelperSlopeBoost`.

- High acceleration (cheat, `HighAcceleration`: `game`, or a factor `1.5` to `5` in steps of 0.5; in the app a switch with a list starting at 3, in the in-game menu a slider; the earlier on/off switch, `HighAcceleration=1`, is read as `3`): the torque the game sets is multiplied by the factor, in the same hook, forwards and in reverse. It applies to every torque the game sets, also while a wheel is briefly off the ground (the uphill mods need the ground's slope and stop then); with debug messages on it reports itself once per game start. The game sets positive torque only below its speed limit `topSpeed` and negative torque only above `-maxReverseSpeed` (`WheelScriptPC.TorqueControle`), so both top speeds stay and the engine sound table (`CarControleScript.EngineSound`, indexed by speed) is not overrun. Negative torque while the car still rolls forwards (above 0.5 km/h) is the reverse key braking and stays as in the game. A click on the car pushes it with `AddForce(forward * pushPower)` (`DragRigidbody.Update`; `pushPower` is 500 in the constructor, but the scene data sets 2,000,000, measured in game 1.0); a prefix `CheatHighAcceleration.PushPower(this)` in `DragRigidbody.Start` multiplies that force by the same factor (set when the scene starts). It cannot be combined with the two uphill mods: together with the factor 3 they would give up to 4.5 times the torque uphill.

## Why the uphill mods do not add a physical slope force

- The physical slope force (`mass × 9.81 × slope × wheel radius / driven wheels`) is not added back: the slope reading jumps on every pothole, kerb, or ridge, and that force is many times the game's small constant drive force, so the car would shoot forward on every bump, climb with far too much power, and go faster than the game's engine sound table allows (`IndexOutOfRangeException` in `CarControleScript.EngineSound`).
- `WheelScriptPC.TorqueControle` does not set the torque in every step (handbrake on, nobody driving), so the mods raise only a torque the game set in this step and otherwise put the game's last value back; adding to their own result every step would accumulate.

## No tilt in mid-air

Source: `src/Game/Driving/CheatNoAirTilt.cs`, `src/Game/Driving/CheatNoAirTilt.Info.cs`.

- No tilt in mid-air (cheat, `NoAirTilt`): a component on the car's rigidbody (the ancestor of the `CarLogic` object that carries it, `FrameHolder`), attached from `SceneStart.Attach` (no patch site of its own). When none of the `WheelCollider`s below it has been grounded for 3 physics steps, each step keeps only the rigidbody's turning about the world vertical (`angularVelocity` projected on up). The car keeps the tilt it had when it left the ground (it is not turned level) and does not tumble; on the ground nothing changes.
