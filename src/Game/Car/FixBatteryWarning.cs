namespace NorasJalopyMods
{
    // Fix: Error with a flat battery (key BatteryWarningFix). The battery's wear check
    // (EngineComponent.BatteryDurabilityCalc) shows the digital dash's "out of charge" symbol; with
    // the engine off it reads the dash's state from GetComponent<ExtraUpgrades>() on the battery
    // itself instead of the car (every other line uses carLogic), which is null, so a flat battery
    // with the engine off (fitting one, a collision, the wear update) threw a NullReferenceException
    // and the rest of the check did not run (docs/game/car.md). With the fix it reads the car's.
    public static class FixBatteryWarning
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.BatteryWarningFix);

        // After "GetComponent(typeof(ExtraUpgrades))" on the battery in BatteryDurabilityCalc.
        public static ExtraUpgrades Dash(ExtraUpgrades found, EngineComponent battery)
        {
            if (found != null || !on.On || battery == null || battery.carLogic == null) { return found; }
            return battery.carLogic.GetComponent(typeof(ExtraUpgrades)) as ExtraUpgrades;
        }
    }
}
