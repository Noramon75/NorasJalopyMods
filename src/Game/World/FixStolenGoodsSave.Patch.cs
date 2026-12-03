using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixStolenGoodsSave: patch sites (game side: World/FixStolenGoodsSave.cs).
    internal static class FixStolenGoodsSavePatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["StolenGoodsSaveFix"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // mainMenu.SavingStolenGoods: after "ldstr "inventorySave.txt"; call ES2.Delete(string)"
            // comes "ldarg.0; call FixStolenGoodsSave.KeepHome(this)".
            var method = FindMethod(module, "mainMenu", "SavingStolenGoods");
            var il = method.Body.GetILProcessor();
            var hook = refs.Get("FixStolenGoodsSave", "KeepHome");
            int sites = 0;
            foreach (var ins in method.Body.Instructions.ToList())
            {
                if (ins.OpCode != OpCodes.Ldstr || (string)ins.Operand != "inventorySave.txt") { continue; }
                var call = ins.Next;
                if (call == null || call.OpCode != OpCodes.Call || !(call.Operand is MethodReference m) || m.Name != "Delete" || m.DeclaringType.Name != "ES2") { continue; }
                il.InsertAfter(call, il.Create(OpCodes.Call, hook));
                il.InsertAfter(call, il.Create(OpCodes.Ldarg_0));
                sites++;
            }
            counts["StolenGoodsSaveFix"] = sites;
        }
    }
}
