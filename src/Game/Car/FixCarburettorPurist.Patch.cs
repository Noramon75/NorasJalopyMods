using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixCarburettorPurist: patch sites (game side: Car/FixCarburettorPurist.cs).
    internal static class FixCarburettorPuristPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["CarburettorPuristFix"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // EngineComponent.LoadConditionValues: "ldstr carburettorCoilPurist" (ES2.Exists) gets
            // "call FixCarburettorPurist.Key".
            var method = FindMethod(module, "EngineComponent", "LoadConditionValues");
            var il = method.Body.GetILProcessor();
            var hook = refs.Get("FixCarburettorPurist", "Key");
            int sites = 0;
            foreach (var ins in method.Body.Instructions.ToList())
            {
                if (ins.OpCode == OpCodes.Ldstr && (string)ins.Operand == "carburettorCoilPurist")
                {
                    il.InsertAfter(ins, il.Create(OpCodes.Call, hook));
                    sites++;
                }
            }
            counts["CarburettorPuristFix"] = sites;
        }
    }
}
