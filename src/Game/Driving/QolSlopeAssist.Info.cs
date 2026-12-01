namespace NorasJalopyMods
{
    // Catalog entry of QolSlopeAssist, compiled into the app and the game (game side: Driving/QolSlopeAssist.cs).
    internal static class QolSlopeAssistInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.SlopeAssist, Name = "Less slope braking", Tab = ModTab.QualityOfLife, Category = "Driving", Warning = true,
            WarningText = "Wheels may spin on wet or steep roads.",
            Description = "Reduces speed loss when driving uphill.",
            Help = "Uphill, with throttle, the driven wheels get up to half again as much power, depending on the slope. On the flat nothing changes, and the top speed stays the same.",
        };
    }
}
