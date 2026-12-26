namespace NorasJalopyMods
{
    // Catalog entry of FixOdometer, compiled into the app and the game (game side: Car/FixOdometer.cs).
    internal static class FixOdometerInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.OdometerFix, Name = "Fix: Odometer", Tab = ModTab.Fix, Category = "Car", Group = FixGroup.Car,
            Description = "Fixes the odometer at high total distances.",
            Achievements = "Helps: It's a Classic (max out the odometer): without the fix the odometer stops at about 524,000 km.",
            Help = "Without the fix the odometer counts too little from about 262,000 km on and stops at about 524,000 km, so the 999,999 km achievement cannot be reached.",
        };
    }
}
