using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolShopPetrolCans: patch sites (game side: Shops/QolShopPetrolCans.cs).
    internal static class QolShopPetrolCansPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["ShopPetrolCans.Count"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Store.SpawnGasCans: the count roll Random.Range(0, places + 1) becomes QolShopPetrolCans.Count(min, max, this).
            counts["ShopPetrolCans.Count"] = HelperShopStockPatch.CountRoll(module, refs, "SpawnGasCans", "QolShopPetrolCans");
        }
    }
}
