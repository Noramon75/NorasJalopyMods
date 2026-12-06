using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixBorderWindow: patch sites (game side: Border/FixBorderWindow.cs).
    internal static class FixBorderWindowPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["BorderWindowFix"] = 2,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // BorderLogic.ActionRelay: "ldfld DragRigidbody::isHolding1; callvirt Object::get_name"
            // (the test for the passport and the test for the wallet) becomes
            // "call FixBorderWindow.HeldName(Object)", same stack.
            var method = FindMethod(module, "BorderLogic", "ActionRelay");
            var hook = refs.Get("FixBorderWindow", "HeldName");
            int sites = 0;
            foreach (var ins in method.Body.Instructions.ToList())
            {
                if (!IsField(ins, OpCodes.Ldfld, "DragRigidbody", "isHolding1")) { continue; }
                var read = ins.Next;
                if (read == null || read.OpCode != OpCodes.Callvirt || !(read.Operand is MethodReference m) || m.Name != "get_name" || m.DeclaringType.Name != "Object") { continue; }
                read.OpCode = OpCodes.Call;
                read.Operand = hook;
                sites++;
            }
            counts["BorderWindowFix"] = sites;
        }
    }
}
