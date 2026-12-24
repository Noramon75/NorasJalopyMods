namespace NorasJalopyMods
{
    // Catalog entry of QolNoMinimize, compiled into the app and the game (game side: Game/QolNoMinimize.cs).
    internal static class QolNoMinimizeInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.NoMinimize, Name = "Full screen does not minimise", Tab = ModTab.QualityOfLife, Category = "Game",
            Description = "The game stays visible in full screen even when you leave the game window.",
            Applies = ModApplies.Now,
        };
    }
}
