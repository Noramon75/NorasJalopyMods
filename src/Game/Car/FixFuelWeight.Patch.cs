using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixFuelWeight: patch sites (game side: Car/FixFuelWeight.cs).
    internal static class FixFuelWeightPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["FuelWeightFix"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // The 0.0125 of "actualFuelConsumptionRate += totalCarWeight * 0.0125" (ldc.r4 0.0125)
            // goes through FixFuelWeight.WeightFactor.
            var method = FindMethod(module, "CarPerformance", "UpdateFuelEconomy");
            var hook = refs.Get("FixFuelWeight", "WeightFactor");
            var il = method.Body.GetILProcessor();
            int sites = 0;
            foreach (var ins in method.Body.Instructions.ToList())
            {
                if (IsR4(ins, 0.0125f)) { il.InsertAfter(ins, il.Create(OpCodes.Call, hook)); sites++; }
            }
            counts["FuelWeightFix"] = sites;
        }
    }
}
