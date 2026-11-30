using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of MenuStart: patch sites (game side: Shared/Hooks/MenuStart.cs).
    internal static class MenuStartPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["MenuStart"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Inserted last, so it runs first: the code is compiled before the other mods start.
            counts["MenuStart"] = Prefix(module, "MainMenuBook", "Start", refs.Get("MenuStart", "Attach"));
        }
    }
}
