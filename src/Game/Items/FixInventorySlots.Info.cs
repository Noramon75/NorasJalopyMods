namespace NorasJalopyMods
{
    // Catalog entry of FixInventorySlots, compiled into the app and the game (game side: Items/FixInventorySlots.cs).
    internal static class FixInventorySlotsInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.InventorySlotsFix, Name = "Fix: Basket full after selling", Tab = ModTab.Fix, Category = "Items", Group = FixGroup.Economy,
            Description = "A shop basket takes items again after its contents were sold at a shop counter.",
            // Acts at every placement.
            Applies = ModApplies.Now,
        };
    }
}
