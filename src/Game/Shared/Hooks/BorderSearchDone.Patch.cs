using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of BorderSearchDone: patch sites (game side: Shared/Hooks/BorderSearchDone.cs).
    internal static class BorderSearchDonePatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["BorderSearchDone"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["BorderSearchDone"] = Prefix(module, "BorderLogic", "BannedGoodsSearch", refs.Get("BorderSearchDone", "Search"));
        }
    }
}
