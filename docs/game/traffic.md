# Traffic

How the AI cars of game 1.0 drive, from the code and the scene data of game 1.0. How many cars a road piece gets, and the mods that change it, are in [route.md](route.md#ai-traffic).

## The driver

- The two AI car prefabs (`RouteGenerator.aiCarPrefabs`, scene `level2`) are `YugoAICar` and `LadaAICar`. Each carries `SmartAICar`, a `Rigidbody`, two `AntiRollBar`, an `AudioSource`, a body collider, and the UnityScript `AICar_Script`, which is disabled on both.
- `SmartAICar` is a C# class in `Assembly-CSharp-firstpass.dll`. The app patches only `Assembly-UnityScript.dll`, so its methods take no hooks; its public fields can be set from mod code (`src/Game` references that assembly), for example right after the cars are instantiated in `AICarSpawn.Place`.
- No scene holds `AICarScript`, `AIBrakeSector`, the UnityScript `BrakeZone`, `AICarDetector`, `AIPath`, or `WayPoint`. `AICarRelay` sits on the roundabout pieces but only stores `RouteGenerator.aiDestination1/2`, which nothing reads. No AI code reads the traffic lights; they only fine the player.

## Values

Both prefabs share every `SmartAICar` value, so all AI cars drive alike:

| Field | Value |
|---|---|
| `maxSpeed` | 120 km/h (no engine torque above it) |
| `EngineTorque` | 450 per front wheel (front-wheel drive), times `EngineTorqueCurve`: 1.00 at 1 km/h, 0.75 at 80, 0.51 at 122, 0 at 241 |
| `SteerAngle` / `HighSpeedSteerAngle` | 25° / 35°, the latter above `HighSpeedSteerAngleAtSpeed` 85 km/h; times the steering input of up to 2 |
| `wideRayDistance` / `tightRayDistance` / `longRayDistance` / `sideRayDistance` | 20 / 20 / 30 / 4 |
| `brakeRaycast` / `brakeZone` | 500 / 1000 |
| Rigidbody | mass 1250, angular drag 0.07, discrete collision detection |
| Wheel colliders | suspension 0.3, spring 12000, forward stiffness 0.1, sideways stiffness 0.05 |

They differ only in the body: the Yugo has its `BoxCollider` on the root (layer AICollider), the Lada a child collider (layer AICollider, root on Default); wheel radius 0.75 against 0.85; the two anti-roll values swapped; and each picks one of its own eight chassis meshes at start (`SetChasis`).

## Steering and braking

- Each physics step runs `Engine`, `Navigation`, `FixedRaycasts`, `ShiftGears`, `WheelStiffness`, and `Resetting`.
- `FixedRaycasts` casts seven rays from the car's pivot against the layers Default, AICollider, Obstacles, Grass, and CarMesh: ±25° (wide), ±7° (tight), ±90° (side), and straight ahead (long). A hit on a side steers away from it, more the closer it is (`Lerp` over the ray length; the tight rays weigh twice the wide and side rays); the steering is the sum, clamped to ±2. The straight ray only brakes.
- The cars follow no path or lane: they drive straight and steer away from what their rays hit. The road pieces carry invisible guide colliders on the layer Obstacles (`AICollision`, `AIColliderLeft/Right/Mid`, and others, from over 100 per German piece to a single one per Turkish piece), which keep the cars on the road.
- A vehicle ahead (tag `AICar`, `Player`, or `CarLogic`; the player's car body `Frame` is `CarLogic` on the layer CarMesh) in the straight ray (30) or a tight ray (20) stops the car: brake 1000, no throttle, no steering, a horn on the straight ray. The car waits and does not drive around it.
- From 25 km/h on, the brake is `|steering| × brakeRaycast` plus up to 500 for an obstacle in the straight ray; the throttle stays on. Below 25 km/h the car always accelerates, unless a vehicle stops it.
- `rigidbody.drag` follows the forward acceleration (`Clamp01(acceleration / 50)`). The gears only set the engine sound's pitch.
- `Resetting`: below 5 km/h for 5 s the car reverses (a quarter of the torque, steering inverted) until the straight ray is clear; a car on its side below 5 km/h is set upright.
- Brake zones: triggers tagged `BrakeZone` (five spheres, on the roundabout pieces `Road_Hills_2-1_01` and `Road_Hills_3-1_01`) brake a car above 25 km/h with `brakeZone`. Their roundabout wait (`BrakeLogic.roundabout`) is off in every instance.

## Directions

- A car is put 2 units above a node of `SpawnContinue.trafficAINodes` and faces along it. Half of each piece's nodes face the player's direction of travel, half the oncoming one: 4 of 8 on the German pieces, 2 of 4 on the Turkish, the `HUN_2` pieces, and `HUN_0-2_02`.
- The German pieces are dual carriageways: the two directions lie about 28 units apart with barriers (`OvertakingBarrier`) between them. On the Turkish and Hungarian pieces the lanes are 6 to 10 units apart without a barrier, so oncoming cars come straight at the player's lane.

## Life cycle

- The whole route is built when it is chosen, so all its AI cars exist and drive from then on, far ahead of the player. Nothing pauses the cars of distant pieces.
- A car is removed when its speed is exactly 0 for over 10 s (`removalTimer`), or with its piece (`RouteGenerator.DeleteRoute`); there is no removal by distance. A car that keeps rolling against an obstacle is not removed.
- At start, `SmokeInit` scans every object of the scene (`FindObjectsOfType`) for wheel smoke emitters, so each additional car costs one full scan.
- `DoorLogic` and `WindowLogic` send `VolumeLower` and `VolumeHigher` to the AI cars (`RouteGenerator.aiDrivers`), which `SmartAICar` answers, so the traffic sounds quieter inside the closed car.

## Collisions

- An AI car only plays a crash sound (relative speed above 5); it takes no damage.
- The player's car (`CarCollisions.OnCollisionEnter`) fines any contact with an object tagged `AICar` above 5 m/s with `penaltyFare += 10` (`CarLogic.TrafficLightPenalty`, the same fine as a red light). Above 20 m/s any collision costs condition: relative speed / 25 (/ 50 with the bull bar), taken from the car's condition and split at random over the engine, air filter, carburettor, fuel tank, water tank, ignition coil, and battery.
