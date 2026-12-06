namespace NorasJalopyMods
{
    // Catalog entry of FixShopCounter, compiled into the app and the game (game side: Shops/FixShopCounter.cs).
    internal static class FixShopCounterInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ShopCounterFix, Name = "Fix: Goods falling behind the shop counter", Tab = ModTab.Fix, Category = "Shops", Group = FixGroup.Economy,
            Description = "An invisible wall along the back of the market counter keeps bought and sold goods on the counter; the game lets them fall behind it, out of reach.",
            // The wall is built when a town's market starts.
            Applies = ModApplies.NextScene,
        };
    }
}
