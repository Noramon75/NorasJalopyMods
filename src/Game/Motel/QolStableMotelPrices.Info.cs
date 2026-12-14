namespace NorasJalopyMods
{
    // Catalog entry of QolStableMotelPrices, compiled into the app and the game (game side: Motel/QolStableMotelPrices.cs).
    internal static class QolStableMotelPricesInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.StableMotelPrices, Name = "Stable motel prices per town", Tab = ModTab.QualityOfLife, Category = "Motel",
            Description = "Each town's motel always costs the same, on the way home too: Dresden and Sturovo 20, Letenye 25, Dubrovnik 30, Malko Tarnovo 35, Istanbul 40.",
            Help = "The game raises the room price with every country on the way out and keeps the raise of the last one on the way home, so the first motel after Istanbul is the dearest of the trip. With this mod the price belongs to the town: the prices of the way out, in both directions.\n\n"
                + "Hard mode requires it; Hard+ raises these prices by half.",
            // The price is set when the game builds the town.
            Applies = ModApplies.NextGeneration,
        };
    }
}
