namespace NorasJalopyMods
{
    // Catalog entry of QolKeepItemsInCar, compiled into the app and the game (game side: Player/QolKeepItemsInCar.cs).
    internal static class QolKeepItemsInCarInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.KeepItemsInCar, Name = "Items stay in hand when getting into the car", Tab = ModTab.QualityOfLife, Category = "Player", Warning = true,
            WarningText = "Held items stay in your hands while you drive; heavy items and loose ones may behave oddly.",
            Description = "Getting into the car keeps the items in your hands.",
        };
    }
}
