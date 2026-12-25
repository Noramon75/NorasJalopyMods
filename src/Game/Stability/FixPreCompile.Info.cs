namespace NorasJalopyMods
{
    // Catalog entry of FixPreCompile, compiled into the app and the game (game side: Menu/FixPreCompile.cs).
    internal static class FixPreCompileInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.PreCompile, Name = "Pre-compile game code", Tab = ModTab.Fix, Category = "Stability",
            Description = "Can make the game faster overall; the game start takes longer (about 5 seconds more at the title screen).",
            Help = "Things you do for the first time in a session, such as getting into the car or choosing a route, then no longer make the game hang for a moment. Saves and achievements are not affected.\n\nThe random crashes of the game (\"Oops! The game crashed\") are fixed with or without this option.",
            // Applies at the next scene: runs on the title screen.
            Applies = ModApplies.NextScene,
        };
    }
}
