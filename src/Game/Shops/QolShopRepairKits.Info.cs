namespace NorasJalopyMods
{
    // Catalog entry of QolShopRepairKits, compiled into the app and the game (game side: Shops/QolShopRepairKits.cs).
    internal static class QolShopRepairKitsInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ShopRepairKits, Name = "Engine repair kits in shops", Tab = ModTab.QualityOfLife, Category = "Shops",
            Description = "How many engine repair kits markets and petrol stations offer.",
            Help = HelperShopRules.StockHelp,
            Options = HelperShopRules.StockOptions(),
            // Applies to what is generated afterwards: the shop is stocked when it is spawned.
            Applies = ModApplies.NextGeneration,
        };
    }
}
