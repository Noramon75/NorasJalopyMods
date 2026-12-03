namespace NorasJalopyMods
{
    // Catalog entry of FixBatteryWarning, compiled into the app and the game (game side: Car/FixBatteryWarning.cs).
    internal static class FixBatteryWarningInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BatteryWarningFix, Name = "Fix: Error with a flat battery", Tab = ModTab.Fix, Category = "Car", Group = FixGroup.Car,
            Description = "A flat battery with the engine off no longer causes an error in the battery's check, so its warning and price are updated.",
            // Acts at the battery's next check.
            Applies = ModApplies.Now,
        };
    }
}
