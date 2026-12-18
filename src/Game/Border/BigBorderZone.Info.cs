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
            Help = "A part of Hard mode, on whenever Hard mode is on.\n\nEach border post has a zone: the lane between the booth and the fence, from just past the barrier back to a little behind a car standing at the guard's window. Once a check has started, you and the car have to stay in it. Whoever leaves it backwards or to the side, also after the barrier has opened, closes the barrier, and the next drive up to the post is a full check again; so does the player on foot leaving it in any direction. Driving through the barrier and on is the normal crossing. Walking back past the post while the car is beyond the barrier leaves the car on the other side.",
            OnlyWith = ModKeys.HardMode,
            DebugOnly = true,
        };
    }
}
