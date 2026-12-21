namespace NorasJalopyMods
{
    // Catalog entry of QolMinUphillSpeed, compiled into the app and the game (game side: Driving/QolMinUphillSpeed.cs).
    internal static class QolMinUphillSpeedInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.MinUphillSpeed, Name = "Uphill speed kept at about 30 km/h", Tab = ModTab.QualityOfLife, Category = "Driving", Warning = true,
            WarningText = "Wheels may spin on wet or steep roads.",
            Description = "Below 30 km/h the car gets up to twice the power uphill.",
        };
    }
}
