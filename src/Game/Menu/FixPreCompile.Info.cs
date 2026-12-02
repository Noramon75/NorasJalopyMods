namespace NorasJalopyMods
{
    // Catalog entry of FixPreCompile, compiled into the app and the game (game side: Menu/FixPreCompile.cs).
    internal static class FixPreCompileInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.PreCompile, Name = "Fix: Pre-compile game code", Tab = ModTab.Fix, Category = "Menu",
            Description = "Can make the game faster overall; the game start takes longer (about 5 seconds more at the title screen).",
            Help = "Jalopy's runtime (Mono, Unity 4.5) translates the game's code into machine code only when a piece of code runs for the first time, so first actions of a session, such as getting into the car, switching on the lights, or choosing a route, wait for that.\n\nThis option translates the code of the game, of the engine, of the mods, and of the .NET libraries the game uses once at the title screen instead. Later actions then need almost no new code.\n\nCost: the title screen takes about five seconds longer once per game start, right after the language choice. Saves, achievements, and the game's behavior are not changed.\n\nThe game's random crashes (\"Oops! The game crashed\") do not depend on this option: Apply installs a repaired version of the game's runtime that fixes them.",
            // Applies at the next scene: runs on the title screen.
            Applies = ModApplies.NextScene,
        };
    }
}
