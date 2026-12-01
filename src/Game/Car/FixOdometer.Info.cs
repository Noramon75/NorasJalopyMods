namespace NorasJalopyMods
{
    // Catalog entry of FixOdometer, compiled into the app and the game (game side: Car/FixOdometer.cs).
    internal static class FixOdometerInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.OdometerFix, Name = "Fix: Odometer", Tab = ModTab.QualityOfLife, Category = "Odometer",
            Description = "Fixes the odometer at high total distances.",
            Help = "The game stores the total distance with limited precision. From about 262,000 km on, the odometer counts too little; from about 524,000 km on, it stops, so the 999,999 km achievement cannot be reached.\n\nThis fix adds the distance exactly. Below 262,000 km nothing changes.",
        };
    }
}
