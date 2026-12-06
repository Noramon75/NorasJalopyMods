namespace NorasJalopyMods
{
    // Catalog entry of FixWaterTankWarning, compiled into the app and the game (game side: Car/FixWaterTankWarning.cs).
    internal static class FixWaterTankWarningInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.WaterTankWarningFix, Name = "Fix: Water tank wear warning", Tab = ModTab.Fix, Category = "Car", Group = FixGroup.Car,
            Description = "A worn water tank shows the orange warning on the digital dash and keeps it, as the other parts do; the game turns it back to green.",
            // Acts at the next wear update.
            Applies = ModApplies.Now,
        };
    }
}
