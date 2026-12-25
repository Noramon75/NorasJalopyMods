namespace NorasJalopyMods
{
    // Catalog entry of QolTownMarkers, compiled into the app and the game (game side: World/QolTownMarkers.cs).
    internal static class QolTownMarkersInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.TownMarkers, Name = "Town markers", Tab = ModTab.QualityOfLife, Category = "World",
            Description = "In a town, letters mark the motel (H), the Laika dealer (L), and the shop (S) until you are close.",
            // A town gets its markers when it is spawned.
            Applies = ModApplies.NextScene,
        };
    }
}
