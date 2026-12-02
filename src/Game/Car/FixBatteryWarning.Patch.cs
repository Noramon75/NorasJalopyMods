using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixBatteryWarning: patch sites (game side: Car/FixBatteryWarning.cs).
    internal static class FixBatteryWarningPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["BatteryWarningFix"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // EngineComponent.BatteryDurabilityCalc: "ldarg.0; ldtoken ExtraUpgrades; call
            // GetTypeFromHandle; call Component.GetComponent(Type); castclass ExtraUpgrades" (on the
            // battery, not on carLogic) gets "ldarg.0; call FixBatteryWarning.Dash" after the cast.
            var method = FindMethod(module, "EngineComponent", "BatteryDurabilityCalc");
            var il = method.Body.GetILProcessor();
            var hook = refs.Get("FixBatteryWarning", "Dash");
            int sites = 0;
            foreach (var ins in method.Body.Instructions.ToList())
            {
                if (ins.OpCode != OpCodes.Ldtoken || !(ins.Operand is TypeReference t) || t.Name != "ExtraUpgrades" || ins.Previous == null || ins.Previous.OpCode != OpCodes.Ldarg_0) { continue; }
                var cast = ins.Next?.Next?.Next;
                if (cast == null || cast.OpCode != OpCodes.Castclass) { continue; }
                il.InsertAfter(cast, il.Create(OpCodes.Call, hook));
                il.InsertAfter(cast, il.Create(OpCodes.Ldarg_0));
                sites++;
            }
            counts["BatteryWarningFix"] = sites;
        }
    }
}
