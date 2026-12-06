using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Scrapyard gate always works.
    public static class CheatScrapyardGate
    {
        // Replaces Random.Range(0, 8) in ScrapYard.DefineLockSystem, the roll that breaks one part
        // of the gate at the scrapyard entrance (fuel tank, battery, engine, carburettor). With
        // Scrapyard gate always works the roll matches no case, and the four parts get just what
        // one opening needs: condition 1, 1 litre fuel, 10 % charge (GateOpen
        // uses 1 fuel and 10 charge). The gate has no water tank.
        public static int GateLock(int min, int max, ScrapYard yard)
        {
            if (!Settings.On(ModKeys.ScrapyardGate) || yard == null) { return Random.Range(min, max); }
            foreach (GameObject part in new[] { yard.gateGasTank, yard.gateBattery, yard.gateEngine, yard.gateCarburettor })
            {
                EngineComponent c = part == null ? null : part.GetComponent(typeof(EngineComponent)) as EngineComponent;
                if (c != null) { c.condition = Mathf.Min(1f, c.durability); }
            }
            EngineComponent tank = yard.gateGasTank == null ? null : yard.gateGasTank.GetComponent(typeof(EngineComponent)) as EngineComponent;
            if (tank != null) { tank.currentFuelAmount = 1f; }
            EngineComponent battery = yard.gateBattery == null ? null : yard.gateBattery.GetComponent(typeof(EngineComponent)) as EngineComponent;
            if (battery != null) { battery.charge = 10f; }
            Log(Level.Info, "Scrapyard gate: all parts work (condition 1, 1 l fuel, 10 % charge)");
            return 99;
        }
    }
}
