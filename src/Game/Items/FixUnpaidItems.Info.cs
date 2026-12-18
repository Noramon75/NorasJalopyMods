namespace NorasJalopyMods
{
    // Catalog entry of FixUnpaidItems, compiled into the app and the game (game side: Items/FixUnpaidItems.cs).
    internal static class FixUnpaidItemsInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.UnpaidItemsFix, Name = "Fix: Unpaid oil, petrol, and water usable", Tab = ModTab.Fix, Category = "Items", Group = FixGroup.Economy,
            Description = "An oil bottle, petrol can, or water bottle that is still on the shop's shelf or in the basket cannot be poured into the car until it is paid for; the game lets it, and putting the item back keeps the oil, petrol, or water in the car.",
            // Acts at the next pouring.
            Applies = ModApplies.Now,
        };
    }
}
