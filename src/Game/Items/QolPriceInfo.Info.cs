namespace NorasJalopyMods
{
    // Catalog entries of QolPriceInfo, compiled into the app and the game (game side: Items/QolPriceInfo.cs).
    internal static class QolPriceInfoInfo
    {
        internal static readonly ModInfo[] Infos =
        {
                new ModInfo
                {
                    Key = ModKeys.PriceInfo, Name = "Price ratings", Tab = ModTab.QualityOfLife, Category = "Items",
                    Description = "Adds a price rating and the average price to trade goods in the inspector notepad.",
                    Help = "The rating compares the price with the good's usual prices across all countries. Behind it stands the average price, for example \"Buy: 7.3 \u22D9 \u00D813.8\".\n\n> \u226B \u22D9\tgood to very good price\n< \u226A \u22D8\tbad to very bad price\nno symbol\taverage price",
                },
                new ModInfo
                {
                    Key = ModKeys.PriceBothValues, Name = "Buy and sell value", Tab = ModTab.QualityOfLife, Category = "Items",
                    Description = "Always shows both buy and sell values in the inspector notepad.",
                },
        };
    }
}
