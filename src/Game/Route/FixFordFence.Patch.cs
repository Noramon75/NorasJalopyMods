using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixFordFence: patch sites (game side: Route/FixFordFence.cs).
    internal static class FixFordFencePatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["FordFenceFix"] = 1,
        };

        // Prefix FixFordFence.Piece(this) of SpawnContinue.Start (every road piece).
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["FordFenceFix"] = Prefix(module, "SpawnContinue", "Start", refs.Get("FixFordFence", "Piece"));
        }
    }
}
