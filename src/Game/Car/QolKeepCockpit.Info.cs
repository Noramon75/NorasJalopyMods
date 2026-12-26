namespace NorasJalopyMods
{
    // Catalog entry of QolKeepCockpit, compiled into the app and the game (game side: Car/QolKeepCockpit.cs).
    internal static class QolKeepCockpitInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.KeepCockpit, Name = "Cockpit settings are saved", Tab = ModTab.QualityOfLife, Category = "Car",
            Description = "The windows, the wing mirror, the rear-view mirror, and both sun visors stay as you left them overnight.",
            // Applies at the next scene: the states are set when the car is loaded (WindowLogic.Start, MirrorLogic.Start).
            Applies = ModApplies.NextScene,
        };
    }
}
