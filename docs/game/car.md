# Car

Mods of the player's car (`src/Game/Car`): wear and consumption, dirt, the odometer, the ignition, closing parts when driving off, the key, the cockpit settings, the jack, paint, the Laika driver, the camera views, the headlights, the right wiper, the passenger door, Fix: Removed tyres in the save, Fix: Flickering lights option for the headlight, Fix: Original carburettor in the save, Fix: Water tank wear warning, Fix: Error with a flat battery, Fix: Error when pulling the running engine, Fix: Error when closing the bonnet without an engine, Fix: Fuel taken while pushing or with the engine off, Fix: Grip of the parked car, Fix: Fuel leak of a broken tank, Fix: Error when releasing the pump at the car, Fix: Oil stays in an empty tank, and Fix: Tyres cannot be cleaned. Facts are derived from the code and the scene data of game 1.0.

## Engine does not wear out, Tyres do not wear out, Fuel and oil do not deplete, Water does not deplete, Battery does not run down

Source: `src/Game/Car/CheatNoWearAndDrain.cs`, `src/Game/Car/CheatNoWearAndDrain.Patch.cs (the sites and their categories)`; the shared hook is `src/Game/Shared/Hooks/WearSites.cs`.

Stops consumption and wear: fuel, water, fuel-oil mix, battery charge, and part condition stay at their current level.

The mod is split by what is kept, using the sites and their categories (`src/Game/Car/CheatNoWearAndDrain.Patch.cs`):

