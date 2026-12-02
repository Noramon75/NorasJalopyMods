namespace NorasJalopyMods
{
    // Catalog entry of QolShopOil, compiled into the app and the game (game side: Shops/QolShopOil.cs).
    internal static class QolShopOilInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ShopOil, Name = "Oil in shops", Tab = ModTab.QualityOfLife, Category = "Shops",
            Description = "How many oil cans markets and petrol stations offer.",
            Help = HelperShopRules.StockHelp,
            Options = HelperShopRules.StockOptions(),
            // Applies to what is generated afterwards: the shop is stocked when it is spawned.
            Applies = ModApplies.NextGeneration,
        };
    }
}
