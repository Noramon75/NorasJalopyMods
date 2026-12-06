using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolWipersNeverStick: patch sites (game side: Car/QolWipersNeverStick.cs).
    internal static class QolWipersNeverStickPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["WipersNeverStick"] = 4,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // "isBroken && !(Random.value < brokenDoorFailChance)": the chance goes through
            // QolWipersNeverStick.FailChance (float to float), once in WiperLogic.WiperUp and three
            // times in WiperLogic.WaterWipe (one per stroke of the spray).
            var hook = refs.Get("QolWipersNeverStick", "FailChance");
            int sites = 0;
            foreach (var coroutine in new[] { "WiperUp", "WaterWipe" })
            {
                var moveNext = CoroutineMoveNext(module, "WiperLogic", coroutine);
                var il = moveNext.Body.GetILProcessor();
                foreach (var ins in moveNext.Body.Instructions.ToList())
                {
                    if (IsField(ins, OpCodes.Ldfld, "WiperLogic", "brokenDoorFailChance")) { il.InsertAfter(ins, il.Create(OpCodes.Call, hook)); sites++; }
                }
            }
            counts["WipersNeverStick"] = sites;
        }
    }
}
