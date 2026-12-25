namespace NorasJalopyMods
{
    // Catalog entry of QolSlopeAssist, compiled into the app and the game (game side: Driving/QolSlopeAssist.cs).
    internal static class QolSlopeAssistInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.SlopeAssist, Name = "Slopes brake less", Tab = ModTab.QualityOfLife, Category = "Driving", Warning = true,
            WarningText = "Wheels may spin on wet or steep roads.",
            Description = "Reduces speed loss when driving uphill.",
        };
    }
}
