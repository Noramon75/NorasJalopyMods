using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixReturnedGoods: patch sites (game side: Shops/FixReturnedGoods.cs).
    internal static class FixReturnedGoodsPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["ReturnedGoodsFix"] = 1,
        };

        // Postfix FixReturnedGoods.Returned(this) of ObjectPickup.ReturnToShelf.
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["ReturnedGoodsFix"] = Postfix(module, "ObjectPickup", "ReturnToShelf", refs.Get("FixReturnedGoods", "Returned"));
        }
    }
}
