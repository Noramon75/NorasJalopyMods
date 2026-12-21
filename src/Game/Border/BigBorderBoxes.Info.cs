namespace NorasJalopyMods
{
    // Catalog entry of BigBorderBoxes, compiled into the app and the game. A debug display of the
    // Hard mode parts: shown in the debug console build only, usable with Hard mode, but not turned
    // on by it.
    internal static class BigBorderBoxesInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BorderBoxes, Name = "Border boxes shown", Tab = ModTab.Debug, Category = "Hard mode",
            Description = "Draws the boxes of every border post in the game: check, zone, and search area.",
            Help = "purple: the check box, where the guard's check starts.\nbrown: the zone box, leaving it closes the barrier.\nyellow: the search box, where the guard looks for goods on the ground.",
            OnlyWith = ModKeys.HardMode,
            DebugOnly = true,
        };
    }
}
