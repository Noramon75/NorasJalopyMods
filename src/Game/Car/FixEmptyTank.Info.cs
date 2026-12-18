namespace NorasJalopyMods
{
    // Catalog entry of FixEmptyTank, compiled into the app and the game (game side: Car/FixEmptyTank.cs).
    internal static class FixEmptyTankInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.EmptyTankFix, Name = "Fix: Oil stays in an empty tank", Tab = ModTab.Fix, Category = "Car", Group = FixGroup.Car,
            Description = "When the car's fuel tank runs empty, the oil mix of the tank is gone too: it is back to none and the car's economy, top speed, and acceleration follow. The game keeps the mix of the burnt fuel in the empty tank, so the next litres were mixed for free.",
            // Acts the next time the tank runs empty.
            Applies = ModApplies.Now,
        };
    }
}