| Mod | Category | What wears or drains (game 1.0 code) | Sites |
|---|---|---|---|
| Engine does not wear out | Parts | engine block, carburettor, air filter: driving wear in their `…DurabilityLossCalc` (also while reversing); collisions in `CarCollisions.ApplyDamage` for engine block, air filter, carburettor, fuel tank, water tank, ignition coil, and battery (the battery's condition, not its charge). Fuel tank, water tank, ignition coil, and battery wear only in collisions. A collision also lowers the car's total condition `CarPerformance.carCondition` directly in `CarCollisions.OnCollisionEnter`; this site is kept too, so a crash leaves the condition (the base of the window cracks, see [Windows do not crack](#windows-do-not-crack)) unchanged. | 14 |
| Tyres do not wear out | Tyres | `TyreDurabilityLossCalc`, skidding, potholes | 45 |
| Fuel and oil do not deplete | FuelAndOil | fuel use, the fuel-oil mix, fuel leaks | 13 |
| Water does not deplete | Water | the water tank: washer spray (`CarLogic.WaterSpray`) and leaks; the game has no radiator or coolant | 2 |
| Battery does not run down | Battery | battery charge: radio, wipers, lights, ceiling light with the engine off, horn, cranking | 10 |

The quality-of-life mod "Battery does not drain while the engine runs" uses the battery sites too and cannot be combined with Battery does not run down. Not covered: `Shop.ReturnAllToShelf` subtracts the fuel used during a shop's test drive (left as it is).

[Hard mode](world.md#hard-mode) scales the same sites: for a category whose mod is off, every amount that lowers the value is multiplied by 1.10 (Hard) or 1.25 (Hard+), through `BigHardMode.WearFactor`; the fuel-oil mix is a state and stays as it is. The mods of this section are locked in Hard mode.

### What it does not touch

All the sites store into `EngineComponent` consumption fields only: `condition`, `charge`, `currentFuelAmount`, `fuelMix`, `fuelTillOilDown`, and `currentWaterCharges`. The day-night clock is `DNC_DayNight` in `Assembly-CSharp.dll`, which the patcher does not change. In game 1.0 the clock stops at 7:30 in the morning (`isMorning`, `isPaused`) until a new route is started (`RouteGenerator.SetWeather`) or a border gate opens (`BorderLogic.OpenGate`); the day counter grows when the player sleeps (`BedLogic`) or the running clock passes midnight.

## Battery does not drain while the engine runs

Source: `src/Game/Car/QolBatteryWhileEngineRuns.cs`, `src/Game/Car/QolBatteryWhileEngineRuns.Info.cs`.

- Battery: the charge drains with the engine off through radio, wipers, lights, and ceiling light (`CarLogic.Update`, 0.025 per second each) and while cranking (`IgnitionLogic.Update`); the horn drains always (`CarHorn.Update`). Nothing charges the battery. Battery does not drain while the engine runs therefore stops the horn drain while the engine runs; it is not combinable with Battery does not run down, which stops every drain.

## Horn never breaks

Source: `src/Game/Car/QolHornNeverBreaks.cs`, `src/Game/Car/QolHornNeverBreaks.Info.cs`, `src/Game/Car/QolHornNeverBreaks.Patch.cs`.

- Game 1.0: `CarHorn.Update` adds the frame time to `timeOn` while the horn sounds; at 15 seconds it calls `BreakHorn`, which sets `isDead` (from then on `Trigger` plays only `hornDeadAudio`) and sends `HornDead` to the Steam object, which unlocks the achievement "Hear me Roar" ("Use the horn till it burns out"). `isDead` is not saved: a broken horn works again after the next load.
- The mod: the constant 15 of that check goes through `QolHornNeverBreaks.BreakSeconds`, which returns infinity while the mod is on, so `BreakHorn` is never called and the horn sounds as long as it is held. Off, it returns the 15 unchanged. The horn's battery drain stays (Battery does not drain while the engine runs and Battery does not run down cover it). Red trophy: the mod prevents "Hear me Roar".

## Headlights repaired

Source: `src/Game/Car/QolHeadlightRepair.cs`, `src/Game/Car/QolHeadlightRepair.Rules.cs`, `src/Game/Car/QolHeadlightRepair.Info.cs`, `src/Game/Car/QolHeadlightRepair.Patch.cs`.

- Game 1.0: both headlight lenses (`CarLogic.frontLHeadlight` and `frontRHeadlight`, mesh `FR_HeadLight_001`) get the glowing material `Glass_LightOn` when the headlights, the hazard lights, or an indicator switch them on. The object that holds the four light sources (`FR_LightCap`, the parent of `LFlight`, `RFLight`, `LRLight`, `RRLight`) also has a mesh of its own: a half-transparent glass cap (`TestMat_Glass_Diamond`) in front of the left lens only, so the left headlight looks grey while the right one glows.
- Each switch-on (`CarLogic.HeadLightOn`) also flickers the right front light for a random 0 to 4 s ([Fix: Flickering lights option for the headlight](#fix-flickering-lights-option-for-the-headlight)).
- The mod: a component on the car (`HeadlightRepairer`, started from `SceneStart`, before the Mini Laika copies the car) hides the cap's renderer while the mod is on and shows it again when it is switched off; the light sources below it stay. Both lenses then look alike, and the game's lights as well as the indicators of [Key bindings extended](controls.md#indicators) still light each lens on its own side.
- The flicker: in `CarLogic.FlickerLight`, the value of `randomizer` (0 switches the light off) goes through `QolHeadlightRepair.Flicker`, which returns 1 while the mod is on, so the light comes on once and stays on, whatever the game's option against flickering lights says. The game still draws its random numbers.

## Wiper never sticks

Source: `src/Game/Car/QolWipersNeverStick.cs`, `src/Game/Car/QolWipersNeverStick.Info.cs`, `src/Game/Car/QolWipersNeverStick.Patch.cs`.

- Game 1.0: the right wiper (`R_WindowWiper`) has `WiperLogic.isBroken` set and `brokenDoorFailChance` 0.8; the left one does not. Before each stroke `WiperLogic.WiperUp` (and, during a washer spray, `WaterWipe` for each of its three strokes) checks `isBroken && !(Random.value < brokenDoorFailChance)`. When that holds, about one stroke in five, the wiper swings only to `rotations[2]`, about 10 degrees above its rest, with an elastic easing instead of the full sweep of about 140 degrees to `rotations[1]`, so it twitches at the bottom of the windscreen.
- The mod: each read of `brokenDoorFailChance` in those two coroutines goes through `QolWipersNeverStick.FailChance`, which returns 2 while the mod is on, above any `Random.value`, so every stroke is a full one. Off, it returns the chance unchanged. The random roll is still drawn.

## Passenger door never sticks

Source: `src/Game/Car/QolDoorNeverSticks.cs`, `src/Game/Car/QolDoorNeverSticks.Info.cs`, `src/Game/Car/QolDoorNeverSticks.Patch.cs`.

Game behavior behind the mod Passenger door never sticks (`DoorNeverSticks`), from the code of game 1.0.

- The passenger door has `DoorLogic.isBroken` set and `brokenDoorFailChance` 0.7: 30 % of the clicks only rattle the handle, for opening and for closing (`DoorLogic.Trigger`). A door replaced by the repair (`CarPerformance.RepairDoor`) has `isBroken` off. The uncle's own way in and out switches it off for that moment.
- A window winder works when `Random.Range(0, 100)` is below `WindowLogic.openChance`: 90 on the passenger's side, so one click in ten only shakes it, and 100 on the driver's.
- With the mod both chances go through `QolDoorNeverSticks.DoorChance` and `WindowChance`, which return a value above every roll.

## Windows do not crack

Source: `src/Game/Car/QolNoWindowCracks.cs`, `src/Game/Car/QolNoWindowCracks.Info.cs`, `src/Game/Car/QolNoWindowCracks.Patch.cs`.

- Game 1.0: six glass overlay objects (`CarLogic.damageTarget`, the `glassdamage` overlays) show the cracks. `CarLogic.CarDamageUp` (after a collision, a part's wear, fitting or repairing a part) and `LowerEngineDamage` (engine repair kit) set their alpha to `1 − carCondition / carDurability`; `UpdateEngineDamage` is empty. The cracks are not saved: the game recomputes them from the conditions.
- The mod: a postfix on `CarDamageUp` and `LowerEngineDamage` sets the alpha of every overlay back to 0 (`QolNoWindowCracks.Clear`) while the mod is on. Damage, `carCondition`, and driving are unchanged; only the picture is. Switched on or off while playing, the picture follows at the next damage update.

## Fix: Heavier car uses more fuel

Source: `src/Game/Car/FixFuelWeight.cs`, `FixFuelWeight.Info.cs`, `FixFuelWeight.Patch.cs`. QoL > Car, switch `FuelWeightFix`, a fix of a game error.

- Game behavior (game 1.0, from the code): the fuel used per second is `currentSpeed / (R * 100)` litres, with `R = actualFuelConsumptionRate`, the distance per litre. `CarPerformance.UpdateFuelEconomy` sets R from the carburettor's rate (stock 25), its wear and the oil mix, and then adds `totalCarWeight * 0.0125`, so every kilogram of parts, cargo, and extras makes the car more economical (stock parts, 72 kg: +0.9; 100 kg more: +1.25).
- With the fix the weight is subtracted instead: the constant 0.0125 goes through `FixFuelWeight.WeightFactor`, which gives -0.0125 while the mod is on. With stock parts the car goes about 7 % less far on a litre, with 100 kg of cargo about 12 % less than without the fix.
- The game works R out at a load and whenever parts, fuel, or cargo change (`UpdateFuelEconomy`), so a change of the switch in a running game takes effect then.

## Oil behaves more realistically

Source: `src/Game/Car/QolRealisticOil.cs`, `.Rules.cs`, `.Info.cs`, `.Patch.cs`. QoL > Car, switch `RealisticOil`.

- Game behavior (game 1.0, from the code): the oil in the fuel (`EngineComponent.fuelMix` of the tank: 0 none, 1 lean, 2 optimal, 3 rich; at the pump every 3 litres lower it one step, a two-stroke oil bottle raises it one step) acts only in `CarPerformance`: the distance per litre (`UpdateFuelEconomy`, only while the engine runs when it is worked out) +20 % / +10 % / 0 / -10 %, the top speed (`UpdatePerformanceTopSpeed`) +5 % / +2.5 % / 0 / -15 %, and the acceleration value (`UpdatePerformanceAcceleration`, lower is quicker) -20 % / -10 % / 0 / +10 %. Besides that only the warnings, the texts, and the engine's pitch use it; it causes no wear. So no oil is best in every respect.
- With the mod: range 0 / +20 % / +10 % / -10 %, top speed -15 % / 0 / +2.5 % / +5 %, acceleration value +10 % / 0 / -10 % / -20 % (none, lean, optimal, rich): lean goes farthest, rich is strongest but thirsty, no oil is weakest. Postfixes on the three methods take the game's factor out of the computed value and put the mod's in, under the game's own conditions; the top speed and torque of the driving script are set again as the game sets them. The weight term of the fuel economy (and Fix: Heavier car uses more fuel) is kept out of the rescale.
- Sound: the engine's pitch by mix (`CarLogic` when the engine starts and stops, `IgnitionLogic` when the key starts it) is higher with no oil (pitch / 0.9) and lean (/ 0.95); for rich the game means a lower pitch (/ 1.1), but its blocks compare the mix with 2 twice, so rich sounds like optimal. With the mod the second compare goes through `QolRealisticOil.RichMix` (3), and rich gets the lower pitch.
- The game works these values out at a load and when fuel, oil, parts, or cargo change, so a change of the switch in a running game takes effect then.

## Car never dirty

Source: `src/Game/Car/CheatCarNeverDirty.cs`, `src/Game/Car/CheatCarNeverDirty.Patch.cs`. The sponge mods are in [items.md](items.md#sponge-never-gets-dry-sponge-cleans-with-one-wipe).

- Dirt is the alpha of overlay objects on the car (`CarLogic`): 10 body parts, 3 layers of the front window, 4 further windows, and the 4 wheels.
- It rises in three places:
  - driving on dirt roads (collider tag `Dirt`) or grass at more than 5 speed while it does not rain: `CarLogic.Update` adds a rate per frame to wheels (up to 1.0) and body (up to 0.5); mudguards halve the rates;
  - puddles: `PuddleLogic.OnTriggerEnter` calls `Director.<Wheel>PuddleSplash/Glide`, which fade the alphas up (`Director.*DirtUp`);
  - loading a save restores the saved alphas (`CarLogic` start coroutine, `CarPerformance.LoadTyreComponents`).
- Rain washes the car slowly in `CarLogic.Update`.
- Car never dirty sets the rates to 0, skips the puddle methods, and loads every dirt level as 0, so the car is clean after loading and the next save stores it clean. A tyre fitted from storage keeps the dirt it has.

## Car particles removed

Source: `src/Game/Car/GfxNoCarParticles.cs`, `src/Game/Car/GfxNoCarParticles.Patch.cs`. A Graphics mod: it changes only what is drawn.

Key `NoCarParticles`. The former key `NoDustClouds` (the mod was called No dust clouds) is still read (`src/Shared/Config/SettingsMigration.cs`), and the app writes the new one.

- `SkiddingScript.Update` plays two particle systems per wheel above a speed of 10: `skidMudSmoke` on dirt roads (tag `Dirt`) and `skidGrassSmoke` on grass. The mod leaves out both: the mud smoke (the dust of the dirt roads) and the grass smoke.
- The white tyre smoke when a wheel skids (braking, spinning) comes from the legacy emitters `skidSmoke` and `skidWetSmoke` of each wheel's `SkiddingScript` (`SmokeRL`/`SmokeRR`, `WaterSmokeRL`/`WaterSmokeRR` on `FrameHolder`), which `SkiddingScript.Update` switches on and off. The exhaust is `CarLogic.exhaust`, set active when the engine starts (`EngineTurnedOn`) and inactive when it stops. At the start of the game scene (`SceneStart`) the mod switches the renderers of these objects off, so the game's own switching runs on and draws nothing.
- The engine's damage smoke, the dirt on the car, skid marks, grip, tyre wear, and sounds stay as they are.

## Odometer

The odometer mods are made for the odometer, as the project rules require; with them off, the game counts as before.

- `CarControleScript.CalculateOdometer` adds the distance the car moved each frame (while the wheels turn) to the float `totalDistance`; `CarLogic.UpdateOdometer` shows `Round(totalDistance / 32)`, checked every 32 units. The value is saved as `odometerTotalDistance`.
- A route segment is about 1000 units, which the map shows as 70 km and the odometer counts as about 31 km plus the bends (a 210 km route added about 120 km).

### Odometer count improved

Source: `src/Game/Car/QolOdometerMapKm.cs`, `src/Game/Car/QolOdometerMapKm.Patch.cs`.

- Odometer count improved divides by 22 instead of 32, so a route adds about its map distance (22 game units per map km, measured on a route of 350 map km); roads are not straight and segments differ, so it stays an estimate. The saved distance stays the real one, so the mod can be switched off again; it makes the driving achievements come sooner. The odometer still steps by 1, so the exact 999,999 of the achievement "It's a Classic" is not skipped.

### Fix: Odometer

Source: `src/Game/Car/FixOdometer.cs`, `src/Game/Car/FixOdometer.Patch.cs`.

- A float keeps 24 bits: above 8,388,608 units (262,144 on the odometer) a frame step below half a unit is lost, above 16,777,216 (524,288) a step below one unit, so at normal frame rates the odometer stops and 999,999 is out of reach. Odometer fix keeps the sum in a double (`FixOdometer.Add`) and writes it into the game's float, which is saved as before; after loading, the double starts from the saved float (at most two units lost per load).

## Engine starts when accelerating

Source: `src/Game/Car/QolAutoIgnition.cs`, `src/Game/Car/QolAutoIgnition.Patch.cs`. It is built from the decompiled code of game 1.0.

The ignition in game 1.0 (`IgnitionLogic`):

- A click on the key sends the message `Trigger`, a coroutine. It does nothing while hand slot 1 holds anything. Its key test `transform.parent.GetChild(1)` always passes (see [controls.md](controls.md#how-it-works)). Outside the driver's seat (`seatObj`'s `SeatLogic.isSat`) or with `preventIgnition` (set at the border) it plays the error sound. With the key at position 0 it turns the key to position 1 (`currentPos`) one frame later and draws a hold time of 0.5 to 1.0 s; with the key at position 1 the click turns the engine off (`TurnBack`).
- `IgnitionLogic.Update` cranks while the mouse button (or the interact keys `assignedInputStrings[16]`/`[17]`) is held and the cursor is on the key (`isGlowing`). Cranking drains 0.1 battery charge per second. Once the hold time is reached, `IgnitionGo` starts the engine; it first takes the start fuel, and with an empty tank the engine splutters and the key turns back. Without a carburettor, without a fuel tank, or with a wheel missing, `IgnitionGoAndFail` runs instead and turns the key back after 0.6 s. With an empty or broken battery or a broken ignition coil the game shows its warnings and makes no progress; without an engine block it cranks without end. There is no random start chance.
- Letting go before the start turns the key back. After a failed start the player must click again.
- Driving mode (`RigidbodyController.driving`) needs the engine: the steering wheel (`WheelLogic.Trigger`) and the handbrake lever (`HandbrakeLogic.Trigger`) call `CarLogic.DrivingGo` only while `CarLogic.engineOn` is set. The engine goes off only through `TurnBack`, which calls `DrivingStop`. So with the engine off the player is never in driving mode, and the accelerate and reverse keys do nothing in the driver's seat.

With Engine starts when accelerating on:

- In the driver's seat, with the key inserted and the engine off, pressing a key bound to accelerate or reverse (`assignedInputStrings[8]` to `[11]`, W and S by default) sends the ignition its `Trigger`, like a click. While that key is held, the ignition's hold, release, and "cursor on the key" checks count it as the held mouse button. These are the same hooks Key bindings extended uses for its ignition key (`QolExtraButtons.IgnitionHeld`, `IgnitionReleased`, `IgnitionHovered`); they act for this mod also while Key bindings extended is off. Battery, fuel, parts, the hold time, and the sounds stay the game's.
- Letting go stops cranking and turns the key back, as with the mouse. Because the key reaches position 1 only a frame after `Trigger`, a short tap would end before the game's release check could see it and leave the key turned; the mod therefore reports "released" on every frame of its start while no such key is held. A failed start is not repeated while the key is held; a new press starts a new attempt.
- Once the engine runs with the key still held, the mod sends the steering wheel its `Trigger`, so the car drives off at once. The wheel's click then does what it always does: `CarLogic.DrivingGo` releases the handbrake (lever animation and sound), lets the camera follow the car, hides the exit sign, sets driving mode, lets the uncle react as to a handbrake release, and takes a car jack under the car out. The mods that hook `DrivingGo` act as well: Close boot and bonnet and Doors close when driving off close them. It is skipped while the handbrake lever is not at its applied position (the wheel's click would stop driving then), with `preventHandBrake`, and at the border (`Director.isSatAtBorder`), where the wheel plays its error sound.
- Nothing happens when the engine already runs, the key is not inserted (an `ObjectPickup` under the key's drop-off point, as `QolExtraButtons.KeyChild` tests), hand slot 1 holds an item, the ignition is busy (key not at position 0), or `preventIgnition` is set. Key inserted when getting in puts the key in when the player sits down, so the first press can start the engine.
- With debug messages on, the lines start with `Engine starts when accelerating:`: `turning the key`, `engine started`, `driving mode on`, `the engine did not start`, `start attempt ended, key released`, `the ignition did not react` (no turn within 1 s), and the reasons for doing nothing: `not in the driver's seat`, `the engine is running` (seated, not driving), `the ignition is busy`, `the ignition is blocked (border)`, `no key inserted`, `hand not empty`, `driving mode not entered (…)`.
- Gamepads are not covered: the mod reads only the keyboard keys of the game's binding, not the gamepad's axes.
- Implementation: `src/Game/Car/QolAutoIgnition.cs` (the wheel's click and its checks in `src/Game/Shared/Lookups/SteeringWheel.cs`, shared with Handbrake released after border control), a prefix `QolAutoIgnition.Tick(this)` in `IgnitionLogic.Update`. It changes no speed, odometer, achievement, or route logic; the car drives with the game's own torque.

## Boot and bonnet close when driving off, Doors close when driving off

Source: `src/Game/Car/QolCloseBootAndBonnet.cs`, `src/Game/Car/QolCloseDoors.cs`, `src/Game/Car/HelperCloseDoor.cs` with their `.Info.cs` files; the shared hook is `src/Game/Shared/Hooks/CarDrivingGo.cs`.

- Driving off: the handbrake lever (`HandbrakeLogic.Trigger`) and the handbrake key (`WheelLogic.Trigger`) both end in `CarLogic.DrivingGo`. Close boot and bonnet and Doors close when driving off send `Trigger` to the parts there (`SendMessage`, as the game closes the boot at the border). `Trigger` is a coroutine that toggles, so it is sent only to a part that is open: `DoorLogic.open`, and `BonnetLogic.open`, which is private and read by reflection (a closed but popped bonnet is opened by `Trigger`). Locked doors (`isLocked`) only rattle and are skipped; the passenger's door may be missing before the replacement door is fitted. The closing coroutines also fold the tool rack in the boot and the water tank lid under the bonnet. Works in game.

## Key inserted when getting in

Source: `src/Game/Car/QolInsertKey.cs`, `src/Game/Car/QolInsertKey.Patch.cs`.

- Getting in: `SeatLogic.Trigger` (the click on the driver's seat) first runs `DragRigidbody.DropAllItems`, which throws everything out of the hands except a car key in slot 1, then seats the player. Key inserted when getting in is a postfix there and moves the car key (the pick-up named `CarKey`, `objectID` 0) into the ignition from the hand or from the sun visor: the visor (`Frame/L_Sunguard/L_Door_001`, `MirrorLogic`) holds it in its child `CarKey Holder` and keeps it in `MirrorLogic.keyHolder`, which picking the key up clears (`ObjectPickup`); the mod clears it too. The ignition's holder is the drop-off point `IgnitionLogic` tests, `transform.parent.GetChild(1)` ([controls.md](controls.md)). The mod clears the hand slot and sets the end state of `ObjectPickup.DropOffSecure` directly: layers `Default`, parent the ignition holder at its `posAdjust`/`rotAdjust`, `targetDropOff` and the holder's `targetObject` set, the holder's `DropOff` message (occupied, collider off, `placedAt`), `AllowFunctionality`. Sending the key the `DropOff` message instead made its 0.2 s iTween fail on every physics step (`NullReferenceException` in `iTween.ApplyMoveToTargets`), so it stayed in the hand. A key already in the ignition, or neither in the hand nor at the visor, is left alone (with debug messages the log says where it is). The ignition is not triggered, so the engine does not start.

## Cockpit settings are saved

Source: `src/Game/Car/QolKeepCockpit.cs`, `src/Game/Car/QolKeepCockpit.Rules.cs`, `src/Game/Car/QolKeepCockpit.Patch.cs`.

- Game: the save holds neither the windows nor the flaps. After loading both windows are up and every `MirrorLogic` (wing mirror, rear-view mirror, both sun visors) is in position 0.
- Windows: a window handle (`WindowLogic`, `CarLogic.leftWindowHandle` for the driver, `rightWindowHandle` for the passenger) opens on a click when a random number is below `openChance`: the window moves to `windowDownLoc` and the handle turns by `iTween.RotateBy` "z" -4.6 turns (closing: `windowUpLoc`, +4.6). The in-car sound follows `DoorLogic.DoorClosed`, which keeps the louder outside sound while a window or the other door is open, so the sound needs no handling when a window is set open at load.
- Saving: at the end of `mainMenu.SaveData` (every save) the mod writes one string to the save key `norasCockpit`: `name=1` or `name=0` per window (`window.driver`, `window.passenger`) and per `MirrorLogic` under the car (`mirror.` plus the name of the flap's object, `currentPos` 1 or 0). The flaps are `WingMirror`, `RV_Mirror_001`, `L_Sunguard`, and `R_Sunguard`. The save editor shows each state on its "Mod values" tab ([save-editor.md](../save-editor.md)). With the mod off the key stays as it was. `MainMenuClickers.EraseSaveData` (a new game) deletes the key, also with the mod off.
- Loading: at the end of `WindowLogic.Start` an open window is set as `WindowLogic.Trigger` leaves it (`isOpen`, window position, handle turn); at the end of `MirrorLogic.Start` a flap of the car gets its saved position (`positionRotation`, `currentPos`). Both without animation and sound.

## Paint covers the whole car

Source: `src/Game/Car/QolPaintWholeCar.cs`, `src/Game/Car/QolPaintWholeCar.Patch.cs`.

- Paint: `PaintCan.Update` writes the sprayed part's `material.color` and `_SpecColor` (metallic cans only `_SpecColor`) every painting frame, plus those of the targets of its `paintCanRelay`. Paint covers the whole car copies the result to the part's group, right after `ammo` is reduced (ammo use unchanged). Outside: the car object and its relay targets (frame), and the meshes of bonnet, boot lid, both doors (the parents of `bonnetObj`, `bootLid`, `leftDoor`, `rightDoor`), roof, and both headlights. Interior: floor (`carInterior`), `lDoorInterior`, `rDoorInterior`, `trunkInterior`. The groups follow the paint parts of the save code, so the saved colours are uniform too. The headlights are saved as paint parts of their own; their only material is the custom paint `Trabbi_CustomPaintLHLight`/`RHLight` on the housing mesh (`FR_HeadLight_005`, scene data), the glass and the light colour are not painted, so they count as body parts (the frame yes, not the glass). Works in game, headlight housings included.

## Laika driver

Source: `src/Game/Car/QolLaikaDriver.cs`, `src/Game/Car/QolLaikaDriver.Info.cs`.

QoL > Car, three-way switch `LaikaDriver`: off (`game`), third person (`thirdperson`), in the car (`seated`). The game's own driver figure (helmet, Laika overall) sits in the driver's seat of the player's car: hands in his lap, and on the steering wheel while the player drives. In the first-person view (with "in the car") his head and neck are gone: the head and hair renderers (the helmet) are off and the neck bone is shrunk to nothing, so nothing stands up from the shoulders; the camera sits in his place, and looking back would show only the inside of the helmet and the neck. In the third-person view he is whole. Game behavior it relies on and its implementation, derived from the code and scene data of game 1.0.

### Game behavior it relies on

- The car (`FrameHolder`, parent of `TweenHolder/Frame`) carries an inactive figure `Laika_Driver` in the game scene (and in the main menu's cars): an Animator with the controller `MaleNPC`, which has only standing idles, a script `NPCAI`, scale 0.5, placed below and beside the car. The game never shows it.
- Its skeleton is the uncle's, bone for bone with the same local positions; only the root bone is called `JawBone_001` instead of `JawBone`. The traffic drivers (`NPCDriver_01`, controllers `LadaDriver`/`YugoDriver`) have the same skeleton at half size with the root `JawBone_005`.
- The animation clips are Generic: they bind to bones by path from the Animator's object, so a clip of the uncle drives the figure once its root bone has the uncle's name.
- The uncle rides in the passenger seat parented to `Frame/UncleCarTransform` (local position and rotation zero) and plays `Uncle_car_Stationary_idle` in the stopped car; the clip itself moves his body about 1.21 `FrameHolder` units sideways onto `R_Seat`. `L_Seat` is the driver's seat, 0.742 units left of `R_Seat`; the steering wheel `CarLogic.steeringWheel` is in front of it.
- The steering wheel mesh is a flat ring around its origin (outer radius 1.11 mesh units, most rim vertices at 1.07), turned about its forward axis.
- Unity 4.5 has `Animator.Play`, `Animator.Rebind`, and a settable `runtimeAnimatorController`; it has no IK for Generic avatars.

### Implementation

- `src/Game/Car/QolLaikaDriver.cs`, started from `SceneStart.Attach` (no patch site of its own), only in the game scene. A component on `FrameHolder` finds the figure and the uncle's controller (retried once a second for up to 30 seconds), switches the figure's script off, renames its root bone to `JawBone`, gives it the uncle's controller in the state `Uncle_car_Stationary_idle`, and activates it with root motion off.
- Placement: the uncle's placement moved by the distance from `R_Seat` to `L_Seat`, then sideways so that the pelvis is above `L_Seat` (the uncle's pose leaves it about 0.12 units towards the middle). The figure stays a child of `FrameHolder`, which has a positive scale (`Frame` is mirrored).
- After the Animator each frame (`LateUpdate`):
  - Legs: where a thigh or shin would cross the steering wheel's disc, the thigh is turned down about the car's right axis (at most 30°) until the leg passes below the rim with a margin. This holds in both poses, so the legs do not change when the player starts driving.
  - While driving: the left arm is bent onto the rim by a two-bone solve (upper arm, forearm, wrist) at ten o'clock, elbow down and out and turned 10 degrees further out about the line from the shoulder to the wrist, with the wrist 0.8 hand lengths short of the rim so that the rim lies under the palm and the knuckles (further back the rim went through the fingers, closer the finger tips stood out past it); its hand keeps the seated pose's orientation turned 10 degrees clockwise (as the driver sees it) about the wheel's axis at the wrist, so that the palm follows the rim's curve, and the thumb, which hangs from the forearm in this skeleton, is turned with it about the wrist and closes 1 degree towards the rim at its knuckle; the fingers close around the rim: the finger joint (the model's fingers are one block with a knuckle and a finger joint) turns by 30 degrees about the rim's tangent at the grip, the way of the two that leaves the finger tip nearest to the rim's far side, behind it as seen from the driver and a little inwards, while the knuckle stays straight (bent there as well, the fingers stood off the rim, and from about 70 degrees their tips came up through it). The right arm, down to the finger and thumb bones (the thumb hangs from the forearm in this skeleton), becomes the mirror image of the left one across the car's middle plane; how each right bone's axes relate to the mirrored left bone's is taken once from the body mesh's symmetric bind pose. The right arm is then solved again to put its wrist at the mirror image of the left wrist across the wheel's middle plane, since the shoulders are not symmetric to the wheel, and the hand, fingers, and thumb get back their mirrored orientation.
  - The traffic drivers' wheel pose fits the same skeleton at half size, but it raises the knees and arms towards the first-person camera and is made for the Lada's wheel, so it is not used.
- Visibility: shown while the player sits in a seat of this car or drives it, one second after sitting down (the game's getting-in movement), hidden at once when the player gets up; with "third person" only while the view from behind the car of Camera views is shown as well (`GfxThirdPerson.Active`, mod Third-person view). Hidden means the figure's renderers are off; its Animator runs on (culling mode AlwaysAnimate), so it is in pose when it appears.
- With debug messages on it logs, prefixed "Laika driver:", the positions of pelvis, head, hands, knees, seat, wheel, and grip points in `FrameHolder` space after each pose change, the leg turns, and every shown/hidden change.

## Camera views

Source: `src/Game/Car/GfxThirdPerson.cs`, `src/Game/Car/GfxThirdPerson.Patch.cs`.

Behavior of the mod Camera views (`ThirdPerson`) and the game behavior it relies on, derived from the code of game 1.0.

- The player camera (tag `MainCamera`) carries `MouseLook` (pitch), `HeadBobber`, and `DragRigidbody`, which casts every interaction ray from it; its parent, the player, carries `MouseLook` (yaw) and `RigidbodyController`, which rewrites the camera's local height every physics step. While seated the chain is car → `SeatLogic.seatLoc` → player → camera; `SeatLogic.isSat` is set when sitting down starts and cleared when getting out starts.
- The game uses V only on its key binding page; a game action bound to V by the player would fire as well.
- The mod adds a component to the player camera (`GfxThirdPerson.Attach`, prefix in `RouteGenerator.Start`). While the player sits in the car and the game is not paused, V steps through three views: the seat, behind the car, and the bumper view. The chosen view stays while the game is paused (the pause menu). The camera is moved only for rendering: `OnPreCull` sets the third-person pose and the end of the frame restores the seat pose. The camera orbits a point 0.8 m above the car's origin at 7.2 m, in the direction the player looks from the seat, tilted down by 10° (25° at first, lowered later): looking ahead puts it behind and above the car, and the mouse turns it around the car within the seat's look limits. The car model's forward axis points sideways (the fixed pose behind the car along that axis showed the car from the side), so the pose follows the look direction instead. All game logic therefore sees the seat: interaction rays, mouse look, rain, and sound stay as in first person, and the mouse still aims from the seat in third person.
- Bumper view: the camera stands 0.1 units in front of the front number plate (`LicensePlateFront`; of the renderers named `LicensePlate…` below the car, the one nearest `Frontbumper`) and looks straight ahead along the car, turning with it (a car on its side or roof turns the view with it). Its axes are fixed in the car's own space when the car is first seen: up is the up of `FrameHolder` (the car's root, upright where the car model `Frame` is turned), forward the way from the car's origin to the front bumper, square to up, since the model's forward axis points sideways. The view does not follow the mouse: while it is shown, both `MouseLook` components (camera and player) get the sensitivities 0, so mouse and pad move neither the view nor the seat's look; when the view is left (V, getting out, the travel book) they get their values back, unless the game has set new ones meanwhile (the options page). `MouseLook.enabled` is not touched, since the game switches it on and off itself (sitting down, getting out, the travel book, letters, magazines, repair kits).
- Engine sound: the engine's `AudioSource` (`CarLogic.engineObject`, 3D, logarithmic rolloff from 2 units) has the volume the game gives it in the seat: 1 with a window or door open (`CarLogic.HigherEngineAudio`) and 0.3 with all shut (`LowerEngineAudio`, `isQuietAudio`). The mod sets it to 1 in the bumper view and 0.7 behind the car, whatever the windows, and back to the game's value for the car's state in the seat. An `AudioSource` goes no higher than 1. The `AudioListener` stays on the camera at the seat, since the camera moves only for rendering, after the frame's audio update; the other sounds are heard as in the seat.
- The bull bar extra (`Frame/UpgradeHolders/BullBar`, mesh `Bullbar`) stands in front of the number plate. Its renderers are switched off for the bumper view's rendering (`OnPreCull`) and on again right after it (`OnPostRender`), so other cameras and the other views draw it. Its frame and its three lamps are one mesh with one material, and the mesh is not readable in the game (no vertices or triangles from the CPU), so the frame cannot be hidden alone; from the number plate the lamps are above and behind the camera.
- Items in the hand are drawn by a second camera below the player camera (`PickUpCamera`, culling layer `PickUp`, which `ObjectPickup` gives a held item), on top of the picture and from the seat. It is switched off while the view behind the car or the bumper view is shown, so held items are not drawn there, and on again in the seat view. The travel book and the Laika manual are drawn by it while they are read, so it stays on while one of them is open (`isBookOpen`) and while the game has unlocked the cursor outside the pause menu (`Screen.lockCursor` false: the book, the manual, letters). The game does not switch this camera itself.
- The travel book is shown in first person while it is open. The choice stays while the player gets out and in again.
- Getting in, the game tweens the player from where they stand into the seat (`SeatLogic.Trigger`, `isSat` is set at its start, `tweenTime` of the seat) and gives control back at its end (`SeatLogic.RestoreControl`: the player under `seatLoc`, mouse look enabled again). The mod shows that tween from the seat as the game does; the chosen outside view takes over once the player is settled and stays until they get out again, also while the travel book or the Laika manual takes mouse look away.
- The chosen view is kept in the save: every save (`mainMenu.SaveData`: the bed, leaving to the title screen, the border) writes it to the mod's own key `norasCameraView` (postfix `GfxThirdPerson.Saved`), and the start of the game scene reads it back, so a loaded game starts in it. With the mod off the key is neither written nor read and stays as it was.
- Sitting down, the game turns the player to the car's front (`SeatLogic.Trigger`) and keeps the pitch from walking, and the outside views follow the look from the seat. So while the view behind the car or the bumper view is chosen, a player who sits down gets the look of the last time seated back (yaw on the seat, pitch of the camera's `MouseLook`, its private `rotationY`), the first time in a scene (after every load; the look is not saved) the game's own turn to the front with a level pitch, since the seat's forward axis is not the car's front (a yaw of 0 on the seat looks backwards); the view behind the car stays where the player turned it and does not stand steep above the car after looking down at the door. In the seat view the game's behavior stays.
- While the view is behind the car or at the bumper, the crosshair and the hover cursors (hand, push, paint, …) are not shown, since they mark what the mouse aims at from the seat. They are the hardware mouse cursor: the objects in `DragRigidbody.cursors` (`VfAnimCursor` of Assembly-CSharp, below the scene object `Cursors`: `CursorOff`, `CursorUSE`, `CursorHover`, `CursorPush`, `CursorPaint`, `CursorForceOff`) set their texture with `Cursor.SetCursor` when the game activates one per hover state and when an animated one changes frame; the crosshair is one of them. The mod sets a transparent cursor texture every frame after the game while the view is behind the car or at the bumper, the game is not paused, and the cursor is locked (`Screen.lockCursor`; the game unlocks it for whatever is clicked with the pointer: the travel book, the Laika manual, letters); when the view returns to the seat, the game pauses (the pause menu needs the pointer), or the game unlocks the cursor, the active cursor object sets its own texture again. The game's switching of the cursor objects is not touched (switching their scripts off instead left the last cursor, such as the hand, on screen).

## Camera views: instruments

Source: `src/Game/Car/GfxCameraHud.cs`, `src/Game/Car/GfxCameraHud.Info.cs`; drawn by the Camera views component (`ThirdPersonCamera` in `src/Game/Car/GfxThirdPerson.cs`).

Behavior of the mod Camera views: instruments (`CameraHud`, needs Camera views) and the game data it relies on, from the code and the scene data of game 1.0.

- In the views behind the car and at the bumper, the car's instruments stand in the screen's corners: speedometer with odometer, fuel gauge, clock, and the digital dash (`Frame/UpgradeHolders/DashboardDamageTracker`) when it is installed. They show what the originals show: the needles (`SpeedoTEST`, `fuelometerTEST`, turned by `SpeedometerLogic.SetNeedle`), the odometer rolls (`CarLogic.odometerDials`), the clock hands (`Clock/clockHolder`), and the dash's symbols with the materials the game gives them. No extra camera: the instruments are meshes in the scene, placed in front of the moved camera for each frame of an outside view.
- Moving parts are copies of the originals (their meshes and materials, no game scripts), with the originals' local poses, active states, and materials every frame. The copies repeat the originals' chain of transforms from the scene's root, since the car model is mirrored by negative scales.
- Faces that are part of bigger meshes are built anew, since the game's meshes cannot be read from the CPU: the speedometer's and the fuel gauge's dial faces are part of the Dashboard mesh (its first submesh): ten-sided faces textured from the Dashboard material's texture `Trabbi_Julia2` by the linear map the Dashboard mesh uses, with a ring in two shades; the clock's face is part of the Clock mesh with its housing and glass: an eight-sided plate with eight hour marks in the face's two colours; the digital dash's body (`Cube_1476`) holds its face, a grey ring, and a black housing: the face and the ring without the housing. The dash's glass and its cable are left out.
- Each element stands parallel to the screen and is pressed flat along the camera's forward to a tenth of its depth (`GfxCameraHud.Flat`), so it shows like a picture wherever it is on the screen; flatter, the odometer rolls' rows above and below the window flickered through the dial face; its place, tilt, and size are set per element (debug console `ui hud`).
- The copies of the game's moving parts (the needles, the clock's hands, the digital dash's symbols) stand 0.002 units nearer to the camera than the own faces behind them (`GfxCameraHud.Push`): pressed flat, the few millimetres between a needle and its face shrink below what the depth buffer tells apart, and the two flickered through each other. Each such part is scaled about the camera's position, so it keeps its size and place on the screen and only its depth changes. The odometer rolls are not moved, since the dial face hides their rows above and below the window; they are copied on a layer of their own with the same placement (`GfxCameraHud.RollsFlat`, the same tenth of their depth: kept deeper they would go behind the face, which lies in front of them). The pulled parts are worked out in their parent's space, which keeps them steady against their faces near the world's origin. Far out on a route the instruments can still shiver slightly: Unity keeps positions, physics, and rendering in single precision, which far from the origin resolves only a few millimetres, while the copies stand a hand's breadth in front of the camera; the mod's help says so. The fuel needle also stands 0.002 units right of and 0.003 below its synced place on the screen, so that its pivot is in the middle of the face built anew (`Tune.Parts`, debug console `ui hud <element> parts`).
- The copies are built when a car is first seen from outside. If building fails, nothing of it stays in the scene and the instruments stay off for that car until another car is driven or the debug console's `ui hud rebuild` asks again. In the bumper view of a car without a front bumper (the camera stays at the seat) the instruments are hidden.
- The copies are drawn without the scene's lights, as bright as a face the sun shines on straight: texture times material colour times 2 (Unity 4 lights with twice the light's colour). The dial faces are dark in the texture (white scale and numbers); the rings get the shades of the lit ring in the cockpit.
- Timing (Unity 4.5): a renderer switched on in a camera's `OnPreCull` was not drawn in that frame, and under the flattening scale not at all in the view behind the car; so the elements are shown, hidden, and synced in `LateUpdate`, and only placed in `OnPreCull`. The HUD code uses no generic collections over value types (`List<Vector3>`, `Dictionary<string, Vector3>`), which the runtime compiles only when first used, here at the first outside view, and late compiled code can crash the game ([menu.md](menu.md#pre-compile-game-code)).

## Fix: Removed tyres in the save

Source: `src/Game/Car/FixTyreSave.cs`, `src/Game/Car/FixTyreSave.Patch.cs`.

Game behavior behind the mod Fix: Removed tyres in the save (`TyreSaveFix`), from the code of game 1.0.

- Saving (`mainMenu.SaveData`) writes each wheel's tyre ID, compound, condition, and purist flag (`flWheelID`, `flCompoundID`, `flWheelCondition`, `flTyrePurist`, and `fr…`, `rl…`, `rr…`). When a hub has no tyre (`CarPerformance.frontLeftTyre` and so on is null) it saves 222: for the front wheels as the tyre ID, for the rear wheels under the condition key (`rlWheelCondition`, `rrWheelCondition`, an int under a key that is loaded as a float); the rear tyre IDs keep the value of an earlier save.
- Loading (`mainMenu`, then `CarPerformance.LoadTyreComponents`) puts a tyre of the saved type on every hub whose tyre ID is not 0 (an ID past the catalogue, such as 222, gives type 1) and, at 0, removes the tyre and puts bricks under the hub (the car becomes kinematic). With the 222 a removed tyre therefore came back after loading: at the front as type 1, at the rear as the removed tyre; the rear condition then failed to load ("Easy Save 2 Error: The data you are trying to load does not match the Load method"), so the tyre came back at full condition, while the removed tyre itself was still in the inventory.
- With the fix a missing tyre is saved as tyre ID 0 under the tyre ID key (`FixTyreSave.SaveMissing` in place of the four `ES2.Save(222, …)`), and `FixTyreSave.BeforeLoad` reads a 222 as tyre ID of an older save as 0. The loader then puts bricks under that hub, as the game does for ID 0. A rear wheel saved by the game without the fix keeps its stale ID (the save does not say that the tyre was removed).

## Fix: Flickering lights option for the headlight

Source: `src/Game/Car/FixFlickerOption.cs`, `src/Game/Car/FixFlickerOption.Patch.cs`.

Game behavior behind the mod Fix: Flickering lights option for the headlight (`FlickerOptionFix`), from the code of game 1.0.

- The game's option to prevent flickering lights (options book, `MainMenuBook.preventFlickeringLights`) is saved as `preventFlickeringLights`; the street lights (`StreetLight.FlickerLight`) read that key.
- Each time the headlights are switched on (`CarLogic.HeadLightOn`), the right front headlight (`lightFrontRHeadlight`) flickers for a random 0 to 4 s (`CarLogic.FlickerLight`, a random on or off every `flickerSpeed` 0.07 s). That coroutine reads the key `preventFlickerLight`, which is never saved, so the headlight flickers with the option on as with it off (debug console `obj watch RFLight Light enabled` counts the changes).
- With the fix the coroutine reads `preventFlickeringLights` (`FixFlickerOption.Key` after both strings), so with the option on the headlight comes on once and stays on (one change). [Headlights repaired](#headlights-repaired) stops the flicker without the option.

## Fix: Original carburettor in the save

Source: `src/Game/Car/FixCarburettorPurist.cs`, `src/Game/Car/FixCarburettorPurist.Patch.cs`.

Game behavior behind the mod Fix: Original carburettor in the save (`CarburettorPuristFix`), from the code of game 1.0.

- Every part keeps whether it is the car's original part (`EngineComponent.puristCheck`); `mainMenu.SaveData` saves it per installed part (`carburettorPurist`, `batteryPurist`, `flTyrePurist`, …) and `EngineComponent.LoadConditionValues` loads it. Sleeping in a bed in Turkey with the original engine, carburettor, and the other parts unlocks the Purist achievement (`BedLogic`, Steam message `Purist`).
- For the carburettor the loader checks `ES2.Exists("carburettorCoilPurist")`, a key that is never saved, before loading `carburettorPurist`, so after loading the carburettor kept the flag it was spawned with (debug console: saved `carburettorPurist` true, loaded `puristCheck` false).
- With the fix the check uses `carburettorPurist` (`FixCarburettorPurist.Key`), and the carburettor loads its saved flag as the other parts do (saved true, loaded true).

## Fix: Water tank wear warning

Source: `src/Game/Car/FixWaterTankWarning.cs`, `src/Game/Car/FixWaterTankWarning.Patch.cs`.

Game behavior behind the mod Fix: Water tank wear warning (`WaterTankWarningFix`), from the code of game 1.0.

- Each part's wear check (`EngineComponent.*DurabilityCalc`, run at each wear update) sorts the part's condition: 0 red (the digital dash's red symbol, a leak for tanks), below 34 % of its durability orange, below 67 % the middle band, above that green; the dash's check at the ignition (`ExtraUpgrades.IgnitionCheckAllUI`) uses the same 34 % of the durability.
- The water tank's check (`WaterTankDurabilityCalc`) takes 34 % and 67 % of its condition instead of its durability; a condition above 0 is then always above both, so the tank always counted as green: the orange warning that the ignition's check set went back to green at the next wear update (debug console: water tank at 0.9 of 3, dash state 1 after the start, 0 after `call WaterContainer EngineComponent WaterTankDurabilityCalc`), and a leak stopped.
- With the fix the bands come from the durability (`FixWaterTankWarning.Base` in place of the two `condition` reads), so the orange warning stays (state 1 after the check).

## Fix: Error with a flat battery

Source: `src/Game/Car/FixBatteryWarning.cs`, `src/Game/Car/FixBatteryWarning.Patch.cs`.

Game behavior behind the mod Fix: Error with a flat battery (`BatteryWarningFix`), from the code of game 1.0.

- The battery's wear check (`EngineComponent.BatteryDurabilityCalc`, also run when a battery is fitted and after collisions) shows the digital dash's "out of charge" symbol when the charge is 0. With the engine off it reads the dash's state from `GetComponent(typeof(ExtraUpgrades))` on the battery itself instead of the car (`carLogic`), which returns null, so the check threw a `NullReferenceException` and its rest (the price tag, the other bands) did not run (debug console: charge 0, engine off, `call Battery EngineComponent BatteryDurabilityCalc` threw).
- With the fix the null is replaced by the car's `ExtraUpgrades` (`FixBatteryWarning.Dash`), and the check runs through.

## Fix: Error when pulling the running engine

Source: `src/Game/Car/FixEngineRemoved.cs`, `src/Game/Car/FixEngineRemoved.Patch.cs`.

Game behavior behind the mod Fix: Error when pulling the running engine (`EngineRemovedFix`), from the code of game 1.0.

- Taking the engine out (`EngineComponent.RemoveStatsFromCarPerf`) calls `CarPerformance.EngineRemoved`, which starts the ignition's `TurnBack` when the engine runs, and only then sets `installedEngine` to null. The first part of `TurnBack` runs at once, the second a frame later, when the engine is gone.
- The second part turns the ignition back, stops the engine, and calls `CarLogic.DrivingStop` (`BorderControlState` calls it too). `DrivingStop` stops the car's driving state and then reads the engine's audio pitch from `installedEngine` without a null check, so it throws a `NullReferenceException` there. What follows is skipped: the speedometer needle, switching off `CarControleScript`, and in `TurnBack` stopping the engine shake and the engine and car tweens and telling the uncle.
- With the fix, `FixEngineRemoved.NoEngine` makes `DrivingStop` jump over the pitch part (the statements from the engine's pitch up to the write to its `AudioSource`) while there is no engine installed. The rest of the method and of `TurnBack` runs.

## Fix: Error when closing the bonnet without an engine

Source: `src/Game/Car/FixBonnetNoEngine.cs`, `src/Game/Car/FixBonnetNoEngine.Patch.cs`.

Game behavior behind the mod Fix: Error when closing the bonnet without an engine (`BonnetNoEngineFix`), from the code of game 1.0.

- `CarLogic.BonnetClosed` reads the installed engine's condition to show the damage smoke (`engineDamageParticles`). Unlike `BonnetOpen` it does not check that an engine is installed, so closing the bonnet of a car without an engine throws a `NullReferenceException`.
- With the fix, `FixBonnetNoEngine.NoEngine` is a prefix of `BonnetClosed` that skips the method while no engine is installed.

## Fix: Fuel taken while pushing or with the engine off

Source: `src/Game/Car/FixThrottleFuel.cs`, `src/Game/Car/FixThrottleFuel.Patch.cs`.

Game behavior behind the mod Fix: Fuel taken while pushing or with the engine off (`ThrottleFuelFix`), from the code of game 1.0.

- `CarControleScript` runs while the car is driven and also while the player pushes it (`CarLogic.PushCarGo`). In `Update`, a press of the throttle key below 15 km/h adds 5 to `currentSpeed` and takes 0.1 from the fuel tank (`currentFuelAmount`) and adds it to the fuel statistics (`Director.fuelUsedStats`), without asking whether the engine runs.
- With the engine off, as when pushing, every such tap uses fuel.
- With the fix, the 0.1 goes through `FixThrottleFuel.Amount`, which returns 0 while `CarLogic.engineOn` is false. The speed the tap adds is as in the game.

## Fix: Grip of the parked car

Source: `src/Game/Car/FixParkedGrip.cs`, `src/Game/Car/FixParkedGrip.Patch.cs`.

Game behavior behind the mod Fix: Grip of the parked car (`ParkedGripFix`), from the code of game 1.0.

- Stopping the car (`CarLogic.DrivingStop`, from the handbrake and the steering wheel) adds 10000 to the sideways friction (`WheelCollider.sidewaysFriction.extremumValue`) of all four wheels, so that a parked car does not slide. Driving off (`CarLogic.DrivingGo`) takes the 10000 off all four wheels, decided by the first wheel alone: only when its value is above 10000.
- `CarPerformance.UpdateGrip(wheelID, ...)` computes a wheel's sideways friction from its tyre (grip, wear, wet or dry road, weight) and writes it, without the 10000 of a parked car. The game calls it when a tyre is fitted, at every change of a tyre's condition, and when the weather changes the road's grip. A parked car's wheel then slides until the next stop. When only some wheels are updated, the first wheel decides wrongly at the next drive-off: if it was updated and the others are not, the others keep the 10000 (a car that hardly steers); if another wheel was updated and the first is not, `DrivingGo` takes 10000 from a wheel that has none, and its sideways friction becomes negative.
- With the fix, `FixParkedGrip.Before` (a prefix of `UpdateGrip`) notes whether the wheel has the parked grip (`extremumValue` of 10000 or more, the game's own test), and `FixParkedGrip.After` (at the end of the method) adds the 10000 again to a wheel that had it. A wheel that did not have it is left as the game sets it, and so is everything about driving: `DrivingStop` and `DrivingGo` are not changed.

## Fix: Fuel leak of a broken tank

Source: `src/Game/Car/FixFuelLeak.cs`, `src/Game/Car/FixFuelLeak.Patch.cs`.

Game behavior behind the mod Fix: Fuel leak of a broken tank (`FuelLeakFix`), from the code of game 1.0.

- A fuel tank whose condition is 0 starts `InvokeRepeating("LeakFuel", 0, 1)` in `EngineComponent.FuelTankDurabilityCalc`, so `LeakFuel` runs once per second. Each run takes `0.001 * Time.deltaTime` litres from `currentFuelAmount`: the length of the frame the call lands in, not the second since the last call. At 60 frames per second that is about 0.001 litre per minute, and the loss depends on the frame rate.
- With the fix the factor is the interval of the invoke, 1 second (`FixFuelLeak.Seconds` in place of the `Time.get_deltaTime` call), so a broken tank loses 0.001 litre per second (0.06 litre per minute) at any frame rate. The subtraction is the one No wear and drain switches off, so with it on nothing is lost.

## Fix: Oil stays in an empty tank

Source: `src/Game/Car/FixEmptyTank.cs`, `src/Game/Car/FixEmptyTank.Patch.cs`.

Game behavior behind the mod Fix: Oil stays in an empty tank (`EmptyTankFix`), from the code of game 1.0.

- The mix of a fuel tank (`EngineComponent.fuelMix`, 0 none to 3 rich, with `fuelTillOilDown`, the litres until the next step) is a state of its own, not a share of the fuel. Burning fuel (`CarControleScript.Update`, `IgnitionLogic`, `EngineComponent.LeakFuel`) never changes it; only an oil bottle (+1 step) and the pump or a can (one step down per 3 litres) do. A tank that runs empty therefore keeps its mix, and the next litres from a can or the pump are mixed for free.
- The game finds the installed tank empty in four places: `CarLogic.OutOfFuel` (called by `CarControleScript.Update` every frame while the car is driven with a tank at 0 or below) and the clamps `currentFuelAmount = 0` of `CarControleScript.Update` (the key boost), and of two `IgnitionLogic` coroutines (starting the engine with an empty tank, the handbrake stop). A leak (`LeakFuel`) only stops at 0; the driving script then finds the tank empty.
- With the fix `FixEmptyTank.Empty` (a prefix of `OutOfFuel`) and `FixEmptyTank.Clamp` (replacing the clamps' store) set the installed tank's `fuelMix` to 0 and `fuelTillOilDown` to 3, and call `UpdateFuelEconomy`, `UpdatePerformanceAcceleration`, and `UpdatePerformanceTopSpeed` of the car, as `FuelSupplyRelay` does after a mix change. A tank already at mix 0 is left alone. Spare tanks and petrol cans keep their mix.

## Fix: Tyres cannot be cleaned

Source: `src/Game/Car/FixTyreCleaning.cs`, `src/Game/Car/FixTyreCleaning.Patch.cs`.

Game behavior behind the mod Fix: Tyres cannot be cleaned (`TyreCleaningFix`), from the code of game 1.0.

- A tyre's dirt is the alpha of its second child, referenced by `CarLogic.flWheelDirt`, `frWheelDirt`, `rlWheelDirt`, or `rrWheelDirt`. The sponge (`Sponge.Action`) picks the tyre by the position flags of the tyre's `FrameDirt` (`leftFrontTyre`, `rightFrontTyre`, `leftRearTyre`, `rightRearTyre`) to read how dirty it is, and `FrameDirt.Clean` tells the `Director` (the `director` field of the `FrameDirt`) to wash that position.
- The flags and the `director` are set only when the car is loaded (`CarPerformance.LoadTyreComponents`). `HoldingLogic`, which fits a tyre, sets only the `CarLogic` reference of the position. A tyre that is fitted to a position other than the one of its flags keeps those flags, so the sponge reads and washes the dirt of that other position; a tyre that had no `director` washes nothing.
- The sponge's branch for the front right tyre reads `rlWheelDirt` instead of `frWheelDirt`, so a clean rear left tyre makes the sponge refuse the front right one however dirty it is.
- With the fix the four fitting branches of `HoldingLogic` store through `FixTyreCleaning.FitFL`, `FitFR`, `FitRL`, and `FitRR`, which also set the tyre's flags (only the new position true) and its `director`, and the sponge's front right branch reads `frWheelDirt` (`FixTyreCleaning.FrontRightDirt`).

## Fix: Error when releasing the pump at the car

Source: `src/Game/Car/FixPumpRelease.cs`, `src/Game/Car/FixPumpRelease.Patch.cs`.

Game behavior behind the mod Fix: Error when releasing the pump at the car (`PumpReleaseFix`), from the code of game 1.0.

- When the fire button (or one of its two assigned keys) is released while the pump runs, `RefuelLogic.Update` calls `ActionPart2`, clears `isTriggered`, enables the player's `RigidbodyController` again, and then closes the lid of the petrol can it filled: `if ((PortableFuel)fuelTarget.GetComponent(...)) LidClose()`. `fuelTarget` is set only when the nozzle goes into a petrol can; filling the car leaves it null, so every refuel of the car ends with a NullReferenceException in `RefuelLogic.Update` at the release. Nothing visible goes wrong: the rest of that frame's `Update` would return anyway.
- With the fix that lookup is `FixPumpRelease.CanLookup`, which gives no component while `fuelTarget` is null, so the lid test is false and nothing is thrown; with a petrol can it is the game's lookup.

## Jack lowers without a tyre

Source: `src/Game/Car/QolJackOnBricks.cs`, `src/Game/Car/QolJackOnBricks.Rules.cs`, `src/Game/Car/QolJackOnBricks.Patch.cs`, `src/Game/Car/QolJackOnBricks.Info.cs`.

QoL > Car, key `JackOnBricks`. Game behavior behind the mod, from the code of game 1.0.

- `CarJack.JackUp` makes the car kinematic, lifts the jacked side (`CarJackReceiver.type` 1 left, 2 right), and opens that side's tyres for removal (`CarLogic.LeftTyresReadyForRemoval`/`RightTyresReadyForRemoval`). Loosening a tight bolt with the tyre iron (`TyreIron`) sets the jack's `preventJackReleaseFL`/`FR`/`RL`/`RR` of that wheel; tightening it clears the flag again. In the uncle's tyre tutorial all four flags are set from the start.
- While any of the four flags is set, `CarJack.JackDown` refuses (the stuck animation and sound) when a tyre of the jacked side is missing, lacks its part data, or has a loose bolt; the jack cannot be taken away then. Otherwise it lowers the side, calls `CarLogic.LeftTyresRestricted`/`RightTyresRestricted`, and makes the car non-kinematic, so it drops onto its wheels. `JackDown` is the only place that makes the car non-kinematic again.
- `LeftTyresRestricted`/`RightTyresRestricted` read both tyres of the side without a null check and throw a NullReferenceException when one is missing (with no flag set, for instance after loading a save with bricks); the car then stays kinematic.
- Without its tyre a hub keeps its `WheelCollider`, so a non-kinematic car stands on an invisible wheel there.
- Loading a save puts bricks (`CarPerformance.tyreCatalogue[0]`) under every hub whose saved tyre ID is 0 and makes the car kinematic (`CarPerformance.LoadTyreComponents`, see [Fix: Removed tyres in the save](#fix-removed-tyres-in-the-save)). Fitting a tyre on such a hub destroys its bricks (`HoldingLogic`, `CarPerformance.DestroyFLBricks` and the others).
- With the mod, `QolJackOnBricks.Down` runs `JackDown` itself. When a tyre of the jacked side is missing and the side's fitted tyre has a tight bolt (`QolJackOnBricksRules.Lowers`), it clears the four flags for that call and sets them back afterwards (the flag of a removed wheel keeps a tyre fitted later on that hub from going down with a loose bolt); a fitted tyre with a loose bolt still sticks the jack, and the uncle's tyre tutorial is left as it is. The garage jack at home is the tutorial's jack (`CarJack.isTutorial`); the game clears that flag only when the jack is placed while `Scene1_Logic.tyreTutorialFinished` is set, which no save keeps, so after a load at home it stays a tutorial jack. The mod therefore counts the tutorial as running only while the uncle has finished neither the tyre part nor the whole tutorial (`hasGivenTutorial`, loaded from `uncleTutorialCompleted`). `LeftTyresRestricted`/`RightTyresRestricted` run without the null dereference (`QolJackOnBricks.Left`/`Right`). After any `JackDown` that lowers the car while a tyre is missing, the mod waits until the car is still (from 0.5 s on, at most 4 s), puts the loader's bricks under every empty hub that has none, and makes the car kinematic, so it stands as after loading such a save until that side is jacked up, the tyres are fitted and tight, and the jack is lowered.

## Car can be pushed with the wheels turned

Source: `src/Game/Car/QolPushTurned.cs`, `src/Game/Car/QolPushTurned.Rules.cs`, `src/Game/Car/QolPushTurned.Patch.cs`, `src/Game/Car/QolPushTurned.Info.cs`.

QoL > Car, key `PushTurned`. Game behavior behind the mod, from the code of game 1.0.

- Holding the steering wheel from outside the car pushes it (`WheelLogic.EnterPushState`, `CarLogic.PushCarGo`): the brakes and the handbrake are released, the car takes the throttle, reverse, and steering keys as when driving, with a torque of 0.5 and a top speed of 10. Letting go (`CarLogic.PushCarStop`) applies the brakes and restores both values.
- A car that was driven and parked has 10000 more sideways friction on each wheel (`CarLogic.DrivingStop`; not after loading a save, see [Fix: Grip of the parked car](#fix-grip-of-the-parked-car)). Driving off takes it away (`DrivingGo`), `PushCarGo` does not. Straight on the wheels do not slip sideways, so it has no effect; the front wheels turn up to 35 degrees at low speed, and then this friction holds the car against the push.
- Backwards the push is weaker: below 7.5 km/h the forward key gives each driven wheel a torque of 3.75 (0.5 times the low-speed multiplier 5 times 1.5), the reverse key 1.0 (`WheelScriptPC.TorqueControle`). That moves the car slowly straight back and not at all with the wheels fully turned, whatever the sideways friction is.
- With the mod, `QolPushTurned.Torque` raises the backward torque to the forward one while the car is pushed (hook `WheelFixedUpdate` after `TorqueControle`), up to the same 7.5 km/h.
- With the mod, `QolPushTurned.Start` takes the 10000 off every wheel that has it when the push starts, and `QolPushTurned.Stop` puts it back on the same wheels when the push ends, so the car stands as firmly as before. A push the game refuses because a wheel is missing changes nothing. Fix: Grip of the parked car sees a wheel without the parked friction during the push and leaves it so.

## Radio stays on with the engine off

Source: `src/Game/Car/QolRadioKeyOff.cs`, `src/Game/Car/QolRadioKeyOff.Rules.cs`, `src/Game/Car/QolRadioKeyOff.Patch.cs`, `src/Game/Car/QolRadioKeyOff.Info.cs`.

QoL > Car, key `RadioKeyOff`. Game behavior behind the mod, from the code of game 1.0.

- The radio needs no key: `RadioFreqLogic.TurnRadioOn` needs an installed battery with condition above 0 and charge above 0 (or the engine running). It also works with the ignition key in the off position.
- With the engine off, `CarLogic.Update` drains the battery by 0.025 per second while `radioOn` (the same rate as the lights, the wipers, and the ceiling light, each on its own); with the engine running the radio costs nothing. When charge or condition reaches 0, `EngineComponent` calls `CarLogic.ElectricsOff`, which switches the radio off.
- `IgnitionLogic.TurnBack` turns the ignition back to the off position and, in that step, switches the radio off when `radioOn`. It runs when the engine is turned off by the key, after a failed start, and from `CarPerformance.EngineRemoved`, `CarburettorRemoved`, and `FuelTankRemoved` while the engine runs. It is the only place where the ignition switches the radio off.
- With the mod, `QolRadioKeyOff.TurnOff` replaces the `TurnRadioOff` call in `TurnBack`: it returns an empty enumerator while the installed battery has charge and condition above 0, and the game's own `TurnRadioOff` otherwise. A radio that played on a battery at charge 0 while the engine ran (allowed by the game) is still switched off when the engine stops, as the game's switch-off for the flat battery has already happened. The knob, the Key bindings extended key, and `ElectricsOff` still switch the radio off; starting the engine keeps the radio on as in the game.
