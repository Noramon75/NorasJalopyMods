using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixOdometer: patch sites (game side: Car/FixOdometer.cs).
    internal static class FixOdometerPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["OdometerFix"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // CarControleScript.CalculateOdometer: "totalDistance + step" -> FixOdometer.Add (same stack).
            var calc = FindMethod(module, "CarControleScript", "CalculateOdometer");
            int add = 0;
            foreach (var ins in calc.Body.Instructions)
            {
                if (ins.OpCode == OpCodes.Add && IsField(ins.Next, OpCodes.Stfld, "CarControleScript", "totalDistance"))
                {
                    ins.OpCode = OpCodes.Call;
                    ins.Operand = refs.Get("FixOdometer", "Add");
                    add++;
                }
            }
            counts["OdometerFix"] = add;
        }
    }
}
