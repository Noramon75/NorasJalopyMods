namespace NorasJalopyMods
{
    // Catalog entry of QolShopTyres, compiled into the app and the game (game side: Shops/QolShopTyres.cs).
    internal static class QolShopTyresInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ShopTyres, Name = "Tyres in shops", Tab = ModTab.QualityOfLife, Category = "Shops",
            Description = "How many road, wet, and off-road tyres markets and petrol stations offer.",
            Help = "game: as many as the game rolls per kind, often none, each of a random hardness.\nat least 1: the game's roll, but at least one tyre of each kind the shop has a place for, each of a random hardness.\nfull: every tyre place is filled, all tyres of one shop of the same hardness (random per shop).\n\nApplies to shops stocked afterwards (the next town or petrol station, or after a load).",
            Options = HelperShopRules.StockOptions(),
            // Applies to what is generated afterwards: the tyres are placed when the shop is stocked.
            Applies = ModApplies.NextGeneration,
        };
    }
}
