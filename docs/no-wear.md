# No Wear and No Drain

> Describes the game behavior behind this mod and its implementation in version 1.2.1 (PowerShell patcher; the paths below refer to commit `5a1e2d9`). Version 2.0 reimplements the mod; its hook is listed in [architecture.md](architecture.md#hooks).

Stops consumption and wear: fuel, water, fuel-oil mix, battery charge, and part condition stay at their current level.

## Version 2.0: No Wear and No Drain

Version 2.0 splits the mod by what is kept (user, 2026-11-27), using the same sites and their categories (`src/Core/NoWearSites.cs`):

| Mod | Category | What wears or drains (game 1.0 code, checked 2026-11-27) | Sites |
|---|---|---|---|
| No engine wear or window cracks | Parts | engine block, carburettor, air filter: driving wear in their `…DurabilityLossCalc` (also while reversing, 3 sites found in 2.0); collisions in `CarCollisions.ApplyDamage` for engine block, air filter, carburettor, fuel tank, water tank, ignition coil, and battery (the battery's condition, not its charge). Fuel tank, water tank, ignition coil, and battery wear only in collisions. A collision also lowers the car's total condition `CarPerformance.carCondition` directly in `CarCollisions.OnCollisionEnter` (found 2026-11-28): the window cracks show `1 − carCondition / carDurability` (`CarLogic.CarDamageUp`, six `glassdamage` overlays), so without this site a crash cracked the windows although no part lost condition. The cracks are not saved; the game recomputes them from the parts' conditions after loading, fitting, or repairing a part, so cracks of parts worn before the mod stay until those parts are repaired. | 14 |
| No tyre wear | Tyres | `TyreDurabilityLossCalc`, skidding, potholes | 45 |
| Unlimited fuel and oil | FuelAndOil | fuel use, the fuel-oil mix, fuel leaks | 13 |
| Unlimited water | Water | the water tank: washer spray (`CarLogic.WaterSpray`) and leaks; the game has no radiator or coolant | 2 |
| Unlimited battery charge | Battery | battery charge: radio, wipers, lights, ceiling light with the engine off, horn, cranking | 10 |

The quality-of-life mod "No battery drain while the engine runs" uses the battery sites too and cannot be combined with Unlimited battery charge. Not covered: `Shop.ReturnAllToShelf` subtracts the fuel used during a shop's test drive (left as it is).

The sections below describe version 1.2.1.

## Target

- Game: Jalopy, Steam App 446020, game version 1.0.
- File: `Jalopy_Data/Managed/Assembly-UnityScript.dll`, 2,094,080 bytes. Not `Assembly-CSharp.dll`.
- SHA-256 original: `806b95c905b517ceb7c82adc18e4e46f051c51afc55fa20b244350637a67ec9f`
- SHA-256 of the old byte patcher's result (No Wear v1.1): `97b589e88922382f5524716c93ea2a4329f9bba02a714de7758e5a97812edbe2`

The positions are valid only for this exact file and must never be applied to another game version.

## Edits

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

## What it does not touch

All 80 sites store into `EngineComponent` consumption fields only: `condition` (55), `charge` (10), `currentFuelAmount` (5), `fuelMix` (4), `fuelTillOilDown` (4), `currentWaterCharges` (2) (checked against the instruction after each site, 2026-11-26). The day-night clock is `DNC_DayNight` in `Assembly-CSharp.dll`, which the patcher does not change. In game 1.0 the clock stops at 7:30 in the morning (`isMorning`, `isPaused`) until a new route is started (`RouteGenerator.SetWeather`) or a border gate opens (`BorderLogic.OpenGate`); the day counter grows when the player sleeps (`BedLogic`) or the running clock passes midnight.

## Verification status (2026-11-26)

- Binary: applied to the original DLL in memory, all 80 original bytes matched and the patched hash was reached; reverting all edits reproduced the original hash.
- In game (byte patcher 1.1, user report): a drive to Dresden and beyond without the fuel level dropping, parts stayed at full condition.
- In game (user, 2026-11-27, app 2.0.0-prev): with No Wear battery (now Unlimited battery charge) and the mod messages on, "No Wear kept battery from wearing" already appeared on the title screen.
- In game (user, 2026-11-27, app 2.0.0-prev): No Wear checked with tyres off and the other parts on, then tyres on; the windows' cracks follow the parts' condition (collision site added 2026-11-28, no result recorded). Not checked in game: water, fuel-oil mix, every damage path, switching off on Windows, and the achievements "There, and back again." and "It's a Classic".
