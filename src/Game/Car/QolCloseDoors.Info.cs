namespace NorasJalopyMods
{
    // Catalog entry of QolCloseDoors, compiled into the app and the game (game side: Car/QolCloseDoors.cs).
    internal static class QolCloseDoorsInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.CloseDoors, Name = "Close doors when driving off", Tab = ModTab.QualityOfLife, Category = "Car",
            Description = "Releasing the handbrake closes the driver's and passenger's door. Locked doors stay as they are.",
        };
    }
}
