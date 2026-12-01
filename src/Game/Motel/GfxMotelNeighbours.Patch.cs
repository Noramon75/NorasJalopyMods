using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of GfxMotelNeighbours: patch sites (game side: Motel/GfxMotelNeighbours.cs).
    internal static class GfxMotelNeighboursPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["MotelNeighbours"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // "???" (MotelNeighbours): prefix GfxMotelNeighbours.BeforeKnock(this) in doorKnocking.Trigger.
            counts["MotelNeighbours"] = Prefix(module, "doorKnocking", "Trigger", refs.Get("GfxMotelNeighbours", "BeforeKnock"));
        }
    }
}
