using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of BigBorderBarrierSpeed: patch sites (game side: Border/BigBorderBarrierSpeed.cs).
    internal static class BigBorderBarrierSpeedPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["BorderBarrierSpeed"] = 2,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // BorderLogic.OpenGate and CloseGate: the "time" value 5 of the gate's iTween.Hash
            // ("ldc.r4 5; box float32") goes through BigBorderBarrierSpeed.Seconds (float in, float out).
            var seconds = refs.Get("BigBorderBarrierSpeed", "Seconds");
            int n = 0;
            foreach (string name in new[] { "OpenGate", "CloseGate" })
            {
                var method = FindMethod(module, "BorderLogic", name);
                var il = method.Body.GetILProcessor();
                foreach (var ins in method.Body.Instructions.Where(i => IsR4(i, 5f) && i.Next.OpCode == OpCodes.Box).ToList())
                {
                    il.InsertAfter(ins, il.Create(OpCodes.Call, seconds));
                    n++;
                }
            }
            counts["BorderBarrierSpeed"] = n;
        }
    }
}
