using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixPadClick: patch sites (game side: Player/FixPadClick.cs).
    internal static class FixPadClickPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["PadClickFix"] = 1,
        };

        const string GetButtonDown = "System.Boolean UnityEngine.Input::GetButtonDown(System.String)";

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // DragRigidbody.Update, the pad branch that sends UnAction without a null test:
            //   ldstr "Fire1"; call Input.GetButtonDown; brfalse ...; ldarg.0; ldfld isHolding1; ldstr "UnAction"
            // The read becomes "ldstr "Fire1"; ldarg.0; call FixPadClick.Down" (nothing is inserted before
            // the ldstr, which a branch could target). The other Fire1 reads
            // of the method are followed by other code and stay as they are.
            var method = FindMethod(module, "DragRigidbody", "Update");
            var il = method.Body.GetILProcessor();
            var down = refs.Get("FixPadClick", "Down");
            int sites = 0;
            foreach (var read in method.Body.Instructions.Where(i => IsCall(i, GetButtonDown) && i.Previous != null && i.Previous.OpCode == OpCodes.Ldstr && (string)i.Previous.Operand == "Fire1").ToList())
            {
                var branch = read.Next;
                if (branch == null || (branch.OpCode != OpCodes.Brfalse && branch.OpCode != OpCodes.Brfalse_S)) { continue; }
                var a = branch.Next;
                var b = a?.Next;
                var c = b?.Next;
                if (a == null || a.OpCode != OpCodes.Ldarg_0 || b == null || !IsField(b, OpCodes.Ldfld, "DragRigidbody", "isHolding1")
                    || c == null || c.OpCode != OpCodes.Ldstr || (string)c.Operand != "UnAction") { continue; }
                il.InsertBefore(read, il.Create(OpCodes.Ldarg_0));
                read.Operand = down;
                sites++;
            }
            counts["PadClickFix"] = sites;
        }
    }
}
