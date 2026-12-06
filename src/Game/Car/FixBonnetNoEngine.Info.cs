namespace NorasJalopyMods
{
    // Catalog entry of FixBonnetNoEngine, compiled into the app and the game (game side: Car/FixBonnetNoEngine.cs).
    internal static class FixBonnetNoEngineInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BonnetNoEngineFix, Name = "Fix: Error when closing the bonnet without an engine", Tab = ModTab.Fix, Category = "Car", Group = FixGroup.Car,
            Description = "Closing the bonnet of a car with no engine in it no longer causes an error.",
            // Acts at the next time the bonnet is closed.
            Applies = ModApplies.Now,
        };
    }
}
