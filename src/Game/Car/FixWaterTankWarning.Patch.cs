using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixWaterTankWarning: patch sites (game side: Car/FixWaterTankWarning.cs).
    internal static class FixWaterTankWarningPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["WaterTankWarningFix"] = 2,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // EngineComponent.WaterTankDurabilityCalc: "ldarg.0; ldfld condition; ldc.r4 0.34 (0.67);
            // mul": the ldfld becomes "call FixWaterTankWarning.Base(this)" (same stack).
            var method = FindMethod(module, "EngineComponent", "WaterTankDurabilityCalc");
            var hook = refs.Get("FixWaterTankWarning", "Base");
            int sites = 0;
            foreach (var ins in method.Body.Instructions.ToList())
            {
                if (IsField(ins, OpCodes.Ldfld, "EngineComponent", "condition") && (IsR4(ins.Next, 0.34f) || IsR4(ins.Next, 0.67f)))
                {
                    ins.OpCode = OpCodes.Call;
                    ins.Operand = hook;
                    sites++;
                }
            }
            counts["WaterTankWarningFix"] = sites;
        }
    }
}
