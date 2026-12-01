using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of GfxRemoveBackSeatBundle: patch sites (game side: Decorations/GfxRemoveBackSeatBundle.cs).
    internal static class GfxRemoveBackSeatBundlePatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["RemoveBackSeatBundle"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["RemoveBackSeatBundle"] = Prefix(module, "CarLogic", "Update", refs.Get("GfxRemoveBackSeatBundle", "Tick"));
        }
    }
}
