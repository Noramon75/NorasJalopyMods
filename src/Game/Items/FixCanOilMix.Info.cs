namespace NorasJalopyMods
{
    // Catalog entry of FixCanOilMix, compiled into the app and the game (game side: Items/FixCanOilMix.cs).
    internal static class FixCanOilMixInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.CanOilMixFix, Name = "Fix: Oil mix of a refilled petrol can", Tab = ModTab.Fix, Category = "Items", Group = FixGroup.Car,
            Description = "A petrol can filled up at the pump loses one mix step per three litres, as the car's tank does, not one per litre.",
            // Acts at the next litre poured into a can.
            Applies = ModApplies.Now,
        };
    }
}
