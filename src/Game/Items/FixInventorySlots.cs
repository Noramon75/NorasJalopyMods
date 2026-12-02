namespace NorasJalopyMods
{
    // Fix: Basket full after selling (key InventorySlotsFix). InventoryLogic keeps the number of
    // free slots in slotsAvailable and refuses a placement (Trigger, InstantTrigger) while it is 0.
    // The number is recounted only by AvailableSlotCount, which the game calls when an item is put
    // in, taken out, or loaded. Selling a carried shop basket's contents at a shop counter (the
    // coroutine Shop.BulkTransaction) frees the slots but never recounts, so the basket keeps the
    // count from before the sale: full before, it takes nothing until a load (docs/game/items.md).
    // With the fix the free slots are recounted before each placement.
    public static class FixInventorySlots
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.InventorySlotsFix);

        // Prefix of InventoryLogic.Trigger and InventoryLogic.InstantTrigger; Basket collects calls
        // it too before its own test for a full basket.
        public static void BeforePlace(InventoryLogic inventory)
        {
            if (on.On && inventory != null && inventory.inventorySlots != null) { inventory.AvailableSlotCount(); }
        }
    }
}
