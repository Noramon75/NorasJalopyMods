namespace NorasJalopyMods
{
    // Catalog entry of BigBorderBoxes, compiled into the app and the game. A debug display of the
    // Hard mode parts: shown in the debug console build only, usable with Hard mode, but not turned
    // on by it.
    internal static class BigBorderBoxesInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BorderBoxes, Name = "Show border boxes", Tab = ModTab.Debug, Category = "Hard mode",
            Description = "Draws the boxes of every border post in the game: check, zone, and search area.",
            Help = "Shows each border post's boxes as see-through blocks, so their real sizes can be judged: purple is the check box (where the guard's check starts), brown the zone box (leaving it closes the barrier), yellow the search box (where the guard looks for goods on the ground). The console command \"world borderzone show\" draws the same boxes.",
            OnlyWith = ModKeys.HardMode,
            DebugOnly = true,
        };
    }
}
