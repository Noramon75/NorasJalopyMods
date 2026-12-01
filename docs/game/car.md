# Car

Mods of the player's car (`src/Game/Car`): wear and consumption, dirt, the odometer, the ignition, closing parts when driving off, the key, the wing mirror, paint, the Laika driver, and the third-person view. Facts are derived from the code and the scene data of game 1.0 unless a check in game is named. Checked in game (game 1.0): Close boot and bonnet and Close doors when driving off, Paint the whole car, and Insert the key when getting in (from the hand and from the sun visor) work.

## No engine wear or window cracks, No tyre wear, Unlimited fuel and oil, Unlimited water, Unlimited battery charge

Source: `src/Game/Car/CheatNoWearAndDrain.cs`, `src/Game/Car/CheatNoWearAndDrain.Patch.cs (the sites and their categories)`; the shared hook is `src/Game/Shared/Hooks/WearSites.cs`.

Stops consumption and wear: fuel, water, fuel-oil mix, battery charge, and part condition stay at their current level.

Version 2.0 splits the mod by what is kept, using the same sites and their categories (`src/Game/Car/CheatNoWearAndDrain.Patch.cs`):

| Mod | Category | What wears or drains (game 1.0 code) | Sites |
|---|---|---|---|
| No engine wear or window cracks | Parts | engine block, carburettor, air filter: driving wear in their `…DurabilityLossCalc` (also while reversing, 3 sites found in 2.0); collisions in `CarCollisions.ApplyDamage` for engine block, air filter, carburettor, fuel tank, water tank, ignition coil, and battery (the battery's condition, not its charge). Fuel tank, water tank, ignition coil, and battery wear only in collisions. A collision also lowers the car's total condition `CarPerformance.carCondition` directly in `CarCollisions.OnCollisionEnter`: the window cracks show `1 − carCondition / carDurability` (`CarLogic.CarDamageUp`, six `glassdamage` overlays), so without this site a crash cracked the windows although no part lost condition. The cracks are not saved; the game recomputes them from the parts' conditions after loading, fitting, or repairing a part, so cracks of parts worn before the mod stay until those parts are repaired. | 14 |
| No tyre wear | Tyres | `TyreDurabilityLossCalc`, skidding, potholes | 45 |
| Unlimited fuel and oil | FuelAndOil | fuel use, the fuel-oil mix, fuel leaks | 13 |
| Unlimited water | Water | the water tank: washer spray (`CarLogic.WaterSpray`) and leaks; the game has no radiator or coolant | 2 |
| Unlimited battery charge | Battery | battery charge: radio, wipers, lights, ceiling light with the engine off, horn, cranking | 10 |

The quality-of-life mod "No battery drain while the engine runs" uses the battery sites too and cannot be combined with Unlimited battery charge. Not covered: `Shop.ReturnAllToShelf` subtracts the fuel used during a shop's test drive (left as it is).

### Version 1.2.1

> Describes the game behavior behind this mod and its implementation in version 1.2.1 (PowerShell patcher; the paths below refer to commit `5a1e2d9`). Version 2.0 reimplements the mod; its hook is listed in [architecture.md](../architecture.md#hooks).

The sections below describe version 1.2.1.

#### Target

- Game: Jalopy, Steam App 446020, game version 1.0.
- File: `Jalopy_Data/Managed/Assembly-UnityScript.dll`, 2,094,080 bytes. Not `Assembly-CSharp.dll`.
- SHA-256 original: `806b95c905b517ceb7c82adc18e4e46f051c51afc55fa20b244350637a67ec9f`
- SHA-256 of the old byte patcher's result (No Wear v1.1): `97b589e88922382f5524716c93ea2a4329f9bba02a714de7758e5a97812edbe2`

The positions are valid only for this exact file and must never be applied to another game version.

#### Edits

No Wear replaces 80 arithmetic instructions in 23 methods with `pop`:

- 79 times `sub` (`0x59`), once `add` (`0x58`, in `CarControleScript::CalculateSpeed`, `currentFuelAmount`).
- `src/main/lib/NoWear.ps1` lists each site with its absolute file offset in the original DLL, the MethodDef row id, the IL offset within the method, and the original opcode. The patcher applies the edits with Mono.Cecil by row id and IL offset; the file offsets are used only to undo the old byte patcher (until v1.1 the edits were written as single bytes at those offsets).
- The row ids and IL offsets were derived from the file offsets with a disassembly of the original DLL (method body header plus code range). Applying them with Cecil gives the same instructions as the old byte patch in all 23 methods (`src/test/Test-JalopyMod.ps1`).

A typical update is `ldfld <field>; <load amount>; sub; stfld <field>`. `sub` consumes both values and pushes the result; `pop` discards the amount and leaves the loaded field value on the stack, so the field is written back unchanged. Nothing is refilled or repaired; low values stay low.

| Field (comment in the script) | Edits | Meaning |
|---|---:|---|
| `condition` | 55 | part condition and wear |
| `charge` | 10 | battery charge: `CarLogic.Update` drains 0.025 per second each for radio, wipers, headlights or hazard lights, and ceiling light while the engine is off (also on the title screen, whose car plays the radio); further sites in `CarHorn.Update` and `IgnitionLogic.Update` |
| `currentFuelAmount` | 5 | fuel in the tank |
| `fuelMix` | 4 | fuel-oil mix |
| `fuelTillOilDown` | 4 | counter for mix degradation |
| `currentWaterCharges` | 2 | water supply |

The field comments come from the original analysis, which attributed the sites to tyres, engine, air filter, carburettor, leaks, potholes, and collisions among others. The methods are named in `src/main/lib/NoWear.ps1`. Before extending or changing the edit list, disassemble the affected methods (ILSpy or dnSpyEx) and check field references, operand order, and control flow; suppressing the single `add` in particular may affect another update path.

#### What it does not touch

All 80 sites store into `EngineComponent` consumption fields only: `condition` (55), `charge` (10), `currentFuelAmount` (5), `fuelMix` (4), `fuelTillOilDown` (4), `currentWaterCharges` (2) (checked against the instruction after each site). The day-night clock is `DNC_DayNight` in `Assembly-CSharp.dll`, which the patcher does not change. In game 1.0 the clock stops at 7:30 in the morning (`isMorning`, `isPaused`) until a new route is started (`RouteGenerator.SetWeather`) or a border gate opens (`BorderLogic.OpenGate`); the day counter grows when the player sleeps (`BedLogic`) or the running clock passes midnight.

#### Verification status

- Binary: applied to the original DLL in memory, all 80 original bytes matched and the patched hash was reached; reverting all edits reproduced the original hash.
- In game (byte patcher 1.1): a drive to Dresden and beyond without the fuel level dropping, parts stayed at full condition.
- Checked in game (app 2.0.0-prev): with No Wear battery (now Unlimited battery charge) and the mod messages on, "No Wear kept battery from wearing" already appeared on the title screen.
- Checked in game (app 2.0.0-prev): No Wear checked with tyres off and the other parts on, then tyres on; the windows' cracks follow the parts' condition (not checked since the collision site was added). Not checked in game: water, fuel-oil mix, every damage path, switching off on Windows, and the achievements "There, and back again." and "It's a Classic".

## No battery drain while the engine runs

Source: `src/Game/Car/QolBatteryWhileEngineRuns.cs`, `src/Game/Car/QolBatteryWhileEngineRuns.Info.cs`. Not checked in game.

- Battery: the charge drains with the engine off through radio, wipers, lights, and ceiling light (`CarLogic.Update`, 0.025 per second each) and while cranking (`IgnitionLogic.Update`); the horn drains always (`CarHorn.Update`). Nothing charges the battery. No battery drain while the engine runs therefore stops the horn drain while the engine runs; it is not combinable with Unlimited battery charge, which stops every drain.

## Horn never breaks

Source: `src/Game/Car/QolHornNeverBreaks.cs`, `src/Game/Car/QolHornNeverBreaks.Info.cs`, `src/Game/Car/QolHornNeverBreaks.Patch.cs`. Patched IL checked by the tests; not checked in game.

- Game 1.0: `CarHorn.Update` adds the frame time to `timeOn` while the horn sounds; at 15 seconds it calls `BreakHorn`, which sets `isDead` (from then on `Trigger` plays only `hornDeadAudio`) and sends `HornDead` to the Steam object, which unlocks the achievement "Hear me Roar" ("Use the horn till it burns out"). `isDead` is not saved: a broken horn works again after the next load.
- The mod: the constant 15 of that check goes through `QolHornNeverBreaks.BreakSeconds`, which returns infinity while the mod is on, so `BreakHorn` is never called and the horn sounds as long as it is held. Off, it returns the 15 unchanged. The horn's battery drain stays (No battery drain while the engine runs and Unlimited battery charge cover it). Red trophy: the mod prevents "Hear me Roar".

## Fix: Heavier car uses more fuel

Source: `src/Game/Car/FixFuelWeight.cs`, `FixFuelWeight.Info.cs`, `FixFuelWeight.Patch.cs`. QoL > Car, switch `FuelWeightFix`, a fix of a game error.

- Game behavior (game 1.0, from the code): the fuel used per second is `currentSpeed / (R * 100)` litres, with `R = actualFuelConsumptionRate`, the distance per litre. `CarPerformance.UpdateFuelEconomy` sets R from the carburettor's rate (stock 25), its wear and the oil mix, and then adds `totalCarWeight * 0.0125`, so every kilogram of parts, cargo, and extras makes the car more economical (stock parts, 72 kg: +0.9; 100 kg more: +1.25).
- With the fix the weight is subtracted instead: the constant 0.0125 goes through `FixFuelWeight.WeightFactor`, which gives -0.0125 while the mod is on. With stock parts the car goes about 7 % less far on a litre, with 100 kg of cargo about 12 % less than without the fix.
- The game works R out at a load and whenever parts, fuel, or cargo change (`UpdateFuelEconomy`), so a change of the switch in a running game takes effect then.

## Realistic oil

Source: `src/Game/Car/QolRealisticOil.cs`, `.Rules.cs`, `.Info.cs`, `.Patch.cs`. QoL > Car, switch `RealisticOil`.

- Game behavior (game 1.0, from the code): the oil in the fuel (`EngineComponent.fuelMix` of the tank: 0 none, 1 lean, 2 optimal, 3 rich; at the pump every 3 litres lower it one step, a two-stroke oil bottle raises it one step) acts only in `CarPerformance`: the distance per litre (`UpdateFuelEconomy`, only while the engine runs when it is worked out) +20 % / +10 % / 0 / -10 %, the top speed (`UpdatePerformanceTopSpeed`) +5 % / +2.5 % / 0 / -15 %, and the acceleration value (`UpdatePerformanceAcceleration`, lower is quicker) -20 % / -10 % / 0 / +10 %. Besides that only the warnings, the texts, and the engine's pitch use it; it causes no wear. So no oil is best in every respect.
- With the mod: range 0 / +20 % / +10 % / -10 %, top speed -15 % / 0 / +2.5 % / +5 %, acceleration value +10 % / 0 / -10 % / -20 % (none, lean, optimal, rich): lean goes farthest, rich is strongest but thirsty, no oil is weakest. Postfixes on the three methods take the game's factor out of the computed value and put the mod's in, under the game's own conditions; the top speed and torque of the driving script are set again as the game sets them. The weight term of the fuel economy (and Fix: Heavier car uses more fuel) is kept out of the rescale.
- Sound: the engine's pitch by mix (`CarLogic` when the engine starts and stops, `IgnitionLogic` when the key starts it) is higher with no oil (pitch / 0.9) and lean (/ 0.95); for rich the game means a lower pitch (/ 1.1), but its blocks compare the mix with 2 twice, so rich sounds like optimal. With the mod the second compare goes through `QolRealisticOil.RichMix` (3), and rich gets the lower pitch.
- The game works these values out at a load and when fuel, oil, parts, or cargo change, so a change of the switch in a running game takes effect then.

## Car never dirty

Source: `src/Game/Car/CheatCarNeverDirty.cs`, `src/Game/Car/CheatCarNeverDirty.Patch.cs`. Checked in game (game 1.0): works. The sponge mods are in [items.md](items.md#unlimited-sponge-super-cleaner).

- Dirt is the alpha of overlay objects on the car (`CarLogic`): 10 body parts, 3 layers of the front window, 4 further windows, and the 4 wheels.
- It rises in three places:
  - driving on dirt roads (collider tag `Dirt`) or grass at more than 5 speed while it does not rain: `CarLogic.Update` adds a rate per frame to wheels (up to 1.0) and body (up to 0.5); mudguards halve the rates;
  - puddles: `PuddleLogic.OnTriggerEnter` calls `Director.<Wheel>PuddleSplash/Glide`, which fade the alphas up (`Director.*DirtUp`);
  - loading a save restores the saved alphas (`CarLogic` start coroutine, `CarPerformance.LoadTyreComponents`).
- Rain washes the car slowly in `CarLogic.Update`.
- Car never dirty sets the rates to 0, skips the puddle methods, and loads every dirt level as 0, so the car is clean after loading and the next save stores it clean. A tyre fitted from storage keeps the dirt it has.

## No particles from the car

Source: `src/Game/Car/GfxNoCarParticles.cs`, `src/Game/Car/GfxNoCarParticles.Patch.cs`. A Graphics mod: it changes only what is drawn. Not checked in game.

Key `NoCarParticles`. Until version 2.2 the mod was called No dust clouds, with the key `NoDustClouds`; a `mods.ini` with the old key is still read (`src/Shared/Config/SettingsMigration.cs`), and the app writes the new one.

- `SkiddingScript.Update` plays two particle systems per wheel above a speed of 10: `skidMudSmoke` on dirt roads (tag `Dirt`) and `skidGrassSmoke` on grass. The mod leaves out both: the mud smoke (the dust of the dirt roads) and the grass smoke.
- The white tyre smoke when a wheel skids (braking, spinning) comes from the legacy emitters `skidSmoke` and `skidWetSmoke` of each wheel's `SkiddingScript` (`SmokeRL`/`SmokeRR`, `WaterSmokeRL`/`WaterSmokeRR` on `FrameHolder`), which `SkiddingScript.Update` switches on and off. The exhaust is `CarLogic.exhaust`, set active when the engine starts (`EngineTurnedOn`) and inactive when it stops. At the start of the game scene (`SceneStart`) the mod switches the renderers of these objects off, so the game's own switching runs on and draws nothing.
- The engine's damage smoke, the dirt on the car, skid marks, grip, tyre wear, and sounds stay as they are.

## Odometer

The odometer mods are made for the odometer, as the project rules require; with them off, the game counts as before. Not checked in game: a check needs more than 200 km, so they are verified by code and unit tests only.

- `CarControleScript.CalculateOdometer` adds the distance the car moved each frame (while the wheels turn) to the float `totalDistance`; `CarLogic.UpdateOdometer` shows `Round(totalDistance / 32)`, checked every 32 units. The value is saved as `odometerTotalDistance`.
- A route segment is about 1000 units, which the map shows as 70 km and the odometer counts as about 31 km plus the bends (a 210 km route added about 120 km).

### Map distance on odometer

Source: `src/Game/Car/QolOdometerMapKm.cs`, `src/Game/Car/QolOdometerMapKm.Patch.cs`.

- Map distance on odometer divides by 22 instead of 32, calibrated in game: with 18.3, the route Dresden to Sturovo (350 map km) added 420; roads are not straight and segments differ, so it stays an estimate. The saved distance stays the real one, so the mod can be switched off again; it makes the driving achievements come sooner. The odometer still steps by 1, so the exact 999,999 of the achievement "It's a Classic" is not skipped.

### Fix: Odometer

Source: `src/Game/Car/FixOdometer.cs`, `src/Game/Car/FixOdometer.Patch.cs`.

- A float keeps 24 bits: above 8,388,608 units (262,144 on the odometer) a frame step below half a unit is lost, above 16,777,216 (524,288) a step below one unit, so at normal frame rates the odometer stops and 999,999 is out of reach. Odometer fix keeps the sum in a double (`FixOdometer.Add`) and writes it into the game's float, which is saved as before; after loading, the double starts from the saved float (at most two units lost per load).

## Automatic ignition

Source: `src/Game/Car/QolAutoIgnition.cs`, `src/Game/Car/QolAutoIgnition.Patch.cs`. Not checked in game yet; it is built from the decompiled code of game 1.0.

The ignition in game 1.0 (`IgnitionLogic`):

- A click on the key sends the message `Trigger`, a coroutine. It does nothing while hand slot 1 holds anything. Its key test `transform.parent.GetChild(1)` always passes (see [controls.md](controls.md#how-it-works)). Outside the driver's seat (`seatObj`'s `SeatLogic.isSat`) or with `preventIgnition` (set at the border) it plays the error sound. With the key at position 0 it turns the key to position 1 (`currentPos`) one frame later and draws a hold time of 0.5 to 1.0 s; with the key at position 1 the click turns the engine off (`TurnBack`).
- `IgnitionLogic.Update` cranks while the mouse button (or the interact keys `assignedInputStrings[16]`/`[17]`) is held and the cursor is on the key (`isGlowing`). Cranking drains 0.1 battery charge per second. Once the hold time is reached, `IgnitionGo` starts the engine; it first takes the start fuel, and with an empty tank the engine splutters and the key turns back. Without a carburettor, without a fuel tank, or with a wheel missing, `IgnitionGoAndFail` runs instead and turns the key back after 0.6 s. With an empty or broken battery or a broken ignition coil the game shows its warnings and makes no progress; without an engine block it cranks without end. There is no random start chance.
- Letting go before the start turns the key back. After a failed start the player must click again.
- Driving mode (`RigidbodyController.driving`) needs the engine: the steering wheel (`WheelLogic.Trigger`) and the handbrake lever (`HandbrakeLogic.Trigger`) call `CarLogic.DrivingGo` only while `CarLogic.engineOn` is set. The engine goes off only through `TurnBack`, which calls `DrivingStop`. So with the engine off the player is never in driving mode, and the accelerate and reverse keys do nothing in the driver's seat.

With Automatic ignition on:

- In the driver's seat, with the key inserted and the engine off, pressing a key bound to accelerate or reverse (`assignedInputStrings[8]` to `[11]`, W and S by default) sends the ignition its `Trigger`, like a click. While that key is held, the ignition's hold, release, and "cursor on the key" checks count it as the held mouse button. These are the same hooks Extra key bindings uses for its ignition key (`QolExtraButtons.IgnitionHeld`, `IgnitionReleased`, `IgnitionHovered`); they act for this mod also while Extra key bindings is off. Battery, fuel, parts, the hold time, and the sounds stay the game's.
- Letting go stops cranking and turns the key back, as with the mouse. Because the key reaches position 1 only a frame after `Trigger`, a short tap would end before the game's release check could see it and leave the key turned; the mod therefore reports "released" on every frame of its start while no such key is held. A failed start is not repeated while the key is held; a new press starts a new attempt.
- Once the engine runs with the key still held, the mod sends the steering wheel its `Trigger`, so the car drives off at once. The wheel's click then does what it always does: `CarLogic.DrivingGo` releases the handbrake (lever animation and sound), lets the camera follow the car, hides the exit sign, sets driving mode, lets the uncle react as to a handbrake release, and takes a car jack under the car out. The mods that hook `DrivingGo` act as well: Close boot and bonnet and Close doors when driving off close them. It is skipped while the handbrake lever is not at its applied position (the wheel's click would stop driving then), with `preventHandBrake`, and at the border (`Director.isSatAtBorder`), where the wheel plays its error sound.
- Nothing happens when the engine already runs, the key is not inserted (an `ObjectPickup` under the key's drop-off point, as `QolExtraButtons.KeyChild` tests), hand slot 1 holds an item, the ignition is busy (key not at position 0), or `preventIgnition` is set. Insert the key when getting in puts the key in when the player sits down, so the first press can start the engine.
- With debug messages on, the lines start with `Automatic ignition:`: `turning the key`, `engine started`, `driving mode on`, `the engine did not start`, `start attempt ended, key released`, `the ignition did not react` (no turn within 1 s), and the reasons for doing nothing: `not in the driver's seat`, `the engine is running` (seated, not driving), `the ignition is busy`, `the ignition is blocked (border)`, `no key inserted`, `hand not empty`, `driving mode not entered (…)`.
- Gamepads are not covered: the mod reads only the keyboard keys of the game's binding, not the gamepad's axes.
- Implementation: `src/Game/Car/QolAutoIgnition.cs` (the wheel's click and its checks in `src/Game/Shared/Lookups/SteeringWheel.cs`, shared with Drive on after border control), a prefix `QolAutoIgnition.Tick(this)` in `IgnitionLogic.Update`. It changes no speed, odometer, achievement, or route logic; the car drives with the game's own torque.

## Close boot and bonnet when driving off, Close doors when driving off

Source: `src/Game/Car/QolCloseBootAndBonnet.cs`, `src/Game/Car/QolCloseDoors.cs`, `src/Game/Car/HelperCloseDoor.cs` with their `.Info.cs` files; the shared hook is `src/Game/Shared/Hooks/CarDrivingGo.cs`.

- Driving off: the handbrake lever (`HandbrakeLogic.Trigger`) and the handbrake key (`WheelLogic.Trigger`) both end in `CarLogic.DrivingGo`. Close boot and bonnet and Close doors when driving off send `Trigger` to the parts there (`SendMessage`, as the game closes the boot at the border). `Trigger` is a coroutine that toggles, so it is sent only to a part that is open: `DoorLogic.open`, and `BonnetLogic.open`, which is private and read by reflection (a closed but popped bonnet is opened by `Trigger`). Locked doors (`isLocked`) only rattle and are skipped; the passenger's door may be missing before the replacement door is fitted. The closing coroutines also fold the tool rack in the boot and the water tank lid under the bonnet. Works in game.

## Insert the key when getting in

Source: `src/Game/Car/QolInsertKey.cs`, `src/Game/Car/QolInsertKey.Patch.cs`.

- Getting in: `SeatLogic.Trigger` (the click on the driver's seat) first runs `DragRigidbody.DropAllItems`, which throws everything out of the hands except a car key in slot 1, then seats the player. Insert the key when getting in is a postfix there and moves the car key (the pick-up named `CarKey`, `objectID` 0) into the ignition from the hand or from the sun visor: the visor (`Frame/L_Sunguard/L_Door_001`, `MirrorLogic`) holds it in its child `CarKey Holder` and keeps it in `MirrorLogic.keyHolder`, which picking the key up clears (`ObjectPickup`); the mod clears it too. The ignition's holder is the drop-off point `IgnitionLogic` tests, `transform.parent.GetChild(1)` ([controls.md](controls.md)). The mod clears the hand slot and sets the end state of `ObjectPickup.DropOffSecure` directly: layers `Default`, parent the ignition holder at its `posAdjust`/`rotAdjust`, `targetDropOff` and the holder's `targetObject` set, the holder's `DropOff` message (occupied, collider off, `placedAt`), `AllowFunctionality`. Sending the key the `DropOff` message instead made its 0.2 s iTween fail on every physics step (`NullReferenceException` in `iTween.ApplyMoveToTargets`), so it stayed in the hand. A key already in the ignition, or neither in the hand nor at the visor, is left alone (with debug messages the log says where it is). The ignition is not triggered, so the engine does not start.

## Wing mirror position

Source: `src/Game/Car/QolMirrorPosition.cs`, `src/Game/Car/QolMirrorPosition.Patch.cs`. The first version also moved the sun visors and the rear-view mirror; since then it acts on the wing mirror only. Not checked in game after that change (position 2 after loading).

- Mirror: an adjustable mirror (`MirrorLogic`) toggles on a click between two rotations (`currentPos` 0 and 1, `positionRotation[0]` and `[1]`); after loading it is always in position 0. Wing mirror sets position 1 at the start (`MirrorLogic.Start`), without the animation and sound of a click. `MirrorLogic` also moves the rear-view mirror and both sun visors (in a game log: `Mirror L Sunguard`, `Mirror R Sunguard`, `Mirror RV Mirror 001`, `WingMirror`); the mod acts only on the object whose name contains `WingMirror`.

## Paint the whole car

Source: `src/Game/Car/QolPaintWholeCar.cs`, `src/Game/Car/QolPaintWholeCar.Patch.cs`.

- Paint: `PaintCan.Update` writes the sprayed part's `material.color` and `_SpecColor` (metallic cans only `_SpecColor`) every painting frame, plus those of the targets of its `paintCanRelay`. Paint the whole car copies the result to the part's group, right after `ammo` is reduced (ammo use unchanged). Outside: the car object and its relay targets (frame), and the meshes of bonnet, boot lid, both doors (the parents of `bonnetObj`, `bootLid`, `leftDoor`, `rightDoor`), roof, and both headlights. Interior: floor (`carInterior`), `lDoorInterior`, `rDoorInterior`, `trunkInterior`. The groups follow the paint parts of the save code, so the saved colours are uniform too. The headlights are saved as paint parts of their own; their only material is the custom paint `Trabbi_CustomPaintLHLight`/`RHLight` on the housing mesh (`FR_HeadLight_005`, scene data), the glass and the light colour are not painted, so they count as body parts (the frame yes, not the glass). Works in game, headlight housings included.

## Laika driver

Source: `src/Game/Car/QolLaikaDriver.cs`, `src/Game/Car/QolLaikaDriver.Info.cs`.

QoL > Car, three-way switch `LaikaDriver`: off (`game`), third person (`thirdperson`), in the car (`seated`). The game's own driver figure (helmet, Laika overall) sits in the driver's seat of the player's car: hands in his lap, and on the steering wheel while the player drives. In the first-person view (with "in the car") his head and neck are gone: the head and hair renderers (the helmet) are off and the neck bone is shrunk to nothing, so nothing stands up from the shoulders; the camera sits in his place, and looking back would show only the inside of the helmet and the neck. In the third-person view he is whole. Game behavior it relies on and its implementation, derived from the code and scene data of game 1.0 and checked in game.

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
  - While driving: the left arm is bent onto the rim by a two-bone solve (upper arm, forearm, wrist) at ten o'clock, elbow down and out, with the wrist 0.6 hand lengths short of the rim so that the hand lies on it; its hand keeps the seated pose's orientation. The right arm, down to the finger and thumb bones (the thumb hangs from the forearm in this skeleton), becomes the mirror image of the left one across the car's middle plane; how each right bone's axes relate to the mirrored left bone's is taken once from the body mesh's symmetric bind pose. The right arm is then solved again to put its wrist at the mirror image of the left wrist across the wheel's middle plane, since the shoulders are not symmetric to the wheel, and the hand, fingers, and thumb get back their mirrored orientation.
  - The traffic drivers' wheel pose fits the same skeleton at half size, but it raises the knees and arms towards the first-person camera and is made for the Lada's wheel, so it is not used.
- Visibility: shown while the player sits in a seat of this car or drives it, one second after sitting down (the game's getting-in movement), hidden at once when the player gets up; with "third person" only while the third-person view is on as well (`GfxThirdPerson.Active`, mod Third-person view). Hidden means the figure's renderers are off; its Animator runs on (culling mode AlwaysAnimate), so it is in pose when it appears.
- With debug messages on it logs, prefixed "Laika driver:", the positions of pelvis, head, hands, knees, seat, wheel, and grip points in `FrameHolder` space after each pose change, the leg turns, and every shown/hidden change.

## Third-person view

Source: `src/Game/Car/GfxThirdPerson.cs`, `src/Game/Car/GfxThirdPerson.Patch.cs`.

Behavior of the mod Third-person view and the game behavior it relies on, derived from the code of game 1.0. Checked in game (version 2.0 preview): the view switches; the first version showed the car only from the side and could not be turned; the orbiting camera with a tilt of 10 degrees is confirmed.

- The player camera (tag `MainCamera`) carries `MouseLook` (pitch), `HeadBobber`, and `DragRigidbody`, which casts every interaction ray from it; its parent, the player, carries `MouseLook` (yaw) and `RigidbodyController`, which rewrites the camera's local height every physics step. While seated the chain is car → `SeatLogic.seatLoc` → player → camera; `SeatLogic.isSat` is set when sitting down starts and cleared when getting out starts.
- The game uses V only on its key binding page; a game action bound to V by the player would fire as well.
- The mod adds a component to the player camera (`GfxThirdPerson.Attach`, prefix in `RouteGenerator.Start`). While the player sits in the car and the game is not paused, V toggles the view. The camera is moved only for rendering: `OnPreCull` sets the third-person pose and the end of the frame restores the seat pose. The camera orbits a point 0.8 m above the car's origin at 7.2 m, in the direction the player looks from the seat, tilted down by 10° (25° at first, lowered later): looking ahead puts it behind and above the car, and the mouse turns it around the car within the seat's look limits. The car model's forward axis points sideways (the fixed pose behind the car along that axis showed the car from the side), so the pose follows the look direction instead. All game logic therefore sees the seat: interaction rays, mouse look, rain, and sound stay as in first person, and the mouse still aims from the seat in third person.
- The travel book is shown in first person while it is open. The choice stays while the player gets out and in again, for the game session.
- While the view is behind the car, the crosshair and the hover cursors (hand, push, paint, …) are not shown, since they mark what the mouse aims at from the seat. They are the hardware mouse cursor: the objects in `DragRigidbody.cursors` (`VfAnimCursor` of Assembly-CSharp, below the scene object `Cursors`: `CursorOff`, `CursorUSE`, `CursorHover`, `CursorPush`, `CursorPaint`, `CursorForceOff`) set their texture with `Cursor.SetCursor` when the game activates one per hover state and when an animated one changes frame; the crosshair is one of them. The mod sets a transparent cursor texture every frame after the game while the view is behind the car; when the view returns to the seat, the active cursor object sets its own texture again. The game's switching of the cursor objects is not touched (switching their scripts off instead left the last cursor, such as the hand, on screen).
