namespace NorasJalopyMods
{
    // Catalog entry of CheatHighAcceleration, compiled into the app and the game (game side: Driving/CheatHighAcceleration.cs).
    internal static class CheatHighAccelerationInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.HighAcceleration, Name = "High acceleration", Tab = ModTab.Cheats, Category = "Driving", Warning = true,
            WarningText = "Wheels may spin, and the car is hard to control on wet roads.",
            Description = "The car accelerates three times as fast, forwards and in reverse, and a push by hand moves it three times as hard; the top speeds stay the same.",
            // Both raise the same torque; together uphill they gave up to 4.5 times.
            Conflicts =
            {
                new ModConflict(ModKeys.SlopeAssist, "High acceleration already gives the car more power uphill too."),
                new ModConflict(ModKeys.MinUphillSpeed, "High acceleration already gives the car more power uphill too."),
            },
        };
    }
}
