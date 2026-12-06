using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of BorderUpdate: patch sites (game side: Shared/Hooks/BorderUpdate.cs).
    internal static class BorderUpdatePatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["BorderAuto.Tick"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["BorderAuto.Tick"] = Prefix(module, "BorderLogic", "Update", refs.Get("BorderUpdate", "Tick"));
        }
    }
}
