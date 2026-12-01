using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolLaikaMorePaints: patch sites (game side: LaikaDealer/QolLaikaMorePaints.cs).
    internal static class QolLaikaMorePaintsPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["Laika.SelectPaintDecals"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["Laika.SelectPaintDecals"] = Postfix(module, "EngineComponentsCataloguePage", "SelectPaintDecals", refs.Get("QolLaikaMorePaints", "AfterSelectPaintDecals"));
        }
    }
}
