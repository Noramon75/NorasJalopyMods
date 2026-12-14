using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolStableMotelPrices: patch sites (game side: Motel/QolStableMotelPrices.cs).
    internal static class QolStableMotelPricesPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["StableMotelPrices"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Prefix QolStableMotelPrices.BeforeMotelPrice(this) in MotelLogic.SetMotelPrice.
            counts["StableMotelPrices"] = Prefix(module, "MotelLogic", "SetMotelPrice", refs.Get("QolStableMotelPrices", "BeforeMotelPrice"));
        }
    }
}
