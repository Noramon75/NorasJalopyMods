namespace NorasJalopyMods
{
    // Catalog entry of QolShopTradeGoods, compiled into the app and the game (game side: Shops/QolShopTradeGoods.cs).
    internal static class QolShopTradeGoodsInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ShopTradeGoods, Name = "Trade goods in shops", Tab = ModTab.QualityOfLife, Category = "Shops",
            Description = "How many of each trade good a market offers.",
            Help = HelperShopRules.StockHelp + "\n\nThe good a market does not sell (the crossed-out card on its shelf) is never stocked.",
            Options = HelperShopRules.StockOptions(),
            // Applies to what is generated afterwards: the shop is stocked when it is spawned.
            Applies = ModApplies.NextGeneration,
        };
    }
}
