using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixEconomyState6: patch sites (game side: World/FixEconomyState6.cs).
    internal static class FixEconomyState6Patch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["EconomyState6Fix"] = 1,
        };

        // RouteGenerator.GenerateMarketEconomies: "ldc.i4.1; ldc.i4.6; call Random.Range(int, int)"
        // gets "call FixEconomyState6.RollEnd" behind the 6.
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            var method = FindMethod(module, "RouteGenerator", "GenerateMarketEconomies");
            var rollEnd = refs.Get("FixEconomyState6", "RollEnd");
            var il = method.Body.GetILProcessor();
            int sites = 0;
            foreach (var ins in method.Body.Instructions.ToList())
            {
                if (IsI4(ins, 6) && ins.Previous != null && IsI4(ins.Previous, 1) && ins.Next != null
                    && IsCall(ins.Next, "System.Int32 UnityEngine.Random::Range(System.Int32,System.Int32)"))
                {
                    il.InsertAfter(ins, il.Create(OpCodes.Call, rollEnd));
                    sites++;
                }
            }
            counts["EconomyState6Fix"] = sites;
        }
    }
}
