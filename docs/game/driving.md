# Driving

Mods of the car's driving physics (`src/Game/Driving`): Slopes brake less, Uphill speed kept at about 30 km/h, Tipping reduced in fast bends, Car never tips over, Handbrake does not tip the car, Acceleration boosted, and Car does not tilt in mid-air. Facts are derived from the code and the scene data of game 1.0. These are mods made for driving, as the project rules require; with them off, the game drives as before. The odometer and the ignition are in [car.md](car.md).

## Slopes in the game

- The car is driven by `WheelScriptPC.TorqueControle`: each driven wheel gets a constant motor torque, a multiple of `CarControleScript.maxTorque` (`90 / acceleration × 0.75`, from `CarPerformance`); there is no gearbox and no torque curve. Throttle acts only below the speed limit `topSpeed` (half the engine's top speed value); above it the game brakes lightly.
- Uphill the car's weight pulls back with `mass × g × sin(slope)`, which takes a large part of the small constant drive force, so even small inclines slow the car a lot.

## Slopes brake less

Source: `src/Game/Driving/QolSlopeAssist.cs`, `src/Game/Driving/QolSlopeAssist.Info.cs`, `src/Game/Driving/HelperSlopeBoost.cs`, `src/Game/Driving/HelperSlopeBoost.Rules.cs`; the shared hook is `src/Game/Shared/Hooks/WheelFixedUpdate.cs`.

- Slopes brake less raises the torque the game set for each driven wheel, after the game set it: by `5 × slope`, at most +50 % (from a 10 % slope on), only uphill, with the wheel on the ground, when the game already applies positive torque (throttle, below the speed limit), and not while the car is pushed. On the flat nothing changes, and the speed limit stays the game's. On wet or steep roads the wheels may spin.

- The slope is the height component of the direction the wheel rolls along the ground (`WheelHit.forwardDir`), the way its torque pushes; the car body's own forward axis points sideways. It is smoothed over about one second (each reading counted up to 0.2), and below 2 % nothing happens: the roads read about 1 % even where they look flat (measured). The formulas are `src/Game/Driving/HelperSlopeBoost.Rules.cs`.

## Uphill speed kept at about 30 km/h

Source: `src/Game/Driving/QolMinUphillSpeed.cs`, `src/Game/Driving/QolMinUphillSpeed.Info.cs` with `HelperSlopeBoost`.

- Uphill speed kept at about 30 km/h (`MinUphillSpeed`, its own switch, works with or without Slopes brake less): below 30 km/h on the speedometer (`CarControleScript.currentSpeed`) the torque is raised by `10 × slope`, at most doubled; above it Slopes brake less applies if it is on, otherwise nothing. It helps the car up a climb; whether it really holds 30 km/h depends on the slope and the engine.

## Acceleration boosted

Source: `src/Game/Driving/CheatHighAcceleration.cs`, `src/Game/Driving/CheatHighAcceleration.Patch.cs`, `src/Game/Driving/CheatHighAcceleration.Rules.cs` with `HelperSlopeBoost`.

- Acceleration boosted (cheat, `HighAcceleration`: `game`, or a factor `1.5` to `5` in steps of 0.5; in the app a switch with a list starting at 3, in the in-game menu a slider; the earlier on/off switch, `HighAcceleration=1`, is read as `3`): the torque the game sets is multiplied by the factor, in the same hook, forwards and in reverse. It applies to every torque the game sets, also while a wheel is briefly off the ground (the uphill mods need the ground's slope and stop then); with debug messages on it reports itself once per game start. The game sets positive torque only below its speed limit `topSpeed` and negative torque only above `-maxReverseSpeed` (`WheelScriptPC.TorqueControle`), so both top speeds stay and the engine sound table (`CarControleScript.EngineSound`, indexed by speed) is not overrun. Negative torque while the car still rolls forwards (above 0.5 km/h) is the reverse key braking and stays as in the game. A click on the car pushes it with `AddForce(forward * pushPower)` (`DragRigidbody.Update`; `pushPower` is 500 in the constructor, but the scene data sets 2,000,000, measured in game 1.0); a prefix `CheatHighAcceleration.PushPower(this)` in `DragRigidbody.Start` multiplies that force by the same factor (set when the scene starts). It cannot be combined with the two uphill mods: together with the factor 3 they would give up to 4.5 times the torque uphill.

## Why the uphill mods do not add a physical slope force

- The physical slope force (`mass × 9.81 × slope × wheel radius / driven wheels`) is not added back: the slope reading jumps on every pothole, kerb, or ridge, and that force is many times the game's small constant drive force, so the car would shoot forward on every bump, climb with far too much power, and go faster than the game's engine sound table allows (`IndexOutOfRangeException` in `CarControleScript.EngineSound`).
- `WheelScriptPC.TorqueControle` does not set the torque in every step (handbrake on, nobody driving), so the mods raise only a torque the game set in this step and otherwise put the game's last value back; adding to their own result every step would accumulate.

## Tipping reduced in fast bends

Source: `src/Game/Driving/QolLessTipping.cs`, `src/Game/Driving/QolLessTipping.Info.cs`, `src/Game/Driving/QolLessTipping.Rules.cs`.

- The car's body (`FrameHolder`, mass 2400) has its centre of mass at about (0, -1.52, 1.25) in its own space, below the wheels' centres (-1.11, radius 0.55); there is no anti-roll bar (`Antiroll_Bar` is not on the car), and the springs (9000, damper 100, travel 0.18) rest on their stops under the body's weight. The wheels' sideways friction curve keeps rising past its extremum (extremum 450 at the front and 150 at the rear at slip 5, asymptote 1000 at slip 10, stiffness 1.65), so the harder the car slides sideways, the harder the wheels pull. Steering with the throttle held near top speed (above about 140 km/h with Acceleration boosted) lifts the inner wheels and rolls the car over; steering alone, without throttle, leans it by about 5 degrees.
- Tipping reduced in fast bends (`LessTipping`): a component on the car's rigidbody, attached from `SceneStart.Attach` for every game scene (no patch site of its own) and active while the switch is on, so it applies at once. Each physics step it takes the road's up as the mean ground normal of the wheels that touch it (`WheelCollider.GetGroundHit`), and the car's roll as the angle from it to the car's up about the car's long axis. Up to 5 degrees nothing happens. Beyond, an angular acceleration about the long axis holds the roll back: 60 rad/s² per radian beyond the limit, plus 8 times the roll speed while the car rolls further out, at most 25 rad/s² (`QolLessTippingRules`). A banked road or a slope is not taken for roll. Without ground contact nothing is done, so a car on its side is not turned back up. Speed, acceleration, and steering stay the game's; the car still slides when it is steered too hard.

## Car never tips over

Source: `src/Game/Driving/QolNoTipping.cs`, `src/Game/Driving/QolNoTipping.Info.cs`, `src/Game/Driving/QolNoTipping.Rules.cs`.

- Car never tips over (`NoTipping`): the firm variant of Tipping reduced in fast bends, run by the same component on the car's rigidbody (`QolLessTipping`, attached for every game scene), so it also applies at once; the two cannot be on together. The road's up and the roll are found as there, with the same limit of 5 degrees. Beyond it, each physics step takes out the whole roll speed about the long axis that rolls the car further out (`QolNoTippingRules.OutwardRate`), so the roll cannot grow, and pulls it back towards the limit with 60 rad/s² per radian beyond it, at most 60 rad/s², without Less tipping's damping. Without ground contact nothing is done, so a car already on its side or in the air is left alone. Speed, acceleration, and steering stay the game's; the car still slides when it is steered too hard.

## Handbrake does not tip the car

Source: `src/Game/Driving/QolNoHandbrakeStoppie.cs`, `src/Game/Driving/QolNoHandbrakeStoppie.Info.cs`, `src/Game/Driving/QolNoHandbrakeStoppie.Rules.cs`.

- Leaving driving mode (`CarLogic.DrivingStop`: the handbrake lever, or the engine stopped while driving) sets an infinite brake torque on all four wheels (`WheelScriptPC.HandBrakeOn`) and adds 10000 to their sideways friction, at any speed. The wheels lock at once and the car loses almost all its speed within about 0.1 s; the body then pitches forward on its front wheels and the rear wheels leave the ground for about half a second. The pitch grows with the speed (on flat asphalt about 5 degrees from 63 km/h, 9 from 89 km/h, 13 from 115 km/h), so at the speeds Acceleration boosted reaches the car can go over its nose.
- Handbrake does not tip the car (`NoHandbrakeStoppie`): a component on the car's rigidbody, attached from `SceneStart.Attach` for every game scene (no patch site of its own) and active while the switch is on, so it applies at once. When `CarLogic.isDriving` goes from true to false while the car is at least 10 km/h fast, it holds the car for 2.5 s: each physics step it takes the road's up as the mean ground normal of the wheels that touch it, and the car's pitch against it. The nose may go down by at most 1 degree; within that, the pitch rate is cut to what reaches the limit in one step, beyond it the nose comes back up at 5 rad/s per radian of excess (`QolNoHandbrakeStoppieRules`). Only the turning about the car's right axis changes: the stop, its distance, and the locked wheels stay the game's. A slope is not taken for pitch; without ground contact nothing is done. Below 10 km/h, and for a car that was not in driving mode (pushed, jacked up), nothing happens.

## Car does not tilt in mid-air

Source: `src/Game/Driving/CheatNoAirTilt.cs`, `src/Game/Driving/CheatNoAirTilt.Info.cs`.

- Car does not tilt in mid-air (cheat, `NoAirTilt`): a component on the car's rigidbody (the ancestor of the `CarLogic` object that carries it, `FrameHolder`), attached from `SceneStart.Attach` (no patch site of its own). When none of the `WheelCollider`s below it has been grounded for 3 physics steps, each step keeps only the rigidbody's turning about the world vertical (`angularVelocity` projected on up). The car keeps the tilt it had when it left the ground (it is not turned level) and does not tumble; on the ground nothing changes.
