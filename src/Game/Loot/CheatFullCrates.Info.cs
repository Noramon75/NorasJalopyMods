namespace NorasJalopyMods
{
    // Catalog entry of CheatFullCrates, compiled into the app and the game (game side: Loot/CheatFullCrates.cs).
    internal static class CheatFullCratesInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.FullCrates, Name = "Fully stocked crates", Tab = ModTab.Cheats, Category = "Loot",
            Description = "Boxes and crates along the road are always filled with goods to the top.",
            Applies = ModApplies.NextGeneration,
        };
    }
}
