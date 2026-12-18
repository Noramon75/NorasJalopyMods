namespace NorasJalopyMods
{
    // Catalog entry of BigBorderZone, compiled into the app and the game. A part of Hard mode's
    // border control: shown in the debug console build only, turned on and kept on by Hard mode.
    internal static class BigBorderZoneInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BorderZone, Name = "Border zone", Tab = ModTab.Debug, Category = "Hard mode",
            Description = "Leaving the area of a border post, on foot or by car, closes the barrier, and the check starts again.",
            Help = "A part of Hard mode, on whenever Hard mode is on.\n\nOnce a check has started, you and the car have to stay near the post. Whoever leaves the area, also after the barrier has opened or the car has passed it, closes the barrier, and the next drive up to the post is a full check again. Sitting back down in the car while it still stands at the post starts the check as well, and the driver's door closes for it. Walking back past the post while the car is beyond the barrier leaves the car on the other side.",
            OnlyWith = ModKeys.HardMode,
            DebugOnly = true,
        };
    }
}
