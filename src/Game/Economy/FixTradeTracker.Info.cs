namespace NorasJalopyMods
{
    // Catalog entry of FixTradeTracker, compiled into the app and the game (game side: Economy/FixTradeTracker.cs).
    internal static class FixTradeTrackerInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.TradeTrackerFix, Name = "Fix: Country trade statistics counted twice", Tab = ModTab.Fix, Category = "Economy", Group = FixGroup.Economy,
            Description = "The statistics board counts the value of a sale once in every country, not twice.",
            // Acts at the next sale.
            Applies = ModApplies.Now,
        };
    }
}
