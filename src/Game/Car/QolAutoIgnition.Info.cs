namespace NorasJalopyMods
{
    // Catalog entry of QolAutoIgnition, compiled into the app and the game (game side: Car/QolAutoIgnition.cs).
    internal static class QolAutoIgnitionInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.AutoIgnition, Name = "Engine starts when accelerating", Tab = ModTab.QualityOfLife, Category = "Car",
            Description = "In the driver's seat with the key inserted, holding accelerate or reverse starts the engine and drives off.",
        };
    }
}
