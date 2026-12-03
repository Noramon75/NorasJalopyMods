using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixThrottleFuel: patch sites (game side: Car/FixThrottleFuel.cs).
    internal static class FixThrottleFuelPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["ThrottleFuelFix"] = 2,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // CarControleScript.Update: the two "ldc.r4 0.1" (taken from currentFuelAmount, added to
            // fuelUsedStats) become "ldarg.0; ldc.r4 0.1; call FixThrottleFuel.Amount".
            var method = FindMethod(module, "CarControleScript", "Update");
            var il = method.Body.GetILProcessor();
            var hook = refs.Get("FixThrottleFuel", "Amount");
            int sites = 0;
            foreach (var ins in method.Body.Instructions.Where(i => IsR4(i, 0.1f)).ToList())
            {
                il.InsertBefore(ins, il.Create(OpCodes.Ldarg_0));
                il.InsertAfter(ins, il.Create(OpCodes.Call, hook));
                sites++;
            }
            counts["ThrottleFuelFix"] = sites;
        }
    }
}
