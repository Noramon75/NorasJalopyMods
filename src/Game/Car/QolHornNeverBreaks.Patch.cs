using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolHornNeverBreaks: patch sites (game side: Car/QolHornNeverBreaks.cs).
    internal static class QolHornNeverBreaksPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["HornNeverBreaks"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // The 15 seconds of "if (!(timeOn < 15f)) BreakHorn();" (ldc.r4 15) go through
            // QolHornNeverBreaks.BreakSeconds.
            var update = FindMethod(module, "CarHorn", "Update");
            var hook = refs.Get("QolHornNeverBreaks", "BreakSeconds");
            var il = update.Body.GetILProcessor();
            int sites = 0;
            foreach (var ins in update.Body.Instructions.ToList())
            {
                if (IsR4(ins, 15f)) { il.InsertAfter(ins, il.Create(OpCodes.Call, hook)); sites++; }
            }
            counts["HornNeverBreaks"] = sites;
        }
    }
}
