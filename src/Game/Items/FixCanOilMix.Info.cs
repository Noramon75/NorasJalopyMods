namespace NorasJalopyMods
{
    // Catalog entry of FixCanOilMix, compiled into the app and the game (game side: Items/FixCanOilMix.cs).
    internal static class FixCanOilMixInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.CanOilMixFix, Name = "Fix: Oil mix of a refilled petrol can", Tab = ModTab.Fix, Category = "Items", Group = FixGroup.Car,
            Description = "The oil mix of a petrol can thins as slowly as that of the car's tank when you fill it up at the pump.",
            // Acts at the next litre poured into a can.
            Applies = ModApplies.Now,
        };
    }
}
