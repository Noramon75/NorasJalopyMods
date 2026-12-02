namespace NorasJalopyMods
{
    // Catalog entry of QolShopTyreRepairKits, compiled into the app and the game (game side: Shops/QolShopTyreRepairKits.cs).
    internal static class QolShopTyreRepairKitsInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ShopTyreRepairKits, Name = "Tyre repair kits in shops", Tab = ModTab.QualityOfLife, Category = "Shops",
            Description = "How many tyre repair kits markets and petrol stations offer.",
            Help = HelperShopRules.StockHelp,
            Options = HelperShopRules.StockOptions(),
            // Applies to what is generated afterwards: the shop is stocked when it is spawned.
            Applies = ModApplies.NextGeneration,
        };
    }
}
