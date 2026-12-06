using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolHeadlightRepair: patch sites (game side: Car/QolHeadlightRepair.cs).
    internal static class QolHeadlightRepairPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["HeadlightRepair"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // CarLogic.FlickerLight: "if (randomizer == 0) light off": the value read goes through
            // QolHeadlightRepair.Flicker (int to int). The write of the next random value stays.
            var moveNext = CoroutineMoveNext(module, "CarLogic", "FlickerLight");
            var hook = refs.Get("QolHeadlightRepair", "Flicker");
            var il = moveNext.Body.GetILProcessor();
            int sites = 0;
            foreach (var ins in moveNext.Body.Instructions.ToList())
            {
                if (IsField(ins, OpCodes.Ldfld, "CarLogic", "randomizer")) { il.InsertAfter(ins, il.Create(OpCodes.Call, hook)); sites++; }
            }
            counts["HeadlightRepair"] = sites;
        }
    }
}
