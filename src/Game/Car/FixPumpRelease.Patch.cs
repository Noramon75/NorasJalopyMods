using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixPumpRelease: patch sites (game side: Car/FixPumpRelease.cs).
    internal static class FixPumpReleasePatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["PumpReleaseFix"] = 1,
        };

        // RefuelLogic.Update, the lid test at the release: "ldfld fuelTarget; ldtoken PortableFuel; call
        // GetTypeFromHandle; callvirt GameObject::GetComponent(Type); castclass PortableFuel; call
        // Object::op_Implicit". That callvirt becomes "call FixPumpRelease.CanLookup" (same stack).
        // The other lookups of fuelTarget in the method run only when a can is filled.
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            var method = FindMethod(module, "RefuelLogic", "Update");
            var hook = refs.Get("FixPumpRelease", "CanLookup");
            int sites = 0;
            foreach (var ins in method.Body.Instructions.ToList())
            {
                if (ins.OpCode != OpCodes.Callvirt || !(ins.Operand is MethodReference m) || m.Name != "GetComponent" || m.DeclaringType.Name != "GameObject") { continue; }
                var load = ins.Previous?.Previous?.Previous;
                bool can = load != null && IsField(load, OpCodes.Ldfld, "RefuelLogic", "fuelTarget");
                bool test = ins.Next?.Next != null && ins.Next.Next.OpCode == OpCodes.Call && ins.Next.Next.Operand is MethodReference t && t.Name == "op_Implicit";
                if (!can || !test) { continue; }
                ins.OpCode = OpCodes.Call;
                ins.Operand = hook;
                sites++;
            }
            counts["PumpReleaseFix"] = sites;
        }
    }
}
