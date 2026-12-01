namespace NorasJalopyMods
{
    // Catalog entry of CheatWreckParts, compiled into the app and the game (game side: Loot/CheatWreckParts.cs).
    internal static class CheatWreckPartsInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.WreckParts, Name = "Fully stocked wrecks", Tab = ModTab.Cheats, Category = "Parts",
            Description = "Abandoned wrecks always hold every engine part and four tyres.",
            // The game's boot bug would cost such a wreck its tyres.
            Requires = { ModKeys.WreckBootFix },
            Applies = ModApplies.NextGeneration,
        };
    }
}
