namespace NorasJalopyMods
{
    // Catalog entry of QolShopTyres, compiled into the app and the game (game side: Shops/QolShopTyres.cs).
    internal static class QolShopTyresInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ShopTyres, Name = "Tyres in shops", Tab = ModTab.QualityOfLife, Category = "Shops",
            Description = "How many road, wet, and off-road tyres markets and petrol stations offer.",
            Help = "game: as many as the game rolls, often none.\nat least 1: at least one of each kind the shop has a place for, each of a random hardness.\nfull: every place is filled, all tyres of one shop with the same hardness.\n\nApplies to shops you reach afterwards, or after a load.",
            Options = HelperShopRules.StockOptions(),
            // Applies to what is generated afterwards: the tyres are placed when the shop is stocked.
            Applies = ModApplies.NextGeneration,
        };
    }
}
