using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolShopOil: patch sites (game side: Shops/QolShopOil.cs).
    internal static class QolShopOilPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["ShopOil.Count"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Store.SpawnOils: the count roll Random.Range(oilMin, oilMax) becomes QolShopOil.Count(min, max, this).
            counts["ShopOil.Count"] = HelperShopStockPatch.CountRoll(module, refs, "SpawnOils", "QolShopOil");
        }
    }
}
