using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolShopWater: patch sites (game side: Shops/QolShopWater.cs).
    internal static class QolShopWaterPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["ShopWater.Count"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Store.SpawnWater: the count roll Random.Range(waterMin, waterMax) becomes QolShopWater.Count(min, max, this).
            counts["ShopWater.Count"] = HelperShopStockPatch.CountRoll(module, refs, "SpawnWater", "QolShopWater");
        }
    }
}
