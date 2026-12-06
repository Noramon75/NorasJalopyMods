using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of SceneStart: patch sites (game side: Shared/Hooks/SceneStart.cs).
    internal static class SceneStartPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["SceneStart"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["SceneStart"] = Prefix(module, "RouteGenerator", "Start", refs.Get("SceneStart", "Attach"));
        }
    }
}
