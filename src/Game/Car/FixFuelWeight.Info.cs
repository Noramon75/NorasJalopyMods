namespace NorasJalopyMods
{
    // Catalog entry of FixFuelWeight, compiled into the app and the game (game side: Car/FixFuelWeight.cs).
    internal static class FixFuelWeightInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.FuelWeightFix, Name = "Fix: Heavier car uses more fuel", Tab = ModTab.Fix, Category = "Car", Group = FixGroup.Car,
            Description = "A heavier car uses more fuel, not less: parts, cargo, and extras cost a little range.",
            // The game works the fuel economy out at a load and when parts, fuel, or cargo change.
            Applies = ModApplies.NextScene,
        };
    }
}
