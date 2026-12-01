namespace NorasJalopyMods
{
    // Catalog entry of CheatScrapyardParts, compiled into the app and the game (game side: Loot/CheatScrapyardParts.cs).
    internal static class CheatScrapyardPartsInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ScrapyardParts, Name = "Scrapyard parts", Tab = ModTab.Cheats, Category = "Parts",
            Description = "Controls how many scrapyard shelf slots hold a part.",
            Options =
            {
                new ModOption("game", "game", 0, SwitchTone.Off),
                new ModOption("half", "half of the slots", 1, SwitchTone.Partial),
                new ModOption("all", "all slots", 2, SwitchTone.On),
            },
            Applies = ModApplies.NextGeneration,
        };
    }
}
