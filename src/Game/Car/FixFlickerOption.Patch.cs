using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixFlickerOption: patch sites (game side: Car/FixFlickerOption.cs).
    internal static class FixFlickerOptionPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["FlickerOptionFix"] = 2,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // The coroutine CarLogic.FlickerLight: "ldstr preventFlickerLight" (ES2.Exists, ES2.Load)
            // gets "call FixFlickerOption.Key".
            var method = CoroutineMoveNext(module, "CarLogic", "FlickerLight");
            var il = method.Body.GetILProcessor();
            var hook = refs.Get("FixFlickerOption", "Key");
            int sites = 0;
            foreach (var ins in method.Body.Instructions.ToList())
            {
                if (ins.OpCode == OpCodes.Ldstr && (string)ins.Operand == "preventFlickerLight")
                {
                    il.InsertAfter(ins, il.Create(OpCodes.Call, hook));
                    sites++;
                }
            }
            counts["FlickerOptionFix"] = sites;
        }
    }
}
