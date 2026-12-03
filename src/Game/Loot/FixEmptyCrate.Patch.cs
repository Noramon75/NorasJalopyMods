using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixEmptyCrate: patch sites (game side: Loot/FixEmptyCrate.cs).
    internal static class FixEmptyCratePatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["EmptyCrateFix"] = 3,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Prefix FixEmptyCrate.Before(this) and postfix FixEmptyCrate.After(this) in BoxLogic.Update,
            // postfix FixEmptyCrate.Opened(this) in BoxContents.Open.
            counts["EmptyCrateFix"] = Prefix(module, "BoxLogic", "Update", refs.Get("FixEmptyCrate", "Before"))
                + Postfix(module, "BoxLogic", "Update", refs.Get("FixEmptyCrate", "After"))
                + Postfix(module, "BoxContents", "Open", refs.Get("FixEmptyCrate", "Opened"));
        }
    }
}
