namespace NorasJalopyMods
{
    // Catalog entry of CheatScrapyardGate, compiled into the app and the game (game side: World/CheatScrapyardGate.cs).
    internal static class CheatScrapyardGateInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ScrapyardGate, Name = "Scrapyard gate always works", Tab = ModTab.Cheats, Category = "World access",
            Description = "Keeps all scrapyard gate parts intact, with just enough fuel and charge to open it once.",
            // Applies to what is generated afterwards: the lock is rolled when the scrapyard is set up.
            Applies = ModApplies.NextGeneration,
        };
    }
}
