using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixCanOilMix: patch sites (game side: Items/FixCanOilMix.cs).
    internal static class FixCanOilMixPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["CanOilMixFix"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Postfix FixCanOilMix.Reset(this) in PortableFuel.FuelOilDown.
            counts["CanOilMixFix"] = Postfix(module, "PortableFuel", "FuelOilDown", refs.Get("FixCanOilMix", "Reset"));
        }
    }
}
