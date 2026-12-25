namespace NorasJalopyMods
{
    // Catalog entry of FixShopCounter, compiled into the app and the game (game side: Shops/FixShopCounter.cs).
    internal static class FixShopCounterInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ShopCounterFix, Name = "Fix: Goods falling behind the shop counter", Tab = ModTab.Fix, Category = "Shops", Group = FixGroup.Economy,
            Description = "Bought and sold goods stay on the market counter instead of falling behind it, out of reach.",
            // The wall is built when a town's market starts.
            Applies = ModApplies.NextScene,
        };
    }
}
