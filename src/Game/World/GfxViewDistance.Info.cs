namespace NorasJalopyMods
{
    // Catalog entry of GfxViewDistance, compiled into the app and the game (game side: World/GfxViewDistance.cs).
    internal static class GfxViewDistanceInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ViewDistance, Name = "Longer view distance", Tab = ModTab.Graphics, Category = "Camera & visibility", Warning = true,
            WarningText = "May lower the frame rate.",
            Description = "Doubles the far view distance, halves the fog, and keeps object detail at greater distances.",
            Applies = ModApplies.NextScene,
        };
    }
}
