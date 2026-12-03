namespace NorasJalopyMods
{
    // Catalog entry of FixFuelLeak, compiled into the app and the game (game side: Car/FixFuelLeak.cs).
    internal static class FixFuelLeakInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.FuelLeakFix, Name = "Fix: Fuel leak of a broken tank", Tab = ModTab.Fix, Category = "Car", Group = FixGroup.Car,
            Description = "A broken fuel tank loses 0.001 litre per second at any frame rate; the game takes the length of one frame instead, about 0.001 litre per minute.",
            // Acts at the next leak tick (every second).
            Applies = ModApplies.Now,
        };
    }
}
