namespace NorasJalopyMods
{
    // Catalog entry of GfxViewDistance, compiled into the app and the game (game side: World/GfxViewDistance.cs).
    internal static class GfxViewDistanceInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ViewDistance, Name = "View distance doubled", Tab = ModTab.Graphics, Category = "World", Warning = true,
            WarningText = "May lower the frame rate.",
            Description = "You see farther, with less fog and more detail in the distance.",
            Applies = ModApplies.NextScene,
        };
    }
}
