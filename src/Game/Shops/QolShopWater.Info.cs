namespace NorasJalopyMods
{
    // Catalog entry of QolShopWater, compiled into the app and the game (game side: Shops/QolShopWater.cs).
    internal static class QolShopWaterInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ShopWater, Name = "Water in shops", Tab = ModTab.QualityOfLife, Category = "Shops",
            Description = "How many water bottles markets and petrol stations offer.",
            Help = HelperShopRules.StockHelp,
            Options = HelperShopRules.StockOptions(),
            // Applies to what is generated afterwards: the shop is stocked when it is spawned.
            Applies = ModApplies.NextGeneration,
        };
    }
}
