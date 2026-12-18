namespace NorasJalopyMods
{
    // Catalog entry of BigBorderGroundSearch, compiled into the app and the game. A part of Hard
    // mode's border control: shown in the debug console build only, turned on and kept on by Hard mode.
    internal static class BigBorderGroundSearchInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BorderGroundSearch, Name = "Ground search at the border", Tab = ModTab.Debug, Category = "Hard mode",
            Description = "A search also finds banned and stolen goods on the ground near the border post, loose in the car, and in your hands.",
            Help = "A part of Hard mode, on whenever Hard mode is on.\n\nPutting goods down before the check and loading them again afterwards does not work: when the guard searches, he also looks around the border post, in the car's cabin, and at what you carry. What he finds there is taken and fined like goods in the boot. Bought items and your own things stay.",
            OnlyWith = ModKeys.HardMode,
            DebugOnly = true,
            Conflicts = { new ModConflict(ModKeys.NoBorderSearch, "No border search lets the car pass without a search.") },
        };
    }
}
