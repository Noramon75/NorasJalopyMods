using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixShopCounter: patch sites (game side: Shops/FixShopCounter.cs).
    internal static class FixShopCounterPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["ShopCounterFix"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Prefix FixShopCounter.Build(this) in Shop.Start.
            counts["ShopCounterFix"] = Prefix(module, "Shop", "Start", refs.Get("FixShopCounter", "Build"));
        }
    }
}
