namespace NorasJalopyMods
{
    // Catalog entry of QolInfoText, compiled into the app and the game (game side: World/QolInfoText.cs).
    internal static class QolInfoTextInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.InfoText, Name = "World info", Tab = ModTab.QualityOfLife, Category = "World",
            Description = "Shows the region and town, the economy level, and what lies on the current route at the top left.",
            Help = "Region: the country, with the town while you are in one.\nEconomy: the level decides which goods are scarce or cheap in which country. A higher number is not better or worse.\nRoute: length, road condition, petrol stations, scrapyards, crates (normal + locked), and wrecks; a dash until you have chosen one.\n\nCrates and wrecks stay in the count when you open or take them.",
            // Applies at the next scene: the overlay is created at the start of the scene.
            Applies = ModApplies.NextScene,
        };
    }
}
