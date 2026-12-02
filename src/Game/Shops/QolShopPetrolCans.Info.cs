namespace NorasJalopyMods
{
    // Catalog entry of QolShopPetrolCans, compiled into the app and the game (game side: Shops/QolShopPetrolCans.cs).
    internal static class QolShopPetrolCansInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ShopPetrolCans, Name = "Petrol cans in shops", Tab = ModTab.QualityOfLife, Category = "Shops",
            Description = "How many petrol cans markets and petrol stations offer.",
            Help = HelperShopRules.StockHelp,
            Options = HelperShopRules.StockOptions(),
            // Applies to what is generated afterwards: the shop is stocked when it is spawned.
            Applies = ModApplies.NextGeneration,
        };
    }
}
