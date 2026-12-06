using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolShopTyreRepairKits: patch sites (game side: Shops/QolShopTyreRepairKits.cs).
    internal static class QolShopTyreRepairKitsPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["ShopTyreRepairKits.Count"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Store.SpawnTyreRepairKits: the count roll Random.Range(0, places + 1) becomes QolShopTyreRepairKits.Count(min, max, this).
            counts["ShopTyreRepairKits.Count"] = HelperShopStockPatch.CountRoll(module, refs, "SpawnTyreRepairKits", "QolShopTyreRepairKits");
        }
    }
}
