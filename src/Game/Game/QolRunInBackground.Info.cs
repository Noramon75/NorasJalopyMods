namespace NorasJalopyMods
{
    // Catalog entry of QolRunInBackground, compiled into the app and the game (game side: Game/QolRunInBackground.cs).
    internal static class QolRunInBackgroundInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.RunInBackground, Name = "Game keeps running in the background", Tab = ModTab.QualityOfLife, Category = "Game",
            Description = "The game goes on even while it is not active.",
            Applies = ModApplies.Now,
        };
    }
}
