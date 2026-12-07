using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of EcoNarrowTrade: patch sites (game side: Economy/EcoNarrowTrade.cs).
    internal static class EcoNarrowTradePatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["NarrowTrade.BaseRange"] = 6,
        };

        // The six "Random.Range(lo, hi)" of Store.RandomizeBasePrices (one base price per trade
        // good) become "EcoNarrowTrade.BaseRange(lo, hi)"; same arguments and result.
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["NarrowTrade.BaseRange"] = Swap(FindMethod(module, "Store", "RandomizeBasePrices"),
                "System.Single UnityEngine.Random::Range(System.Single,System.Single)", refs.Get("EcoNarrowTrade", "BaseRange"));
        }
    }
}
