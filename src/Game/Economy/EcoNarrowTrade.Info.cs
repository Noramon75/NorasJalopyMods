namespace NorasJalopyMods
{
    // Catalog entry of EcoNarrowTrade, compiled into the app and the game (game side: Economy/EcoNarrowTrade.cs).
    internal static class EcoNarrowTradeInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.NarrowTrade, Name = "Trade prices narrower", Tab = ModTab.Economy, Category = "Economy",
            Description = "The buy and sell prices of trade goods vary less.",
            // The economy mods build on the wallet with cents.
            Requires = { ModKeys.MoneyCents },
            // A shop rolls its prices once, when it is spawned.
            Applies = ModApplies.NextGeneration,
        };
    }
}
