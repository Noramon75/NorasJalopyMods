namespace NorasJalopyMods
{
    // Catalog entry of BigBorderAlwaysSearch, compiled into the app and the game. A part of Hard
    // mode's border control: shown in the debug console build only, turned on and kept on by Hard mode.
    internal static class BigBorderAlwaysSearchInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BorderAlwaysSearch, Name = "Border always searches", Tab = ModTab.Debug, Category = "Hard mode",
            Description = "The border guard searches the boot and the roof rack at every check.",
            Help = "A part of Hard mode, on whenever Hard mode is on.\n\nApplies to every check, outbound and homebound.",
            OnlyWith = ModKeys.HardMode,
            DebugOnly = true,
            // The game counts the smuggled wine only when the car is not searched.
            Achievements = "Prevents: Bootlegger",
            Conflicts = { new ModConflict(ModKeys.NoBorderSearch, "Car search is skipped lets the car pass without a search.") },
        };
    }
}
