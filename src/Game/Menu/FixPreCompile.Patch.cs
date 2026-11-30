using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixPreCompile: catalog entry (game side: Menu/FixPreCompile.cs).
    internal static class FixPreCompilePatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.PreCompile, Name = "Pre-compile game code", Tab = ModTab.QualityOfLife, Category = "Stability",
            Description = "Makes the game's random crashes (\"Oops! The game crashed\") much rarer.",
            Help = "Jalopy runs on an old 64-bit version of the Mono runtime (Unity 4.5). It translates the game's code into machine code only when a piece of code runs for the first time. Those translated pieces call each other with jumps that reach at most 2 GiB in memory.\n\nThe game uses so much memory that code translated late in a session lands far away from the code translated at the start, close to that 2 GiB limit. When a jump crosses it, it lands in the wrong place and the game stops with \"Oops! The game crashed\". This happens at random at a first action of a session: getting into the car, switching on the lights, choosing a route, buying storage. It is a bug of the game's runtime, not of a mod, and the mods hardly change the risk.\n\nThis option translates the code of the game, of the engine, and of the mods at the title screen, while the memory is still nearly empty, so all of it lies close together. Later actions then need almost no new code, and the long jumps no longer happen.\n\nCost: the title screen takes about one and a half seconds longer once per game start. Saves, achievements, and the game's behavior are not changed. The risk becomes much smaller but not zero: the little code that is still translated later can land near the limit.",
        };
    }
}
