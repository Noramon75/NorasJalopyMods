namespace NorasJalopyMods
{
    // Catalog entry of FixParkedGrip, compiled into the app and the game (game side: Car/FixParkedGrip.cs).
    internal static class FixParkedGripInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ParkedGripFix, Name = "Fix: Grip of the parked car", Tab = ModTab.Fix, Category = "Car", Group = FixGroup.Car,
            Description = "A tyre change or a change of the weather while the car is parked no longer leaves a wheel sliding or with the wrong grip when you drive off.",
            // Acts at the next update of a tyre's grip.
            Applies = ModApplies.Now,
        };
    }
}
