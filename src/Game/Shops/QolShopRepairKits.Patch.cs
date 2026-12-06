using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolShopRepairKits: patch sites (game side: Shops/QolShopRepairKits.cs).
    internal static class QolShopRepairKitsPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["ShopRepairKits.Count"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Store.SpawnRepairKits: the count roll Random.Range(0, places + 1) becomes QolShopRepairKits.Count(min, max, this).
            counts["ShopRepairKits.Count"] = HelperShopStockPatch.CountRoll(module, refs, "SpawnRepairKits", "QolShopRepairKits");
        }
    }
}
