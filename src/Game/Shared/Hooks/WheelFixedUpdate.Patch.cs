using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of WheelFixedUpdate: patch sites (game side: Shared/Hooks/WheelFixedUpdate.cs).
    internal static class WheelFixedUpdatePatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["SlopeAssist"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // WheelScriptPC.FixedUpdate: after "this.TorqueControle()" -> WheelFixedUpdate.After(this).
            var wheel = FindMethod(module, "WheelScriptPC", "FixedUpdate");
            var wil = wheel.Body.GetILProcessor();
            int slope = 0;
            foreach (var ins in wheel.Body.Instructions.ToList())
            {
                if ((ins.OpCode == OpCodes.Callvirt || ins.OpCode == OpCodes.Call) && ins.Operand is MethodReference m && m.DeclaringType.Name == "WheelScriptPC" && m.Name == "TorqueControle")
                {
                    var load = wil.Create(OpCodes.Ldarg_0);
                    wil.InsertAfter(ins, load);
                    wil.InsertAfter(load, wil.Create(OpCodes.Call, refs.Get("WheelFixedUpdate", "After")));
                    slope++;
                }
            }
            counts["SlopeAssist"] = slope;
        }
    }
}
