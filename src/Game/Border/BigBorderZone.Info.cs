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
            Help = "A part of Hard mode, on whenever Hard mode is on.\n\nThe zone is the lane between the booth and the fence, from just past the barrier to a little behind a car at the guard's window. Once a check has started, you and the car have to stay in it until you drive on through the barrier.",
            OnlyWith = ModKeys.HardMode,
            DebugOnly = true,
        };
    }
}
