using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of BorderGuardArrived: patch sites (game side: Shared/Hooks/BorderGuardArrived.cs).
    internal static class BorderGuardArrivedPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["BorderGuardArrived"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Prefix "if (BorderGuardArrived.Arrived(this)) return;" in BorderLogic.GuardArrivedAtBoot.
            counts["BorderGuardArrived"] = SkipPrefix(module, "BorderLogic", "GuardArrivedAtBoot", refs.Get("BorderGuardArrived", "Arrived"));
        }
    }
}
