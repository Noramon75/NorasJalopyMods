using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixUnpaidItems: patch sites (game side: Items/FixUnpaidItems.cs).
    internal static class FixUnpaidItemsPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["UnpaidItemsFix"] = 3,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Return FixUnpaidItems.Refuse(this) from OilBottle.Action, PortableFuel.Action, and
            // WaterBottleLogic.Action when it is not null.
            var refuse = refs.Get("FixUnpaidItems", "Refuse");
            counts["UnpaidItemsFix"] = SkipPrefixEnumerator(module, "OilBottle", "Action", refuse)
                + SkipPrefixEnumerator(module, "PortableFuel", "Action", refuse)
                + SkipPrefixEnumerator(module, "WaterBottleLogic", "Action", refuse);
        }
    }
}
