using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixBonnetNoEngine: patch sites (game side: Car/FixBonnetNoEngine.cs).
    internal static class FixBonnetNoEnginePatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["BonnetNoEngineFix"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Prefix "if (FixBonnetNoEngine.NoEngine(this)) return;" in CarLogic.BonnetClosed.
            counts["BonnetNoEngineFix"] = SkipPrefix(module, "CarLogic", "BonnetClosed", refs.Get("FixBonnetNoEngine", "NoEngine"));
        }
    }
}
