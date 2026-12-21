namespace NorasJalopyMods
{
    // Catalog entry of QolStableMotelPrices, compiled into the app and the game (game side: Motel/QolStableMotelPrices.cs).
    internal static class QolStableMotelPricesInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.StableMotelPrices, Name = "Motel prices stable per town", Tab = ModTab.QualityOfLife, Category = "Motel",
            Description = "Each town's motel always costs the same, on the way home too.",
            Help = "Dresden and Sturovo: 20\nLetenye: 25\nDubrovnik: 30\nMalko Tarnovo: 35\nIstanbul: 40\n\nHard mode requires it; Hard+ raises these prices by half.",
            // The price is set when the game builds the town.
            Applies = ModApplies.NextGeneration,
        };
    }
}
