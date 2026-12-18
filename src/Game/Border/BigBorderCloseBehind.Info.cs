namespace NorasJalopyMods
{
    // Catalog entry of BigBorderCloseBehind, compiled into the app and the game. A part of Hard
    // mode's border control: shown in the debug console build only, turned on and kept on by Hard mode.
    internal static class BigBorderCloseBehindInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BorderCloseBehind, Name = "Barrier closes behind the car", Tab = ModTab.Debug, Category = "Hard mode",
            Description = "On the way out, the border barrier closes once the car has passed it.",
            Help = "A part of Hard mode, on whenever Hard mode is on.\n\nOn the way home the game already closes the barrier behind the car; this does the same at the outbound borders, so you cannot walk back past the post.",
            OnlyWith = ModKeys.HardMode,
            DebugOnly = true,
        };
    }
}
