namespace NorasJalopyMods
{
    // Catalog entry of QolLootMarkers, compiled into the app and the game (game side: Loot/QolLootMarkers.cs).
    internal static class QolLootMarkersInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.LootMarkers, Name = "Crate and wreck markers", Tab = ModTab.QualityOfLife, Category = "Information",
            Description = "Shows an arrow above unopened crates and above wrecks that still have parts.",
        };
    }
}
