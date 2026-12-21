namespace NorasJalopyMods
{
    // Catalog entry of QolRadioKeyOff, compiled into the app and the game (game side: Car/QolRadioKeyOff.cs).
    internal static class QolRadioKeyOffInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.RadioKeyOff, Name = "Radio stays on with the engine off", Tab = ModTab.QualityOfLife, Category = "Car",
            Description = "Turning the engine off with the key no longer switches the radio off.",
            Applies = ModApplies.Now,
        };
    }
}
