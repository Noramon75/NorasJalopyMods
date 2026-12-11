using System;
using UnityEngine;

namespace NorasJalopyMods
{
    // Fix: Error when releasing the pump at the car (key PumpReleaseFix). When the fire button is
    // released while the pump runs, RefuelLogic.Update closes the lid of the petrol can it fills:
    // "if ((PortableFuel)fuelTarget.GetComponent(...)) LidClose()". fuelTarget is set only when the
    // nozzle goes into a petrol can; filling the car leaves it null, so every refuel of the car
    // ends with a NullReferenceException at the release (docs/game/car.md). Nothing after the lookup
    // is skipped by it in that frame, so the error is only one in the log.
    public static class FixPumpRelease
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.PumpReleaseFix);

        // Replaces that GetComponent call: no can (fuelTarget null) gives no component, so the lid
        // test is false; otherwise the game's lookup.
        public static Component CanLookup(GameObject target, Type type)
        {
            if ((object)target == null && on.On) { return null; }
            return target.GetComponent(type);
        }
    }
}
