using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolAutoRoute: patch sites (game side: Route/QolAutoRoute.cs).
    internal static class QolAutoRoutePatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["BorderAuto.Approach"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["BorderAuto.Approach"] = Prefix(module, "CarLogic", "Update", refs.Get("QolAutoRoute", "Approach"));
        }
    }
}
