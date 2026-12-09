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
                    Help = "The rating appears after the buy value in a shop or after the sell value once you own the good, followed by the average price. Example: \"Buy: 7.3 \u22D9 \u00D813.8\".\n\n> \u226B \u22D9\tgood to very good price\n< \u226A \u22D8\tbad to very bad price\nno symbol\taverage price\n\nThe reference is the good's usual price range across all countries, narrowed while Narrower trade prices is on.",
                },
                new ModInfo
                {
                    Key = ModKeys.PriceBothValues, Name = "Buy and sell value", Tab = ModTab.QualityOfLife, Category = "Items",
                    Description = "Always shows both buy and sell values in the inspector notepad.",
                },
        };
    }
}
