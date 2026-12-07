namespace NorasJalopyMods
{
    // Catalog entry of QolInfoText, compiled into the app and the game (game side: World/QolInfoText.cs).
    internal static class QolInfoTextInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.InfoText, Name = "World info", Tab = ModTab.QualityOfLife, Category = "World",
            Description = "Shows the region and town, the economy level, and what lies on the current route at the top left.",
            Help = "Shows lines at the top left of the screen: the country you are in (Region, with the town while you are in one), its economy level (Economy), and the route you are driving: its length and road condition, the petrol stations and scrapyards on it, the crates (normal + locked) and the wrecks the game placed along it. The route lines show a dash until a route is chosen in the map book (at home, in town, and after sleeping). The mod's debug messages, if switched on, are drawn below them.\n\nThe crates and wrecks are counted once when the route appears and stay as they are when you open or take them.\n\nThe economy level is one number from 1 to 5 for the whole trip. The game rolls it whenever the game starts at home: a new game, or loading a save made at home. On the road it keeps the saved number, also after loading, and driving from country to country does not change it; the next trip from home gets a new one. With Economy changes on Mondays it changes only for a new game and when a Monday begins. The same number gives each country its own prices: it decides, per country, which trade goods the shops and petrol stations stock scarce and dear, which plentiful and cheap, and which they only buy (see docs/trade-prices.md in the project). The game code gives no ranking of the levels, so a higher number is not better or worse, only a different set of prices.",
            // Applies at the next scene: the overlay is created at the start of the scene.
            Applies = ModApplies.NextScene,
        };
    }
}
