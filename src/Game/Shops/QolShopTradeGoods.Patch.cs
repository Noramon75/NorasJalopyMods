using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolShopTradeGoods: patch sites (game side: Shops/QolShopTradeGoods.cs).
    internal static class QolShopTradeGoodsPatch
    {
        // Expected number of sites per count key in game 1.0: five states with a roll per good, six goods.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["ShopTradeGoods.Count"] = 30,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["ShopTradeGoods.Count"] = HelperShopStockPatch.SupplyRolls(module, refs, "QolShopTradeGoods");
        }
    }
}
