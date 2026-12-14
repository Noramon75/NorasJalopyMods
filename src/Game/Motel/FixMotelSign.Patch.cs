using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixMotelSign: patch sites (game side: Motel/FixMotelSign.cs).
    internal static class FixMotelSignPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["MotelSignFix"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Postfix FixMotelSign.AfterMotelPrice(this) in MotelLogic.SetMotelPrice.
            counts["MotelSignFix"] = Postfix(module, "MotelLogic", "SetMotelPrice", refs.Get("FixMotelSign", "AfterMotelPrice"));
        }
    }
}
