namespace NorasJalopyMods
{
    // Catalog entry of FixBulkSellCash, compiled into the app and the game (game side: Shops/FixBulkSellCash.cs).
    internal static class FixBulkSellCashInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BulkSellCashFix, Name = "Fix: Shop cash for bulk sales", Tab = ModTab.Fix, Category = "Shops", Group = FixGroup.Economy,
            Description = "A shop does not pay more for the larger goods in a basket than the cash it has, as it does for small ones.",
            // Acts at every sale of a basket.
            Applies = ModApplies.Now,
        };
    }
}
