namespace NorasJalopyMods
{
    // Catalog entry of FixThrottleFuel, compiled into the app and the game (game side: Car/FixThrottleFuel.cs).
    internal static class FixThrottleFuelInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ThrottleFuelFix, Name = "Fix: Fuel taken while pushing or with the engine off", Tab = ModTab.Fix, Category = "Car", Group = FixGroup.Car,
            Description = "Tapping the throttle at low speed no longer uses petrol while you push the car or the engine is off.",
            // Acts at the next throttle tap.
            Applies = ModApplies.Now,
        };
    }
}
