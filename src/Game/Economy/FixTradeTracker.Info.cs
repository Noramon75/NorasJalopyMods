namespace NorasJalopyMods
{
    // Catalog entry of FixTradeTracker, compiled into the app and the game (game side: Economy/FixTradeTracker.cs).
    internal static class FixTradeTrackerInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.TradeTrackerFix, Name = "Fix: Country trade statistics counted twice", Tab = ModTab.Fix, Category = "Economy", Group = FixGroup.Economy,
            Description = "The trade statistics of the countries after Germany on the statistics board count the value of a sale once; the game adds it twice.",
            // Acts at the next sale.
            Applies = ModApplies.Now,
        };
    }
}
