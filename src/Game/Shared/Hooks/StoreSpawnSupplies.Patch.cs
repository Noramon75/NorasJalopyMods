using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of StoreSpawnSupplies: patch sites (game side: Shared/Hooks/StoreSpawnSupplies.cs).
    internal static class StoreSpawnSuppliesPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["ShopsBuyEverything.BannedCard"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Store.SpawnSupplies hangs the "(X)" card (saleSigns[0], BannedCard) on the good without
            // stock; postfix StoreSpawnSupplies.AfterSupplies(this) hides it.
            counts["ShopsBuyEverything.BannedCard"] = Postfix(module, "Store", "SpawnSupplies", refs.Get("StoreSpawnSupplies", "AfterSupplies"));
        }
    }
}
