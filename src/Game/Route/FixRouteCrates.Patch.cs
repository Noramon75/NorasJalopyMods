using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixRouteCrates: patch sites (game side: Route/FixRouteCrates.cs).
    internal static class FixRouteCratesPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["RouteCratesFix"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Postfix FixRouteCrates.AfterDelete(this) in RouteGenerator.DeleteRoute.
            counts["RouteCratesFix"] = Postfix(module, "RouteGenerator", "DeleteRoute", refs.Get("FixRouteCrates", "AfterDelete"));
        }
    }
}
