using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixOdometer: catalog entry and patch sites (game side: Car/FixOdometer.cs).
    internal static class FixOdometerPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.OdometerFix, Name = "Odometer fix", Tab = ModTab.QualityOfLife, Category = "Odometer",
            Description = "Fixes the odometer at high total distances.",
            Help = "The game stores the total distance with limited precision. From about 262,000 km on, the odometer counts too little; from about 524,000 km on, it stops, so the 999,999 km achievement cannot be reached.\n\nThis fix adds the distance exactly. Below 262,000 km nothing changes.",
        };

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
