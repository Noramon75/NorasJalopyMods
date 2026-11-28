# Driving and odometer

Game behavior behind the mods Less slope braking, Minimum uphill speed, Map distance on odometer, and Odometer fix, derived from the code of game 1.0 (2026-11-28). Not yet checked in game. These are mods made for driving and the odometer, as the project rules require; with them off, the game drives and counts as before.

## Slopes

- The car is driven by `WheelScriptPC.TorqueControle`: each driven wheel gets a constant motor torque, a multiple of `CarControleScript.maxTorque` (`90 / acceleration × 0.75`, from `CarPerformance`); there is no gearbox and no torque curve. Throttle acts only below the speed limit `topSpeed` (half the engine's top speed value); above it the game brakes lightly.
- Uphill the car's weight pulls back with `mass × g × sin(slope)`, which takes a large part of the small constant drive force, so even small inclines slow the car a lot.
- Less slope braking adds `0.7 × mass × 9.81 × sin(slope) × wheel radius / driven wheels` to the torque of each driven wheel, after the game set it: only uphill (slope counted up to 0.35), with the wheel on the ground, when the game already applies positive torque (throttle, below the speed limit), and not while the car is pushed. On the flat nothing changes, and the speed limit stays the game's. On wet or steep roads the wheels may spin; the strength is a first value; in game (user, 2026-11-28) it works better than without, and the car still drops to about 20 km/h on long climbs.
- Minimum uphill speed (`MinUphillSpeed`, its own switch, works with or without Less slope braking): below 30 km/h on the speedometer (`CarControleScript.currentSpeed`) the slope force is added back completely (`1.0 × mass × 9.81 × sin(slope) × radius / driven wheels`, slope counted up to 0.6), so uphill the car accelerates as on the flat up to 30 km/h; above it Less slope braking applies if it is on, otherwise nothing.

## Odometer

- `CarControleScript.CalculateOdometer` adds the distance the car moved each frame (while the wheels turn) to the float `totalDistance`; `CarLogic.UpdateOdometer` shows `Round(totalDistance / 32)`, checked every 32 units. The value is saved as `odometerTotalDistance`.
- A route segment is about 1000 units, which the map shows as 70 km and the odometer counts as about 31 km plus the bends (user, 2026-11-28: a 210 km route added about 120 km).
- Map distance on odometer divides by 22 instead of 32, calibrated in game (user, 2026-11-28): with 18.3, the route Dresden to Sturovo (350 map km) added 420; roads are not straight and segments differ, so it stays an estimate. The saved distance stays the real one, so the mod can be switched off again; it makes the driving achievements come sooner. The odometer still steps by 1, so the exact 999,999 of the achievement "It's a Classic" is not skipped.
- A float keeps 24 bits: above 8,388,608 units (262,144 on the odometer) a frame step below half a unit is lost, above 16,777,216 (524,288) a step below one unit, so at normal frame rates the odometer stops and 999,999 is out of reach. Odometer fix keeps the sum in a double (`Odometer.Add`) and writes it into the game's float, which is saved as before; after loading, the double starts from the saved float (at most two units lost per load).
