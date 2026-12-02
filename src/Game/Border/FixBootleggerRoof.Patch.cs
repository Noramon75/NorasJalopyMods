using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixBootleggerRoof: patch sites (game side: Border/FixBootleggerRoof.cs).
    internal static class FixBootleggerRoofPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["BootleggerRoofFix"] = 1,
        };

        // The roof basket loop of BorderLogic.WineAchievementCheck, found as in PerformBootSearch.
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["BootleggerRoofFix"] = FixBorderRoofSearchPatch.RoofLoop(module, "WineAchievementCheck", refs.Get("FixBootleggerRoof", "Inventory"));
        }
    }
}
