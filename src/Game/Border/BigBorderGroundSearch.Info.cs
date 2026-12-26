namespace NorasJalopyMods
{
    // Catalog entry of BigBorderGroundSearch, compiled into the app and the game. A part of Hard
    // mode's border control: shown in the debug console build only, turned on and kept on by Hard mode.
    internal static class BigBorderGroundSearchInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BorderGroundSearch, Name = "Border search includes the ground", Tab = ModTab.Debug, Category = "Hard mode",
            Description = "A search also finds banned and stolen goods on the ground near the border post, loose in the car, and in your hands.",
            Help = "A part of Hard mode, on whenever Hard mode is on.\n\nWhat the guard finds is taken and fined like goods in the boot. Bought items and your own things stay.",
            OnlyWith = ModKeys.HardMode,
            DebugOnly = true,
            Conflicts = { new ModConflict(ModKeys.NoBorderSearch, "Car search is skipped lets the car pass without a search.") },
        };
    }
}
