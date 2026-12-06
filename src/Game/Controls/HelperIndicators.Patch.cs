using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of HelperIndicators: patch sites (game side: Controls/HelperIndicators.cs).
    internal static class HelperIndicatorsPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["ExtraButtons.Indicators"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Indicators: HelperIndicators.Tick(this) in HazardsLogic.Update blinks one
            // side's lamps. Inserted after the loop above, so it goes in front of the hazard key's
            // prefix, whose branch skips to the original first instruction; the tick runs every frame.
            counts["ExtraButtons.Indicators"] = Prefix(module, "HazardsLogic", "Update", refs.Get("HelperIndicators", "Tick"));
        }
    }
}
