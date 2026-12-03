namespace NorasJalopyMods
{
    // Catalog entry of FixTyreSave, compiled into the app and the game (game side: Car/FixTyreSave.cs).
    internal static class FixTyreSaveInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.TyreSaveFix, Name = "Fix: Removed tyres in the save", Tab = ModTab.Fix, Category = "Car", Group = FixGroup.Save,
            Description = "A tyre taken off the car stays off after loading (the car stands on bricks there), instead of coming back new.",
            // Acts at every save and load.
            Applies = ModApplies.Now,
        };
    }
}
