namespace NorasJalopyMods
{
    // Catalog entry of EcoNarrowTrade, compiled into the app and the game (game side: Economy/EcoNarrowTrade.cs).
    internal static class EcoNarrowTradeInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.NarrowTrade, Name = "Narrower trade prices", Tab = ModTab.Economy, Category = "Economy",
            Description = "The buy and sell prices of trade goods vary less: each end of every price range moves a fifth of the range towards its middle.",
            Help = "Every shop rolls the price of each trade good within the good's range, then the country and the trip's economy decide how cheap or dear it is there. With this mod the roll keeps the middle 60 % of each range, in every country and economy: the cheapest prices rise and the dearest fall, for buying and for selling.\n\nPrice ratings rate against the narrower ranges while this mod is on.",
            // The economy mods build on the wallet with cents.
            Requires = { ModKeys.MoneyCents },
            // A shop rolls its prices once, when it is spawned.
            Applies = ModApplies.NextGeneration,
        };
    }
}
