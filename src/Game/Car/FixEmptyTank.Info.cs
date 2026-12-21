namespace NorasJalopyMods
{
    // Catalog entry of FixEmptyTank, compiled into the app and the game (game side: Car/FixEmptyTank.cs).
    internal static class FixEmptyTankInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.EmptyTankFix, Name = "Fix: Oil stays in an empty tank", Tab = ModTab.Fix, Category = "Car", Group = FixGroup.Car,
            Description = "When the car's fuel tank runs empty, its oil mix is gone too, so the next litres need new oil.",
            // Acts the next time the tank runs empty.
            Applies = ModApplies.Now,
        };
    }
}
