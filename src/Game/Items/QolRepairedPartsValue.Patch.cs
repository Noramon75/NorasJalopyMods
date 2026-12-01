using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolRepairedPartsValue: patch sites (game side: Items/QolRepairedPartsValue.cs).
    internal static class QolRepairedPartsValuePatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["RepairedPartsValue"] = 2,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            var repaired = refs.Get("QolRepairedPartsValue", "Repaired");
            counts["RepairedPartsValue"] = ReplaceCall(FindMethod(module, "RepairKit", "SpannerRot"), "EngineComponent", "ReEnableFunctionality", repaired)
                + ReplaceCall(FindMethod(module, "RepairKit", "ToolRackSpannerRot"), "EngineComponent", "ReEnableFunctionality", repaired);
        }
    }
}
