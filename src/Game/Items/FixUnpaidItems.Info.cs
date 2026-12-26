namespace NorasJalopyMods
{
    // Catalog entry of FixUnpaidItems, compiled into the app and the game (game side: Items/FixUnpaidItems.cs).
    internal static class FixUnpaidItemsInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.UnpaidItemsFix, Name = "Fix: Unpaid oil, petrol, and water usable", Tab = ModTab.Fix, Category = "Items", Group = FixGroup.Economy,
            Description = "Oil, petrol, and water from a shop cannot be poured into the car until they are paid for.",
            // Acts at the next pouring.
            Applies = ModApplies.Now,
        };
    }
}
