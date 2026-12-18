namespace NorasJalopyMods
{
    // Catalog entry of BigBorderBarrierSpeed, compiled into the app and the game. A part of Hard
    // mode's border control: shown in the debug console build only, turned on and kept on by Hard mode.
    internal static class BigBorderBarrierSpeedInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BorderBarrierSpeed, Name = "Faster border barrier", Tab = ModTab.Debug, Category = "Hard mode",
            Description = "The border barrier opens and closes faster.",
            Help = "A part of Hard mode, on whenever Hard mode is on.\n\nThe barrier at every border post moves in 3 seconds instead of 5, so it closes quickly behind the car.",
            OnlyWith = ModKeys.HardMode,
            DebugOnly = true,
        };
    }
}
