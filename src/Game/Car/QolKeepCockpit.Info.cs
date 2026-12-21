namespace NorasJalopyMods
{
    // Catalog entry of QolKeepCockpit, compiled into the app and the game (game side: Car/QolKeepCockpit.cs).
    internal static class QolKeepCockpitInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.KeepCockpit, Name = "Cockpit settings are saved", Tab = ModTab.QualityOfLife, Category = "Car",
            Description = "The windows, the wing mirror, the rear-view mirror, and both sun visors stay as you left them over night.",
            Help = "Every save of the game (going to sleep, the border, leaving to the title) keeps whether the driver's and passenger's windows are open and in which of its two positions the wing mirror, the rear-view mirror, and each sun visor are; loading the game sets them back without animation or sound. A new game starts with all of them closed and in their first position.",
            // Applies at the next scene: the states are set when the car is loaded (WindowLogic.Start, MirrorLogic.Start).
            Applies = ModApplies.NextScene,
        };
    }
}
