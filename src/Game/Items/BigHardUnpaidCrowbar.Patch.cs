using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of BigHardUnpaidCrowbar: patch site (game side: Items/BigHardUnpaidCrowbar.cs).
    internal static class BigHardUnpaidCrowbarPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["HardUnpaidCrowbar"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Return BigHardUnpaidCrowbar.Refuse(this) from CrowbarLogic.Action when it is not null.
            counts["HardUnpaidCrowbar"] = SkipPrefixEnumerator(module, "CrowbarLogic", "Action", refs.Get("BigHardUnpaidCrowbar", "Refuse"));
        }
    }
}
