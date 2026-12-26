namespace NorasJalopyMods
{
    // Catalog entry of FixPumpRelease, compiled into the app and the game (game side: Car/FixPumpRelease.cs).
    internal static class FixPumpReleaseInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.PumpReleaseFix, Name = "Fix: Error when releasing the pump at the car", Tab = ModTab.Fix, Category = "Car", Group = FixGroup.Car,
            Description = "Releasing the pump after filling the car no longer causes an error.",
            Applies = ModApplies.Now,
        };
    }
}
